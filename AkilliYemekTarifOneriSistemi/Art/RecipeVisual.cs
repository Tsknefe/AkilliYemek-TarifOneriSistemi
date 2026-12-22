using System.Buffers.Binary;
using System.Collections.Concurrent;
using AkilliYemekTarifOneriSistemi.Data.Seed;
using AkilliYemekTarifOneriSistemi.Models;

namespace AkilliYemekTarifOneriSistemi.Art
{
    public sealed record DishVisual(int Id, string? Photo, string Drawing)
    {
        public RecipePhoto? Credit => RecipePhotos.Of(Photo);
        public string Image => Photo ?? Drawing;
        public string Kind => Photo == null ? "tabak" : "foto";
        public string? Focus => Credit is { } c ? $"object-position:{c.Focus}" : null;

        public string Style
        {
            get
            {
                var (bg, deep) = DishArtist.Cloth(Id);
                return $"--ortu:{bg};--ortu-koyu:{deep};--ortu-yazi:{DishArtist.Ink(Id)}";
            }
        }
    }

    /// Net bir fotoğraf varsa onu, yoksa çizimi seçer.
    public static class RecipeVisual
    {
        private const int MinPhotoWidth = 640;
        private static readonly ConcurrentDictionary<string, bool> Sharp = new();
        private static string _webRoot = "";

        public static void Initialize(string webRoot) => _webRoot = webRoot;

        public static DishVisual Of(Recipe r)
        {
            var version = r.RecipeIngredients.Aggregate(r.Title.Length, (h, i) => unchecked(h * 31 + i.IngredientId)) & 0xFFFFFF;
            return new DishVisual(r.Id, Photo(r.ImageUrl), $"/gorsel/tarif/{r.Id}.svg?v={version}");
        }

        public static string Url(Recipe r) => Of(r) is { Photo: { } photo } ? photo : $"/gorsel/tarif/{r.Id}.svg?zemin=true";

        private static string? Photo(string? url)
        {
            if (string.IsNullOrWhiteSpace(url) || url.Contains("via.placeholder.com")) return null;
            if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return url;
            if (Sharp.TryGetValue(url, out var known)) return known ? url : null;
            if (!IsSharp(url)) return null;   // eksik dosya sonradan inebilir, olumsuz sonuç saklanmaz
            Sharp[url] = true;
            return url;
        }

        private static bool IsSharp(string url)
        {
            try
            {
                var root = Path.GetFullPath(_webRoot);
                var path = Path.GetFullPath(Path.Combine(root, url.TrimStart('/')));
                if (!path.StartsWith(root, StringComparison.Ordinal) || !File.Exists(path)) return false;
                using var file = File.OpenRead(path);
                return Width(file) is not { } width || width >= MinPhotoWidth;
            }
            catch (IOException)
            {
                return false;
            }
        }

        public static int? Width(Stream s)
        {
            var b = new byte[24];
            if (s.ReadAtLeast(b, 24, false) < 24) return 0;
            if (b[0] == 0x89 && b[1] == 0x50) return BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(16));
            if (b[0] != 0xFF || b[1] != 0xD8) return null;

            s.Position = 2;
            while (true)
            {
                if (s.ReadByte() != 0xFF) return null;
                int marker;
                do marker = s.ReadByte(); while (marker == 0xFF);
                if (marker < 0 || s.ReadAtLeast(b.AsSpan(0, 2), 2, false) < 2) return null;
                var length = BinaryPrimitives.ReadUInt16BigEndian(b);
                if (marker is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
                    return s.ReadAtLeast(b.AsSpan(0, 5), 5, false) < 5 ? null : BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(3));
                s.Position += length - 2;
            }
        }
    }
}
