using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public partial class Chengdu {
    static readonly Vector3 hallOrigin=XZ(-2080.72f,7084);
    static Vector3 Hall(float x,float h,float z)=>hallOrigin+P(x,h,z);
    static bool InHall(Vector3 p){
        var v=p-hallOrigin;
        return v.x>.06f&&v.x<169.36f&&Mathf.Abs(v.z)<28.58f+v.x*.153f;
    }
    static readonly string gilt="d9a25bmetal", enamel="116465pane", copper="be472a", frame="203848";
    const string glowLine="ffdfa1!",frost="d6f8ff!";
    Dictionary<string,Vector3[]> hallLetters;
    void Inscription(Batch b,string text,Vector3 at,float height,Vector3 across,string tint=glowLine){
        hallLetters??=Rows("HallType").ToDictionary(r=>r[0],r=>r[1].Split(';').Select(Point).ToArray());
        var t=hallLetters[text];
        Vector3 Map(Vector3 v)=>at+(across*v.x+Vector3.up*v.z)*height;
        for(int j=0;j<t.Length;j+=3){
            var z=Map(t[j+2]);
            b.Face(tint,Map(t[j]),Map(t[j+1]),z,z);
        }
    }
    void HallLayout(Vector3[] ring){
        foreach(int k in new[]{0,20}){
            var f=ring[k+1]-ring[k];
            Solid(ring[k]+f*.5f,.46f,f.magnitude+.4f,Yaw(f));
        }
        // Exhibition islands, accessible from all sides. The fenced track is
        // traversed only by the ride. Store this once, independent of mesh eviction.
        for(int i=0;i<150;i++){
            var a=TourPoint(i*TourLength/150);var z=TourPoint((i+1)*TourLength/150);
            lowFurniture.Add(new Hull((a+z)*.5f,Yaw(z-a),1.78f,(z-a).magnitude*.5f+.12f));
        }
        for(int i=0;i<6;i++)for(int k=-1;k<=1;k+=2)
            Solid(Hall(34+i*22,0,k*(26+i*2.85f)),13,5.5f);
    }
    void HallEnvelope(Batch b,Vector3[] a){
        var up=Vector3.up;
        for(int i=0;i<10;i++){
            int k=2*i;
            var l=a[k];var r=a[k+2];var x=a[k+1];var z=a[k+3];
            var dy=up*.042f;
            b.Face("596672showfloor",l+dy,r+dy,z+dy,x+dy);
            for(int j=0;j<3;j++){
                float t=j/3f;
                b.Strip("2e4050",Vector3.Lerp(l,r,t),Vector3.Lerp(x,z,t),.026f,.047f);
            }
            for(int j=0;j<48;j++){
                float t=j/48f;
                b.Strip("2e4050",Vector3.Lerp(l,x,t),Vector3.Lerp(r,z,t),.028f,.047f);
            }
            // A clear span of steel trusses with a clerestory and an insulated liner.
            for(int j=0;j<=14;j++){
                float t=j/14f;
                Vector3 Top(int m,float u)=>Vector3.Lerp(a[2*m],a[2*m+1],u)+up*(14.95f+5.8f*Mathf.Sin(m*.314159f)+1.85f*Mathf.Sin(u*Mathf.PI));
                var v=Top(i,t);var w=Top(i+1,t);
                if(j<14){
                    float q=(j+1)/14f;
                    b.Face(j==4||j==9?"7798a4":"324959",v,Top(i,q),Top(i+1,q),w);
                }
                if(j==0||j==14){
                    Vector3 p=j==0?l:x,d=j==0?r:z;
                    float floor=j==0&&(i==4||i==5)?4:0;
                    TwoFaces(b,"497285",p+up*floor,d+up*floor,w,v);
                    b.Box("203848",p+up*((v.y+floor)/2),P(.38f,v.y-floor,.37f));
                    for(int y=5;y<15;y+=3)Tube(b,"afbab8",p+up*y,d+up*y,.1f,5);
                }
                if(i==0||i==9){
                    var c=i==0?v:w;
                    if(j<14){
                        var d=Top(i==0?0:10,(j+1)/14f);
                        TwoFaces(b,"517587",Flat(c),Flat(d),d,c);
                        for(int y=1;y<15;y+=3)Tube(b,"223746",Flat(c)+up*y,Flat(d)+up*y,.115f,5);
                    }
                    Tube(b,"d9d6cb",Flat(c),c,.18f,6);
                }
                Tube(b,"c8d2d5",v-up*.16f,w-up*.16f,.118f,6);
                Tube(b,"92a8ae",v-up*2.15f,w-up*2.15f,.102f,6);
                for(int h=0;h<4;h++){
                    var o=Vector3.Lerp(v,w,h*.25f)-up*(h%2==0?.16f:2.15f);
                    var d=Vector3.Lerp(v,w,(h+1)*.25f)-up*(h%2==0?2.15f:.16f);
                    Tube(b,"aebec1",o,d,.072f,5);
                }
                if(i%2==0||j%2==0)continue;
                var light=(v+w)*.5f-up*2.33f;
                b.Box(frost,light,P(.41f,.16f,3.58f));
                b.Box("213039",light+up*.14f,P(.55f,.16f,3.81f));
            }
        }
        for(int k=-1;k<=1;k+=2){
            b.Box(frame,Hall(2,2.2f,k*5.4f),P(.76f,4.4f,.73f));
            b.Box(glowLine,Hall(1.6f,2.2f,k*5.4f),P(.06f,4.18f,.074f));
        }
        b.Box(enamel,Hall(2,4.92f,0),P(.8f,1.5f,11.57f));
        Inscription(b,"出口",Hall(2.42f,4.93f,0),.83f,Vector3.forward);
        b.Box(enamel,Hall(-6.3f,4.91f,0),P(.24f,1.17f,10));
        Inscription(b,"锦江漫游",Hall(-6.45f,4.91f,0),.83f,Vector3.back);
    }
    Transform hallScene;
    readonly List<Light> exhibitLights=new();
    void ExhibitionView(Vector3 eye){
        bool near=!park&&Mathf.Abs(eye.z-7084)<110&&eye.x> -2190&&eye.x< -1860;
        if(!near&&!hallScene)return;
        if(!hallScene){
            hallScene=Root("世纪城 5 号馆 · 锦江漫游",city);
            var b=new Batch();HallDisplays(b);TourRail(b);b.Bake(this,"Exhibition",hallScene);
            MakeTourCar();
            for(int i=0;i<8;i++)for(int k=-1;k<=1;k+=2){
                var go=Root("展陈照明",hallScene).gameObject;
                var lamp=go.AddComponent<Light>();lamp.type=LightType.Point;
                go.AddComponent<HDAdditionalLightData>();lamp.shadows=LightShadows.None;
                lamp.transform.position=Hall(12+i*20,7.8f,k*10);
                lamp.color=k<0?new Color(.78f,.88f,1):new Color(1,.81f,.55f);
                lamp.range=23;exhibitLights.Add(lamp);
            }
        }
        if(hallScene.gameObject.activeSelf!=near)hallScene.gameObject.SetActive(near);
        if(!near)return;
        foreach(var l in exhibitLights){
            bool visible=(l.transform.position-eye).sqrMagnitude<(quality<2?31*31:55*55);
            if(l.enabled!=visible)l.enabled=visible;
            float power=s.sky==3?42800:s.sky==1?129000:308000;
            if(visible&&l.intensity!=power)l.intensity=power;
        }
    }
}
