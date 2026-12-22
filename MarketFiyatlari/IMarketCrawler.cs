namespace MarketFiyatlari
{
    public sealed record MarketProduct(string Name, string Market, decimal Price, DateTime SeenAt);

    /// Bir marketin fiyatlarını okuyan toplayıcı. Yeni market eklemek için bu arayüzü uygulayan bir sınıf yazmak yeterlidir.
    public interface IMarketCrawler
    {
        string Market { get; }

        /// Fiyatın okunduğu yer. Marketin kendi sitesi değilse ekranda bu ad kaynak olarak gösterilir.
        string Source { get; }
        Uri Site { get; }
        IReadOnlyList<string> Aisles { get; }

        /// Site okumaya izin vermiyorsa MarketCrawlException atar. Her okumadan önce bir kez çağrılır.
        Task PrepareAsync(CancellationToken ct);

        Task<List<MarketProduct>> ReadAisleAsync(string aisle, CancellationToken ct);
    }

    /// Okuma durdu. Wait, yeniden denemeden önce beklenecek süredir.
    public sealed class MarketCrawlException(string message, TimeSpan wait) : Exception(message)
    {
        public TimeSpan Wait { get; } = wait;
    }

    public sealed class CrawlOptions
    {
        public bool Enabled { get; set; } = true;
        public double RefreshHours { get; set; } = 6;
        public double PauseSeconds { get; set; } = 3;
        public int MaxPagesPerAisle { get; set; } = 25;
        public string SokUrl { get; set; } = "https://www.sokmarket.com.tr/";

        /// Diğer zincirler hepsihal.com üzerinden gelir. Satırların çoğu TÜBİTAK'ın marketfiyati.org.tr verisidir ve yazılı izin ister, izin alınmadan açma.
        public bool HepsiHal { get; set; }
        public string HepsiHalUrl { get; set; } = "https://hepsihal.com/";
    }
}
