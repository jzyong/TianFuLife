Shader "Chengdu/JiaoziSilk" {
 SubShader {
  Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   float _Phase;
   float4 _Visitors;
   float lineAt(float x,float halfWidth) {
       return 1-smoothstep(halfWidth*.47,halfWidth,abs(x));
   }
   float4 frag(v2f_img f) : SV_Target {
       float row=floor(f.uv.y*4);
       float u=(row+(f.uv.x-.004)/.992)*.25,v=frac(f.uv.y*4);
       float a=6.28318531*u;
       bool night=_Phase>=0;
       // Upper quarter of the shared sheet wraps the enamel under the deck.
       if(v>.765625) {
           float h=saturate(4.5*(v-.773));
           float3 coral=lerp(float3(.43,.048,.019),float3(.97,.24,.068),h);
           if(!night)return float4(coral,1);
           float pulse=.5+.5*cos(a*4-_Phase*1.3);
           float blend=smoothstep(.4,.95,.5+.5*sin(a*2-_Phase*.67));
           float3 band=lerp(float3(.95,.101,.017),float3(.51,.034,.225),blend);
           float dots=pow(saturate(cos(a*256)),4)*lineAt(h-.68,.19);
           return float4(band*(.27+.39*pulse+.25*h)+float3(.43,.32,.17)*dots,1);
       }
       // Each bay covers one bridge panel. Coins, square holes and flowing
       // threads are original patterns in metres around the 47.5 m centreline.
       float y=(v-.375)*4;
       float2 tile=float2(u*256,v*5.3333333);
       tile.x+=.5*fmod(floor(tile.y),2.);
       float2 joints=abs(frac(tile+.5)-.5);
       float joint=min(smoothstep(0,.046,joints.x),smoothstep(0,.058,joints.y));
       float stone=frac(52.982*frac(dot(floor(tile),float2(.06711,.00583))));
       float fleck=frac(52.982*frac(dot(floor(tile*float2(53,33)),float2(.06711,.00583))));
       float3 floorColor=float3(.48,.427,.321)*(.8+.12*stone+.14*fleck)*(.58+.42*joint);
       if(!night)return float4(floorColor,1);
       float q=frac(u*32+.5)-.5;
       float2 p=float2(q*9.3266,y);
       float r=length(p);
       float visitor=0;
       [unroll] for(int i=0;i<4;i++){
           float d=abs(frac(u-_Visitors[i]+.5)-.5)*298.45;
           if(_Visitors[i]>=0)visitor=max(visitor,1-smoothstep(1,6,d));
       }
       float pulse=.5+.5*sin(3*a-_Phase*1.24);
       float spin=atan2(p.y,p.x+1e-6);
       float petals=r-.73-.079*cos(spin*8+_Phase*.69);
       float gold=lineAt(r-.94,.096)+.65*lineAt(r-1.11,.055)+
           lineAt(max(abs(p.x),abs(p.y))-.29,.089)*1.25;
       gold+=.53*lineAt(petals,.081)+lineAt(r-.55,.066);
       float stream=0;
       [unroll] for(int j=0;j<3;j++){
           float bend=y-.45*sin(32*a+.35*j)-.17*sin(64*a+_Phase+j*.39)-.11*(j-1);
           stream+=lineAt(bend,.065)*(.78-.14*j);
       }
       stream*=smoothstep(1.05,1.45,r);
       float bead=lineAt(r-1.27,.07)*pow(saturate(cos(spin*16+_Phase)),3);
       float sparks=lineAt(abs(y)-1.32,.052)*pow(saturate(cos(a*128-_Phase*3)),2);
       float3 light=lerp(float3(.86,.25,.045),float3(1,.58,.22),visitor);
       float3 result=floorColor*float3(.062,.079,.115)+light*(gold+bead)*(.23+.25*pulse+.28*visitor);
       result+=light*visitor*(.018*exp(-r*r*.43)+lineAt(r-frac(_Phase*.48)*1.65,.064)*.33);
       result+=float3(.23,.49,.74)*(stream+sparks)*(.33+.48*visitor);
       result*=.82+.13*joint+.10*fleck;
       return float4(result,1);
   }
   ENDCG
  }
 }
}
