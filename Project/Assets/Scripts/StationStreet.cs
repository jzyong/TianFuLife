using UnityEngine;
using System.Linq;

public partial class Chengdu {
    // Dimensions in metres. The local -Z axis points out at the street.
    // Wanan.txt drives both these frames and the Blender lettering.
    sealed class Portal {
        public readonly string code;
        public readonly Vector3 p;
        public readonly float yaw;
        public readonly Quaternion q;
        public readonly int street;
        public float path;
        public float approach=>code=="D"?-17.48f:-11;
        public Portal(string[] row){
            code=row[0];p=Point(row[1]);yaw=Parse(row[2]);street=int.Parse(row[3]);q=Q(yaw);
        }
        public Vector3 At(float x,float y,float z)=>p+q*P(x,y,z);
        public Vector3 Local(Vector3 point)=>Quaternion.Inverse(q)*(point-p);
    }
    Portal[] wanDoors;
    readonly Grid stationCourts=new(),walkOnly=new();
    void ReadWanan(){
        wanDoors=Rows("Wanan").Select(row=>new Portal(row)).ToArray();
        foreach(var a in wanDoors){
            stationCourts.Add(new Hull(a.At(0,0,-2),a.yaw,8.6f,13));
            if(HasStationLift(a))stationCourts.Add(new Hull(a.At(9.25f,0,-7.8f),a.yaw,4.52f,6.66f));
            // Intersect the approach with the tactile strip on the outside of the near carriageway.
            var landing=a.At(0,0,a.approach);
            var toward=a.q*Vector3.right*a.street;
            a.path=22;
            foreach(var road in streets){
                if(road.name!=(a.code.Length==1?"锦翰路":"定安路"))continue;
                var normal=Right(road.Dir);
                float dot=Vector3.Dot(toward,normal);
                if(dot>-.85f)continue;
                float distance=(road.Shift+road.w*.5f+.855f-Vector3.Dot(landing-road.a,normal))/dot;
                float along=Vector3.Dot(landing+toward*distance-road.a,road.Dir);
                if(distance>5&&distance<a.path&&along>=0&&along<=(road.b-road.a).magnitude)a.path=distance;
            }
            stationCourts.Add(new Hull(landing+toward*a.path*.5f,a.yaw,a.path*.5f+1.9f,3.36f));
        }
    }
    static bool NearWanan(Vector3 p)=>p.x>5&&p.x<185&&p.z>115&&p.z<412;
    bool StationCourt(Vector3 p)=>NearWanan(p)&&stationCourts.Hits(Foot(p));
    const float PlazaY=.135f,StepPitch=.36f,Riser=.146f,Threshold=-9.12f;
    float StationGrade(Vector3 p){
        foreach(var site in wanDoors){
            var t=site.Local(p);
            if(Mathf.Abs(t.z-site.approach)<2.11f&&t.x*site.street>=0&&t.x*site.street<site.path||
                site.code=="D"&&Mathf.Abs(t.x-6.96f)<1.6f&&t.z> -19.46f&&t.z< -10)return PlazaY;
            if(HasStationLift(site)&&t.x>5.5f&&t.x<13&&t.z> -13.8f&&t.z< -1.8f)return PlazaY;
            if(Mathf.Abs(t.x)>5.5f||t.z< -13.8f||t.z>9.6f)continue;
            int step=Mathf.Abs(t.x)<3.08f&&t.z<0?
                Mathf.Clamp(1+Mathf.FloorToInt((t.z-Threshold)/StepPitch),0,3):0;
            return PlazaY+step*Riser;
        }
        return .04f;
    }
    bool StationRoof(Vector3 p){
        if(p.y<2.88f||p.y>4.32f||!StationCourt(p))return false;
        foreach(var a in wanDoors){
            var t=a.Local(p);
            if(Mathf.Abs(t.x)<3.68f&&Mathf.Abs(t.z)<8.65f)return true;
        }
        return false;
    }
    void StationGuide(){
        if(seated||seatProgress>0||NearbyBench()>=0){
            RectFill(24,106,310,38,Ink);
            TextAt(41,110,seated?"街角花园   /   E 起身   C 视角":"街角花园   /   E 一起坐下",16,Gold);
            return;
        }
        Portal best=null;float range=105*105;
        foreach(var a in wanDoors){
            var v=Flat(a.At(0,0,-9.6f)-foot);
            if(v.sqrMagnitude>=range)continue;
            best=a;range=v.sqrMagnitude;
        }
        if(best==null)return;
        float heading=Mathf.DeltaAngle(lookYaw,Yaw(best.At(0,0,-9.6f)-foot));
        string relative=Mathf.Abs(heading)>130?"后方":heading>30?"右侧":heading< -30?"左侧":"前方";
        RectFill(24,106,310,38,Ink);
        string tail=AtStationLift()>=0?"E 乘电梯进站":StreetLanding()>=0?"E 双人进站":
            HasStationLift(best)&&range<43?"台阶右侧有电梯":range<16?"走上台阶进站":relative+"   "+Mathf.Sqrt(range).ToString("0")+" m";
        TextAt(41,110,"6号线   万安站 "+best.code+"   "+tail,16,Gold);
    }
    void WananPublicRealm(){
        foreach(var a in wanDoors){
            var b=new Batch();var trim=b.Trim(a.p);
            void Box(string c,float x,float y,float z,float w,float h,float d)=>
                b.Box(c,a.At(x,y,z),P(w,h,d),a.yaw);
            void Detail(string c,float x,float y,float z,float w,float h,float d)=>
                trim.Box(c,a.At(x,y,z),P(w,h,d),a.yaw);
            void Wall(float x,float z,float w,float d)=>Solid(a.At(x,0,z),w,d,a.yaw);
            // Shallow stone forecourt with a continuous guidance strip to the footway.
            Box("a2a4a3slate",0,PlazaY-.08f,-2.1f,11,.16f,23.4f);
            for(int i=-13;i<=9;i++)Detail("747b79",0,PlazaY+.002f,i,11,.004f,.018f);
            for(int i=-5;i<=5;i++)Detail("747b79",i,PlazaY+.003f,-2.1f,.018f,.004f,23.4f);
            int dir=a.street;
            float path=a.path;
            if(a.code=="D"){
                // The existing parking apron borders this forecourt. Route behind the car bays.
                Box("a2a4a3slate",6.96f,.064f,-14.68f,3.2f,.13f,9.83f);
                Box("a2a4a3slate",12,.064f,-17.48f,10.04f,.13f,4.14f);
            }
            float endPath=a.code=="D"?7.0f:path;
            Box("a2a4a3slate",dir*(endPath+5.49f)*.5f,.065f,-11,endPath-5.49f,.132f,4.3f);
            // Kerbed beds frame the public frontage without crossing the tactile route.
            if(a.code!="D"){
                Box("b2b4ae",dir*5.93f,.184f,-.45f,.81f,.2f,16.24f);
                Box("4c453d",dir*5.93f,.29f,-.45f,.7f,.032f,16.05f);
                Hedge(b,trim,a.At(dir*5.93f,.306f,-.45f),a.q*Vector3.forward,15.94f,.36f,.31f);
                for(int i=-3;i<=3;i++)Planting(trim,a.At(dir*5.93f,.52f,i*2.14f-.91f),a.q*Vector3.forward,7,.67f);
                Wall(dir*5.93f,-.45f,.82f,16.24f);
            }
            if(a.code.Length>1){
                for(int i=-1;i<=1;i++){
                    // Staggered planting away from the approach and the traffic sightlines.
                    if(HasStationLift(a)&&i==-1)continue;
                    var pt=a.At(-dir*(10+i%2*1.4f),0,1+i*7.88f);
                    Tree(b,pt,.89f+.06f*i);
                }
            }
            float corner=a.code=="D"?6.96f:path;
            void Guide(float x0,float z0,float x1,float z1){
                var start=a.At(x0,0,z0);var end=a.At(x1,0,z1);
                var side=Right(end-start);
                b.Strip("c6a66c",start,end,.396f,.151f);
                for(int j=-2;j<=2;j++){
                    var offset=side*(j*.075f);trim.Strip("e4c58b",start+offset,end+offset,.036f,.163f);
                }
            }
            Guide(0,-11,dir*corner,-11);
            if(a.code=="D"){
                Guide(corner,-11,corner,a.approach);
                Guide(corner,a.approach,path,a.approach);
            }
            Box("c6a66c",0,.147f,-10.29f,.41f,.01f,1.52f);
            for(int i=-2;i<=2;i++){
                Detail("e4c58b",i*.075f,.157f,-10.2f,.033f,.012f,1.23f);
            }
            for(int j=0;j<3;j++)for(int i=-28;i<=28;i++)
                Detail("e4c58b",i*.087f,.15f,-9.46f+j*.09f,.052f,.023f,.056f);
            // Vehicles stop at the foot of the stairs. Pedestrians can enter both lanes.
            walkOnly.Add(new Hull(a.At(0,0,-.5f),a.yaw,3.25f,8.65f));
            Wall(0,1.81f,6.22f,12.62f);
            Wall(0,-6.72f,.083f,4.63f);
            for(int k=0;k<3;k++){
                float h=PlazaY+(k+1)*Riser,z=Threshold+(k+.5f)*StepPitch;
                Box("bbc0b8",0,h-.08f,z,5.97f,.16f,StepPitch);
                Detail("515359",0,h+.004f,z-.131f,5.94f,.009f,.038f);
            }
            float floor=PlazaY+3*Riser;
            Box("a2a4a3slate",0,floor*.5f,-6.21f,6.05f,floor,3.66f);
            Box("293439",0,.047f,1.79f,6.03f,.085f,12.47f);
            Box("253d47",0,1.65f,7.86f,6.04f,3.16f,.17f);
            for(int i=0;i<6;i++)Box("636d71",0,.52f-i*.082f,-4.23f+i*.32f,5.95f,.094f,.32f);
            // Wall mounted ribs, stainless railings and glass balustrades.
            for(int side=-1;side<=1;side+=2){
                Wall(side*3.04f,-.5f,.34f,17.2f);
                Box("636d71",side*3.04f,.53f,-.5f,.385f,1.02f,17.23f);
                Box("ced3d7metal",side*3.04f,1.05f,-.5f,.408f,.059f,17.26f);
                Box("354751",side*3.04f,3.54f,0,.386f,.83f,16.36f);
                Box("b98953metal",side*3.04f,3.18f,0,.402f,.08f,16.36f);
                for(int j=0;j<=8;j++){
                    float z=-7.93f+j*1.9825f;
                    Box("4c5c64metal",side*3.041f,2.12f,z,.243f,2.21f,.111f);
                    if(j==8)break;
                    Box("527684",side*3.048f,2.119f,z+.991f,.04f,2.119f,1.92f);
                    Detail("b4c9c8",side*3.076f,1.52f,z+.991f,.026f,.046f,1.91f);
                    for(int k=0;k<7;k++)Detail("a5bab9",side*3.076f,1.605f,z+.23f+k*.25f,.026f,.042f,.12f);
                }
                for(int j=0;j<=3;j++)Detail("373f43",side*3.235f,.59f,-7.69f+j*4.03f,.009f,.91f,.022f);
                for(int j=0;j<7;j++){
                    float z=-9+j*.72f,u=Mathf.Min(1,j*.64f);
                    Detail("ced3d7metal",side*2.735f,.584f+u*.437f,z,.052f,.9f,.052f);
                    if(side==1)Detail("959ea5metal",0,.584f+u*.437f,z,.058f,.9f,.058f);
                }
                for(int j=0;j<2;j++){
                    if(j==1&&side<0)continue;
                    float x=j==0?side*2.735f:0;
                    Detail("ced3d7metal",x,1.48f,-6.19f,.064f,.074f,3.68f);
                    var start=a.At(x,1.03f,-9.22f);var end=a.At(x,1.48f,-8.03f);
                    RailTube(trim,start,end,.033f,"ced3d7metal");
                }
                Box("e2f8ff!",side*1.97f,3.29f,-.3f,.082f,.039f,15.64f);
                Box("4c5c64metal",side*2.57f,1.093f,-4.59f,.09f,1.04f,.14f);
            }
            // The landing is the level transfer. Keep its collision stop behind
            // the interaction strip, and show the two descending flights.
            Box("e3ae47",0,floor+.006f,-4.85f,5.17f,.012f,.29f);
            Box("123444",0,2.84f,-4.8f,3.19f,.65f,.12f);
            for(int side=-1;side<=1;side+=2)Box("959ea5metal",side*1.36f,3.2f,-4.8f,.044f,.32f,.044f);
            for(int j=0;j<5;j++)Box("4c5c64metal",0,1.21f+j*.33f,7.74f,5.78f,.309f,.063f);
            Box("e2f8ff!",0,2.91f,7.68f,4.81f,.056f,.07f);
            Inscription(b,"进站",a.At(0,2.84f,-4.87f),.38f,a.q*Vector3.right,frost);
            Box("cad1cd",0,3.49f,0,6.4f,.355f,16.16f);
            Box("364452",0,3.82f,0,6.9f,.343f,16.92f);
            Box("aeb6b5metal",0,4.018f,0,7.06f,.116f,17.04f);
            Box("e0ded0",0,3.939f,0,7.13f,.072f,17.116f);
            for(int j=-10;j<=10;j++)Detail("939996",j*.284f,3.307f,0,.017f,.02f,16.38f);
            for(int j=-7;j<=7;j++)Detail("879393",0,4.082f,j*1.08f,7,.026f,.033f);
            Box("123444",0,3.492f,-8.239f,6.514f,.801f,.25f);
            Box("b47837",0,3.102f,-8.244f,6.52f,.067f,.255f);
            Box("a3642d",-2.69f,3.494f,-8.36f,.633f,.626f,.021f);
            Box("19545a",2.59f,3.494f,-8.36f,1.11f,.626f,.021f);
            Box("123444",dir*3.241f,3.527f,-2.19f,.036f,.621f,6.63f);
            Box("364452",-4.23f,1.91f,-9.45f,.27f,3.6f,.22f);
            Box("123444",-4.23f,3.1f,-9.45f,1.04f,1.09f,.32f);
            Box("b47837",-4.23f,2.53f,-9.45f,1.046f,.069f,.323f);
            Wall(-4.23f,-9.45f,1.05f,.37f);
            RegisterLamp(a.At(0,2.81f,-7.75f),4);
            RegisterLamp(a.At(0,2.94f,-11.63f),4);
            StationFurniture(a,b,trim);
            RegisterLamp(a.At(0,2.51f,2.9f),1);
            // Two louvred service enclosures.
            if(a.code=="D"||a.code=="B2"){
                Wall(0,14.47f,5.55f,7.1f);
                Box("48535c",0,1.54f,14.47f,5.55f,3.08f,7.1f);
                Box("a4afb1",0,3.14f,14.47f,5.87f,.207f,7.41f);
                for(int j=0;j<15;j++){
                    Detail("819198",0,.91f+.14f*j,14.47f,5.71f,.041f,7.23f);
                }
            }
            if(HasStationLift(a))LiftCourt(a,b,trim);
            courtyard.AddRange(b.trees);
            b.Bake(this,"万安 "+a.code,city);
        }
    }
    static void RailTube(Batch b,Vector3 start,Vector3 end,float radius,string color){
        var d=(end-start).normalized;var axis=Vector3.Cross(d,Vector3.up).normalized;
        if(axis.sqrMagnitude<.1f)axis=Vector3.right;
        var tangent=Vector3.Cross(d,axis);
        Vector3 V(int k)=>(axis*Mathf.Cos(k*Mathf.PI/3)+tangent*Mathf.Sin(k*Mathf.PI/3))*radius;
        for(int j=0;j<6;j++)b.Face(color,start+V(j),start+V(j+1),end+V(j+1),end+V(j));
    }
}
