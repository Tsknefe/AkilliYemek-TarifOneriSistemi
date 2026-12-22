using System.Globalization;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public static class PlanPdf
    {
        private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
        private const string Bordo = "#7A1420";

        public static byte[] Render(WeeklyPlan plan, List<ShoppingListItem> shopping)
        {
            var meals = Meals.All.Where(m => plan.Items.Any(i => i.MealType == m)).ToArray();
            if (meals.Length == 0) meals = Meals.Main;

            return Document.Create(doc =>
            {
                doc.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(28);
                    page.DefaultTextStyle(t => t.FontSize(10));
                    page.Header().PaddingBottom(12).Column(c =>
                    {
                        c.Item().Text(plan.Title ?? "Haftalık plan").FontSize(20).Bold().FontColor(Bordo);
                        c.Item().Text($"{plan.StartDate.ToString("d MMMM", Tr)} – {plan.StartDate.AddDays(6).ToString("d MMMM yyyy", Tr)}, {plan.Persons} kişi");
                    });
                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(90);
                            foreach (var _ in meals) c.RelativeColumn();
                            c.ConstantColumn(60);
                        });
                        table.Header(h =>
                        {
                            foreach (var title in meals.Prepend("Gün").Append("Toplam"))
                                h.Cell().Background(Bordo).Padding(6).Text(title).FontColor(Colors.White).Bold();
                        });
                        for (var d = 0; d < 7; d++)
                        {
                            var date = plan.StartDate.Date.AddDays(d);
                            var items = plan.Items.Where(i => i.DayOfWeek == date.DayOfWeek).ToList();
                            Cell(table).Text(date.ToString("d MMM dddd", Tr)).Bold();
                            foreach (var meal in meals)
                            {
                                var item = items.FirstOrDefault(i => i.MealType == meal);
                                Cell(table).Text(item == null ? "" : item.Recipe.Title + (item.Portions == 1 ? "" : $" ({item.Portions:0.#} porsiyon)"));
                            }
                            var kcal = items.Sum(i => (i.Recipe.PerServing()?.Calories ?? 0) * (double)i.Portions);
                            Cell(table).Text(kcal > 0 ? $"{kcal:0} kcal" : "");
                        }
                    });
                });
                doc.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(28);
                    page.DefaultTextStyle(t => t.FontSize(10));
                    page.Header().PaddingBottom(10).Text("Alışveriş listesi").FontSize(20).Bold().FontColor(Bordo);
                    page.Content().MultiColumn(columns =>
                    {
                        columns.Columns(2);
                        columns.Spacing(24);
                        columns.Content().Column(c =>
                        {
                            foreach (var aisle in shopping.GroupBy(s => s.Aisle))
                            {
                                c.Item().PaddingTop(8).Text(aisle.Key).Bold().FontColor(Bordo);
                                foreach (var s in aisle)
                                    c.Item().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3).Row(r =>
                                    {
                                        r.RelativeItem().Text(s.IngredientName);
                                        r.AutoItem().Text(s.DisplayText);
                                    });
                            }
                        });
                    });
                });
            }).GeneratePdf();
        }

        private static IContainer Cell(TableDescriptor table) =>
            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(6);
    }
}
