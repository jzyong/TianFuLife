Shader "Chengdu/SeaMural"
{
 SubShader {
  Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   float _Clock, _Mood;
   float hash(float2 p){return frac(52.982*frac(dot(p,float2(.06711,.00583))));}
   float noise(float x){
       float a=floor(x);
       return lerp(hash(float2(a,3)),hash(float2(a+1,3)),smoothstep(0.,1.,frac(x)));
   }
   float4 frag(v2f_img i):SV_Target {
       float2 p=float2(8*(i.uv.x-.5),i.uv.y);
       float x=p.x, y=p.y, t=_Clock;
       float dusk=saturate(1-abs(_Mood-1)),blue=saturate(_Mood-1);
       float3 air=lerp(lerp(float3(.03,.38,.48),float3(.67,.15,.105),dusk),float3(.009,.038,.15),blue);
       float3 horizon=lerp(lerp(float3(1,.89,.58),float3(1,.57,.22),dusk),float3(.092,.4,.59),blue);
       float3 light=lerp(float3(1,.88,.61),float3(.82,1,1),blue);
       float3 color=lerp(horizon,air,smoothstep(.25,.98,y));
       float2 sun=p-float2(.73+sin(.075*t)*.28,.636+.019*sin(t*.13));
       color+=.25*light*exp(-5*length(sun));
       float cloud=.055*sin(x*2+t*.17)+.028*sin(x*5-t*.15)+.68;
       color+=light*.15*exp(-abs(y-cloud)*30)*noise(2*x+t*.08);
       color=lerp(color,light,1-smoothstep(.174,.182,length(sun)));
       float2 cell=floor(p*41);
       color+=blue*step(.978,hash(cell))*(1-smoothstep(.025,.16,length(frac(p*41)-.5)))*(.6+.32*sin(t+cell.x));
       // Successive ridges at two speeds, then wave fronts with gold crests.
       for(int k=0;k<3;k++){
           float u=x*1.36+k*4.4+t*.011*(k+1);
           float ridge=.363+.34*noise(u)+.083*noise(4*u)+.033*noise(15*u)-k*.066;
           ridge-=.19*exp(-1.65*abs(sun.x));
           float3 rock=lerp(air,float3(.009,.076,.13),.36+.27*k);
           rock+=light*(.14-.056*k);
           color=lerp(color,rock,1-smoothstep(ridge-.006,ridge+.006,y));
       }
       for(int j=0;j<5;j++){
           float a=x*(3.5+.57*j)+j*12.723+((j&1)==0?1:-1)*t*.63;
           float water=.358-j*.078+.037*sin(a)+.027*cos(a*1.74+.42*t);
           float3 sea=lerp(float3(.009,.34,.4),float3(.003,.045,.102),.19*j+.20*blue);
           float shine=exp(-2.7*abs(sun.x+.25*sin(y*116+t*1.3)));
           sea+=light*shine*(.23+.15*sin(y*250+t*3));
           sea+=light*.39*exp(-abs(y-water)*115);
           color=lerp(color,sea,1-smoothstep(water-.003,water+.005,y));
       }
       // Small flock crosses the physical LED wall in a looping formation.
       for(int b=0;b<7;b++){
           float2 q=p-float2(frac(t*.043+.5-.016*b)*8.3-4.15,.75+.074*sin(b*4.11)+.049*cos(t*.72+b));
           float u=abs(q.x)*16;
           float wing=abs(q.y-u*(.044+.029*sin(t*5+b)-.035*u));
           color=lerp(color,light,(1-smoothstep(.003,.014,wing))*(1-smoothstep(.66,1.,u)));
       }
       return float4(color,1);
   }
   ENDCG
  }
 }
}
