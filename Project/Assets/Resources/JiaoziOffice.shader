Shader "Chengdu/JiaoziOffice" {
 SubShader {
  Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   float _Dusk,_Store;
   float hash(float2 p){
       float3 h=frac(p.xyx*float3(.1031,.11369,.13787));
       h+=dot(h,h.yzx+19.19);
       return frac((h.x+h.y)*h.z);
   }
   float4 displayWindow(float2 uv){
       // Eight different 3-pane display windows. Mip the whole strip together.
       float2 id=floor(uv*float2(4,2));
       float2 p=saturate((frac(uv*float2(4,2))-.02)/.96);
       float theme=id.x+id.y*4;
       float amber=hash(id+7);
       float3 glow=lerp(float3(.53,.68,.87),float3(1,.56,.235),.35+.65*amber);
       float x=p.x,y=p.y;
       float3 col=glow*(.055+.3*y);
       float back=step(.089,y)*step(y,.62)*step(.11,x)*step(x,.89);
       col*=1-.65*back;
       if(id.x<2){
           float2 rack=float2(x*22,(y-.09)*7.6);
           float2 q=frac(rack);
           float merch=hash(floor(rack)+theme*94);
           float3 tint=lerp(float3(.32,.065,.045),float3(.15,.35,.26),merch);
           float item=step(.24,merch)*step(.17,q.x)*step(q.y,.18+.69*merch);
           float3 shelf=glow*(.06+.25*q.y)+tint*item;
           shelf*=1-.74*step(.95,frac(x*6));
           col=lerp(col,lerp(shelf,glow*.72,step(.9,q.y)),back);
       }else{
           float folds=sin(84*x+.7*y)*.018;
           col+=back*(folds+glow*.17);
           float desk=step(y,.245)*step(.08,y)*step(abs(x-.5),.43);
           col=lerp(col,glow*(.053+.039*frac(x*42)+.51*step(.218,y)),desk);
       }
       // Recessed ceiling slots and pendants hang in front of the shop fit-out.
       float run=frac(x*4);
       float bulb=.51+.115*hash(float2(floor(x*4),theme));
       float d=length(float2((run-.5)*.294,y-bulb));
       col*=1-.84*step(abs(run-.5),.009)*step(bulb,y);
       col+=glow*(.78*step(d,.024)+.24*exp(-d*22));
       col=lerp(col,glow*1.42,step(.12,x)*step(x,.88)*step(abs(y-.76),.008));
       col=lerp(col,.014,step(.86,y));
       float3 reflectance=float3(.09,.158,.203)*(.24+.67*y+.09*cos(25*x+4*y));
       return float4(lerp(col*.38+reflectance,col,_Dusk),1);
   }
   // One 24 by 16 bay sheet. Neighbouring bays share an office and blind settings.
   float4 frag(v2f_img v):SV_Target {
       if(_Store>.5)return displayWindow(v.uv);
       float2 t=v.uv*float2(24,16);
       float2 cell=floor(t),p=frac(t);
       float2 suite=float2(floor((cell.x+floor(hash(cell.yy)*3))/3),cell.y);
       float r=hash(suite+4.1),lamp=hash(suite+9.3),b=hash(cell+13);
       float y=p.y,x=p.x;
       float blind=step(1-.7*pow(r,3),y);
       float3 sky=lerp(float3(.045,.102,.15),float3(.225,.36,.44),y*.29+.54*b+.17*r);
       float3 shade=float3(.28,.363,.394)*(.72+.18*smoothstep(.1,.8,frac(y*37)));
       float3 day=lerp(sky,shade,blind*.67);
       float3 warm=lerp(float3(1,.57,.26),float3(.65,.79,1),step(.54,r));
       float powered=step(.64,lamp);
       float3 night=float3(.014,.03,.055)*(.6+b)+warm*powered*(.14+.28*y+.12*b);
       night*=1-.59*blind;
       float fixtures=step(abs(y-.745),.022)*step(abs(frac(x*2)-.5),.32);
       night+=powered*warm*fixtures*(1-blind)*.48;
       float sill=step(y,.204);
       float3 colour=lerp(day,night,_Dusk);
       colour=lerp(colour,lerp(float3(.027,.059,.082),float3(.005,.012,.024),_Dusk),sill);
       float mullion=min(x,1-x);
       float bar=max(step(mullion,.024),step(min(y,1-y),.016));
       return float4(lerp(colour,lerp(float3(.29,.347,.38),float3(.019,.026,.029),_Dusk),bar),1);
   }
   ENDCG
  }
 }
}
