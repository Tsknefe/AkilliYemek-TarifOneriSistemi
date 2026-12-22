namespace AkilliYemekTarifOneriSistemi.Services
{
    public static class RecipeImages
    {
        public const long MaxBytes = 5 * 1024 * 1024;

        public static async Task<(string? Path, string? Error)> SaveAsync(IFormFile file, string webRoot)
        {
            if (file.Length > MaxBytes) return (null, "Görsel en fazla 5 MB olabilir.");

            await using var input = file.OpenReadStream();
            var head = new byte[12];
            var read = await input.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false);
            var extension = DetectExtension(head.AsSpan(0, read));
            if (extension == null) return (null, "Yalnızca JPG, PNG, WebP veya AVIF yükleyebilirsin.");

            var folder = Path.Combine(webRoot, "uploads", "recipes");
            Directory.CreateDirectory(folder);
            var name = Guid.NewGuid() + extension;

            await using var output = new FileStream(Path.Combine(folder, name), FileMode.CreateNew);
            await output.WriteAsync(head.AsMemory(0, read));
            await input.CopyToAsync(output);
            return ("/uploads/recipes/" + name, null);
        }

        public static string? DetectExtension(ReadOnlySpan<byte> h)
        {
            if (h.Length < 12) return null;
            if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ".jpg";
            if (h[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return ".png";
            if (h[..4].SequenceEqual("RIFF"u8) && h[8..12].SequenceEqual("WEBP"u8)) return ".webp";
            if (h[4..8].SequenceEqual("ftyp"u8) && (h[8..12].SequenceEqual("avif"u8) || h[8..12].SequenceEqual("avis"u8))) return ".avif";
            return null;
        }
    }
}
