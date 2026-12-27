using UnityEngine;

public partial class Chengdu {
    // This four-arm junction has a separate cycle from the T junction west
    // of the station. North/south vehicle green wraps through t=0.
    float LegClock(bool north)=>Mathf.Repeat(s.clock+(north?13:-17),65);
    int LegPhase(bool north){
        float t=LegClock(north);
        float green=north?25:28;
        return t<green?2:t<green+3?1:0;
    }
    int WalkSeconds(int crossing){
        // Walk across an east/west arm parallel to north/south traffic.
        float t=LegClock(crossing<2);
        float green=crossing<2?22:25;
        return t<green?Mathf.CeilToInt(green-t):-Mathf.CeilToInt(65-t);
    }
    readonly GameObject[] walkLeds=new GameObject[16];
    readonly Vector3[] pedBases=new Vector3[8];
    int previousWalk=-1;
    void RefreshLeds(){
        int green=(WalkSeconds(0)>0?1:0)+(WalkSeconds(2)>0?2:0);
        if(previousWalk==green)return;
        previousWalk=green;
        for(int i=0;i<8;i++){
            bool go=(green&(i<4?1:2))!=0;
            walkLeds[i*2].SetActive(!go);
            walkLeds[i*2+1].SetActive(go);
        }
    }
    void CrossingGuide(){
        if((foot-Interchange).sqrMagnitude>42*42)return;
        for(int i=0;i<4;i++){
            Vector3 a=mouths[2*i].At(2.9f,0),b=mouths[2*i+1].At(2.9f,0);
            Vector3 axis=(b-a).normalized;
            float along=Vector3.Dot(foot-a,axis),width=Vector3.Distance(a,b);
            if(Mathf.Abs(Vector3.Dot(foot-a,Right(axis)))>2.55f||along< -3.9f||along>width+3.9f)continue;
            int secs=WalkSeconds(i);
            RectFill(24,150,310,39,Ink);
            string light=secs>0?"行人绿灯":"行人红灯";
            TextAt(41,154,light+"    "+Mathf.Abs(secs)+" s    /    "+(i<2?"定安路":"锦翰路"),16,secs>0?Mint:new Color(1,.58f,.48f));
            break;
        }
    }
    void PedLight(Batch b,Transform t,int i,Lip l,Vector3 opposite){
        var p=l.At(5.23f,1.44f);
        pedBases[i]=p;
        var f=(opposite-p).normalized;var r=Right(f);
        float yaw=Yaw(f);
        Vector3 V(float x,float h,float z=0)=>p+r*x+Vector3.up*h+f*z;
        void Box(string c,float x,float h,float z,float w,float d,float depth)=>b.Box(c,V(x,h,z),P(w,d,depth),yaw);
        Box("414a50",0,1.8f,0,.11f,3.38f,.11f);
        Box("747b79",0,.21f,0,.3f,.22f,.3f);
        Solid(p,.22f,.22f,yaw);
        Box("1b2328",0,2.95f,.07f,.44f,.96f,.23f);
        Box("374047",0,3.462f,.147f,.49f,.056f,.425f);
        Box("374047",0,2.95f,.155f,.47f,.022f,.41f);
        for(int flag=0;flag<2;flag++){
            bool go=flag==1;
            float y=go?2.71f:3.18f;
            Box("101721",0,y,.191f,.387f,.414f,.024f);
            var icon=new Batch();
            string id=go?"22ff83!":"ff2821!";
            Vector3 Dot(float x,float h)=>V(x,y+h,.209f);
            // A posed walking figure and a standing figure, with separate
            // silhouettes to keep the signal legible without using colour.
            void Line(float x,float h,float x1,float h1,float w){
                var u=Dot(x,h);var v=Dot(x1,h1);var n=Vector3.Cross(f,v-u).normalized*(w*.5f);
                icon.Face(id,u-n,v-n,v+n,u+n);
            }
            icon.Box(id,Dot(go?.039f:0,.138f),P(.058f,.054f,.009f),yaw);
            Line(0,-.03f,go?.023f:0,.094f,.059f);
            foreach(int k in new[]{-1,1}){
                float arm=go?.112f:.067f,leg=go?.11f:.031f;
                Line(.008f,.079f,k*.068f,.046f,.028f);
                Line(k*.068f,.046f,k*arm,go?.013f:-.042f,.027f);
                Line(k*.013f,-.019f,k*leg,-.152f,.035f);
                Line(k*leg,-.15f,k*leg+.031f,-.15f,.027f);
            }
            walkLeds[i*2+flag]=icon.Bake(this,"人行信号 "+i,t);
        }
    }
    void Median(Batch b,int i){
        // The median varies in width because the two mapped lines diverge.
        var l=mouths[2*i];var m=mouths[2*i+1];
        float w=approaches[i].width;
        int segments=i<2?8:28;
        for(int k=0;k<segments;k++){
            float d=-1.1f-k*2.2f;
            Vector3 A(float x)=>l.At(x,-w-.12f);
            Vector3 B(float x)=>m.At(x,-w-.12f);
            var a=A(d);var z=B(d);var c=A(d-2.2f);var e=B(d-2.2f);
            float span=Vector3.Dot(a-z,l.n);
            if(span<.52f)break;
            Vector3 up=Vector3.up;
            Top(b,"433c33",a+up*.139f,z+up*.139f,e+up*.139f,c+up*.139f);
            void Edge(Vector3 p,Vector3 q){
                b.Box("bbc0b8",(p+q)*.5f+up*.078f,P(.16f,.16f,(q-p).magnitude),Yaw(q-p));
            }
            Edge(a,c);Edge(z,e);
            if(k==0)Edge(a,z);
            if(k==segments-1)Edge(c,e);
            var centre=(a+c+e+z)*.25f;
            if(span>.78f)Hedge(b,b.Trim(centre),centre+up*.109f,(c+e-a-z).normalized,2.25f,span*.435f,k==0?.27f:.4f+.05f*Mathf.Cos(k));
            paving.Add(new Hull(centre,Yaw(c+e-a-z),span*.5f,1.1f));
        }
    }
}
