using System.Collections.Generic;
using RiskAI.Core;
using static RiskAI.UnitArt;
using UnityEngine;

namespace RiskAI
{
    /// <summary>
    /// Original mounted silhouette for the Caballero and the mounted variants (Marine Major,
    /// Marine General, Army General). Geometry is built once per variant and shared by every
    /// instance; one palette material per (variant, team) colours it, so a knight costs one
    /// material and eleven renderers. Animation reads movement and the attack timeline; it
    /// never resolves combat.
    /// </summary>
    public sealed class MountedKnightView : MonoBehaviour
    {
        sealed class LegPose
        {
            public Transform hip, knee;
            public readonly float phase;
            public LegPose(Transform hip,Transform knee,float phase){this.hip=hip;this.knee=knee;this.phase=phase;}
        }

        // Lance pose: couched and raised at rest, lowered and driven forward at contact so
        // the tip reaches a target standing at the edge of the melee reach (see Soldier).
        const float LanceRestPitch=-20f,LanceContactPitch=28f,LanceThrust=.3f,LanceWindup=.12f;
        static readonly Vector3 LancePivot=new Vector3(.44f,2.0f,.22f);
        static readonly Vector3 TailPivot=new Vector3(0,1.56f,-.98f);

        Soldier soldier;
        readonly List<LegPose> legs=new();
        Transform motionRig,tail,lance;
        Vector3 lanceRestPosition;
        float gaitBlend,gaitPhase,lastGaitTime=-1,lanceThrust;
        bool previewing;

        public static GameObject Create(Soldier owner) => CreateVariant(owner.transform,owner.Team,UnitKind.Knight,owner);
        public static GameObject Create(Transform parent,int teamId,Soldier owner=null) => CreateVariant(parent,teamId,UnitKind.Knight,owner);

        public static bool IsMounted(UnitKind kind) => UnitCatalog.Get(kind).Silhouette == UnitSilhouette.Mounted;

        /// <summary>Builds the mounted model for <paramref name="kind"/>, calibrated to its standing height.</summary>
        public static GameObject CreateVariant(Transform parent,int teamId,UnitKind kind,Soldier owner=null)
        {
            if(!IsMounted(kind))kind=UnitKind.Knight;
            var style=MountStyle.For(kind);
            var model=new GameObject(kind==UnitKind.ArmyGeneral?"ArmyGeneral(Clone)":"RoyalGuard(Clone)");model.transform.SetParent(parent,false);
            var view=model.AddComponent<MountedKnightView>();view.soldier=owner;
            var material=Palette(VisualFactory.TeamMaterialColor(teamId),kind,style.Coat,style.CoatDark,style.Armour);
            var meshes=Meshes(style);
            var root=model.transform;
            view.motionRig=new GameObject("Mounted motion rig").transform;view.motionRig.SetParent(root,false);
            Part(view.motionRig,"Mounted geometry",meshes.Body,material);
            for(int side=-1;side<=1;side+=2)for(int end=-1;end<=1;end+=2)
            {
                bool front=end>0;
                var hip=new GameObject("Horse leg").transform;hip.SetParent(view.motionRig,false);
                hip.localPosition=new Vector3(side*(front?.25f:.26f),front?1.12f:1.14f,end*.66f);
                Part(hip,"Mounted geometry",front?meshes.FrontUpper:meshes.HindUpper,material);
                var knee=new GameObject("Horse knee").transform;knee.SetParent(hip,false);
                knee.localPosition=front?new Vector3(0,-.52f,0):new Vector3(0,-.54f,-.12f);
                Part(knee,"Mounted geometry",front?meshes.FrontLower:meshes.HindLower,material);
                // Diagonal pairs move together (trot/gallop), as before.
                view.legs.Add(new LegPose(hip,knee,side*end>0?0:Mathf.PI));
            }
            view.tail=new GameObject("Horse tail pivot").transform;view.tail.SetParent(view.motionRig,false);view.tail.localPosition=TailPivot;
            Part(view.tail,"Mounted geometry",meshes.Tail,material);
            view.lance=new GameObject("Lance pivot").transform;view.lance.SetParent(view.motionRig,false);
            view.lance.localPosition=LancePivot;view.lance.localRotation=Quaternion.Euler(LanceRestPitch,0,0);
            view.lanceRestPosition=LancePivot;
            Part(view.lance,"Mounted geometry",meshes.Lance,material);
            ModelMetrics.MatchStandingHeight(model,kind);
            // Command standard: added after calibration so it never shrinks the rider.
            if(meshes.Standard)Part(view.motionRig,"Mounted standard",meshes.Standard,material);
            return model;
        }

