using UnityEngine;

namespace RiskAI
{
    /// <summary>Country camp dressing: a hanging swallowtail standard, an open canvas tent and fire stones.</summary>
    static class CampArt
    {
        static readonly Color Wood=new Color(.30f,.19f,.09f),Canvas=new Color(.62f,.54f,.38f),CanvasShade=new Color(.42f,.35f,.24f),CanvasDark=new Color(.11f,.085f,.06f);
        static readonly Color Stone=new Color(.36f,.35f,.32f),Gold=new Color(.72f,.56f,.24f);
        static Mesh cloth,tent;

        /// <summary>Builds the camp under <paramref name="root"/> and returns the owner-coloured cloth.</summary>
        public static Renderer Build(Transform root)
        {
            VisualFactory.Shape(root,PrimitiveType.Cylinder,"Asta",new Vector3(1.1f,1.45f,0),new Vector3(.09f,1.45f,.09f),Wood);
            VisualFactory.Shape(root,PrimitiveType.Cube,"Camp standard crossbar",new Vector3(1.1f,2.72f,-.07f),new Vector3(1.0f,.07f,.07f),Wood);
            VisualFactory.Cone(root,"Camp standard finial",new Vector3(1.1f,2.88f,0),.1f,.26f,Gold,6);
            var banner=Piece(root,"Estandarte del grupo",new Vector3(1.1f,2.69f,-.12f),Cloth(),Color.white);
            // The tent stands behind the standard, clear of the rally point at the camp origin.
            var shelter=Piece(root,"Camp canvas tent",new Vector3(-1.5f,0,1.35f),Tent(),Canvas);
            shelter.sharedMaterials=new[]{VisualFactory.Mat(Canvas),VisualFactory.Mat(CanvasShade),VisualFactory.Mat(CanvasDark)};
            shelter.transform.localRotation=Quaternion.Euler(0,-24,0);
            var ridge=VisualFactory.Shape(shelter.transform,PrimitiveType.Cylinder,"Camp tent ridge pole",new Vector3(0,1.36f,0),new Vector3(.08f,1.36f,.08f),Wood);
            ridge.transform.localRotation=Quaternion.Euler(90,0,0);
            VisualFactory.Shape(shelter.transform,PrimitiveType.Cylinder,"Camp tent post",new Vector3(0,.68f,-1.2f),new Vector3(.08f,.68f,.08f),Wood);
            VisualFactory.Shape(root,PrimitiveType.Cylinder,"Campfire ash",new Vector3(0,.05f,0),new Vector3(1.05f,.03f,1.05f),new Color(.10f,.085f,.07f));
            for(int i=0;i<7;i++)
            {
                float angle=i*Mathf.PI*2/7;
                var stone=VisualFactory.Shape(root,PrimitiveType.Sphere,"Campfire stone",new Vector3(Mathf.Cos(angle)*.66f,.1f,Mathf.Sin(angle)*.66f),new Vector3(.3f,.22f,.26f),Stone);
                stone.transform.localRotation=Quaternion.Euler(0,i*53,0);
            }
            return banner;
        }

        static Renderer Piece(Transform root,string name,Vector3 position,Mesh mesh,Color color)
        {
            var go=new GameObject(name);go.transform.SetParent(root,false);go.transform.localPosition=position;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=VisualFactory.Mat(color);return renderer;
        }

        // Double-sided cloth hanging from the bar, leaning towards the RTS camera at the hem.
        static Mesh Cloth()
        {
            if(cloth)return cloth;
            Vector3 a=new Vector3(-.42f,0,0),b=new Vector3(.42f,0,0),c=new Vector3(.42f,-1.25f,-.16f),d=new Vector3(0,-.92f,-.12f),e=new Vector3(-.42f,-1.25f,-.16f);
            // RISKAI_SHARED_ASSET: one camp standard mesh, built once.
            cloth=new Mesh{name="Camp swallowtail standard"};
            cloth.SetVertices(new[]{a,b,c,d,e,a,b,c,d,e});
            cloth.SetTriangles(new[]{0,1,3, 1,2,3, 0,3,4, 5,8,6, 6,8,7, 5,9,8},0);
            cloth.RecalculateNormals();cloth.RecalculateBounds();return cloth;
        }

        // Ridge tent: sloped canvas (submesh 0), shaded gables with an open flap (submesh 1), dark interior (submesh 2).
        static Mesh Tent()
        {
            if(tent)return tent;
            const float w=.95f,h=1.35f,l=1.15f;
            Vector3 fl=new Vector3(-w,0,-l),fr=new Vector3(w,0,-l),ft=new Vector3(0,h,-l),bl=new Vector3(-w,0,l),br=new Vector3(w,0,l),bt=new Vector3(0,h,l);
            Vector3 flapL=new Vector3(-.34f,0,-l+.12f),flapR=new Vector3(.34f,0,-l+.12f);
            // RISKAI_SHARED_ASSET: one camp tent mesh, built once.
            tent=new Mesh{name="Camp ridge tent",subMeshCount=3};
            tent.SetVertices(new[]{fl,ft,bt,bl, fr,br,bt,ft, fl,flapL,ft, fr,ft,flapR, bl,bt,br, new Vector3(-w*.86f,.02f,-l+.3f),new Vector3(0,h*.88f,-l+.3f),new Vector3(w*.86f,.02f,-l+.3f)});
            tent.SetTriangles(new[]{0,3,2,0,2,1, 4,7,6,4,6,5},0);
            tent.SetTriangles(new[]{8,10,9, 11,13,12, 14,16,15},1);
            tent.SetTriangles(new[]{17,18,19},2);
            tent.RecalculateNormals();tent.RecalculateBounds();return tent;
        }
    }
}
