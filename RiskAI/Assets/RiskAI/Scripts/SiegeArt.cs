using UnityEngine;
using static RiskAI.UnitArt;
using static RiskAI.UnitArt.Cell;

namespace RiskAI
{
    /// <summary>One rigid casting per moving part. The barrel pivots also drive recoil.</summary>
    internal static class SiegeArt
    {
        public static Transform Mortar(Transform parent,Color team)
        {
            Fit(parent,"Oak carriage",team,Carriage);
            Wheels(parent,false);
            var barrel=Fit(parent,"Mortar barrel",team,ShortGun);
            barrel.SetLocalPositionAndRotation(new(0,.54f,.03f),Quaternion.Euler(43,0,0));
            return barrel;
        }

        public static Transform Artillery(Transform parent,Color team)
        {
            Fit(parent,"Artillery carriage",team,FieldCarriage);
            Wheels(parent,true);
            var barrel=Fit(parent,"Artillery barrel",team,LongGun);
            barrel.SetLocalPositionAndRotation(new(0,.86f,.02f),Quaternion.Euler(72,0,0));
            return barrel;
        }

        public static Transform Tank(Transform parent,Color team)
        {
            Fit(parent,"Tank hull",team,Engine);
            var turret=Fit(parent,"Tank turret",team,Turret);
            turret.localPosition=new(0,1.3f,.1f);
            var barrel=Fit(turret,"Tank barrel",team,TankGun);
            barrel.SetLocalPositionAndRotation(new(0,.02f,.32f),Quaternion.Euler(86,0,0));
            return barrel;
        }

        static void Wheels(Transform root,bool field)
        {
            for(int s=-1;s<=1;s+=2)
                VisualFactory.SpokedWheel(root,field?"Artillery spoked wheel":"Iron bound wheel",
                    field?new(s*.69f,.57f,.05f):new(s*.53f,.34f,0),
                    field?.57f:.33f,field?.13f:.11f,field?10:6,new Color(.42f,.23f,.11f),new Color(.19f,.21f,.25f));
        }

        static void Carriage(Builder b)
        {
            b.Block(new(0,.42f,0),new(.86f,.24f,.94f),Oak);
            b.Block(new(0,.56f,-.30f),new(.78f,.18f,.18f),Team);
            b.Tube(new(-.64f,.34f,0),new(.64f,.34f,0),.09f,.09f,10,Iron,true);
            for(int s=-1;s<=1;s+=2)
            {
                b.Tube(new(s*.61f,.34f,0),new(s*.67f,.34f,0),.074f,.055f,8,Gold,true);
                b.Block(new(s*.32f,.54f,0),new(.12f,.18f,.96f),TeamDark);
                b.Block(new(s*.32f,.42f,.474f),new(.12f,.27f,.04f),Gold);
                b.Block(new(s*.32f,.63f,.19f),new(.13f,.036f,.4f),Gold);
                b.Block(new(s*.32f,.6f,.016f),new(.13f,.20f,.22f),Team);
            }
            b.Block(new(0,.43f,.48f),new(.16f,.16f,.03f),Edge,roll:45);
            b.Block(new(0,.43f,.50f),new(.09f,.09f,.025f),Team,roll:45);
        }

        static void ShortGun(Builder b)
        {
            b.Band(-.08f,.75f,.214f,.18f,Slate);
            b.Band(.02f,.09f,.23f,.23f,Iron);
            b.Band(.28f,.06f,.211f,.211f,Gold);
            b.Band(.64f,.095f,.18f,.233f,Steel);
            b.Band(.735f,.076f,.233f,.233f,Gold);
            b.Band(.811f,.012f,.177f,.177f,Black);
        }

        static void FieldCarriage(Builder b)
        {
            b.Block(new(0,.62f,.05f),new(1.05f,.26f,.62f),Oak);
            b.Tube(new(-.8f,.57f,.05f),new(.8f,.57f,.05f),.11f,.11f,10,Iron,true);
            // Sloped, clipped corners leave the wheel rims visible.
            b.Plate(Team,new(0,0,.065f),new(-.61f,.68f,.36f),new(.61f,.68f,.36f),
                new(.61f,1.16f,.36f),new(.44f,1.32f,.36f),new(-.44f,1.32f,.36f),new(-.61f,1.16f,.36f));
            b.Block(new(0,1.32f,.36f),new(.9f,.044f,.09f),Gold);
            b.Block(new(0,.7f,.36f),new(1.24f,.055f,.09f),TeamDark);
            for(int s=-1;s<=1;s+=2)
            {
                b.Block(new(s*.31f,.34f,-.72f),new(.17f,.17f,1.40f),Oak,-14,-s*12);
                b.Block(new(s*.44f,.16f,-1.34f),new(.21f,.23f,.16f),Iron,-14,-s*12);
                b.Tube(new(s*.78f,.57f,.05f),new(s*.84f,.57f,.05f),.09f,.055f,8,Gold,true);
                b.Block(new(s*.61f,.92f,.36f),new(.045f,.49f,.095f),Gold);
                b.Block(new(s*.53f,1.24f,.36f),new(.045f,.25f,.095f),Gold,roll:s*45);
                b.Block(new(s*.39f,1.03f,.398f),new(.16f,.16f,.018f),Edge,roll:45);
                b.Block(new(s*.39f,1.03f,.416f),new(.094f,.094f,.021f),TeamDark,roll:45);
            }
        }

