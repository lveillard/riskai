using System.Runtime.CompilerServices;
using UnityEngine;

namespace RiskAI
{
    /// <summary>
    /// Presentation-only shoreline of the W3E maps. The source stores land or water per
    /// 2.56 m vertex, which draws coasts as stairs and shelves as blocks. A smooth signed
    /// field (positive on land) passes between those vertices, keeps them on their own
    /// side (a small meander may cross up to 2 % of the coastal ones), and shapes the bank and the bed around the water level. Navigation,
    /// collision and ImportedMapData.HeightAt keep reading the source.
    /// </summary>
    public sealed class ImportedShoreline
    {
        /// <summary>Subdivisions of a refined W3E cell.</summary>
        public const int Refine=3;
        // Smallest field value of a source vertex on its own side of the waterline.
        const float Margin=.3f;
        const float BedReach=.95f;

        readonly ImportedMapData data;readonly ImportedMapSkirt.Samples visual;
        readonly int width,height;readonly float[] field;readonly bool[] refined;readonly byte[] frozen;
        public int RefinedCells{get;private set;}

        static readonly ConditionalWeakTable<ImportedMapData,ImportedShoreline> cache=new ConditionalWeakTable<ImportedMapData,ImportedShoreline>();
        public static ImportedShoreline For(ImportedMapData data)
        {
            if(cache.TryGetValue(data,out var found))return found;
            var shoreline=new ImportedShoreline(data);cache.Add(data,shoreline);return shoreline;
        }

        ImportedShoreline(ImportedMapData data)
        {
            this.data=data;visual=ImportedMapSkirt.For(data);width=data.width;height=data.height;
            field=new float[width*height];refined=new bool[width*height];frozen=new byte[width*height];
            for(int i=0;i<field.Length;i++)field[i]=visual.land[i]!=0?1:-1;
            KeepSourceSides();
            for(int z=0;z<height-1;z++)for(int x=0;x<width-1;x++)
            {
                if(!NeedsDetail(x,z))continue;
                for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++)
                {
                    int cx=x+dx,cz=z+dz;
                    if(cx<0||cz<0||cx>=width-1||cz>=height-1||refined[cz*width+cx])continue;
                    refined[cz*width+cx]=true;RefinedCells++;
                }
            }
            // A vertex shared with a coarse cell (or the grid border) keeps its source height,
            // so refined and coarse triangles always meet on the same straight edge.
            for(int z=0;z<height;z++)for(int x=0;x<width;x++)
                if(!IsRefined(x,z)||!IsRefined(x-1,z)||!IsRefined(x,z-1)||!IsRefined(x-1,z-1))frozen[z*width+x]=1;
        }

        public bool IsRefined(int x,int z)=>x>=0&&z>=0&&x<width-1&&z<height-1&&refined[z*width+x];

        // The waterline, and the edges of submerged shelves that show through the shallows.
        bool NeedsDetail(int x,int z)
        {
            int k=z*width+x,land=visual.land[k]+visual.land[k+1]+visual.land[k+width]+visual.land[k+width+1];
            if(land>0)return land<4;
            float low=float.MaxValue,high=float.MinValue;
            for(int i=0;i<4;i++)
            {
                int j=k+(i&1)+(i>>1)*width;float bed=visual.height[j]-visual.water[j];
                low=Mathf.Min(low,bed);high=Mathf.Max(high,bed);
            }
            return high>-1.5f&&high-low>.45f;
        }

        // The spline averages its neighbours, so a one-cell cape or inlet would vanish.
        void KeepSourceSides()
        {
            var near=new System.Collections.Generic.List<int>();
            for(int z=0;z<height;z++)for(int x=0;x<width;x++)
            {
                int k=z*width+x;bool mixed=false;
                for(int dz=-1;dz<=1&&!mixed;dz++)for(int dx=-1;dx<=1&&!mixed;dx++)
                    mixed=visual.land[Index(x+dx,z+dz)]!=visual.land[k];
                if(mixed)near.Add(k);
            }
            for(int pass=0;pass<10;pass++)
                foreach(int k in near)
                {
                    int x=k%width,z=k/width;float side=visual.land[k]!=0?1:-1;
                    float value=(16*field[k]+4*(field[Index(x-1,z)]+field[Index(x+1,z)]+field[Index(x,z-1)]+field[Index(x,z+1)])
                        +field[Index(x-1,z-1)]+field[Index(x+1,z-1)]+field[Index(x-1,z+1)]+field[Index(x+1,z+1)])/36f;
                    float missing=Margin-side*value;
                    if(missing>0)field[k]=side*Mathf.Min(3,side*field[k]+missing*2.25f);
                }
        }

        int Index(int x,int z)=>Mathf.Clamp(z,0,height-1)*width+Mathf.Clamp(x,0,width-1);

