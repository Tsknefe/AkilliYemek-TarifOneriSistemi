using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Implementations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Data.Seed
{
    public static class DatabaseInitializer
    {
        private const string LeakedAdminPassword = "Admin123!";

        public static async Task InitializeAsync(IServiceProvider services, IConfiguration config, ILogger logger)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();

            if (db.Database.IsSqlite()) await CreateMissingTablesAsync(db);
            else if (config.GetValue("Database:AutoMigrate", false)) await db.Database.MigrateAsync();

            await SeedAdminAsync(services, config, logger);

            if (!await db.Recipes.AnyAsync() && config.GetValue("Database:SeedDemoData", true))
                await DemoRecipes.AddAsync(db);

            if (db.Database.IsSqlite()) await DemoRecipes.UseDrawingsAsync(db);
            await BackfillAsync(db, logger);
        }

        /// SQLite denemelerinde migration çalışmaz: eski bir dosya açılırsa yalnızca yeni eklenen tablolar oluşturulur.
        private static async Task CreateMissingTablesAsync(ApplicationDbContext db)
        {
            if (await db.Database.EnsureCreatedAsync()) return;
            var existing = await db.Database.SqlQueryRaw<string>("SELECT name AS Value FROM sqlite_master WHERE type IN ('table','index')").ToListAsync();
            foreach (var part in db.Database.GenerateCreateScript().Split(';'))
            {
                var sql = part.Trim();
                var name = System.Text.RegularExpressions.Regex.Match(sql, "^CREATE (?:TABLE|INDEX|UNIQUE INDEX) \"([^\"]+)\"").Groups[1].Value;
                if (name.Length > 0 && !existing.Contains(name)) await db.Database.ExecuteSqlRawAsync(sql);
            }
        }

        private static async Task SeedAdminAsync(IServiceProvider services, IConfiguration config, ILogger logger)
        {
            var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
            var users = services.GetRequiredService<UserManager<IdentityUser>>();

            if (!await roles.RoleExistsAsync("Admin")) await roles.CreateAsync(new IdentityRole("Admin"));

            var email = config["Admin:Email"];
            var password = config["Admin:Password"];

            var old = await users.FindByEmailAsync("admin@akilliyemek.com");
            if (old != null && await users.CheckPasswordAsync(old, LeakedAdminPassword))
                logger.LogWarning("admin@akilliyemek.com hesabı hâlâ repoda herkese açık olan eski şifreyi kullanıyor. Şifreyi değiştir.");

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                if (old == null) logger.LogWarning("Admin:Email ve Admin:Password ayarlanmadığı için yönetici hesabı oluşturulmadı.");
                return;
            }

            if (await users.FindByEmailAsync(email) != null) return;

            var admin = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var result = await users.CreateAsync(admin, password);
            if (result.Succeeded) await users.AddToRoleAsync(admin, "Admin");
            else logger.LogError("Yönetici oluşturulamadı: {Errors}", string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        public static async Task BackfillAsync(ApplicationDbContext db, ILogger logger)
        {
            foreach (var i in await db.Ingredients.Where(i => !i.IsReviewed).ToListAsync()) i.ApplyCatalog();
            var refreshed = db.ChangeTracker.Entries<Ingredient>().Any(e =>
                e.Property(i => i.Kcal).IsModified || e.Property(i => i.PieceGrams).IsModified);

            // Katalog değiştiyse bütün miktar ve besin değerleri yeniden hesaplanır, değişmediyse yalnızca eksikler.
            var recipes = await db.Recipes.Include(r => r.NutritionFacts)
                .Include(r => r.RecipeIngredients).ThenInclude(ri => ri.Ingredient)
                .Where(r => r.RecipeIngredients.Any() && (refreshed || r.NutritionFacts == null || r.NutritionFacts.Coverage == 0
                    || r.RecipeIngredients.Any(ri => ri.Amount == 0 || ri.CalculatedGrams <= 0)))
                .ToListAsync();
            foreach (var r in recipes)
            {
                foreach (var ri in r.RecipeIngredients)
                    if (UnitConverter.TryParseQuantity(ri.Quantity, out var q))
                        ri.SetAmount(q, ri.Unit ?? ri.Ingredient.DefaultUnit ?? "g", ri.Ingredient);

                var facts = new NutritionFacts();
                NutritionService.Fill(facts, r.RecipeIngredients);
                if (facts.Coverage < NutritionFacts.ReliableCoverage && r.NutritionFacts is { Calories: > 0 }) continue;
                r.NutritionFacts ??= new NutritionFacts();
                NutritionService.Fill(r.NutritionFacts, r.RecipeIngredients);
            }

            await db.SaveChangesAsync();

            var open = await db.Ingredients.CountAsync(i => !i.IsClassified && !i.IsReviewed);
            if (open > 0) logger.LogInformation("{Count} malzeme yönetici onayı bekliyor.", open);
        }
    }
}
