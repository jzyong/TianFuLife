using UnityEngine;
using System.Linq;

public partial class Chengdu {
    // Keep recesses and angled wings of traced buildings. The walls also form their collision edges.
    void MappedShell(Batch b,Vector3[] ring,string[] row){
        var orient=row[4]=="1"?-1:1;
        float area=0;
        for(int i=1;i<ring.Length;i++)area+=ring[i-1].x*ring[i].z-ring[i].x*ring[i-1].z;
        int levels=int.TryParse(row[2],out int floors)?Mathf.Clamp(floors,1,95):
            Mathf.Clamp(Mathf.RoundToInt(Mathf.Sqrt(Mathf.Abs(area)*.5f)*.29f),2,22);
        float h=levels*3.24f;
        if(b==null){
            var ext=new Bounds(ring[0],Vector3.zero);
            foreach(var corner in ring)ext.Encapsulate(corner);
            RecordBlock(ext.center,ext.size.x*.8f,ext.size.z*.8f,h,0);
        }
        var up=Vector3.up;
        bool home=riverHomes.Contains(ring[0]);
        bool glazed=!home&&ring[0].z>4900&&levels>8;
        string skin=home?(levels>20?"d7c6ab":"c5b6a0"):glazed?"8a9ca6":levels<=4?"d1ba98":"c4b9a9";
        if(b!=null){
            var triangles=row[5].Split(',').Select(int.Parse).ToArray();
            for(int i=0;i<triangles.Length;i+=3){
                var c=ring[triangles[i+2]]+up*h;
                b.Face("79828a",ring[triangles[i]]+up*h,ring[triangles[i+1]]+up*h,c,c);
            }
        }
        for(int i=1;i<ring.Length;i++){
            var a=ring[orient>0?i-1:i];var z=ring[orient>0?i:i-1];
            var tangent=(z-a).normalized;float length=(z-a).magnitude;
            if(length<.01f)continue;
            if(b==null){Solid((a+z)*.5f,.48f,length+.24f,Yaw(tangent));continue;}
            var n=-Right(tangent);var mid=(a+z)*.5f;
            b.Face(skin,a,z,z+up*h,a+up*h);
            void Band(string colour,float y,float depth,float height,float span,float slide=0){
                var p=mid+up*y+n*depth+tangent*slide;
                var l=tangent*span*.5f;var v=up*(height*.5f);
                b.Face(colour,p-l-v,p+l-v,p+l+v,p-l+v);
            }
            if(home&&levels>3&&length>6){
                Band("837268",h*.5f,.117f,h,1.22f,length*.34f);
                Band("6b615b",h*.5f,.117f,h,.78f,-length*.34f);
                b.Box("e1dac9",mid+up*(h+.24f),P(.83f,.52f,length+.46f),Yaw(tangent));
                for(int j=1;j<levels;j++){
                    float y=j*3.24f+1.58f;
                    Band(j%4==0?"567080":"33414a",y,.14f,2.47f,length*.35f);
                    b.Box("d8d1c2",mid+up*(y-1.25f)+n*.19f,P(.46f,.22f,length*.38f),Yaw(tangent));
                }
            }
            Band("93836d",h-.24f,.065f,.41f,length);
            if(length<1.75f)continue;
            Band("253d47",1.5f,.033f,2.53f,length-.58f);
            for(int j=1;j<levels;j++){
                float y=j*3.24f+1.55f;
                Band(glazed?"567080":(j+i)%5==0?"46616f":"33414a",y,.054f,glazed?2.94f:1.71f,length-.63f);
            }
            int bays=Mathf.Max(1,Mathf.RoundToInt(length/3.28f));
            if(home||(mid-XZ(-1592,7384)).sqrMagnitude<465*465){
                for(int k=0;k<bays;k++)for(int j=1;j<levels;j++){
                    int seed=Mathf.Abs((int)(mid.x*29+mid.z*13)+k*19+j*73+k*j*7);
                    if(seed%13<5)Band(seed%4==0?office:seed%3==0?shade:room,3.24f*j+1.56f,.063f,
                                       1.51f,length/bays*.62f,length*((k+.5f)/bays-.5f));
                }
            }
            for(int k=1;k<bays;k++)Band(skin,h*.5f,.084f,h,glazed?.14f:.54f,length*((float)k/bays-.5f));
            b.Box("9a9d97",mid+up*3.03f+n*.11f,P(.35f,.21f,length),Yaw(tangent));
        }
    }

    void CourtyardPaths(Batch b){
        // Separate paths to the tower lobbies. Do not pave over the open B1 ramp.
        for(int side=-1;side<=1;side+=2){
            float z=side*20;
            b.Strip("9a9d97",XZ(-73,z),XZ(72,z),3.15f,.056f);
            for(int j=0;j<32;j++){
                var p=XZ(-70+j*4.4f,z-2.38f*side);
                b.Box("48535c",p+Vector3.up*.31f,P(.117f,.62f,.12f));
                b.Box("ffedbc!",p+Vector3.up*.587f,P(.122f,.09f,.127f));
                Solid(p,.14f,.14f);
            }
            for(int j=0;j<(side==1?3:4);j++){
                var site=XZ(side==1?-47+j*51:-60+j*49,side==1?41+j*9:-54-j*5);
                var porch=site-Q(6*side)*Vector3.forward*(side*9.36f);
                var path=XZ(porch.x,z);
                if(path.x>72)b.Strip("9a9d97",XZ(72,z),path,3.15f,.056f);
                b.Strip("9a9d97",path,porch,4.1f,.057f);
                for(int k=-1;k<=1;k+=2){
                    var post=porch+Q(6*side)*P(k*2.6f,0,-side*2.54f);
                    b.Box("857362",post+Vector3.up*1.63f,P(.34f,3.26f,.35f),6*side);
                    Solid(post,.34f,.35f,6*side);
                    b.Box("ffedbc!",post+Vector3.up*2.84f,P(.37f,.061f,.37f),6*side);
                    for(float at=4;at<Vector3.Distance(path,porch)-4;at+=6.4f){
                        var p=path+P(k*4.2f,0,at*side);
                        if((p-XZ(-8,-29)).sqrMagnitude>12*12)Tree(b,p,.83f+.16f*Mathf.Cos(at));
                    }
                }
                b.Box("695845",porch+Q(6*side)*P(0,3.31f,-1.27f*side),P(6.4f,.29f,4.3f),6*side);
            }
        }
        for(int side=-1;side<=1;side+=2)b.Strip("9a9d97",XZ(-87,side*7),XZ(-87,side*20),2.6f,.065f);
        b.Strip("9a9d97",XZ(38,-20),XZ(38,20),3.17f,.054f);
    }
}
