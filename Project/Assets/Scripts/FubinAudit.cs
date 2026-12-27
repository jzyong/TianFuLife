using UnityEngine;
using System.Collections;
using System.IO;

public partial class Chengdu {
    IEnumerator FubinRun(string dir){
        Directory.CreateDirectory(dir);
        inspecting=hideHud=tripTesting=true;Time.timeScale=0;
        Random.InitState(7531);StartAt(10);Quality(2);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        s.sky=0;Sync();
        for(int i=0;i<55;i++)Stream(XZ(-1560,7500),true);
        LightPreset();exposure.fixedExposure.value=Daylight;
        IEnumerator Shot(string id,Vector3 from,Vector3 to,float lens=48){
            cam.transform.position=from;cam.transform.LookAt(to);cam.fieldOfView=lens;
            yield return Capture(dir,id);
        }
        yield return Shot("district",P(-1540,230,7480),P(-1540,0,7560),72);
        yield return Shot("bridge",P(-1594,13.76f,7379),P(-1578,10,7424),68);
        yield return Shot("terrace",P(-1558,12,7424),P(-1490,7,7449),54);
        yield return Shot("promenade",P(-1570,1.68f,7489),P(-1590,2.15f,7512),55);
        yield return Shot("garden",P(-1661,2.2f,7562),P(-1634,7.8f,7570),55);
        yield return Shot("houses",P(-1633,36,7489),P(-1595,8,7554),50);
        yield return RiverFrames();
        s.sky=1;LightPreset();exposure.fixedExposure.value=Daylight;
        yield return Shot("gold",P(-1648,10,7480),P(-1614,5,7560),45);
        s.sky=3;LightPreset();exposure.fixedExposure.value=Daylight;
        var bank=Right(QuayHeading(theatreStation));
        var up=Vector3.up;
        yield return Shot("theatre",stageMark+bank*6+up*2.1f,stageMark-bank*6+up*2.56f,46);
        yield return Shot("night",P(-1570,1.68f,7489),P(-1590,2.15f,7512),55);
        s.sky=0;LightPreset();exposure.fixedExposure.value=Daylight;
        int edge=0,leak=0,lane=0,bad=0;
        foreach(var h in eastHomes.Values){
            for(int j=1;j<h.ring.Length;j++){
                var a=h.ring[j-1];var end=h.ring[j];
                int len=Mathf.CeilToInt(Vector3.Distance(a,end)*2);
                for(int k=0;k<len;k++){
                    var point=Vector3.Lerp(a,end,(float)k/len);
                    edge++;
                    if(!eastWalls.Hits(Foot(point))||!StreetHit(Foot(point),null,true)||!StreetHit(CarAt(point,0)))leak++;
                    if(roadSurface.Hits(Foot(point)))lane++;
                }
            }
        }
        for(int k=0;k<=900;k++)for(int j=-1;j<=1;j++){
            float t=10+k*.5f;var p=NorthWalk(t)+Right(QuayHeading(t))*j*1.22f;
            if(WaterAt(p)||roadSurface.Hits(Foot(p))||!CanStand(p,false)){
                if(bad++<6)Debug.Log($"FUBIN block {t} {j} {p} road {roadSurface.Hits(Foot(p))} home {eastWalls.Hits(Foot(p))}");
            }
        }
        Debug.Log($"FUBIN houses {eastHomes.Count} wall {edge} leak {leak} road {lane} strip {bad} length {quayLength:F2}");
        var seat=watersideSeats[0];
        yield return Shot("shelter",seat.p-seat.f*11+seat.r*7+Vector3.up*2,seat.p+Vector3.up*1.7f,53);
        var q=NorthWalk(139);
        yield return Shot("lane",q+Vector3.up*1.69f,NorthWalk(123)+Vector3.up*2.11f,60);
        yield return Shot("porch",q+Vector3.up*1.92f-Right(QuayHeading(139))*1.67f,NorthWalk(128)+Right(QuayHeading(128))*6.5f+Vector3.up*3.49f,57);
        Leave();var start=foot;
        bool walk=walking;
        float max=0,total=0;
        void Go(Vector3 p){
            if(!walk)return;
            for(int k=0;k<1700&&Flat(foot-p).sqrMagnitude>.009f;k++){
                inputStep=Flat(p-foot).normalized*2.89f;var old=foot;WalkTick(.02f);s.clock+=.02f;
                total+=Flat(old-foot).magnitude;
                if((partner-foot).magnitude>2.6f&&max<2.6f)Debug.Log($"FUBIN lag {foot} {partner}");
                max=Mathf.Max(max,(partner-foot).magnitude);
            }
            if(Flat(foot-p).magnitude>.19f){
                Debug.Log($"FUBIN stuck {foot} want {p} at {total:F1}");walk=false;
            }
        }
        void Stop(){footVelocity=inputStep=Vector3.zero;}
        var approach=new[]{XZ(-1637,7252),XZ(-1637,7249),XZ(-1643,7249),XZ(-1662,7249),XZ(-1659,7223),XZ(-1659,7216),XZ(-1655,7184),XZ(-1653,7180),XZ(-1648,7180)};
        foreach(var p in approach)Go(p);
        foreach(var s0 in upperBridge)Go(s0.p);
        foreach(var p in bridgeSquare)Go(p);Go(NorthWalk(27));
        Debug.Log($"FUBIN link {walk} gap {max:F2}");
        int visited=0,cursor=28;
        for(int j=0;j<3;j++){
            if(j==1){
                for(;cursor<=theatreStation;cursor++)Go(NorthWalk(cursor));
                Go(stageMark);Stop();
                bool stage=walk&&ReadTale();
                for(int k=0;k<45;k++)WalkTick(.02f);
                cameraArm=-1;WalkCamera();
                inspecting=hideHud=false;
                yield return Capture(dir,"story");
                inspecting=hideHud=true;
                for(int k=0;k<760;k++)WalkTick(.02f);
                bool finished=storyTime<0;
                bool toggle=ReadTale()&&ReadTale()&&storyTime<0;
                ReadTale();Go(NorthWalk(theatreStation));
                Debug.Log($"FUBIN story {stage} end {finished} toggle {toggle} leave {storyTime<0}");
            }
            var bench=watersideSeats[j];
            int end=(int)ShelterAt(j);
            for(;cursor<=end;cursor++)Go(NorthWalk(cursor));
            var side=bench.p-bench.r*2.16f;
            Go(side-bench.f*2.15f);Go(side+bench.f*1.46f);Go(bench.p+bench.f*1.46f);Stop();
            if(walk&&TakeSeat()){
                for(int i=0;i<94;i++)WalkTick(.02f);
                if(seatSite==waterfrontStart+j&&seatProgress==1)visited++;
                Dress(!walkKid);
                lookYaw=Yaw(bench.f)+36;lookPitch=9;cameraArm=-1;WalkCamera();
                if(j==0){
                    menu=0;inspecting=hideHud=false;
                    yield return Capture(dir,"seated");
                    ShowRoute();FocusMap(XZ(-1585,7540),1.53f);yield return Capture(dir,"chart");CloseChart();
                    inspecting=hideHud=true;
                }
                TakeSeat();for(int i=0;i<94;i++)WalkTick(.02f);
            }else if(walk)Debug.Log($"FUBIN miss {j} {foot} {partner}");
            side=bench.p+bench.r*2.16f;
            Go(side+bench.f*1.46f);Go(side-bench.f*2.15f);Go(NorthWalk(end));
        }
        for(;cursor<=460;cursor++)Go(NorthWalk(cursor));
        Debug.Log($"FUBIN through {walk} seats {visited} gap {max:F2} metres {total:F1}");
        ToggleReturn();
        for(int k=459;k>=27;k--)Go(NorthWalk(k));
        for(int j=bridgeSquare.Length-1;j>=0;j--)Go(bridgeSquare[j]);
        for(int j=upperBridge.Length-1;j>=0;j--)Go(upperBridge[j].p);
        for(int j=approach.Length-1;j>=0;j--)Go(approach[j]);
        Go(start);Stop();
        if(walk)Board();
        Debug.Log($"FUBIN back {walk} car {!walking} gap {max:F2} metres {total:F1}");
        Debug.Log("FUBIN COMPLETE");Application.Quit();
    }
}
