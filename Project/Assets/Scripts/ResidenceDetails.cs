using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    sealed class HomeTower {
        public readonly Vector3 site;
        public readonly string label;
        public readonly float yaw,roof;
        public readonly int floors;
        public readonly Quaternion q;
        public readonly Hull[] seats=new Hull[2];
        public readonly Transform[,] doors=new Transform[2,2];
        public HomeTower(Vector3 site,string label,float yaw,int floors){
            this.site=site;this.label=label;this.yaw=yaw;this.floors=floors;roof=3.25f*floors+.76f;q=Q(yaw);
        }
        public Vector3 World(float x,float y,float z)=>site+q*P(x,y,z);
        public Vector3 Local(Vector3 p)=>Quaternion.Inverse(q)*(p-site);
        public void Doors(int level,float t){
            for(int i=0;i<2;i++)doors[level,i].position=World((2*i-1)*(.555f+1.13f*t),level*roof,2.81f);
        }
    }
    readonly List<HomeTower> homes=new(7);
    const string brassTrim="b39059metal",warmWall="dbc9ad",greenStone="1d4640",darkEdge="30393b";
    void Domestic(Batch b,Vector3 root,float yaw,float w,int v,int floor){
        var q=Q(yaw);
        void Item(string c,float x,float y,float z,float a,float h,float d)=>
            b.Box(c,root+q*P(x,y,z),P(a,h,d),yaw);
        int k=(v+floor)%2==0?1:-1;
        if(v%4==2||v==7){
            for(int i=0;i<6;i++)
                Item(i%2==0?"d1c8b7":"b7b1a8",k*(w*.47f-i*.126f),1.37f,.166f,.126f,2.45f,i%2==0?.1f:.04f);
        }
        if(v%4==1){
            Item("b9b6aa",k*(w*.5f-.42f),.54f,.46f,.78f,.72f,.53f);
            for(int j=0;j<5;j++)Item("555252",k*(w*.5f-.42f),.37f+.085f*j,.74f,.63f,.024f,.018f);
        }
        if(v%3!=1&&v!=2)return;
        var basePos=root+q*P(-k*w*.24f,.17f,.72f);
        Item(v<4?"865337wood":"b7b1a8",-k*w*.24f,.38f,.72f,1.08f,.42f,.43f);
        for(int j=0;j<6;j++){
            var p=basePos+q*P(.16f*j-.4f,.62f+.116f*Mathf.Cos(j+v),0);
            b.Spray(j%2==0?"89a267spray":"63855aspray",p,q*Vector3.right*.313f,
                q*P(0,.36f,.13f*(j%2==0?-1:1)),q*Vector3.forward);
        }
    }
    void BuildLandings(Batch b,HomeTower h,float width,Transform parent){
        var details=b.Trim(h.site);
        var right=h.q*Vector3.right;
        var forward=h.q*Vector3.forward;
        void Box(string id,float x,float y,float z,float w,float tall,float deep)=>
            b.Box(id,h.World(x,y,z),P(w,tall,deep),h.yaw);
        void Fine(string id,float x,float y,float z,float w,float tall,float deep)=>
            details.Box(id,h.World(x,y,z),P(w,tall,deep),h.yaw);
        void Wall(float x,float z,float w,float d)=>Solid(h.World(x,0,z),w,d,h.yaw);
        // Retain the driving footprint but open the pedestrian recess.
        float half=width*.5f+1.04f;
        walkOnly.Add(new Hull(h.site,h.yaw,half,9.54f));
        Wall(0,-3.31f,half*2,12.46f);
        for(int side=-1;side<=1;side+=2){
            Wall(side*(half+3.35f)*.5f,3.31f,half-3.35f,12.46f);
            Wall(side*2.47f,8.89f,2.06f,.24f);
            Wall(side*3.11f,5.97f,.7f,4.92f);
            Box("905f40wood",3.59f*side,1.77f,5.79f,.32f,3.52f,6.8f);
            Box("28373a",side*2.53f,1.58f,8.9f,2.19f,3.12f,.08f);
            Box("607679pane",side*2.45f,1.62f,8.96f,1.52f,2.72f,.07f);
            for(int i=0;i<4;i++)Fine(brassTrim,side*(1.62f+.52f*i),1.61f,9.018f,.027f,2.8f,.025f);
            Box(greenStone,side*1.54f,1.52f,9,.24f,3,.35f);
            Fine(glowLine,side*1.57f,1.74f,9.18f,.047f,1.6f,.036f);
            Box("59646a",side*2.74f,.28f,10.08f,1.19f,.56f,1.24f);
            Wall(side*2.74f,10.08f,1.2f,1.24f);
            Hedge(b,details,h.World(side*2.74f,.54f,10.08f),right,1.04f,.88f,.61f);
            Planting(details,h.World(side*2.74f-.5f,.52f,10.54f),right,9,.65f);
            for(int j=0;j<8;j++)Fine("865337wood",side*3.38f,1.68f,4.12f+j*.52f,.119f,3.16f,.45f);
            Fine(brassTrim,side*3.29f,.34f,6,.14f,.036f,4.29f);
        }
        // Inlaid threshold and slatted soffit.
        Box("a2a4a3slate",0,.025f,7.92f,7.2f,.074f,10.12f);
        Box("cdbda4showfloor",0,.053f,5.92f,6.97f,.039f,6.04f);
        for(int j=0;j<8;j++)Fine("837764",0,.074f,3.26f+j*.77f,6.61f,.002f,.014f);
        for(int j=-3;j<=3;j++)Fine("837764",j*.93f,.074f,5.85f,.014f,.002f,5.93f);
        Box("e2d6c2",0,3.38f,5.89f,7.43f,.29f,6.61f);
        Box(greenStone,0,3.22f,12.8f,6.53f,.59f,.25f);
        Box(brassTrim,0,3.54f,12.81f,6.62f,.08f,.41f);
        Inscription(b,"本草荟",h.World(.53f,3.218f,12.94f),.357f,-right,glowLine);
        Inscription(b,h.label,h.World(-.86f,3.218f,12.94f),.52f,-right,glowLine);
        for(int j=-11;j<=11;j++)
            Fine(j%6==0?glowLine:"865337wood",j*.225f,3.102f,10.64f,.117f,.058f,4.13f);
        Box(greenStone,0,2.95f,8.89f,3.21f,.34f,.32f);
        for(int k=-1;k<=1;k+=2){
            Box(glowLine,2.17f*k,3.175f,6.08f,.081f,.09f,5.48f);
            Box("745544wood",2.89f*k,.55f,6.06f,.66f,1.04f,4.43f);
            Fine("f1dcc2",2.89f*k,1.09f,6.06f,.7f,.067f,4.52f);
            Wall(k*2.88f,6.06f,.72f,4.52f);
        }
        for(int i=0;i<6;i++)for(int j=0;j<4;j++){
            float z=4.29f+i*.63f,y=1.28f+j*.271f;
            Fine(j%2==0?"ab8559":"c4ad86",2.88f,y,z,.38f,.255f,.61f);
            Fine(darkEdge,2.68f,y+.038f,z,.022f,.03f,.35f);
            Fine(brassTrim,2.68f,y-.064f,z-.174f,.022f,.043f,.062f);
        }
        // Original layered mountain mural with a rising brass sun.
        Fine("e4d9bb",-3.12f,1.98f,6.04f,.14f,1.65f,4.11f);
        var sun=h.World(-3,2.31f,6.95f);
        for(int j=0;j<28;j++){
            Vector3 Edge(float a)=>sun+.243f*(forward*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a));
            details.Face(brassTrim,sun,Edge((j+1)*Mathf.PI/14),Edge(j*Mathf.PI/14),sun);
        }
        for(int j=0;j<3;j++)for(int i=0;i<40;i++){
            Vector3 Mark(int k,bool crest)=>h.World(-2.97f+.024f*j,
                crest?1.95f-.23f*j+.25f*Mathf.Sin(k*.25f+j)+.052f*Mathf.Cos(k*.96f):1.19f,4.05f+k*.1f);
            details.Face(j==0?"9baaa0":j==1?"548176":greenStone,Mark(i,false),Mark(i,true),Mark(i+1,true),Mark(i+1,false));
        }
        float top=h.roof;
        Box("a2a4a3slate",0,top-.04f,5.71f,20.4f,.08f,6.15f);
        for(int k=-1;k<=1;k+=2){
            Box(greenStone,k*7.99f,top+.38f,3.09f,4.2f,.74f,.95f);
            Hedge(b,details,h.World(k*7.99f,top+.78f,3.09f),right,4.12f,.92f,.59f);
            Planting(details,h.World(k*7.99f-2,top+.76f,3.53f),right,31,.9f);
            Box("59646a",k*9.78f,top+.33f,6.07f,.88f,.72f,5.57f);
            Hedge(b,details,h.World(k*9.78f,top+.68f,6.07f),forward,5.49f,.85f,.59f);
            RegisterLamp(h.World(k*6.75f,top+1.87f,4),5);
            Box("37454a",k*6.75f,top+.95f,3.86f,.17f,1.98f,.17f);
            Box(glowLine,k*6.75f,top+1.75f,3.86f,.19f,.46f,.19f);
            for(int j=0;j<7;j++)Box("865337wood",k*3.8f,top+.406f,3.32f+j*.089f,2.78f,.069f,.085f);
            for(int j=0;j<4;j++)Box("97623ewood",k*3.8f,top+.55f+j*.109f,3.29f,2.78f,.088f,.084f);
            for(int j=-1;j<=1;j+=2)Box(darkEdge,k*3.8f+j,top+.19f,3.55f,.09f,.392f,.56f);
            h.seats[(k+1)/2]=new Hull(h.World(k*3.8f,top,3.59f),h.yaw,1.38f,.35f);
        }
        Box("6290a1shopglass",0,top+.68f,8.47f,20.21f,1.14f,.021f);
        Box(darkEdge,0,top+1.26f,8.47f,20.4f,.078f,.08f);
        Box("59646a",0,top+.096f,8.47f,20.4f,.192f,.22f);
        for(int i=-7;i<7;i++)Box("48535c",(i+.5f)*1.54f,top+.67f,8.47f,.068f,1.19f,.075f);
        for(int j=0;j<2;j++)LiftEntrance(b,h,j,parent);
    }
}
