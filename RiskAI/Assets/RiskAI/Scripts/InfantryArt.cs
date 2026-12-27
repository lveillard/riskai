using RiskAI.Core;
using UnityEngine;
using static RiskAI.UnitArt;
using static RiskAI.UnitArt.Cell;

namespace RiskAI
{
    /// <summary>Rigid accessories use the same head, chest and weapon sockets as the animated body.</summary>
    internal static class InfantryArt
    {
        public static Transform Dress(GameObject model,UnitKind kind,int team)
        {
            if(!model)return null;
            string marker=kind switch
            {
                UnitKind.EliteRifleman=>"Elite rifleman identity",
                UnitKind.Roarer=>"Roarer identity",
                UnitKind.MarinePrivate=>"Marine private identity",
                _=>"Regimental uniform"
            };
            if(model.transform.Find(marker))return null;
            var parts=model.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name)
            {
                foreach(var part in parts)if(part.name==name)return part;
                return null;
            }
            var head=Bone("head");
            var chest=Bone("chest");
            var hand=Bone("handslot.r");
            if(!head||!chest||!hand)return null;
            var tint=VisualFactory.TeamMaterialColor(team);
            new GameObject(marker).transform.SetParent(model.transform,false);
            if(kind==UnitKind.EliteRifleman||kind==UnitKind.MarinePrivate||kind==UnitKind.Roarer)
            {
                foreach(var p in parts)
                    if(p.name is "Rogue_Head_Hooded" or "1H_Crossbow" or "2H_Crossbow" or "Knife_Offhand" or "Procedural crossbow"
                        || (kind!=UnitKind.EliteRifleman&&p.name=="Rogue_Cape"))p.gameObject.SetActive(false);
            }
            if(kind is UnitKind.Mage or UnitKind.Medic)
            {
                var hat=Bone("Mage_Hat");
                if(hat)hat.gameObject.SetActive(false);
            }
            switch(kind)
            {
                case UnitKind.EliteRifleman:
                    Fit(head,"Grenadier shako",tint,Marksman).localScale=Vector3.one*1.16f;
                    Fit(chest,"Cartridge baldric",tint,Bandolier);
                    return Fit(hand,"Elite long rifle",tint,Rifle);
                case UnitKind.MarinePrivate:
                    Fit(head,"Tricorn crown",tint,Sailor).localScale=Vector3.one*1.21f;
                    Fit(chest,"Marine collar",tint,Collar);
                    Fit(hand,"Short flintlock pistol",tint,Pistol);
                    break;
                case UnitKind.Roarer:
                    Fit(head,"Roarer iron cap",tint,Herald).localScale=Vector3.one*1.12f;
                    Fit(chest,"Roarer team banner",tint,Standard);
                    Fit(hand,"Roarer war horn",tint,Horn);
                    break;
                case UnitKind.Footman:
                    Fit(head,"Guard crest",tint,Crest).localPosition=Vector3.up*.546f;
                    var shield=Bone("Badge_Shield");
                    if(shield)
                    {
                        shield.gameObject.SetActive(false);
                        var heater=Fit(shield.parent,"Gilt heater",tint,Shield);
                        heater.localPosition=shield.localPosition+new Vector3(0,.25f,.065f);
                        heater.localRotation=Quaternion.Euler(-77,0,0);
                    }
                    break;
                case UnitKind.Archer:
                    Fit(head,"Scout pin",tint,Feather);
                    Fit(chest,"Scout harness",tint,Quiver);
                    return Bone("Procedural crossbow");
                case UnitKind.Mage:
                    Fit(chest,"Star mantle",tint,Mantle);
                    Fit(head,"Star circlet",tint,Circlet);
                    break;
                case UnitKind.Medic:
                    var coif=Fit(head,"Healer coif",tint,Coif);
                    coif.localPosition=new(0,.189f,0);
                    coif.localScale=Vector3.one*1.435f;
                    var staff=Bone("2H_Staff");
                    if(staff)staff.gameObject.SetActive(false);
                    Fit(chest,"Apothecary mantle",tint,Satchel);
                    return Fit(hand,"Restoration staff",tint,Restoration);
            }
            return null;
        }

