Shader "Chengdu/IceBloom"
{
 SubShader
 {
  Cull Off ZWrite Off ZTest Always
  Pass
  {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   float _Clock, _Side, _Stories;
   float hash21(float2 p){
       float3 q=frac(p.xyx*float3(.1031,.103,.0973));
       q+=dot(q,q.yzx+33.33);
       return frac((q.x+q.y)*q.z);
   }
   // Cracked-ice screen. Perturb shared lattice nodes, retaining the same
   // edges on adjacent panels and wrapping the corner at the UV seam.
   float2 node(float2 p){
       float count=_Stories<20?64:32;
       float2 key=float2(frac(p.x/count)*count,p.y);
       return p+.18+.64*float2(hash21(key),hash21(key+4.2));
   }
   float segment(float2 p,float2 a,float2 b){
       float2 d=b-a;
       return length(p-a-d*saturate(dot(p-a,d)/dot(d,d)));
   }
   float ice(float2 uv){
       float2 p=uv*(_Stories<20?float2(64,14):float2(32,44));
       float2 c=floor(p);
       float dist=1;
       [unroll] for(int y=-1;y<=0;y++)
       [unroll] for(int x=-1;x<=0;x++){
           float2 a=c+float2(x,y);
           float2 l=node(a),r=node(a+float2(1,0)),u=node(a+float2(0,1)),v=node(a+1);
           float side=hash21(a);
           float diag=side<.5?segment(p,l,v):segment(p,r,u);
           dist=min(dist,min(diag,min(segment(p,r,v),segment(p,u,v))));
       }
       return 1-smoothstep(.011,.034,dist);
   }
   float3 night(float2 uv,float2 id,float lattice){
       float x=uv.x*6.2831853;
       float t=_Clock*.56;
       float y=uv.y;
       float mixSky=.5+.5*sin(t*.44);
       float3 low=lerp(float3(.01,.012,.14),float3(.012,.08,.18),mixSky);
       float3 high=lerp(float3(.28,.005,.04),float3(.07,.007,.25),mixSky);
       float3 col=lerp(low,high,smoothstep(.15,1,y));
       float stars=hash21(floor(uv*float2(192,284))+37.1);
       col+=step(.998,stars)*(.22+.19*sin(2*t+stars*431))*float3(1,.59,.31);
       // An original two-tower LED programme. Gold threads travel over
       // a blue river. A circular bloom rises with a matching shared phase.
       float rise=frac(_Clock/19);
       float2 center=float2(.5+.062*sin(t),.18+.67*rise);
       float2 d=float2(frac(uv.x-center.x+.5)-.5,y-center.y)*float2(.72,1);
       float a=atan2(d.y,d.x);
       float r=length(d);
       float petals=.046+.065*pow(abs(cos(a*2.5+t*.27)),.78);
       float stroke=abs(r-petals);
       float bloom=exp(-280*stroke)+.29*exp(-46*stroke)+exp(-r*53);
       bloom+=.8*exp(-315*abs(r-.023-.046*pow(abs(sin(a*2.5+t*.27)),.86)));
       bloom+=.65*exp(-146*abs(r-.019))+.3*exp(-93*abs(r-.15));
       col+=float3(1,.38,.066)*bloom*smoothstep(0,.15,rise)*(1-smoothstep(.77,1,rise));
       [unroll] for(int i=0;i<4;i++){
           float wave=.12+.144*i+.16*sin(t+i*.35)+.09*sin(x*2+t+.55*i)+.025*cos(4*x-1.3*t);
           float w=y-wave;
           float3 tint=i%2==0?float3(.019,.42,1):float3(1,.388,.048);
           float filament=exp(-302*abs(w))+.26*exp(-38*abs(w));
           filament+=.35*pow(abs(cos(w*286)),8)*exp(-27*abs(w-.035));
           col+=tint*filament;
       }
       return col*(.84+.16*lattice)*(.76+.24*cos(uv.y*6.2831853*209));
   }
   float4 frag(v2f_img f):SV_Target{
       float2 uv=f.uv;
       float2 cells=uv*float2(_Stories<20?162:98,_Stories);
       float2 id=floor(cells);
       float2 pane=abs(frac(cells)-.5);
       float seed=hash21(id);
       float lattice=_Clock<0?ice(uv):.6;
       float3 col;
       if(_Clock>=0){
           col=night(uv,id,lattice);
       }else{
           float x=uv.x*6.2831853;
           float sky=.56+.24*cos(x*3+.1*_Side)+.14*sin(2*x)+.08*sin(x*11);
           float reflection=.14+.32*hash21(float2(floor(uv.x*21),_Side));
           sky*=lerp(.36,1,smoothstep(reflection-.013,reflection+.01,uv.y));
           float3 glass=lerp(float3(.032,.076,.094),float3(.324,.478,.58),sky);
           glass*=.79+.24*seed+.12*sin(id.x);
           glass*=1-.51*smoothstep(.23,.26,pane.y);
           glass*=1-.68*smoothstep(.402,.498,pane.x);
           float3 silver=float3(.74,.77,.76)*(.52+.45*sky+.11*seed);
           col=lerp(glass,silver,lattice);
       }
       return float4(col,1);
   }
   ENDCG
  }
 }
}
