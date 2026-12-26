using System.Collections.Generic;
using UnityEngine;

namespace RiskAI
{
    public enum BorderKind { Woods, River, Mountains }

    /// <summary>
    /// What a country border looks like on the imported maps. Every border of the shared
    /// <see cref="TerritoryField"/> gets a natural feature: the real river or range between the two
    /// countries where there is one, scattered woods otherwise. Presentation and gentle relief only:
    /// rivers are shallow fords painted on the ground, and trees never block pathing.
    /// </summary>
    public static class NaturalBorders
    {
        /// <summary>One field-cell step across a border: its midpoint and the countries on both sides.</summary>
        public readonly struct Point
        {
            public readonly Vector2 Position, Across;
            public readonly BorderKind Kind;
            public Point(Vector2 position, Vector2 across, BorderKind kind) { Position = position; Across = across; Kind = kind; }
        }

        static readonly string[] Rivers =
        {
            "France|Germany", "Switzerland|Germany",                               // Rhine
            "Belgium|Netherlands",                                                 // Meuse and Scheldt
            "Germany|Poland",                                                      // Oder and Neisse
            "Austria|Germany",                                                     // Inn and Salzach
            "Slovakia|Hungary", "Croatia|Serbia", "Romania|Bulgaria", "Romania|Serbia", // Danube
            "Hungary|Croatia",                                                     // Drava
            "Croatia|Bosnia-Herzegovina",                                          // Sava
            "Bosnia-Herzegovina|Serbia",                                           // Drina
            "Romania|Moldova", "Ukraine|Moldova",                                  // Prut and Dniester
            "Poland|Belarus", "Poland|Ukraine",                                    // Bug
            "Belarus|Ukraine",                                                     // Pripyat
            "Lithuania|Kaliningrad", "Latvia|Belarus",                             // Neman and Daugava
            "Estonia|Northwestern District (Russia)",                              // Narva
            "Sweden|Finland",                                                      // Torne
            "Spain|Portugal",                                                      // Minho, Douro and Guadiana
            "Greece|Turkey", "Bulgaria|Turkey",                                    // Evros
            "Israel|Jordan", "Palestine|Jordan",                                   // Jordan
            "Turkey|Armenia", "Turkey|Syria",                                      // Aras and Euphrates
            "Ukraine|Southern District (Russia)",                                  // Donets
            "Southern District (Russia)|Volga District (Russia)", "Central District (Russia)|Volga District (Russia)", // Volga
        };
        static readonly string[] Ranges =
        {
            "France|Spain",                                                        // Pyrenees
            "France|Italy", "Switzerland|Italy", "Austria|Italy", "Austria|Slovenia", "Austria|Switzerland", "Slovenia|Italy", // Alps
            "France|Switzerland",                                                  // Jura
            "Czech Republic|Germany", "Czech Republic|Poland",                     // Ore Mountains and Sudetes
            "Slovakia|Poland", "Slovakia|Ukraine", "Slovakia|Czech Republic", "Romania|Ukraine", // Carpathians
            "Norway|Sweden", "Norway|Sami", "Sweden|Sami",                         // Scandinavian Mountains
            "Bosnia-Herzegovina|Montenegro", "Serbia|Montenegro", "Albania|Montenegro", "Albania|Serbia", // Dinaric Alps
            "Albania|North Macedonia", "Albania|Greece",                           // Korab and Pindus
            "Greece|North Macedonia", "Bulgaria|Greece", "Bulgaria|North Macedonia", // Rhodope and Rila
            "Bulgaria|Serbia", "Serbia|North Macedonia",                           // Balkan and Shar
            "Georgia|Southern District (Russia)", "Azerbaijan|Southern District (Russia)", // Caucasus
            "Georgia|Turkey", "Georgia|Armenia", "Georgia|Azerbaijan", "Armenia|Azerbaijan", // Lesser Caucasus
            "Lebanon|Syria",                                                       // Anti-Lebanon
            "Morocco|Algeria", "Algeria|Tunisia",                                  // Atlas
            "Volga District (Russia)|Siberia",                                     // Urals
            "England|Scotland",                                                    // Cheviot Hills
        };

        static TerritoryField cached;
        static List<Point> points;
        static BorderKind[] kinds;
        static byte[] tones;
        static int countries;

