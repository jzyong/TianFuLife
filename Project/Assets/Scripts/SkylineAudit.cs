using System.Collections;
using UnityEngine;

public partial class Chengdu {
    IEnumerator SkylineRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        yield return SkylineViews(dir);
        Application.Quit();
    }
    IEnumerator SkylineViews(string dir){
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        if(walking)EndPair();if(mode!=0)Switch(0);
        foreach(var car in job.agents)car.t.position=car.cachedPosition=P(0,-90,0);
        StartAt(12);s.sky=0;Quality(2);
        for(int i=0;i<60;i++)Stream(XZ(-1950,7110),true);
        Physics.SyncTransforms();LightPreset();
        IEnumerator Shot(string name,Vector3 eye,Vector3 aim,float fov){
            cam.transform.position=eye;cam.transform.LookAt(aim);cam.fieldOfView=fov;
            yield return Capture(dir,name);
        }
        yield return Shot("skyHall",P(-2550,304,7090),P(-2090,5,7080),53);
        yield return Shot("skyGate",P(-2143,1.63f,7090),P(-2080,11,7088),53);
        yield return Shot("skyDrive",P(-1762,1.62f,7102),P(-1789,14,7170),64);
        yield return Shot("skyRiver",P(-1540,17,7256),P(-1830,62,7110),40);
        int walls=0,miss=0,roads=0;
        void Check(Vector3 l,Vector3 r){
            var p=(l+r)*.5f;
            if(!solids.Hits(Foot(p))||CanStand(p,false)||!StreetHit(CarAt(p,0)))miss++;
            if(roadSurface.Hits(Foot(p)))roads++;
            walls++;
        }
        foreach(var row in Rows("Skyline")){
            var ring=System.Array.ConvertAll(row[3].Split(';'),Point);
            if(row[0]=="Expo"){
                for(int i=2;i<ring.Length;i++)Check(ring[i-2],ring[i]);
                if(row[2]=="0")Check(ring[0],ring[1]);
                if(row[2]=="16")Check(ring[ring.Length-1],ring[ring.Length-2]);
            }else for(int i=0;i<ring.Length;i++)Check(ring[i],ring[(i+1)%ring.Length]);
        }
        Debug.Log($"SKY walls {walls} misses {miss} streets {roads}");
        menu=6;inspecting=hideHud=false;
        yield return Capture(dir,"skyMenu");
        menu=2;
        yield return Capture(dir,"skyNav");
        menu=0;inspecting=hideHud=true;
        Debug.Log($"SKY bay {s.p} yaw {s.yaw}");
        Leave();
        var start=foot;
        bool WalkTo(Vector3 dest){
            if(!walking)return false;
            for(int i=0;i<1950&&Flat(dest-foot).sqrMagnitude>.006f;i++){
                inputStep=Flat(dest-foot).normalized*2.31f;WalkTick(.02f);
            }
            inputStep=footVelocity=Vector3.zero;
            return Flat(dest-foot).sqrMagnitude<.03f;
        }
        var nose=ExpoApproach(out bool detour);
        bool clear=detour&&WalkTo(nose)&&ExpoApproach(out _)==ExpoGate;
        Debug.Log($"SKY door {clear}");
        lookYaw=Yaw(ExpoGate-foot)-12;lookPitch=1;cameraArm=-1;WalkCamera();
        inspecting=hideHud=false;
        yield return Capture(dir,"skyGuide");
        inspecting=hideHud=true;
        bool plaza=clear&&WalkTo(XZ(-2108,7084));
        Debug.Log($"SKY plaza {foot} nose {nose}");
        lookYaw=67;lookPitch=-5;cameraArm=-1;WalkCamera();
        yield return Capture(dir,"skyPair");
        bool entrance=WalkTo(ExpoGate);
        if(walking)Dress(true);
        bool kid=walkKid;
        bool back=WalkTo(XZ(-2108,7084))&&WalkTo(nose)&&WalkTo(start);
        if(back)Board();
        Debug.Log($"SKY walk {plaza} gate {entrance} switch {kid} back {back} boarded {!walking} at {foot}");
        if(walking)EndPair();
        s.sky=1;LightPreset();
        yield return Shot("skySun",P(-1510,9,7392),P(-1601,6,7368),51);
        yield return Shot("skyBalcony",P(-1777,56,7053),P(-1814,68,7160),61);
        s.sky=3;LightPreset();
        yield return Shot("skyNight",P(-1540,17,7256),P(-1830,62,7110),40);
        yield return Shot("skyGlass",P(-2143,1.63f,7090),P(-2080,11,7088),53);
        Debug.Log("SKY COMPLETE");
    }
}
