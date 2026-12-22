using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Ai;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public interface IWebSearchSwitch
    {
        bool HasKey { get; }
        /// Anahtar varsa ve yönetici açtıysa true.
        Task<bool> IsOnAsync();
        Task SetAsync(bool on);
    }

    public class WebSearchSwitch(ApplicationDbContext db, IWebSearch web) : IWebSearchSwitch
    {
        public bool HasKey => web.IsConfigured;

        public async Task<bool> IsOnAsync() => HasKey && await db.SiteSwitches.AnyAsync(s => s.Name == SiteSwitch.WebSearch && s.On);

        public async Task SetAsync(bool on)
        {
            var row = await db.SiteSwitches.FindAsync(SiteSwitch.WebSearch);
            if (row == null) db.SiteSwitches.Add(row = new SiteSwitch { Name = SiteSwitch.WebSearch });
            row.On = on;
            await db.SaveChangesAsync();
        }
    }
}
