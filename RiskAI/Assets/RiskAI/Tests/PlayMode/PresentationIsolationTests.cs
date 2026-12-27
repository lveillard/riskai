using System.Collections;
using System.Linq;
using NUnit.Framework;
using RiskAI.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RiskAI.Tests
{
    public sealed class PresentationIsolationTests
    {
        Scene scene, previous;
        BattleSession battle;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            BattleSession.ModeForNewMatch = BattleSession.VictoryMode.Conquest;
            BattleSession.LayoutForNewMatch = BattleSession.StartLayout.Fixed;
            previous = SceneManager.GetActiveScene();
            scene = SceneManager.CreateScene("Presentation isolation");
            SceneManager.SetActiveScene(scene);
            new GameObject("Presentation isolation bootstrap").AddComponent<RiskBootstrap>();
            battle = BattleSession.Current;
            battle.AiEnabled = false;
            var controller = Object.FindFirstObjectByType<RtsController>();
            if (controller) controller.enabled = false;
            yield return null;
        }

        [UnityTest]
        public IEnumerator DestroyingProjectileViewsDoesNotCancelSimulationHit()
        {
            var source = battle.Units.First(u => u && u.Team == 0);
            var target = battle.Units.First(u => u && u.Team == PlayerRules.NeutralTeam);
            StopBackgroundCombat(source, target);
            battle.RegisterTarget(source);
            battle.RegisterTarget(target);
            source.enabled = false;
            target.enabled = false;

            float healthBefore = target.Health;
            var bolt = UnitCatalog.Get(UnitKind.Archer).Weapon;
            int projectileId = battle.Combat.FireWeapon(source.AimPoint, target.AimPoint, target, 24, source.Team, source, bolt);
            Assert.That(projectileId, Is.GreaterThan(0));

            var views = Object.FindObjectsOfType<ArrowFlight>();
            Assert.That(views.Length, Is.GreaterThan(0), "The simulation projectile should have a presentation view.");
            for (int i = 0; i < views.Length; i++)
            {
                if (!views[i]) continue;
                if ((i & 1) == 0) Object.Destroy(views[i].gameObject);
                else views[i].enabled = false;
            }

            yield return new WaitForSecondsRealtime(bolt.FlightTime(Vector3.Distance(source.AimPoint, target.AimPoint)) + .35f);
            Assert.That(battle.Combat.ActiveProjectileCount, Is.Zero);
            Assert.That(target.Health, Is.LessThan(healthBefore), "Removing a projectile view must not remove its simulation hit.");
        }

        [UnityTest]
        public IEnumerator ImpactViewsReuseTheirBoundedPool()
        {
            StopBackgroundCombat(null, null);
            // Existing simulation projectiles can still resolve after their owners are
            // disabled. Let those unscaled presentation views drain before measuring
            // this pool's allocation count.
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(VisualFactory.ActiveImpactViewCount, Is.Zero);
            Color color = new Color(.52f, .71f, .96f);
            for (int i = 0; i < 24; i++) VisualFactory.Impact(new Vector3(300 + i, 0, 300), color, .2f);
            yield return null;
            int created = VisualFactory.ImpactPoolCreatedCount;
            Assert.That(created, Is.GreaterThan(0));

            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(VisualFactory.ActiveImpactViewCount, Is.Zero);
            for (int i = 0; i < 24; i++) VisualFactory.Impact(new Vector3(300 + i, 0, 300), color, .2f);
            yield return null;
            Assert.That(VisualFactory.ImpactPoolCreatedCount, Is.EqualTo(created), "A completed impact burst should be served by the existing pool.");
        }

        [UnityTest]
        public IEnumerator ProjectileProfilesArePooledVisualsAndDoNotNeedTargetsForSimulation()
        {
            StopBackgroundCombat(null, null);
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(VisualFactory.ActiveProjectileViewCount, Is.Zero);

            Vector3 from=new Vector3(280,2,280),to=new Vector3(290,2,280);
            FireVisual(from,to,UnitKind.Archer);
            FireVisual(from,to,UnitKind.Mage);
            FireVisual(from,to,UnitKind.Mortar);
            FireVisual(from,to,UnitKind.Frigate);
            yield return null;

            var views=Object.FindObjectsOfType<ArrowFlight>();
            var projectiles=views.Select(view=>view.GetComponent<MeshFilter>().sharedMesh).ToArray();
            CollectionAssert.IsSubsetOf(new[]{"Combat Bolt","Combat Orb","Combat Shell","Combat Cannonball"},
                projectiles.Select(mesh=>mesh.name));
            foreach(var view in views)
            {
                var renderer=view.GetComponentsInChildren<MeshRenderer>(true).Single();
                Assert.That(renderer.shadowCastingMode,Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
                Assert.That(renderer.receiveShadows,Is.False);
                Assert.That(view.GetComponentInChildren<Collider>(true),Is.Null);
                var material=renderer.sharedMaterial;
                Assert.That(material.IsKeywordEnabled("_EMISSION"),Is.False);
                if(material.HasProperty("_EmissionColor"))
                    Assert.That(material.GetColor("_EmissionColor").maxColorComponent,Is.LessThan(.001f));
            }

            // The same physical constraints still hold with all four parts in one mesh.
            var bolt=projectiles.First(mesh=>mesh.name=="Combat Bolt");
            Assert.That(bolt.vertexCount,Is.LessThanOrEqualTo(96));
            Assert.That(bolt.bounds.size.z,Is.InRange(.70f,.95f));
            Assert.That(bolt.bounds.size.x,Is.LessThan(.15f));
            Assert.That(bolt.bounds.size.y,Is.LessThan(.15f));
            var vertices=bolt.vertices;
            var point=vertices.Where(p=>p.z>=.27f).ToArray();
            Assert.That(point.Max(p=>p.z),Is.GreaterThan(.43f));
            Assert.That(point.Max(p=>Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.y))),Is.LessThanOrEqualTo(.0555f));
            foreach(var axis in new[]{Vector3.right,Vector3.up})
            {
                var fins=vertices.Where(v=>v.z<-.33f).Select(v=>Vector3.Dot(v,axis)).ToArray();
                Assert.That(fins.Min(),Is.LessThan(-.06f));
                Assert.That(fins.Max(),Is.GreaterThan(.06f));
            }
            int created=VisualFactory.ProjectilePoolCreatedCount;
            Assert.That(created,Is.GreaterThanOrEqualTo(3));

            yield return new WaitForSecondsRealtime(.85f);
            Assert.That(battle.Combat.ActiveProjectileCount,Is.Zero);
            Assert.That(VisualFactory.ActiveProjectileViewCount,Is.Zero);
            FireVisual(from,to,UnitKind.Mortar);
            yield return null;
            Assert.That(VisualFactory.ProjectilePoolCreatedCount,Is.EqualTo(created));
        }

        [UnityTest]
        public IEnumerator ReusedTracerBecomesAPhysicalBoltAndSharesItsGeometry()
        {
            StopBackgroundCombat(null,null);
            yield return new WaitForSecondsRealtime(1f);
            var from=new Vector3(280,2,280);
            var to=from+Vector3.right*10;
            VisualFactory.InstantProjectileView(from,to,ProjectileLook.Bolt);
            var tracer=Object.FindObjectsByType<ArrowFlight>(FindObjectsInactive.Exclude).Single();
            Assert.That(tracer.GetComponent<MeshFilter>().sharedMesh.name,Is.EqualTo("Combat Round"));
            // Force one actual slow frame. Time scale and capture rate do not
            // control the unscaled clock used by presentation-only flights.
            System.Threading.Thread.Sleep(120);
            yield return null;
            Assert.That(Time.unscaledDeltaTime,Is.GreaterThan(.085f));
            Assert.That(tracer.gameObject.activeSelf,Is.True);
            Assert.That(tracer.transform.position.x,Is.EqualTo((from.x+to.x)*.5f).Within(.001f));
            Assert.That(tracer.transform.position.y,Is.EqualTo(from.y));
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(tracer.gameObject.activeSelf,Is.False);
            FireVisual(from,to,UnitKind.Archer);
            FireVisual(from,to,UnitKind.Archer);
            var pair=Object.FindObjectsByType<ArrowFlight>(FindObjectsInactive.Exclude);
            Assert.That(pair.Length,Is.EqualTo(2));
            Assert.That(pair,Does.Contain(tracer));
            var bolt=tracer.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(bolt.name,Is.EqualTo("Combat Bolt"));
            Assert.That(pair.All(p=>p.GetComponent<MeshFilter>().sharedMesh==bolt),Is.True);
        }

        [UnityTest]
        public IEnumerator VolleyCompactionKeepsLaunchOrderAndLiveIndicesDuringFeedback()
        {
            StopBackgroundCombat(null,null);
            yield return new WaitForSecondsRealtime(1f);
            var combat=battle.Combat;
            Assert.That(combat.ActiveProjectileCount,Is.Zero);
            var weapon=UnitCatalog.Get(UnitKind.Archer).Weapon;
            int Fire(float x,float distance)
            {
                var p=new Vector3(280+x,2,280);
                return combat.FireWeapon(p,p+Vector3.forward*distance,null,0,0,null,weapon);
            }
            int first=Fire(1,.1f),slow=Fire(2,20),last=Fire(3,.1f),tail=Fire(4,20),added=0;
            var order=new System.Collections.Generic.List<int>();
            void Observe(Vector3 point,AttackKind attack,float radius,ImpactKind kind,CombatTarget source)
            {
                if(kind!=ImpactKind.Projectile)return;
                order.Add(Mathf.RoundToInt(point.x-280));
                Assert.That(combat.TryGetProjectile(first,out _),Is.False);
                Assert.That(combat.TryGetProjectile(slow,out var live),Is.True);
                Assert.That(live.From.x,Is.EqualTo(282));
                Assert.That(combat.TryGetProjectile(tail,out live),Is.True);
                Assert.That(live.From.x,Is.EqualTo(284));
                if(added==0)added=Fire(5,20);
                Assert.That(combat.ActiveProjectileCount,Is.EqualTo(5-order.Count));
            }
            battle.Feedback.Impacted+=Observe;
            try{combat.Tick(.05f);}
            finally{battle.Feedback.Impacted-=Observe;}
            CollectionAssert.AreEqual(new[]{1,3},order);
            Assert.That(combat.TryGetProjectile(last,out _),Is.False);
            Assert.That(combat.ActiveProjectileCount,Is.EqualTo(3));
            Assert.That(combat.TryGetProjectile(added,out var state),Is.True);
            Assert.That(state.From.x,Is.EqualTo(285));
            combat.BeginSimulationTick();
            int fresh=Fire(6,.1f);
            combat.Tick(10f);
            Assert.That(combat.ActiveProjectileCount,Is.EqualTo(1));
            Assert.That(combat.TryGetProjectile(fresh,out state),Is.True);
            Assert.That(state.Position,Is.EqualTo(state.From));
            combat.Tick(.05f);
            Assert.That(combat.ActiveProjectileCount,Is.Zero);
        }

        [UnityTest]
        public IEnumerator InterruptedVolleyKeepsSurvivorsWithoutRepeatingDamage()
        {
            StopBackgroundCombat(null,null);
            yield return new WaitForSecondsRealtime(1f);
            var combat=battle.Combat;
            var weapon=UnitCatalog.Get(UnitKind.Archer).Weapon;
            var start=new Vector3(280,2,280);
            int Fire(float distance)=>combat.FireWeapon(start,start+Vector3.right*distance,null,0,0,null,weapon);
            int resolved=combat.ResolvedProjectiles;
            var target=battle.Units.First(u=>u&&u.Team==PlayerRules.NeutralTeam);
            battle.RegisterTarget(target);
            float healthBefore=target.Health;
            int first=Fire(.1f),slow=Fire(20);
            int interrupted=combat.FireWeapon(target.AimPoint-Vector3.right*.1f,target.AimPoint,target,12,0,null,weapon);
            int tail=Fire(30),added=0;
            void Observe(Vector3 point,AttackKind attack,float radius,ImpactKind kind,CombatTarget source)
            {
                if(combat.ResolvedProjectiles!=resolved+2)return;
                added=Fire(40);
                throw new System.InvalidOperationException("Interrupted impact");
            }
            battle.Feedback.Impacted+=Observe;
            try{Assert.Throws<System.InvalidOperationException>(()=>combat.Tick(.05f));}
            finally{battle.Feedback.Impacted-=Observe;}
            Assert.That(combat.ActiveProjectileCount,Is.EqualTo(3));
            Assert.That(combat.TryGetProjectile(first,out _),Is.False);
            Assert.That(combat.TryGetProjectile(interrupted,out _),Is.False);
            float afterHit=target.Health;
            Assert.That(afterHit,Is.LessThan(healthBefore));
            Assert.That(combat.TryGetProjectile(slow,out var state),Is.True);
            Assert.That(state.Progress,Is.GreaterThan(0));
            Assert.That(combat.TryGetProjectile(tail,out state),Is.True);
            Assert.That(state.To.x,Is.EqualTo(310));
            Assert.That(combat.TryGetProjectile(added,out state),Is.True);
            Assert.That(state.To.x,Is.EqualTo(320));
            combat.Tick(10f);
            Assert.That(combat.ActiveProjectileCount,Is.Zero);
            Assert.That(combat.ResolvedProjectiles,Is.EqualTo(resolved+5));
            Assert.That(target.Health,Is.EqualTo(afterHit));
        }

        [UnityTest]
        public IEnumerator ReusedImpactResetsWaveAndSharesTheCore()
        {
            StopBackgroundCombat(null,null);
            yield return new WaitForSecondsRealtime(1f);
            var point=new Vector3(280,2,280);
            ImpactPulse Show(AttackKind attack)
            {
                VisualFactory.Impact(point,attack,.4f);
                return Object.FindObjectsByType<ImpactPulse>(FindObjectsInactive.Exclude).Single();
            }
            var pulse=Show(AttackKind.Siege);
            var wave=pulse.GetComponentsInChildren<MeshFilter>().Single(f=>f.transform!=pulse.transform);
            Assert.That(wave.sharedMesh.name,Is.EqualTo("Combat Shock"));
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(Show(AttackKind.Magic),Is.SameAs(pulse));
            Assert.That(wave.sharedMesh.name,Is.EqualTo("Combat Runes"));
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(Show(AttackKind.Piercing),Is.SameAs(pulse));
            Assert.That(wave.gameObject.activeSelf,Is.False);
            Assert.That(pulse.GetComponentsInChildren<MeshRenderer>().Length,Is.EqualTo(1));
            Assert.That(pulse.GetComponentInChildren<Collider>(true),Is.Null);
            var spark=pulse.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(spark.name,Is.EqualTo("Combat Spark"));
            VisualFactory.Impact(point,AttackKind.Piercing,.4f);
            var pair=Object.FindObjectsByType<ImpactPulse>(FindObjectsInactive.Exclude);
            Assert.That(pair.Length,Is.EqualTo(2));
            Assert.That(pair.All(p=>p.GetComponent<MeshFilter>().sharedMesh==spark),Is.True);
        }

        void FireVisual(Vector3 from,Vector3 to,UnitKind kind)=>
            battle.Combat.FireWeapon(from,to,null,0,0,null,UnitCatalog.Get(kind).Weapon);

        [UnityTest]
        public IEnumerator CrossbowBoltDealsDamageOnlyWhenItsVisibleFlightArrives()
        {
            var source=battle.Units.First(unit=>unit&&unit.Team==0&&unit.Kind==UnitKind.Archer);
            var target=battle.Units.First(unit=>unit&&unit.Team==PlayerRules.NeutralTeam);
            StopBackgroundCombat(source,target);source.enabled=false;target.enabled=false;
            yield return new WaitForSecondsRealtime(.8f);
            Assert.That(VisualFactory.ActiveProjectileViewCount,Is.Zero);
            float health=target.Health;
            Vector3 launch=target.AimPoint+Vector3.left*8;
            int projectile=battle.Combat.FireWeapon(launch,target.AimPoint,target,12,source.Team,source,
                UnitCatalog.Get(UnitKind.Archer).Weapon);
            Assert.That(projectile,Is.GreaterThan(0));
            Assert.That(target.Health,Is.EqualTo(health),"The bolt cannot deal damage before contact.");
            Assert.That(battle.Combat.ActiveProjectileCount,Is.EqualTo(1));
            Assert.That(VisualFactory.ActiveProjectileViewCount,Is.EqualTo(1),"The simulated bolt needs a readable presentation view.");
            yield return new WaitForSecondsRealtime(.7f);
            Assert.That(target.Health,Is.LessThan(health),"Damage resolves when the bolt reaches its target.");
            Assert.That(battle.Combat.ActiveProjectileCount,Is.Zero);
            Assert.That(VisualFactory.ActiveProjectileViewCount,Is.Zero);
        }

        [UnityTest]
        public IEnumerator MarinePrivateHasItsOwnPiratePistolPresentation()
        {
            var marine=battle.Spawn(0,UnitKind.MarinePrivate,battle.Towns.First(t=>t.State.Owner==0).Rally);
            Assert.That(marine,Is.Not.Null);
            var parts=marine.GetComponentsInChildren<Transform>(true);
            Assert.That(parts.Any(part=>part.name=="Marine private identity"),Is.True);
            Assert.That(parts.Any(part=>part.name=="Short flintlock pistol"&&part.gameObject.activeInHierarchy),Is.True);
            Assert.That(parts.Any(part=>part.name=="Tricorn crown"&&part.gameObject.activeInHierarchy),Is.True);
            Assert.That(parts.Any(part=>part.name=="Rogue_Head_Hooded"&&part.gameObject.activeInHierarchy),Is.False);
            Assert.That(parts.Any(part=>part.name=="2H_Crossbow"&&part.gameObject.activeInHierarchy),Is.False);
            yield return null;
        }

        void StopBackgroundCombat(CombatTarget keepA, CombatTarget keepB)
        {
            foreach (var tower in battle.Towers.ToArray())
            {
                if (!tower) continue;
                // Towers are permanent capturable structures and intentionally
                // ignore TakeDamage; disable them before isolating the fixture.
                if (tower) tower.enabled = false;
            }
            foreach (var unit in battle.Units.ToArray())
            {
                if (!unit || unit == keepA || unit == keepB) continue;
                unit.enabled = false;
                if (unit.Agent) unit.Agent.enabled = false;
            }
            if (battle.Naval)
                foreach (var ship in battle.Naval.Ships.ToArray())
                    if (ship) ship.gameObject.SetActive(false);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1;
            BattleSession.LayoutForNewMatch = BattleSession.StartLayout.RandomCities;
            SceneManager.SetActiveScene(previous);
            yield return SceneManager.UnloadSceneAsync(scene);
        }
    }
}
