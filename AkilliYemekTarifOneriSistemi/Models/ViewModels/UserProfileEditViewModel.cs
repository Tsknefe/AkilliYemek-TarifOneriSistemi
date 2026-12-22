using System.ComponentModel.DataAnnotations;

namespace AkilliYemekTarifOneriSistemi.Models.ViewModels
{
    public class UserProfileEditViewModel
    {
        [Range(13, 120, ErrorMessage = "Yaş 13-120 arasında olmalı")]
        public int Age { get; set; }

        [Range(100, 250, ErrorMessage = "Boy 100-250 cm arasında olmalı")]
        public double HeightCm { get; set; }

        [Range(25, 400, ErrorMessage = "Kilo 25-400 kg arasında olmalı")]
        public double WeightKg { get; set; }

        [Required] public string Gender { get; set; } = "Male";
        [Required] public string ActivityLevel { get; set; } = "sedentary";
        [Required] public string Goal { get; set; } = "Maintain";
        [Required] public string DietType { get; set; } = "normal";

        [Range(1, 12, ErrorMessage = "Kişi sayısı 1-12 arasında olmalı")]
        public int HouseholdSize { get; set; } = 1;
    }
}
