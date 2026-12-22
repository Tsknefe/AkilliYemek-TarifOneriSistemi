using System.Globalization;
using System.Text;

namespace AkilliYemekTarifOneriSistemi.Domain
{
    public static class TurkishText
    {
        private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        private static readonly HashSet<string> Suffixes = new()
        {
            "i", "u", "si", "su", "yi", "yu", "li", "lu", "lar", "ler", "lari", "leri", "larin", "lerin",
            "in", "un", "nin", "nun", "a", "e", "ya", "ye", "da", "de", "ta", "te", "dan", "den", "tan", "ten",
            "la", "le", "yla", "yle", "im", "um", "m", "imiz", "umuz", "larim", "lerim", "mi", "lik", "luk"
        };

        public static string Fold(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "";

            var sb = new StringBuilder(value.Length);
            foreach (var c in value.Trim().ToLower(Tr))
            {
                sb.Append(c switch
                {
                    'ı' or 'î' => 'i',
                    'ş' => 's',
                    'ğ' => 'g',
                    'ç' => 'c',
                    'ö' => 'o',
                    'ü' or 'û' => 'u',
                    'â' => 'a',
                    _ => c
                });
            }
            return sb.ToString();
        }

        public static List<string> Tokens(string? value)
        {
            var folded = Fold(value);
            var tokens = new List<string>();
            var sb = new StringBuilder();
            foreach (var c in folded)
            {
                if (char.IsLetter(c)) sb.Append(c);
                else if (sb.Length > 0) { tokens.Add(sb.ToString()); sb.Clear(); }
            }
            if (sb.Length > 0) tokens.Add(sb.ToString());
            return tokens;
        }

        public static bool SameWord(string token, string stem)
        {
            if (token == stem) return true;
            if (stem.Length < 2) return false;

            if (token.Length > stem.Length && token.StartsWith(stem, StringComparison.Ordinal)
                && Suffixes.Contains(token[stem.Length..]))
                return true;

            var softened = Soften(stem);
            return softened != null
                && token.Length > softened.Length
                && token.StartsWith(softened, StringComparison.Ordinal)
                && Suffixes.Contains(token[softened.Length..]);
        }

        private static string? Soften(string stem)
        {
            if (stem.Length < 4) return null;
            return stem[^1] switch
            {
                'k' => stem[..^1] + "g",
                'p' => stem[..^1] + "b",
                't' => stem[..^1] + "d",
                _ => null
            };
        }

        public static string Capitalize(string value) =>
            value.Length == 0 ? value : char.ToUpper(value[0], Tr) + value[1..];
    }
}