        static void LongGun(Builder b)
        {
            b.Band(-.25f,1.51f,.20f,.123f,Bronze);
            b.Band(-.24f,.11f,.215f,.215f,Gold);
            b.Band(.53f,.068f,.18f,.18f,Gold);
            b.Band(.96f,.035f,.156f,.156f,Gold);
            b.Band(1.17f,.13f,.135f,.185f,Bronze);
            b.Band(1.3f,.072f,.185f,.185f,Gold);
            b.Band(1.372f,.009f,.115f,.115f,Black);
            b.Oval(new(0,-.29f,0),new(.235f,.24f,.235f),Gold);
        }

        static void Engine(Builder b)
        {
            b.Block(new(0,.54f,0),new(1.35f,.48f,1.86f),Iron);
            b.Block(new(0,.96f,-.12f),new(1.19f,.42f,1.46f),Slate);
            b.Block(new(0,.88f,.73f),new(1.23f,.135f,.60f),Steel,35);
            b.Block(new(0,.81f,.86f),new(.32f,.15f,.31f),Team,35);
            b.Block(new(0,.55f,.94f),new(1.23f,.13f,.12f),Bronze);
            b.Block(new(0,1.02f,.65f),new(.50f,.105f,.1f),Night);
            b.Block(new(0,1.09f,.66f),new(.60f,.04f,.16f),Gold);
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*.743f;
                b.Block(new(x,.36f,0),new(.278f,.52f,1.95f),Night);
                b.Block(new(x,.68f,0),new(.36f,.118f,2.06f),Slate);
                b.Block(new(s*.61f,.93f,-.14f),new(.064f,.30f,1.36f),Team);
                b.Block(new(s*.623f,1.09f,-.14f),new(.075f,.045f,1.37f),Gold);
                for(int i=0;i<4;i++)
                {
                    float z=i*.475f-.7125f;
                    b.Tube(new(s*.876f,.337f,z),new(s*.92f,.337f,z),.202f,.18f,10,Slate,true);
                    b.Tube(new(s*.92f,.337f,z),new(s*.948f,.337f,z),.09f,.068f,8,Bronze,true);
                }
                for(int i=0;i<5;i++)b.Block(new(s*.65f,.92f,-.7f+.27f*i),new(.04f,.075f,.075f),Edge,roll:0,pitch:45);
                for(int i=0;i<4;i++)b.Block(new(x,.18f+i*.12f,.982f),new(.286f,.046f,.054f),Iron);
                b.Tube(new(s*.46f,.65f,.88f),new(s*.46f,.65f,1),.093f,.082f,8,Gold,true);
                b.Tube(new(s*.46f,.65f,1),new(s*.46f,.65f,1.02f),.057f,.057f,8,Cream,true);
            }
            b.Tube(new(0,1.12f,-1.03f),new(0,1.12f,-.51f),.337f,.337f,12,Bronze,true);
            b.Tube(new(0,1.12f,-1.05f),new(0,1.12f,-.97f),.35f,.35f,12,Gold,true);
            Vector3 basePoint=new(.30f,1.12f,-.80f);
            void Stack(float y,float height,float from,float to,Cell c) =>
                b.Tube(basePoint+Vector3.up*y,basePoint+Vector3.up*(y+height),from,to,10,c,true);
            Stack(0,.74f,.143f,.10f,Night);
            Stack(.14f,.09f,.155f,.155f,Bronze);
            Stack(.66f,.05f,.122f,.122f,Gold);
            Stack(.74f,.108f,.10f,.16f,Slate);
            Stack(.848f,.045f,.163f,.163f,Gold);
            Stack(.893f,.007f,.117f,.117f,Black);
        }

        static void Turret(Builder b)
        {
            b.Band(-.18f,.11f,.52f,.52f,Iron);
            b.Band(-.07f,.29f,.51f,.385f,Steel,8);
            b.Band(-.04f,.095f,.51f,.47f,Team,8);
            b.Band(.215f,.035f,.393f,.39f,Gold,8);
            b.Band(.25f,.09f,.233f,.189f,Slate);
            b.Block(new(0,.349f,0),new(.16f,.055f,.043f),Bronze);
        }

        static void TankGun(Builder b)
        {
            b.Band(0,.25f,.174f,.126f,Iron);
            b.Band(.25f,.067f,.145f,.145f,Gold);
            b.Band(.317f,.61f,.11f,.086f,Night);
            b.Band(.927f,.131f,.126f,.126f,Steel);
            b.Band(1.058f,.044f,.13f,.13f,Gold);
            b.Band(1.102f,.011f,.083f,.083f,Black);
        }
    }
}
