Shader "Chengdu/LaneCover" {
 Properties {
    _Ink("Pigment",Color)=(1,1,1,1)
    _Grain("Worn paint",2D)="white"{}
 }
 SubShader {
  Tags {"RenderPipeline"="HDRenderPipeline" "Queue"="Geometry"}
  Pass {
   Name "DBufferMesh"
   Tags {"LightMode"="DBufferMesh"}
   Cull Back ZWrite Off ZTest LEqual
   // Diffuse coverage only. The receiver supplies depth, normals, motion and lighting.
   Blend 0 SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha
   ColorMask RGBA 0
   ColorMask 0 1
   ColorMask 0 2
   ColorMask 0 3
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 4.5
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float4 _Ink;
   CBUFFER_END
   TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
   struct Attributes {
     float3 positionOS:POSITION;
     float2 metres:TEXCOORD0;
     float4 stripe:TANGENT;
   };
   struct Varyings {
     float4 positionCS:SV_POSITION;
     float2 metres:TEXCOORD0;
     nointerpolation float4 stripe:TEXCOORD1;
     float2 grainUV:TEXCOORD2;
   };
   Varyings Vert(Attributes v) {
     Varyings o;
     o.positionCS=TransformObjectToHClip(v.positionOS);
     o.stripe=v.stripe;
     o.metres=v.metres;
     o.grainUV=v.positionOS.xz*.2;
     return o;
   }
   // Integral of a repeating 4 m stroke and 6 m gap. The difference at
   // the ends of the pixel footprint preserves faint distant dashes.
   float painted(float x) {
     float n=floor(x*.1);
     return n*4+min(x-10*n,4);
   }
   float4 Frag(Varyings i):SV_Target0 {
     float2 p=i.metres;
     float2 w=max(fwidth(p),.001);
     float4 stripe=i.stripe;
     float across=saturate((min(p.x+w.x*.5,stripe.x)-max(p.x-w.x*.5,-stripe.x))/w.x);
     float a=max(p.y-w.y*.5,0);
     float b=min(p.y+w.y*.5,stripe.y);
     float covered=stripe.w>0?painted(b+stripe.z)-painted(a+stripe.z):b-a;
     float lengthAA=saturate(covered/w.y);
     float3 grain=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,i.grainUV).rgb;
     // At grazing angles HDR highlights can make narrow gaps read as a
     // solid line after tone mapping. Only roll off fractional dash coverage.
     float coverage=across*lengthAA;
     if(stripe.w>0)coverage*=lerp(.44,1.0,coverage);
     return float4(_Ink.rgb*grain,coverage);
   }
   ENDHLSL
  }
 }
}
