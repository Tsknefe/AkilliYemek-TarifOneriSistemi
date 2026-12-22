using System.Xml.Linq;
using AkilliYemekTarifOneriSistemi.Art;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AkilliYemekTarifOneriSistemi.Tests;

public class ArtTests : IClassFixture<AppFactory>
{
    private readonly AppFactory _app;
    public ArtTests(AppFactory app) => _app = app;

    [Fact]
    public void Butun_tarifler_gecerli_ve_degismeyen_cizim_uretir()
    {
        using var scope = _app.Services.CreateScope();
        var recipes = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Recipes
            .Include(r => r.Category).Include(r => r.RecipeIngredients).ThenInclude(i => i.Ingredient).ToList();
        foreach (var r in recipes)
        {
            var svg = DishArtist.Draw(r, true);
            XDocument.Parse(svg);
            Assert.Equal(svg, DishArtist.Draw(r, true));
            Assert.True(svg.Length < 90_000, r.Title);
        }
    }

    [Fact]
    public void Malzemesiz_tarif_de_cizilir_ve_baslik_cizime_sizmaz()
    {
        var svg = DishArtist.Draw(new Recipe { Id = 7, Title = "<script>alert(1)</script>" });
        XDocument.Parse(svg);
        Assert.DoesNotContain("script", svg);
    }

    [Fact]
    public void Her_malzemenin_simgesi_var()
    {
        foreach (var item in IngredientCatalog.Items) Assert.True(Sprites.Exists(Sprites.Key(item)), item.Name);
        foreach (var key in Sprites.Keys) XDocument.Parse(Sprites.Icon(key));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Recipes")]
    [InlineData("/Recipes/Details/1")]
    [InlineData("/Recommendations?i=1")]
    [InlineData("/gorsel/tarif/1.svg")]
    [InlineData("/gorsel/malzeme/domates.svg")]
    [InlineData("/Identity/Account/Login")]
    public async Task Herkese_acik_sayfalar_acilir(string url) =>
        (await _app.CreateClient().GetAsync(url)).EnsureSuccessStatusCode();
}
