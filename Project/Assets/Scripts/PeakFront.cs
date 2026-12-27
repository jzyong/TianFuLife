using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    // Shared corner samples keep the moving slab edge and its glazing joined
    // through changes of direction. The ground-floor footprint stays fixed.
    struct Rim {
        public Vector3 foot,outer,normal;
        public float phase,depth;
        public Vector3 Lip(float y,float wave){
            return foot+outer*(depth*(1+.14f*wave))+Vector3.up*y;
        }
    }
    readonly List<Vector3> residenceCenters=new();
    static int RiverLobby(Vector3[] ring){
        float best=-1;
        int door=-1;
        for(int i=0;i<ring.Length;i++){
            var v=ring[(i+1)%ring.Length]-ring[i];
            var n=-Right(v);
            float score=v.magnitude*Mathf.Max(.1f,n.x*.96f+n.z*.28f);
            if(v.magnitude>=7&&score>best){door=i;best=score;}
        }
        return door;
    }
    IEnumerable<int> PeakFront(Batch b,Vector3[] ring,Vector3[] offsets,Vector3 core,int floors,float step,int door){
        var up=Vector3.up;
        int seed=Mathf.Abs(Mathf.RoundToInt(core.z*17+core.x*97));
        var rim=new List<Rim>();
        float roof=floors*step;
        // Break long bays into short chords. A gently curved outer ledge
        // spans the straight glazing behind a panoramic balcony.
        for(int i=0;i<ring.Length;i++){
            int k=(i+1)%ring.Length;
            var a=ring[i];var z=ring[k];var f=(z-a).normalized;
            var n=-Right(f);
            float width=(z-a).magnitude;
            bool river=n.x>.13f||n.z>.59f;
            int bays=Mathf.Max(1,Mathf.RoundToInt(width/(river?3.84f:4.23f)));
            for(int j=0;j<bays;j++){
                float t=(float)j/bays;
                var p=Vector3.Lerp(a,z,t);
                var norm=j==0?offsets[i]:n;
                float distance=Mathf.Min(width,(a-ring[(i+ring.Length-1)%ring.Length]).magnitude);
                float forward=Mathf.Clamp01((norm.x*.85f+norm.z*.34f+.13f)*1.34f);
                float depth=.38f+forward*.59f+(river?.55f:.095f)*Mathf.Sin(Mathf.PI*t);
                if(j==0)depth=Mathf.Min(distance*.47f,depth);
                rim.Add(new Rim{foot=p,outer=norm,normal=norm.normalized,phase=p.z*.107f+p.x*.079f,depth=depth});
            }
        }
        for(int i=0;i<rim.Count;i++){
            if(i%7==0)yield return 0;
            var a=rim[i];var z=rim[(i+1)%rim.Count];
            var dir=z.foot-a.foot;float width=dir.magnitude;var f=dir.normalized;
            var n=-Right(f);var mid=(a.foot+z.foot)*.5f;
            var near=b.Trim(mid);
            float yaw=Yaw(f);
            var gl=a.foot+up*step;var gr=z.foot+up*step;
            bool front=n.x>-.16f||n.z>.36f;
            bool panel=width<1.37f||(!front&&width<2.62f);
            if(panel){
                b.Face("9c9d97",gl,gr,z.foot+up*roof,a.foot+up*roof);
            }
            float w1=a.phase,w2=z.phase;
            var nl=Vector3.Lerp(n,a.normal,.48f).normalized;
            var nr=Vector3.Lerp(n,z.normal,.48f).normalized;
            for(int j=1;j<=floors;j++){
                float y=step*j;
                float phase=j*.3927f+(seed%13)*.48f;
                float left=Mathf.Sin(phase+w1),right=Mathf.Sin(phase+w2);
                bool crown=j==floors;
                float la=crown?.72f:.485f+left*.287f,lb=crown?.72f:.485f+right*.287f;
                var l=a.Lip(y,left);var r=z.Lip(y,right);
                var lt=l+up*la;var rt=r+up*lb;
                var x=a.foot+up*y;var v=z.foot+up*y;
                // Solid soffit, white edge, returning upper face. Thin glass
                // handrail sits above this shaped parapet, not over the windows.
                b.Face("777771",x,v,r,l);
                b.Curtain("e4e1d8",l,r,rt,lt,0,1,0,1,nl,nr);
                b.Face("999f9e",lt,rt,v+up*lb,x+up*la);
                if(!panel&&!crown){
                    int key=(int)((uint)(seed+197*i+4787*j+167*i*j)*2654435761u>>16)%56;
                    b.Pane(mid+up*(y+step*.5f),dir*.5f,step,key);
                }
                if(front||crown){
                    var upperL=l+up*(crown?1.57f:1.405f);
                    var upperR=r+up*(crown?1.57f:1.405f);
                    b.Curtain(crown?"426072pane":"527684",lt,rt,upperR,upperL,0,1,0,1,nl,nr);
                    b.Face("293743",upperL,upperR,upperR+.055f*up,upperL+.055f*up);
                    if(j<25){
                        var d=f*.036f;
                        near.Face("354044",lt+n*.023f,lt+n*.023f+d,upperL+n*.023f+d,upperL+n*.023f);
                    }
                }
            }
            if(i%3==0)near.Box("4b555a",mid+up*(roof+.46f)-n*.83f,P(.7f,.95f,.69f),yaw);
        }
        for(int i=0;i<ring.Length;i++){
            int k=(i+1)%ring.Length;
            var a=ring[i];var z=ring[k];var f=(z-a).normalized;
            var n=-Right(f);var mid=(a+z)*.5f;
            var near=b.Trim(mid);float width=(z-a).magnitude;
            float yaw=Yaw(f);
            Vector3 Pnt(float u,float y,float v)=>mid+u*f+up*y+v*n;
            void Block(Batch layer,string mat,float u,float y,float v,float w,float h,float d)=>
                layer.Box(mat,Pnt(u,y,v),P(d,h,w),yaw);
            float run=Mathf.Min(4.9f,width*.59f);
            var l=a+up*.043f;var r=z+up*.043f;
            b.Face("a2a4a3slate",r,l,l+offsets[i]*run,r+offsets[k]*run);
            int bays=Mathf.Max(1,Mathf.RoundToInt(width/3.66f));
            for(int j=0;j<bays;j++){
                float w=width/bays,u=w*(j+.5f)-width*.5f;
                b.Pane(Pnt(u,1.56f,0),f*(w*.5f),3.12f,59+(i+j)%5);
                Block(b,"aea697",u-w*.5f,1.55f,.05f,.25f,3.1f,.32f);
                Block(near,"4b555a",u,2.66f,.09f,w,.082f,.14f);
                Block(near,"746457",u-w*.5f,.28f,.05f,.29f,.56f,.35f);
            }
            if(i!=door){
                if(width>4.6f){
                    Block(b,"746457",0,.29f,.56f,width-.65f,.55f,.85f);
                    Hedge(b,near,mid+n*.57f+up*.33f,f,width-.75f,.4f,.69f);
                }
                continue;
            }
            int number=1;
            foreach(var higher in residenceCenters)if(higher.z>core.z)number++;
            Inscription(near,number+"号楼",Pnt(1.34f,1.93f,.17f),.32f,f,"e9d8ac");
            Block(b,"333c41",0,2.91f,2.35f,6.84f,.32f,4.75f);
            Block(near,"97623ewood",0,2.72f,2.35f,6.69f,.078f,4.66f);
            Block(b,bridgeAmber,0,2.91f,4.74f,6.54f,.028f,.03f);
            for(int j=-1;j<=1;j+=2){
                Block(near,gilt,j*.133f,1.25f,.122f,.046f,.78f,.07f);
                Block(near,shade,j*2.4f,1.72f,.19f,.09f,1.34f,.14f);
                for(int u=0;u<9;u++)
                    Block(near,"87583fwood",j*(2.92f+.13f*u),1.45f,.28f,.069f,2.91f,.36f);
                for(int u=1;u<=4;u++)Block(near,room,j*1.93f,2.66f,u,.118f,.045f,.118f);
            }
        }
    }
}
