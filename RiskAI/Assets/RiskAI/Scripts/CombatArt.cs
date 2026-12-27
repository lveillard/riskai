using RiskAI.Core;
using UnityEngine;
using static RiskAI.UnitArt;
using static RiskAI.UnitArt.Cell;

namespace RiskAI
{
    // One immutable palette mesh per shape, shared by every live flight or pulse.
    // The local forward axis is the trajectory. The impact plane is local XZ.
    internal static class CombatArt
    {
        internal enum Shape { Bolt, Round, Orb, Shell, Cannonball, Spark, Arcane, Blast, Runes, Shock, Count }
        static readonly Mesh[] shapes=new Mesh[(int)Shape.Count];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => System.Array.Clear(shapes,0,shapes.Length);

        public static Mesh Shared(Shape shape)
        {
            int index=(int)shape;
            if(shapes[index])return shapes[index];
            var b=new Builder();
            switch(shape)
            {
                case Shape.Bolt: Bolt(b);break;
                case Shape.Round:
                    b.Tube(new(0,0,-.40f),Vector3.zero,.004f,.024f,5,Ember);
                    b.Tube(Vector3.zero,new(0,0,.14f),.027f,.018f,6,Edge,true);
                    b.Tube(new(0,0,.14f),new(0,0,.195f),.018f,0,6,Pearl);
                    break;
                case Shape.Orb: Orb(b);break;
                case Shape.Shell: Shell(b);break;
                case Shape.Cannonball:
                    b.Oval(Vector3.zero,new(.27f,.27f,.27f),Iron);
                    b.Tube(new(0,0,-.08f),new(0,0,-.32f),.083f,.023f,7,Ember);
                    b.Oval(new(-.018f,.033f,-.265f),new(.156f,.149f,.22f),Mist);
                    b.Oval(new(.041f,.062f,-.407f),new(.086f,.095f,.13f),Slate);
                    break;
                case Shape.Spark: Burst(b,6,false);break;
                case Shape.Arcane:
                    b.Tube(new(0,-.42f,0),Vector3.zero,0,.32f,6,Amethyst);
                    b.Tube(Vector3.zero,new(0,.63f,0),.32f,0,6,Aqua);
                    Burst(b,5,true);
                    break;
                case Shape.Blast:
                    b.Oval(new(0,.075f,0),new(.73f,.45f,.73f),Ember);
                    for(int i=0;i<7;i++)
                    {
                        var dir=Quaternion.Euler(0,51*i,0)*Vector3.forward;
                        var rim=dir*(i%2==0?.45f:.34f);
                        b.Tube(rim*.35f,rim+Vector3.up*(.38f+.19f*(i%3)),.135f,.008f,5,i%2==0?Ember:Edge);
                    }
                    b.Tube(Vector3.zero,Vector3.up*.73f,.245f,0,6,Edge);
                    break;
                case Shape.Runes: Halo(b,true);break;
                case Shape.Shock: Halo(b,false);break;
                default:throw new System.ArgumentOutOfRangeException(nameof(shape));
            }
            return shapes[index]=b.ToMesh("Combat "+shape);
        }

        static void Bolt(Builder b)
        {
            b.Block(new(0,0,-.02f),new(.043f,.043f,.62f),Oak);
            b.Block(new(0,0,.245f),new(.052f,.052f,.064f),Bronze);
            b.Tube(new(0,0,.27f),new(0,0,.47f),.055f,0,4,Steel,true);
            foreach(var axis in new[]{Vector3.right,Vector3.up})
            {
                Vector3 p=new(0,0,-.36f),q=new(0,0,-.18f);
                b.Vane(p-axis*.065f,p+axis*.065f,q+axis*.015f,q-axis*.015f,Cream);
            }
        }

        static void Orb(Builder b)
        {
            b.Oval(Vector3.zero,Vector3.one*.207f,Aqua);
            b.Tube(new(0,0,-.39f),Vector3.zero,0,.085f,7,Amethyst);
            // Three swept filaments leave the bright core exposed from above.
            for(int i=0;i<3;i++)
            {
                var spin=Quaternion.Euler(0,0,120*i);
                var a=spin*new Vector3(.052f,0,.084f);
                var b1=spin*new Vector3(.135f,.04f,-.05f);
                var c=spin*new Vector3(.06f,.096f,-.22f);
                b.Tube(a,b1,.009f,.019f,4,Pearl);
                b.Tube(b1,c,.019f,.014f,4,Amethyst);
                b.Tube(c,spin*new Vector3(-.03f,0,-.49f),.014f,.001f,4,Aqua);
            }
        }

        static void Shell(Builder b)
        {
            b.Tube(new(0,0,-.12f),new(0,0,.065f),.081f,.09f,8,Night,true);
            b.Tube(new(0,0,.065f),new(0,0,.184f),.09f,.02f,8,Slate,true);
            b.Tube(new(0,0,.027f),new(0,0,.061f),.093f,.093f,8,Gold);
            b.Tube(new(0,0,-.108f),new(0,0,-.077f),.089f,.089f,8,Bronze);
            for(int i=-1;i<=1;i++)
                b.Tube(new(i*.036f,0,-.123f),new(i*.044f,i*.037f,i==0?-.51f:-.32f),.038f,.002f,5,i==0?Ember:Edge);
        }

        static void Burst(Builder b,int count,bool magic)
        {
            for(int i=0;i<count;i++)
            {
                var ray=Quaternion.Euler(0,i*360f/count,0)*new Vector3(0,i%2==0?.45f:.12f,.58f);
                b.Tube(ray*.14f,ray,.109f,.004f,4,i%2==0?Team:magic?Aqua:Edge,true);
            }
            b.Tube(new(0,-.16f,0),new(0,.79f,0),.23f,0,6,magic?Pearl:Team);
        }

        static void Halo(Builder b,bool magic)
        {
            const int segments=24;
            for(int i=0;i<segments;i++)
            {
                if(magic&&i%4==3)continue;
                var a=Quaternion.Euler(0,15*i,0)*Vector3.forward;
                var z=Quaternion.Euler(0,15*(i+1),0)*Vector3.forward;
                b.Vane(a*.39f,a*.5f,z*.5f,z*.39f,magic?Aqua:Team);
                if(i%4!=0)continue;
                if(magic)b.Block(a*.57f,new(.082f,.052f,.082f),Amethyst,yaw:15*i+45);
                else b.Tube(a*.48f,a*.69f+Vector3.up*.21f,.028f,.003f,4,Edge);
            }
        }
    }
}
