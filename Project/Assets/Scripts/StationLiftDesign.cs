using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public partial class Chengdu {
    // A and C are documented access zones. Keep C on the C1 side of Ding'an
    // Road. The two landings use different frames where passages are compressed.
    const float LiftApronX=8.83f,LiftApronZ=-6.88f;
    static bool HasStationLift(Portal a)=>a.code=="A"||a.code=="C1";
    sealed class StationLanding {
        public readonly Vector3 p;
        public readonly float yaw;
        public readonly Quaternion q;
        public readonly Transform[] door=new Transform[2];
        public StationLanding(Vector3 p,float yaw){this.p=p;this.yaw=yaw;q=Q(yaw);}
        public Vector3 At(float x,float h,float z)=>p+q*P(x,h,z);
        public Vector3 Local(Vector3 v)=>Quaternion.Inverse(q)*(v-p);
        public void Slide(float t){
            for(int j=0;j<2;j++)door[j].position=At((2*j-1)*(.526f+1.065f*t),0,0);
        }
    }
    readonly StationLanding[,] stationLifts=new StationLanding[2,2];
    static int StationPortal(int id)=>id==0?0:3;
    static Vector3 LobbyPoint(int id)=>id==0?XZ(-5.5f,97):XZ(5.5f,-97);
    void LiftCourt(Portal a,Batch b,Batch trim){
        int id=a.code=="A"?0:1;
        var front=a.At(LiftApronX,PlazaY,LiftApronZ);
        var lobby=new StationLanding(front,a.yaw);
        stationLifts[id,0]=lobby;
        void Tile(string c,float x,float y,float z,float w,float h,float d)=>b.Box(c,a.At(x,y,z),P(w,h,d),a.yaw);
        Tile("a2a4a3slate",9.25f,.055f,-7.8f,7.5f,.16f,12);
        for(int i=6;i<=12;i++)Tile("747b79",i,.137f,-7.8f,.018f,.004f,12);
        for(int i=-13;i<=-2;i++)Tile("747b79",9.25f,.137f,i,7.5f,.004f,.018f);
        // A separate guidance branch from the accessible pavement connection.
        for(int i=-2;i<=2;i++){
            Tile("e4c58b",LiftApronX/2,.153f,-11+.075f*i,LiftApronX,.018f,.04f);
            Tile("e4c58b",LiftApronX+.075f*i,.152f,-9.31f,.041f,.017f,3.34f);
        }
        foreach(float z in new[]{-11,-7.59f})for(int i=-2;i<=2;i++)for(int j=-3;j<=3;j++)
            trim.Box("e4c58b",a.At(LiftApronX+j*.088f,.163f,z+i*.088f),P(.049f,.021f,.049f),a.yaw);
        var garden=a.At(12.17f,.44f,-6.78f);
        Tile("747b79",12.17f,.27f,-6.78f,1.23f,.35f,8.66f);
        Tile("474437",12.17f,.447f,-6.78f,1.1f,.05f,8.52f);
        Solid(garden,1.23f,8.66f,a.yaw);
        Hedge(b,trim,garden,a.q*Vector3.forward,8.33f,.48f,.42f);
        for(int k=-2;k<=2;k++)Planting(trim,garden+a.q*P(0,.32f,1.58f*k),a.q*Vector3.forward,9,.81f);
        RegisterLamp(lobby.At(0,2.62f,-1.56f),1);
        FitStationLift(b,lobby,true,id);
    }
    void ConcourseLifts(Batch b){
        for(int i=0;i<2;i++){
            int side=i==0?-1:1;
            var landing=new StationLanding(MetroWorld(side*7.48f,0,-97*side),MetroYaw+90*side);
            stationLifts[i,1]=landing;
            FitStationLift(b,landing,false,i);
            for(int j=-1;j<=1;j++)
                b.Box("d9ac48",MetroWorld(side<0?-.96f:5.96f,.014f,-97*side+j*.1f),
                    P(side<0?11.92f:1.92f,.013f,.059f),MetroYaw);
        }
    }
    void FitStationLift(Batch b,StationLanding lobby,bool street,int index){
        const string edge="263b48",frame="65757emetal",steel="bdc5cametal",brown="995425";
        Vector3 At(float x,float h,float z)=>lobby.At(x,h,z);
        var across=lobby.q*Vector3.right;
        void Panel(string id,float x,float h,float z,float w,float height,float d)=>
            b.Box(id,At(x,h,z),P(w,height,d),lobby.yaw);
        float height=street?4.08f:3.72f;
        if(street)Solid(At(0,0,1.59f),4.54f,3.48f,lobby.yaw);
        else metroWalls.Add(new Hull(At(0,0,1.39f),lobby.yaw,2.27f,1.54f));
        // Recessed glazing, bronze returns, deep eaves, weather strips and cill.
        Panel(edge,0,1.34f,street?3.11f:2.78f,4.39f,2.68f,.14f);
        Panel(edge,0,2.57f,1.45f,4.4f,.21f,3.22f);
        Panel("405966pane",0,3.11f,1.48f,4.31f,1.24f,3.16f);
        Panel(edge,0,2.86f,-.104f,4.56f,.79f,.22f);
        Panel("b5773b",0,2.49f,-.229f,4.53f,.05f,.046f);
        Panel("19545a",1.69f,2.89f,-.222f,1.06f,.67f,.04f);
        Panel(brown,-1.87f,2.89f,-.222f,.69f,.67f,.04f);
        Inscription(b,"6",At(-1.87f,2.88f,-.26f),.57f,across,frost);
        Inscription(b,"无障碍电梯",At(-.27f,2.98f,-.244f),.353f,across,frost);
        Inscription(b,"ELEVATOR",At(-.27f,2.67f,-.246f),.185f,across,frost);
        Inscription(b,index==0?"A":"C",At(1.68f,2.9f,-.255f),.56f,across,frost);
        if(street){
            Panel(edge,0,4.07f,1.45f,4.71f,.25f,3.98f);
            Panel(steel,0,4.21f,1.45f,4.79f,.069f,4.09f);
            Panel("50717apane",0,3.41f,-1.15f,4.57f,.064f,2.21f);
            Panel(frame,0,3.41f,-2.26f,4.68f,.117f,.095f);
            Panel(frost,0,3.354f,-2.17f,4.45f,.029f,.062f);
            for(int k=-2;k<=2;k++){
                Panel(frame,k*1.112f,3.425f,-1.16f,.069f,.118f,2.24f);
                if(Mathf.Abs(k)==2)RailTube(b,At(k*1.112f,3.99f,0),At(k*1.112f,3.48f,-1.92f),.023f,steel);
            }
        }
        for(int j=0;j<2;j++){
            int s=2*j-1;
            Panel("385967pane",s*2.18f,height/2,1.54f,.167f,height,3.25f);
            Panel("939b9d",s*1.67f,1.22f,-.114f,1.20f,2.46f,.105f);
            Panel(edge,s*1.13f,1.23f,-.157f,.147f,2.46f,.153f);
            Panel(frost,s*1.225f,1.22f,-.192f,.035f,2.31f,.03f);
            Panel("535b60",s*1.71f,.21f,-.174f,1.1f,.42f,.04f);
            Panel(frame,s*2.19f,.24f,1.52f,.24f,.46f,3.37f);
            for(int k=0;k<4;k++)Panel(frame,s*2.221f,height*.5f,-.089f+k*1.086f,.115f,height,.124f);
            for(int k=0;k<3;k++)Panel(steel,s*2.267f,1.05f+.07f*k,1.49f,.04f,.023f,3.23f);
            Panel(edge,s*2.293f,2.83f,1.49f,.07f,.66f,3.23f);
            Inscription(b,"无障碍电梯",At(s*2.34f,2.83f,1.49f),.347f,lobby.q*Vector3.forward*s,frost);
            var leaf=new Batch();
            leaf.Box("838e95metal",P(0,1.23f,0),P(1.055f,2.46f,.07f));
            leaf.Box(edge,P(0,1.49f,0),P(.71f,.92f,.082f));
            leaf.Box("426578pane",P(0,1.49f,0),P(.616f,.833f,.093f));
            leaf.Box(steel,P(-s*.513f,1.23f,0),P(.021f,2.43f,.115f));
            leaf.Box("d8a469",P(0,.865f,0),P(1.044f,.064f,.077f));
            var door=lobby.door[j]=leaf.Bake(this,"无障碍电梯 · 厅门",street?city:stationInterior).transform;
            door.rotation=lobby.q;
        }
        lobby.Slide(0);
        Panel(steel,0,.015f,-.171f,2.11f,.03f,.36f);
        Panel(edge,1.57f,1.29f,-.19f,.26f,.57f,.077f);
        Panel("7cf7d8!",1.57f,1.21f,-.238f,.115f,.111f,.021f);
        Inscription(b,street?"1":"B1",At(1.57f,1.44f,-.24f),.146f,across,frost);
        Panel("185384",-1.68f,1.49f,-.19f,.58f,.64f,.066f);
        // White wheelchair pictogram. All linework is in the landing frame.
        void Mark(float x,float h,float u,float y)=>RailTube(b,At(-1.68f+x,1.49f+h,-.24f),At(-1.68f+u,1.49f+y,-.24f),.016f,frost);
        for(int k=0;k<13;k++){
            float t=1.62f+k*.36f;
            Mark(-.064f+.135f*Mathf.Cos(t),-.083f+.135f*Mathf.Sin(t),-.064f+.135f*Mathf.Cos(t+.36f),-.083f+.135f*Mathf.Sin(t+.36f));
        }
        RailTube(b,At(-1.74f,1.65f,-.24f),At(-1.74f,1.71f,-.24f),.045f,frost);
        Mark(-.062f,.115f,-.046f,-.037f);Mark(-.046f,-.037f,.111f,-.037f);
        Mark(.111f,-.037f,.179f,-.176f);Mark(-.059f,.065f,.071f,.065f);
    }
}
