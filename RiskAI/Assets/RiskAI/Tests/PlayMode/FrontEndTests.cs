using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RiskAI.Tests
{
    public sealed class FrontEndTests
    {
        GameLanguage language;ScenarioMap map;
        [SetUp] public void RememberChoices(){language=GameText.Language;map=BattleSession.MapForNewMatch;}
        [TearDown] public void RestoreChoices(){ProbeHooks.SetLanguage(language);BattleSession.MapForNewMatch=map;}

        [UnityTest]
        public IEnumerator SetupScreenDoesNotCreateBattlefieldOrSimulation()
        {
            ProbeHooks.SetLanguage(GameLanguage.English);
            var previous=SceneManager.GetActiveScene();var scene=SceneManager.CreateScene("Frontend isolation");
            SceneManager.SetActiveScene(scene);
            var menu=new GameObject("Standalone match setup").AddComponent<FrontEndController>();
            yield return null;
            Assert.That(menu,Is.Not.Null);
            var runtime=menu.GetComponent<RtsUiRuntime>();
            Assert.That(runtime,Is.Not.Null,"The standalone setup must use the retained shared UI runtime.");
            Assert.That(menu.GetComponent<UIDocument>(),Is.Not.Null);
            Assert.That(runtime.Root,Is.Not.Null);
            Assert.That(runtime.Theme,Is.Not.Null,"The retained UI must use the portable project theme.");
            Assert.That(runtime.Root.Q("Front end content"),Is.Not.Null);
            Assert.That(runtime.Root.Q<Label>("Campaign setup eyebrow").resolvedStyle.unityTextGenerator,Is.EqualTo(TextGeneratorType.Standard),"UI text must keep the standard generator; see RtsUiRuntime.Create.");
            Assert.That(runtime.Root.Query<Label>().ToList().Any(label=>label.text=="RIESGUS"),Is.True);
            Assert.That(runtime.Root.Q<Label>("Campaign setup eyebrow").text,Does.StartWith("WAR ROOM"));
            var language=runtime.Root.Q<Button>("Switch language");Assert.That(language.text,Is.EqualTo("ES"));
            using(var evt=NavigationSubmitEvent.GetPooled()){evt.target=language;language.SendEvent(evt);}
            yield return null;
            Assert.That(runtime.Root.Query<Label>().ToList().Any(label=>label.text=="RIESGUS"),Is.True);
            Assert.That(runtime.Root.Q<Label>("Campaign setup eyebrow").text,Does.StartWith("SALA DE GUERRA"));
            ProbeHooks.SetLanguage(GameLanguage.English);
            foreach(var root in scene.GetRootGameObjects())
            {
                Assert.That(root.GetComponentInChildren<BattleSession>(),Is.Null);
                Assert.That(root.GetComponentInChildren<RiskBootstrap>(),Is.Null);
                Assert.That(root.GetComponentInChildren<MeshCollider>(),Is.Null,"Setup cannot generate or bake the map before Start.");
            }
            SceneManager.SetActiveScene(previous);yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator MapDefaultsFollowCapacityUntilPlayerCountIsAdjusted()
        {
            var previous=SceneManager.GetActiveScene();var scene=SceneManager.CreateScene("Frontend player capacity");
            SceneManager.SetActiveScene(scene);
            var savedMap=BattleSession.MapForNewMatch;
            BattleSession.MapForNewMatch=ScenarioMap.Classic;
            var menu=new GameObject("Player capacity setup").AddComponent<FrontEndController>();
            yield return null;
            const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var count=typeof(FrontEndController).GetField("selectedPlayers",flags);
            var map=typeof(FrontEndController).GetMethod("SelectMap",flags);
            var adjust=typeof(FrontEndController).GetMethod("AdjustPlayers",flags);
            Assert.That(count.GetValue(menu),Is.EqualTo(11));
            map.Invoke(menu,new object[]{ScenarioMap.Riverlands});
            Assert.That(count.GetValue(menu),Is.EqualTo(14));
            map.Invoke(menu,new object[]{ScenarioMap.Europe});
            Assert.That(count.GetValue(menu),Is.EqualTo(16));
            adjust.Invoke(menu,new object[]{-1});
            Assert.That(count.GetValue(menu),Is.EqualTo(15));
            map.Invoke(menu,new object[]{ScenarioMap.Classic});
            Assert.That(count.GetValue(menu),Is.EqualTo(11),"Manual selection clamps to the smaller map.");
            map.Invoke(menu,new object[]{ScenarioMap.NewWorld});
            Assert.That(count.GetValue(menu),Is.EqualTo(11),"A larger map preserves the manually adjusted count.");
            adjust.Invoke(menu,new object[]{-20});
            Assert.That(count.GetValue(menu),Is.EqualTo(2));
            adjust.Invoke(menu,new object[]{30});
            Assert.That(count.GetValue(menu),Is.EqualTo(16));
            BattleSession.MapForNewMatch=savedMap;
            SceneManager.SetActiveScene(previous);yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator SetupShowsOnePreviewPerMapAndNoSpanishInEnglish()
        {
            ProbeHooks.SetLanguage(GameLanguage.English);
            var previous=SceneManager.GetActiveScene();var scene=SceneManager.CreateScene("Frontend language");
            SceneManager.SetActiveScene(scene);
            var menu=new GameObject("Setup language").AddComponent<FrontEndController>();
            yield return null;
            const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var select=typeof(FrontEndController).GetMethod("SelectMap",flags);
            typeof(FrontEndController).GetField("showAdvanced",flags).SetValue(menu,true);
            foreach(ScenarioMap map in System.Enum.GetValues(typeof(ScenarioMap)))
            {
                select.Invoke(menu,new object[]{map});yield return null;
                var root=menu.GetComponent<RtsUiRuntime>().Root;
                foreach(ScenarioMap card in System.Enum.GetValues(typeof(ScenarioMap)))
                {
                    var pictures=root.Q<Button>("Map "+card).Query<Image>("Map preview "+card).ToList();
                    Assert.That(pictures.Count,Is.EqualTo(1),card+" needs one picture on its card.");
                    Assert.That(pictures[0].image,Is.Not.Null,card+" needs its card in Resources/UI/Maps.");
                }
                Assert.That(root.Q<Button>("Start battle").text,Is.EqualTo("START CONQUEST").Or.EqualTo("START"));
                foreach(var text in root.Query<TextElement>().ToList())
                    if(!string.IsNullOrEmpty(text.text))
                    {
                        Assert.That(GameText.EnglishOf(text.text),Is.EqualTo(text.text),"Untranslated text: "+text.text);
                        // A line missing from text.json stays in Spanish and would pass the check above.
                        Assert.That(text.text,Does.Not.Match("[áéíóúñÁÉÍÓÚÑ¿¡]"),"Line without English: "+text.text);
                    }
                Assert.That(root.Q("Source mountains")!=null,Is.EqualTo(map==ScenarioMap.Europe||map==ScenarioMap.NewWorld),"Relief only exists on imported maps.");
            }
            SceneManager.SetActiveScene(previous);yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator ReservedHudBandsExcludeWorldInputAtRuntime()
        {
            UiViewport.SetHudHeights(44,232);
            yield return null;
            var world=UiViewport.WorldRect;
            Assert.That(world.height,Is.GreaterThan(0));
            Assert.That(RtsUiInput.BlocksWorld(world.center),Is.False);
            Assert.That(RtsUiInput.BlocksWorld(new Vector2(world.center.x,world.yMin-1)),Is.True);
            Assert.That(RtsUiInput.BlocksWorld(new Vector2(world.center.x,world.yMax+1)),Is.True);
            Assert.That(UiViewport.BottomPixels,Is.GreaterThanOrEqualTo(UiViewport.SafeRect.yMin));
            Assert.That(UiViewport.TopPixels,Is.GreaterThanOrEqualTo(0));
            UiViewport.ResetHudHeights();
        }
    }
}
