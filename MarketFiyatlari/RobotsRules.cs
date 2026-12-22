using System.Text.RegularExpressions;

namespace MarketFiyatlari
{
    /// robots.txt kuralları. En uzun eşleşen kural geçerlidir, eşitlikte izin kazanır.
    public sealed class RobotsRules
    {
        private readonly List<(bool Allow, string Path)> _rules;
        private RobotsRules(List<(bool, string)> rules) => _rules = rules;

        public static RobotsRules Parse(string text, string agent)
        {
            var groups = new List<(List<string> Agents, List<(bool, string)> Rules)>();
            var naming = false;
            foreach (var raw in text.Split('\n'))
            {
                var parts = raw.Split('#')[0].Split(':', 2);
                if (parts.Length < 2) continue;
                var (key, value) = (parts[0].Trim().ToLowerInvariant(), parts[1].Trim());
                if (key == "user-agent")
                {
                    if (!naming) groups.Add((new(), new()));
                    groups[^1].Agents.Add(value.ToLowerInvariant());
                    naming = true;
                    continue;
                }
                if (key is not ("allow" or "disallow")) continue;
                naming = false;
                if (groups.Count > 0 && value.Length > 0) groups[^1].Rules.Add((key == "allow", value));
            }
            var name = agent.ToLowerInvariant();
            var own = groups.Where(g => g.Agents.Any(a => a != "*" && name.Contains(a))).ToList();
            return new((own.Count > 0 ? own : groups.Where(g => g.Agents.Contains("*"))).SelectMany(g => g.Rules).ToList());
        }

        public bool Allows(string pathAndQuery) => _rules.Where(r => Matches(r.Path, pathAndQuery))
            .OrderByDescending(r => r.Path.Length).ThenByDescending(r => r.Allow).Select(r => r.Allow).FirstOrDefault(true);

        private static bool Matches(string rule, string path)
        {
            var end = rule.EndsWith('$');
            var pattern = Regex.Escape(end ? rule[..^1] : rule).Replace(@"\*", ".*");
            return Regex.IsMatch(path, "^" + pattern + (end ? "$" : ""), RegexOptions.None, TimeSpan.FromSeconds(1));
        }
    }
}
