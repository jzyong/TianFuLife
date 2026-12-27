using UnityEngine;

public partial class Chengdu {
    // The last three traffic slots share five lightweight, separately sized
    // vehicles. Only the selected model is active on any given trip.
    static readonly string[] serviceNames={"普通车","警车","救护车","消防车","货车","公交车"};
    static float HalfLength(int kind)=>kind switch {2=>2.86f,3=>3.68f,4=>3.37f,5=>4.74f,_=>2.24f};
    static float HalfWidth(int kind)=>kind switch {2=>1.10f,3 or 4 or 5=>1.23f,_=>.96f};
    static Hull TrafficHull(Agent a,Vector3 p,float yaw)=>new Hull(p,yaw,HalfWidth(a.kind),HalfLength(a.kind));
    void MakeFleet(Agent a){
        a.fleet=new GameObject[6];
        for(int kind=1;kind<6;kind++){
            var b=new Batch();bool police=kind==1,fire=kind==3,bus=kind==5,truck=kind==4;
            float w=HalfWidth(kind)-.06f,l=HalfLength(kind)-.08f;
            void Box(string id,float x,float y,float z,float width,float h,float depth)=>b.Box(id,P(x,y,z),P(width,h,depth));
            string paint=fire?"c82c21":truck?"3270aa":"e5e9e6";
            string stripe=police?"225c9e":fire?"f9ce43":bus?"118679":"d53a32";
            if(police){
                Saloon(a.t,Vector3.zero,0,"e5e9e6");
                a.fleet[kind]=a.t.GetChild(0).gameObject;
                for(int m=-1;m<=1;m+=2)Box(stripe,m*.912f,.782f,.02f,.025f,.234f,1.93f);
            }else{
                Box("262b30",0,.55f,0,w*1.88f,.42f,l*2);
                Box(paint,0,1,0,w*2,.65f,l*2);
                Box("253847",0,1.87f,l-1,w*1.96f,1.16f,2);
                Box(paint,0,2.53f,l-1,w*2,.17f,2);
                if(bus||kind==2){
                    Box(paint,0,1.87f,-1,w*2,1.24f,2*l-2);
                    Box(paint,0,2.62f,0,w*2,.29f,2*l);
                    Box("718491",0,2.83f,-1,1.55f,.15f,2);
                    Box("243645",0,1.96f,-l,w*1.56f,.77f,.034f);
                    if(bus)Box("e6ad53!",0,2.37f,l,.93f,.09f,.033f);
                }else{
                    Box(fire?paint:"bec4c3",0,2.03f,-1.089f,w*2,1.71f,2*l-2.23f);
                    if(fire){
                        for(int k=-1;k<=1;k+=2)Box("aab0b2",.47f*k,2.96f,-.21f,.09f,.123f,l*1.74f);
                        for(int i=-8;i<=8;i++)Box("aab0b2",0,2.95f,i*.36f-.21f,.96f,.069f,.07f);
                    }
                }
                for(int side=-1;side<=1;side+=2){
                    Box("232932",side*(w+.05f),1.99f,l-.34f,.21f,.05f,.07f);
                    Box("343d44",side*(w+.157f),1.86f,l-.34f,.11f,.31f,.11f);
                    Box(paint,side*(w-.036f),1.94f,l-1.73f,.076f,1.19f,.093f);
                    Box("313c43",side*.47f,1.394f,l+.01f,.74f,.025f,.045f);
                    Box("f1b537!",side*(w-.054f),.93f,l,.062f,.148f,.04f);
                    Box(paint,side*(w-.08f),1.87f,l-.03f,.11f,1.2f,.11f);
                    Box("fff4c7!",side*(w-.23f),.93f,l,.32f,.148f,.04f);
                    Box("c53229",side*(w-.23f),.91f,-l,.28f,.16f,.05f);
                    Box(stripe,side*w,1.23f,0,.028f,.207f,2*l);
                    int windows=bus?6:fire?3:truck?8:2;
                    float step=(2*l-2.15f)/windows;
                    for(int k=0;k<windows;k++)
                        Box(truck?"91999e":fire?"9dabab":"243645",side*w,1.92f,-l+step*(k+.5f),.036f,truck?1.52f:.79f,truck?.067f:step-.086f);
                    if(bus)Box("118679",side*w,.93f,0,.023f,.4f,2*l);
                    if(kind==2){
                        Box(stripe,side*(w+.03f),2.02f,-.93f,.02f,.57f,.146f);
                        Box(stripe,side*(w+.03f),2.02f,-.93f,.02f,.146f,.57f);
                    }
                    foreach(int axle in new[]{-1,1}){
                        var axlePt=P(side*w,.452f,axle*l*.67f);
                        for(int j=0;j<6;j++){
                            var angle=j*Mathf.PI/3;
                            b.Box("37424b",axlePt+P(side*.036f,.134f*Mathf.Cos(angle),.134f*Mathf.Sin(angle)),P(.025f,.041f,.041f));
                        }
                        for(int j=0;j<16;j++){
                            Vector3 Spoke(int n)=>P(0,Mathf.Sin(n*Mathf.PI/8),side*Mathf.Cos(n*Mathf.PI/8));
                            var r=Spoke(j);var t=Spoke(j+1);var hub=axlePt+XZ(side*.032f,0);
                            var u=hub+r*.446f;var v=hub+t*.446f;
                            b.Face("191f25",v,u,hub+r*.232f,hub+t*.232f);
                            b.Face("aab0b2",hub+t*.232f,hub+r*.232f,hub,hub);
                            b.Face("191f25",u,v,v-XZ(side*.29f,0),u-XZ(side*.29f,0));
                        }
                    }
                }
                Box("222a31",0,1.02f,l,1.07f,.39f,.058f);
                for(int j=0;j<4;j++)Box("909ea4",0,.876f+j*.092f,l+.032f,.966f,.023f,.017f);
                Box("545e66",0,.637f,l,w*1.94f,.134f,.092f);
                Box("23599c",0,.641f,l+.05f,.45f,.14f,.02f);
                Box("303943",0,.562f,-l,w*1.94f,.137f,.093f);
                Box("23599c",0,.69f,-l,.45f,.14f,.06f);
                if(bus||kind==2){
                    Box(stripe,0,1.25f,-l,2*w,.18f,.067f);
                    Box(stripe,0,1.25f,l,2*w,.081f,.067f);
                }
            }
            if(kind<=3)for(int side=-1;side<=1;side+=2)
                Box(side>0?"ca2828!":"2173c9!",.295f*side,police?1.58f:kind==2?2.85f:2.7f,police?0:l-.47f,.58f,.126f,.26f);
            var model=b.Bake(this,serviceNames[kind],police?a.fleet[1].transform:a.t);
            if(!police)a.fleet[kind]=model;
            a.fleet[kind].SetActive(false);
        }
    }
    static void SetFleet(Agent a,int kind){
        if(a.kind==kind)return;
        if(a.kind>0)a.fleet[a.kind].SetActive(false);
        a.kind=kind;a.fleet[kind].SetActive(true);
    }
}
