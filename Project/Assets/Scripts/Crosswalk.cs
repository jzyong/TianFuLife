using UnityEngine;

public partial class Chengdu {
    // Raised corner aprons at Wan'an. Axes point into the intersection, so
    // positive normal always means out of the carriageway on either sidewalk.
    readonly struct Lip {
        public readonly Vector3 p,f,n;
        public Lip(Vector3 p,Vector3 f,Vector3 n){this.p=p;this.f=f;this.n=n;}
        public Vector3 At(float d,float width)=>p+f*d+n*width;
        public float Along(Vector3 v)=>Vector3.Dot(v-p,f);
        public float Across(Vector3 v)=>Vector3.Dot(v-p,n);
    }
    readonly Lip[] mouths=new Lip[8];
    static float CrossXZ(Vector3 a,Vector3 b)=>a.x*b.z-a.z*b.x;
    static Vector3 Meeting(Lip a,Lip b,float width){
        var v=a.p+a.n*width;
        return v+a.f*(CrossXZ(b.p+b.n*width-v,b.f)/CrossXZ(a.f,b.f));
    }
    void MapMouths(){
        for(int i=0;i<4;i++){
            var a=approaches[i];var other=approaches[i^1];
            var n=Right(a.f);var m=Right(other.f);
            // The east sign mast uses the original unshifted survey line.
            var near=a.line+n*(a.width*.5f+(i==1?.66f:0));
            var far=other.line+m*(other.width*.5f+((i^1)==1?.66f:0));
            far+=other.f*(Vector3.Dot(near-far,a.f)/Vector3.Dot(other.f,a.f));
            mouths[2*i]=new Lip(near,a.f,n);
            mouths[2*i+1]=new Lip(far,-other.f,m);
        }
    }
    bool InApron(Vector3 p){
        if((p-Interchange).sqrMagnitude>41*41)return false;
        foreach(var l in mouths)
            if(l.Along(p)>-4&&l.Along(p)<16&&l.Across(p)>-.28f&&l.Across(p)<4.7f)return true;
        return false;
    }
    // The ramp drops 9 cm across 1.72 m. Flared sides join the level footway.
    static float Ramp(float d,float x){
        float dip=Mathf.Clamp01((d-.26f)/.91f)*Mathf.Clamp01((5.55f-d)/.91f);
        return .134f-.094f*dip*Mathf.Clamp01(1-x/1.72f);
    }
    float ApronHeight(Vector3 p){
        if((p-Interchange).sqrMagnitude>41*41)return 0;
        foreach(var l in mouths){
            float d=l.Along(p),x=l.Across(p);
            if(d>=-5.16f&&d<=5.55f&&x>=0&&x<=3.12f)return Ramp(d,x);
        }
        return 0;
    }
    // Each section is ordered from kerb to planting edge. Wind both the
    // inward and outward ribbons towards the sky, including the flared sides.
    static void Top(Batch b,string c,Vector3 a,Vector3 z,Vector3 d,Vector3 e){
        if(CrossXZ(z-a,d-a)<0)b.Face(c,a,z,d,e);else b.Face(c,a,e,d,z);
    }
    void Corner(Batch b,Lip a,Lip z){
        const float cutoff=5.55f;
        var trim=b.Trim(a.p);
        Vector3 Bend(float t,float x){
            var u=a.At(cutoff,x);var v=z.At(cutoff,x);
            var ctrl=Meeting(a,z,x);
            // As the pavement turns, the inside edge has the smaller radius.
            float x1=Mathf.Max(.06f,Vector3.Dot(ctrl-u,a.f));
            float x2=Mathf.Max(.06f,Vector3.Dot(ctrl-v,z.f));
            var c1=u+a.f*(x1*.62f);var c2=v+z.f*(x2*.62f);
            float s=1-t;
            return s*s*s*u+3*s*s*t*c1+3*t*t*s*c2+t*t*t*v;
        }
        const int spans=16;
        for(int i=0;i<spans;i++){
            float t=i/(float)spans,u=(i+1)/(float)spans;
            Vector3 V(float k,float w,float y)=>Bend(k,w)+Vector3.up*y;
            void Band(string c,float left,float right,float y)=>Top(b,c,V(t,left,y),V(u,left,y),V(u,right,y),V(t,right,y));
            // Close the crescent between the two rectangular road strips.
            var h=Interchange+Vector3.up*.032f;
            var p=V(t,0,.032f);var q=V(u,0,.032f);
            b.Face("414650",h,q,p,p);
            b.Face("747b79",p,q,V(u,0,.141f),V(t,0,.141f));
            Band("bbc0b8",0,.206f,.141f);
            Band("a2a4a3slate",.206f,3.12f,.134f);
            Band("c6a66c",.69f,1.02f,.139f);
            for(int k=0;k<4;k++)Band("e4c58b",.721f+k*.08f,.755f+k*.08f,.146f);
            trim.Strip("747b79",Bend(t,0),Bend(t,.21f),.017f,.145f);
            if(i%2==0)trim.Strip("747b79",Bend(t,1.02f),Bend(t,3.12f),.018f,.137f);
            var c=Bend(t,1.61f);var end=Bend(u,1.61f);
            paving.Add(new Hull((c+end)*.5f,Yaw(end-c),1.59f,(end-c).magnitude*.57f+.06f));
        }
    }
    static readonly float[] rampCuts={-5.16f,-3.5f,-2,-.5f,.26f,1.17f,2.9f,4.64f,5.55f};
    void Landing(Batch b,Lip l){
        var trim=b.Trim(l.p);
        Vector3 V(float d,float x,float y=0)=>l.At(d,x)+Vector3.up*(Ramp(d,x)+y);
        for(int i=1;i<rampCuts.Length;i++){
            float d=rampCuts[i-1],e=rampCuts[i];
            void Band(Batch dest,string c,float x,float w,float y=0)=>Top(dest,c,V(d,x,y),V(e,x,y),V(e,w,y),V(d,w,y));
            Band(b,"bbc0b8",0,.206f,.002f);
            Band(b,"a2a4a3slate",.206f,1.72f);
            Band(b,"a2a4a3slate",1.72f,3.12f);
            var p=l.At(d,0);var q=l.At(e,0);
            var v=V(d,0);var w=V(e,0);
            if(Vector3.Dot(l.n,Right(l.f))>0)b.Face("747b79",p,q,w,v);
            else b.Face("747b79",q,p,v,w);
            trim.Strip("747b79",V(d,1.72f),V(d,3.12f),.017f,.003f);
            Band(b,"c6a66c",.69f,1.02f,.004f);
            if(d>=1.17f&&e<=4.64f)continue;
            for(int k=0;k<4;k++)Band(trim,"e4c58b",.721f+k*.08f,.755f+k*.08f,.009f);
        }
        // Studs warn of a crossing, longitudinal ribs resume beyond the flare.
        for(int j=0;j<37;j++)for(int k=0;k<4;k++)
            trim.Box("e4c58b",V(1.23f+j*.093f,.735f+k*.08f,.009f),P(.037f,.013f,.037f),Yaw(l.f));
        var drain=l.At(-2.1f,-.43f);
        trim.Box("293038",drain+Vector3.up*.035f,P(.377f,.019f,.823f),Yaw(l.f));
        for(int n=-5;n<=5;n++)trim.Box("747b79",drain+l.f*(n*.071f)+Vector3.up*.049f,P(.334f,.012f,.026f),Yaw(l.f));
    }
    void CrossingDeck(Batch b,Transform t){
        CornerGardens();
        int[] adjacent={2,3,1,0};
        var hub=Interchange+Vector3.up*.032f;
        for(int i=0;i<4;i++){
            var a=mouths[2*i];var z=mouths[2*i+1];
            Corner(b,a,mouths[2*adjacent[i]+1]);
            Landing(b,a);Landing(b,z);
            Vector3 L(Lip l,float d)=>l.At(d,0)+Vector3.up*.032f;
            var edgeA=L(a,5.55f);var edgeB=L(z,5.55f);
            b.Face("414650",hub,edgeA,edgeB,edgeB);
            Top(b,"414650",edgeA,edgeB,L(z,-.75f),L(a,-.75f));
            var start=a.At(2.9f,0);var end=z.At(2.9f,0);
            int count=Mathf.RoundToInt(Vector3.Distance(start,end));
            for(int k=0;k<count;k++){
                float u=(k+.5f)/count;
                b.RoadPaint("eeeee5",Vector3.Lerp(a.At(1,0),z.At(1,0),u),
                    Vector3.Lerp(a.At(4.8f,0),z.At(4.8f,0),u),.46f,.058f);
            }
            // Light the approaches from the two existing pole positions.
            var lamp=approaches[i].line+a.n*(approaches[i].width*.5f+1.134f);
            var head=lamp-a.n*3.95f+Vector3.up*7.43f+a.f*1.12f;
            b.Box("414a50",lamp+Vector3.up*6.58f,P(.154f,1.72f,.154f),Yaw(a.f));
            b.Box("414a50",head+a.n*1.97f-a.f*.56f,P(4.26f,.115f,.115f),Yaw(a.f)+15.83f);
            b.Box("374047",head,P(1.31f,.146f,.47f),Yaw(a.f));
            b.Box("f6efce!",head-Vector3.up*.083f,P(1.19f,.034f,.34f),Yaw(a.f));
            RegisterLamp(head-Vector3.up*.18f,0);
            Median(b,i);
            PedLight(b,t,i*2,a,end);PedLight(b,t,i*2+1,z,start);
        }
    }
}
