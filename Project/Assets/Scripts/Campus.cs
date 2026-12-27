using System.Linq;
using UnityEngine;

public partial class Chengdu {
    // The parcel is mapped. Wing positions, levels, colours and the field are inferred.
    // Instantiate the parcel once in the streaming tile containing its centre.
    string[][] school;
    void SchoolBlock(Batch b){
        var ring=school[0][1].Split(';').Select(Point).ToArray();
        for(int j=1;j<ring.Length;j++){
            var a=ring[j-1];var d=ring[j]-a;var f=d.normalized;
            var p=a+d*.5f;float yaw=Yaw(f);
            if(b==null){Solid(p,.35f,d.magnitude+.12f,yaw);continue;}
            b.Box("b8afa1",p+Vector3.up*.32f,P(.31f,.64f,d.magnitude),yaw);
            b.Box("48535c",p+Vector3.up*1.57f,P(.09f,.08f,d.magnitude),yaw);
            for(float s=0;s<d.magnitude;s+=.44f){
                bool pier=s%4.4f<.44f;
                b.Box(pier?"b8afa1":"48535c",a+f*s+Vector3.up*1.06f,pier?P(.35f,1.42f,.36f):P(.049f,1,.049f),yaw);
            }
        }
        int gross=0;
        for(int i=1;i<school.Length;i++){
            var row=school[i];var p=Point(row[1]);int w=int.Parse(row[2]),d=int.Parse(row[3]),floors=int.Parse(row[4]);
            gross+=w*d*floors;
            if(b==null){Solid(p,w+.94f,d+1.3f);continue;}
            bool hall=i==5,books=i==4;float pitch=hall?5.1f:3.9f;
            float h=floors*pitch;
            void Block(string id,float x,float y,float z,float width,float height,float depth)=>b.Box(id,p+P(x,y,z),P(width,height,depth));
            Block("d2c6ae",0,h*.5f,0,w,h,d);
            Block("9a9d97",0,h+.21f,0,w+.68f,.42f,d+.84f);
            Block("53616a",0,h+.45f,0,w-1,.12f,d-1);
            Block("cab99d",w*.29f,h+1,0,6,1.9f,5);
            Block("e3dfd3",w*.29f,h+2,0,6.34f,.18f,5.36f);
            for(int j=0;j<(hall?6:3);j++){
                float x=-w*.38f+j*2.55f;
                Block("8f9698",x,h+.85f,-2,1.8f,1,1.4f);
                Block("45515b",x,h+1.36f,-2,1.42f,.05f,.95f);
            }
            if(books||hall){
                for(int j=0;j<6;j++){
                    Block("567080",-4+j*2,h+.65f,1,1.89f,.38f,5);
                    Block("e8dfce",-4.96f+j*2,h+.76f,1,.11f,.25f,5.3f);
                }
            }
            for(int side=-1;side<=1;side+=2){
                int bays=Mathf.RoundToInt(w/4f);float step=(w-2f)/bays;
                float z=side*d*.5f;
                Block("b56443",side*(w/2f-.94f),h*.5f,0,2,h+.6f,d+.51f);
                for(int j=0;j<floors;j++){
                    float y=pitch*(j+.5f);
                    Block("e8dfce",0,y+pitch*.46f,z,w+.56f,.34f,1.81f);
                    for(int k=0;k<bays;k++){
                        float x=step*(k+.5f-bays*.5f);
                        string pane=books||hall?"567080":(j*7+k)%5==0?"756c5e":"33414a";
                        Block(pane,x,y,z+side*.06f,step-.41f,pitch-.94f,.12f);
                        Block("d8d9d5",x,y,z+side*.15f,.062f,pitch-.94f,.08f);
                        Block("45515b",x,y+.61f,z+side*.16f,step-.41f,.082f,.06f);
                        Block(books?"ab6949":"eee4d6",x-step*.5f,y,z+side*.28f,.22f,pitch,.61f);
                        if(hall)Block("b56443",x+.58f,y,z+side*.33f,.14f,pitch,.68f);
                        if(!books&&!hall){
                            Block("e1dacb",x,y-.91f,z+side*.62f,step,.15f,.09f);
                            Block((j+k)%3==0?"d58d58":"467775",x,y-1.37f,z+side*.51f,step-.25f,.73f,.14f);
                        }
                    }
                }
            }
        }
        if(b==null)Debug.Log("AUDIT campus "+(gross==21112&&ring.Length==9)+" gross "+gross);
        for(int side=-1;side<=1;side+=2){
            var path=XZ(-313+side*3.4f,25);
            for(int j=0;j<12;j++)Tree(b,path+Vector3.forward*j*7.1f,.68f+.08f*Mathf.Sin(j));
        }
        for(int i=0;i<15;i++)Tree(b,XZ(-374+i*7.1f,136),.64f+.13f*Mathf.Cos(i));
        if(b==null)return;
        // Walkway aprons and paving between the wings.
        for(int j=0;j<3;j++){
            var p=XZ(-273,29+j*29);
            b.Strip("9a9d97",p-XZ(30,0),p+XZ(30,0),5,.023f);
            for(int k=0;k<7;k++){
                var planter=p+XZ(-27+k*9,-2.42f);
                b.Box("9a9d97",planter+Vector3.up*.26f,P(4.2f,.52f,.79f));
                b.Box("446937",planter+Vector3.up*.62f,P(4.1f,.46f,.74f));
            }
        }
        b.Strip("9a9d97",XZ(-313,19),XZ(-313,117),5.1f,.019f);
        for(int j=0;j<3;j++)b.Strip("9a9d97",XZ(-313,28+29*j),XZ(-239,28+29*j),4.2f,.0195f);
        var field=XZ(-346,71);
        b.Strip("41745f",field-Vector3.forward*18,field+Vector3.forward*18,40,.024f);
        for(int side=-1;side<=1;side+=2){
            var end=field+Vector3.forward*(18*side)+Vector3.up*.024f;
            for(int j=0;j<36;j++){
                float a=j*Mathf.PI/36;
                var d1=XZ(Mathf.Cos(a),side*Mathf.Sin(a));
                var d2=XZ(Mathf.Cos(a+Mathf.PI/36),side*Mathf.Sin(a+Mathf.PI/36));
                var u=end+d1*20;var v=end+d2*20;
                if(side<0)b.Face("41745f",end,u,v,end);else b.Face("41745f",end,v,u,end);
                b.Strip("ad5a49",end+d1*22.7f,end+d2*22.7f,5.4f,.001f);
                for(float r=20;r<25.5f;r+=1.35f)b.Strip("eee6d6",end+d1*r,end+d2*r,.09f,.006f);
            }
            b.Strip("ad5a49",field+XZ(22.7f*side,-18),field+XZ(22.7f*side,18),5.4f,.025f);
            for(float r=20;r<25.5f;r+=1.35f)b.Strip("eee6d6",field+XZ(r*side,-18),field+XZ(r*side,18),.09f,.03f);
            b.Strip("eee6d6",field+XZ(15*side,-28),field+XZ(15*side,28),.13f,.035f);
            b.Strip("eee6d6",field+XZ(-15,28*side),field+XZ(15,28*side),.13f,.035f);
        }
        for(int j=0;j<48;j++){
            float a=j*Mathf.PI/24;
            b.Strip("eee6d6",field+Q(a*Mathf.Rad2Deg)*Vector3.forward*5,
                field+Q((j+1)*7.5f)*Vector3.forward*5,.12f,.036f);
        }
        for(int side=-1;side<=1;side+=2){
            var end=field+XZ(0,side*28);
            var box=end-XZ(0,side*7);
            b.Strip("eee6d6",box-XZ(8,0),box+XZ(8,0),.13f,.035f);
            for(int k=-1;k<=1;k+=2){
                b.Strip("eee6d6",end+XZ(8*k,0),box+XZ(8*k,0),.13f,.035f);
                b.Box("eee6d6",end+P(2.65f*k,1.06f,0),P(.11f,2.12f,.11f));
            }
            b.Box("eee6d6",end+Vector3.up*2.12f,P(5.4f,.11f,.11f));
        }
        b.Strip("eee6d6",field-XZ(15,0),field+XZ(15,0),.13f,.035f);
    }
}
