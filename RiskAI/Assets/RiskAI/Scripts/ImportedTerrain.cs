using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RiskAI
{
    /// <summary>Chunked terrain rebuilt from numerical W3E geography using our materials.</summary>
    public static class ImportedTerrain
    {
        // Presentation only: keep a continuous bed beneath the transparent
        // shallows. Navigation still comes exclusively from the original WPM.
        public const float VisibleBedDepth=1.8f;
        public const string ShorelineMeshName="Imported shoreline";
        static readonly Color[] GroundColors={new Color(.69f,.76f,.58f),new Color(.50f,.67f,.35f),new Color(.66f,.63f,.38f),new Color(.56f,.63f,.46f),new Color(.72f,.67f,.42f),new Color(.78f,.83f,.77f),new Color(.50f,.59f,.42f),new Color(.60f,.66f,.53f),new Color(.57f,.66f,.47f)};
        public static void Create(Transform root)
        {
            var data=MapLayout.Imported;
            ShoreAccess.BakeSurface(root);
            TerrainBiomes.Bake(root);
            Shader.SetGlobalFloat("_RiskWaterLevel",data.waterSamples[0]);
            var resources=GeneratedResourceOwner.For(root);
            Material ground=Resources.Load<Material>("ImportedGround"),water=Resources.Load<Material>("ImportedWater");
            const int chunk=32;var buffers=new ShorelineBuffers(chunk);
            for(int z=0;z<data.height-1;z+=chunk)for(int x=0;x<data.width-1;x+=chunk)
                CreateChunk(root,resources,data,x,z,Mathf.Min(chunk,data.width-1-x),Mathf.Min(chunk,data.height-1-z),ground,buffers);
            if(data.HasSourcePathing)CreateFineGroundNavigation(root,resources,data,ground);
            CreateWaterSurface(root,resources,data,water);
            CreateHorizonSkirt(root,resources,data,ground,water);
            // Old hand-authored fixtures have no WPM grid and retain their explicit
            // causeway. Source-backed maps use their flooded walkable ground instead.
            if(!data.HasSourcePathing)CreatePortPlatforms(root,data);
            CreateVegetation(root,data);
        }
        static void CreateChunk(Transform root,GeneratedResourceOwner resources,ImportedMapData data,int sx,int sz,int nx,int nz,Material ground,ShorelineBuffers buffers)
        {
            var vertices=new Vector3[(nx+1)*(nz+1)];var normals=new Vector3[vertices.Length];var colors=new Color[vertices.Length];
            // The coarse meshes share the bounded coastal vertex deformation;
            // ImportedMapData resolves these same triangles for CPU queries.
            var triangles=new List<int>(nx*nz*6);var walkable=new List<int>(nx*nz*6);
            // Outside the W3I playable rectangle the visual mesh extrudes the edge
            // terrain. Collision triangles only exist inside it, where both agree
            // except on the coast, drawn by the finer shoreline mesh.
            var visual=ImportedMapSkirt.For(data);var shoreline=ImportedShoreline.For(data);bool coast=false;
            for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++)
            {
                int ix=sx+x,iz=sz+z,source=iz*data.width+ix,index=z*(nx+1)+x;
                var point=ImportedMapSkirt.Vertex(data,visual,ix,iz);float wx=point.x,wz=point.y;
                vertices[index]=new Vector3(wx,visual.height[source],wz);
                normals[index]=TerrainNormal(data,visual,ix,iz);
                colors[index]=GroundTint(visual.tile[source],wx,wz);
                colors[index].a=ImportedLandscapeAugment.Enabled&&!ImportedMapSkirt.Outside(data,wx,wz)?ImportedLandscapeAugment.RockSnowWeightAt(data,wx,wz):0;
                if(x==nx||z==nz)continue;
                int b=index+nx+1;
                // A water fragment must not alternate between a real bed and an
                // absent bed at WPM/cell edges. Extend the existing visual mesh
                // through shallow water, without adding collision or deep seabed.
                // Coastal cells are drawn by the smooth shoreline mesh instead.
                if(shoreline.IsRefined(ix,iz))coast=true;
                else if(HasVisualGroundCell(data,visual,ix,iz))AddQuad(triangles,index,b,index+1,b+1);
                var center=(data.TerrainVertex(ix,iz)+data.TerrainVertex(ix+1,iz)+data.TerrainVertex(ix,iz+1)+data.TerrainVertex(ix+1,iz+1))*.25f;
                if(data.HasSourcePathing?data.TerrainCellUsesCoarseNavigation(ix,iz):data.IsLand(center.x,center.y)&&data.InPlayable(center.x,center.y))
                    AddQuad(walkable,index,b,index+1,b+1);
            }
            var mesh=resources.Track(new Mesh{name="Imported land chunk",vertices=vertices,normals=normals,colors=colors});mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
            var go=new GameObject("Terrain "+sx+","+sz);go.layer=MapLayout.TerrainLayer;go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=ground;
            if(walkable.Count>0){var collision=resources.Track(new Mesh{name="Imported navigation chunk"});collision.vertices=vertices;collision.SetTriangles(walkable,0);collision.RecalculateBounds();go.AddComponent<MeshCollider>().sharedMesh=collision;}
            if(coast)CreateShoreline(go.transform,resources,data,visual,shoreline,sx,sz,nx,nz,normals,colors,ground,buffers);
        }

        /// <summary>
        /// Shared by every chunk of one load. The web player collects garbage only between frames and
        /// its heap never shrinks, so per-chunk lists would all stay in the memory peak.
        /// </summary>
        sealed class ShorelineBuffers
        {
            public readonly float[] Heights;public readonly int[] Index;
            public readonly List<Vector3> Vertices,Normals;public readonly List<Color32> Colors;public readonly List<int> Triangles;
            public ShorelineBuffers(int chunk)
            {
                int side=chunk*ImportedShoreline.Refine+1,count=side*side;
                Heights=new float[(side+2)*(side+2)];Index=new int[count];
                Vertices=new List<Vector3>(count);Normals=new List<Vector3>(count);Colors=new List<Color32>(count);
                Triangles=new List<int>((side-1)*(side-1)*6);
            }
            public void Reset()
            {
                System.Array.Fill(Heights,float.NaN);System.Array.Fill(Index,-1);
                Vertices.Clear();Normals.Clear();Colors.Clear();Triangles.Clear();
            }
        }

        /// <summary>Refined coastal cells of one chunk. Visual only: the coarse source mesh stays the collider.</summary>
        static void CreateShoreline(Transform parent,GeneratedResourceOwner resources,ImportedMapData data,ImportedMapSkirt.Samples visual,ImportedShoreline shoreline,
            int sx,int sz,int nx,int nz,Vector3[] coarseNormals,Color[] coarseColors,Material ground,ShorelineBuffers buffers)
        {
            const int refine=ImportedShoreline.Refine;const float unit=1f/refine;
            int w=nx*refine+1,padded=w+2;
            buffers.Reset();var heights=buffers.Heights;var index=buffers.Index;
            float HeightAt(int x,int z)
            {
                int k=(z+1)*padded+x+1;
                if(float.IsNaN(heights[k]))heights[k]=shoreline.Height(
                    Mathf.Clamp(sx+x*unit,0,data.width-1),Mathf.Clamp(sz+z*unit,0,data.height-1));
                return heights[k];
            }
            var vertices=buffers.Vertices;var normals=buffers.Normals;var colors=buffers.Colors;var triangles=buffers.Triangles;
            int Vertex(int x,int z)
            {
                int k=z*w+x;if(index[k]>=0)return index[k];
                float gx=sx+x*unit,gz=sz+z*unit;var point=shoreline.Position(gx,gz);
                int cx=Mathf.Min(x/refine,nx-1),cz=Mathf.Min(z/refine,nz-1),c=cz*(nx+1)+cx;float u=x*unit-cx,v=z*unit-cz;
                vertices.Add(new Vector3(point.x,HeightAt(x,z),point.y));
                var fine=new Vector3(HeightAt(x-1,z)-HeightAt(x+1,z),2*unit*data.cellSize,HeightAt(x,z-1)-HeightAt(x,z+1)).normalized;
                var coarse=Vector3.Lerp(Vector3.Lerp(coarseNormals[c],coarseNormals[c+1],u),Vector3.Lerp(coarseNormals[c+nx+1],coarseNormals[c+nx+2],u),v);
                normals.Add(Vector3.Lerp(fine,coarse,shoreline.Frozen(gx,gz)).normalized);
                colors.Add(Color.Lerp(Color.Lerp(coarseColors[c],coarseColors[c+1],u),Color.Lerp(coarseColors[c+nx+1],coarseColors[c+nx+2],u),v));
                return index[k]=vertices.Count-1;
            }
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)
            {
                if(!shoreline.IsRefined(sx+x,sz+z)||!HasVisualGroundCell(data,visual,sx+x,sz+z))continue;
                for(int j=0;j<refine;j++)for(int i=0;i<refine;i++)
                {
                    int fx=x*refine+i,fz=z*refine+j;
                    AddQuad(triangles,Vertex(fx,fz),Vertex(fx,fz+1),Vertex(fx+1,fz),Vertex(fx+1,fz+1));
                }
            }
            if(triangles.Count==0)return;
            var mesh=resources.Track(new Mesh{name=ShorelineMeshName});
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();mesh.UploadMeshData(true);
            var go=new GameObject("Shoreline");go.layer=MapLayout.TerrainLayer;go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=ground;
        }

        /// <summary>
        /// Visual-only ring beyond the W3E grid. Each vertex extrudes the nearest
        /// playable edge sample; the shaders fade it into the horizon colour. No colliders.
        /// </summary>
        static void CreateHorizonSkirt(Transform root,GeneratedResourceOwner resources,ImportedMapData data,Material ground,Material water)
        {
            float step=data.cellSize;
            float gridMaxX=data.originX+(data.width-1)*step,gridMaxZ=data.originZ+(data.height-1)*step;
            // Snap the ring to the W3E lattice so its inner edge shares the grid border vertices.
            int left=Mathf.Max(0,Mathf.CeilToInt((data.originX-(data.PlayableMinX-ImportedMapSkirt.Reach))/step));
            int right=Mathf.Max(0,Mathf.CeilToInt((data.PlayableMaxX+ImportedMapSkirt.Reach-gridMaxX)/step));
            int back=Mathf.Max(0,Mathf.CeilToInt((data.originZ-(data.PlayableMinZ-ImportedMapSkirt.Reach))/step));
            int front=Mathf.Max(0,Mathf.CeilToInt((data.PlayableMaxZ+ImportedMapSkirt.Reach-gridMaxZ)/step));
            int minX=-left,maxX=data.width-1+right,minZ=-back,maxZ=data.height-1+front;
            var started=System.Diagnostics.Stopwatch.StartNew();
            var skirt=new GameObject("Imported horizon continuation · visual only");skirt.transform.SetParent(root,false);
            int chunks=0;const int chunk=48;int w=data.width-1,h=data.height-1;
            // Four strips around the grid: west and east span the full height.
            var strips=new[]{new RectInt(minX,minZ,left,maxZ-minZ),new RectInt(w,minZ,right,maxZ-minZ),new RectInt(0,minZ,w,back),new RectInt(0,h,w,front)};
            foreach(var strip in strips)
            {
                if(strip.width<=0||strip.height<=0)continue;
                for(int z0=strip.yMin;z0<strip.yMax;z0+=chunk)for(int x0=strip.xMin;x0<strip.xMax;x0+=chunk)
                    if(CreateSkirtChunk(skirt.transform,resources,data,x0,z0,Mathf.Min(strip.xMax,x0+chunk),Mathf.Min(strip.yMax,z0+chunk),ground,water))chunks++;
            }
            skirt.name+=" · "+chunks+" chunks";
            Debug.Log($"RISKAI_TERRAIN_SKIRT map={data.mapId} chunks={chunks} ms={started.Elapsed.TotalMilliseconds:F1}");
        }
        static bool CreateSkirtChunk(Transform root,GeneratedResourceOwner resources,ImportedMapData data,int x0,int z0,int x1,int z1,Material ground,Material water)
        {
            int nx=x1-x0,nz=z1-z0;float step=data.cellSize;
            var vertices=new Vector3[(nx+1)*(nz+1)];var normals=new Vector3[vertices.Length];var colors=new Color[vertices.Length];
            var surface=new Vector3[vertices.Length];var depth=new Color[vertices.Length];
            var land=new bool[vertices.Length];var bed=new bool[vertices.Length];
            for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++)
            {
                int index=z*(nx+1)+x,gx=x0+x,gz=z0+z;float wx=data.originX+gx*step,wz=data.originZ+gz*step;
                // W3I bounds lie on the W3E lattice: every ring vertex extrudes the low-passed edge.
                int s=ImportedMapSkirt.SourceIndex(data,gx,gz);var e=ImportedMapSkirt.Extrude(data,gx,gz);
                float h=e.height,w=e.water;
                vertices[index]=new Vector3(wx,h,wz);
                normals[index]=new Vector3(ImportedMapSkirt.Extrude(data,gx-1,gz).height-ImportedMapSkirt.Extrude(data,gx+1,gz).height,2*step,
                    ImportedMapSkirt.Extrude(data,gx,gz-1).height-ImportedMapSkirt.Extrude(data,gx,gz+1).height).normalized;
                // Augmented ridges are inland; the ring never carries rock/snow ridge weight.
                colors[index]=GroundTint(data.tileSamples[s],wx,wz);colors[index].a=0;
                land[index]=e.land;bed[index]=land[index]||w-h<=VisibleBedDepth;
                surface[index]=new Vector3(wx,w,wz);depth[index]=new Color(1,1,1,Mathf.Clamp01((w-h)/3f));
            }
            var groundTriangles=new List<int>();var waterTriangles=new List<int>();
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)
            {
                int a=z*(nx+1)+x,b=a+nx+1;
                if(bed[a]||bed[a+1]||bed[b]||bed[b+1])AddQuad(groundTriangles,a,b,a+1,b+1);
                if(!(land[a]&&land[a+1]&&land[b]&&land[b+1]))AddQuad(waterTriangles,a,b,a+1,b+1);
            }
            if(groundTriangles.Count==0&&waterTriangles.Count==0)return false;
            var go=new GameObject("Horizon "+x0+","+z0);go.transform.SetParent(root,false);
            if(groundTriangles.Count>0)
            {
                var mesh=resources.Track(new Mesh{name="Imported horizon ground",vertices=vertices,normals=normals,colors=colors});
                mesh.SetTriangles(groundTriangles,0);mesh.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=ground;renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            if(waterTriangles.Count>0)
            {
                var sea=resources.Track(new Mesh{name="Imported horizon water",vertices=surface,colors=depth});
                sea.SetTriangles(waterTriangles,0);sea.RecalculateNormals();sea.RecalculateBounds();
                var surfaceObject=new GameObject("Horizon water");surfaceObject.transform.SetParent(go.transform,false);
                surfaceObject.AddComponent<MeshFilter>().sharedMesh=sea;var renderer=surfaceObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=water;renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            return true;
        }

        static void CreateWaterSurface(Transform root,GeneratedResourceOwner resources,ImportedMapData data,Material water)
        {
            int width=data.width,height=data.height;
            var vertices=new Vector3[width*height];var colors=new Color[vertices.Length];
            var triangles=new List<int>((width-1)*(height-1)*6);
            var visual=ImportedMapSkirt.For(data);var shoreline=ImportedShoreline.For(data);
            for(int z=0;z<height;z++)for(int x=0;x<width;x++)
            {
                int index=z*width+x;var point=ImportedMapSkirt.Vertex(data,visual,x,z);
                vertices[index]=new Vector3(point.x,visual.water[index],point.y);
                colors[index]=new Color(1,1,1,Mathf.Clamp01((visual.water[index]-visual.height[index])/3f));
                if(x==width-1||z==height-1)continue;
                // The smooth waterline may bend into cells whose four source corners are land.
                if(visual.land[index]+visual.land[index+1]+visual.land[index+width]+visual.land[index+width+1]<4||shoreline.IsRefined(x,z))
                    AddQuad(triangles,index,index+width,index+1,index+width+1);
            }
            var sea=resources.Track(new Mesh{name="Imported water surface",indexFormat=IndexFormat.UInt32,vertices=vertices,colors=colors});
            sea.SetTriangles(triangles,0);sea.RecalculateNormals();sea.RecalculateBounds();
            var surface=new GameObject("Continuous imported water");surface.transform.SetParent(root,false);
            surface.AddComponent<MeshFilter>().sharedMesh=sea;
            var renderer=surface.AddComponent<MeshRenderer>();renderer.sharedMaterial=water;renderer.shadowCastingMode=ShadowCastingMode.Off;
        }

        static void CreateFineGroundNavigation(Transform root,GeneratedResourceOwner resources,ImportedMapData data,Material ground)
        {
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var colors=new List<Color>();
            var collisionTriangles=new List<int>();var visualTriangles=new List<int>();int cells=0;
            for(int z=0;z<data.pathingHeight;z++)for(int x=0;x<data.pathingWidth;x++)
            {
                if(!data.PathingCellNeedsFineGround(x,z))continue;
                int first=vertices.Count;
                AddShallowVertex(data,x,z,vertices,normals,colors);
                AddShallowVertex(data,x,z+1,vertices,normals,colors);
                AddShallowVertex(data,x+1,z,vertices,normals,colors);
                AddShallowVertex(data,x+1,z+1,vertices,normals,colors);
                AddQuad(collisionTriangles,first,first+1,first+2,first+3);
                var center=data.PathingCellCenter(x,z);
                if(data.IsSharedPathingCell(x,z)&&!HasVisualGroundAt(data,center.x,center.y))
                    AddQuad(visualTriangles,first,first+1,first+2,first+3);
                cells++;
            }
            if(cells==0)return;
            var values=vertices.ToArray();
            var collision=resources.Track(new Mesh{name="Imported source fine navigation",indexFormat=IndexFormat.UInt32,vertices=values});
            collision.SetTriangles(collisionTriangles,0);collision.RecalculateBounds();
            var shallow=new GameObject("Imported fine navigation · "+cells);shallow.layer=MapLayout.TerrainLayer;shallow.transform.SetParent(root,false);
            shallow.AddComponent<MeshCollider>().sharedMesh=collision;
            if(visualTriangles.Count==0)return;
            var visible=resources.Track(new Mesh{name="Imported shared shallow ground",indexFormat=IndexFormat.UInt32,vertices=values,normals=normals.ToArray(),colors=colors.ToArray()});
            visible.SetTriangles(visualTriangles,0);visible.RecalculateBounds();
            shallow.AddComponent<MeshFilter>().sharedMesh=visible;
            var renderer=shallow.AddComponent<MeshRenderer>();renderer.sharedMaterial=ground;renderer.shadowCastingMode=ShadowCastingMode.Off;
        }

        static void AddShallowVertex(ImportedMapData data,int pathX,int pathZ,List<Vector3> vertices,List<Vector3> normals,List<Color> colors)
        {
            Vector2 point=data.PathingVertex(pathX,pathZ);float step=data.pathingCellSize;
            float left=data.HeightAt(point.x-step,point.y),right=data.HeightAt(point.x+step,point.y);
            float back=data.HeightAt(point.x,point.y-step),forward=data.HeightAt(point.x,point.y+step);
            vertices.Add(new Vector3(point.x,data.HeightAt(point.x,point.y),point.y));
            normals.Add(new Vector3(left-right,2*step,back-forward).normalized);
            colors.Add(GroundTint(data.TileAt(point.x,point.y),point.x,point.y));
        }
        static void AddQuad(List<int> target,int a,int b,int c,int d){target.Add(a);target.Add(b);target.Add(c);target.Add(c);target.Add(b);target.Add(d);}
        public static bool HasVisualGroundCell(ImportedMapData data,int x,int z)
        {
            if(data==null)return false;
            return HasVisualGroundCell(data.width,data.height,data.landSamples,data.waterSamples,data.heightSamples,x,z);
        }
        static bool HasVisualGroundCell(ImportedMapData data,ImportedMapSkirt.Samples visual,int x,int z)=>
            HasVisualGroundCell(data.width,data.height,visual.land,visual.water,visual.height,x,z);
        static bool HasVisualGroundCell(int width,int height,int[] land,float[] water,float[] ground,int x,int z)
        {
            if(x<0||z<0||x>=width-1||z>=height-1)return false;
            int k=z*width+x;
            if(land[k]+land[k+1]+land[k+width]+land[k+width+1]>0)return true;
            return water[k]-ground[k]<=VisibleBedDepth||
                water[k+1]-ground[k+1]<=VisibleBedDepth||
                water[k+width]-ground[k+width]<=VisibleBedDepth||
                water[k+width+1]-ground[k+width+1]<=VisibleBedDepth;
        }
        static bool HasVisualGroundAt(ImportedMapData data,float x,float z)
        {
            Vector2 source=data.SourcePositionAt(x,z);
            int ix=Mathf.Clamp(Mathf.FloorToInt((source.x-data.originX)/data.cellSize),0,data.width-2);
            int iz=Mathf.Clamp(Mathf.FloorToInt((source.y-data.originZ)/data.cellSize),0,data.height-2);
            return HasVisualGroundCell(data,ix,iz);
        }
        static Vector3 TerrainNormal(ImportedMapData data,ImportedMapSkirt.Samples visual,int x,int z)
        {
            int left=Mathf.Max(0,x-1),right=Mathf.Min(data.width-1,x+1),back=Mathf.Max(0,z-1),forward=Mathf.Min(data.height-1,z+1);
            var lp=ImportedMapSkirt.Vertex(data,visual,left,z);var rp=ImportedMapSkirt.Vertex(data,visual,right,z);
            var bp=ImportedMapSkirt.Vertex(data,visual,x,back);var fp=ImportedMapSkirt.Vertex(data,visual,x,forward);
            var h=visual.height;
            var across=new Vector3(rp.x-lp.x,h[z*data.width+right]-h[z*data.width+left],rp.y-lp.y);
            var along=new Vector3(fp.x-bp.x,h[forward*data.width+x]-h[back*data.width+x],fp.y-bp.y);
            var normal=Vector3.Cross(along,across);return normal.sqrMagnitude>.000001f?normal.normalized:Vector3.up;
        }
        static Color GroundTint(int tile,float x,float z)
        {
            Color tint=GroundColors[Mathf.Min(ImportedMapData.GroundTileIndex(tile),GroundColors.Length-1)];
            float patch=Mathf.PerlinNoise(x*.022f+51,z*.022f+19);
            return tint*Mathf.Lerp(.88f,1.1f,patch);
        }
        static void CreateVegetation(Transform root,ImportedMapData data)
        {
            // Every candidate is a static DOO destructible exported at its authored
            // Warcraft coordinate.  The source X/Y ground axes map to Unity X/Z;
            // source Z is vertical and is preserved as scaleZ in the export.
            if(data.sourceTrees==null||data.sourceTrees.Length==0)return;
            var trees=new GameObject("Source tree destructibles");trees.transform.SetParent(root,false);
            int placed=0,dead=0,thinned=0,horizon=0;
            var bounds=ImportedMapSkirt.Bounds(data);bool skirt=bounds.z>bounds.x;
            for(int i=0;i<data.sourceTrees.Length;i++)
            {
                var tree=data.sourceTrees[i];
                if(tree.lifePercent<=0){dead++;continue;}
                // The flat source border is replaced by extruded edge terrain; its trees
                // give way to a thin band of copies of the trees along the playable edge.
                if(skirt&&ImportedMapSkirt.Outside(data,tree.x,tree.z))continue;
                float horizontalX=Mathf.Max(.08f,tree.scaleX),horizontalZ=Mathf.Max(.08f,tree.scaleY);
                float crownRadius=1.7f*Mathf.Max(horizontalX,horizontalZ);
                if(!data.IsLand(tree.x,tree.z)||!ClearOfPosts(tree.x,tree.z,crownRadius,data))continue;
                string sourceType=SourceTreeType(data,tree.species);
                int seed=tree.sourceRecord+tree.variation;
                if(!BiomeTree(data,TreeForm(sourceType),tree.x,tree.z,seed,out var form,out float heightScale)){thinned++;continue;}
                float height=4.2f*Mathf.Max(.08f,tree.scaleZ)*heightScale;
                if(PlaceTree(trees.transform,MapLayout.Point(tree.x,tree.z),height,seed,form,-tree.rotationDegrees,horizontalX,horizontalZ,
                    "Source "+sourceType+" · f"+tree.pathingFlags+" · "+tree.lifePercent+"% · #"+tree.sourceRecord))placed++;
                if(!skirt)continue;
                // Visual-only copies continue edge woods past the playable edge, sparser and
                // more scattered with distance, so no forest ends on a straight line.
                const float band=60f;
                for(int axis=1;axis<4;axis++)
                {
                    float mx=tree.x,mz=tree.z;
                    if((axis&1)!=0){if(tree.x-bounds.x<band)mx=2*bounds.x-tree.x;else if(bounds.z-tree.x<band)mx=2*bounds.z-tree.x;else continue;}
                    if((axis&2)!=0){if(tree.z-bounds.y<band)mz=2*bounds.y-tree.z;else if(bounds.w-tree.z<band)mz=2*bounds.w-tree.z;else continue;}
                    var edge=ImportedMapSkirt.Clamp(data,mx,mz);
                    // Each stretch of edge woods reaches a different distance (10-60 m).
                    float reach=band*Mathf.Lerp(.17f,1,Mathf.SmoothStep(0,1,Mathf.PerlinNoise(edge.x*.045f+5.1f,edge.y*.045f+2.6f)));
                    float beyond=Vector2.Distance(edge,new Vector2(mx,mz))/reach;
                    uint roll=unchecked((uint)(seed*4+axis)*2654435761u);
                    if((roll>>8&1023)/1023f<beyond*1.15f)continue;
                    mx+=((roll>>18&63)/63f-.5f)*7*beyond;mz+=((roll>>24&63)/63f-.5f)*7*beyond;
                    edge=ImportedMapSkirt.Clamp(data,mx,mz);
                    if(!data.IsLand(edge.x,edge.y))continue;
                    if(PlaceTree(trees.transform,new Vector3(mx,data.HeightAt(edge.x,edge.y),mz),height*.9f,seed+axis,form,tree.rotationDegrees,horizontalX,horizontalZ,"Horizon edge tree"))horizon++;
                }
            }
            int border=CreateBorderWoods(trees.transform,data),crags=CreateBorderCrags(trees.transform,data);placed+=border;
            trees.name="Source tree destructibles · "+placed+" visible · "+dead+" destroyed · "+thinned+" biome-thinned · "+horizon+" horizon · "+border+" border · "+crags+" crags";
            if(placed+horizon>0)GeneratedResourceOwner.CombineStaticBatches(trees.transform);
        }
        /// <summary>
        /// Broken lines of trees along the country borders: woods where nothing else separates two
        /// countries, firs on the ranges and a few trees on the river banks. Visual only, like the source trees.
        /// </summary>
        static int CreateBorderWoods(Transform trees,ImportedMapData data)
        {
            const int limit=700;const float spacing=4.6f;int placed=0;
            var taken=new Dictionary<Vector2Int,Vector2>();var points=NaturalBorders.Points;
            for(int i=0;i<points.Count&&placed<limit;i++)
            {
                var border=points[i];int seed=i*7+3;uint roll=unchecked((uint)seed*2654435761u);
                float chance=(roll>>8&1023)/1023f,offset=(roll>>18&63)/63f*2-1;
                // Gaps open where the noise is low, so every border keeps wide natural passages.
                float grove=Mathf.PerlinNoise(border.Position.x*.045f+61.3f,border.Position.y*.045f+23.9f);
                if(chance>Mathf.InverseLerp(.28f,.52f,grove)*(border.Kind==BorderKind.Woods?1:border.Kind==BorderKind.Mountains?.45f:.35f))continue;
                var p=border.Position+border.Across*(border.Kind==BorderKind.River?(offset<0?-3.4f:3.4f)+offset*.6f:offset*1.3f);
                float size=.44f+.22f*((roll>>24&63)/63f);
                if(!data.IsLand(p.x,p.y)||!ClearOfPosts(p.x,p.y,1.7f*size,data)||!ClearOfCamps(p.x,p.y,data))continue;
                var cell=new Vector2Int(Mathf.FloorToInt(p.x/spacing),Mathf.FloorToInt(p.y/spacing));bool crowded=false;
                for(int dz=-1;dz<=1&&!crowded;dz++)for(int dx=-1;dx<=1;dx++)
                    if(taken.TryGetValue(cell+new Vector2Int(dx,dz),out var other)&&(other-p).sqrMagnitude<spacing*spacing){crowded=true;break;}
                if(crowded)continue;
                var wanted=border.Kind==BorderKind.Mountains?BiomeVegetation.ImportedTreeForm.Fir:BiomeVegetation.ImportedTreeForm.Oak;
                if(!BiomeTree(data,wanted,p.x,p.y,seed,out var form,out float heightScale))continue;
                if(!PlaceTree(trees,MapLayout.Point(p.x,p.y),4.2f*(size+.18f)*heightScale,seed,form,(roll>>12&255)*1.41f,size+.1f,size+.1f,CanopyOcclusion.BorderTreeName))continue;
                taken[cell]=p;placed++;
            }
            return placed;
        }
        /// <summary>Bare peaks along the summits of the border ranges, apart enough to leave passes. Visual only.</summary>
        static int CreateBorderCrags(Transform root,ImportedMapData data)
        {
            const int limit=260;const float spacing=5.2f;int placed=0;
            var taken=new List<Vector2>();var points=NaturalBorders.Points;
            Material stone=WorldArt.Painted(2,new Color(2.3f,2.05f,1.75f),.30f,false,true),snow=VisualFactory.Mat(new Color(.86f,.90f,.94f));
            for(int i=0;i<points.Count&&placed<limit;i++)
            {
                if(points[i].Kind!=BorderKind.Mountains)continue;
                uint roll=unchecked((uint)(i*11+5)*2654435761u);
                var p=points[i].Position+points[i].Across*((roll>>8&255)/255f*2-1)*1.6f;
                // Peaks stand only where the range really rises, so they leave cities and camps clear.
                float height=ImportedLandscapeAugment.RockSnowWeightAt(data,p.x,p.y);
                if(height<.30f||!data.IsLand(p.x,p.y))continue;
                bool crowded=false;foreach(var other in taken)if((other-p).sqrMagnitude<spacing*spacing){crowded=true;break;}
                if(crowded)continue;
                taken.Add(p);placed++;
                float size=Mathf.Lerp(.9f,1.5f,height)*(.85f+.3f*((roll>>16&255)/255f));
                var crag=new GameObject(CanopyOcclusion.BorderCragName);crag.transform.SetParent(root,false);
                crag.transform.localPosition=MapLayout.Point(p.x,p.y)+Vector3.down*.35f;
                crag.transform.localRotation=Quaternion.Euler(0,(roll>>24)*1.41f,0);crag.transform.localScale=new Vector3(size,size*1.05f,size);
                crag.AddComponent<MeshFilter>().sharedMesh=Crag((int)(roll>>5&3));
                // Mediterranean and desert ranges stay bare; the others keep snow on top.
                var biome=TerrainBiomes.Sample(p.x,p.y);
                crag.AddComponent<MeshRenderer>().sharedMaterials=new[]{stone,biome.Arid<.45f&&height>.42f?snow:stone};
            }
            return placed;
        }
        static readonly Mesh[] crags=new Mesh[4];
        // A jagged faceted peak with two lower shoulders: rock in submesh 0, its cap in submesh 1.
        static Mesh Crag(int variant)
        {
            if(crags[variant])return crags[variant];
            var random=new System.Random(911+variant*37);var vertices=new List<Vector3>();var rock=new List<int>();var cap=new List<int>();
            float Next(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            void Face(List<int> target,Vector3 a,Vector3 b,Vector3 c){int k=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);target.Add(k);target.Add(k+1);target.Add(k+2);}
            void Peak(Vector3 origin,float radius,float height,bool snowy)
            {
                const int sides=7;float[] ring={1,.62f,.30f},level={0,.42f,.70f};var points=new Vector3[3,sides];
                for(int r=0;r<3;r++)for(int s=0;s<sides;s++)
                {
                    float angle=(s+Next(-.28f,.28f)+r*.35f)*Mathf.PI*2/sides,reach=radius*ring[r]*Next(.80f,1.18f);
                    points[r,s]=origin+new Vector3(Mathf.Cos(angle)*reach,height*level[r]*(r==0?1:Next(.86f,1.14f)),Mathf.Sin(angle)*reach);
                }
                var top=origin+new Vector3(Next(-.12f,.12f)*radius,height,Next(-.12f,.12f)*radius);
                for(int s=0;s<sides;s++)
                {
                    int n=(s+1)%sides;
                    for(int r=0;r<2;r++){Face(rock,points[r,s],points[r+1,s],points[r,n]);Face(rock,points[r,n],points[r+1,s],points[r+1,n]);}
                    Face(snowy?cap:rock,points[2,s],top,points[2,n]);
                }
            }
            Peak(Vector3.zero,1.75f,Next(2.5f,3.1f),true);
            float turn=Next(0,Mathf.PI*2);
            Peak(new Vector3(Mathf.Cos(turn),0,Mathf.Sin(turn))*1.35f,1.15f,Next(1.3f,1.8f),false);
            Peak(new Vector3(Mathf.Cos(turn+2.5f),0,Mathf.Sin(turn+2.5f))*1.4f,1.0f,Next(1.0f,1.5f),false);
            // RISKAI_SHARED_ASSET: four border crag meshes, built once.
            var mesh=new Mesh{name="Border crag "+variant,subMeshCount=2};mesh.SetVertices(vertices);mesh.SetTriangles(rock,0);mesh.SetTriangles(cap,1);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return crags[variant]=mesh;
        }
        static bool ClearOfCamps(float x,float z,ImportedMapData data)
        {
            foreach(var c in data.countries)if(new Vector2(x-c.x,z-c.z).sqrMagnitude<64)return false;
            return true;
        }
        static bool PlaceTree(Transform trees,Vector3 point,float height,int seed,BiomeVegetation.ImportedTreeForm form,float yaw,float horizontalX,float horizontalZ,string label)
        {
            int before=trees.childCount;
            BiomeVegetation.ImportedTree(trees,point,height,seed,form);
            if(trees.childCount==before)return false;
            var instance=trees.GetChild(trees.childCount-1);
            instance.name=label;
            // x,y,z -> x,z,y reflects handedness, so authored yaw is negated.
            instance.localRotation=Quaternion.Euler(0,yaw,0);
            instance.localScale=new Vector3(horizontalX,1,horizontalZ);
            return true;
        }
        /// <summary>
        /// Adapts a source destructible to its geographic biome. Source trees never
        /// block WPM pathing, so thinning desert and ice trees is presentation only.
        /// </summary>
        static bool BiomeTree(ImportedMapData data,BiomeVegetation.ImportedTreeForm source,float x,float z,int seed,out BiomeVegetation.ImportedTreeForm form,out float heightScale)
        {
            form=source;heightScale=1;
            var biome=TerrainBiomes.Sample(x,z);
            float roll=(((uint)seed*2654435761u)>>8&1023)/1023f;
            if(biome.Cold>.9f)return false;
            if(biome.Arid>.82f)
            {
                // Sahara and Arabia: rare palm oases.
                if(roll>.16f)return false;
                form=BiomeVegetation.ImportedTreeForm.Palm;heightScale=.85f;return true;
            }
            if(biome.Cold>.72f)
            {
                if(roll>.45f)return false;
                form=BiomeVegetation.ImportedTreeForm.Fir;heightScale=.72f;return true;
            }
            if(biome.Arid>.45f)
            {
                // Mediterranean and semi-arid scrub: sparser olive and holm-oak crowns.
                if(roll>Mathf.Lerp(.85f,.45f,Mathf.InverseLerp(.45f,.82f,biome.Arid)))return false;
                form=roll<.08f&&biome.Arid>.6f?BiomeVegetation.ImportedTreeForm.Palm:BiomeVegetation.ImportedTreeForm.DryOak;
                heightScale=.86f;return true;
            }
            if(biome.Arid>.26f&&biome.Cold<.3f)
            {
                // Steppe: open grassland with scattered, drier groves.
                if(roll>.62f)return false;
                if(source!=BiomeVegetation.ImportedTreeForm.Fir&&roll<.35f)form=BiomeVegetation.ImportedTreeForm.DryOak;
                return true;
            }
            if(biome.Cold>.36f)
            {
                // Boreal taiga: mostly conifers.
                if(roll<.85f)form=BiomeVegetation.ImportedTreeForm.Fir;
                return true;
            }
            if(biome.Lush>.82f&&biome.Cold<.08f)
            {
                // Caribbean and Central American lowlands.
                if(roll<.5f)form=BiomeVegetation.ImportedTreeForm.Palm;
                return true;
            }
            return true;
        }
        static string SourceTreeType(ImportedMapData data,int species)
        {
            if(data.treeSpecies==null||species<0||species>=data.treeSpecies.Length)return "unknown";
            return data.treeSpecies[species];
        }
        static BiomeVegetation.ImportedTreeForm TreeForm(string sourceType)
        {
            int separator=sourceType.IndexOf(':');string code=separator>=0?sourceType.Substring(separator+1):sourceType;
            if(code=="WTst")return BiomeVegetation.ImportedTreeForm.Fir;
            if(code=="BTtc"||code=="BTtw")return BiomeVegetation.ImportedTreeForm.DryOak;
            return BiomeVegetation.ImportedTreeForm.Oak;
        }
        static bool ClearOfPosts(float x,float z,float crownRadius,ImportedMapData data)
        {
            foreach(var c in data.cities)
                if((new Vector2(x-c.x,z-c.z)).sqrMagnitude<Mathf.Max(110,(crownRadius+6)*(crownRadius+6))||
                   (new Vector2(x-c.claimX,z-c.claimZ)).sqrMagnitude<Mathf.Max(64,(crownRadius+5)*(crownRadius+5)))return false;
            return true;
        }
        static void CreatePortPlatforms(Transform root,ImportedMapData data)
        {
            foreach(var c in data.cities)
            {
                if(!c.port)continue;
                Vector3 city=new Vector3(c.x,.55f,c.z),claim=new Vector3(c.claimX,.55f,c.claimZ);
                var layout=ImportedPortLayout.Resolve(city,claim);
                string label=layout.Shape==ImportedPortLayout.PierShape.CliffRamp?"Cliff harbor ramp":"Harbor causeway";
                // One direct deck is shorter, clearer and cannot create a blocked
                // corner where two independently baked NavMesh strips overlap.
                Platform(root,layout.Shore,layout.Claim,ImportedPortLayout.WalkwayWidth,label);
            }
        }
        static void Platform(Transform root,Vector3 from,Vector3 to,float width,string label)
        {
            NavalArt.CreatePierDeck(root,from,to,width,label,true,true);
        }
    }
}
