using NUnit.Framework;
using UnityEngine;

namespace RiskAI.Tests
{
    /// <summary>The drawn shoreline may bend between source vertices, but moves almost none across the water (at most 2 %) and never tears the mesh.</summary>
    public sealed class ImportedShorelineTests
    {
        [TestCase(ScenarioMap.Europe)]
        [TestCase(ScenarioMap.NewWorld)]
        public void SmoothCoastKeepsSourceSidesAndClosedEdges(ScenarioMap map)
        {
            var previous=MapLayout.Scenario;
            try
            {
                MapLayout.Configure(map);
                var data=MapLayout.Imported;var visual=ImportedMapSkirt.For(data);var shoreline=ImportedShoreline.For(data);
                int cells=(data.width-1)*(data.height-1),crossed=0,coastal=0;var edges=new int[2];
                Assert.That(shoreline.RefinedCells,Is.GreaterThan(0).And.LessThan(cells/3),"Only the coast is refined.");
                for(int z=1;z<data.height-1;z++)for(int x=1;x<data.width-1;x++)
                {
                    int k=z*data.width+x;bool land=visual.land[k]!=0;
                    bool coast=false;for(int d=0;d<4&&!coast;d++)coast=visual.land[k+(d==0?1:d==1?-1:d==2?data.width:-data.width)]!=visual.land[k];
                    if(coast)
                    {
                        coastal++;
                        Assert.That(shoreline.IsRefined(x,z)&&shoreline.IsRefined(x-1,z-1),Is.True,"Every coastal cell is refined.");
                        if(shoreline.Height(x,z)>visual.water[k]!=land)crossed++;
                    }
                    // A coarse neighbour, below or to the left, draws the shared edge as one straight segment.
                    for(int axis=0;axis<2;axis++)
                    {
                        int dx=1-axis,dz=axis;
                        if(shoreline.IsRefined(x,z)==shoreline.IsRefined(x-dz,z-dx))continue;
                        edges[axis]++;
                        for(int i=0;i<=ImportedShoreline.Refine;i++)
                        {
                            float u=i/(float)ImportedShoreline.Refine;
                            Assert.That(shoreline.Height(x+u*dx,z+u*dz),Is.EqualTo(Mathf.Lerp(visual.height[k],visual.height[k+dx+dz*data.width],u)).Within(.002f),"Cracked edge at "+x+","+z+" axis "+axis);
                        }
                    }
                }
                Assert.That(edges,Is.All.GreaterThan(0));
                Assert.That(crossed,Is.LessThanOrEqualTo(coastal/50),"Source land stays dry and source water stays wet.");
            }
            finally{MapLayout.Configure(previous);}
        }
    }
}
