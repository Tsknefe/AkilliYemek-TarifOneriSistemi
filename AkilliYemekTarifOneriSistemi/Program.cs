using MarketFiyatlari;
using System.Globalization;
using System.Threading.RateLimiting;
using AkilliYemekTarifOneriSistemi.Art;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Data.Seed;
using AkilliYemekTarifOneriSistemi.Services;
using AkilliYemekTarifOneriSistemi.Services.Ai;
using AkilliYemekTarifOneriSistemi.Services.Implementations;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);
var config = builder.Configuration;

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var connectionString = config.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection ayarlanmamış.");
var useSqlite = string.Equals(config["Database:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (useSqlite) options.UseSqlite(connectionString);
    else options.UseSqlServer(connectionString);
});

if (config["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath)).SetApplicationName("Porsiyon");

builder.Services
    .AddDefaultIdentity<IdentityUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    })
    .AddRoles<IdentityRole>()
    .AddErrorDescriber<TurkishIdentityErrors>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddApiEndpoints();
builder.Services.AddAuthentication().AddBearerToken(IdentityConstants.BearerScheme);

builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    var messages = o.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Bu alanı doldur");
    messages.SetValueMustBeANumberAccessor(_ => "Bir sayı gir");
    messages.SetAttemptedValueIsInvalidAccessor((_, _) => "Geçerli bir değer gir");
});
builder.Services.AddRazorPages();
builder.Services.AddMemoryCache();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    string Key(HttpContext c) => c.User.Identity?.Name ?? c.Connection.RemoteIpAddress?.ToString() ?? "anonim";
    o.AddPolicy("ai", c => RateLimitPartition.GetFixedWindowLimiter(Key(c),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 15, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("auth", c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "anonim",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.Configure<GeminiOptions>(config.GetSection("Gemini"));
builder.Services.AddHttpClient<ILlmClient, GeminiClient>((sp, http) =>
{
    var o = sp.GetRequiredService<IOptions<GeminiOptions>>().Value;
    http.BaseAddress = new Uri(o.BaseUrl);
    http.Timeout = TimeSpan.FromSeconds(o.TimeoutSeconds);
});
builder.Services.AddHttpClient<IWebSearch, GeminiWebSearch>((sp, http) =>
{
    http.BaseAddress = new Uri(sp.GetRequiredService<IOptions<GeminiOptions>>().Value.BaseUrl);
    http.Timeout = TimeSpan.FromSeconds(60);
});
builder.Services.AddHttpClient<IFoodDataClient, OpenFoodFactsClient>(http =>
{
    http.BaseAddress = new Uri("https://world.openfoodfacts.org/");
    http.Timeout = TimeSpan.FromSeconds(8);
    http.DefaultRequestHeaders.UserAgent.ParseAdd("Porsiyon/2.0 (+https://github.com/Tsknefe/AkilliYemek-TarifOneriSistemi)");
});

builder.Services.AddHttpClient<IHalPriceClient, HalPriceClient>(http =>
{
    http.BaseAddress = new Uri(config["Prices:HalBaseUrl"] ?? "https://openapi.izmir.bel.tr/");
    http.Timeout = TimeSpan.FromSeconds(60);
    http.DefaultRequestHeaders.UserAgent.ParseAdd("Porsiyon/4.0 (+https://github.com/Tsknefe/AkilliYemek-TarifOneriSistemi)");
});
builder.Services.AddScoped<IPriceService, PriceService>();
builder.Services.AddScoped<IWebSearchSwitch, WebSearchSwitch>();
var crawl = config.GetSection("Prices:Market").Get<CrawlOptions>() ?? new CrawlOptions();
builder.Services.AddSingleton(crawl);
builder.Services.AddHttpClient("market", http =>
{
    http.Timeout = TimeSpan.FromSeconds(45);
    http.DefaultRequestHeaders.UserAgent.ParseAdd($"{SokCrawler.Agent}/8.0 (+https://github.com/Tsknefe/AkilliYemek-TarifOneriSistemi)");
    http.DefaultRequestHeaders.AcceptLanguage.ParseAdd("tr");
}).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AutomaticDecompression = System.Net.DecompressionMethods.All, PooledConnectionLifetime = TimeSpan.FromMinutes(10) });
builder.Services.AddSingleton<IMarketCrawler>(sp => new SokCrawler(sp.GetRequiredService<IHttpClientFactory>().CreateClient("market"), crawl));
if (crawl.HepsiHal)
{
    builder.Services.AddSingleton(sp => new HepsiHalBoard(sp.GetRequiredService<IHttpClientFactory>().CreateClient("market"), crawl));
    foreach (var (slug, market) in HepsiHalCrawler.Chains)
        builder.Services.AddSingleton<IMarketCrawler>(sp => new HepsiHalCrawler(sp.GetRequiredService<HepsiHalBoard>(), slug, market));
}
builder.Services.AddSingleton<MarketPriceFeed>();
builder.Services.AddSingleton<IMarketPriceFeed>(sp => sp.GetRequiredService<MarketPriceFeed>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<MarketPriceFeed>());

builder.Services.AddHttpClient("commons", http =>
{
    http.BaseAddress = new Uri(config["Photos:BaseUrl"] ?? "https://thumb.wikimedia.org/");
    http.Timeout = TimeSpan.FromSeconds(90);
    http.DefaultRequestHeaders.UserAgent.ParseAdd("Porsiyon/4.0 (+https://github.com/Tsknefe/AkilliYemek-TarifOneriSistemi)");
});
if (config.GetValue("Photos:Download", true)) builder.Services.AddHostedService<PhotoDownloader>();

builder.Services.AddScoped<INutritionService, NutritionService>();
builder.Services.AddScoped<IIngredientService, IngredientService>();
builder.Services.AddScoped<IRecipeService, RecipeService>();
builder.Services.AddScoped<IRecipeIngredientService, RecipeIngredientService>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();
builder.Services.AddScoped<IHealthProfileService, HealthProfileService>();
builder.Services.AddScoped<IUserFoodService, UserFoodService>();
builder.Services.AddScoped<IWeeklyPlanService, WeeklyPlanService>();
builder.Services.AddScoped<ISupportChatService, SupportChatService>();
builder.Services.AddScoped<IKitchenAssistant, KitchenAssistant>();

var app = builder.Build();
RecipeVisual.Initialize(app.Environment.WebRootPath);

using (var scope = app.Services.CreateScope())
    await DatabaseInitializer.InitializeAsync(scope.ServiceProvider, config, app.Logger);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseWhen(c => !c.Request.Path.StartsWithSegments("/api"), web => web.UseStatusCodePagesWithReExecute("/Home/Status/{0}"));
if (config.GetValue("HttpsRedirect", true)) app.UseHttpsRedirection();

var turkish = CultureInfo.GetCultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new(turkish),
    SupportedCultures = [turkish],
    SupportedUICultures = [turkish],
    RequestCultureProviders = []
});

app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

var types = new FileExtensionContentTypeProvider();
types.Mappings[".avif"] = "image/avif";
types.Mappings[".svg"] = "image/svg+xml";
types.Mappings[".jfif"] = "image/jpeg";
app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = types });

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGroup("/api/v1/auth").WithTags("Auth").MapIdentityApi<IdentityUser>().RequireRateLimiting("auth");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();

public partial class Program;
