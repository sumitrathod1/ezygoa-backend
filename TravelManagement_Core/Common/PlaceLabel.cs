using System.Text.RegularExpressions;

namespace TravelManagement.Core.Common
{
    /// <summary>
    /// Short, readable place names for customer documents. Addresses picked from Google Maps
    /// are full postal addresses ("The Ark Comforts, Colomb Beach, Palolem, Canacona, Goa
    /// 403702") and filled three lines per trip on an invoice. Keeps the place's own name and
    /// its area: "The Ark Comforts, Palolem". Drivers still get the full address.
    /// </summary>
    public static class PlaceLabel
    {
        /// <summary>Well-known Goa areas, used with the organisation's own saved places.</summary>
        public static readonly string[] GoaAreas =
        {
            "Arambol", "Mandrem", "Ashvem", "Morjim", "Siolim", "Vagator", "Chapora", "Anjuna", "Assagao", "Baga",
            "Calangute", "Candolim", "Sinquerim", "Arpora", "Saligao", "Parra", "Mapusa", "Guirim", "Porvorim",
            "Nerul", "Reis Magos", "Panjim", "Panaji", "Miramar", "Dona Paula", "Taleigao", "Bambolim", "Old Goa",
            "Ponda", "Vasco", "Vasco da Gama", "Bogmalo", "Dabolim", "Cansaulim", "Arossim", "Utorda", "Majorda",
            "Betalbatim", "Colva", "Benaulim", "Varca", "Cavelossim", "Mobor", "Margao", "Madgaon", "Agonda",
            "Palolem", "Patnem", "Rajbag", "Galgibaga", "Cola", "Pernem", "Mopa", "Thivim", "Karmali", "Tivim",
        };

        private static readonly Regex Pin = new(@"\b\d{6}\b", RegexOptions.Compiled);
        private static readonly HashSet<string> Noise = new(StringComparer.OrdinalIgnoreCase) { "goa", "india", "" };

        /// <summary>"Hotel X, Street, Area, Taluka, Goa 403xxx" → "Hotel X, Area". Short inputs pass through.</summary>
        public static string Short(string? address, IEnumerable<string>? knownAreas = null)
        {
            if (string.IsNullOrWhiteSpace(address)) return string.Empty;

            var parts = new List<string>();
            foreach (var raw in address.Split(','))
            {
                var p = Pin.Replace(raw, "").Trim();
                if (Noise.Contains(p)) continue;
                if (parts.Any(x => x.Equals(p, StringComparison.OrdinalIgnoreCase))) continue;   // "Dabolim, Dabolim"
                parts.Add(p);
            }
            if (parts.Count == 0) return address.Trim();

            var name = parts[0];
            if (parts.Count == 1) return Clip(name);

            var areas = (knownAreas ?? Enumerable.Empty<string>()).Concat(GoaAreas)
                .Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()).ToList();
            var rest = parts.Skip(1).ToList();

            // An area the place sits in: exactly a known area first ("Mandrem"), then one that
            // mentions it ("Ashvem Beach"); otherwise the part right after the name
            var area = rest.FirstOrDefault(p => areas.Any(a => p.Equals(a, StringComparison.OrdinalIgnoreCase)))
                    ?? rest.FirstOrDefault(p => areas.Any(a => Mentions(p, a)))
                    ?? rest[0];

            // "Dabolim Airport" already says where it is
            if (Mentions(name, area) || areas.Any(a => Mentions(name, a) && Mentions(area, a)))
                return Clip(name);
            return Clip($"{name}, {area}");
        }

        /// <summary>"A → B", or "A (return trip)" when it starts and ends at the same place.</summary>
        public static string Route(string? from, string? to, IEnumerable<string>? knownAreas = null)
        {
            var a = Short(from, knownAreas);
            var b = Short(to, knownAreas);
            if (a.Length == 0 && b.Length == 0) return "—";
            if (a.Equals(b, StringComparison.OrdinalIgnoreCase)) return $"{a} (return trip)";
            return $"{(a.Length > 0 ? a : "—")}  →  {(b.Length > 0 ? b : "—")}";
        }

        private static bool Mentions(string text, string word) =>
            Regex.IsMatch(text, $@"\b{Regex.Escape(word)}\b", RegexOptions.IgnoreCase);

        private static string Clip(string s, int max = 45)
        {
            if (s.Length <= max) return s;
            var cut = s.LastIndexOf(' ', max - 1);
            return (cut > 20 ? s[..cut] : s[..(max - 1)]).TrimEnd(',', ' ') + "…";
        }
    }
}
