using System.Collections;
using System.Linq;
using UnityEngine;

public partial class Chengdu {
    IEnumerator ReadingRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        tripTesting=true;Time.timeScale=0;Physics.SyncTransforms();
        yield return ReadingViews(dir);
        yield return BayAudit(dir);
        Application.Quit();
    }
    IEnumerator ReadingViews(string dir){
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        if(walking)EndPair();
        if(mode!=0)Switch(0);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        StartAt(9);s.sky=0;Quality(2);LightPreset();
        for(int k=0;k<65;k++)Stream(BookOrigin,true);
        bool blocked=StreetHit(CarAt(BookPoint(6,0,-20),Yaw(BookAxis)))&&
            !CanStand(BookPoint(5.6f,-.92f,-3.2f),false)&&!CanStand(BookPoint(.11f,-.92f,2),false);
        Leave();
        bool Go(Vector3 p){
            if(!walking)return false;
            int stalled=0;
            for(int k=0;k<4000&&Flat(foot-p).sqrMagnitude>.0025f;k++){
                var before=foot;inputStep=Flat(p-foot).normalized*2.22f;WalkTick(.02f);
                stalled=(foot-before).sqrMagnitude<.000001f?stalled+1:0;if(stalled>20)break;
            }
            footVelocity=inputStep=Vector3.zero;
            if(Flat(foot-p).sqrMagnitude<.01f)return true;
            Debug.Log($"READ blocked {foot} local {RoomSpace(foot)} toward {p} partner {RoomSpace(partner)}");return false;
        }
        bool Walk(float x,float z)=>Go(BookPoint(x,0,z));
        Debug.Log($"READ start {s.p} pos {foot} yaw {s.yaw} exit {walking}");
        var exit=s.p+Q(s.yaw)*XZ(-1.69f,-3.21f);
        bool path=Go(exit)&&Go(plazaRoute[1])&&Go(plazaRoute[2])&&Go(plazaRoute[3])&&Go(XZ(-1963,-10898))&&Walk(6,-22);
        Debug.Log($"READ plaza {path} partner {RoomSpace(partner)}");
        if(!path){Debug.LogError("READ failed to reach south door");yield break;}
        bool gallery=Walk(6,-17.66f)&&Walk(3.21f,-17.66f)&&Walk(3.21f,-13.33f)&&Walk(5.76f,-13.33f);
        float high=foot.y;
        bool entered=gallery&&Walk(5.76f,-9.68f)&&Walk(3.64f,-9.68f)&&Walk(3.64f,.64f);
        Debug.Log($"READ hall {entered} landing {high:F3} floor {foot.y:F3} partner {RoomSpace(partner)}");
        bool paired=entered&&InLibrary(partner)&&Mathf.Abs(partner.y-ReadingFloor)<.01f;
        if(walking){
            lookYaw=Yaw(BookAxis)+14;lookPitch=7;footZoom=3.55f;cameraArm=-1;eyes=false;WalkCamera();
            hideHud=false;yield return Capture(dir,"bookPair");hideHud=true;
        }
        bool camera=CameraObstacle(BookPoint(5.55f,-.52f,-3))&&!CameraObstacle(BookPoint(5.55f,1.56f,-3))&&CameraObstacle(BookPoint(3.4f,2.75f,0));
        bool forum=Walk(3.64f,10.85f)&&Walk(6,10.85f)&&Walk(6,11.45f)&&TakeSeat();
        if(forum){
            for(int i=0;i<90;i++)WalkTick(.02f);
            WalkCamera();yield return Capture(dir,"forumSeats");
            var kid=buddy.root.position;
            Dress(true);eyes=true;avatar.Visible(false);lookYaw=Yaw(BookAxis)+197;
            WalkCamera();yield return Capture(dir,"forumEyes");
            bool swapped=avatar.root.position==kid&&walkKid;
            eyes=false;avatar.Visible(true);Dress(false);TakeSeat();
            for(int i=0;i<90;i++)WalkTick(.02f);
            forum=swapped&&!seated&&seatProgress==0&&CanStand(foot,false)&&CanStand(partner,false);
        }
        Debug.Log($"READ sit {forum}");
        bool around=Walk(10.62f,10.85f)&&Walk(10.62f,-6.96f);
        if(walking)Dress(true);
        bool ret=around&&Walk(10.62f,10.85f)&&Walk(3.64f,10.85f)&&Walk(3.64f,-9.68f)&&Walk(5.76f,-9.68f)&&
             Walk(5.76f,-13.33f)&&Walk(3.21f,-13.33f)&&Walk(3.21f,-17.66f)&&Walk(6,-17.66f)&&Walk(6,-22);
        Debug.Log($"READ visit barriers {blocked} pair {paired} camera {camera} corridor {around} return {ret} switched {walkKid} companion {RoomSpace(partner)}");
        bool returned=ret&&Go(XZ(-1963,-10898))&&Go(plazaRoute[3])&&Go(plazaRoute[2])&&Go(plazaRoute[1])&&Go(exit)
            &&Go(s.p+Q(s.yaw)*XZ(-1.66f,0));
        Board();
        Debug.Log($"READ roundtrip {returned} board {!walking}");
        if(walking)EndPair();
        void View(float x,float y,float z,float tx,float ty,float tz,float lens){
            cam.transform.position=BookPoint(x,y,z);cam.transform.LookAt(BookPoint(tx,ty,tz));cam.fieldOfView=lens;
            cam.nearClipPlane=.045f;exposure.fixedExposure.value=Daylight;
        }
        View(6,1.5f,-25.43f,5.6f,1.92f,-15,59);yield return Capture(dir,"readingEntry");
        View(3.31f,1.69f,-17.43f,6.51f,1.45f,-13.64f,62);yield return Capture(dir,"exhibit");
        View(4.68f,1.81f,-11.24f,3.18f,.84f,.84f,64);yield return Capture(dir,"readingHall");
        View(3.35f,.58f,7.74f,5.81f,2.5f,16.6f,68);yield return Capture(dir,"forum");
        View(10.66f,.61f,-6.6f,10.3f,.58f,5.2f,61);yield return Capture(dir,"bookAisle");
        View(3.58f,.57f,-3.31f,.88f,.38f,.71f,64);yield return Capture(dir,"lakeCafe");
        bool reflect=mirrorWater&&mirrorWater.enabled&&mirrorWater.transform.position.z<0;
        Quality(0);WaterfrontView();
        bool low=mirrorWater&&!mirrorWater.enabled;
        Quality(2);WaterfrontView();
        Debug.Log($"READ reflection {reflect} lowOff {low}");
        View(1.82f,.168f,-2.89f,.928f,-.136f,-2.58f,47);yield return Capture(dir,"page");
        View(1.81f,.16f,-1.11f,.08f,-.11f,-.376f,56);yield return Capture(dir,"lakeGlass");
        var old=fishVerts[0];s.clock+=.45f;LakeLife(cam.transform.position);
        Debug.Log($"READ fish {shoal.vertexCount} animated {(fishVerts[0]-old).sqrMagnitude>.000001f} fixtures {libraryFixtures.Count}");
        View(3.44f,.72f,-6.63f,4.8f,.62f,2.99f,67);yield return Capture(dir,"readingDay");
        for(int k=0;k<24;k++)yield return null;
        var stamp=Time.realtimeSinceStartupAsDouble;
        for(int i=0;i<150;i++){
            float t=i/149f;
            s.clock+=1f/60;
            View(3.47f,.656f,-5.6f+12*t,3.42f-3.17f*Mathf.Sin(t*Mathf.PI),.55f,-.1f+8*t,64);
            yield return null;
        }
        Debug.Log($"READ glide 150 frames fps {150/(Time.realtimeSinceStartupAsDouble-stamp):F2}");
        s.sky=3;LightPreset();
        View(3.44f,.72f,-6.63f,4.8f,.62f,2.99f,67);yield return Capture(dir,"readingBlue");
        s.sky=0;LightPreset();exposure.fixedExposure.value=Daylight;
        Debug.Log("READ COMPLETE");
    }
}
