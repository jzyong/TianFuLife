using System.Collections;
using System.IO;
using UnityEngine;

public partial class Chengdu {
    IEnumerator ReedRun(string dir){
        Directory.CreateDirectory(dir);
        inspecting=hideHud=tripTesting=true;Time.timeScale=0;
        Random.InitState(7531);StartAt(10);Quality(2);s.basement=false;
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        var p=XZ(-1696.82f,7396.75f);var f=XZ(.804f,-.595f).normalized;var n=Right(f);
        s.sky=0;Sync();
        for(int i=0;i<55;i++)Stream(p,true);
        LightPreset();exposure.fixedExposure.value=Daylight;
        IEnumerator Shot(string id,Vector3 from,Vector3 to,float lens=48){
            cam.transform.position=from;cam.transform.LookAt(to);cam.fieldOfView=lens;
            yield return Capture(dir,id);
        }
        var up=Vector3.up;
        yield return Shot("overview",p+up*45-n*25,p,62);
        yield return Shot("bank",p+n*2-f*8+up*1.6f,p-n*2+up*.65f,56);
        yield return Shot("edge",p-n*5+up*.84f+f*10,p+up*.59f,44);
        yield return Shot("bend",p-n*28+up*7-f*26,p+f*4,45);
        yield return RiverFrames();
        s.sky=1;LightPreset();exposure.fixedExposure.value=Daylight;
        yield return Shot("sunset",p+n*2+up*1.6f-f*4,p-n*7+f*4+up,55);
        s.sky=0;LightPreset();exposure.fixedExposure.value=Daylight;
        yield return Shot("wade",Roost-n*1.8f+up*.53f,Roost+up*.345f,32);
        int block=0,wet=0,traffic=0,edge=0,misses=0;
        for(int i=-236;i<=236;i++){
            float t=i*.25f;
            for(int j=-1;j<=1;j++){
                var mark=Strand(t)+Right(Strand(t+.1f)-Strand(t-.1f))*(.83f*j);
                if(!CanStand(mark,false)){if(block<4)Debug.Log($"REED blocked {t} {j} {mark}");block++;}
                if(WaterAt(mark))wet++;
                if(roadSurface.Hits(Foot(mark))){Debug.Log($"REED lane {t} {j}");traffic++;}
            }
            if(!WaterAt(BirdFlight((i+236)/472f)))misses++;
            if(!StreetHit(Foot(ReedPoint(t,-2)),null,true)||!StreetHit(CarAt(ReedPoint(t,-2),0)))edge++;
        }
        Debug.Log($"REED samples 1419 blocked {block} wet {wet} traffic {traffic} edge {edge} flight {misses}");
        Leave();var start=foot;
        lookYaw=Yaw(reedOrigin-foot);lookPitch=8;cameraArm=-1;WalkCamera();
        menu=0;inspecting=hideHud=false;yield return Capture(dir,"trailhead");
        inspecting=hideHud=true;
        float gap=0;
        bool Go(Vector3 aim){
            for(int j=0;j<4300&&Flat(aim-foot).sqrMagnitude>.003f;j++){
                inputStep=Flat(aim-foot).normalized*2.45f;WalkTick(.02f);s.clock+=.02f;
                gap=Mathf.Max(gap,Flat(foot-partner).magnitude);
                RiverBird(foot);
            }
            inputStep=footVelocity=Vector3.zero;
            if(Flat(aim-foot).magnitude<.15f)return true;
            Debug.Log($"REED stuck {foot} to {aim}");return false;
        }
        bool connect=Go(XZ(-1643,7315))&&Go(Strand(59));

        bool pass=connect;
        for(int j=58;j>=4&&pass;j--)pass=Go(Strand(j));
        bool launch=inFlight;
        if(launch){
            s.clock=flushedAt+1.032f;RiverBird(foot);var here=egret.position;
            yield return Shot("flight",here+f*3+n*2+up*.78f,here+up*.41f,24);
            s.clock+=CircleTime;RiverBird(foot);
        }
        RedrawMap();
        var waterColor=(Color32)ColorOf("175878");int filled=0;
        foreach(var color in mapPixels)if(color.Equals(waterColor))filled++;
        Debug.Log($"REED map water {filled}");
        int seats=0;
        for(int j=1;j>=0;j--){
            var seat=riverSeats[j];
            pass&=Go(seat.p+seat.f*1.64f);
            if(TakeSeat()){
                for(int k=0;k<86;k++)WalkTick(.02f);
                if(seatSite==strandSeatStart+j&&seatProgress==1)seats++;
                Dress(j==1);
                lookYaw=Yaw(seat.f)+36;lookPitch=10;cameraArm=-1;WalkCamera();
                if(j==1){
                    menu=0;inspecting=hideHud=false;
                    yield return Capture(dir,"rest");
                    inspecting=hideHud=true;
                }
                TakeSeat();for(int k=0;k<86;k++)WalkTick(.02f);
            }else Debug.Log($"REED seat miss {j} {foot} {partner}");
        }
        for(int j=-4;j>=-59&&pass;j--)pass=Go(Strand(j));
        Debug.Log($"REED walk connect {connect} through {pass} takeoff {launch} landed {!inFlight} benches {seats} gap {gap:F2}");
        ToggleReturn();bool back=pass&&Returning;
        for(int j=-58;j<=59&&back;j++)back=Go(Strand(j));
        back=back&&Go(XZ(-1643,7315))&&Go(start+Q(s.yaw)*Vector3.back*4.1f)&&Go(start);
        if(back)Board();
        Debug.Log($"REED return {back} boarded {!walking} gap {gap:F2}");
        s.sky=3;LightPreset();exposure.fixedExposure.value=Daylight;
        yield return Shot("blue",p+n*2+up*1.6f-f*13,p+f*9+up*.9f,48);
        RiverBird(XZ(0,0));
        Debug.Log($"REED release {!egret.gameObject.activeSelf}");
        Debug.Log("REED COMPLETE");Application.Quit();
    }
}
