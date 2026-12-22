using System.ComponentModel.DataAnnotations;

namespace AkilliYemekTarifOneriSistemi.Models
{
    /// Yönetim panelinden açılıp kapatılan özellik. Kaydı olmayan özellik kapalıdır.
    public class SiteSwitch
    {
        public const string WebSearch = "internet-aramasi";

        [Key, StringLength(50)] public string Name { get; set; } = string.Empty;
        public bool On { get; set; }
    }
}
