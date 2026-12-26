using System.Collections;
using System.Linq;
using NUnit.Framework;
using RiskAI.Core;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RiskAI.Tests
{
    public sealed class MapVariantTests
    {
        // Cuatro Riberas v0.34 rules, chosen per map (no shared constants with Las Marcas):
        // 44 cities in 11 countries, 2-5 cities each, at most one five-city country
        // (Bahía del Noroeste, the largest compact landmass with its bay island).
        const int RiverlandsCities = 44, RiverlandsCountries = 11;
        const int RiverlandsMinimumCitiesPerCountry = 2, RiverlandsMaximumCitiesPerCountry = 5, RiverlandsFiveCityCountries = 1;
        // Posts (cities and harbours) stand 22 world units apart; an island city and the pier
        // on its own island may be 18 (Cuatro Riberas keeps the plain 22-unit floor).
        const float RiverlandsPostSpacing = 22f, RiverlandsIslandPierSpacing = 18f;

        Scene scene, previous;
        BattleSession battle;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1;
            MapLayout.Configure(true);
            previous = SceneManager.GetActiveScene();
            scene = SceneManager.CreateScene("Expanded map");
            SceneManager.SetActiveScene(scene);
            BattleSession.ExpandedMapForNewMatch = true;
            new GameObject("Expanded map bootstrap").AddComponent<RiskBootstrap>();
            battle = BattleSession.Current;
            battle.AiEnabled = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ExpandedMapHasBalancedCountriesFlatPadsAndArchipelago()
        {
            Assert.That(MapLayout.IsExpanded, Is.True);
            Assert.That(MenuUi.MapTitle(MapLayout.Scenario), Is.EqualTo("CUATRO RIBERAS"));
            Assert.That(MapLayout.Towns.Length, Is.EqualTo(RiverlandsCities));
            Assert.That(MapLayout.Countries.Length, Is.EqualTo(RiverlandsCountries));
            var groups = new[]
            {
                new[] { "west-05", "west-06", "river-05", "isle-03" },
                new[] { "west-01", "west-07", "west-08", "river-01" },
                new[] { "river-02", "river-06", "river-03", "river-07" },
                new[] { "west-02", "west-09", "west-10", "west-03" },
                new[] { "west-11", "west-04", "west-13", "west-12", "isle-01" },
                new[] { "west-14", "river-04", "river-08", "isle-02" },
                new[] { "high-01", "high-05", "east-01", "east-05" },
                new[] { "high-02", "high-06", "east-02", "east-06" },
                new[] { "east-08", "east-04", "isle-05" },
                new[] { "high-08", "high-04", "high-09", "isle-04" },
                new[] { "high-07", "east-07", "high-03", "east-03" },
            };
            for (int country = 0; country < groups.Length; country++)
                Assert.That(MapLayout.Towns.Where(t => t.Country == country).Select(t => t.Id).OrderBy(id => id),
                    Is.EquivalentTo(groups[country].OrderBy(id => id)), MapLayout.Countries[country].Name + " keeps its authored city group.");
            Assert.That(groups.Count(g => g.Length == RiverlandsMaximumCitiesPerCountry), Is.LessThanOrEqualTo(RiverlandsFiveCityCountries),
                "Cuatro Riberas allows at most one five-city country.");
            // Own spacing rule: every pair of cities and harbours stands RiverlandsPostSpacing
            // world units apart (the island pier exception is explicit).
            var posts = MapLayout.Towns.Select(t => (Id: t.Id, Point: new Vector2(t.Position.x, t.Position.z), Island: IslandAt(t.Position))).ToList();
            for (int i = 0; i < MapLayout.MainlandHarborX.Length; i++) { var landing = MapLayout.MainlandHarborLanding(i); posts.Add(("harbor-" + i, new Vector2(landing.x, landing.z), -1)); }
            for (int i = 0; i < MapLayout.Islands.Length; i++) { var pier = MapLayout.IslandHarborLanding(i); posts.Add(("island-harbor-" + i, new Vector2(pier.x, pier.z), i)); }
            for (int i = 0; i < posts.Count; i++) for (int j = i + 1; j < posts.Count; j++)
            {
                bool ownPier = posts[i].Island >= 0 && posts[i].Island == posts[j].Island && (posts[i].Id.StartsWith("island-harbor") != posts[j].Id.StartsWith("island-harbor"));
                Assert.That(Vector2.Distance(posts[i].Point, posts[j].Point), Is.GreaterThanOrEqualTo(ownPier ? RiverlandsIslandPierSpacing : RiverlandsPostSpacing), posts[i].Id + " / " + posts[j].Id);
            }
            CountryCampTests.AssertCampsCentred(battle);
            Assert.That(MapLayout.Islands.Length, Is.EqualTo(3));
            Assert.That(NavalWorld.Current.Harbors.Count, Is.EqualTo(8));
            Assert.That(battle.Units.Count, Is.EqualTo(MapLayout.Towns.Length + NavalWorld.Current.Harbors.Count));
            Assert.That(battle.Towns.All(town => town.Defender && town.Defender.Kind == UnitKind.Archer && town.Defender.IsGarrison), Is.True);
            Assert.That(NavalWorld.Current.Harbors.All(harbor => harbor.Defender && harbor.Defender.Kind == UnitKind.Archer && harbor.Defender.IsGarrison), Is.True);
            Assert.That(battle.Towns.All(town=>town.VisualVariant==BuildingVariant.DetachedTown&&town.Defense.VisualVariant==BuildingVariant.DetachedTown),Is.True,"Custom maps retain detached town architecture.");
            Assert.That(battle.Towns.All(town=>new Vector2(town.Defense.transform.position.x-town.transform.position.x,town.Defense.transform.position.z-town.transform.position.z).magnitude>3.5f),Is.True);
            Assert.That(NavalWorld.Current.Harbors.All(harbor=>harbor.VisualVariant==BuildingVariant.PierHarbor&&harbor.Defense.VisualVariant==BuildingVariant.PierHarbor),Is.True,"Custom ports retain the authored pier family.");
            Assert.That(NavalWorld.Current.Harbors.All(harbor=>harbor.GetComponentsInChildren<Transform>().Any(item=>item.name=="Harbor pier")),Is.True);
            Assert.That(NavalWorld.Current.Harbors.All(harbor=>harbor.Defense.GetComponent<NavMeshObstacle>()!=null),Is.True,"Detached harbor towers keep their carving obstacle.");
            Assert.That(battle.Units.All(unit => unit.IsGarrison), Is.True);
            Assert.That(NavalWorld.Current.Ships, Is.Empty);
            Assert.That(MapLayout.HalfDepth, Is.EqualTo(112 * MapLayout.Spacing).Within(.001f));
            Assert.That(MapLayout.Coast(0), Is.EqualTo(70 * MapLayout.Spacing).Within(8 * MapLayout.Spacing));
            Assert.That(MapLayout.Towns.Count(t => t.Owner == 0), Is.EqualTo(10));
            Assert.That(MapLayout.Towns.Count(t => t.Owner == 1), Is.EqualTo(10));
            for (int country = 0; country < MapLayout.Countries.Length; country++)
            {
                var cities = MapLayout.Towns.Where(t => t.Country == country).ToArray();
                Assert.That(cities.Length, Is.InRange(RiverlandsMinimumCitiesPerCountry, RiverlandsMaximumCitiesPerCountry), "Each geographic country must retain its authored city group.");
                Assert.That(cities.All(t => t.Region == country), Is.True, "Expanded country and region indices must match.");
                for (int city = 1; city < cities.Length; city++)
                {
                    int previousIsland = IslandAt(cities[city - 1].Position);
                    int currentIsland = IslandAt(cities[city].Position);
                    if (previousIsland != currentIsland && (previousIsland >= 0 || currentIsland >= 0)) continue;
                    var path = new NavMeshPath();
                    Assert.That(NavMesh.CalculatePath(battle.Towns.First(t=>t.State.Id==cities[city-1].Id).Rally, battle.Towns.First(t=>t.State.Id==cities[city].Id).Rally, NavMesh.AllAreas, path), Is.True, cities[city].Name + " must have a route inside its country.");
                    Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete), cities[city].Name + " must have a complete route inside its country.");
                }
            }
            foreach (var city in MapLayout.Towns)
            {
                Assert.That(MapLayout.IsLand(city.Position.x, city.Position.z), Is.True, city.Name + " must be on an authored land pad.");
                Assert.That(Mathf.Abs(MapLayout.Height(city.Position.x + 1.4f, city.Position.z) - city.Position.y), Is.LessThan(.8f), city.Name + " has a steep east pad edge.");
                Assert.That(Mathf.Abs(MapLayout.Height(city.Position.x, city.Position.z + 1.4f) - city.Position.y), Is.LessThan(.8f), city.Name + " has a steep north pad edge.");
                Assert.That(NavMesh.SamplePosition(battle.Towns.First(t=>t.State.Id==city.Id).ClaimPoint, out _, 1.2f, NavMesh.AllAreas), Is.True, city.Name + " must be reachable on the baked NavMesh.");
            }
            yield return null;
        }

        static int IslandAt(Vector3 position)
        {
            for (int island = 0; island < MapLayout.Islands.Length; island++)
                if (MapLayout.IslandDistance(position.x, position.z, island) >= 0) return island;
            return -1;
        }
        [UnityTest]
        public IEnumerator IndependentStartingPostsStayOutsideEachOthersWeapons()
        {
            var guards = battle.Units.ToArray();
            Assert.That(guards.Length, Is.EqualTo(MapLayout.Towns.Length + NavalWorld.Current.Harbors.Count));
            foreach (var tower in battle.Towers)
                foreach (var guard in guards)
                {
                    var ownGuard = battle.Towns.Any(t => t.Defense == tower && t.Defender == guard) ||
                        battle.Naval.Harbors.Any(h => h.Defense == tower && h.Defender == guard);
                    if (ownGuard) continue;
                    float distance=Vector3.Distance(tower.transform.position, guard.transform.position);
                    Assert.That(distance, Is.GreaterThan(UnitCatalog.Get(UnitKind.Tower).TownWeapon.Range),
                        tower.HostName + " at " + tower.transform.position + " can shoot " + guard.name + " at " + guard.transform.position +
                        " (" + distance.ToString("F3") + "); independent posts must start outside weapon range.");
                }
            yield return new WaitForSecondsRealtime(3);
            Assert.That(guards.All(g => g && g.IsAlive && g.Health == g.MaxHealth), Is.True,
                "An idle opening must not lose guards before either player recruits.");
            Assert.That(battle.Towers.All(t => t.ShotsFired == 0), Is.True);
        }

        [UnityTest]
        public IEnumerator SelectingCampHighlightsItsCitiesAndReinforcementsSpawnThere()
        {
            Assert.That(battle.Camps.Count, Is.EqualTo(MapLayout.Countries.Length));
            foreach (var camp in battle.Camps)
            {
                Assert.That(camp, Is.Not.Null);
                Assert.That(NavMesh.SamplePosition(camp.SpawnPoint, out _, .5f, NavMesh.AllAreas), Is.True);
            }
            var selected = battle.Camps[0];
            var controller = Object.FindFirstObjectByType<RtsController>();
            controller.SelectCamp(selected);
            Assert.That(StrategicMapView.Current, Is.Not.Null);
            Assert.That(StrategicMapView.Current.SelectedCountry, Is.EqualTo(selected.Country),
                "Camp selection now drives the strategic territory inspection surface.");
            Assert.That(StrategicMapView.Current.IsStrategic,Is.False);
            Assert.That(StrategicMapView.Current.TacticalInspectionVisible,Is.True,
                "A selected camp must show its territory without requiring strategic zoom.");
            foreach (var town in battle.Towns.Where(t => t.State.Country == 0)) town.State.Owner = 0;
            battle.Reinforcements.CreditRound();
            Assert.That(battle.Reinforcements.Pending(0), Is.EqualTo(MapLayout.Countries[0].PerTurn));
            Assert.That(battle.Units.Count(u => u && u.OriginCountry == 0), Is.Zero, "Country credit must not spawn immediately.");
            battle.Reinforcements.Tick(.5f);
            var reinforcements = battle.Units.Where(u => u && u.OriginCountry == 0).ToArray();
            Assert.That(reinforcements.Length, Is.EqualTo(1));
            Assert.That(reinforcements.All(unit => unit.Kind == UnitKind.Archer), Is.True);
            foreach (var unit in reinforcements)
                Assert.That(Vector3.Distance(unit.transform.position, selected.SpawnPoint), Is.LessThan(4));
            for(int emitted=1;emitted<MapLayout.Countries[0].PerTurn;emitted++)battle.Reinforcements.Tick(.5f);
            Assert.That(battle.Units.Count(u => u && u.OriginCountry == 0), Is.EqualTo(MapLayout.Countries[0].PerTurn));
            controller.Clear();
            Assert.That(StrategicMapView.Current.SelectedCountry, Is.EqualTo(-1));
            Assert.That(StrategicMapView.Current.TacticalInspectionVisible,Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ExpandedRiverLeavesUnderwaterChannelClosedExceptAtCrossings()
        {
            var samples = TerrainHydrology.Samples;
            Assert.That(MapLayout.IsLand(samples[1].x, samples[1].z), Is.False, "The expanded river channel must be non-land.");
            Assert.That(NavMesh.SamplePosition(samples[1], out _, .2f, NavMesh.AllAreas), Is.False, "The underwater channel must not bake as walkable terrain.");
            var crossRiver=new NavMeshPath();
            Assert.That(NavMesh.CalculatePath(battle.Towns[5].Rally,battle.Towns[9].Rally,NavMesh.AllAreas,crossRiver),Is.True);
            Assert.That(crossRiver.status,Is.EqualTo(NavMeshPathStatus.PathComplete),"The two mainland river banks must connect through a real crossing.");
            foreach (var crossing in TerrainHydrology.CrossingPoints)
                Assert.That(NavMesh.SamplePosition(crossing + Vector3.up * .45f, out _, 1.2f, NavMesh.AllAreas), Is.True, "Authored bridge/ford must reconnect the baked NavMesh.");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1;
            SceneManager.SetActiveScene(previous);
            yield return SceneManager.UnloadSceneAsync(scene);
            BattleSession.ExpandedMapForNewMatch = false;
            MapLayout.Configure(false);
        }
    }
}
