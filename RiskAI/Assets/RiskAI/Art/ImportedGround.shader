Shader "RiskAI/ImportedGround"
{
 Properties { _Atlas("Painted ground",2D)="white"{} _Biomes("Biomes",2D)="white"{} _Cliffs("Rock",2D)="white"{} }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass
  {
   Tags {"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "NaturalNoise.hlsl"
   #include "BiomeField.hlsl"
   TEXTURE2D(_Atlas); SAMPLER(sampler_Atlas);TEXTURE2D(_Cliffs);SAMPLER(sampler_Cliffs);
   TEXTURE2D(_Biomes);SAMPLER(sampler_Biomes);
   struct A {float4 p:POSITION;float3 n:NORMAL;half4 color:COLOR;};
   struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;half fog:TEXCOORD2;half4 color:COLOR;};
   V Vert(A a){V o;VertexPositionInputs p=GetVertexPositionInputs(a.p.xyz);o.p=p.positionCS;o.w=p.positionWS;o.n=TransformObjectToWorldNormal(a.n);o.fog=ComputeFogFactor(o.p.z);o.color=a.color;return o;}
   float _RiskWaterLevel;
   // Linear averages of the atlas tiles used below (measured from the PNGs).
   static const half3 RiskAverageGrass=half3(.0508,.0838,.0058),RiskAverageDry=half3(.1695,.1281,.0437);
   static const half3 RiskAverageSand=half3(.3682,.2523,.1034),RiskAveragePale=half3(.3138,.2922,.2476),RiskAverageRock=half3(.1215,.0925,.0560);
   static const half3 RiskAverageDirt=half3(.2986,.1259,.0152),RiskAverageLitter=half3(.0587,.0368,.0070);
   static const half3 RiskLuma=half3(.30,.59,.11);
   half3 Ground(float2 uv,float2 tile,float2 dx,float2 dy){return SAMPLE_TEXTURE2D_GRAD(_Atlas,sampler_Atlas,frac(uv)*.46+tile+.02,dx*.46,dy*.46).rgb;}
   half3 Grass(half3 tile){return tile*half3(1.36,1.66,1.15)+half3(.004,.004,.008);}
   half3 Dirt(half3 tile){return tile*half3(.64,.98,2.5);}
   half3 BiomeLand(half3 green,half3 dryGrass,half3 pale,half3 sandTile,half3 rock,half arid,half cold,half4 biome,half patch,half biomeNoise,half biomeGrain,half scrubNoise,half rockNoise)
   {
    half3 land=green*lerp(half3(1.06,.98,.84),half3(.84,1.06,.80),biome.b);
    // Steppe: patchy straw over the green, never uniform sand.
    half3 steppe=lerp(green*half3(1.06,1.0,.70),dryGrass*half3(.90,.84,.56),saturate(.45+(biomeNoise-.5)*1.1));
    land=lerp(land,steppe,smoothstep(.16,.42,arid));
    // Mediterranean and semi-arid scrub: ochre ground, olive-green patches and bare limestone outcrops.
    half3 scrub=lerp(dryGrass*half3(.86,.76,.50),green*half3(.98,.90,.60),.34*smoothstep(.35,.7,patch));
    scrub=lerp(scrub,pale*half3(.78,.70,.55),smoothstep(.56,.8,scrubNoise)*.65);
    land=lerp(land,scrub,smoothstep(.44,.66,arid));
    half3 dunes=sandTile*half3(.84,.62,.42)*(.88+biomeNoise*.2);
    land=lerp(land,dunes,smoothstep(.76,.95,arid));
    half3 taiga=green*half3(.70,.84,.80);
    land=lerp(land,taiga,smoothstep(.28,.55,cold)*(1-smoothstep(.62,.8,cold)));
    half3 tundra=lerp(dryGrass*half3(.80,.84,.78),rock*half3(1.02,1.06,1.10),.30+biomeGrain*.36);
    land=lerp(land,tundra,smoothstep(.60,.80,cold));
    half3 snowField=half3(.50,.54,.60)*(.90+biomeGrain*.12);
    land=lerp(land,snowField,smoothstep(.84,.97,cold));
    half rocky=biome.a*smoothstep(.30,.72,rockNoise);
    return lerp(land,lerp(rock*1.2,pale*.85,.45),rocky*.72);
   }
   half4 Frag(V i):SV_Target
   {
    float2 warped=NaturalWarp(i.w.xz);float2 uv=warped*.25;float3 n=normalize(i.n);
    float2 rotated=float2(uv.x*.73+uv.y*.68,-uv.x*.68+uv.y*.73)*.637+17.3;
    half patch=NaturalNoise(warped*.055);
    float2 uvX=ddx(uv),uvY=ddy(uv),rotatedX=ddx(rotated),rotatedY=ddy(rotated);
    half3 grass=lerp(Ground(uv,float2(0,.5),uvX,uvY),Ground(rotated,float2(0,.5),rotatedX,rotatedY),smoothstep(.34,.66,patch));
    half grassDetail=saturate(dot(grass,RiskLuma)*7.2);
    half3 rock=SAMPLE_TEXTURE2D_GRAD(_Cliffs,sampler_Cliffs,frac(uv*.8)*.46+float2(.02,.02),ddx(uv)*.368,ddy(uv)*.368).rgb;
    // Geographic biome: the source tile tint keeps its local variety in temperate
    // land, while arid, cold and highland regions replace the green base.
    half4 biome=RiskBiomeData(i.w.xz);
    half biomeStrength=saturate(_RiskBiomeGrid.w);
    half biomeNoise=NaturalFbm(warped*.07+11.3);
    half arid=saturate(biome.r+(patch-.5)*.24*(1-biome.r*.6));
    half cold=saturate(biome.g+(biomeNoise-.5)*.14);
    half3 dryGrass=SAMPLE_TEXTURE2D_GRAD(_Biomes,sampler_Biomes,frac(uv*.9)*.46+float2(.02,.02),ddx(uv)*.414,ddy(uv)*.414).rgb;
    half3 pale=SAMPLE_TEXTURE2D_GRAD(_Cliffs,sampler_Cliffs,frac(rotated*.6)*.46+float2(.52,.52),ddx(rotated)*.276,ddy(rotated)*.276).rgb;
    half3 sandTile=SAMPLE_TEXTURE2D_GRAD(_Biomes,sampler_Biomes,frac(warped*.19)*.46+float2(.02,.52),ddx(warped*.19)*.46,ddy(warped*.19)*.46).rgb;
    half biomeGrain=NaturalNoise(warped*1.3);
    half scrubNoise=NaturalFbm(warped*.09+3.7),rockNoise=NaturalFbm(warped*.11+7.1);
    // Temperate ground is a painted tileset: lush grass, shaded undergrowth and worn earth.
    half3 litter=Ground(rotated*1.18+3.1,float2(.5,0),rotatedX*1.18,rotatedY*1.18);
    half3 earth=Dirt(Ground(uv*.86+7.7,float2(.5,.5),uvX*.86,uvY*.86));
    half undergrowth=smoothstep(.50,.72,NaturalFbm(warped*.052+21.7))*.72;
    // Small broken patches: the coarse field places them, the finer octaves tear their edges.
    half wornNoise=NaturalFbm(warped*.105+31.3)+(NaturalFbm(i.w.xz*.62+4.4)-.5)*.30+(NaturalNoise(i.w.xz*2.3)-.5)*.10;
    half worn=Ragged(smoothstep(.60,.80,wornNoise),1-grassDetail,.12);
    half dryEdge=smoothstep(.50,.68,wornNoise)*(1-worn);
    half3 green=lerp(Grass(grass),litter*half3(1.05,2.25,1.5),undergrowth*(.45+.55*(1-grassDetail)));
    green=lerp(green,dryGrass*half3(.62,.74,.42),dryEdge*.42);
    green=lerp(green,earth,worn*.86);
    half3 greenAverage=lerp(Grass(RiskAverageGrass),RiskAverageLitter*half3(1.05,2.25,1.5),undergrowth*.70);
    greenAverage=lerp(greenAverage,RiskAverageDry*half3(.62,.74,.42),dryEdge*.42);
    greenAverage=lerp(greenAverage,Dirt(RiskAverageDirt),worn*.86);
    half3 land=BiomeLand(green,dryGrass,pale,sandTile,rock,arid,cold,biome,patch,biomeNoise,biomeGrain,scrubNoise,rockNoise);
    land=lerp(green,land,biomeStrength);
    // Satellite colour grading (NASA Blue Marble, georeferenced per map): the
    // texture blend keeps only its local detail, measured against the same blend
    // of the atlas' average colours, so no source tile or country border shows.
    half4 ground=RiskGroundColor(i.w.xz);
    half groundStrength=saturate(_RiskGroundGrid.w);
    half3 reference=BiomeLand(greenAverage,RiskAverageDry,RiskAveragePale,RiskAverageSand,RiskAverageRock,arid,cold,biome,patch,biomeNoise,biomeGrain,scrubNoise,rockNoise);
    half detail=clamp(dot(land,RiskLuma)/max(dot(reference,RiskLuma),.004),.42,2.1);
    // Where the climate is temperate the painted palette leads and the satellite only
    // tints it; deserts, steppe and ice keep their photographed colour.
    half temperate=(1-smoothstep(.24,.52,arid))*(1-smoothstep(.40,.72,cold));
    half3 satellite=ground.rgb*_RiskGroundGrid.z;
    half3 graded=land*lerp(1,clamp(satellite/max(greenAverage,.012),.55,1.6),.34);
    land=lerp(land,lerp(satellite*lerp(1,detail,.92),graded,temperate*.80),groundStrength*.94);
    half departure=max(groundStrength,biomeStrength*saturate(max(smoothstep(.16,.5,arid),smoothstep(.3,.62,cold))));
    half tileLuma=dot(i.color.rgb,half3(.30,.59,.11));
    // Source tiles are painted per country with straight borders; with satellite
    // colour they no longer tint the ground at all.
    half3 tint=lerp(lerp(i.color.rgb,(.5+.5*tileLuma/.62).xxx,departure),1,groundStrength);
    half3 color=lerp(land,rock*1.25,1-smoothstep(.6,.96,n.y))*tint;
    half ridge=saturate(i.color.a);
    color=lerp(color,rock*half3(.88,.91,.92),ridge*.75);
    half snow=smoothstep(.78,.98,ridge)*smoothstep(.6,.96,n.y);
    half3 snowRock=lerp(rock*half3(1.25,1.35,1.4),half3(.78,.82,.84),.25);
    color=lerp(color,snowRock,snow*.45);
    // Country borders: each country keeps its own ground tone up to a strip of bare, stony earth
    // under a dark verge. Where a real river is the border, a shallow stream replaces the strip.
    float3 border=RiskBorderData(i.w.xz);half stream=0;
    if(border.x>=0)
    {
     half inside=1-saturate(RiskOutsidePlayable(i.w.xz)*.2);
     half3 tone=border.z<1?lerp(half3(.70,.86,.84),half3(1.24,1.12,.86),saturate(border.z)):
      border.z<2?lerp(half3(1.24,1.12,.86),half3(.84,1.10,.70),saturate(border.z-1)):lerp(half3(.84,1.10,.70),half3(1.06,.90,.80),saturate(border.z-2));
     color*=lerp(1,tone,.80*(1-smoothstep(0,50,RiskOutsidePlayable(i.w.xz)))*(1-.75*smoothstep(.55,.85,cold)));
     float wander=(NaturalFbm(i.w.xz*.42+9.4)-.5)*1.5+(NaturalNoise(i.w.xz*1.9)-.5)*.5;
     half river=1-smoothstep(3.6,5.2,border.y);
     half strip=Ragged((1-smoothstep(.55,1.75,border.x+wander))*(1-river),1-grassDetail,.16)*inside;
     half verge=(1-smoothstep(1.2,3.6,border.x+wander))*(1-river)*inside;
     color=lerp(color,color*half3(.60,.62,.60),verge*.75);
     half3 stones=lerp(earth*1.1,pale*half3(.98,.90,.74),smoothstep(.35,.7,NaturalNoise(i.w.xz*1.3+2.2)));
     color=lerp(color,stones,strip*.90*(1-ridge));
     // Border ranges: grey broken rock instead of the turf's tone.
     color=lerp(color,lerp(rock,dot(rock,RiskLuma).xxx,.75)*(1.15+.8*NaturalNoise(i.w.xz*.9+5.1)),smoothstep(.12,.60,ridge)*.85*inside);
     float bank=border.y+wander*.75;
     half3 gravel=lerp(earth*.8,pale*half3(.72,.68,.58),.55);
     color=lerp(color,gravel,(1-smoothstep(1.9,3.1,bank))*inside*.92);
     stream=(1-smoothstep(1.35,1.65,bank))*inside;
     half ripple=NaturalNoise(i.w.xz*float2(1.7,1.7)+_Time.y*float2(.55,-.40))*.6+NaturalNoise(i.w.xz*3.9-_Time.y*float2(.35,.62))*.4;
     half3 streamColor=lerp(half3(.055,.20,.27),half3(.11,.34,.40),smoothstep(.2,1.5,bank));
     streamColor+=smoothstep(.62,.80,ripple)*half3(.20,.26,.27);
     color=lerp(color,streamColor,stream*.94);
    }
    // Source water flags seed a continuous bank band through the waterline.
    // The shared field changes materials, never land, water or navigation.
    float4 coast=RiskCoastSurfaceData(i.w.xz);
    // The clamped coast field would streak outward; shore materials fade out beyond the edge.
    // The bank and wet bed of an edge lake end within a few metres, as its water does.
    coast*=1-smoothstep(0,5+9*NaturalNoise(i.w.xz*.13+8.3),RiskOutsidePlayable(i.w.xz));
    half shore=saturate(coast.b);
    half sand=RiskSandBlend(coast.r);
    // Keep beach identity in the shared field. Grain and broken stone alter
    // only its surface texture, so noise cannot move the boarding cutoff.
    half grain=NaturalNoise(i.w.xz*3.8);
    half pebbles=NaturalNoise(warped*1.3);
    half strata=.5+.5*sin(i.w.y*8.0+NaturalNoise(warped*.19)*6.0);
    half rockLuma=dot(rock,RiskLuma);
    half3 shoreRock=lerp(rock,rockLuma.xxx,.55)*half3(1.02,1.02,.98);
    shoreRock*=.80+strata*.20+pebbles*.26;
    half3 beachSand=lerp(sandTile*half3(1.02,.98,.80),half3(.60,.50,.32),.20);
    beachSand*=.86+grain*.16+pebbles*.14;
    // The bank follows the real height above the water, so its width is the slope's own;
    // the source band only says that this ground belongs to a coast.
    float above=i.w.y-_RiskWaterLevel;
    half coastal=smoothstep(.04,.30,shore);
    half ragged=NaturalFbm(i.w.xz*.34+12.1)*.68+NaturalFbm(i.w.xz*1.15+2.9)*.32;
    half slope=(1-smoothstep(.26,.74,above+(ragged-.5)*.62))*coastal;
    // Beaches also run inland under a broken grass edge; other shores keep their turf.
    half beach=saturate(max(slope*1.4,smoothstep(.36,.86,shore+(ragged-.5)*.62)))*sand;
    half earthy=saturate(slope*1.5)*(1-sand);
    color=lerp(color,lerp(earth*.86,litter*1.5,.35),Ragged(earthy*.74,1-grassDetail,.18)*.85);
    color=lerp(color,shoreRock,Ragged(slope*lerp(.35,1.05,smoothstep(.15,.75,coast.g))*(1-sand),saturate(rockLuma*5),.16));
    // Thin dry grass between turf and sand.
    color=lerp(color,dryGrass*half3(.86,.82,.55),smoothstep(.10,.42,beach)*(1-beach)*.9);
    color=lerp(color,beachSand,Ragged(beach,1-grassDetail,.14));
    // Steep faces turn to rock; on sand only partly, because the drawn bank is steeper than
    // the ground that decides a landing (NavMesh, slope and ocean checks of ShoreAccess).
    half coastalCliff=coastal*(1-sand*.75)*(1-smoothstep(.70,.86,n.y+(ragged-.5)*.14));
    color=lerp(color,shoreRock*.92,coastalCliff*.85);
    // Damp ground just above the waterline.
    color*=lerp(1,.70,(1-smoothstep(.02,.20,above+(pebbles-.5)*.08))*coastal);
    // Overlapping irregular patches break the square repetition without changing source biomes.
    half meadow=NaturalFbm(warped*.16+patch*2);
    color*=lerp(lerp(half3(.84,.92,.80),half3(.90,.88,.86),departure),lerp(half3(1.10,1.07,.96),half3(1.06,1.05,1.03),groundStrength),patch);
    color*=.84+meadow*.30;
    // Reuse the finely grained rock atlas for the submerged bed. A high-contrast
    // value-noise threshold looks like a square mosaic, not small wet stones.
    // No extra texture fetch: this is the same filtered rock sample as the bank.
    half3 wetPebbles=lerp(rock,rockLuma.xxx,.6)*half3(.78,.80,.74);
    wetPebbles*=.92+pebbles*.10;
    // Sand carries on under the shallows; stone takes over with depth.
    half3 wetBed=lerp(wetPebbles,beachSand*.62,saturate(.34+sand*.6)*(1-smoothstep(.5,1.5,-above)*.6));
    color=lerp(color,wetBed,smoothstep(.0,.16,-above));
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.w),i.w,half4(1,1,1,1));
    color*=half3(.36,.41,.43)+sun.color*saturate(dot(n,sun.direction))*lerp(.24,1,sun.shadowAttenuation)*.78;
    // Lapping foam on the waterline itself: a thin lace that breathes up and down the bank.
    float swash=.055+.045*sin(_Time.y*.9+NaturalNoise(i.w.xz*.21)*12.0);
    half lace=1-smoothstep(.01,.085,abs(above-swash+(ragged-.5)*.18));
    color=lerp(color,half3(.72,.82,.80),lace*coastal*(.25+.75*smoothstep(.25,.85,NaturalNoise(i.w.xz*1.1+_Time.y*.10)))*.42);
    // Extruded continuation beyond the playable rectangle recedes into the horizon.
    color=lerp(color,_RiskHorizonColor.rgb,RiskHorizonFade(i.w.xz));
    return half4(MixFog(color,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
