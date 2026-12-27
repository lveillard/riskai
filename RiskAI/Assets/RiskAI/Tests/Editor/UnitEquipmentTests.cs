using System.Linq;
using NUnit.Framework;
using RiskAI.Core;
using UnityEngine;

namespace RiskAI.Tests
{
    public sealed class UnitEquipmentTests
    {
        static GameObject Spawn(UnitKind kind,int team,out UnitVariantViews.LongWeapon weapon)
        {
            var prefab=Resources.Load<GameObject>("Units/"+UnitCatalog.Get(kind).Model);
            var model=Object.Instantiate(prefab);
            model.transform.localScale*=VisualMetrics.UnitScale;
            weapon=UnitVariantViews.PreparePrefab(model,kind,team);
            return model;
        }

        [TestCase(UnitKind.Archer)]
        [TestCase(UnitKind.EliteRifleman)]
        [TestCase(UnitKind.MarinePrivate)]
        [TestCase(UnitKind.Footman)]
        [TestCase(UnitKind.Roarer)]
        [TestCase(UnitKind.Mage)]
        [TestCase(UnitKind.Medic)]
        public void EquippedStandingPoseKeepsBootsOnGround(UnitKind kind)
        {
            var model=Spawn(kind,0,out _);
            var scratch=new Mesh();
            try
            {
                var minY=float.PositiveInfinity;
                foreach(var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if(!skin.name.Contains("_Leg"))continue;
                    skin.BakeMesh(scratch,true);
                    foreach(var vertex in scratch.vertices)
                        minY=Mathf.Min(minY,skin.transform.TransformPoint(vertex).y);
                }
                Assert.That(minY,Is.EqualTo(0).Within(.025f),kind+" floats or sinks at rest");
                float target=UnitCatalog.Get(kind).StandingHeight;
                if(kind==UnitKind.Medic)
                {
                    var head=model.GetComponentsInChildren<Transform>().Single(t=>t.name=="head");
                    Assert.That(head.position.y,Is.LessThan(target*.42f),"The staff should provide the healer's extra height.");
                }
                if(target>0)
                {
                    float height=ModelMetrics.Measure(model.transform).size.y*model.transform.lossyScale.y;
                    Assert.That(height,Is.EqualTo(target).Within(.01f));
                }
                else
                {
                    // A zero height opts out of calibration and retains the prefab scale.
                    var prefab=Resources.Load<GameObject>("Units/"+UnitCatalog.Get(kind).Model);
                    Assert.That(model.transform.localScale,Is.EqualTo(prefab.transform.localScale*VisualMetrics.UnitScale));
                }
            }
            finally
            {
                Object.DestroyImmediate(scratch);
                Object.DestroyImmediate(model);
            }
        }

        [TestCase(UnitKind.EliteRifleman,"Elite long rifle")]
        [TestCase(UnitKind.MarinePrivate,"Short flintlock pistol")]
        public void FirearmAimsForwardAtContactAndSharesGeometryAcrossTeams(UnitKind kind,string name)
        {
            var first=Spawn(kind,0,out var weapon);
            var second=Spawn(kind,1,out _);
            try
            {
                MeshFilter Gun(GameObject unit)=>unit.GetComponentsInChildren<MeshFilter>().Single(f=>f.name==name);
                var gun=Gun(first);
                var other=Gun(second);
                Assert.That(gun.sharedMesh,Is.SameAs(other.sharedMesh));
                Assert.That(gun.GetComponent<Renderer>().sharedMaterial,Is.Not.SameAs(other.GetComponent<Renderer>().sharedMaterial));
                var carry=gun.transform.localRotation;
                var animation=first.GetComponentInChildren<Animation>();
                ref readonly var config=ref UnitCatalog.Get(kind);
                var shot=animation[config.AttackClip];
                shot.clip.SampleAnimation(animation.gameObject,shot.length*config.AttackContact);
                weapon.Aim(1);
                Assert.That(Vector3.Dot(-gun.transform.right,first.transform.forward),Is.GreaterThan(.98f));
                weapon.Aim(0);
                Assert.That(Quaternion.Angle(gun.transform.localRotation,carry),Is.LessThan(.01f));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }
    }
}
