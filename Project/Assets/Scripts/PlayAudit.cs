using UnityEngine;
using System.Collections;
public partial class Chengdu {
    IEnumerator PlayRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        yield return PlayViews(dir);
        Application.Quit();
    }
    IEnumerator PlayViews(string dir){
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        if(walking)EndPair();
        if(mode!=0)Switch(0);
        StartAt(0);s.sky=0;Quality(2);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<56;i++)Stream(playOrigin,true);
        Physics.SyncTransforms();LightPreset();
        IEnumerator Shot(string name,Vector3 eye,Vector3 centre,float lens=49){
            cam.transform.position=eye;cam.transform.LookAt(centre);cam.fieldOfView=lens;
            yield return Capture(dir,name);
        }
        yield return Shot("playPlan",Pad(0,39,-9),Pad(-2,0,-9),54);
        yield return Shot("playGarden",Pad(6.14f,1.62f,-6.31f),Pad(-.17f,1.17f,0),41);
        yield return Shot("playPath",P(-24.17f,1.52f,36.73f),Pad(-.16f,1.5f,0),42);
        int sits=0;
        foreach(var bench in gardenSeats){
            foot=bench.p+bench.f*1.47f;foot.y=WalkingHeight(foot,false);walking=true;footBelow=false;eyes=false;
            walkYaw=lookYaw=Yaw(-bench.f);StartPair(false,foot+bench.r*.99f);
            if(CanStand(foot,false)&&CanStand(partner,false)&&TakeSeat()){
                for(int i=0;i<95;i++)WalkTick(.02f);
                WalkCamera();
                Debug.Log($"SPROUT bench {seatSite} arm {cameraArm:F2}");
                if(seatSite==4||seatSite==7)yield return Capture(dir,seatSite==4?"playTea":"playRest");
                bool ok=seated&&cameraArm>1.6f;Dress(true);TakeSeat();
                for(int i=0;i<95;i++)WalkTick(.02f);
                if(ok&&walkKid&&CanStand(foot,false)&&CanStand(partner,false))sits++;
            }
            EndPair();
        }
        Debug.Log($"SPROUT seating {sits}");
        int cases=0;float tightest=10;
        for(int a=0;a<8;a++)for(int role=0;role<2;role++){
            foot=Pad(-3.84f,matY,0);walking=true;footBelow=false;eyes=false;
            StartPair(role==1,foot+Q(a*45)*Vector3.forward*.91f);
            float closest=10;
            bool pass=StartSlide()&&riding;
            for(int j=0;j<560&&riding;j++){
                WalkTick(.02f);s.clock+=.02f;
                closest=Mathf.Min(closest,Flat(foot-partner).magnitude);
                pass&=CanStand(walkers[0].root.position,false);
                if(j==202||j==352)Dress(!walkKid);
            }
            tightest=Mathf.Min(tightest,closest);
            if(pass&&closest>.56f&&!riding&&CanStand(foot,false)&&CanStand(partner,false))cases++;
            else Debug.Log($"SPROUT blocked {a} {role} gap {closest:F2}");
            EndPair();
        }
        Debug.Log($"SPROUT approaches {cases} gap {tightest:F2}");
        bool blocked=!CanStand(playOrigin,false)&&!CanStand(Pad(2.53f,matY,0),false)&&StreetHit(CarAt(Pad(-3,0,2),0));
        Debug.Log($"SPROUT equipment {blocked}");
        StartAt(0);Leave();
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        float metres=0;
        bool Go(float x,float z){
            Vector3 p=XZ(x,z);
            int stopped=0;
            for(int i=0;i<4900&&Flat(foot-p).sqrMagnitude>.004f;i++){
                var last=foot;
                inputStep=Flat(p-foot).normalized*(walkKid?1.344f:1.68f);
                WalkTick(.02f);s.clock+=.02f;
                float d=(foot-last).magnitude;metres+=d;
                stopped=d<.00001f?stopped+1:0;
                if(stopped>12)break;
            }
            inputStep=footVelocity=Vector3.zero;
            if(Flat(foot-p).magnitude<.11f&&Flat(foot-partner).magnitude<1.7f)return true;
            Debug.Log($"SPROUT missed {foot} mate {partner} goal {p}");return false;
        }
        var home=foot;CycleGarden();
        float start=GardenDistance(out var aim,out _);
        bool guide=gardenGuide==1&&aim.z<0;
        lookYaw=-117;lookPitch=10;cameraArm=-1;footZoom=3.1f;WalkCamera();
        inspecting=hideHud=false;yield return Capture(dir,"playB1");inspecting=hideHud=true;
        float nearArm=cameraArm;lookYaw=0;cameraArm=-1;WalkCamera();
        Debug.Log($"SPROUT bay near {nearArm:F2} free {cameraArm:F2}");
        bool route=walking&&footBelow&&Go(home.x,2)&&Go(-66,2)&&Go(-66,20)&&Go(-25,20)&&Go(-25,32)&&Go(-25,37)&&Go(-23.58f,45)&&Go(-23,50)&&Go(-25.65f,54.5f)&&Go(-25.65f,57);
        if(!route){EndPair();foot=Pad(-3.62f,matY,0);walking=true;footBelow=false;eyes=false;StartPair(false,foot-Vector3.forward*.91f);}
        guide&=GardenDistance(out _,out _)<1;
        Dress(true);lookYaw=119;lookPitch=12;footZoom=4.15f;cameraArm=-1;WalkCamera();
        inspecting=hideHud=false;yield return Capture(dir,"playEntry");inspecting=hideHud=true;
        bool enter=StartSlide()&&riding;
        bool descent=false,step=false,swap=false;float maxStep=0,peak=0,minArm=10,gap=99;
        for(int i=0;i<670&&riding;i++){
            var prev=walkers[1].root.position;WalkTick(.02f);s.clock+=.02f;
            maxStep=Mathf.Max(maxStep,(walkers[1].root.position-prev).magnitude);
            peak=Mathf.Max(peak,runSpeed);
            WalkCamera();
            minArm=Mathf.Min(minArm,cameraArm);gap=Mathf.Min(gap,(foot-partner).magnitude);
            if(i==193){step=foot.y>.47f;yield return Capture(dir,"playClimb");}
            if(i==329){Dress(false);WalkCamera();swap=!walkKid&&partner.y>1;yield return Capture(dir,"playWatch");Dress(true);}
            if(!descent&&runX>=1.61f){
                descent=true;
                yield return Capture(dir,"playRide");
                yield return Shot("playSide",Pad(2.67f,1.04f,-3.7f),Pad(1.34f,1.21f,0),37);
            }
        }
        bool land=enter&&!riding&&CanStand(foot,false)&&CanStand(partner,false)&&(foot-partner).magnitude<1.21f;
        Debug.Log($"SPROUT ride {enter} steps {step} swap {swap} glide {descent} landed {land} jump {maxStep:F3} peak {peak:F2} time {rideTime:F2} arm {minArm:F2} gap {gap:F2}");
        s.sky=3;LightPreset();
        yield return Shot("playBlue",Pad(-5.92f,1.48f,-6.18f),Pad(.26f,1.32f,.32f),48);
        float wayBack=GardenDistance(out var dirBack,out _);
        guide&=gardenGuide==2&&dirBack.z<0;
        lookYaw=207;lookPitch=13;cameraArm=-1;WalkCamera();
        inspecting=hideHud=false;yield return Capture(dir,"playReturn");inspecting=hideHud=true;
        bool back=route&&land&&Go(-18,53.51f)&&Go(-22,51)&&Go(-23.58f,45)&&Go(-25,37)&&Go(-25,20)&&Go(-66,20)&&Go(-66,2)&&Go(home.x,2)&&Go(home.x,home.z)&&footBelow;
        guide&=GardenDistance(out _,out _)<1;
        if(back)Board();
        Debug.Log($"SPROUT guide {guide} out {start:F1} return {wayBack:F1} cleared {gardenGuide==0}");
        Debug.Log($"SPROUT B1 {route} back {back} boarded {!walking} metres {metres:F2}");
        if(walking)EndPair();
        Debug.Log("SPROUT COMPLETE");
    }
}
