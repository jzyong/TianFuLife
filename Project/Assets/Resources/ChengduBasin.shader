Shader "Chengdu/Basin" {
 Properties { _Cover("Coverage",2D)="black"{} }
 SubShader {
  Tags {"RenderPipeline"="HDRenderPipeline" "Queue"="Transparent-46" "RenderType"="Transparent"}
  Pass {
   Tags {"LightMode"="ForwardOnly"}
   Cull Back ZWrite On ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_local _ DISTRICT PLAIN
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
   #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
   CBUFFER_START(UnityPerMaterial)
    float _SkyIndex, _NearRing, _FarRing;
    float3 _SunDir;
   CBUFFER_END
   TEXTURE2D(_Cover); SAMPLER(sampler_Cover);
   struct Input {
     float3 p:POSITION;
     float3 n:NORMAL;
     float2 uv:TEXCOORD0;
     float4 block:TEXCOORD1;
   };
   struct Varying {
     float4 pos:SV_POSITION;
     float3 rel:TEXCOORD0;
     float3 normal:TEXCOORD1;
     float3 data:TEXCOORD2;
   };
   Varying Vert(Input i) {
     Varying o;
     float3 r=TransformObjectToWorld(i.p);
     #if defined(PLAIN)
       o.rel=r;o.normal=0;o.data=i.p;
     #elif defined(DISTRICT)
       float d=distance(i.block.xy,_WorldSpaceCameraPos.xz);
       // The low detail proxy is entirely behind its corresponding near shell.
       o.data=float3(i.uv.x+i.uv.y,i.p.y,d);
       o.normal=float3(i.block.z,i.block.xy);
       if(d>_FarRing || (d<_NearRing && i.block.w==0))r=0;
       o.rel=r;
     #else
       // A local tangent plane with geometric curvature. Keep the game road
       // plane untouched. Only the depth projection, never the angle, is compressed.
       float extent=length(r.xz);
       float2 edge=max(abs(i.p.xz-float2(-1625,725))-float2(3975,12275),0);
       float h=i.p.y*smoothstep(500,4300,length(edge));
       r.y=h-_WorldSpaceCameraPos.y-dot(r.xz,r.xz)/12742000;
       o.rel=r;
       o.normal=i.n;
       o.data=float3(i.p.y,i.p.xz);
       float span=max(extent-9250,0);
       r*=min(1,(9250+5180*span/(span+32000))/max(extent,.1));
     #endif
     o.pos=TransformWorldToHClip(r);
     return o;
   }
   float Rand(float2 p) {
     float3 v=frac(p.xyx*float3(.1031,.103,.0973));
     v+=dot(v,v.yzx+33.33);
     return frac((v.x+v.y)*v.z);
   }
   float Fold(float2 at) {
     float2 cell=floor(at),u=frac(at);
     u=u*u*(3-2*u);
     return lerp(lerp(Rand(cell),Rand(cell+float2(1,0)),u.x),
                 lerp(Rand(cell+float2(0,1)),Rand(cell+1),u.x),u.y);
   }
   float3 Air(float3 sunlit,float3 sunset,float3 rain,float3 night) {
     return _SkyIndex<.5?sunlit:_SkyIndex<1.5?sunset:_SkyIndex<2.5?rain:night;
   }
   float4 Frag(Varying i):SV_Target {
     float3 view=normalize(i.rel);
     float west=pow(saturate(dot(view,_SunDir)),9);
     float3 haze=Air(float3(.36,.455,.57),float3(.51,.362,.291),float3(.345,.389,.444),float3(.011,.023,.061));
     float3 beam=Air(float3(.15,.115,.085),float3(.46,.185,.054),float3(.055,.05,.046),float3(.01,.016,.036));
     haze+=west*beam;
     #if defined(PLAIN)
       float d=length(i.rel.xz);
       clip(d-360);
       float2 uv=(i.data.xz+float2(14400,20480))/float2(25600,40960);
       float2 land=SAMPLE_TEXTURE2D_BIAS(_Cover,sampler_Cover,uv,-.74).rg;
       float tree=1-smoothstep(.04,.22,land.x);
       float city=smoothstep(.36,.84,land.x);
       float3 lawn=lerp(float3(.094,.125,.076),float3(.031,.074,.053),tree);
       float3 base=lerp(lawn,float3(.176,.173,.163),city);
       base=lerp(base,float3(.088,.167,.204),smoothstep(.23,.81,land.y));
       float3 ground=Air(base,base*float3(1.18,.84,.73),base*float3(.97,1,1.21),base*float3(.054,.096,.171));
       float scattering=saturate(1-exp2(-max(0,d-345)*.00044));
       if(_SkyIndex>2.5)ground+=city*float3(.023,.011,.003);
       return float4(lerp(ground,haze*.882,scattering),smoothstep(360,830,d));
     #elif defined(DISTRICT)
       float d=i.data.z;
       float seed=Rand(i.normal.yz);
       float2 st=i.data.xy*float2(.37,.305);
       float3 face=normalize(cross(ddy(i.rel),ddx(i.rel)));
       float light=saturate(dot(face,_SunDir)*.59+.41);
       float3 tint=Air(float3(.107,.142,.165),float3(.138,.097,.079),float3(.125,.142,.164),float3(.003,.006,.015));
       float base=saturate(.57*i.data.y/max(i.normal.x,1)+.63);
       float3 stone=tint*(.53+light*.91+seed*.49)*base;
       float glass=step(.19,frac(st.x))*step(.35,frac(st.y));
       float filter=1-smoothstep(.28,1.1,max(fwidth(st.x),fwidth(st.y)));
       stone*=1-.38*lerp(.48,glass,filter);
       if(_SkyIndex>2.5){
         float lit=step(.858,Rand(floor(st)+seed*32));
         stone+=float3(.35,.153,.047)*lerp(.0025,lit*glass,filter)*(.3+seed);
       }
       float fog=saturate(1-exp2(-max(0,d-360)*.00045));
       fog=lerp(fog,1,smoothstep(_FarRing*.68,_FarRing,d)*.92);
       float3 col=lerp(stone,haze*.876,fog);
       return float4(col,1);
     #else
       float d=length(i.rel.xz);
       clip(d-2800);
       float3 n=normalize(i.normal);
       float lit=saturate(dot(n,_SunDir));
       // Break the snow line along folds in the measured slopes. The
       // apparent scale is world-locked, including at high magnification.
       float2 xy=float2(i.data.z+.71*i.data.y,i.data.x+.18*i.data.z);
       float detail=saturate(2-length(fwidth(xy))/145);
       float2 crest=xy*float2(.0024,.0014);
       float veins=Fold(crest)*.48+.3*Fold(crest*2.23)+.22*Fold(crest*5.3);
       float outcrop=(veins-.5)*detail;
       float exposure=dot(n,float3(135,810,302));
       float snow=smoothstep(3660,4420,i.data.x+exposure+outcrop*1740);
       float ledge=smoothstep(1550,2970,i.data.x);
       float3 rock=Air(float3(.051,.099,.164),float3(.096,.074,.115),float3(.12,.165,.21),float3(.003,.008,.027));
       float3 ice=Air(float3(.71,.81,.94),float3(.98,.555,.27),float3(.46,.50,.52),float3(.038,.053,.096));
       float skyLight=.46+.23*n.y+1.22*lit+outcrop*ledge;
       rock=lerp(rock,rock*float3(1.16,1.09,1.02),ledge);
       float3 col=lerp(rock*skyLight,ice*(.32+lit*.96+outcrop*.88),snow);
       float strata=1-smoothstep(-.008,.025,view.y);
       float mist=saturate(.14+.19*smoothstep(3000,47000,d)+.23*smoothstep(52000,192000,d)-.24*snow+.18*strata);
       if(_SkyIndex>1.5&&_SkyIndex<2.5)mist=lerp(mist,1,.79);
       float veil=Fold(float2(i.data.z*.00031+i.data.y*.00012,i.data.x*.003));
       mist=saturate(mist+.35*smoothstep(.56,.9,veil)*ledge*(1-snow));
       col=lerp(col,haze,mist);
       col=lerp(haze*.88,col,smoothstep(20,440,i.data.x)*smoothstep(-.012,.010,view.y));
       return float4(col,1);
     #endif
   }
   ENDHLSL
  }
 }
}