        static Vector4 Spline(float t)
        {
            float u=1-t,t2=t*t,t3=t2*t;
            return new Vector4(u*u*u,3*t3-6*t2+4,-3*t3+3*t2+3*t+1,t3)/6f;
        }

        /// <summary>World position of a point in W3E cell units, following the rounded source corners.</summary>
        public Vector2 Position(float gx,float gz)
        {
            int x=Mathf.Clamp((int)gx,0,width-2),z=Mathf.Clamp((int)gz,0,height-2);float u=gx-x,v=gz-z;
            return Vector2.LerpUnclamped(
                Vector2.LerpUnclamped(ImportedMapSkirt.Vertex(data,visual,x,z),ImportedMapSkirt.Vertex(data,visual,x+1,z),u),
                Vector2.LerpUnclamped(ImportedMapSkirt.Vertex(data,visual,x,z+1),ImportedMapSkirt.Vertex(data,visual,x+1,z+1),u),v);
        }

        /// <summary>1 where the surface must follow the coarse source edge, 0 inside the refined band.</summary>
        public float Frozen(float gx,float gz)
        {
            int x=Mathf.Clamp((int)gx,0,width-2),z=Mathf.Clamp((int)gz,0,height-2),k=z*width+x;float u=gx-x,v=gz-z;
            return Mathf.Lerp(Mathf.Lerp(frozen[k],frozen[k+1],u),Mathf.Lerp(frozen[k+width],frozen[k+width+1],u),v);
        }

        /// <summary>Height of the ground as drawn: the refined bank on imported coasts, MapLayout.Height elsewhere.</summary>
        public static float DrawnHeight(float x,float z)
        {
            if(!MapLayout.IsImported)return MapLayout.Height(x,z);
            var data=MapLayout.Imported;var shoreline=For(data);var source=data.SourcePositionAt(x,z);
            float gx=(source.x-data.originX)/data.cellSize,gz=(source.y-data.originZ)/data.cellSize;
            return shoreline.IsRefined(Mathf.FloorToInt(gx),Mathf.FloorToInt(gz))?shoreline.Height(gx,gz):MapLayout.Height(x,z);
        }

        /// <summary>Drawn ground height at a point in W3E cell units.</summary>
        public float Height(float gx,float gz)
        {
            int x=Mathf.Clamp((int)gx,0,width-2),z=Mathf.Clamp((int)gz,0,height-2),k=z*width+x;float u=gx-x,v=gz-z;
            var h=visual.height;
            float source=Mathf.Lerp(Mathf.Lerp(h[k],h[k+1],u),Mathf.Lerp(h[k+width],h[k+width+1],u),v);
            if(!refined[k])return source;
            float freeze=Frozen(gx,gz);if(freeze>=1)return source;

            // A small meander keeps long straight source coasts from reading as ruled lines.
            float wx=gx+(Mathf.PerlinNoise(gx*.43f+3.7f,gz*.43f+8.1f)-.5f)*.5f+(Mathf.PerlinNoise(gx*1.1f+21.3f,gz*1.1f+4.9f)-.5f)*.18f;
            float wz=gz+(Mathf.PerlinNoise(gx*.43f+12.9f,gz*.43f+1.3f)-.5f)*.5f+(Mathf.PerlinNoise(gx*1.1f+7.7f,gz*1.1f+15.1f)-.5f)*.18f;
            int ix=Mathf.FloorToInt(wx),iz=Mathf.FloorToInt(wz);
            Vector4 a=Spline(wx-ix),b=Spline(wz-iz);
            float signed=0,landHeight=0,landWeight=0,bedHeight=0,bedWeight=0;
            for(int dz=0;dz<4;dz++)for(int dx=0;dx<4;dx++)
            {
                int j=Index(ix+dx-1,iz+dz-1);float weight=a[dx]*b[dz];
                signed+=weight*field[j];
                if(visual.land[j]!=0){landHeight+=weight*h[j];landWeight+=weight;}
                else {bedHeight+=weight*h[j];bedWeight+=weight;}
            }
            float level=visual.water[k],shaped;
            if(signed>=0)
            {
                // Beaches slope gently; green and rocky shores end in a short steep bank.
                var point=Position(gx,gz);float sand=ShoreAccess.SurfaceWeights(point.x,point.y).x;
                float top=Mathf.Max(level+.12f,landWeight>.0001f?landHeight/landWeight:source);
                float t=Mathf.Clamp01(signed/Mathf.Lerp(.34f,.8f,sand));
                shaped=level+(top-level)*Mathf.Lerp(t*t*(3-2*t),t*(2-t),.45f);
            }
            else
            {
                float bed=Mathf.Min(level-.15f,bedWeight>.0001f?bedHeight/bedWeight:source);
                float t=Mathf.Clamp01(-signed/BedReach);
                shaped=level-(level-bed)*t*(.55f+.45f*t);
            }
            return Mathf.Lerp(shaped,source,Mathf.SmoothStep(0,1,freeze));
        }
    }
}
