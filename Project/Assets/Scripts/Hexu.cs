using UnityEngine;
public partial class Chengdu {
    // Components are generated together in Tools/hexu.py, in local metres.
    // One anchor tile owns the ten silhouettes and all their collision volumes.
    string[][] hexu;
    void HexuBlock(Batch b){
        foreach(var row in hexu){
            var site=Point(row[2]);int floors=int.Parse(row[1]);
            float w=Parse(row[3]),d=Parse(row[4]),angle=Parse(row[5]),h=floors*3.15f;
            bool core=w==10;
            if(b==null){
                Solid(site,w+1.48f,d+1.48f,angle);
                continue;
            }
            void Box(string id,float y,float sx,float sy,float sz)=>
                b.Box(id,site+Vector3.up*y,P(sx,sy,sz),angle);
            Box("6b7074",h*.5f,w,h,d);
            if(core){
                Box("c8c6bc",h+1.55f,w*.79f,3.1f,d*.79f);
                Box("46525a",h+3.08f,w*.88f,.27f,d*.88f);
                continue;
            }
            Box("d9d8cf",h+.34f,w+1.83f,.73f,d+1.83f);
            Box("48535c",h+.81f,w+.8f,.21f,d+.8f);
            if(floors!=25)Box("6b7074",h+1.66f,w*.3f,1.7f,d*.42f);
            for(int j=0;j<floors;j++){
                Box("c8c6bc",j*3.15f+.14f,w+1.48f,.28f,d+1.48f);
                Box(j==0?"243542pane":j%5==0?"415663pane":"546876pane",j*3.15f+1.73f,w+.18f,2.94f,d+.18f);
                Box("354951pane",j*3.15f+.78f,w+1.35f,.93f,d+1.35f);
            }
            for(int k=0;k<4;k++){
                if(k==2&&floors==25)continue;
                var q=Q(angle+90*k);
                float span=k%2==0?w:d;
                int bays=Mathf.RoundToInt(span/1.66f);
                var edge=site+q*P(0,h*.5f,(k%2==0?d:w)*.5f+.21f);
                for(int j=0;j<=bays;j++){
                    float width=j==0||j==bays?.39f:j%4==0?.19f:.081f;
                    b.Box(j%4==0?"c8c6bc":"343e43",edge+q*Vector3.right*(span*((float)j/bays-.5f)),
                          P(width,h,.29f),angle+k*90);
                }
            }
        }
        ParkSpine(b);
        // Perimeter garden, facing the existing northbound approach. Leave breaks
        // for pedestrians. Do not place any additional building on the open court.
        for(int i=0;i<32;i++){
            if(i==8||i==9||i==22||i==23)continue;
            var p=XZ(109+i*7.45f,433-i*.137f);
            Tree(b,p,1.17f+.19f*Mathf.Cos(i));
            if(b!=null)Hedge(b,b.Trim(p),p-Vector3.forward*1.2f,Vector3.right,7.42f,.81f,.89f);
        }
    }

    // The court is an artistic interpretation. No fences through the public road,
    // no raised crossings. Each group has a path to the central promenade.
    void ParkSpine(Batch b){
        var path=new[]{XZ(138,566),XZ(139,530),XZ(157,491),XZ(180,477),XZ(223,471),XZ(260,469),XZ(297,467),XZ(330,465)};
        void Walk(Vector3 a,Vector3 z,float w,float y){
            var f=(z-a).normalized;
            b?.Strip("9a9d97",a-f*.65f,z+f*.65f,w,y);
            for(int k=-1;k<=1;k+=2){
                var edge=Right(f)*k*(w*.5f-.13f);
                b?.Strip("93836d",a+edge,z+edge,.16f,y+.005f);
            }
        }
        for(int j=1;j<path.Length;j++){
            var a=path[j-1];var z=path[j];var f=(z-a).normalized;
            Walk(a,z,4.35f,.064f);
            for(int side=-1;side<=1;side+=2){
                for(float t=5;t<Vector3.Distance(a,z)-3;t+=6.2f){
                    if(t>12&&t<24)continue;
                    var p=a+f*t+Right(f)*side*(5.45f+1.28f*Mathf.Sin(t+j));
                    if((p-XZ(205,495)).sqrMagnitude<25)continue;
                    Tree(b,p,.76f+.26f*Mathf.Sin(t+side));
                    if(b!=null)Hedge(b,b.Trim(p),p-Right(f)*side*1.41f,f,4.98f,.64f,.67f);
                }
            }
        }
        if(b==null)return;
        for(int i=0;i<hexu.Length;i++){
            var row=hexu[i];
            if(row[1]=="25"&&row[3]!="10")continue;
            var p=Point(row[0]);float best=float.MaxValue;var target=p;
            for(int j=1;j<path.Length;j++){
                var a=path[j-1];var f=path[j]-a;
                var q=a+f*Mathf.Clamp01(Vector3.Dot(p-a,f)/f.sqrMagnitude);
                if((q-p).sqrMagnitude<best){target=q;best=(q-p).sqrMagnitude;}
            }
            Walk(p,target,2.7f,.049f);
        }
        Walk(XZ(169,421),XZ(172,482),3.09f,.051f);
        Walk(XZ(283,420),XZ(286,468),3.09f,.051f);
    }
}
