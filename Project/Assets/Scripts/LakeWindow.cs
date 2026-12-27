using UnityEngine;

public partial class Chengdu {
    // Wet side of the curtain wall. The waterline lies above the reading
    // floor, with a recess for planting between the glazing and the bank.
    void LakeWindow(Batch b,Batch trim){
        float yaw=Yaw(BookAxis);
        void Box(string m,float x,float y,float z,float w,float h,float l)=>
            b.Box(m,BookPoint(x,y,z),P(w,h,l),yaw);
        Box("315953deep",-1.38f,-.53f,4.47f,.24f,1.105f,31.08f);
        Box("315953deep",-.64f,-.965f,4.47f,1.47f,.102f,31.08f);
        for(int k=0;k<300;k++){
            float size=.055f+.098f*Mathf.Abs(Mathf.Sin(k*28.52f));
            var pebble=BookPoint(-.77f+.45f*Mathf.Sin(k*8.21f),-.92f,-9.9f+k*.098f);
            var crown=pebble+Vector3.up*(.25f*size);
            for(int j=0;j<7;j++){
                Vector3 Edge(int n)=>XZ(Mathf.Sin(n*2*Mathf.PI/7),Mathf.Cos(n*2*Mathf.PI/7))*(size*.61f);
                var l=Edge(j);var r=Edge(j+1);
                string pebbleTone=k%2==0?"6d806e":"9f9479";
                trim.Face(pebbleTone,pebble+l,pebble+r,crown+r*.54f,crown+l*.54f);
                trim.Face(pebbleTone,crown+l*.54f,crown+r*.54f,crown,crown);
            }
        }
        Box("427981",-.72f,.007f,4.47f,1.715f,.021f,31.08f);
        b.Face("447e84shopglass",BookPoint(.089f,-.928f,20),BookPoint(.089f,-.928f,-11.04f),
            BookPoint(.089f,.026f,-11.04f),BookPoint(.089f,.026f,20));
        Box("37423f",.19f,-.86f,4.48f,.123f,.142f,31.04f);
        Box("a88d64metal",.19f,.016f,4.48f,.108f,.041f,31.04f);
        for(int i=0;i<=12;i++){
            float z=Mathf.Lerp(-20,20,i/12f),h=Eave(.12f,z)-.18f;
            float low=z< -11?0:-.96f;
            Box("393f40",.108f,(h+low)*.5f,z,.172f,h-low,.077f);
            if(i==12)continue;
            float end=z+40/12f;
            for(int k=0;k<4;k++){
                float a=Mathf.Lerp(z,end,k*.25f),e=Mathf.Lerp(z,end,(k+1)*.25f);
                b.Face("b1cad5shopglass",BookPoint(.12f,0,a),BookPoint(.12f,0,e),Sheet(.12f,e,-.22f),Sheet(.12f,a,-.22f));
            }
            for(float y=3.04f;y<Mathf.Min(h,Eave(.12f,end)-.25f);y+=3.2f)
                Box("536163",.11f,y,(z+end)*.5f,.12f,.046f,end-z);
        }
        for(int i=0;i<99;i++){
            var p=BookPoint(-.84f+.27f*Mathf.Cos(i*27.1f),-.919f,-9.8f+i*.29f);
            // Broad submerged leaves. Avoid the projecting seed heads used
            // on land, which would appear to float on the inside of the glass.
            for(int j=0;j<9;j++){
                float angle=j*2.39996f+i*1.713f;
                var heading=XZ(Mathf.Cos(angle),Mathf.Sin(angle));
                var cross=Right(heading);
                float h=.23f+.177f*(1+Mathf.Sin(angle*11.79f))+.16f*Mathf.Cos(i*.74f);
                Vector3 Leaf(float u)=>p+Vector3.up*(h*u)+heading*(.031f+.123f*u*u)+
                    cross*(.047f*Mathf.Sin(u*5+i)*u)+BookAxis*(.073f*u*u);
                float Width(float u)=>.004f*(1-u)+.024f*Mathf.Sin(u*Mathf.PI);
                for(int k=0;k<5;k++){
                    float a=k*.2f,v=a+.2f;
                    var l=Leaf(a);var r=Leaf(v);
                    var d=cross*Width(a);var e=cross*Width(v);
                    string m=j%3==0?"558066":j%3==1?"3c6d5a":"698858";
                    trim.Face(m,l-d,l+d,r+e,r-e);
                    trim.Face(m,l+d,l-d,r-e,r+e);
                }
            }
        }
        // The roof is double-curved. Each blade follows its own cross section.
        var dz=BookAxis*.016f;
        for(int i=0;i<708;i++){
            float z=-19.94f+39.88f*i/707;
            for(int k=0;k<4;k++){
                var l=Sheet(k*3,z,-.26f);
                var r=Sheet(k*3+3,z,-.26f);
                var dy=Vector3.down*.113f;
                trim.Face("94613f",r-dz,r-dz+dy,l-dz+dy,l-dz);
                trim.Face("835336",l+dz,l+dz+dy,r+dz+dy,r+dz);
                trim.Face("c0976e",r-dz+dy,r+dz+dy,l+dz+dy,l-dz+dy);
            }
        }
        for(int i=0;i<28;i++){
            float z=-19+i*1.39f;
            for(int k=0;k<3;k++){
                float x=2.8f+3.72f*k;
                var p=Sheet(x,z,-.391f);
                trim.Box("473c31",p,P(.164f,.047f,.136f),yaw);
                trim.Box("ffe4ae!",p-Vector3.up*.026f,P(.099f,.011f,.095f),yaw);
            }
        }
    }
    // One shared shoal mesh, animated only when the player is close to the lake window.
    Mesh shoal;
    GameObject fishObject;
    Vector3[] fishVerts;
    const int FishCount=14,Rings=10,Fins=8;
    void LakeLife(Vector3 eye){
        bool near=!park&&Flat(eye-BookOrigin).sqrMagnitude<32*32;
        if(fishObject&&fishObject.activeSelf!=near)fishObject.SetActive(near);
        if(!near)return;
        if(palette.TryGetValue("315953deep",out var caustic))
            caustic.SetTextureOffset("_BaseColorMap",new Vector2(s.clock*.021f,Mathf.Sin(s.clock*.38f)*.074f));
        if(shoal==null){
            fishObject=Root("湖窗 / 鱼群",city).gameObject;
            fishObject.transform.SetPositionAndRotation(BookOrigin,Q(Yaw(BookAxis)));
            fishObject.layer=DetailLayer;
            var mr=fishObject.AddComponent<MeshRenderer>();mr.sharedMaterial=Mat("ce8852");
            mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            shoal=new Mesh{name="Shallows"};shoal.MarkDynamic();
            fishObject.AddComponent<MeshFilter>().sharedMesh=shoal;
            fishVerts=new Vector3[FishCount*Rings*Fins];
            var triangles=new int[6*FishCount*(Rings-1)*Fins];
            int n=0;
            for(int i=0;i<FishCount*Rings;i++){
                if(i%Rings==Rings-1)continue;
                for(int j=0;j<Fins;j++){
                    int p=i*Fins+j,q=i*Fins+(j+1)%Fins;
                    triangles[n++]=p;triangles[n++]=p+Fins;triangles[n++]=q;
                    triangles[n++]=q;triangles[n++]=p+Fins;triangles[n++]=q+Fins;
                }
            }
            shoal.vertices=fishVerts;shoal.triangles=triangles;
        }
        for(int i=0;i<FishCount;i++){
            float t=s.clock*(.33f+.03f*(i%4))+i*2.4f;
            float length=.186f+.024f*(i%5);
            var center=P(-.62f+.313f*Mathf.Sin(t),-.385f+.152f*Mathf.Cos(t*1.67f+i),-4.7f+i*1.15f+1.96f*Mathf.Cos(t));
            var forward=XZ(.313f*Mathf.Cos(t),-1.96f*Mathf.Sin(t)).normalized;
            var side=Right(forward);
            for(int k=0;k<Rings;k++){
                float u=k/(Rings-1f),r=k==9?.13f:k==8?.072f:.168f*Mathf.Sin(Mathf.PI*k/7.5f);
                var mid=center+length*(forward*(.43f-u)+side*(.145f*u*u*Mathf.Sin(12*s.clock+i-5*u)));
                for(int j=0;j<Fins;j++){
                    float a=j*Mathf.PI/4;
                    fishVerts[(i*Rings+k)*Fins+j]=mid+length*r*(side*(Mathf.Cos(a)*(k>7?.047f:.58f))+Vector3.up*Mathf.Sin(a));
                }
            }
        }
        shoal.vertices=fishVerts;shoal.RecalculateNormals();shoal.RecalculateBounds();
    }
}
