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

            if (db.Database.IsSqlite()) await db.Database.EnsureCreatedAsync();
            else if (config.GetValue("Database:AutoMigrate", false)) await db.Database.MigrateAsync();

            await SeedAdminAsync(services, config, logger);

            if (!await db.Recipes.AnyAsync() && config.GetValue("Database:SeedDemoData", true))
                await DemoRecipes.AddAsync(db);

            if (db.Database.IsSqlite()) await DemoRecipes.UseDrawingsAsync(db);
            await BackfillAsync(db, logger);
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
            var ingredients = await db.Ingredients.Where(i => !i.IsReviewed).ToListAsync();
            foreach (var i in ingredients) i.ApplyCatalog();

            var rows = await db.RecipeIngredients.Include(ri => ri.Ingredient)
                .Where(ri => ri.Amount == 0 || ri.CalculatedGrams <= 0).ToListAsync();
            foreach (var ri in rows)
                if (UnitConverter.TryParseQuantity(ri.Quantity, out var q))
                    ri.SetAmount(q, ri.Unit ?? ri.Ingredient.DefaultUnit ?? "g", ri.Ingredient);

            var recipes = await db.Recipes.Include(r => r.NutritionFacts)
                .Include(r => r.RecipeIngredients).ThenInclude(ri => ri.Ingredient)
                .Where(r => r.RecipeIngredients.Any() && (r.NutritionFacts == null || r.NutritionFacts.Coverage == 0))
                .ToListAsync();
            foreach (var r in recipes)
            {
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
