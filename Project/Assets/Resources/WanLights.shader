Shader "Chengdu/WanLights" {
 SubShader {
  Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   float _Dusk;
   float noise2(float2 p) {
       float3 q=frac(p.xyx*float3(.1031,.103,.0973));
       q+=dot(q,q.yzx+33.33);
       return frac((q.x+q.y)*q.z);
   }
   float rect(float2 p,float2 centre,float2 halfSize) {
       float2 d=abs(p-centre)-halfSize;
       return 1-smoothstep(-.003,.003,max(d.x,d.y));
   }
   // 8 x 8 UV cells. The last row contains lift doors, service screens and entrance glass.
   float4 frag(v2f_img v):SV_Target {
       float2 id=floor(v.uv*8);
       float2 uv=saturate((frac(v.uv*8)-.035)/.93);
       float x=uv.x,y=uv.y;
       float a=noise2(id+1),b=noise2(id+5.7),c=noise2(id-8.3);
       float2 edge=min(uv,1-uv);
       float boundary=min(edge.x,edge.y);
       if(id.y>6.5&&id.x<3){
           float louver=smoothstep(.12,1,frac(y*29));
           float bar=step(.46,abs(frac(x*4)-.5));
           float3 metal=lerp(float3(.018,.021,.027),float3(.165,.146,.12),louver);
           return float4(lerp(metal,.08,bar)*(.55+.45*step(.015,boundary))*lerp(1,.065,_Dusk),1);
       }
       bool lobby=id.y>6.5;
       bool lit=lobby||a>.64;
       float warmth=step(.21,b);
       float3 light=lerp(float3(.33,.405,.47),float3(1,.527,.21),warmth);
       float3 sky=float3(.11,.185,.237)*(.52+.64*c)*(.57+.66*y);
       float3 interior=lerp(float3(.043,.04,.037),float3(.112,.116,.114),a);
       float roof=.83-abs(x-.5)*.28;
       float silhouette=step(roof,y)+.8*rect(uv,float2(.24+.41*b,.16),float2(.24,.13));
       interior*=1-.55*saturate(silhouette);
       float3 room=lerp(interior+sky*.63,lit?light*(.23+.26*c)*(1-.77*saturate(silhouette)):sky*.043,_Dusk);
       // Curtain gathers follow the opening. A different draw length on either side.
       float drape=lobby?0:step(x,.024+.48*b*b+.012*sin(y*6+a*9))+step(1-x,.045+.43*c*c);
       float folds=.72+.17*cos(x*147+3*sin(x*29+2*b)+y*.78)+.1*sin(x*77);
       float3 fabric=lerp(float3(.42,.389,.315),float3(.195,.225,.24),a);
       room=lerp(room,folds*lerp(fabric,lit?light*.56:fabric*.037,_Dusk),saturate(drape));
       if(!lobby&&c<.23&&y>.44+.48*a)room*=.62+.24*frac(y*36);
       float lamp=rect(uv,float2(.36+.3*b,.74),float2(.074,.014));
       room+=light*lamp*(lit?_Dusk:0);
       float2 frame=min(frac(uv*float2(lobby?4:3,1)),1-frac(uv*float2(lobby?4:3,1)));
       float sash=min(frame.x*.34,abs(y-(lobby?.81:a<.36?.26:.78)));
       float mullion=1-smoothstep(.005,.012,min(sash,boundary*.51));
       room*=.66+.34*smoothstep(.0,.15,min(min(edge.x,edge.y*1.5),1-y));
       float3 ink=lerp(float3(.023,.029,.035),float3(.002,.003,.004),_Dusk);
       room=lerp(room,ink,mullion);
       return float4(room,1);
   }
   ENDCG
  }
 }
}
