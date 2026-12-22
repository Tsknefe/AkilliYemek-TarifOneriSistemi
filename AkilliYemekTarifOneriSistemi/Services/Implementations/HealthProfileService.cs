using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public class HealthProfileService : IHealthProfileService
    {
        private readonly ApplicationDbContext _context;

        public HealthProfileService(ApplicationDbContext context) => _context = context;

        public Task<UserProfile?> GetProfileAsync(string userId) =>
            _context.UserProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId);

        public async Task<UserProfile> GetOrCreateProfileAsync(string userId)
        {
            var profile = await _context.UserProfiles.FirstOrDefaultAsync(x => x.UserId == userId);
            if (profile != null) return profile;

            profile = new UserProfile
            {
                UserId = userId,
                Age = 25,
                HeightCm = 170,
                WeightKg = 70,
                Gender = "Male",
                ActivityLevel = "sedentary",
                Goal = "Maintain",
                DietType = "normal"
            };
            _context.UserProfiles.Add(profile);
            await _context.SaveChangesAsync();
            return profile;
        }

        public HealthSummary Summarize(UserProfile p)
        {
            var meters = p.HeightCm / 100.0;
            var bmi = Math.Round(p.WeightKg / (meters * meters), 1);
            var isAdult = p.Age >= 18;
            var isMale = TurkishText.Fold(p.Gender) is "male" or "erkek";

            var bmr = 10 * p.WeightKg + 6.25 * p.HeightCm - 5 * p.Age + (isMale ? 5 : -161);
            var maintenance = Math.Round(bmr * ActivityMultiplier(p.ActivityLevel));

            var target = maintenance;
            string? note = null;
            switch ((p.Goal ?? "").Trim().ToLowerInvariant())
            {
                case "lose" when !isAdult:
                    note = "18 yaş altında kalori açığı uygulanmaz. Kilo hedefin için bir doktora veya diyetisyene danış.";
                    break;
                case "lose" when bmi < 18.5:
                    note = "Vücut kitle indeksin düşük olduğu için kalori açığı uygulanmadı. Bir uzmana danışmanı öneririz.";
                    break;
                case "lose":
                    var floor = isMale ? 1500 : 1200;
                    target = Math.Max(Math.Min(maintenance, floor), maintenance - 300);
                    break;
                case "gain":
                    target = maintenance + 300;
                    break;
            }

            var category = !isAdult ? "18 yaş altı için yaşa özel değerlendirme gerekir"
                : bmi < 18.5 ? "Zayıf"
                : bmi < 25 ? "Normal"
                : bmi < 30 ? "Fazla kilolu"
                : "Obez";

            var macros = DietRules.Normalize(p.DietType) == "keto"
                ? new MacroTarget(target * 0.25 / 4, target * 0.68 / 9, target * 0.07 / 4)
                : new MacroTarget(target * 0.20 / 4, target * 0.32 / 9, target * 0.48 / 4);

            return new HealthSummary(bmi, category, maintenance, target, macros, note);
        }

        private static double ActivityMultiplier(string? level) => (level ?? "").Trim().ToLowerInvariant() switch
        {
            "light" => 1.375,
            "moderate" => 1.55,
            "active" => 1.725,
            "athlete" => 1.9,
            _ => 1.2
        };
    }
}
