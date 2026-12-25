Shader "RiskAI/RiverWater"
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
   #include "WaterSurface.hlsl"
   #include "BiomeField.hlsl"
   struct A {float4 p:POSITION;};struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;half fog:TEXCOORD1;};
   V Vert(A a){V o;VertexPositionInputs p=GetVertexPositionInputs(a.p.xyz);o.p=p.positionCS;o.w=p.positionWS;o.fog=ComputeFogFactor(o.p.z);return o;}
   half4 Frag(V i):SV_Target{half4 c=RiskWater(i.w,i.p,float3(0,1,0),0,0);
    // Same clear shallows as the imported seas, along the coast and around the islands.
    float offshore=RiskShore(i.w.xz/max(1,_RiskMapScale))*_RiskMapScale;
    half lagoon=step(0,offshore)*(1-smoothstep(1.2,6.5,offshore+(WaterNoise(i.w.xz*.33+9.4)-.5)*3.2));
    c.rgb=lerp(c.rgb,c.rgb*.62+half3(.022,.165,.170),lagoon*.60);
    half horizon=RiskHorizonFade(i.w.xz);c.rgb=lerp(c.rgb,_RiskHorizonColor.rgb,horizon);c.a=max(c.a,horizon);c.rgb=MixFog(c.rgb,i.fog);return c;}
   ENDHLSL
  }
 }
}
