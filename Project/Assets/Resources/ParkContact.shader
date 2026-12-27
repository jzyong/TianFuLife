Shader "Chengdu/ParkContact" {
 SubShader {
  Tags {"RenderPipeline"="HDRenderPipeline" "Queue"="Transparent-35" "RenderType"="Transparent"}
  Pass {
   Tags {"LightMode"="ForwardOnly"}
   Cull Off ZWrite Off ZTest LEqual Blend Zero OneMinusSrcAlpha
   ColorMask RGB
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   struct Varyings { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; };
   Varyings Vert(float3 p:POSITION,float2 uv:TEXCOORD0) {
      Varyings o;
      o.clip=TransformObjectToHClip(p);
      o.uv=uv;
      return o;
   }
   float4 Frag(Varyings i):SV_Target0 {
      float w=saturate(1-dot(i.uv,i.uv));
      return float4(0,0,0,.56*w*w);
   }
   ENDHLSL
  }
 }
}
