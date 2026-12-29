using UnityEngine;

public partial class Chengdu {
    // Wanan B1. Exit letters match the street portals. Level changes stand
    // in for the unsurveyed stair flights. All walking here is in world metres.
    const float MetroFloor=-10, MetroYaw=-11;
    static readonly Vector3 metroBase=P(85,MetroFloor,268);
    static readonly Quaternion metroRotation=Q(MetroYaw);
    static Vector3 MetroWorld(float x,float h,float z)=>metroBase+metroRotation*P(x,h,z);
    static Vector3 MetroSpace(Vector3 p)=>Quaternion.Inverse(metroRotation)*(p-metroBase);
    static readonly Vector3[] metroLandings={
        XZ(-5,109),XZ(-7,-107),XZ(-7,-87),XZ(7,-87),XZ(7,-107),XZ(5,109)
    };
    static Vector3 Outward(Vector3 a)=>a.z>0?Vector3.forward:Vector3.right*Mathf.Sign(a.x);
    readonly Grid metroWalls=new();
    Transform stationInterior;
    int metroDoor=-1,metroTarget;
    bool InsideMetro=>metroDoor>=0;
    bool metroMap;
    bool MetroClear(Vector3 p){
        var t=MetroSpace(p);
        return Mathf.Abs(t.x)<10.14f&&Mathf.Abs(t.z)<116.08f&&!metroWalls.Hits(Foot(p));
    }
    int StreetLanding(){
        if(!walking||footBelow||!NearWanan(foot)||seated||seatProgress>0||riding||touring||rooftop!=null)return -1;
        for(int i=0;i<wanDoors.Length;i++){
            var t=wanDoors[i].Local(foot);
            if(Mathf.Abs(t.x)<2.63f&&t.z>=-8.04f&&t.z< -4.5f&&Mathf.Abs(t.y-PlazaY-3*Riser)<.1f)return i;
        }
        return -1;
    }
    int HallLanding(){
        var t=MetroSpace(foot);
        for(int i=0;i<metroLandings.Length;i++)
            if((t-metroLandings[i]).sqrMagnitude<2.45f*2.45f)return i;
        return -1;
    }
    void CloseConcourse(){
        if(stationInterior)stationInterior.gameObject.SetActive(false);
        metroDoor=-1;metroMap=false;
    }
    void OpenConcourse(int door){
        PrepareConcourse(true);
        StopContacts();engine.volume=siren.volume=0;
        metroDoor=door;metroTarget=door==5?0:5;metroMap=false;
        stationInterior.gameObject.SetActive(true);
    }
    bool UseConcourse(){
        int index=InsideMetro?HallLanding():StreetLanding();
        if(!InsideMetro&&index<0)return false;
        if(index<0){metroMap=true;return true;}
        if(InsideMetro){
            var a=wanDoors[index];
            float y=PlazaY+3*Riser;
            foot=a.At(1.21f,y,-6.4f);partner=a.At(1.21f,y,-5.35f);
            walkYaw=a.yaw+180;
            if(index!=metroDoor||footsteps.Count==0||footsteps[0].p.y<MetroFloor+1)BeginOuting();
            CloseConcourse();
        }else{
            OpenConcourse(index);
            var t=metroLandings[index];
            foot=metroBase+metroRotation*t;
            var dir=metroRotation*Outward(t);
            partner=foot+dir*.94f;walkYaw=Yaw(-dir);
        }
        footBelow=partnerBelow=InsideMetro;
        lookYaw=companionYaw=walkYaw;lookPitch=9;cameraArm=-1;
        footVelocity=inputStep=Vector3.zero;stride=companionStride=stairOffset=0;
        trail.Clear();trail.Add((foot,footBelow));ResetFormation();
        avatar.Pose(foot,walkYaw,0,0,s.clock);buddy.Pose(partner,walkYaw,0,0,s.clock);
        return true;
    }
    // Route via the public east aisle. Only cross to the west beyond the gate banks.
    Vector3 MetroRoute(int index,out float distance){
        var p=MetroSpace(foot);var end=index<LiftTarget?metroLandings[index]:LobbyPoint(index-LiftTarget);
        var next=end;distance=0;
        if(p.z*Mathf.Sign(end.z)<79){
            next=XZ(5,end.z);
            distance=Mathf.Abs(end.x-5);
            if(Mathf.Abs(p.x-5)>.52f){
                distance+=Mathf.Abs(p.z-end.z);
                next=XZ(5,p.z);
            }
        }
        distance+=(p-next).magnitude;
        return metroRotation*(next-p);
    }
    void MetroPanel(float w){
        int lift=AtStationLift();
        int here=lift<0?HallLanding():LiftTarget+lift;
        var dir=MetroRoute(metroTarget,out float metres);
        string Exit(int i)=>i<LiftTarget?wanDoors[i].code+" 口":i==LiftTarget?"A 口电梯":"C 口电梯";
        RectFill(24,24,280,79,Ink);RectFill(24,24,5,79,Gold);
        TextAt(42,31,"6 号线    万安站    /    B1 站厅",18,Color.white);
        TextAt(42,64,"M  出口图     J  切换目的地",15,Mint);
        bool reached=here==metroTarget;
        WalkCompass(dir,reached,reached?"E   从 "+Exit(here)+" 出站":Exit(metroTarget)+"    "+Mathf.CeilToInt(metres)+" m",
            here>=0&&!reached?"当前在 "+Exit(here)+"   E 出站":"T 切换角色    C 切换视角");
        if(!metroMap)return;
        float left=w-338;
        RectFill(left,24,314,461,Ink);
        TextAt(left+20,37,"万安   /   出口示意图",18,Gold);
        TextAt(left+20,76,"北    锦翰路",15,Color.white);
        float X(float x)=>left+157+x*7;
        float Y(float z)=>263-z*1.31f;
        RectFill(X(-10.5f),Y(116),147,304,new Color(.31f,.42f,.46f));
        RectFill(X(-10.5f),Y(74),80,194,new Color(.13f,.20f,.23f));
        TextAt(X(-9.5f),249,"付费区",15,Color.white);
        RectFill(X(5)-1,Y(109),2,283,Gold);
        RectFill(X(-5.5f),Y(97)-1,73.5f,2,Gold);
        var player=MetroSpace(foot);
        for(int i=0;i<metroLandings.Length;i++){
            var t=metroLandings[i];bool west=t.x<0;
            var color=i==metroTarget?Gold:Color.white;
            RectFill(X(Mathf.Min(5,t.x)),Y(t.z)-1,Mathf.Abs(5-t.x)*7,2,Gold);
            RectFill(X(t.x)-4,Y(t.z)-4,8,8,color);
            TextAt(left+(west?17:248),Y(t.z)-15,wanDoors[i].code,16,color,47,TextAnchor.MiddleCenter);
        }
        for(int i=0;i<2;i++){
            var p=LobbyPoint(i);
            float x=X(p.x),y=Y(p.z);
            RectFill(x-6,y-6,12,12,Ink);
            RectFill(x-4,y-4,8,8,metroTarget==LiftTarget+i?Gold:Mint);
            TextAt(i==0?left+6:left+221,y-15,Exit(LiftTarget+i),13,metroTarget==LiftTarget+i?Gold:Color.white,83,TextAnchor.MiddleCenter);
        }
        RectFill(X(player.x)-6,Y(player.z)-6,12,12,Ink);
        RectFill(X(player.x)-4,Y(player.z)-4,8,8,Mint);
        TextAt(left+20,429,"南    定安路",15,Color.white);
        TextAt(left+177,429,"绿色为当前位置",14,Mint);
    }
}