        static void Face(Builder b,bool veteran)
        {
            b.Oval(new(0,.255f,.01f),new(.734f,.716f,.69f),Skin);
            b.Oval(new(0,.31f,-.105f),new(.77f,.70f,.63f),Hair);
            for(int s=-1;s<=1;s+=2)
            {
                b.Oval(new(.349f*s,.217f,.014f),new(.104f,.145f,.117f),Skin);
                b.Oval(new(s*.317f,.285f,.097f),new(.091f,.282f,.21f),Hair,roll:-s*9);
                b.Oval(new(s*.144f,.248f,.32f),new(.074f,.112f,.042f),Black,yaw:s*18);
                b.Block(new(s*.144f,.337f,.318f),new(.159f,.036f,.048f),Hair,yaw:s*24,roll:s*11);
                if(veteran)b.Oval(new(s*.104f,.108f,.313f),new(.249f,.104f,.085f),Hair,yaw:s*18,roll:-s*11);
            }
            b.Oval(new(0,.174f,.348f),new(.093f,.1f,.082f),Rose);
            if(!veteran)b.Block(new(.018f,.096f,.313f),new(.104f,.019f,.029f),Hair,roll:6);
        }

        static void Diamond(Builder b,Vector3 centre,float size,Cell metal,Cell stone)
        {
            b.Block(centre,new(size,size,.04f),metal,roll:45);
            b.Block(centre+Vector3.forward*.025f,new(size*.55f,size*.55f,.023f),stone,roll:45);
        }

        static void Marksman(Builder b)
        {
            Face(b,true);
            b.Band(.378f,.405f,.384f,.438f,Navy);
            b.Band(.385f,.072f,.397f,.406f,Team);
            b.Band(.46f,.024f,.404f,.407f,Gold);
            b.Band(.764f,.039f,.443f,.446f,Gold);
            b.Band(.803f,.035f,.441f,.405f,TeamDark);
            b.Oval(new(0,.375f,.307f),new(.709f,.07f,.46f),Night,8);
            Diamond(b,new(0,.602f,.412f),.176f,Gold,Team);
            for(int s=-1;s<=1;s+=2)
            {
                b.Tube(new(.13f*s,.60f,.395f),new(.325f*s,.695f,.241f),.021f,.034f,5,Edge);
                b.Tube(new(.333f*s,.411f,.184f),new(.271f*s,.106f,.20f),.024f,.018f,5,Bronze);
            }
            b.Oval(new(-.305f,.911f,.135f),new(.168f,.425f,.212f),Team,12,0,20);
            b.Oval(new(-.36f,1.08f,.167f),new(.136f,.19f,.186f),Cream,14,0,20);
            b.Oval(new(-.28f,.8f,.185f),new(.173f,.108f,.183f),Gold);
        }

        static void Bandolier(Builder b)
        {
            for(int s=-1;s<=1;s+=2)
            {
                b.Oval(new(s*.385f,.032f,.017f),new(.391f,.17f,.493f),Navy,roll:-s*18);
                b.Oval(new(s*.397f,-.021f,.015f),new(.396f,.119f,.489f),Gold,roll:-s*18);
            }
            b.Block(new(0,-.157f,.292f),new(.118f,.62f,.065f),Leather,roll:49);
            for(int i=0;i<5;i++)
            {
                var p=new Vector3(-.158f+i*.076f,-.021f-i*.066f,.337f);
                b.Block(p,new(.054f,.111f,.041f),Bronze,roll:49);
                b.Block(p+new Vector3(-.041f,.036f,0),new(.057f,.029f,.048f),Edge,roll:49);
            }
            b.Block(new(-.298f,-.369f,.146f),new(.2f,.183f,.162f),Night,yaw:-25);
            b.Block(new(-.319f,-.354f,.22f),new(.15f,.063f,.043f),Gold,yaw:-25);
        }

