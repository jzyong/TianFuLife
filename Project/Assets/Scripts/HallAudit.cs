using UnityEngine;
using System.Collections;

public partial class Chengdu {
    IEnumerator HallRun(string dir){
        System.IO.Directory.CreateDirectory(dir);yield return HallViews(dir);Application.Quit();
    }
    IEnumerator HallViews(string dir){
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        if(walking)EndPair();if(mode!=0)Switch(0);
        StartAt(12);s.sky=0;Quality(2);
        foreach(var car in job.agents)car.t.position=car.cachedPosition=P(0,-90,0);
        for(int i=0;i<56;i++)Stream(platform,true);
        Physics.SyncTransforms();LightPreset();ExhibitionView(platform);
        IEnumerator Shot(string name,Vector3 eye,Vector3 aim,float fov){
            cam.transform.position=eye;cam.transform.LookAt(aim);cam.fieldOfView=fov;
            yield return Capture(dir,name);
        }
        IEnumerator WalkShot(string name,float angle,float pitch,bool hud=false){
            lookYaw=angle;lookPitch=pitch;cameraArm=-1;WalkCamera();
            if(hud)inspecting=hideHud=false;
            yield return Capture(dir,name);
            inspecting=hideHud=true;
        }
        bool Go(Vector3 p){
            if(!walking)return false;
            for(int i=0;i<2200&&Flat(p-foot).sqrMagnitude>.003f;i++){
                inputStep=Flat(p-foot).normalized*2.5f;WalkTick(.02f);
            }
            inputStep=footVelocity=Vector3.zero;
            bool ok=Flat(p-foot).sqrMagnitude<.02f;
            if(!ok)Debug.Log($"HALL blocked {foot} goal {p} buddy {partner}");
            return ok;
        }
        bool gate=CanStand(hallOrigin,false)&&StreetHit(CarAt(hallOrigin,90))&&
            !CanStand(Hall(.03f,0,3.2f),false)&&!CanStand(TourPoint(0),false);
        Leave();var start=foot;var nose=ExpoApproach(out bool detour);
        bool arrive=Go(nose)&&Go(XZ(-2108,7084))&&Go(ExpoGate)&&Go(Hall(6,0,0))&&InHall(partner);
        yield return WalkShot("hallEntry",106,-7);
        bool ready=Go(platform)&&AtPlatform();
        yield return WalkShot("hallBoard",115,-2,true);
        Debug.Log($"HALL portal {gate} enter {arrive} platform {ready} pos {foot} buddy {partner}");
        bool startRide=StartTour();
        bool loop=startRide;
        float minArm=10;
        int cameraSamples=0;
        bool insideRail=!CanStand(TourPoint(100),false)&&!CanStand(TourPoint(263),false);
        bool clearLens=!CameraObstacle(TourPoint(100)+Vector3.up*1.32f);
        Debug.Log($"HALL rail {insideRail} sight {clearLens}");
        float gap=0,error=0,step=0;
        for(int i=0;i<4160&&touring;i++){
            var last=tourCar.position;
            s.clock+=.02f;WalkTick(.02f);
            step=Mathf.Max(step,Vector3.Distance(tourCar.position,last));
            if(i>220&&i<3840){
                gap=Mathf.Max(gap,Vector3.Distance(foot,partner));
                error=Mathf.Max(error,Mathf.Abs(Vector3.Distance(foot,partner)-.916f));
                loop&=InHall(foot)&&InHall(partner);
            }
            if(i>220&&i<3790&&i%25==0&&!eyes){
                lookYaw=tourHeading+Mathf.Repeat(i*9.13f,360);
                lookPitch=12;cameraArm=-1;WalkCamera();
                minArm=Mathf.Min(cameraArm,minArm);cameraSamples++;
            }
            if(i==469)yield return WalkShot("hallTram",tourHeading-123,11);
            if(i==850){
                Dress(true);eyes=true;WalkCamera();
                yield return WalkShot("hallWindow",tourHeading+42,-3,true);
                eyes=false;avatar.Visible(true);
            }
            if(i==1195)yield return WalkShot("hallSpan",tourHeading+63,15);
            if(i==1570)yield return WalkShot("hallTowers",tourHeading+51,10);
            if(i==2590){s.sky=3;LightPreset();yield return WalkShot("hallNight",tourHeading-137,8);}
            if(i==3140)yield return WalkShot("hallLeaf",tourHeading+65,9);
        }
        Debug.Log($"HALL camera {cameraSamples} arm {minArm:F3}");
        bool stopped=tourDone&&!touring&&walkKid&&Flat(tourCar.position-TourPoint(0)).magnitude<.03f;
        bool back=stopped&&Go(Hall(6,0,0))&&Go(ExpoGate)&&Go(XZ(-2108,7084))&&Go(nose)&&Go(start);
        if(back)Board();
        Debug.Log($"HALL loop {loop} gap {gap:F3} error {error:F4} step {step:F4} stopped {stopped} exit {back} boarded {!walking}");
        if(walking)EndPair();
        yield return Shot("hallCloud",Hall(6,10,-18),Hall(59,4,8),58);
        s.sky=0;LightPreset();
        yield return Shot("hallArc",Hall(54,9,12),Hall(99,4,0),58);
        yield return Shot("hallFace",Hall(-28,1.67f,5),Hall(1,4,0),47);
        // Re-enter with the child leading, then reset before the first bend.
        Leave();
        Dress(true);
        bool restart=Go(nose)&&Go(XZ(-2108,7084))&&Go(ExpoGate)&&Go(platform)&&StartTour();
        for(int i=0;i<450&&touring;i++)WalkTick(.02f);
        restart&=touring&&tourDistance>8&&walkKid;
        EndPair();
        bool reset=!walking&&!touring&&!tourDone&&tourDistance==0&&Flat(tourCar.position-TourPoint(0)).sqrMagnitude<.0001f;
        Debug.Log($"HALL restart {restart} reset {reset}");
        Debug.Log("HALL COMPLETE");
    }
}
