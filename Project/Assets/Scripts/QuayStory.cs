using UnityEngine;

public partial class Chengdu {
    const int theatreStation=86;
    Vector3 stageMark;
    const string lanternPaper="d85826Cove";
    float storyTime=-1,storyLift;
    static readonly string[] fishTale={
        "天黑了，小鱼衔着一盏灯，游到五岔子桥下。",
        "水里也有一座桥。小鱼问，哪一座才通往家呀？",
        "岸边有人喊它的名字。它一甩尾巴，两座桥都亮了。"
    };
    const float taleBeat=5;
    bool AtTheatre()=>!park&&!footBelow&&foot.y<.18f&&stageMark!=Vector3.zero&&(foot-stageMark).sqrMagnitude<23;
    bool ReadTale(){
        if(!AtTheatre())return false;
        storyTime=storyTime<0?0:-1;
        if(storyTime==0){
            var to=Flat(NorthWalk(theatreStation)-stageMark);
            lookYaw=Yaw(stageMark-to-foot);
            lookPitch=eyes?-9:-3;
        }
        return true;
    }
    void StoryTick(float dt){
        if(storyTime>=0){
            storyTime+=dt;
            if(!AtTheatre()||storyTime>=fishTale.Length*taleBeat)storyTime=-1;
        }
        storyLift=Mathf.MoveTowards(storyLift,storyTime>=0?1:0,dt*2);
    }
    void TaleCaption(float w){
        int n=(int)(storyTime/taleBeat);
        float x=(w-560)/2;
        RectFill(x,568,560,88,Ink);
        TextAt(x+22,575,"渔火水岸    /    小鱼问路",15,Gold);
        TextAt(x+362,575,"E   收起",15,Mint,176,TextAnchor.MiddleRight);
        TextAt(x,607,fishTale[n],18,Color.white,560,TextAnchor.MiddleCenter);
        RectFill(x,654,560*storyTime/(taleBeat*fishTale.Length),2,Gold);
    }
    // A small open-air storytelling stage inspired by the local regeneration
    // brief. The fish and roof are original designs, not surveyed geometry.
    void QuayStage(Batch b){
        var f=QuayHeading(theatreStation);var land=Right(f);
        var center=NorthWalk(theatreStation)-land*12.5f;
        float yaw=Yaw(land);
        Vector3 V(float x,float y,float z)=>center+f*x+Vector3.up*y+land*z;
        if(b==null){
            stageMark=V(0,.04f,6.6f);
            Solid(center,12.4f,5.42f,yaw);
            for(int i=-1;i<=1;i++)RegisterLamp(V(i*4,3.7f,2.07f),5);
            return;
        }
        var trim=b.Trim(center);
        void Box(string c,float x,float y,float z,float w,float h,float d)=>b.Box(c,V(x,y,z),P(w,h,d),yaw);
        Box("636d71",0,.012f,5.9f,14.6f,.04f,13);
        for(int j=0;j<10;j++)Box("a2a4a3slate",0,.028f,3.1f+j*.93f,14.54f,.015f,.91f);
        Box("483c33",0,.29f,0,12.4f,.59f,5.42f);
        Box(bridgeAmber,0,.45f,2.714f,12.36f,.038f,.016f);
        Box("97623ewood",0,.61f,0,12.45f,.096f,5.49f);
        Box("473b36",0,2.72f,-2.28f,5.52f,4.16f,.25f);
        for(int j=-28;j<=28;j++)Box("865337wood",j*.19f,2.62f,-2.07f,.108f,4.02f,.19f);
        Box("253839",0,3,-1.937f,4.88f,1.36f,.16f);
        Inscription(trim,"渔火水岸",V(0,3,-1.84f),.84f,f,"f4cb80");
        for(int k=-1;k<=1;k+=2){
            for(int j=-1;j<=1;j+=2)Box(mullion,k*5.84f,2.83f,j*2.24f,.26f,4.54f,.22f);
            Box("483c33",0,4.73f,k*2.24f,12.53f,.25f,.23f);
            Box(bridgeAmber,0,4.59f,k*2.24f,11.58f,.04f,.11f);
            for(int j=0;j<=8;j++)Box("97623ewood",k*5.85f,2.7f,j*.29f-2,.11f,4.19f,.084f);
            Box("483c33",k*1.2f,1.06f,.52f,.14f,.85f,.88f);
            Box("875044",0,3+.66f*k,-1.84f,4.92f,.049f,.05f);
        }
        // Folded canopy with slightly raised corners.
        for(int i=-11;i<11;i++){
            Vector3 Roof(int j,int k)=>V(j*.62f,4.96f+.0049f*j*j+(k==0?1.23f:0),k*3.36f);
            for(int k=-1;k<=0;k++){
                var a=Roof(i,k);var d=Roof(i+1,k);var c=Roof(i+1,k+1);var e=Roof(i,k+1);
                b.Face("354044",a,d,c,e);b.Face("97623ewood",a,e,c,d);
                RailTube(trim,a,e,.047f,mullion);
            }
            for(int k=-1;k<=1;k++)RailTube(b,Roof(i,k),Roof(i+1,k),.10f,mullion);
        }
        Box("473b36",0,1.48f,.52f,3.21f,.15f,1.14f);
        Box("875044",0,1.24f,1.08f,2.69f,.33f,.078f);
        Box("253839",-.55f,1.61f,.6f,.49f,.115f,.34f);
        Box("e8d4a6",-.55f,1.61f,.61f,.46f,.078f,.351f);
        Box("d9d5c6",.76f,1.67f,.63f,.2f,.23f,.21f);
        // Spindle paper bodies with segmented bamboo ribs and forked tails.
        void Lantern(float x,float y,float size,int dir){
            Vector3 L(float u,float v,float z=0)=>V(x+dir*u*size,y+v*size,2.24f+size*z);
            RailTube(trim,L(0,0),V(x,4.61f,2.24f),.009f,mullion);
            Vector3 Belly(int a,int j){
                float t=Mathf.PI*a/10,angle=Mathf.PI*j/6;
                return L(.71f*Mathf.Cos(t),.36f*Mathf.Sin(t)*Mathf.Cos(angle),.29f*Mathf.Sin(t)*Mathf.Sin(angle));
            }
            for(int a=0;a<10;a++)for(int j=0;j<12;j++){
                int h=j-dir;
                trim.Face(j>=4&&j<=7?bridgeAmber:lanternPaper,Belly(a,j),Belly(a+1,j),Belly(a+1,h),Belly(a,h));
                if(a%2==0&&a>0)RailTube(trim,Belly(a,j),Belly(a,h),.009f,gilt);
            }
            for(int k=-1;k<=1;k+=2){
                var a=L(-.54f,0);var d=L(-1.13f,k*.39f);var c=L(-.96f,0);
                trim.Face(bridgeAmber,a,d,c,c);trim.Face(bridgeAmber,c,d,a,a);
                RailTube(trim,a,d,.019f,"c85429");
                RailTube(trim,L(.422f,.069f,k*.176f),L(.422f,.069f,k*.258f),.074f,"253839");
            }
        }
        for(int k=-1;k<=1;k+=2){
            Lantern(4.46f*k,3.76f,1.07f,-k);
            Lantern(3.04f*k,2.63f,.8f,-k);
            Lantern(4.73f*k,1.93f,.52f,-k);
        }
    }
}
