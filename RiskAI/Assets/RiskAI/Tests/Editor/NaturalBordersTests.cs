using System.Linq;
using NUnit.Framework;
using RiskAI.Core;
using UnityEngine;

namespace RiskAI.Tests
{
    public sealed class NaturalBordersTests
    {
        ScenarioMap previous;
        [SetUp] public void Remember() => previous = MapLayout.Scenario;
        [TearDown] public void Restore() => MapLayout.Configure(previous);

        static int Country(string name)
        {
            int index = System.Array.FindIndex(MapLayout.Imported.countries, c => c.name == name);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), name);
            return index;
        }

        [Test]
        public void EuropeBordersFollowRealRiversAndRanges()
        {
            MapLayout.Configure(ScenarioMap.Europe);
            Assert.That(NaturalBorders.KindOf(Country("Germany"), Country("Poland")), Is.EqualTo(BorderKind.River));
            Assert.That(NaturalBorders.KindOf(Country("Poland"), Country("Germany")), Is.EqualTo(BorderKind.River));
            Assert.That(NaturalBorders.KindOf(Country("Spain"), Country("France")), Is.EqualTo(BorderKind.Mountains));
            Assert.That(NaturalBorders.KindOf(Country("Germany"), Country("Denmark")), Is.EqualTo(BorderKind.Woods));
            foreach (var kind in new[] { BorderKind.Woods, BorderKind.River, BorderKind.Mountains })
                Assert.That(NaturalBorders.Points.Count(p => p.Kind == kind), Is.GreaterThan(100), kind.ToString());
        }

        [TestCase(ScenarioMap.Europe)]
        [TestCase(ScenarioMap.NewWorld)]
        public void NeighbouringCountriesNeverShareTheirGroundTone(ScenarioMap map)
        {
            MapLayout.Configure(map);
            var field = TerritoryField.Current; int border = 0, equal = 0;
            for (int z = 0; z < field.Height; z++) for (int x = 1; x < field.Width; x++)
            {
                if (!field.IsLandCell(x, z) || !field.IsLandCell(x - 1, z)) continue;
                int a = field.CellCountry(x, z), b = field.CellCountry(x - 1, z);
                if (a == b) continue;
                border++; if (NaturalBorders.ToneOf(a) == NaturalBorders.ToneOf(b)) equal++;
            }
            Assert.That(border, Is.GreaterThan(200));
            Assert.That(equal, Is.LessThanOrEqualTo(border * .01f), "Four tones colour the map.");
        }

        [TestCase(ScenarioMap.Europe)]
        [TestCase(ScenarioMap.NewWorld)]
        public void BorderRangesRiseGentlyAwayFromCitiesCampsAndWater(ScenarioMap map)
        {
            // Load alone has no layout, so it lacks the border ranges.
            var before = ImportedMapData.Load(map); MapLayout.Configure(map); var after = MapLayout.Imported;
            float limit = Mathf.Tan(35 * Mathf.Deg2Rad) / Mathf.Sqrt(2) * after.cellSize + .001f;
            var lift = new float[after.heightSamples.Length];
            for (int i = 0; i < lift.Length; i++)
            {
                lift[i] = after.heightSamples[i] - before.heightSamples[i];
                Assert.That(lift[i], Is.GreaterThanOrEqualTo(0));
                if (after.landSamples[i] == 0) Assert.That(lift[i], Is.EqualTo(0));
            }
            for (int z = 1; z < after.height; z++) for (int x = 1; x < after.width; x++)
            {
                int i = z * after.width + x;
                foreach (int j in new[] { i - 1, i - after.width })
                    if (Mathf.Abs(lift[i] - lift[j]) > .001f && Mathf.Abs(after.heightSamples[i] - after.heightSamples[j]) > Mathf.Abs(before.heightSamples[i] - before.heightSamples[j]))
                        Assert.That(Mathf.Abs(after.heightSamples[i] - after.heightSamples[j]), Is.LessThanOrEqualTo(Mathf.Max(limit, Mathf.Abs(before.heightSamples[i] - before.heightSamples[j]) + limit)));
            }
            int raised = lift.Count(v => v > 1.5f);
            TestContext.WriteLine($"{map}: raised over 1.5 m {raised} vertices, highest {lift.Max():F2} m");
            Assert.That(raised, Is.GreaterThan(150), "The ranges must be visible.");
            foreach (var c in after.cities)
            {
                Assert.That(after.HeightAt(c.x, c.z), Is.EqualTo(before.HeightAt(c.x, c.z)).Within(.001f), c.id);
                Assert.That(after.HeightAt(c.claimX, c.claimZ), Is.EqualTo(before.HeightAt(c.claimX, c.claimZ)).Within(.001f), c.id);
            }
            foreach (var c in after.countries) Assert.That(after.HeightAt(c.x, c.z), Is.EqualTo(before.HeightAt(c.x, c.z)).Within(.001f), c.name);
        }
    }
}
