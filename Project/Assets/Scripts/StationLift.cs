using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public partial class Chengdu {
    const float StationDeparture=3.28f,StationTravel=5.6f,StationArrival=StationDeparture+StationTravel;
    const int LiftTarget=6;
    bool StationRiding=>stationRide>=0;
    int stationRide=-1;
    bool stationAscending,leadLeft,stationArrived;
    float stationTime,stationFraction;
    Transform transitCab;
    readonly Transform[] cabShutters=new Transform[2];
    readonly GameObject[] cabDigits=new GameObject[2];
    readonly Vector3[] boardingFrom=new Vector3[2];
    readonly float[] boardingYaw=new float[2];
    Light transitLamp;
    IndirectLightingController transitBounce;
    UnityEngine.Rendering.Volume cabVolume;
    int AtStationLift(){
        if(!walking||park||StationRiding||footBelow!=InsideMetro||(!InsideMetro&&!NearWanan(foot)))return -1;
        for(int i=0;i<2;i++){
            var lobby=stationLifts[i,InsideMetro?1:0];
            if(lobby==null)continue;
            var p=lobby.Local(foot);
            if(Mathf.Abs(p.x)<1.89f&&p.z<-.24f&&p.z> -2.91f&&Mathf.Abs(p.y)<.19f)return i;
        }
        return -1;
    }
    StationLanding CurrentLanding=>stationLifts[stationRide,InsideMetro?1:0];
    bool CallStationLift(){
        int id=AtStationLift();
        if(id<0||ridingLift!=null||seated||seatProgress>0||touring||riding)return false;
        var lobby=stationLifts[id,InsideMetro?1:0];
        var a=lobby.Local(foot);var b=lobby.Local(partner);
        if(Mathf.Abs(b.x)>2.48f||b.z>-.22f||b.z< -4.31f||Mathf.Abs(a.y-b.y)>.2f){
            Tell("请两人靠近电梯门");return true;
        }
        if(!transitCab)MakeTransitCab();
        PrepareConcourse(true);
        StopContacts();stationRide=id;stationAscending=InsideMetro;stationArrived=false;
        stationTime=stationFraction=0;metroMap=false;leadLeft=a.x<=b.x;
        boardingFrom[0]=a;boardingFrom[1]=b;
        boardingYaw[0]=walkYaw;boardingYaw[1]=companionYaw;
        footVelocity=inputStep=Vector3.zero;ResetFormation();cameraArm=-1;
        jog=companionJog=stride=companionStride=stairOffset=0;
        avatar.Visible(true);buddy.Visible(true);
        transitCab.gameObject.SetActive(true);StationLiftStep(0);return true;
    }
    void MakeTransitCab(){
        var b=new Batch();
        const string steel="c1c8cbmetal",shell="828d92",blue="243741";
        b.Box("8b959ashowfloor",P(0,-.006f,1.33f),P(3.15f,.064f,2.68f));
        b.Box(blue,P(0,2.461f,1.33f),P(3.16f,.06f,2.67f));
        b.Box(shell,P(0,1.22f,2.65f),P(3.17f,2.43f,.073f));
        b.Box("2e5963pane",P(0,1.5f,2.59f),P(2.86f,1.15f,.056f));
        Inscription(b,"万安站",P(0,1.61f,2.53f),.32f,Vector3.right,frost);
        Inscription(b,"WAN AN",P(0,1.26f,2.53f),.135f,Vector3.right,glowLine);
        for(int j=0;j<2;j++){
            int s=2*j-1;
            b.Box(shell,P(1.54f*s,1.19f,1.36f),P(.054f,2.51f,2.6f));
            b.Box(blue,P(s*1.31f,1.22f,.217f),P(.531f,2.47f,.064f));
            b.Box(steel,P(1.496f*s,.14f,1.41f),P(.037f,.24f,2.32f));
            for(int k=0;k<4;k++)b.Box(steel,P(1.51f*s,1.22f,.52f+k*.57f),P(.024f,2.47f,.024f));
            b.Box(frost,P(.81f*s,2.418f,1.33f),P(.37f,.03f,2.24f));
            b.Box(glowLine,P(1.43f*s,2.31f,1.38f),P(.044f,.046f,2.36f));
            RailTube(b,P(1.41f*s,.932f,.38f),P(1.41f*s,.932f,2.51f),.039f,steel);
            b.Box(steel,P(1.286f*s,1.32f,.265f),P(.34f,1.41f,.047f));
            b.Box(blue,P(1.286f*s,1.73f,.302f),P(.28f,.41f,.045f));
            for(int k=0;k<4;k++)b.Box(k==0?glowLine:blue,P(1.286f*s,.85f+.159f*k,.307f),P(.11f,.096f,.05f));
        }
        transitCab=b.Bake(this,"万安 · 轿厢",city).transform;
        for(int i=0;i<2;i++){
            var shutter=new Batch();
            shutter.Box("859199metal",P(0,1.22f,0),P(1.059f,2.45f,.08f));
            shutter.Box("2c4149",P(0,1.53f,0),P(.8f,.68f,.096f));
            shutter.Box("486a75pane",P(0,1.53f,0),P(.72f,.61f,.11f));
            shutter.Box("c58345",P(0,.87f,0),P(1.052f,.055f,.12f));
            cabShutters[i]=shutter.Bake(this,"轿门",transitCab).transform;
            var text=new Batch();
            for(int s=-1;s<=1;s+=2)Inscription(text,i==0?"1":"B1",P(1.286f*s,1.73f,.339f),.18f,Vector3.left,frost);
            cabDigits[i]=text.Bake(this,"楼层指示",transitCab);
        }
        cabVolume=transitCab.gameObject.AddComponent<UnityEngine.Rendering.Volume>();
        cabVolume.priority=21;cabVolume.isGlobal=true;cabVolume.weight=0;
        transitBounce=cabVolume.profile.Add<IndirectLightingController>();
        var lamp=Root("轿厢照明",transitCab).gameObject;
        transitLamp=lamp.AddComponent<Light>();transitLamp.type=LightType.Point;
        lamp.AddComponent<HDAdditionalLightData>();
        transitLamp.color=new Color(.93f,.98f,1);transitLamp.range=3.63f;
        transitLamp.shadows=LightShadows.None;lamp.transform.localPosition=P(0,2.27f,.82f);
    }
    void StopStationLift(){
        stationLifts[stationRide,0].Slide(0);stationLifts[stationRide,1].Slide(0);
        transitCab.gameObject.SetActive(false);stationRide=-1;
    }
    // The street and concourse anchors aren't surveyed on one vertical. While
    // sealed, move the cabin through an isolated span below the city so terrain
    // and road meshes never cut through the interior. Dock before doors part.
    void StationLiftStep(float dt){
        stationTime+=dt;
        float Ease(float at,float duration)=>Mathf.SmoothStep(0,1,(stationTime-at)/duration);
        float boarding=Ease(.7f,1.69f),exit=Ease(StationArrival+.79f,1.5f);
        float open=Ease(0,.68f)-Ease(2.52f,.68f)+Ease(StationArrival+.07f,.68f)-Ease(StationArrival+2.34f,.65f);
        bool travelling=stationTime>=StationDeparture&&stationTime<StationArrival;
        stationFraction=Ease(StationDeparture,StationTravel);
        if(!stationArrived&&stationTime>=StationArrival){
            stationArrived=true;
            if(stationAscending)CloseConcourse();else OpenConcourse(StationPortal(stationRide));
            footBelow=partnerBelow=InsideMetro;
        }
        var lobby=CurrentLanding;
        lobby.Slide(open);
        var basePoint=lobby.p;
        if(travelling)basePoint.y=-25+(stationAscending?1:-1)*stationFraction*(PlazaY-MetroFloor);
        transitCab.SetPositionAndRotation(basePoint,lobby.q);
        for(int i=0;i<2;i++){
            cabDigits[i].SetActive((i==1)==(stationAscending==(stationFraction<.91f)));
            cabShutters[i].localPosition=P((2*i-1)*(.526f+1.067f*open),0,.126f);
            float x=(i==0)==leadLeft?-.456f:.456f;
            var mark=boardingFrom[i];
            var path=Vector3.Lerp(mark,XZ(x,Mathf.Clamp(mark.z,-1.42f,-.55f)),boarding*2.6f);
            path=Vector3.Lerp(path,XZ(x,1.26f),Mathf.Clamp01((boarding-.385f)/.615f));
            path=Vector3.Lerp(path,XZ(x,-1.82f),exit);
            var point=basePoint+lobby.q*path;
            float yaw=Mathf.LerpAngle(boardingYaw[i],lobby.yaw,Ease(0,.64f))+180*Ease(2.14f,1.04f);
            float gait=Mathf.Abs(Mathf.Sin((boarding+exit)*Mathf.PI));
            bool child=i==0?walkKid:!walkKid;
            (i==0?avatar:buddy).Pose(point,yaw,(boarding*6+exit*5.44f)*(child?1.36f:1),gait,s.clock);
            if(i==0){foot=point;walkYaw=yaw;}else{partner=point;companionYaw=yaw;}
        }
        if(stationTime<StationArrival+3.04f)return;
        StopStationLift();avatar.Visible(!eyes);
        trail.Clear();trail.Add((foot,footBelow));cameraArm=-1;lookPitch=8;lookYaw=walkYaw;
        if(!InsideMetro)BeginOuting();
    }
    void StationLiftCamera(){
        bool inside=stationTime>2.45f&&stationTime<StationArrival+2.12f;
        if(InsideMetro)MetroLighting();else Stream(CurrentLanding.p);
        float ambient=InsideMetro?MetroEV:Daylight;
        bool sealedCab=stationTime>=StationDeparture&&stationTime<StationArrival;
        cabVolume.weight=sealedCab?1:0;
        if(sealedCab){
            float sky=Mathf.Pow(2,9.47f-dome.exposure.value);
            transitBounce.indirectDiffuseLightingMultiplier.Override(sky);
            transitBounce.reflectionLightingMultiplier.Override(.37f*sky);
        }
        exposure.fixedExposure.value=sealedCab?10.84f:ambient;
        transitLamp.intensity=3850*Mathf.Pow(2,exposure.fixedExposure.value-10.84f);
        cam.nearClipPlane=.044f;cam.fieldOfView=inside?77:56;
        var pivot=transitCab;
        cam.transform.position=pivot.TransformPoint(inside?P(1.32f,1.98f,2.42f):P(.84f,1.63f,-5.1f));
        cam.transform.LookAt(pivot.TransformPoint(inside?P(-.36f,1.13f,.93f):P(0,1.31f,.07f)));
    }
    void StationRidePanel(float w){
        RectFill(w*.5f-167,587,334,69,Ink);
        string area=stationRide==0?"A":"C";
        string location=stationAscending?"地面":"B1 站厅";
        string state=menu!=0?"暂停   Esc 继续":stationTime<StationDeparture?"进梯":stationArrived?"到达":stationAscending?"上行":"下行";
        TextAt(w*.5f-150,597,area+" 口电梯   /   "+state+"    "+location,17,Color.white,300,TextAnchor.MiddleCenter);
        RectFill(w*.5f-141,638,282,4,new Color(.28f,.38f,.42f));
        RectFill(w*.5f-141,638,282*stationFraction,4,Mint);
    }
}
