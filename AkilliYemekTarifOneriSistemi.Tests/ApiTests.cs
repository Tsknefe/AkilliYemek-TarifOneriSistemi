using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AkilliYemekTarifOneriSistemi.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace AkilliYemekTarifOneriSistemi.Tests;

public sealed class AppFactory : WebApplicationFactory<Program>
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"porsiyon-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_db};Pooling=False");
        builder.UseSetting("HttpsRedirect", "false");
        builder.UseSetting("Gemini:ApiKey", "");
        builder.UseSetting("Photos:Download", "false");
        builder.UseSetting("Prices:HalBaseUrl", "http://127.0.0.1:9/");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (File.Exists(_db)) File.Delete(_db);
    }

    public async Task<HttpClient> SignInAsync(string email)
    {
        var http = CreateClient();
        var body = new { email, password = "Deneme1234" };
        (await http.PostAsJsonAsync("/api/v1/auth/register", body)).EnsureSuccessStatusCode();
        var login = await http.PostAsJsonAsync("/api/v1/auth/login", body);
        var token = (await login.Content.ReadFromJsonAsync<JsonNode>())!["accessToken"]!.GetValue<string>();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }
}

public class ApiTests : IClassFixture<AppFactory>
{
    private readonly AppFactory _app;
    public ApiTests(AppFactory app) => _app = app;

    private static async Task<JsonNode> Get(HttpClient http, string url) => (await http.GetFromJsonAsync<JsonNode>(url))!;

