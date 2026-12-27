using UnityEngine;

public partial class Chengdu {
    const float TourLength=194+34*Mathf.PI;
    // Arc length around two semicircles and two tangent straights.
    static Vector3 TourPoint(float d){
        d=Mathf.Repeat(d,TourLength);
        float quarter=8.5f*Mathf.PI;
        Vector3 Arc(float x,float a)=>Hall(x-17*Mathf.Cos(a),.105f,17*Mathf.Sin(a));
        if(d<quarter)return Arc(38,d/17);
        d-=quarter;
        if(d<97)return Hall(38+d,.105f,17);
        d-=97;
        if(d<2*quarter)return Arc(135,Mathf.PI*.5f+d/17);
        d-=2*quarter;
        if(d<97)return Hall(135-d,.105f,-17);
        return Arc(38,1.5f*Mathf.PI+(d-97)/17);
    }
    static float TourAngle(float d)=>Yaw(TourPoint(d+.21f)-TourPoint(d-.21f));
    void TourRail(Batch b){
        for(int j=0;j<300;j++){
            float d=j*TourLength/300;
            var l=TourPoint(d);var r=TourPoint((j+1)*TourLength/300);
            var side=Right(r-l);
            b.Strip(frame,l,r,2.45f,-.04f);
            for(int k=-1;k<=1;k+=2){
                b.Strip("c0c5c6metal",l+side*(.839f*k),r+side*(.839f*k),.086f,0);
                if(j<5||j>=295)continue;
                var a=l+Right(TourPoint(d+.2f)-TourPoint(d-.2f))*(k*1.76f);
                var z=r+Right(TourPoint(d+TourLength/300+.2f)-TourPoint(d+TourLength/300-.2f))*(k*1.76f);
                if(j%2!=0)Tube(b,gilt,a-Vector3.up*.06f,a+Vector3.up*.76f,.039f,5);
                for(int h=0;h<2;h++){
                    var y=Vector3.up*(.07f+.68f*h);
                    Tube(b,h==0?glowLine:gilt,a+y,z+y,h==0?.036f:.042f,5);
                }
            }
        }
        b.Box(gilt,Hall(18.9f,.059f,0),P(.13f,.019f,7.72f));
    }
    Transform tourCar;
    readonly Transform[] tourAxles=new Transform[2];
    bool touring,tourDone;
    int farRider;
    float tourTimer,tourDistance,tourSeat,tourHeading;
    readonly Vector3[] tourMarks=new Vector3[2];
    readonly float[] tourTurns=new float[2];
    static Vector3 platform=>Hall(18.24f,.04f,0);
    static Hull trolleyHull=>new Hull(Hall(21,0,0),0,1.07f,1.86f);
    void MakeTourCar(){
        var b=new Batch();
        void Box(string c,float x,float y,float z,float w,float h,float depth)=>b.Box(c,P(x,y,z),P(w,h,depth));
        Box("192a32",0,.23f,0,1.64f,.25f,3.43f);
        Box(enamel,0,.351f,0,2.06f,.179f,3.58f);
        Box(gilt,0,.431f,0,2.1f,.06f,3.63f);
        Box("946036wood",0,.472f,0,1.98f,.065f,3.36f);
        for(int k=-1;k<=1;k+=2){
            Box("6a321aleather",k*.458f,.83f,-.24f,.831f,.196f,.73f);
            Box("90412aleather",k*.458f,1.17f,-.59f,.821f,.78f,.162f);
            Box("905b37wood",k*.458f,1.17f,-.69f,.83f,.78f,.088f);
            Box(enamel,0,.852f,k*1.429f,2,.84f,.62f);
            Box(copper,0,.918f,k*1.746f,1.99f,.28f,.057f);
            Box(gilt,0,1.294f,k*1.429f,2.02f,.073f,.64f);
            for(int j=-1;j<=1;j+=2){
                Box(frame,k*.88f,.71f,j*.962f,.173f,.49f,.24f);
                Tube(b,gilt,P(k*.88f,.91f,j*.96f),P(k*.88f,1.493f,j*.96f),.036f,8);
                Tube(b,j<0?"e54926!":glowLine,P(k*.67f,.93f,j*1.73f),P(k*.67f,.93f,j*1.795f),.121f,18);
            }
        }
        for(int k=-1;k<=1;k+=2)Tube(b,gilt,P(-.884f,1.493f,k*.96f),P(.884f,1.493f,k*.96f),.039f,8);
        // Brass rub rails, reeded side panels, piped seat backs and marker lamps.
        for(int k=-1;k<=1;k+=2){
            Box(gilt,0,.605f,k*1.796f,2.08f,.072f,.114f);
            Box("c9aa7c",0,1.206f,k*1.76f,1.93f,.041f,.058f);
            for(int i=-6;i<=6;i++)Box(gilt,.062f*i,.934f,k*1.788f,.028f,.39f,.046f);
            Box(frame,k*.46f,.645f,-.24f,.73f,.19f,.56f);
            for(int j=-1;j<=1;j+=2){
                float x=k*.458f+j*.37f;
                Tube(b,gilt,P(x,.844f,-.73f),P(x,1.54f,-.73f),.026f,7);
                Tube(b,gilt,P(x,.913f,-.49f),P(x,.913f,.12f),.022f,6);
            }
            for(int i=0;i<7;i++)
                Tube(b,"a85632leather",P(k*.46f-.34f+i*.112f,.94f,-.51f),P(k*.46f-.34f+i*.112f,1.495f,-.51f),.049f,8);
            for(int j=-1;j<=1;j+=2){
                for(int i=0;i<7;i++)Box(gilt,1.004f*k,.827f,(1.2f+.077f*i)*j,.042f,.48f,.023f);
                Box("ffdfa1!",1.007f*k,1.17f,j*1.423f,.044f,.048f,.53f);
            }
            Box("dfaa57metal",k*.94f,.477f,0,.144f,.067f,2.14f);
        }
        tourCar=b.Bake(this,"天府号",hallScene).transform;
        for(int i=0;i<2;i++){
            var wheels=new Batch();
            for(int k=-1;k<=1;k+=2){
                Tube(wheels,"1d2327",P(.72f*k,0,0),P(.93f*k,0,0),.228f,20);
                Tube(wheels,gilt,P(.93f*k,0,0),P(.956f*k,0,0),.14f,16);
                wheels.Box("203848",P(.96f*k,0,0),P(.014f,.046f,.25f));
            }
            tourAxles[i]=wheels.Bake(this,"轮组",tourCar).transform;
            tourAxles[i].localPosition=P(0,.228f,i==0?1.16f:-1.16f);
        }
        MoveTour(0);
    }
    void MoveTour(float d){
        tourDistance=d;
        tourHeading=TourAngle(d);
        tourCar.SetPositionAndRotation(TourPoint(d),Q(tourHeading));
        foreach(var axle in tourAxles)axle.localRotation=Quaternion.Euler(d/.228f*Mathf.Rad2Deg,0,0);
    }
    bool AtPlatform()=>walking&&!footBelow&&tourCar&&Flat(foot-platform).sqrMagnitude<2.2f*2.2f
        &&foot.x<hallOrigin.x+19.6f&&partner.x<hallOrigin.x+19.72f&&Flat(partner-platform).sqrMagnitude<3.4f*3.4f;
    bool StartTour(){
        if(touring)return true;
        if(!AtPlatform())return false;
        tourMarks[walkKid?1:0]=foot;tourMarks[walkKid?0:1]=partner;
        tourTurns[walkKid?1:0]=walkYaw;tourTurns[walkKid?0:1]=companionYaw;
        // Board in platform order, regardless of which walker is controlled.
        farRider=tourMarks[0].x>=tourMarks[1].x?0:1;
        tourDone=false;
        touring=true;tourTimer=tourSeat=0;cameraArm=-1;
        stride=companionStride=stairOffset=0;inputStep=footVelocity=Vector3.zero;
        lookYaw=eyes?0:-142;lookPitch=eyes?3:11;footZoom=4.7f;
        return true;
    }
    void CancelTour(){
        if(!touring)return;
        touring=false;tourSeat=0;cameraArm=-1;
        if(tourCar)MoveTour(0);
        trail.Clear();trail.Add((foot,footBelow));
        inputStep=footVelocity=Vector3.zero;
    }
    void TourTick(float dt){
        // Symmetric acceleration and braking. The integral ends exactly at the station.
        const float board=3.8f,run=74f,ramp=5.5f;
        float speed=TourLength/(run-ramp);
        tourTimer+=dt;
        float t=Mathf.Clamp(tourTimer-board,0,run);
        float d=t<ramp?.5f*speed*t*t/ramp:t>run-ramp?TourLength-.5f*speed*(run-t)*(run-t)/ramp:speed*(t-ramp*.5f);
        float turn=tourHeading;
        MoveTour(d);
        lookYaw+=Mathf.DeltaAngle(turn,tourHeading);
        var q=Q(tourHeading);
        for(int i=0;i<2;i++){
            bool lead=walkKid==(i==1);
            // The person at the far seat enters first and leaves last.
            float elapsed=Mathf.Min(tourTimer,board*2+run-tourTimer);
            float step=Mathf.Clamp01((elapsed-(i==farRider?0:1.15f))/2.56f);
            float slide=Mathf.SmoothStep(0,1,step/.76f);
            float sit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.76f,1,step));
            var target=tourCar.position+q*P(i==farRider?.458f:-.458f,.49f,.49f);
            var p=Vector3.Lerp(tourMarks[i],target,slide);
            float yaw=Mathf.LerpAngle(tourTurns[i],90,Mathf.Min(1,step*5));
            yaw=Mathf.LerpAngle(yaw,tourHeading,Mathf.InverseLerp(.5f,.76f,step));
            if(sit>0)walkers[i].Sit(p,yaw,sit,s.clock);
            else walkers[i].Pose(p,yaw,slide*4,Mathf.Sin(slide*Mathf.PI),s.clock);
            if(lead){foot=p;walkYaw=yaw;tourSeat=sit;}
            else{partner=p;companionYaw=yaw;}
        }
        if(tourTimer>=run+board*2){
            CancelTour();tourDone=true;lookYaw=-90;lookPitch=eyes?2:9;footZoom=3.65f;
        }
    }
    void HallHud(){
        Vector3 aim=tourDone?ExpoGate:platform;
        bool around=false;
        if(!InHall(foot))aim=ExpoApproach(out around);
        var delta=Flat(aim-foot);
        float angle=Mathf.DeltaAngle(lookYaw,Yaw(delta));
        string dir=Mathf.Abs(angle)>130?"后方":angle>30?"右侧":angle< -30?"左侧":"前方";
        string goal=around?"绕过车头":InHall(foot)?(tourDone?"5 号馆出口":"观光车"):"新会展 5 号馆";
        string line=goal+"    "+dir+"    "+delta.magnitude.ToString("0")+" m";
        if(!InHall(foot)&&delta.magnitude<4&&!around)line="5 号馆开放   /   沿红毯进馆";
        if(AtPlatform())line=tourDone?"沿红毯出馆   /   E  再乘一圈":"锦江漫游   /   E  双人乘车";
        if(touring)line="锦江漫游   /   "+Mathf.RoundToInt(100*tourDistance/TourLength)+"%   T 换人   C 视角";
        RectFill(24,106,334,38,Ink);
        TextAt(41,110,line,16,Gold);
    }
}