        // The ranged clips rotate the right slot. Its -X axis points at the
        // target at contact, +Y is the sight line and Z runs across the stock.
        static void Rifle(Builder b)
        {
            b.Plate(Oak,new(0,0,.117f),new(-.13f,.054f,0),new(.32f,-.118f,0),new(.56f,-.174f,0),
                new(.57f,.033f,0),new(.27f,.096f,0),new(-.13f,.116f,0));
            b.Block(new(.56f,-.061f,0),new(.039f,.23f,.136f),Bronze);
            b.Block(new(-.39f,.053f,0),new(.73f,.099f,.104f),Oak);
            b.Tube(new(.115f,.124f,0),new(-.999f,.124f,0),.064f,.046f,10,Slate,true);
            foreach(float x in new[]{-.746f,-.453f,-.15f})
                b.Block(new(x,.087f,0),new(.037f,.166f,.132f),Gold);
            b.Tube(new(-.94f,.124f,0),new(-1.007f,.124f,0),.057f,.062f,10,Gold,true);
            b.Tube(new(-1.008f,.124f,0),new(-1.014f,.124f,0),.039f,.039f,10,Black,true);
            b.Block(new(-.881f,.18f,0),new(.061f,.047f,.035f),Iron);
            b.Tube(new(-.34f,.228f,0),new(.051f,.228f,0),.042f,.05f,8,Night,true);
            for(int s=-1;s<=1;s+=2)
            {
                b.Block(new(-.04f,.071f,.058f*s),new(.236f,.078f,.025f),Bronze);
                b.Block(new(-.014f,.117f,.07f*s),new(.063f,.032f,.037f),Gold);
            }
            foreach(float x in new[]{-.30f,.005f})
            {
                b.Block(new(x,.184f,0),new(.032f,.095f,.058f),Iron);
                b.Tube(new(x,.228f,0),new(x-.03f,.228f,0),.056f,.056f,8,Gold,true);
            }
        }

        static void Sailor(Builder b)
        {
            Face(b,false);
            b.Tricorn(Vector3.zero,1);
        }

        static void Collar(Builder b)
        {
            for(int s=-1;s<=1;s+=2)
            {
                b.Block(new(.132f*s,-.101f,.274f),new(.119f,.389f,.046f),Navy,roll:-s*38);
                b.Block(new(.164f*s,-.118f,.292f),new(.03f,.366f,.028f),Cream,roll:-s*38);
            }
            Diamond(b,new(0,-.251f,.31f),.094f,Gold,Team);
        }

        static void Pistol(Builder b)
        {
            b.Block(new(.033f,-.03f,0),new(.122f,.32f,.11f),Oak,roll:22);
            b.Block(new(-.201f,.062f,0),new(.486f,.106f,.13f),Oak);
            b.Tube(new(.038f,.133f,0),new(-.52f,.133f,0),.066f,.052f,9,Steel,true);
            b.Tube(new(-.45f,.133f,0),new(-.54f,.133f,0),.07f,.085f,9,Gold,true);
            b.Tube(new(-.542f,.133f,0),new(-.55f,.133f,0),.057f,.057f,9,Night,true);
            b.Block(new(-.083f,.076f,0),new(.196f,.075f,.166f),Gold);
            b.Block(new(-.018f,.18f,0),new(.069f,.125f,.083f),Iron,roll:22);
            b.Oval(new(.105f,-.166f,0),new(.146f,.09f,.138f),Bronze);
        }

        static void Herald(Builder b)
        {
            Face(b,true);
            b.Oval(new(0,.039f,.185f),new(.622f,.456f,.41f),Hair,15);
            for(int s=-1;s<=1;s+=2)
            {
                b.Tube(new(.13f*s,.12f,.33f),new(.086f*s,-.22f,.312f),.10f,.054f,7,Russet,true);
                b.Tube(new(.096f*s,-.12f,.32f),new(.091f*s,-.18f,.316f),.078f,.074f,8,Gold,true);
                b.Tube(new(.256f*s,.487f,0),new(.509f*s,.541f,0),.122f,.092f,8,Bronze,true);
                b.Tube(new(.473f*s,.534f,0),new(.64f*s,.66f,0),.102f,.063f,8,Cream);
                b.Tube(new(.64f*s,.66f,0),new(.68f*s,.866f,0),.064f,.006f,8,Cream);
            }
            b.Oval(new(0,.426f,0),new(.828f,.509f,.804f),Slate);
            b.Band(.359f,.076f,.417f,.42f,Gold);
            Diamond(b,new(0,.445f,.407f),.119f,Bronze,Team);
        }

