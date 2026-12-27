using System.Collections.Generic;
using RiskAI.Core;
using UnityEngine;

namespace RiskAI
{
    /// <summary>Shared, point-sampled palette and rigid parts. A recipe runs once per named
    /// part. Its UVs select the same colours on every team, including cavalry.</summary>
    internal static class UnitArt
    {
        internal enum Cell
        {
            Coat, CoatDark, Steel, Iron, Team, Gold, Leather, Wood, Black, TeamDark, Cream, Navy,
            Hoof, Plume, Skin, Bronze, Edge, Hair, Russet, Rose, Pearl, Slate, Aqua, Night, Oak, Ember, Mist, Amethyst, Count
        }

        static readonly Dictionary<(UnitKind,Color),Material> materials=new();
        static readonly Dictionary<string,Mesh> meshes=new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){materials.Clear();meshes.Clear();}

        internal static Transform Fit(Transform parent,string name,Color team,System.Action<Builder> recipe)
        {
            if(!meshes.TryGetValue(name,out var mesh)||!mesh)
            {
                var b=new Builder();
                recipe(b);
                mesh=meshes[name]=b.ToMesh(name);
            }
            var part=new GameObject(name);
            part.transform.SetParent(parent,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial=Palette(team);
            return part.transform;
        }

        static Vector2 UV(Cell cell) => new Vector2(((int)cell+.5f)/32f,.5f);

        internal static Material Palette(Color teamColor, UnitKind kind=UnitKind.Footman, Color coat=default,
            Color dark=default, Color armour=default)
        {
            var key=(kind,teamColor);
            if(materials.TryGetValue(key,out var found)&&found)return found;

            var pixels=new Color[32];
            pixels[(int)Cell.Coat]=coat;pixels[(int)Cell.CoatDark]=dark;
            pixels[(int)Cell.Steel]=kind==UnitKind.Footman?new Color(.61f,.69f,.78f):armour;pixels[(int)Cell.Iron]=new Color(.26f,.28f,.3f);
            pixels[(int)Cell.Team]=teamColor;pixels[(int)Cell.Gold]=new Color(.86f,.66f,.26f);
            pixels[(int)Cell.Leather]=new Color(.3f,.17f,.08f);pixels[(int)Cell.Wood]=new Color(.78f,.62f,.4f);
            pixels[(int)Cell.Black]=new Color(.03f,.03f,.035f);pixels[(int)Cell.TeamDark]=Color.Lerp(teamColor,Color.black,.45f);
            pixels[(int)Cell.Cream]=new Color(.9f,.86f,.76f);pixels[(int)Cell.Navy]=new Color(.08f,.12f,.24f);
            pixels[(int)Cell.Hoof]=new Color(.16f,.14f,.12f);pixels[(int)Cell.Plume]=Color.white;
            pixels[(int)Cell.Skin]=new Color(.78f,.54f,.34f);
            pixels[(int)Cell.Bronze]=new Color(.58f,.33f,.14f);
            pixels[(int)Cell.Edge]=new Color(1f,.83f,.46f);
            pixels[(int)Cell.Hair]=new Color(.22f,.105f,.066f);
            pixels[(int)Cell.Russet]=new Color(.60f,.29f,.115f);
            pixels[(int)Cell.Rose]=new Color(.69f,.37f,.24f);
            pixels[(int)Cell.Pearl]=new Color(.95f,.97f,1);
            pixels[(int)Cell.Slate]=new Color(.32f,.4f,.5f);
            pixels[(int)Cell.Aqua]=new Color(.13f,.87f,.82f);
            pixels[(int)Cell.Night]=new Color(.10f,.13f,.18f);
            pixels[(int)Cell.Oak]=new Color(.49f,.26f,.13f);
            pixels[(int)Cell.Ember]=new Color(1f,.31f,.056f);
            pixels[(int)Cell.Mist]=new Color(.6f,.63f,.67f);
            pixels[(int)Cell.Amethyst]=new Color(.46f,.28f,.95f);
            for(int i=(int)Cell.Count;i<32;i++)pixels[i]=Color.magenta;
            // RISKAI_SHARED_ASSET: unit teams and the fixed effect colours (Reset).
            var texture=new Texture2D(32,1,TextureFormat.RGBA32,false,false){name="Unit palette "+kind+" "+teamColor,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            texture.SetPixels(pixels);texture.Apply(false,true);
            var template=Resources.Load<Material>("RiskAILit");
            var material=template?new Material(template):new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")); // RISKAI_SHARED_ASSET: unit teams and fixed effect colours.
            material.name="Regiment · "+kind+" · "+teamColor;
            material.color=Color.white;material.mainTexture=texture;
            if(material.HasProperty("_BaseMap"))material.SetTexture("_BaseMap",texture);
            if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",.16f);
            materials[key]=material;return material;
        }

        /// <summary>Minimal mesh builder: every primitive samples one palette cell through its UVs.</summary>
        internal sealed class Builder
        {
            readonly List<Vector3> v=new();readonly List<Vector3> n=new();readonly List<Vector2> uv=new();readonly List<int> t=new();

            public Mesh ToMesh(string name)
            {
                // RISKAI_SHARED_ASSET: bounded part and mount caches, shared across every instance.
                var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateBounds();return mesh;
            }
            void Tri(int a,int b,int c,Vector3 outward)
            {
                // Unity front faces wind clockwise when seen along -normal.
                if(Vector3.Dot(Vector3.Cross(v[b]-v[a],v[c]-v[a]),outward)<0){t.Add(a);t.Add(c);t.Add(b);}else{t.Add(a);t.Add(b);t.Add(c);}
            }
            int Add(Vector3 p,Vector3 normal,Cell cell){v.Add(p);n.Add(normal.normalized);uv.Add(UV(cell));return v.Count-1;}

            public void Block(Vector3 p,Vector3 size,Cell cell,float pitch=0,float yaw=0,float roll=0) =>
                Box(p,size,Quaternion.Euler(pitch,yaw,roll),cell);

            public void Oval(Vector3 p,Vector3 size,Cell cell,float pitch=0,float yaw=0,float roll=0) =>
                Ellipsoid(p,size,Quaternion.Euler(pitch,yaw,roll),cell);

            public void Band(float y,float height,float lower,float upper,Cell cell,int sides=12) =>
                Tube(new(0,y,0),new(0,y+height,0),lower,upper,sides,cell,true);

            // A thin, double-sided vane, e.g. the two crossed fins of a quarrel.
            public void Vane(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Cell cell)
            {
                var normal=Vector3.Cross(b-a,d-a).normalized;
                for(int s=-1;s<=1;s+=2)
                {
                    var face=s*normal;
                    int start=Add(a,face,cell);
                    Add(b,face,cell);Add(c,face,cell);Add(d,face,cell);
                    Tri(start,start+1,start+2,face);Tri(start,start+2,start+3,face);
                }
            }

            // Painted hull stripe. Only the side facing away from the hull is visible.
            public void Stripe(Vector3 a,Vector3 b,float width,Vector3 outside,Cell cell)
            {
                var h=Vector3.up*(width*.5f);
                var normal=Vector3.Cross(b-a,h).normalized;
                if(Vector3.Dot(normal,outside)<0)normal=-normal;
                int start=Add(a-h,normal,cell);
                Add(a+h,normal,cell);Add(b+h,normal,cell);Add(b-h,normal,cell);
                Tri(start,start+1,start+2,normal);Tri(start,start+2,start+3,normal);
            }

            // The three points dip as the sides turn up. Both the outside and
            // the lining are visible from the tactical camera.
            public void Tricorn(Vector3 centre,float scale)
            {
                Vector3 P(float x,float y,float z) => centre+scale*new Vector3(x,y,z);
                Oval(P(0,.52f,-.044f),scale*new Vector3(.84f,.446f,.855f),Cell.Navy);
                Tube(P(0,.352f,0),P(0,.426f,0),.40f*scale,.406f*scale,12,Cell.Team);
                const int sides=24;
                Vector3 Rim(int i,float height)
                {
                    float angle=i*(2*Mathf.PI/sides),wave=Mathf.Cos(3*angle);
                    float radius=Mathf.Lerp(.35f,.545f+.12f*wave,height);
                    return P(radius*Mathf.Sin(angle),.368f+height*(.209f-.109f*wave),radius*Mathf.Cos(angle));
                }
                for(int i=0;i<sides;i++)
                {
                    Flap(0,.825f,Cell.Navy);
                    Flap(.825f,1,Cell.Gold);
                    void Flap(float lo,float hi,Cell colour)
                    {
                        var a=Rim(i,lo);var b=Rim(i+1,lo);
                        var c=Rim(i+1,hi);var d=Rim(i,hi);
                        Vane(a,b,c,d,colour);
                    }
                }
                Oval(P(0,.466f,.614f),scale*new Vector3(.162f,.185f,.095f),Cell.Team);
                Oval(P(0,.466f,.669f),scale*new Vector3(.074f,.074f,.036f),Cell.Edge);
            }

            // Convex armour plates, brims and other clipped profiles. Points run
            // around one face of the solid. Winding is decided in local space.
            public void Plate(Cell cell,Vector3 depth,params Vector3[] profile)
            {
                Vector3 centre=Vector3.zero;
                foreach(var p in profile)centre+=p;
                centre/=profile.Length;
                for(int s=-1;s<=1;s+=2)
                {
                    int start=v.Count;
                    foreach(var p in profile)Add(p+depth*(.5f*s),s*depth,cell);
                    for(int i=1;i<profile.Length-1;i++)Tri(start,start+i,start+i+1,s*depth);
                }
                for(int i=0;i<profile.Length;i++)
                {
                    Vector3 a=profile[i],b=profile[(i+1)%profile.Length];
                    Vector3 normal=Vector3.Cross(b-a,depth);
                    if(Vector3.Dot(normal,a-centre)<0)normal=-normal;
                    int start=Add(a-depth*.5f,normal,cell);
                    Add(a+depth*.5f,normal,cell);Add(b+depth*.5f,normal,cell);Add(b-depth*.5f,normal,cell);
                    Tri(start,start+1,start+2,normal);Tri(start,start+2,start+3,normal);
                }
            }

            public void Ellipsoid(Vector3 centre,Vector3 size,Quaternion rotation,Cell cell)
            {
                const int rings=5,sides=9;int start=v.Count;
                for(int r=0;r<=rings;r++)for(int s=0;s<=sides;s++)
                {
                    float lat=-Mathf.PI*.5f+r*Mathf.PI/rings,lon=s*Mathf.PI*2/sides;
                    var unit=new Vector3(Mathf.Cos(lat)*Mathf.Cos(lon),Mathf.Sin(lat),Mathf.Cos(lat)*Mathf.Sin(lon));
                    var p=Vector3.Scale(unit,size*.5f);
                    var normal=new Vector3(unit.x/Mathf.Max(.001f,size.x),unit.y/Mathf.Max(.001f,size.y),unit.z/Mathf.Max(.001f,size.z));
                    Add(centre+rotation*p,rotation*normal,cell);
                }
                for(int r=0;r<rings;r++)for(int s=0;s<sides;s++)
                {
                    int a=start+r*(sides+1)+s,b2=a+sides+1;
                    var mid=(v[a]+v[b2+1])*.5f-centre;
                    if(r<rings-1)Tri(a,b2,b2+1,mid);
                    if(r>0)Tri(a,b2+1,a+1,mid);
                }
            }
            public void Box(Vector3 centre,Vector3 size,Quaternion rotation,Cell cell)
            {
                var h=size*.5f;
                Vector3[] axes={Vector3.right,Vector3.up,Vector3.forward};
                for(int axis=0;axis<3;axis++)for(int sign=-1;sign<=1;sign+=2)
                {
                    var normal=axes[axis]*sign;var u=axes[(axis+1)%3];var w=axes[(axis+2)%3];
                    Vector3 P(float a,float c)=>centre+rotation*Vector3.Scale(normal+u*a+w*c,h);
                    int k=Add(P(-1,-1),rotation*normal,cell);Add(P(1,-1),rotation*normal,cell);Add(P(1,1),rotation*normal,cell);Add(P(-1,1),rotation*normal,cell);
                    Tri(k,k+1,k+2,rotation*normal);Tri(k,k+2,k+3,rotation*normal);
                }
            }
            /// <summary>Round tapered tube between two points; caps optional.</summary>
            public void Tube(Vector3 from,Vector3 to,float r0,float r1,int sides,Cell cell,bool caps=false)
            {
                var axis=to-from;float length=axis.magnitude;if(length<1e-5f)return;axis/=length;
                var side=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.forward:Vector3.up).normalized;var up=Vector3.Cross(side,axis);
                float slope=(r0-r1)/length;int start=v.Count;
                for(int i=0;i<=sides;i++)
                {
                    float a=i*Mathf.PI*2/sides;var radial=side*Mathf.Cos(a)+up*Mathf.Sin(a);var normal=radial+axis*slope;
                    Add(from+radial*r0,normal,cell);Add(to+radial*r1,normal,cell);
                }
                for(int i=0;i<sides;i++)
                {
                    int a=start+i*2;var mid=(v[a]+v[a+3])*.5f-(from+to)*.5f;var outward=mid-axis*Vector3.Dot(mid,axis);
                    Tri(a,a+1,a+3,outward);Tri(a,a+3,a+2,outward);
                }
                if(!caps)return;
                for(int end=0;end<2;end++)
                {
                    var c=end==0?from:to;float r=end==0?r0:r1;if(r<=1e-4f)continue;var normal=end==0?-axis:axis;
                    int centre=Add(c,normal,cell);int ring=v.Count;
                    for(int i=0;i<=sides;i++){float a=i*Mathf.PI*2/sides;Add(c+(side*Mathf.Cos(a)+up*Mathf.Sin(a))*r,normal,cell);}
                    for(int i=0;i<sides;i++)Tri(centre,ring+i,ring+i+1,normal);
                }
            }
            // Superellipse (p=3): boxier than an ellipse, so the cloth clears the horse's shoulders and haunches.
            static Vector3 Squircle(float a)
            {
                float x=Mathf.Sin(a),z=Mathf.Cos(a);
                return new Vector3(Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),2f/3f),0,Mathf.Sign(z)*Mathf.Pow(Mathf.Abs(z),2f/3f));
            }
            /// <summary>Elliptical cloth skirt hanging from a top ring; dagged hem when requested.</summary>
            public void Skirt(Vector3 top,float rx0,float rz0,float rx1,float rz1,float height,Cell outside,Cell inside,bool dagged=true)
            {
                const int sides=24;
                for(int face=0;face<2;face++)
                {
                    int start=v.Count;Cell cell=face==0?outside:inside;float inset=face==0?0:-.012f;
                    for(int i=0;i<=sides;i++)
                    {
                        float a=i*Mathf.PI*2/sides;var dir=Squircle(a);
                        float drop=height+(dagged&&i%2==1?.1f:0);
                        var p0=top+new Vector3(dir.x*(rx0+inset),0,dir.z*(rz0+inset));
                        var p1=top+new Vector3(dir.x*(rx1+inset),-drop,dir.z*(rz1+inset));
                        var normal=new Vector3(dir.x/rx1,0,dir.z/rz1)*(face==0?1:-1);
                        Add(p0,normal,cell);Add(p1,normal,cell);
                    }
                    for(int i=0;i<sides;i++)
                    {
                        int a=start+i*2;var outward=((v[a]+v[a+3])*.5f-top);outward.y=0;if(face==1)outward=-outward;
                        Tri(a,a+1,a+3,outward);Tri(a,a+3,a+2,outward);
                    }
                }
                if(!dagged)return;
                // Close the top of the cloth over the back so the barrel never shows through.
                int centre=Add(top+Vector3.up*.02f,Vector3.up,outside);int ringStart=v.Count;
                for(int i=0;i<=sides;i++){var d=Squircle(i*Mathf.PI*2/sides);Add(top+new Vector3(d.x*rx0,.0f,d.z*rz0),Vector3.up,outside);}
                for(int i=0;i<sides;i++)Tri(centre,ringStart+i,ringStart+i+1,Vector3.up);
            }
            /// <summary>Heater shield plate in the local YZ plane, thickness along -X (outward).</summary>
            public void Heater(Vector3 centre,Quaternion rotation,float width,float height,float thickness,Cell front,Cell back)
            {
                float w=width*.5f,h=height*.5f;
                var outline=new List<Vector2>();
                outline.Add(new Vector2(h,-w));outline.Add(new Vector2(h,w));
                for(int i=1;i<=5;i++){float t=i/6f;outline.Add(new Vector2(h-t*height*.95f,w*Mathf.Cos(t*Mathf.PI*.5f)));}
                outline.Add(new Vector2(-h,0));
                for(int i=5;i>=1;i--){float t=i/6f;outline.Add(new Vector2(h-t*height*.95f,-w*Mathf.Cos(t*Mathf.PI*.5f)));}
                for(int face=0;face<2;face++)
                {
                    float x=face==0?-thickness*.5f:thickness*.5f;var normal=rotation*(face==0?Vector3.left:Vector3.right);
                    int centreIndex=Add(centre+rotation*new Vector3(x-(face==0?.02f:0),0,0),normal,face==0?front:back);int ring=v.Count;
                    foreach(var p in outline)Add(centre+rotation*new Vector3(x,p.x,p.y),normal,face==0?front:back);
                    for(int i=0;i<outline.Count;i++)Tri(centreIndex,ring+i,ring+(i+1)%outline.Count,normal);
                }
                for(int i=0;i<outline.Count;i++)
                {
                    var a=outline[i];var c=outline[(i+1)%outline.Count];
                    Vector3 P(Vector2 q,float x)=>centre+rotation*new Vector3(x,q.x,q.y);
                    var edge=new Vector3(0,(a.x+c.x)*.5f,(a.y+c.y)*.5f);var normal=rotation*new Vector3(0,edge.y,edge.z);
                    int k=Add(P(a,-thickness*.5f),normal,back);Add(P(c,-thickness*.5f),normal,back);Add(P(c,thickness*.5f),normal,back);Add(P(a,thickness*.5f),normal,back);
                    Tri(k,k+1,k+2,normal);Tri(k,k+2,k+3,normal);
                }
            }
            /// <summary>Double-sided flat polygon fan (pennons and banners), first vertex is the hub.</summary>
            public void Flag(Vector3[] points,Cell cell)
            {
                for(int face=0;face<2;face++)
                {
                    var normal=face==0?Vector3.right:Vector3.left;int start=v.Count;
                    foreach(var p in points)Add(p+normal*.004f,normal,cell);
                    for(int i=1;i<points.Length-1;i++)Tri(start,start+i,start+i+1,normal);
                }
            }
        }
    }
}
