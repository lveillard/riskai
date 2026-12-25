Shader "RiskAI/ImportedWater"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10"}
  Pass
  {
   Tags {"LightMode"="UniversalForwardOnly"} ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #define RISK_IMPORTED_WATER 1
   #include "WaterSurface.hlsl"
   #include "BiomeField.hlsl"
   struct A {float4 p:POSITION;};
   struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;half fog:TEXCOORD1;};
   V Vert(A a){V o;VertexPositionInputs p=GetVertexPositionInputs(a.p.xyz);o.p=p.positionCS;o.w=p.positionWS;o.fog=ComputeFogFactor(o.p.z);return o;}
   half4 Frag(V i):SV_Target
   {
    // The shallow band follows 2.56 m source cells; reading it at a warped point
    // rounds the square halos around islands and harbours.
    float2 meander=float2(WaterNoise(i.w.xz*.21+4.7),WaterNoise(i.w.xz*.21+23.1))-.5;
    float3 coast=RiskCoastSurface(i.w.xz+meander*4.2)*RiskCoastOutsideFade(i.w.xz,WaterNoise(i.w.xz*.05+8.3));
    half4 color=RiskWater(i.w,i.p,float3(0,1,0),0,0,coast.b);
    // Fine blue grain keeps source shallows alive without tinting whole W3E
    // quads or drawing a sine ridge along quantized coast-field contours.
    float2 grainPoint=WaterRotate(NaturalWarp(i.w.xz))*1.7+_Time.y*float2(.025,-.031);
    half grain=WaterFilteredNoise(grainPoint);
    half shallow=smoothstep(.08,.82,coast.b);
    color.rgb+=smoothstep(.70,.91,grain)*shallow*half3(.004,.012,.022);
    // Clear turquoise shallows; the ground shader draws the lapping line, so piers stay clean.
    // The band sets the width (the bed drops within two metres); its noise breaks the outline.
    half lagoon=smoothstep(.10,.80,coast.b+(WaterNoise(i.w.xz*.33+9.4)-.5)*.26);
    color.rgb=lerp(color.rgb,color.rgb*.62+half3(.022,.165,.170),lagoon*.60);
    half horizon=RiskHorizonFade(i.w.xz);
    color.rgb=lerp(color.rgb,_RiskHorizonColor.rgb,horizon);color.a=max(color.a,horizon);
    color.rgb=MixFog(color.rgb,i.fog);return color;
   }
   ENDHLSL
  }
 }
}
