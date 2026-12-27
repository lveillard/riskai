using UnityEngine;
using static RiskAI.UnitArt;
using static RiskAI.UnitArt.Cell;

namespace RiskAI
{
    internal static class FleetDetails
    {
        public static void Pennant(Builder b)
        {
            b.Tube(new(0,-.28f,0),new(0,.085f,0),.046f,.024f,7,Gold,true);
            b.Flag(new Vector3[]{new(0,-.12f,-.41f),new(0,0,0),new(0,-.26f,0),
                new(0,-.31f,-.83f),new(0,-.15f,-.61f),new(0,.02f,-.83f),new(0,0,0)},Team);
            b.Block(new(0,-.13f,-.195f),new(.023f,.12f,.12f),Edge,45);
        }

        public static void Gun(Builder b)
        {
            b.Tube(Vector3.zero,Vector3.up*.89f,1.3f,.93f,8,Night);
            b.Tube(Vector3.up*.73f,Vector3.up*.85f,1.075f,1.075f,8,Bronze);
            b.Band(.86f,.13f,1.15f,1.15f,Slate,8);
            b.Band(.99f,.015f,.75f,.75f,Black,8);
        }

        public static void SeaLion(Builder b)
        {
            b.Oval(new(0,0,-.06f),new(.82f,.75f,.50f),Bronze);
            b.Oval(new(0,.04f,.05f),new(.55f,.52f,.45f),Gold);
            for(int s=-1;s<=1;s+=2)
            {
                b.Tube(new(s*.16f,.18f,0),new(s*.27f,.34f,0),.12f,.06f,6,Edge,true);
                b.Block(new(s*.13f,.106f,.247f),new(.12f,.044f,.04f),Night,roll:s*18);
                b.Oval(new(s*.096f,-.05f,.24f),new(.23f,.2f,.17f),Edge);
            }
            b.Oval(new(0,.006f,.316f),new(.15f,.08f,.08f),Night);
        }

        public static void Skull(Builder b)
        {
            b.Plate(Cream,new(0,0,.056f),new(-.13f,-.15f,0),new(.13f,-.15f,0),new(.23f,-.018f,0),
                new(.20f,.148f,0),new(.12f,.215f,0),new(-.12f,.215f,0),new(-.20f,.148f,0),new(-.23f,-.018f,0));
            for(int s=-1;s<=1;s+=2)
            {
                b.Block(new(s*.1f,.02f,.031f),new(.133f,.08f,.022f),Night,roll:s*19);
                b.Block(new(s*.081f,-.175f,0),new(.066f,.106f,.06f),Cream);
                b.Tube(new(s*.175f,.1f,0),new(s*.32f,.22f,-.025f),.074f,.014f,6,Gold);
            }
            b.Block(new(0,-.18f,0),new(.061f,.12f,.06f),Cream);
            b.Block(new(0,-.078f,.032f),new(.05f,.05f,.015f),Night,roll:45);
        }

        public static void Paddle(Builder b)
        {
            b.Band(-.067f,.134f,.49f,.49f,Night);
            b.Band(-.075f,.15f,.416f,.416f,TeamDark);
            for(int i=0;i<6;i++)b.Block(Vector3.zero,new(.89f,.166f,.036f),Gold,yaw:i*30);
            b.Band(-.11f,.22f,.17f,.17f,Bronze,8);
            b.Band(-.13f,.26f,.11f,.11f,Gold,8);
        }

        public static void Cargo(Builder b)
        {
            b.Block(Vector3.zero,new(.43f,.36f,.42f),Wood);
            for(int s=-1;s<=1;s+=2)
                b.Block(new(.135f*s,0,0),new(.048f,.38f,.44f),Leather);
            b.Block(new(0,.188f,0),new(.46f,.024f,.056f),TeamDark);
        }

        public static void Shell(Builder b)
        {
            b.Oval(Vector3.zero,Vector3.one,Slate);
            for(int i=-2;i<=2;i++)
            {
                float z=i*.155f;
                float r=Mathf.Sqrt(.25f-z*z);
                for(int j=-4;j<4;j++)
                {
                    Vector3 P(int k)=>new((r+.005f)*Mathf.Sin(k*.39f),(r+.005f)*Mathf.Cos(k*.39f),z);
                    b.Tube(P(j),P(j+1),.019f,.019f,5,i==0?Gold:Iron);
                }
            }
            b.Block(new(0,.49f,0),new(.27f,.058f,.156f),Team);
            b.Block(new(0,.522f,0),new(.15f,.022f,.075f),Edge);
        }
    }
}
