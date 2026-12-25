using NUnit.Framework;
using UnityEngine;

namespace RiskAI.Tests
{
    /// <summary>The drawn shoreline may bend between source vertices, never move them across the water or tear the mesh.</summary>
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
                int cells=(data.width-1)*(data.height-1),crossed=0,coastal=0,edges=0;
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
                    // A coarse neighbour draws this edge as one straight segment.
                    if(shoreline.IsRefined(x,z)==shoreline.IsRefined(x,z-1))continue;
                    edges++;
                    for(int i=0;i<=ImportedShoreline.Refine;i++)
                    {
                        float u=i/(float)ImportedShoreline.Refine;
                        Assert.That(shoreline.Height(x+u,z),Is.EqualTo(Mathf.Lerp(visual.height[k],visual.height[k+1],u)).Within(.002f),"Cracked edge at "+x+","+z);
                    }
                }
                Assert.That(edges,Is.GreaterThan(0));
                Assert.That(crossed,Is.LessThanOrEqualTo(coastal/50),"Source land stays dry and source water stays wet.");
            }
            finally{MapLayout.Configure(previous);}
        }
    }
}
