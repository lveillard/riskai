using System.IO;
using System.Linq;
using RiskAI.Core;
using UnityEditor;
using UnityEngine;

namespace RiskAI.Editor
{
    public static class RiskArtSetup
    {
        const string Folder = "Assets/RiskAI/Art/KayKit/";
        public static void Prepare()
        {
            Directory.CreateDirectory("Assets/RiskAI/Resources/Units");
            Directory.CreateDirectory("Assets/RiskAI/Resources/Portraits");
            var baseKinds=new System.Collections.Generic.List<UnitKind>();
            var baseModels=new System.Collections.Generic.List<string>();
            UnitVariantViews.CollectBasePreparations(baseKinds, baseModels);
            for(int prepared=0; prepared<baseKinds.Count; prepared++)
            {
                UnitKind kind=baseKinds[prepared];
                string name=baseModels[prepared];
                if(kind==UnitKind.Mortar)continue;
                string model = kind == UnitKind.Knight ? "Knight" : kind==UnitKind.Medic?"Mage":kind==UnitKind.MarinePrivate?"RogueHooded":name;
                string path = Folder + model + ".fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                if(!importer)throw new System.InvalidOperationException("Missing own unit art importer: "+path);
                if (importer.animationType != ModelImporterAnimationType.Legacy)
                {
                    importer.animationType = ModelImporterAnimationType.Legacy;
                    importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    importer.SaveAndReimport();
                }
                string texture = model == "Knight" ? "knight" : model == "Mage" ? "mage" : "rogue";
                string materialPath = Folder + name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, materialPath); }
                material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + texture + "_texture.png");
                material.SetFloat("_Smoothness", .18f);
                material.color = kind == UnitKind.Knight ? new Color(1, .88f, .6f) : Color.white;
                EditorUtility.SetDirty(material);
                var root = new GameObject(name);
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = Vector3.one * (kind == UnitKind.Knight ? 1.43f : 1.25f);
                foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;
                var animation = visual.GetComponent<Animation>();
                if (!animation) animation = visual.AddComponent<Animation>();
                animation.playAutomatically = false;
                foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__"))) animation.AddClip(clip, clip.name);
                foreach (var hand in visual.GetComponentsInChildren<Transform>(true).Where(t => t.name == "handslot.l" || t.name == "handslot.r"))
                {
                    foreach (Transform item in hand)
                    {
                        bool visible = kind == UnitKind.Footman ? item.name == "1H_Sword" || item.name == "Badge_Shield" :
                            kind == UnitKind.Knight ? item.name == "2H_Sword" :
                            kind == UnitKind.Archer ? item.name == "2H_Crossbow" : item.name.ToLowerInvariant().Contains("staff");
                        item.gameObject.SetActive(visible);
                    }
                }
                if(kind==UnitKind.MarinePrivate)
                    foreach(var part in visual.GetComponentsInChildren<Transform>(true))
                        if(part.name=="Rogue_Cape"||part.name=="Rogue_Head_Hooded")part.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, "Assets/RiskAI/Resources/Units/" + name + ".prefab");
                Object.DestroyImmediate(root);
            }
            RenderRoster();
            AssetDatabase.SaveAssets(); Debug.Log("RISKAI_ART_OK");
        }
        /// <summary>Rebuild all mobile unit icons without reimporting the source characters.</summary>
        [MenuItem("RiskAI/Art/Render roster portraits")]
        public static void RenderRoster()
        {
            foreach(UnitKind kind in System.Enum.GetValues(typeof(UnitKind)))
                if(kind!=UnitKind.Tower)RenderUnit(kind);
            // The unmounted base also has its own legacy fallback icon.
            var guard=Object.Instantiate(Resources.Load<GameObject>("Units/RoyalGuard"));
            try
            {
                UnitTeamColor.Apply(guard,UnitKind.Knight,0);
                RenderPortrait(guard,guard.GetComponentInChildren<Animation>(),"RoyalGuard",UnitKind.Knight);
            }
            finally
            {
                Object.DestroyImmediate(guard);
            }
            AssetDatabase.Refresh();
            Debug.Log("RISKAI_ROSTER_PORTRAITS_OK");
        }

        public static void RenderVariantPortraits()
        {
            var variants=new System.Collections.Generic.List<UnitKind>();
            UnitVariantViews.CollectVariantPortraits(variants);
            RenderUnit(UnitKind.Knight);
            foreach(var kind in variants)RenderUnit(kind);
            AssetDatabase.Refresh();
            Debug.Log("RISKAI_VARIANT_PORTRAITS_OK");
        }

        static void RenderUnit(UnitKind kind)
        {
            var root=new GameObject(kind+" portrait");
            try
            {
                ref readonly var unit=ref UnitCatalog.Get(kind);
                var team=VisualFactory.TeamColor(0);
                if(unit.Domain==UnitDomain.Sea)NavalArt.CreateShipModel(root.transform,0,kind);
                else if(MountedKnightView.IsMounted(kind))MountedKnightView.CreateVariant(root.transform,0,kind);
                else if(kind==UnitKind.Artillery)UnitVariantViews.ArtilleryModel(root.transform,team);
                else if(kind==UnitKind.Tank)UnitVariantViews.TankModel(root.transform,team);
                else if(kind==UnitKind.Mortar)VisualFactory.MortarModel(root.transform,team);
                else
                {
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RiskAI/Resources/Units/"+unit.Model+".prefab");
                    if(!prefab)throw new System.InvalidOperationException("Missing base prefab for "+kind);
                    var model=Object.Instantiate(prefab,root.transform,false);
                    model.transform.localScale*=VisualMetrics.UnitScale;
                    var weapon=UnitVariantViews.PreparePrefab(model,kind,0);
                    if(kind!=UnitKind.Medic)weapon.Aim(1);
                }
                RenderPortrait(root,root.GetComponentInChildren<Animation>(),unit.PortraitName,kind);
            }
            finally
            {
                foreach(var owner in root.GetComponentsInChildren<GeneratedResourceOwner>(true))owner.DisposeOwnedResources();
                Object.DestroyImmediate(root);
            }
        }

        // A batch render does not advance the skinning system between SampleAnimation
        // and Camera.Render. Freeze that exact pose for both framing and drawing.
        static void Pose(GameObject root,Animation animation,UnitKind kind)
        {
            if(!animation)return;
            ref readonly var unit=ref UnitCatalog.Get(kind);
            bool aiming=kind is UnitKind.EliteRifleman or UnitKind.MarinePrivate or UnitKind.Archer;
            var state=animation[aiming?unit.AttackClip:"Idle"];
            if(state)state.clip.SampleAnimation(animation.gameObject,aiming?state.length*unit.AttackContact:.3f);
            var owner=GeneratedResourceOwner.For(root.transform);
            foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if(!PortraitFraming.FramesRenderer(skin))continue;
                var mesh=owner.Track(new Mesh());
                skin.BakeMesh(mesh,true);
                var pose=new GameObject(skin.name+" posed");
                pose.transform.SetParent(skin.transform,false);
                pose.AddComponent<MeshFilter>().sharedMesh=mesh;
                pose.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;
                skin.enabled=false;
            }
        }

        // Project the visible geometry, avoiding animation envelopes and the
        // large empty corners of world-aligned bounds around diagonal weapons.
        static void FitPortrait(Camera camera,GameObject root,float upperFraction,Vector3 view)
        {
            var lens=camera.transform;
            lens.position=root.transform.position+view.normalized*40;
            lens.LookAt(root.transform.position);
            var bounds=new Bounds();
            bool found=false;
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                if(!PortraitFraming.FramesRenderer(renderer)||!renderer.TryGetComponent(out MeshFilter filter))continue;
                var mesh=filter.sharedMesh;
                if(!mesh)continue;
                var project=lens.worldToLocalMatrix*renderer.localToWorldMatrix;
                void Include(Vector3 vertex)
                {
                    var point=project.MultiplyPoint3x4(vertex);
                    if(!found){bounds=new Bounds(point,Vector3.zero);found=true;}
                    else bounds.Encapsulate(point);
                }
                if(mesh.isReadable)
                {
                    foreach(var vertex in mesh.vertices)Include(vertex);
                }
                else
                {
                    var b=mesh.bounds;
                    for(int i=0;i<8;i++)
                        Include(new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z));
                }
            }
            if(!found)throw new System.InvalidOperationException("Empty portrait for "+root.name);
            float height=bounds.size.y*upperFraction;
            lens.position+=lens.right*bounds.center.x+lens.up*(bounds.max.y-height*.5f);
            camera.orthographicSize=.54f*Mathf.Max(bounds.size.x,height);
        }

        static void RenderPortrait(GameObject root,Animation animation,string name,UnitKind kind)
        {
            Pose(root,animation,kind);
            foreach(var child in root.GetComponentsInChildren<Transform>(true))child.gameObject.layer=31;
            root.transform.position=Vector3.down*1000;
            var cameraObject=new GameObject("Portrait camera");
            var camera=cameraObject.AddComponent<Camera>();
            var output=new RenderTexture(192,192,24){antiAliasing=4};
            var image=new Texture2D(192,192,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                camera.cullingMask=1<<31;
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(.095f,.133f,.177f);
                camera.orthographic=true;
                camera.targetTexture=output;
                var frame=PortraitFraming.For(name);
                var view=frame.Refit?frame.RefitOffset:frame.Offset;
                bool aiming=kind is UnitKind.EliteRifleman or UnitKind.MarinePrivate or UnitKind.Archer;
                if(aiming)view=new Vector3(1.37f,.33f,.92f);
                if(kind==UnitKind.Footman)view.x=-view.x;
                FitPortrait(camera,root,frame.Refit?frame.UpperFraction:1,view);
                LightAt(34,-145,1.55f,new Color(1,.93f,.81f));
                LightAt(28,30,1.25f,new Color(.68f,.84f,1));
                camera.Render();
                camera.Render();
                RenderTexture.active=output;
                image.ReadPixels(new Rect(0,0,192,192),0,0);
                image.Apply();
                File.WriteAllBytes("Assets/RiskAI/Resources/Portraits/"+name+".png",image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=previous;
                camera.targetTexture=null;
                Object.DestroyImmediate(image);
                output.Release();
                Object.DestroyImmediate(output);
                Object.DestroyImmediate(cameraObject);
            }

            void LightAt(float pitch,float yaw,float intensity,Color color)
            {
                var light=new GameObject("Portrait light").AddComponent<Light>();
                light.transform.SetParent(cameraObject.transform,false);
                light.type=LightType.Directional;
                light.intensity=intensity;
                light.color=color;
                light.cullingMask=1<<31;
                light.transform.rotation=Quaternion.Euler(pitch,yaw,0);
            }
        }
    }
}
