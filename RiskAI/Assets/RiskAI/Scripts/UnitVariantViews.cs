using System.Collections.Generic;
using RiskAI.Core;
using UnityEngine;

namespace RiskAI
{
    /// <summary>
    /// Original presentation for the v0.30 source roster, built from the existing KayKit
    /// prefabs and procedural parts. Silhouettes are scaled roughly by source collision.
    /// </summary>
    public static class UnitVariantViews
    {
        static readonly Dictionary<string,string> resolvedPortraits = new Dictionary<string,string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => resolvedPortraits.Clear();

        /// <summary>units.json presentation.portraitSource is Variant: the art setup renders the unit view and does not claim a prefab.</summary>
        public static bool HasVariantPortrait(UnitKind kind) =>
            UnitCatalog.Get(kind).PortraitSource == PortraitSource.Variant;

        /// <summary>Land unit whose portrait is the shared model (or the Mortar cart), so the art setup prepares that prefab.</summary>
        public static bool PreparesBaseModel(UnitKind kind)
        {
            ref readonly var type = ref UnitCatalog.Get(kind);
            return type.Domain == UnitDomain.Land && type.PortraitSource == PortraitSource.Model;
        }

        /// <summary>Variant portraits in catalog order. The art setup and the editor test both call this.</summary>
        public static void CollectVariantPortraits(List<UnitKind> kinds)
        {
            kinds.Clear();
            foreach (UnitKind kind in System.Enum.GetValues(typeof(UnitKind)))
                if (HasVariantPortrait(kind)) kinds.Add(kind);
        }

        /// <summary>
        /// First land claimant of each model name, catalog order. A repeated model is prepared once.
        /// Mortar stays in this list: its portrait is the procedural cart, not a variant view.
        /// </summary>
        public static void CollectBasePreparations(List<UnitKind> kinds, List<string> models)
        {
            kinds.Clear();
            models.Clear();
            var seen = new HashSet<string>();
            foreach (UnitKind kind in System.Enum.GetValues(typeof(UnitKind)))
            {
                if (!PreparesBaseModel(kind)) continue;
                string name = UnitCatalog.Get(kind).Model;
                if (string.IsNullOrEmpty(name) || !seen.Add(name)) continue;
                kinds.Add(kind);
                models.Add(name);
            }
        }

        /// <summary>Resources path of the unit portrait (units.json portrait, then portraitFallback until the art setup renders it).</summary>
        public static string PortraitResource(UnitKind kind) => Resolve(UnitCatalog.Get(kind).PortraitName, UnitCatalog.Get(kind).PortraitFallback);

        /// <summary>
        /// The same path as <see cref="PortraitResource"/>. Throws when neither the portrait nor its
        /// fallback is in Resources, so a missing PNG is reported in this one place.
        /// </summary>
        public static string RequirePortrait(UnitKind kind)
        {
            ref readonly var type = ref UnitCatalog.Get(kind);
            string path = Resolve(type.PortraitName, type.PortraitFallback);
            if (!Resources.Load<Texture2D>(path))
                throw new System.InvalidOperationException("Portrait PNG is missing: Resources/" + path + ".png (unit " + type.Id + ").");
            return path;
        }

        static string Resolve(string preferred, string fallback)
        {
            if (resolvedPortraits.TryGetValue(preferred, out var path)) return path;
            path = "Portraits/" + preferred;
            if (preferred != fallback && !Resources.Load<Texture2D>(path)) path = "Portraits/" + fallback;
            resolvedPortraits[preferred] = path;
            return path;
        }

        /// <summary>Builds fully procedural variants; returns false when the prefab path should be used.</summary>
        public static bool TryCreate(Soldier soldier,Color team)
        {
            var root=soldier.transform;
            switch(soldier.Kind)
            {
                case UnitKind.ArmyGeneral:
                {
                    General(root,soldier.Team,soldier);
                    VisualFactory.Ring(root,.82f,.025f,team);return true;
                }
                case UnitKind.Artillery:
                {
                    var model=new GameObject("Artillery model");model.transform.SetParent(root,false);
                    var barrel=ArtilleryModel(model.transform,team);ModelMetrics.MatchStandingHeight(model,soldier.Kind);
                    SiegeUnitView.Attach(soldier,barrel);VisualFactory.Ring(root,.96f,.025f,team);return true;
                }
                case UnitKind.Tank:
                {
                    var model=new GameObject("Tank model");model.transform.SetParent(root,false);
                    var barrel=TankModel(model.transform,team);ModelMetrics.MatchStandingHeight(model,soldier.Kind);
                    SiegeUnitView.Attach(soldier,barrel);VisualFactory.Ring(root,.92f,.025f,team);return true;
                }
                default: return false;
            }
        }

        // Long weapons would point into the floor in the imported relaxed pose.
        // Pivot at the grip and restore the authored socket transform when aiming.
        public readonly struct LongWeapon
        {
            readonly Transform weapon;
            readonly Vector3 grip;
            readonly Quaternion rotation;

            internal LongWeapon(Transform part)
            {
                weapon=part;
                grip=part.localPosition;
                rotation=part.localRotation;
            }

            public bool Equipped => weapon;
            public void Aim(float weight)
            {
                if(!weapon)return;
                var carry=Quaternion.AngleAxis(Mathf.Lerp(-76,0,weight),Vector3.forward);
                weapon.SetLocalPositionAndRotation(carry*grip,carry*rotation);
            }
        }

        /// <summary>Use the same visible equipment for play, art review and portrait rendering.</summary>
        public static LongWeapon PreparePrefab(GameObject model,UnitKind kind,int team)
        {
            if(kind==UnitKind.Archer)CrossbowView.Apply(model);
            UnitTeamColor.Apply(model,kind,team);
            LongWeapon weapon=default;
            if(kind==UnitKind.MarinePrivate)MarinePrivateView.Apply(model,team);
            else
            {
                var part=InfantryArt.Dress(model,kind,team);
                if(part)
                {
                    weapon=new LongWeapon(part);
                    weapon.Aim(0);
                }
            }
            // Headgear and weapons contribute to the final silhouette.
            ModelMetrics.MatchStandingHeight(model,kind);
            return weapon;
        }

        /// <summary>Army General: mounted commander on a black charger, gilded armour, crown and command standard.</summary>
        public static GameObject General(Transform parent,int team,Soldier owner=null) =>
            MountedKnightView.CreateVariant(owner?owner.transform:parent,team,UnitKind.ArmyGeneral,owner);

        public static Transform ArtilleryModel(Transform root,Color team) => SiegeArt.Artillery(root,team);
        public static Transform TankModel(Transform root,Color team) => SiegeArt.Tank(root,team);

    }

    /// <summary>Presentation-only barrel recoil for procedural siege units; combat stays in Soldier.SimTick.</summary>
    public sealed class SiegeUnitView : MonoBehaviour
    {
        Soldier soldier;
        Transform barrel;
        Vector3 rest;

        public static SiegeUnitView Attach(Soldier owner,Transform barrel)
        {
            var view=owner.gameObject.AddComponent<SiegeUnitView>();
            view.soldier=owner;view.barrel=barrel;view.rest=barrel?barrel.localPosition:Vector3.zero;return view;
        }

        void LateUpdate()
        {
            if(!soldier||!barrel)return;
            float progress=soldier.AttackPresentationProgress;
            float kick=progress<0?0:AttackPresentationTiming.ContactPose(progress,UnitCatalog.Get(soldier.Kind).AttackContact);
            barrel.localPosition=rest-(barrel.localRotation*Vector3.up)*kick*.22f;
        }
    }
}