        /// <summary>Tones a country's ground can take; neighbours always differ where four allow it.</summary>
        public const int ToneCount = 4;

        public static BorderKind KindOf(int a, int b)
        {
            Ensure();
            return a < 0 || b < 0 || a >= countries || b >= countries ? BorderKind.Woods : kinds[a * countries + b];
        }
        public static IReadOnlyList<Point> Points { get { Ensure(); return points; } }
        /// <summary>Ground tone of a country, 0..<see cref="ToneCount"/>-1.</summary>
        public static int ToneOf(int country) { Ensure(); return country >= 0 && country < countries ? tones[country] : 0; }

        static void Ensure()
        {
            var field = TerritoryField.Current;
            if (cached == field) return;
            cached = field; countries = MapLayout.Countries.Length;
            kinds = new BorderKind[countries * countries];
            var index = new Dictionary<string, List<int>>();
            // New World holds two Georgias: a pair of names applies to every bearer, but only real neighbours have a border.
            for (int i = 0; i < countries; i++)
            {
                string name = MapLayout.Imported != null ? MapLayout.Imported.countries[i].name : MapLayout.Countries[i].Name;
                if (!index.TryGetValue(name, out var list)) index[name] = list = new List<int>();
                list.Add(i);
            }
            Mark(Rivers, BorderKind.River, index); Mark(Ranges, BorderKind.Mountains, index);
            points = new List<Point>();
            var shared = new int[countries * countries];
            for (int z = 0; z < field.Height; z++) for (int x = 0; x < field.Width; x++)
            {
                if (!field.IsLandCell(x, z)) continue;
                int a = field.CellCountry(x, z); if (a < 0) continue;
                for (int k = 0; k < 2; k++)
                {
                    int nx = x + (k == 0 ? 1 : 0), nz = z + k;
                    if (nx >= field.Width || nz >= field.Height || !field.IsLandCell(nx, nz)) continue;
                    int b = field.CellCountry(nx, nz); if (b < 0 || b == a) continue;
                    shared[a * countries + b]++; shared[b * countries + a]++;
                    Vector2 from = field.CellCenter(x, z), to = field.CellCenter(nx, nz);
                    points.Add(new Point((from + to) * .5f, (to - from).normalized, kinds[a * countries + b]));
                }
            }
            tones = AssignTones(shared, countries);
        }

        static void Mark(string[] pairs, BorderKind kind, Dictionary<string, List<int>> index)
        {
            foreach (string pair in pairs)
            {
                int split = pair.IndexOf('|');
                if (!index.TryGetValue(pair.Substring(0, split), out var first) || !index.TryGetValue(pair.Substring(split + 1), out var second)) continue;
                foreach (int a in first) foreach (int b in second) kinds[a * countries + b] = kinds[b * countries + a] = kind;
            }
        }

        /// <summary>
        /// Four-colours the border graph: countries with most neighbours choose first, then each one
        /// moves to the tone that shares the least border until nothing improves. Deterministic.
        /// </summary>
        public static byte[] AssignTones(int[] shared, int count)
        {
            var result = new byte[count]; var order = new int[count]; var degree = new int[count]; var assigned = new bool[count];
            for (int i = 0; i < count; i++) { order[i] = i; for (int j = 0; j < count; j++) if (shared[i * count + j] > 0) degree[i]++; }
            System.Array.Sort(order, (a, b) => degree[a] != degree[b] ? degree[b].CompareTo(degree[a]) : a.CompareTo(b));
            var cost = new int[ToneCount];
            for (int pass = 0; pass < 12; pass++)
            {
                bool changed = false;
                foreach (int i in order)
                {
                    System.Array.Clear(cost, 0, ToneCount);
                    for (int j = 0; j < count; j++) if (j != i && assigned[j]) cost[result[j]] += shared[i * count + j];
                    int best = assigned[i] ? result[i] : i % ToneCount;
                    for (int t = 0; t < ToneCount; t++) if (cost[t] < cost[best]) best = t;
                    if (assigned[i] && best == result[i]) continue;
                    result[i] = (byte)best; assigned[i] = true; changed = true;
                }
                if (!changed) break;
            }
            return result;
        }
    }
}
