using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using RiskAI.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RiskAI.Editor
{
    /// <summary>
    /// Deterministic art review of team colours, city towers and unit weapons in a
    /// 16-player match, without producing a player build. Batch usage:
    /// -executeMethod RiskAI.Editor.RiskArtReview.Capture --riskai-art-output DIR [--riskai-map europe|world|classic|riverlands] [--riskai-art-tag before]
    /// </summary>
    public static class RiskArtReview
    {
        const int Width=1600,Height=900;
        static readonly int[] CloseTeams={0,5,12,7,11,4};
        const float Spacing=4.4f;

        [MenuItem("RiskAI/Review/Capture art review")]
        public static void Capture()
        {
            var setup=EditorSceneManager.GetSceneManagerSetup();
            var previousMap=BattleSession.MapForNewMatch;var previousMode=BattleSession.ModeForNewMatch;
            var previousLayout=BattleSession.LayoutForNewMatch;var previousDifficulty=BattleSession.DifficultyForNewMatch;
            int previousSeed=BattleSession.SeedForNewMatch,previousPlayers=BattleSession.PlayerCountForNewMatch;
            bool previousCountdown=BattleSession.CountdownForNewMatch;var previousScenario=MapLayout.Scenario;
            try
            {
                string directory=Argument("--riskai-art-output")??Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Screenshots","art-review");
                directory=Path.GetFullPath(directory);Directory.CreateDirectory(directory);
                string tag=Argument("--riskai-art-tag")??"shot";
                string mapArg=(Argument("--riskai-map")??"europe").ToLowerInvariant();
                var map=mapArg=="world"||mapArg=="newworld"?ScenarioMap.NewWorld:mapArg=="classic"?ScenarioMap.Classic:mapArg=="riverlands"?ScenarioMap.Riverlands:ScenarioMap.Europe;
                CaptureMap(map,directory,tag);
                Debug.Log("RISKAI_ART_REVIEW_OK: "+directory);
            }
            catch(Exception error){Debug.LogException(error);throw;}
            finally
            {
                BattleSession.MapForNewMatch=previousMap;BattleSession.ModeForNewMatch=previousMode;BattleSession.LayoutForNewMatch=previousLayout;
                BattleSession.DifficultyForNewMatch=previousDifficulty;BattleSession.SeedForNewMatch=previousSeed;
                BattleSession.PlayerCountForNewMatch=previousPlayers;BattleSession.CountdownForNewMatch=previousCountdown;
                MapLayout.Configure(previousScenario);
                if(setup.Length>0)EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        static string Argument(string name)
        {
            var args=Environment.GetCommandLineArgs();
            for(int i=0;i<args.Length-1;i++)if(args[i]==name)return args[i+1];
            return null;
        }

        static void CaptureMap(ScenarioMap map,string directory,string tag)
        {
            BattleSession.MapForNewMatch=map;BattleSession.ModeForNewMatch=BattleSession.VictoryMode.Conquest;
            BattleSession.LayoutForNewMatch=BattleSession.StartLayout.Fixed;BattleSession.DifficultyForNewMatch=BattleSession.AiDifficulty.Relaxed;
            BattleSession.SeedForNewMatch=19031;BattleSession.PlayerCountForNewMatch=PlayerRules.MaxPlayers;BattleSession.CountdownForNewMatch=false;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var bootstrapObject=new GameObject("Riesgus · Art review · "+map);
            var bootstrap=bootstrapObject.AddComponent<RiskBootstrap>();
            if(!bootstrapObject.GetComponent<BattleSession>())
            {
                // The world is complete before the HUD is attached; the review renders
                // cameras directly, so an edit-mode-only UI Toolkit failure is not fatal.
                try{typeof(RiskBootstrap).GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic)?.Invoke(bootstrap,null);}
                catch(TargetInvocationException error)when(StrategicMapView.Current){Debug.LogWarning("RISKAI_ART_REVIEW_HUD_SKIPPED: "+error.InnerException?.Message);}
            }
            var session=bootstrapObject.GetComponent<BattleSession>();
            if(!session)throw new InvalidOperationException("Art review bootstrap did not create a battle session.");
            Debug.Log("RISKAI_ART_REVIEW_BEGIN: map="+map+" players="+session.PlayerCount+" colorSpace="+QualitySettings.activeColorSpace);
            string prefix=tag+"-"+map.ToString().ToLowerInvariant();
            foreach(var town in session.Towns.Take(3))LogTowerBounds(town.State.Id,town.Defense);
            if(Environment.GetCommandLineArgs().Contains("--riskai-art-probe-only"))return;

            var camera=Camera.main;if(!camera)throw new InvalidOperationException("Art review has no main camera.");
            camera.aspect=Width/(float)Height;
            if(Environment.GetCommandLineArgs().Contains("--riskai-art-terrain")){CaptureTerrain(camera,directory,prefix);return;}
            var lineup=BuildLineup(session);
            SampleIdlePoses();
            var readback=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32){antiAliasing=1,name="Risk art review readback"};readback.Create();
            try
            {
                if(Environment.GetCommandLineArgs().Contains("--riskai-art-units")){CaptureUnits(lineup,camera,readback,directory,prefix);return;}
                Vector3 origin=lineup.position;
                Render(camera,readback,directory,prefix+"-lineup16",origin+new Vector3(15*Spacing*.5f,0,1),27,55,0);
                Render(camera,readback,directory,prefix+"-closeup-red-orange",origin+new Vector3(Spacing,0,1.2f),7.5f,55,0);
                Render(camera,readback,directory,prefix+"-closeup-units",origin+new Vector3(Spacing*.5f,0,3.5f),3.2f,55,0);
                Render(camera,readback,directory,prefix+"-towers-side",origin+new Vector3(Spacing*.5f,0,-1.5f),5.5f,30,0);
                Render(camera,readback,directory,prefix+"-towers-oblique",origin+new Vector3(Spacing*.5f,0,-1.5f),5.5f,55,35);
                Render(camera,readback,directory,prefix+"-detached-tower",origin+new Vector3(Spacing,0,-8.5f),6.5f,55,0);
                Render(camera,readback,directory,prefix+"-harbor-tower",origin+new Vector3(3*Spacing,0,-8.5f),6.5f,55,0);
                // Weapon close-ups: idle, aim and release.
                // A lone archer away from the lineup, so side views are unobstructed.
                Unit(lineup,UnitKind.Archer,0,new Vector3(-14,0,4),"Weapon review archer");
                var archers=lineup.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Weapon review archer").Take(1).ToArray();
                if(archers.Length>0)
                {
                    var archer=archers[0];var anim=archer.GetComponentInChildren<Animation>();
                    Vector3 chest=archer.position+Vector3.up*.9f;
                    foreach(var pose in new[]{("idle","Idle",.2f),("aim","2H_Ranged_Aiming",.5f),("fire","2H_Ranged_Shoot",UnitCatalog.Get(UnitKind.Archer).AttackContact)})
                    {
                        if(anim&&anim[pose.Item2]){var clip=anim[pose.Item2].clip;clip.SampleAnimation(anim.gameObject,clip.length*pose.Item3);}
                        Render(camera,readback,directory,prefix+"-crossbow-"+pose.Item1+"-rts",chest,1.7f,55,0);
                        Render(camera,readback,directory,prefix+"-crossbow-"+pose.Item1+"-side",chest,1.1f,12,90);
                        Render(camera,readback,directory,prefix+"-crossbow-"+pose.Item1+"-front",chest,1.1f,20,180);
                    }
                    LogWeapon(archer);
                    if(anim&&anim["Idle"])anim["Idle"].clip.SampleAnimation(anim.gameObject,.3f);
                }
                // Real 16-player match presentations.
                var home=session.Towns.FirstOrDefault(t=>t.State.Owner==0)??session.Towns[0];
                var orange=session.Towns.FirstOrDefault(t=>t.State.Owner==5)??session.Towns[1];
                Render(camera,readback,directory,prefix+"-match-red-z22",home.transform.position,22,55,0);
                Render(camera,readback,directory,prefix+"-match-orange-z22",orange.transform.position,22,55,0);
                Render(camera,readback,directory,prefix+"-match-tower-z9",home.transform.position,9,55,0);
                Render(camera,readback,directory,prefix+"-match-z60",Vector3.Lerp(home.transform.position,orange.transform.position,.5f),60,55,0);
                foreach(var view in UnityEngine.Object.FindObjectsByType<UnitPresentationLodView>(FindObjectsInactive.Exclude))view.SetGlobalProxy(true);
                Render(camera,readback,directory,prefix+"-match-proxy-z100",home.transform.position,100,55,0);
                foreach(var view in UnityEngine.Object.FindObjectsByType<UnitPresentationLodView>(FindObjectsInactive.Exclude))view.SetGlobalProxy(false);
                var strategic=StrategicMapView.Current;
                if(strategic)
                {
                    strategic.SetStrategic(true);
                    Vector2 min=MapLayout.PlayableMin,max=MapLayout.PlayableMax;
                    var center=new Vector3((min.x+max.x)*.5f,0,(min.y+max.y)*.5f);
                    float zoom=Mathf.Max((max.y-min.y)*.5f,(max.x-min.x)*.5f*Height/Width)*1.02f;
                    Render(camera,readback,directory,prefix+"-strategic-full",center,zoom,55,0);
                    Render(camera,readback,directory,prefix+"-strategic-home",home.transform.position,150,55,0);
                    strategic.SetStrategic(false);
                }
                for(int team=0;team<16;team++)
                {
                    Color c=VisualFactory.TeamColor(team),m=VisualFactory.TeamMaterialColor(team);
                    Debug.Log($"RISKAI_ART_TEAM: team={team} canonical={ColorUtility.ToHtmlStringRGB(c)} material={ColorUtility.ToHtmlStringRGB(m)} roofShaderLinear={(Vector4)WorldArt.RoofMaterial(team).GetVector("_Tint")}");
                }
            }
            finally{if(RenderTexture.active==readback)RenderTexture.active=null;readback.Release();UnityEngine.Object.DestroyImmediate(readback);}
        }

        /// <summary>Terrain-only review (--riskai-art-terrain): overview, named regions and the four map edges.</summary>
        static void CaptureTerrain(Camera camera,string directory,string prefix)
        {
            var readback=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32){antiAliasing=1,name="Risk terrain review readback"};readback.Create();
            try
            {
                Vector2 min=MapLayout.PlayableMin,max=MapLayout.PlayableMax;
                var center=new Vector3((min.x+max.x)*.5f,0,(min.y+max.y)*.5f);
                float full=Mathf.Max((max.y-min.y)*.5f,(max.x-min.x)*.5f*Height/Width)*1.02f;
                Render(camera,readback,directory,prefix+"-terrain-full",center,full,55,0);
                Render(camera,readback,directory,prefix+"-terrain-full-top",center,full,89,0);
                // Source of the setup-screen map cards (Resources/UI/Maps): the playable ground only, without distance fog.
                bool fog=RenderSettings.fog;RenderSettings.fog=false;
                try{Render(camera,readback,directory,prefix+"-map-card",center,Mathf.Min((max.y-min.y)*.5f,(max.x-min.x)*.5f*Height/Width)*.98f,89,0);}
                finally{RenderSettings.fog=fog;}
                if(Environment.GetCommandLineArgs().Contains("--riskai-art-card"))return;
                if(Environment.GetCommandLineArgs().Contains("--riskai-art-borders"))
                {
                    // Country borders at play zoom, and the area shown when a country's standard is clicked.
                    foreach(var entry in new[]{"Germany:26","Germany:60","Romania:40","Croatia:32","Georgia:45","Switzerland:32","Slovakia:26","Virginia:45","Ohio:60","Lithuania:40","Portugal:45","Norway:60","Jordan:40"})
                    {
                        int split=entry.IndexOf(':');int index=Array.FindIndex(MapLayout.Countries,c=>c.Name==entry.Substring(0,split));if(index<0)continue;
                        Render(camera,readback,directory,prefix+"-border-"+entry.Replace(':','-').ToLowerInvariant(),MapLayout.Countries[index].CampPoint,int.Parse(entry.Substring(split+1)),55,0);
                    }
                    foreach(string name in new[]{"Slovakia","France"})
                    {
                        int index=Array.FindIndex(MapLayout.Countries,c=>c.Name==name);if(index<0)continue;
                        StrategicMapView.Current.SelectCountry(index);
                        foreach(int zoom in new[]{22,60})Render(camera,readback,directory,prefix+"-selected-"+name.ToLowerInvariant()+"-"+zoom,MapLayout.Countries[index].CampPoint,zoom,55,0);
                        StrategicMapView.Current.SelectCountry(-1);
                    }
                    return;
                }
                var regions=new List<(string label,Vector3 point,float zoom)>();
                if(MapLayout.IsImported)
                {
                    string[] names=MapLayout.Scenario==ScenarioMap.Europe
                        ?new[]{"Slovakia:22","Netherlands:22","Czech Republic:35","Sweden:60","Norway:30","Spain:60","Portugal:25","Algeria:60","Lybia:45","Egypt:40","Moscov (Russia):60","Northwestern District (Russia):45","Ukraine:50","Switzerland:40","Turkey:55","England:40","Sami:45","Italy:40"}
                        :new[]{"Florida:55","Quebec:60","Ontario:40","Cuba:55","Yucatan:35","West Greenland:55","Virginia:45","Algeria:60","Sweden:60","Spain:60","Egypt:40","Moscov (Russia):60"};
                    foreach(var entry in names)
                    {
                        int split=entry.LastIndexOf(':');string name=entry.Substring(0,split);float zoom=float.Parse(entry.Substring(split+1),System.Globalization.CultureInfo.InvariantCulture);
                        var country=MapLayout.Imported.countries.FirstOrDefault(c=>c.name==name);if(country==null)continue;
                        regions.Add((name.Split(' ')[0].ToLowerInvariant(),new Vector3(country.x,0,country.z),zoom));
                    }
                }
                else
                {
                    regions.Add(("southwest",new Vector3(min.x*.55f,0,min.y*.6f),55));regions.Add(("northeast",new Vector3(max.x*.5f,0,max.y*.35f),55));
                    regions.Add(("southeast",new Vector3(max.x*.55f,0,min.y*.6f),55));regions.Add(("northwest",new Vector3(min.x*.5f,0,max.y*.35f),55));
                }
                foreach(var region in regions)Render(camera,readback,directory,prefix+"-region-"+region.label,MapLayout.Point(region.point.x,region.point.z),region.zoom,55,0);
                // Close-ups of ground around posts: cities, harbors and camps (--riskai-art-posts).
                if(Environment.GetCommandLineArgs().Contains("--riskai-art-posts"))
                {
                    var towns=UnityEngine.Object.FindObjectsByType<Settlement>().OrderBy(town=>town.State.Id,StringComparer.Ordinal).ToArray();
                    int shot=0;
                    foreach(var town in towns.Where(t=>!t.IsPort).Take(4))Render(camera,readback,directory,prefix+"-post-city"+(shot++),town.transform.position,13,55,0);
                    shot=0;
                    foreach(var harbor in NavalWorld.Current.Harbors.Where(h=>h).Take(4))Render(camera,readback,directory,prefix+"-post-harbor"+(shot++),harbor.Landing,14,55,0);
                    shot=0;
                    foreach(var camp in UnityEngine.Object.FindObjectsByType<CountryCamp>().OrderBy(camp=>camp.Country).Take(3))Render(camera,readback,directory,prefix+"-post-camp"+(shot++),camp.SpawnPoint,13,55,0);
                    if(!MapLayout.IsImported)foreach(var ramp in new[]{new Vector2(-32,-4),new Vector2(34,-4),new Vector2(-7,12),new Vector2(55,13),new Vector2(10,30),new Vector2(30,20)})
                        Render(camera,readback,directory,prefix+$"-post-ramp{ramp.x}_{ramp.y}",MapLayout.Point(ramp.x*MapLayout.Spacing,ramp.y*MapLayout.Spacing),26,55,0);
                    if(MapLayout.IsImported)
                    {
                        // Island and coastal harbours: the sand around long piers.
                        shot=0;
                        foreach(var harbor in NavalWorld.Current.Harbors.Where(h=>h).Skip(4).Where((h,i)=>i%9==0).Take(5))Render(camera,readback,directory,prefix+"-post-pier"+(shot++),harbor.Landing,18,55,0);
                    }
                    if(!MapLayout.IsImported)for(int island=0;island<MapLayout.Islands.Length;island++)
                    {
                        var c=MapLayout.Islands[island];
                        Render(camera,readback,directory,prefix+"-post-island"+island,MapLayout.Point(c.x*MapLayout.Spacing,c.y*MapLayout.Spacing),Mathf.Max(c.z,c.w)*MapLayout.Spacing*.9f,55,0);
                    }
                    return;
                }
                // Edges: the camera clamp keeps focus inside the playable rectangle, so view from inside looking out.
                Render(camera,readback,directory,prefix+"-edge-north",new Vector3(center.x,0,max.y-30),70,50,0);
                Render(camera,readback,directory,prefix+"-edge-south",new Vector3(center.x,0,min.y+30),70,50,180);
                Render(camera,readback,directory,prefix+"-edge-east",new Vector3(max.x-30,0,center.z),70,50,90);
                Render(camera,readback,directory,prefix+"-edge-west",new Vector3(min.x+30,0,center.z),70,50,270);
                Render(camera,readback,directory,prefix+"-edge-southwest",new Vector3(min.x+40,0,min.y+40),110,55,0);
                Render(camera,readback,directory,prefix+"-edge-northeast",new Vector3(max.x-40,0,max.y-60),110,55,0);
                var strategic=StrategicMapView.Current;
                if(strategic){strategic.SetStrategic(true);Render(camera,readback,directory,prefix+"-strategic-full",center,full,55,0);strategic.SetStrategic(false);}
            }
            finally{if(RenderTexture.active==readback)RenderTexture.active=null;readback.Release();UnityEngine.Object.DestroyImmediate(readback);}
        }

        static Transform BuildLineup(BattleSession session)
        {
            Vector2 min=MapLayout.PlayableMin,max=MapLayout.PlayableMax;
            var root=new GameObject("Art review lineup").transform;
            root.position=new Vector3(max.x+400,0,(min.y+max.y)*.5f);
            var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.name="Review meadow";ground.transform.SetParent(root,false);
            ground.transform.localPosition=new Vector3(20,-.5f,0);ground.transform.localScale=new Vector3(200,1,120);
            ground.GetComponent<Renderer>().sharedMaterial=VisualFactory.Mat(new Color(.20f,.30f,.15f));
            // Order: canonical 16, but place the close-up comparison teams first.
            var order=CloseTeams.Concat(Enumerable.Range(0,16).Where(t=>!CloseTeams.Contains(t))).ToArray();
            for(int column=0;column<order.Length;column++)
            {
                int team=order[column];float x=column*Spacing;
                var cell=new GameObject("Team "+team).transform;cell.SetParent(root,false);cell.localPosition=new Vector3(x,0,0);
                var town=new GameObject("Review town").transform;town.SetParent(cell,false);town.localPosition=new Vector3(0,0,-1.5f);
                WorldArt.Town(town,team,false,BuildingVariant.IntegratedTown);
                WorldArt.Tower(town,team,BuildingVariant.IntegratedTown,out _,out var scaffold,out _);scaffold.SetActive(false);
                Unit(cell,UnitKind.Archer,team,new Vector3(-.45f,0,3.4f),"Review archer");
                Unit(cell,UnitKind.Footman,team,new Vector3(.55f,0,3.4f),"Review footman");
                if(column<3)
                {
                    var tower=new GameObject("Review detached tower").transform;tower.SetParent(cell,false);tower.localPosition=new Vector3(0,0,-8.5f);
                    WorldArt.Tower(tower,team,BuildingVariant.DetachedTown,out _,out var detachedScaffold,out _);detachedScaffold.SetActive(false);
                }
                if(column==3)
                {
                    var harbor=new GameObject("Review harbor").transform;harbor.SetParent(cell,false);harbor.localPosition=new Vector3(0,0,-8.5f);
                    NavalArt.CreateIntegratedHarborBuilding(harbor,team,harbor.position,Vector3.back);
                    var tower=new GameObject("Review harbor tower").transform;tower.SetParent(harbor,false);
                    WorldArt.Tower(tower,team,BuildingVariant.IntegratedHarbor,out _,out var harborScaffold,out _);harborScaffold.SetActive(false);
                }
            }
            return root;
        }

        static void Unit(Transform parent,UnitKind kind,int team,Vector3 position,string name)
        {
            var holder=new GameObject(name).transform;holder.SetParent(parent,false);holder.localPosition=position;holder.localRotation=Quaternion.Euler(0,180,0);
            var prefab=Resources.Load<GameObject>("Units/"+UnitCatalog.Get(kind).Model);if(!prefab)return;
            var model=UnityEngine.Object.Instantiate(prefab,holder,false);
            model.transform.localScale*=VisualMetrics.UnitScale;
            UnitVariantViews.PreparePrefab(model,kind,team);
            VisualFactory.Ring(holder,.33f,.022f,VisualFactory.TeamMaterialColor(team));
        }

        // Mounted knights, their variants, the lance reach and the Roarer/Mage pair.
        static void CaptureUnits(Transform lineup,Camera camera,RenderTexture readback,string directory,string prefix)
        {
            var root=new GameObject("Unit review").transform;root.SetParent(lineup,false);root.localPosition=new Vector3(-60,0,0);
            var mountedKinds=new[]{UnitKind.Knight,UnitKind.MarineMajor,UnitKind.MarineGeneral,UnitKind.ArmyGeneral};
            var views=new List<GameObject>();
            for(int i=0;i<mountedKinds.Length;i++)
            {
                var holder=new GameObject("Review "+mountedKinds[i]).transform;holder.SetParent(root,false);holder.localPosition=new Vector3(i*4.2f,0,0);
                holder.localRotation=Quaternion.Euler(0,-60,0);
                views.Add(Mounted(holder,mountedKinds[i],i==1?1:i==2?5:0));
            }
            var poser=typeof(MountedKnightView).GetMethod("PreviewPose",BindingFlags.Public|BindingFlags.Instance);
            Vector3 origin=root.position;
            Render(camera,readback,directory,prefix+"-mounted-variants",origin+new Vector3(6.3f,0,0),5.2f,30,0);
            Render(camera,readback,directory,prefix+"-mounted-variants-rts",origin+new Vector3(6.3f,0,0),6.5f,55,0);
            var knight=views[0].GetComponent<MountedKnightView>();
            foreach(var pose in new[]{("idle",0f,0f,0f),("trot",1f,1.1f,0f),("gallop",1f,2.6f,0f),("attack",0f,0f,1f)})
            {
                if(poser!=null&&knight)poser.Invoke(knight,new object[]{pose.Item2,pose.Item3,pose.Item4});
                Render(camera,readback,directory,prefix+"-knight-"+pose.Item1+"-side",origin+Vector3.up*1.4f,2.3f,10,90);
                Render(camera,readback,directory,prefix+"-knight-"+pose.Item1+"-rts",origin+Vector3.up*1.2f,3.2f,55,0);
            }
            if(poser!=null&&knight)poser.Invoke(knight,new object[]{0f,0f,0f});
            // Lance reach: a Knight facing a Footman at the engagement distance the melee logic uses.
            var reach=new GameObject("Reach review").transform;reach.SetParent(root,false);reach.localPosition=new Vector3(0,0,-9);
            var rider=new GameObject("Reach knight").transform;rider.SetParent(reach,false);
            var riderView=Mounted(rider,UnitKind.Knight,0).GetComponent<MountedKnightView>();
            float centre=UnitRules.EngageDistance(UnitCatalog.Get(UnitKind.Knight),UnitCatalog.Get(UnitKind.Footman).BodyRadius);
            Unit(reach,UnitKind.Footman,5,new Vector3(0,0,centre),"Reach target");
            reach.Find("Reach target").localRotation=Quaternion.Euler(0,180,0);
            Debug.Log($"RISKAI_ART_REACH: centre={centre:F2} gap={centre-UnitCatalog.Get(UnitKind.Knight).CollisionRadius-UnitCatalog.Get(UnitKind.Footman).CollisionRadius:F2}");
            if(poser!=null&&riderView)poser.Invoke(riderView,new object[]{0f,0f,1f});
            Render(camera,readback,directory,prefix+"-reach-contact-side",reach.position+new Vector3(0,1.3f,centre*.5f),2.6f,8,90);
            Render(camera,readback,directory,prefix+"-reach-contact-rts",reach.position+new Vector3(0,1f,centre*.5f),3.6f,55,0);
            // Same loadouts and calibration as a match, at shared scale on two teams.
            var ranks=new GameObject("Infantry review").transform;
            ranks.SetParent(root,false);
            ranks.localPosition=new Vector3(6,0,-32);
            var infantry=new[]{UnitKind.Footman,UnitKind.Archer,UnitKind.EliteRifleman,UnitKind.MarinePrivate,
                UnitKind.Roarer,UnitKind.Mage,UnitKind.Medic};
            for(int i=0;i<infantry.Length;i++)
                for(int row=0;row<2;row++)
                    Unit(ranks,infantry[i],row==0?0:1,new Vector3((i-3)*1.76f,0,row*2.7f),"Review "+infantry[i]);
            SampleIdlePoses();
            Render(camera,readback,directory,prefix+"-infantry",ranks.position+Vector3.up,3.75f,14,0);
            Render(camera,readback,directory,prefix+"-infantry-rts",ranks.position+new Vector3(0,.8f,1.35f),4.4f,55,0);

            // Roarer vs Mage (and Medic, which shares the Mage base).
            var pair=new GameObject("Support review").transform;pair.SetParent(root,false);pair.localPosition=new Vector3(0,0,-18);
            Unit(pair,UnitKind.Mage,0,new Vector3(-1.2f,0,0),"Review mage");
            Unit(pair,UnitKind.Roarer,0,new Vector3(0,0,0),"Review roarer");
            Unit(pair,UnitKind.Medic,0,new Vector3(1.2f,0,0),"Review medic");
            Unit(pair,UnitKind.Roarer,5,new Vector3(2.4f,0,0),"Review roarer orange");
            SampleIdlePoses();
            foreach(var bone in pair.Find("Review roarer").GetComponentsInChildren<Transform>(true))
                if(bone.name=="head"||bone.name=="chest"||bone.name=="spine"||bone.name=="handslot.r"||bone.name=="hips")
                    Debug.Log($"RISKAI_ART_BONE: {bone.name} y={bone.position.y-pair.position.y:F3} lossy={bone.lossyScale.x:F3} fwd={bone.forward:F2} up={bone.up:F2} right={bone.right:F2}");
            Render(camera,readback,directory,prefix+"-roarer-vs-mage",pair.position+new Vector3(.6f,1f,0),2.2f,15,0);
            Render(camera,readback,directory,prefix+"-roarer-vs-mage-rts",pair.position+new Vector3(.6f,.6f,0),3f,55,0);
            Render(camera,readback,directory,prefix+"-roarer-back",pair.position+new Vector3(0,1f,0),1.4f,15,180);
        }

        static GameObject Mounted(Transform holder,UnitKind kind,int team)
        {
            var variant=typeof(MountedKnightView).GetMethod("CreateVariant",BindingFlags.Public|BindingFlags.Static);
            if(variant!=null)return (GameObject)variant.Invoke(null,new object[]{holder,team,kind,null});
            if(kind==UnitKind.ArmyGeneral)return UnitVariantViews.General(holder,team);
            if(kind==UnitKind.Knight)return MountedKnightView.Create(holder,team);
            Unit(holder,kind,team,Vector3.zero,"Standing "+kind);return holder.GetChild(holder.childCount-1).gameObject;
        }

        static void LogWeapon(Transform archer)
        {
            foreach(var t in archer.GetComponentsInChildren<Transform>(true))
            {
                if(t.name!="2H_Crossbow"&&t.name!="handslot.r"&&t.name!="handslot.l"&&!t.name.StartsWith("Procedural crossbow"))continue;
                var filter=t.GetComponent<MeshFilter>();var skinned=t.GetComponent<SkinnedMeshRenderer>();
                Mesh mesh=filter?filter.sharedMesh:skinned?skinned.sharedMesh:null;
                Debug.Log($"RISKAI_ART_WEAPON: name={t.name} active={t.gameObject.activeInHierarchy} parent={(t.parent?t.parent.name:"-")} localPos={t.localPosition:F4} localRot={t.localEulerAngles:F1} localScale={t.localScale:F4} lossy={t.lossyScale:F4} worldPos={t.position:F3} "+
                    $"fwd={t.forward:F2} up={t.up:F2} right={t.right:F2} mesh={(mesh?mesh.name+" bounds="+mesh.bounds.center.ToString("F4")+"/"+mesh.bounds.size.ToString("F4")+" verts="+mesh.vertexCount:"none")} renderer={(t.GetComponent<Renderer>()?t.GetComponent<Renderer>().sharedMaterial?.name:"none")}");
            }
        }

        static void LogTowerBounds(string id,DefenseTower tower)
        {
            if(!tower)return;
            foreach(var renderer in tower.GetComponentsInChildren<Renderer>(true))
            {
                var filter=renderer.GetComponent<MeshFilter>();
                Debug.Log($"RISKAI_ART_TOWER_BOUNDS: {id} {renderer.name} enabled={renderer.enabled} static={renderer.isPartOfStaticBatch} bounds={renderer.bounds.center-tower.transform.position:F3}/{renderer.bounds.size:F3} "+
                    $"mesh={(filter&&filter.sharedMesh?filter.sharedMesh.name+" "+filter.sharedMesh.bounds.size.ToString("F3"):"-")} lossy={renderer.transform.lossyScale:F3} rot={renderer.transform.eulerAngles:F1}");
            }
        }

        static void SampleIdlePoses()
        {
            foreach(var animation in UnityEngine.Object.FindObjectsByType<Animation>(FindObjectsInactive.Include))
                if(animation["Idle"]&&animation["Idle"].clip)animation["Idle"].clip.SampleAnimation(animation.gameObject,.3f);
        }

        static void Render(Camera camera,RenderTexture readback,string directory,string label,Vector3 focus,float zoom,float pitch,float yaw)
        {
            camera.transform.rotation=Quaternion.Euler(pitch,yaw,0);
            camera.orthographicSize=zoom;camera.transform.position=focus-camera.transform.forward*(zoom/Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad));
            var request=new UniversalRenderPipeline.SingleCameraRequest{destination=readback};
            for(int pass=0;pass<3;pass++)RenderPipeline.SubmitRenderRequest(camera,request);
            var previous=RenderTexture.active;RenderTexture.active=readback;var image=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,Width,Height),0,0);image.Apply();
            string path=Path.Combine(directory,label+".png");
            File.WriteAllBytes(path,image.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);camera.targetTexture=null;
            Debug.Log("RISKAI_ART_REVIEW_RENDER: "+path);
        }
    }
}