    [Theory]
    [InlineData("GET", "/api/v1/recipes")]
    [InlineData("POST", "/api/v1/plans")]
    [InlineData("DELETE", "/api/v1/plans/1")]
    [InlineData("POST", "/api/v1/recommendations")]
    public async Task Giris_yapmadan_api_kullanilamaz(string method, string url)
    {
        var response = await _app.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), url) { Content = JsonContent.Create(new { }) });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("DELETE", "/api/RecipeApi/1")]
    [InlineData("POST", "/Ingredients/Delete/1")]
    [InlineData("GET", "/swagger/index.html")]
    public async Task Eski_acik_uclar_kapali(string method, string url)
    {
        var response = await _app.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), url));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("/Admin")]
    [InlineData("/AdminRecipes")]
    [InlineData("/WeeklyPlans")]
    public async Task Korumali_sayfalar_girise_yonlendirir(string url)
    {
        var http = _app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await http.GetAsync(url);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Sut_alerjisi_oneride_ve_planda_uygulanir()
    {
        var http = await _app.SignInAsync("sut@test.com");
        var milk = (await Get(http, "/api/v1/ingredients?q=yogurt")).AsArray().Single(i => i!["name"]!.GetValue<string>() == "Yoğurt")!["id"]!.GetValue<int>();
        (await http.PutAsync($"/api/v1/profile/allergies/{milk}", null)).EnsureSuccessStatusCode();

        var set = (await (await http.PostAsJsonAsync("/api/v1/recommendations", new { top = 50 })).Content.ReadFromJsonAsync<JsonNode>())!;
        Assert.True(set["excludedForSafety"]!.GetValue<int>() > 0);
        Assert.NotEmpty(set["items"]!.AsArray());
        foreach (var item in set["items"]!.AsArray())
            await AssertNoMilk(http, item!["recipe"]!["id"]!.GetValue<int>());

        var created = await http.PostAsJsonAsync("/api/v1/plans", new { withSnack = true });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var plan = (await created.Content.ReadFromJsonAsync<JsonNode>())!;
        foreach (var id in plan["days"]!.AsArray().SelectMany(d => d!["meals"]!.AsArray()).Select(m => m!["recipeId"]!.GetValue<int>()).Distinct())
            await AssertNoMilk(http, id);
    }

    private static async Task AssertNoMilk(HttpClient http, int recipeId)
    {
        var allergens = (await Get(http, $"/api/v1/recipes/{recipeId}"))["allergens"]!.AsArray().Select(a => a!.GetValue<string>());
        Assert.DoesNotContain("Süt ve süt ürünleri", allergens);
    }

    [Fact]
    public async Task Plan_uretilir_degistirilir_ve_alisveris_listesi_dolar()
    {
        var http = await _app.SignInAsync("plan@test.com");
        var plan = (await (await http.PostAsJsonAsync("/api/v1/plans", new { persons = 2 })).Content.ReadFromJsonAsync<JsonNode>())!;
        var target = plan["targetCalories"]!.GetValue<int>();
        var days = plan["days"]!.AsArray();
        Assert.Equal(7, days.Count);
        foreach (var d in days) Assert.InRange(d!["calories"]!.GetValue<int>(), target * 0.88, target * 1.12);

        var meal = days[0]!["meals"]![1]!;
        var swapped = (await (await http.PostAsync($"/api/v1/plans/items/{meal["itemId"]}/swap", null)).Content.ReadFromJsonAsync<JsonNode>())!;
        Assert.NotEqual(meal["recipeId"]!.GetValue<int>(), swapped["days"]![0]!["meals"]![1]!["recipeId"]!.GetValue<int>());

        var shopping = (await Get(http, $"/api/v1/plans/{plan["id"]}/shopping")).AsArray();
        Assert.NotEmpty(shopping);
        Assert.All(shopping, s => Assert.False(s!["amount"]!.GetValue<string>().StartsWith("0 ")));
    }

    [Fact]
    public async Task Baska_kullanicinin_plani_gorulemez()
    {
        var a = await _app.SignInAsync("a@test.com");
        var b = await _app.SignInAsync("b@test.com");
        var plan = (await (await a.PostAsJsonAsync("/api/v1/plans", new { })).Content.ReadFromJsonAsync<JsonNode>())!;
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/v1/plans/{plan["id"]}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.DeleteAsync($"/api/v1/plans/{plan["id"]}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PostAsync($"/api/v1/plans/items/{plan["days"]![0]!["meals"]![0]!["itemId"]}/swap", null)).StatusCode);
    }

    [Fact]
    public async Task Asistan_anahtarsiz_calisir_ve_ikame_alerjiye_uyar()
    {
        var http = await _app.SignInAsync("asistan@test.com");
        var r = (await (await http.PostAsJsonAsync("/api/v1/assistant", new { text = "domates ve yumurta var, 25 dk" })).Content.ReadFromJsonAsync<JsonNode>())!;
        Assert.False(r["usedAi"]!.GetValue<bool>());
        Assert.Equal(25, r["maxMinutes"]!.GetValue<int>());
        Assert.True(r["ingredients"]!.AsArray().Count >= 2);

        var profile = (await Get(http, "/api/v1/profile"))["profile"]!;
        profile["allergenGroups"] = new JsonArray("Gluten");
        (await http.PutAsJsonAsync("/api/v1/profile", profile)).EnsureSuccessStatusCode();

        var recipe = (await Get(http, "/api/v1/recipes?q=sutlac")).AsArray().Single()!["id"]!.GetValue<int>();
        var milk = (await Get(http, $"/api/v1/recipes/{recipe}"))["ingredients"]!.AsArray().Single(i => i!["name"]!.GetValue<string>() == "Süt")!["ingredientId"];
        var subs = await Get(http, $"/api/v1/recipes/{recipe}/substitutes/{milk}");
        var names = subs["items"]!.AsArray().Select(i => i!["name"]!.GetValue<string>()).ToList();
        Assert.Contains("Badem sütü", names);
        Assert.DoesNotContain("Yulaf sütü", names);
        Assert.Equal(1, subs["rejected"]!.GetValue<int>());
    }

    [Fact]
    public void Demo_verisi_tamamen_siniflandirilir()
    {
        using var scope = _app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.True(db.Recipes.Count() >= 24);
        Assert.Empty(db.Ingredients.Where(i => !i.IsClassified).Select(i => i.Name).ToList());
        Assert.Empty(db.RecipeIngredients.Where(r => r.CalculatedGrams <= 0).Select(r => r.Ingredient.Name + " " + r.Unit).ToList());
    }

    [Fact]
    public async Task Alisveris_listesi_market_fiyatlarini_ucuzdan_pahaliya_verir()
    {
        var http = await _app.SignInAsync("fiyat@test.com");
        var plan = (await (await http.PostAsJsonAsync("/api/v1/plans", new { persons = 1 })).Content.ReadFromJsonAsync<JsonNode>())!;
        var url = $"/api/v1/plans/{plan["id"]}/shopping";
        var item = (await Get(http, url)).AsArray().First(i => i!["aisle"]!.GetValue<string>() == "Sebze")!;
        var id = item["ingredientId"]!.GetValue<int>();
        Assert.Null(item["bestPrice"]);
        Assert.Empty(item["offers"]!.AsArray());

        using var scope = _app.Services.CreateScope();
        var prices = scope.ServiceProvider.GetRequiredService<AkilliYemekTarifOneriSistemi.Services.Interfaces.IPriceService>();
        Assert.Null(await prices.AddAsync("biri", id, "BİM", 40, 0, "tarti"));
        Assert.Null(await prices.AddAsync("oteki", id, "ŞOK", 50, 0, "tarti"));
        Assert.NotNull(await prices.AddAsync("biri", id, "Olmayan market", 40, 0, "tarti"));
        Assert.NotNull(await prices.AddAsync("biri", id, "Migros", 4000, 0, "tarti"));
        Assert.NotNull(await prices.AddAsync("biri", id, "Migros", 40, 0, "g"));

        // Başkasının fiyatı silinemez.
        var row = (await prices.HistoryAsync(id)).Single(p => p.UserId == "biri");
        await prices.RemoveAsync("oteki", row.Id);
        Assert.Equal(2, (await prices.HistoryAsync(id)).Count);

        item = (await Get(http, url)).AsArray().First(i => i!["ingredientId"]!.GetValue<int>() == id)!;
        Assert.StartsWith("En ucuz BİM", item["bestPrice"]!.GetValue<string>());
        Assert.Equal(new[] { "BİM", "ŞOK" }, item["offers"]!.AsArray().Select(o => o!["market"]!.GetValue<string>()));

        // Mobil uygulama aynı yerden fiyat ekler.
        Assert.Contains("Migros", (await Get(http, "/api/v1/prices/markets")).AsArray().Select(m => m!.GetValue<string>()));
        var added = await http.PostAsJsonAsync("/api/v1/prices", new { ingredientId = id, market = "Migros", price = 30, amount = 1, unit = "tarti" });
        Assert.Equal(System.Net.HttpStatusCode.NoContent, added.StatusCode);
        var wrong = await http.PostAsJsonAsync("/api/v1/prices", new { ingredientId = id, market = "Migros", price = 3000, amount = 1, unit = "tarti" });
        Assert.Equal(System.Net.HttpStatusCode.UnprocessableEntity, wrong.StatusCode);
        item = (await Get(http, url)).AsArray().First(i => i!["ingredientId"]!.GetValue<int>() == id)!;
        Assert.StartsWith("En ucuz Migros", item["bestPrice"]!.GetValue<string>());
    }
}