        static void Standard(Builder b)
        {
            b.Tube(new(.21f,-.41f,-.36f),new(.21f,1.98f,-.36f),.04f,.034f,7,Oak,true);
            b.Tube(new(.21f,1.96f,-.36f),new(.21f,2.185f,-.36f),.093f,0,6,Gold);
            b.Block(new(.55f,1.9f,-.36f),new(.796f,.062f,.068f),Gold);
            for(int s=-1;s<=1;s+=2)
            {
                float x=.55f+s*.314f;
                b.Plate(Team,new(0,0,.033f),new(.55f,1.88f,-.36f),new(x,1.88f,-.36f),new(x,.794f,-.36f),new(.55f,1.06f,-.36f));
                b.Block(new(x,1.346f,-.36f),new(.037f,1.08f,.055f),TeamDark);
                b.Oval(new(.321f*s,.026f,0),new(.414f,.234f,.44f),Leather);
                b.Oval(new(.34f*s,.061f,.023f),new(.34f,.153f,.389f),Wood);
            }
            b.Block(new(.55f,1.49f,-.36f),new(.31f,.31f,.057f),Gold,roll:45);
            b.Block(new(.55f,1.49f,-.36f),new(.179f,.179f,.069f),TeamDark,roll:45);
            b.Block(new(0,-.165f,.306f),new(.088f,.58f,.068f),Leather,roll:-51);
            b.Tube(new(-.61f,-.39f,0),new(-.38f,-.39f,0),.205f,.205f,10,Team,true);
            for(int i=0;i<2;i++)
            {
                float x=-.625f+i*.211f;
                b.Tube(new(x,-.39f,0),new(x+.042f,-.39f,0),.224f,.224f,10,Gold,true);
            }
            b.Tube(new(-.631f,-.39f,0),new(-.624f,-.39f,0),.186f,.186f,10,Cream,true);
        }

        static void Horn(Builder b)
        {
            Vector3 p=new(-.046f,-.18f,0);
            float radius=.032f;
            for(int i=1;i<=8;i++)
            {
                float t=i/8f;
                var end=new Vector3(-.046f+.55f*t*t,-.18f+.90f*t,0);
                float r=.032f+.166f*t*t;
                b.Tube(p,end,radius,r,10,i==4?Bronze:Cream);
                p=end;radius=r;
            }
            var v=new Vector3(1.1f,.9f,0).normalized;
            b.Tube(p-v*.03f,p+v*.046f,.224f,.24f,12,Gold,true);
            b.Tube(p+v*.047f,p+v*.05f,.193f,.193f,12,Hair,true);
            b.Tube(p+v*.05f,p+v*.053f,.123f,.123f,12,Night,true);
        }

        static void Crest(Builder b)
        {
            // A short swept comb leaves the visor clear.
            b.Oval(new(0,.651f,-.045f),new(.169f,.164f,.364f),Bronze);
            b.Oval(new(0,.792f,-.089f),new(.154f,.231f,.554f),Team,12);
            b.Oval(new(0,.751f,-.338f),new(.145f,.14f,.378f),TeamDark,-29);
            for(int s=-1;s<=1;s+=2)
                b.Tube(new(.27f*s,.409f,.025f),new(.404f*s,.409f,.025f),.085f,.066f,8,Gold,true);
        }

        static void Shield(Builder b)
        {
            // The left socket's +Z is the outside of the shield in the guard pose.
            var rot=Quaternion.LookRotation(Vector3.up,Vector3.left);
            b.Heater(Vector3.zero,rot,.89f,1.03f,.081f,Gold,Night);
            b.Heater(new(0,0,.043f),rot,.795f,.92f,.027f,Team,TeamDark);
            Diamond(b,new(0,.045f,.084f),.274f,Edge,Navy);
        }

        static void Feather(Builder b)
        {
            b.Oval(new(.471f,.577f,.135f),new(.114f,.218f,.242f),Leather,yaw:-20);
            b.Oval(new(.514f,.577f,.152f),new(.095f,.156f,.163f),Gold,yaw:-20);
            b.Oval(new(.545f,.577f,.174f),new(.067f,.094f,.099f),Navy,yaw:-20);
            b.Oval(new(.532f,.814f,-.044f),new(.091f,.601f,.158f),Cream,-42,0,-10);
            b.Tube(new(.535f,.645f,.096f),new(.634f,1.08f,-.291f),.022f,.005f,5,Bronze);
        }

        static void Quiver(Builder b)
        {
            b.Block(new(0,-.172f,.292f),new(.10f,.629f,.058f),Leather,roll:-50);
            Diamond(b,new(.09f,-.10f,.33f),.092f,Gold,TeamDark);
            b.Tube(new(-.10f,-.49f,-.29f),new(-.491f,.28f,-.378f),.09f,.135f,8,Leather,true);
            b.Tube(new(-.455f,.2f,-.369f),new(-.491f,.278f,-.378f),.139f,.142f,8,Gold,true);
            for(int i=-1;i<=1;i++)
            {
                float x=-.835f+i*.094f,y=.762f-.072f*i;
                b.Tube(new(-.48f+i*.082f,.251f,-.376f),new(x,y,-.414f),.014f,.014f,5,Wood);
                b.Block(new(x+.025f,y-.062f,-.414f),new(.042f,.142f,.072f),Cream,roll:32);
            }
        }

