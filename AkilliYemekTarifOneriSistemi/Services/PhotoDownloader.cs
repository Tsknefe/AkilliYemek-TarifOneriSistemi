using System.Net;
using AkilliYemekTarifOneriSistemi.Art;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Data.Seed;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Services
{
    /// İlk açılışta örnek tariflerin fotoğraflarını arka planda indirir. İnen dosya bir daha istenmez, inene kadar çizim görünür.
    public class PhotoDownloader : BackgroundService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly IHttpClientFactory _http;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<PhotoDownloader> _logger;

        public PhotoDownloader(IServiceScopeFactory scopes, IHttpClientFactory http, IWebHostEnvironment env, ILogger<PhotoDownloader> logger)
        {
            _scopes = scopes;
            _http = http;
            _env = env;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            try
            {
                foreach (var photo in RecipePhotos.All) if (IsOnDisk(photo)) await UseAsync(photo, stop);

                var waiting = RecipePhotos.All.Where(p => !IsOnDisk(p)).ToList();
                if (waiting.Count == 0) return;
                _logger.LogInformation("{Count} tarif fotoğrafı Wikimedia Commons'tan indiriliyor.", waiting.Count);

                var done = 0;
                for (var round = 0; round < 10 && waiting.Count > 0; round++)
                {
                    var failed = new List<RecipePhoto>();
                    foreach (var photo in waiting)
                    {
                        var (ok, pause) = await DownloadAsync(photo, stop);
                        if (ok) { await UseAsync(photo, stop); done++; }
                        else failed.Add(photo);
                        await Task.Delay(pause, stop);
                    }
                    waiting = failed;
                    if (waiting.Count > 0 && round < 9) await Task.Delay(TimeSpan.FromSeconds(30), stop);
                }
                if (waiting.Count == 0) _logger.LogInformation("Bütün tarif fotoğrafları hazır.");
                else _logger.LogInformation("{Done} fotoğraf indirildi, {Left} tanesi sonraki açılışta yeniden denenecek.", done, waiting.Count);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DbUpdateException)
            {
                _logger.LogWarning("Tarif fotoğrafları kaydedilemedi: {Message}", ex.Message);
            }
        }

        private string FullPath(RecipePhoto p) => Path.Combine(_env.WebRootPath, p.Path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        private bool IsOnDisk(RecipePhoto p) => File.Exists(FullPath(p));

        private async Task<(bool Ok, TimeSpan Pause)> DownloadAsync(RecipePhoto photo, CancellationToken stop)
        {
            var normal = TimeSpan.FromSeconds(2);
            try
            {
                using var response = await _http.CreateClient("commons").GetAsync(photo.DownloadPath, stop);
                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    var wait = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(20);
                    return (false, wait > TimeSpan.FromMinutes(2) ? TimeSpan.FromMinutes(2) : wait);
                }
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("{Recipe} fotoğrafı alınamadı ({Status}).", photo.Recipe, (int)response.StatusCode);
                    return (false, normal);
                }

                var bytes = await response.Content.ReadAsByteArrayAsync(stop);
                if (bytes.Length < 5_000 || bytes[0] != 0xFF || bytes[1] != 0xD8) return (false, normal);

                var path = FullPath(photo);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var temporary = path + ".part";
                await File.WriteAllBytesAsync(temporary, bytes, stop);
                File.Move(temporary, path, true);
                return (true, normal);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException && !stop.IsCancellationRequested)
            {
                _logger.LogWarning("{Recipe} fotoğrafı alınamadı: {Message}", photo.Recipe, ex.Message);
                return (false, normal);
            }
        }

        /// Yalnızca net bir fotoğrafı olmayan tarife yazılır, yöneticinin yüklediği fotoğraf değişmez.
        private async Task UseAsync(RecipePhoto photo, CancellationToken stop)
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var recipes = await db.Recipes.Where(r => r.Title == photo.Recipe && (r.ImageUrl == null || r.ImageUrl != photo.Path)).ToListAsync(stop);
            foreach (var r in recipes.Where(r => RecipeVisual.Of(r).Photo == null)) r.ImageUrl = photo.Path;
            await db.SaveChangesAsync(stop);
        }
    }
}