        static void Part(Transform parent,string name,Mesh mesh,Material material)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
        }

        /// <summary>Presentation review only: holds a gait blend/phase and a lance thrust (-1..1).</summary>
        public void PreviewPose(float gait,float phase,float thrust)
        {
            previewing=gait>0||phase!=0||thrust!=0;
            ApplyPose(gait,phase,thrust);
        }

        void OnEnable(){ResetPose();RefreshPose();}
        void OnDisable() => ResetPose();
        void ResetPose()
        {
            gaitBlend=0;gaitPhase=0;lastGaitTime=-1;lanceThrust=0;
            if(motionRig)ApplyPose(0,0,0);
        }
        void Update()=>RefreshPose();
        void RefreshPose()
        {
            var battle=BattleSession.Current;
            if(previewing||!soldier||!soldier.IsAlive||!soldier.Agent||!soldier.Agent.enabled||!battle||battle.Paused||battle.Winner>=0)return;
            float speed=soldier.Agent.velocity.magnitude;
            // Normalise by the unit's base speed, not the forest-scaled agent speed: a knight
            // slowed by trees must take shorter, slower strides instead of galloping in place.
            float normalizedSpeed=Mathf.Clamp01(speed/Mathf.Max(.01f,UnitCatalog.Get(soldier.Kind).Speed));
            float targetGait=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.02f,.075f,normalizedSpeed));
            gaitBlend=Mathf.MoveTowards(gaitBlend,targetGait,Time.deltaTime*(targetGait>gaitBlend?6f:4f));
            float elapsed=lastGaitTime<0?0:Mathf.Max(0,battle.BattleTime-lastGaitTime);
            lastGaitTime=battle.BattleTime;
            // Stride length grows from a walk (~1.6 m) to the authored gallop (~4.2 m per cycle at
            // full speed), so hoof cadence follows the ground actually covered.
            float strideLength=Mathf.Lerp(1.6f,4.2f,normalizedSpeed);
            float strideFrequency=Mathf.Max(1.4f,speed/strideLength*Mathf.PI*2)*gaitBlend;
            gaitPhase=Mathf.Repeat(gaitPhase+elapsed*strideFrequency,Mathf.PI*2);
            lanceThrust=AttackPresentationTiming.ContactPose(soldier.AttackPresentationProgress,
                UnitCatalog.Get(soldier.Kind).AttackContact);
            ApplyPose(gaitBlend,gaitPhase+soldier.EntityId*.41f,lanceThrust);
        }

        void ApplyPose(float gait,float stridePhase,float thrust)
        {
            for(int i=0;i<legs.Count;i++)
            {
                var leg=legs[i];float swing=Mathf.Sin(stridePhase+leg.phase);
                float lift=Mathf.Max(0,swing);
                if(leg.hip)leg.hip.localRotation=Quaternion.Euler((-swing*25f-lift*7f)*gait,0,0);
                if(leg.knee)leg.knee.localRotation=Quaternion.Euler((lift*38f-Mathf.Max(0,-swing)*9f)*gait,0,0);
            }
            float bob=Mathf.Sin(stridePhase*2)*gait;
            if(motionRig)
            {
                motionRig.localPosition=new Vector3(0,.008f+Mathf.Abs(bob)*.032f*gait,0);
                motionRig.localRotation=Quaternion.Euler(bob*2.3f*gait,0,Mathf.Sin(stridePhase)*1.15f*gait);
            }
            if(tail)tail.localRotation=Quaternion.Euler(-bob*9f-gait*14f,0,Mathf.Sin(stridePhase*.5f)*8f*gait);
            if(lance)
            {
                float forward=thrust>0?thrust*LanceThrust:thrust*LanceWindup;
                lance.localPosition=lanceRestPosition+Vector3.forward*forward;
                lance.localRotation=Quaternion.Euler(Mathf.LerpUnclamped(LanceRestPitch,LanceContactPitch,Mathf.Max(0,thrust))+Mathf.Min(0,thrust)*6f,0,0);
            }
        }

        /// <summary>Tip of the lance in the unit's local space for a given thrust, before height calibration.</summary>
        public static Vector3 LanceTip(float thrust)
        {
            float forward=thrust>0?thrust*LanceThrust:thrust*LanceWindup;
            float pitch=Mathf.LerpUnclamped(LanceRestPitch,LanceContactPitch,Mathf.Max(0,thrust));
            return LancePivot+Vector3.forward*forward+Quaternion.Euler(pitch,0,0)*new Vector3(0,0,MountMeshes.LanceLength);
        }

        // ---------------------------------------------------------------- palette and meshes

        sealed class MountStyle
        {
            public UnitKind Kind;public Color Coat,CoatDark,Armour;public bool Marine,General,Veteran;
            public static MountStyle For(UnitKind kind)
            {
                switch(kind)
                {
                    case UnitKind.MarineMajor:return new MountStyle{Kind=kind,Coat=new Color(.52f,.50f,.47f),CoatDark=new Color(.2f,.19f,.18f),Armour=new Color(.55f,.6f,.64f),Marine=true};
                    case UnitKind.MarineGeneral:return new MountStyle{Kind=kind,Coat=new Color(.86f,.84f,.8f),CoatDark=new Color(.42f,.4f,.38f),Armour=new Color(.55f,.6f,.64f),Marine=true,Veteran=true};
                    case UnitKind.ArmyGeneral:return new MountStyle{Kind=kind,Coat=new Color(.12f,.1f,.09f),CoatDark=new Color(.05f,.045f,.04f),Armour=new Color(.72f,.62f,.38f),General=true};
                    default:return new MountStyle{Kind=UnitKind.Knight,Coat=new Color(.36f,.21f,.11f),CoatDark=new Color(.1f,.07f,.05f),Armour=new Color(.62f,.68f,.73f)};
                }
            }
        }

        static readonly Dictionary<UnitKind,MountMeshes> meshCache=new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCaches(){meshCache.Clear();}

        static MountMeshes Meshes(MountStyle style)
        {
            if(meshCache.TryGetValue(style.Kind,out var found)&&found.Body)return found;
            var built=MountMeshes.Build(style);meshCache[style.Kind]=built;return built;
        }

        sealed class MountMeshes
        {
            public const float LanceLength=2.1f;
            public Mesh Body,FrontUpper,FrontLower,HindUpper,HindLower,Tail,Lance,Standard;

            public static MountMeshes Build(MountStyle style)
            {
                var m=new MountMeshes();
                m.Body=Horse(style).ToMesh("Mounted body · "+style.Kind);
                var b=new Builder();FrontUpperLeg(b);m.FrontUpper=b.ToMesh("Mounted foreleg upper");
                b=new Builder();LowerLeg(b,true);m.FrontLower=b.ToMesh("Mounted foreleg lower");
                b=new Builder();HindUpperLeg(b);m.HindUpper=b.ToMesh("Mounted hind leg upper");
                b=new Builder();LowerLeg(b,false);m.HindLower=b.ToMesh("Mounted hind leg lower");
                b=new Builder();TailMesh(b);m.Tail=b.ToMesh("Mounted tail");
                b=new Builder();LanceMesh(b,style);m.Lance=b.ToMesh("Mounted lance");
                if(style.General){b=new Builder();StandardMesh(b);m.Standard=b.ToMesh("Mounted command standard");}
                return m;
            }

            static Builder Horse(MountStyle s)
            {
                var b=new Builder();
                // Horse: deep chest, barrel and rounded haunch, arched neck and a long, tapering head.
                b.Ellipsoid(new Vector3(0,1.3f,.02f),new Vector3(.78f,.8f,1.56f),Quaternion.identity,Cell.Coat);
                b.Ellipsoid(new Vector3(0,1.36f,.6f),new Vector3(.72f,.86f,.74f),Quaternion.Euler(-12,0,0),Cell.Coat);
                b.Ellipsoid(new Vector3(0,1.38f,-.58f),new Vector3(.8f,.84f,.8f),Quaternion.identity,Cell.Coat);
                b.Ellipsoid(new Vector3(0,1.6f,-.5f),new Vector3(.58f,.34f,.62f),Quaternion.identity,Cell.Coat);
                b.Tube(new Vector3(0,1.55f,.76f),new Vector3(0,2.12f,1.12f),.27f,.16f,8,Cell.Coat);
                b.Ellipsoid(new Vector3(0,1.9f,.98f),new Vector3(.3f,.72f,.44f),Quaternion.Euler(-34,0,0),Cell.Coat);
                b.Tube(new Vector3(0,2.2f,1.18f),new Vector3(0,1.92f,1.6f),.15f,.11f,8,Cell.Coat);
                b.Ellipsoid(new Vector3(0,2.08f,1.3f),new Vector3(.25f,.3f,.36f),Quaternion.Euler(30,0,0),Cell.Coat);
                b.Ellipsoid(new Vector3(0,1.92f,1.62f),new Vector3(.2f,.19f,.22f),Quaternion.identity,Cell.CoatDark);
                for(int side=-1;side<=1;side+=2)
                {
                    b.Tube(new Vector3(side*.08f,2.24f,1.16f),new Vector3(side*.11f,2.42f,1.11f),.05f,.008f,5,Cell.Coat);
                    b.Ellipsoid(new Vector3(side*.12f,2.12f,1.34f),new Vector3(.05f,.06f,.07f),Quaternion.identity,Cell.Black);
                    b.Block(new(side*.062f,1.936f,1.703f),new(.038f,.04f,.03f),Cell.Black,yaw:side*24);
                }
                // Segmented face guard. The two commands have gilt parade armour.
                var trim=s.General||s.Veteran?Cell.Gold:Cell.Steel;
                b.Block(new(0,2.177f,1.376f),new(.226f,.069f,.32f),trim,33);
                b.Block(new(0,2.052f,1.535f),new(.141f,.056f,.172f),trim,33);
                b.Block(new(0,2.183f,1.439f),new(.106f,.039f,.106f),Cell.Team,33,45);
                if(s.General||s.Veteran)
                {
                    for(int i=0;i<3;i++)
                        b.Block(new(0,2.158f-.122f*i,1.009f-.097f*i),new(.37f+.045f*i,.155f,.29f),trim,-38);
                    b.Oval(new(0,2.359f,1.11f),new(.102f,.362f,.21f),s.General?Cell.Team:Cell.Navy,-34);
                }
                // Bridle, cheek rosettes, nose band and reins all follow the motion rig.
                for(int side=-1;side<=1;side+=2)
                {
                    var bit=new Vector3(side*.109f,1.93f,1.562f);
                    var temple=new Vector3(side*.161f,2.117f,1.23f);
                    b.Tube(temple,bit,.023f,.018f,5,Cell.Leather);
                    b.Tube(bit,new(side*.237f,1.963f,.807f),.014f,.014f,5,Cell.Leather);
                    b.Tube(new(side*.237f,1.963f,.807f),new(side*.303f,2.045f,.23f),.014f,.014f,5,Cell.Leather);
                    b.Tube(temple,temple+Vector3.right*side*.043f,.052f,.045f,8,Cell.Gold,true);
                    b.Tube(bit,bit+Vector3.right*side*.033f,.038f,.032f,7,Cell.Gold,true);
                }
                b.Tube(new(0,1.979f,1.504f),new(0,1.946f,1.566f),.133f,.128f,9,Cell.Leather);
                b.Block(new(0,2.084f,1.50f),new(.106f,.05f,.111f),Cell.Gold,30,45);
                // Swept mane behind the ears, tapering into the saddle.
                b.Plate(s.General?Cell.Night:Cell.CoatDark,new(.106f,0,0),new(0,2.27f,1.16f),
                    new(0,2.32f,1.01f),new(0,2.18f,.763f),new(0,1.73f,.48f),new(0,1.64f,.714f));
                // Caparison: a team-coloured cloth skirt, dagged at the hem, with a gold hem band and emblem.
                b.Skirt(new Vector3(0,1.58f,-.02f),.47f,1.0f,.53f,1.1f,.62f,Cell.Team,Cell.TeamDark);
                b.Skirt(new Vector3(0,1.01f,-.02f),.535f,1.105f,.54f,1.115f,.07f,Cell.Gold,Cell.Gold,false);
                for(int side=-1;side<=1;side+=2)
                {
                    for(int i=-1;i<=1;i+=2)
                    {
                        b.Block(new(side*.521f,1.292f,i*.47f-.042f),new(.047f,.56f,.079f),Cell.TeamDark,roll:side*5);
                        b.Block(new(side*.541f,1.23f,i*.47f-.042f),new(.039f,.097f,.097f),Cell.Gold,45);
                    }
                    // Command diamonds, an anchor for marines and a cross for the knight.
                    void Badge(float y,float z,float h,float w,Cell cell,float pitch=0,float offset=0) =>
                        b.Block(new(side*(.528f+offset),y,z),new(.022f,h,w),cell,pitch,0,side*-4);
                    if(s.General||s.Veteran)
                    {
                        Badge(1.285f,-.08f,.323f,.323f,Cell.Gold,45);
                        Badge(1.285f,-.08f,.256f,.256f,Cell.Navy,45,.011f);
                    }
                    Badge(1.3f,-.08f,.309f,.066f,Cell.Edge,0,.022f);
                    Badge(1.358f,-.08f,.057f,.241f,Cell.Edge,0,.022f);
                    if(s.Marine)
                    {
                        Badge(1.197f,-.163f,.055f,.19f,Cell.Edge,31,.022f);
                        Badge(1.197f,.003f,.055f,.19f,Cell.Edge,-31,.022f);
                    }
                }
                // Peytral over the chest, saddle and cantle.
                for(int side=-1;side<=1;side+=2)
                    b.Tube(new(side*.40f,1.575f,.84f),new(0,1.29f,1.051f),.052f,.051f,5,Cell.Leather);
                b.Block(new(0,1.30f,1.056f),new(.252f,.252f,.071f),trim,roll:45);
                b.Block(new(0,1.30f,1.099f),new(.149f,.149f,.033f),s.Marine?Cell.Navy:Cell.TeamDark,roll:45);
                b.Ellipsoid(new Vector3(0,1.7f,-.12f),new Vector3(.56f,.2f,.72f),Quaternion.identity,Cell.Leather);
                b.Box(new Vector3(0,1.84f,-.42f),new Vector3(.42f,.18f,.08f),Quaternion.Euler(-10,0,0),Cell.Leather);
                Rider(b,s);
                return b;
            }

            static void Rider(Builder b,MountStyle s)
            {
                Cell armour=s.Marine?Cell.Navy:Cell.Steel;
                for(int side=-1;side<=1;side+=2)
                {
                    var hip=new Vector3(side*.19f,1.8f,-.12f);var knee=new Vector3(side*.38f,1.52f,.12f);var ankle=new Vector3(side*.41f,1.1f,.02f);
                    b.Tube(hip,knee,.12f,.1f,7,s.Marine?Cell.Cream:Cell.Steel);
                    b.Ellipsoid(knee,new Vector3(.17f,.15f,.17f),Quaternion.identity,Cell.Steel);
                    b.Tube(knee,ankle,.095f,.075f,7,s.Marine?Cell.Black:Cell.Steel);
                    b.Box(ankle+new Vector3(0,-.05f,.08f),new Vector3(.12f,.09f,.24f),Quaternion.identity,Cell.Iron);
                    b.Box(ankle+new Vector3(0,-.1f,.05f),new Vector3(.16f,.03f,.12f),Quaternion.identity,Cell.Iron);
                }
                // Torso: cuirass (or naval coat), team tabard, gold belt.
                b.Ellipsoid(new Vector3(0,2.12f,-.12f),new Vector3(.56f,.66f,.42f),Quaternion.identity,armour);
                b.Box(new Vector3(0,2.0f,.1f),new Vector3(.44f,.6f,.04f),Quaternion.identity,Cell.Team);
                b.Ellipsoid(new Vector3(0,1.8f,-.1f),new Vector3(.62f,.3f,.52f),Quaternion.identity,Cell.Team);
                b.Box(new Vector3(0,1.9f,-.1f),new Vector3(.58f,.06f,.46f),Quaternion.identity,Cell.Gold);
                if(s.Marine)b.Box(new Vector3(0,2.18f,.12f),new Vector3(.08f,.42f,.03f),Quaternion.identity,Cell.Gold);
                else b.Box(new Vector3(0,2.02f,.125f),new Vector3(.08f,.36f,.02f),Quaternion.identity,Cell.Gold);
                // Right arm couches the lance; left arm carries the shield.
                b.Tube(new Vector3(.34f,2.3f,-.12f),new Vector3(.43f,2.03f,.0f),.085f,.075f,6,armour);
                b.Tube(new Vector3(.43f,2.03f,.0f),new Vector3(.44f,2.0f,.2f),.075f,.065f,6,armour);
                b.Ellipsoid(new Vector3(.44f,2.0f,.22f),new Vector3(.13f,.13f,.13f),Quaternion.identity,Cell.Iron);
                b.Tube(new Vector3(-.34f,2.3f,-.12f),new Vector3(-.45f,2.02f,-.02f),.085f,.075f,6,armour);
                b.Tube(new Vector3(-.45f,2.02f,-.02f),new Vector3(-.32f,1.93f,.24f),.075f,.065f,6,armour);
                b.Ellipsoid(new Vector3(-.3f,1.92f,.26f),new Vector3(.12f,.12f,.12f),Quaternion.identity,Cell.Iron);
                b.Ellipsoid(new Vector3(0,2.45f,-.12f),new Vector3(.26f,.12f,.26f),Quaternion.identity,Cell.Iron);
                for(int side=-1;side<=1;side+=2)
                {
                    b.Oval(new(side*.326f,2.316f,-.111f),new(.36f,.134f,.393f),Cell.Bronze,roll:-side*21);
                    b.Oval(new(side*.317f,2.38f,-.111f),new(.346f,.163f,.38f),s.General||s.Veteran?Cell.Gold:Cell.Steel,roll:-side*21);
                    b.Block(new(side*.124f,2.222f,.132f),new(.041f,.301f,.025f),Cell.Gold,roll:-side*42);
                }
                b.Block(new(0,2.105f,.155f),new(.102f,.102f,.04f),Cell.Edge,roll:45);
                if(s.General||s.Veteran)
                {
                    // A folded command cape fans out over the back of the saddle.
                    for(int side=-1;side<=1;side+=2)
                    {
                        var neck=new Vector3(0,2.42f,-.252f);
                        var shoulder=new Vector3(side*.31f,2.37f,-.21f);
                        var edge=new Vector3(side*.40f,1.758f,-.811f);
                        var tail=new Vector3(0,1.699f,-.989f);
                        b.Vane(neck,shoulder,edge,tail,s.Marine?Cell.Navy:Cell.TeamDark);
                        b.Tube(shoulder,edge,.021f,.031f,5,Cell.Gold);
                        b.Tube(edge,tail,.031f,.031f,5,Cell.Gold);
                    }
                }
                if(s.Marine)MarineHat(b,s);else Helm(b,s);
                Shield(b,s);
            }

            static void Helm(Builder b,MountStyle s)
            {
                // Flared cheek plates and a dark recessed eye slit.
                var steel=s.General?Cell.Slate:Cell.Steel;
                var centre=new Vector3(0,2.46f,-.12f);
                b.Tube(centre,centre+Vector3.up*.39f,.21f,.226f,10,steel,true);
                b.Oval(new(0,2.839f,-.12f),new(.452f,.218f,.451f),steel);
                b.Block(new(0,2.683f,.102f),new(.305f,.064f,.032f),Cell.Night);
                b.Block(new(0,2.626f,.122f),new(.04f,.183f,.033f),Cell.Gold);
                for(int side=-1;side<=1;side+=2)
                {
                    b.Block(new(side*.144f,2.573f,.058f),new(.117f,.15f,.041f),steel,0,side*27,side*-9);
                    b.Block(new(side*.066f,2.581f,.099f),new(.02f,.064f,.032f),Cell.Iron);
                }
                b.Tube(new(0,2.724f,-.12f),new(0,2.775f,-.12f),.238f,.231f,10,Cell.Gold);
                if(s.General)
                {
                    b.Tube(new(0,2.829f,-.12f),new(0,2.95f,-.12f),.225f,.241f,10,Cell.Gold);
                    for(int i=0;i<5;i++)
                    {
                        var direction=Quaternion.Euler(0,72*i,0)*Vector3.forward;
                        var basePoint=new Vector3(0,2.92f,-.12f)+direction*.21f;
                        b.Tube(basePoint,basePoint+Vector3.up*.188f+direction*.052f,.097f,.015f,4,Cell.Edge);
                    }
                    b.Block(new(0,2.914f,.116f),new(.119f,.119f,.038f),Cell.Team,roll:45);
                    return;
                }
                b.Ellipsoid(new Vector3(0,2.98f,-.1f),new Vector3(.12f,.26f,.18f),Quaternion.Euler(-15,0,0),Cell.Team);
                b.Ellipsoid(new Vector3(0,3.02f,-.26f),new Vector3(.1f,.2f,.28f),Quaternion.Euler(20,0,0),Cell.Team);
                b.Ellipsoid(new Vector3(0,2.93f,-.44f),new Vector3(.08f,.14f,.24f),Quaternion.Euler(40,0,0),Cell.TeamDark);
            }

            static void MarineHat(Builder b,MountStyle s)
            {
                // Face, then a navy tricorn (bicorne with plume for the Marine General).
                b.Ellipsoid(new Vector3(0,2.64f,-.1f),new Vector3(.3f,.34f,.3f),Quaternion.identity,Cell.Skin);
                for(int side=-1;side<=1;side+=2)b.Box(new Vector3(side*.062f,2.67f,.035f),new Vector3(.045f,.06f,.03f),Quaternion.identity,Cell.Black);
                b.Ellipsoid(new Vector3(0,2.625f,.05f),new Vector3(.05f,.06f,.06f),Quaternion.identity,Cell.Skin);
                b.Ellipsoid(new Vector3(0,2.64f,-.16f),new Vector3(.33f,.32f,.26f),Quaternion.identity,Cell.Leather);
                b.Box(new Vector3(0,2.5f,-.3f),new Vector3(.07f,.22f,.07f),Quaternion.Euler(-14,0,0),Cell.Leather);
                for(int side=-1;side<=1;side+=2)
                {
                    b.Block(new(side*.061f,2.707f,.039f),new(.071f,.017f,.02f),Cell.Hair,roll:side*11);
                    if(s.Veteran)b.Oval(new(side*.043f,2.581f,.032f),new(.111f,.041f,.05f),Cell.Hair,roll:-side*14);
                }
                if(s.Veteran)
                {
                    b.Oval(new(0,2.831f,-.105f),new(.52f,.274f,.427f),Cell.Navy);
                    b.Plate(Cell.Navy,new(0,0,.22f),new(-.397f,2.794f,-.056f),new(-.138f,3.012f,-.056f),
                        new(.138f,3.012f,-.056f),new(.397f,2.794f,-.056f));
                    for(int side=-1;side<=1;side+=2)
                        b.Block(new(side*.264f,2.907f,.052f),new(.353f,.031f,.036f),Cell.Gold,roll:-side*40);
                    b.Block(new(0,3.005f,.053f),new(.292f,.033f,.038f),Cell.Gold);
                    b.Oval(new(.12f,3.057f,-.077f),new(.129f,.334f,.18f),Cell.Plume,0,0,-29);
                    b.Block(new(0,2.905f,.061f),new(.129f,.129f,.038f),Cell.Gold,roll:45);
                    b.Block(new(0,2.905f,.086f),new(.076f,.076f,.029f),Cell.Team,roll:45);
                    return;
                }
                b.Tricorn(new(0,2.572f,-.1f),.47f);
            }

            static void Shield(Builder b,MountStyle s)
            {
                // Heater shield on the left side: steel rim, team field, gold emblem.
                var rotation=Quaternion.Euler(0,-14,6);var centre=new Vector3(-.52f,1.95f,.06f);
                b.Heater(centre,rotation,.46f,.62f,.05f,Cell.Steel,Cell.Steel);
                b.Heater(centre+rotation*new Vector3(-.03f,.01f,0),rotation,.4f,.55f,.02f,Cell.Team,Cell.Team);
                var face=centre+rotation*new Vector3(-.045f,0,0);
                if(s.Marine)
                {
                    // Anchor emblem.
                    b.Box(face,new Vector3(.01f,.3f,.04f),rotation,Cell.Gold);
                    b.Box(face+rotation*new Vector3(0,.1f,0),new Vector3(.01f,.03f,.16f),rotation,Cell.Gold);
                    b.Box(face+rotation*new Vector3(0,-.14f,0),new Vector3(.01f,.04f,.22f),rotation,Cell.Gold);
                }
                else
                {
                    // Cross emblem.
                    b.Box(face+rotation*new Vector3(0,.02f,0),new Vector3(.01f,.36f,.06f),rotation,Cell.Gold);
                    b.Box(face+rotation*new Vector3(0,.08f,0),new Vector3(.01f,.06f,.26f),rotation,Cell.Gold);
                }
            }

            static void FrontUpperLeg(Builder b)
            {
                b.Ellipsoid(new Vector3(0,-.02f,0),new Vector3(.26f,.36f,.3f),Quaternion.identity,Cell.Coat);
                b.Tube(new Vector3(0,-.08f,0),new Vector3(0,-.52f,0),.12f,.075f,7,Cell.Coat);
            }
            static void HindUpperLeg(Builder b)
            {
                b.Ellipsoid(new Vector3(0,-.1f,-.02f),new Vector3(.28f,.5f,.38f),Quaternion.Euler(12,0,0),Cell.Coat);
                b.Tube(new Vector3(0,-.25f,-.05f),new Vector3(0,-.54f,-.12f),.11f,.075f,7,Cell.Coat);
            }
            static void LowerLeg(Builder b,bool front)
            {
                // Knee (or hock), slim cannon, fetlock with light feathering, pastern and hoof.
                b.Ellipsoid(Vector3.zero,new Vector3(.14f,.14f,.15f),Quaternion.identity,Cell.Coat);
                var fetlock=new Vector3(0,-.44f,front?.03f:.07f);
                b.Tube(Vector3.zero,fetlock,.065f,.058f,6,Cell.Coat);
                b.Ellipsoid(fetlock,new Vector3(.14f,.13f,.15f),Quaternion.identity,Cell.CoatDark);
                b.Ellipsoid(fetlock+new Vector3(0,-.03f,-.02f),new Vector3(.16f,.08f,.17f),Quaternion.identity,Cell.Cream);
                var pastern=fetlock+new Vector3(0,-.06f,.05f);
                b.Tube(fetlock,pastern,.058f,.06f,6,Cell.Coat);
                b.Tube(pastern,pastern+new Vector3(0,-.1f,.02f),.075f,.095f,7,Cell.Hoof,true);
            }
            static void TailMesh(Builder b)
            {
                b.Ellipsoid(new Vector3(0,-.02f,-.06f),new Vector3(.14f,.2f,.18f),Quaternion.identity,Cell.CoatDark);
                b.Tube(new Vector3(0,-.05f,-.1f),new Vector3(0,-.5f,-.3f),.1f,.085f,7,Cell.CoatDark);
                b.Tube(new Vector3(0,-.5f,-.3f),new Vector3(0,-.95f,-.34f),.085f,.03f,7,Cell.CoatDark);
            }
            static void LanceMesh(Builder b,MountStyle s)
            {
                // Tapered shaft with team rings, a funnel vamplate over the grip, steel head and a pennon.
                b.Tube(new Vector3(0,0,-.62f),new Vector3(0,0,-.1f),.04f,.055f,8,Cell.Wood,true);
                b.Tube(new Vector3(0,0,-.1f),new Vector3(0,0,1.82f),.055f,.026f,8,Cell.Wood);
                b.Tube(new Vector3(0,0,.55f),new Vector3(0,0,.62f),.052f,.05f,8,Cell.Team);
                b.Tube(new Vector3(0,0,1.0f),new Vector3(0,0,1.07f),.044f,.042f,8,Cell.Team);
                b.Tube(new Vector3(0,0,.1f),new Vector3(0,0,.38f),.19f,.05f,10,Cell.Steel,true);
                b.Tube(new Vector3(0,0,1.8f),new Vector3(0,0,LanceLength),.045f,0,6,Cell.Steel,true);
                // Swallow-tailed pennon trailing from the head, double-sided.
                var p=new[]{new Vector3(0,-.01f,1.76f),new Vector3(0,-.26f,1.72f),new Vector3(0,-.18f,1.42f),new Vector3(0,-.3f,1.2f),new Vector3(0,-.02f,1.3f)};
                b.Flag(p,Cell.Team);
            }
            static void StandardMesh(Builder b)
            {
                // Command standard on the rider's back: pole, gold finial and a tall team banner.
                var foot=new Vector3(-.26f,1.95f,-.46f);var top=new Vector3(-.3f,3.62f,-.52f);
                b.Tube(foot,top,.03f,.026f,6,Cell.Wood);
                b.Tube(top,top+new Vector3(0,.16f,0),.05f,0,6,Cell.Gold,true);
                b.Box(new Vector3(-.3f,3.5f,-.34f),new Vector3(.03f,.03f,.4f),Quaternion.identity,Cell.Gold);
                var f=new[]{new Vector3(-.3f,3.49f,-.52f),new Vector3(-.3f,3.49f,-.12f),new Vector3(-.3f,2.84f,-.12f),new Vector3(-.3f,2.96f,-.32f),new Vector3(-.3f,2.84f,-.52f)};
                b.Flag(f,Cell.Team);
                b.Block(new(-.30f,3.277f,-.32f),new(.03f,.216f,.216f),Cell.Edge,45);
                b.Block(new(-.30f,3.277f,-.32f),new(.04f,.118f,.118f),Cell.Navy,45);
            }
        }

    }
}