        static void Circlet(Builder b)
        {
            b.Band(.618f,.062f,1.015f,1.049f,Navy,16);
            b.Band(.679f,.029f,1.055f,1.025f,Gold,16);
            b.Band(.706f,.074f,1.025f,.57f,Team,16);
            b.Band(.744f,.425f,.552f,.297f,Team);
            b.Band(.76f,.154f,.561f,.459f,Navy);
            b.Band(.91f,.026f,.468f,.451f,Gold);
            Diamond(b,new(0,.865f,.505f),.157f,Gold,Aqua);
            b.Tube(new(0,1.09f,0),new(-.078f,1.365f,-.106f),.323f,.189f,10,Team,true);
            b.Tube(new(-.074f,1.31f,-.1f),new(-.221f,1.471f,-.244f),.213f,.122f,10,Team,true);
            b.Tube(new(-.209f,1.421f,-.23f),new(-.385f,1.356f,-.407f),.134f,.018f,9,Team,true);
            b.Oval(new(-.388f,1.34f,-.409f),new(.131f,.131f,.131f),Gold);
        }

        static void Restoration(Builder b)
        {
            // The staff carries the healer's height above the coif. The shaft
            // curves away from the face and the open crown faces the battleground.
            b.Tube(new(0,-.54f,0),new(0,.82f,0),.044f,.054f,8,Oak,true);
            b.Band(-.56f,.103f,.061f,.059f,Gold);
            b.Band(.70f,.122f,.064f,.072f,Gold);
            b.Tube(new(0,.80f,0),new(0,1.44f,.14f),.054f,.05f,8,Oak);
            b.Tube(new(0,1.43f,.14f),new(0,2.1f,.14f),.05f,.06f,8,Oak);
            b.Tube(new(0,1.94f,.14f),new(0,2.14f,.14f),.068f,.128f,9,Gold,true);
            b.Tube(new(0,2.09f,.14f),new(0,2.18f,.14f),.137f,.14f,9,Team,true);
            for(int s=-1;s<=1;s+=2)
            {
                var basePoint=new Vector3(0,2.14f,.14f);
                var bend=basePoint+new Vector3(0,.226f,s*.254f);
                var end=basePoint+new Vector3(0,.52f,s*.187f);
                b.Tube(basePoint,bend,.074f,.052f,7,Gold);
                b.Tube(bend,end,.054f,.009f,7,Edge);
            }
            b.Oval(new(0,2.45f,.14f),new(.315f,.422f,.315f),Aqua);
        }

        static void Mantle(Builder b)
        {
            for(int s=-1;s<=1;s+=2)
            {
                b.Oval(new(.339f*s,.012f,0),new(.375f,.21f,.498f),Navy,roll:-s*15);
                b.Block(new(.135f*s,-.081f,.272f),new(.103f,.34f,.05f),Navy,roll:-s*47);
                b.Block(new(.178f*s,-.086f,.299f),new(.028f,.342f,.022f),Gold,roll:-s*47);
            }
            Diamond(b,new(0,-.19f,.32f),.138f,Edge,Aqua);
        }

        static void Coif(Builder b)
        {
            b.Oval(new(0,.41f,-.078f),new(.868f,.572f,.814f),Cream);
            b.Band(.344f,.137f,.407f,.421f,Pearl);
            b.Band(.342f,.034f,.415f,.413f,Gold);
            b.Block(new(0,.436f,.406f),new(.193f,.067f,.033f),Team);
            b.Block(new(0,.436f,.406f),new(.067f,.193f,.033f),Team);
            for(int s=-1;s<=1;s+=2)
                b.Oval(new(.352f*s,.187f,-.104f),new(.154f,.531f,.433f),Cream,10);
        }

        static void Satchel(Builder b)
        {
            b.Block(new(0,-.16f,.294f),new(.084f,.609f,.06f),Leather,roll:-48);
            b.Block(new(-.331f,-.382f,.15f),new(.262f,.264f,.185f),Oak,yaw:-23);
            b.Block(new(-.37f,-.345f,.235f),new(.277f,.148f,.061f),Cream,yaw:-23);
            b.Block(new(-.371f,-.351f,.27f),new(.112f,.039f,.037f),Team,yaw:-23);
            b.Block(new(-.371f,-.351f,.27f),new(.039f,.112f,.037f),Team,yaw:-23);
            Diamond(b,new(.08f,-.086f,.33f),.094f,Gold,Aqua);
        }
    }
}
