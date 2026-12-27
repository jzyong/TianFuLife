using System.Collections;
using UnityEngine;

public partial class Chengdu {
    IEnumerator CrossingRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        yield return CrossingViews(dir);
        Application.Quit();
    }
    // Exercise one continuous visit, including a real bay exit and return.
    // Do not step world traffic inside the tight walking loop. The crossing
    // phases still tick at 50 Hz, including the wait for the next full green.
    bool StationTrip(){
        StartAt(1);Leave();if(!walking)return false;
        var home=foot;
        float metres=0;int switches=0;
        bool Go(Vector3 target){
            int stalled=0;
            for(int i=0;i<12000&&Flat(target-foot).sqrMagnitude>.007f;i++){
                var old=foot;
                inputStep=Flat(target-foot).normalized*(walkKid?1.344f:1.68f);
                WalkTick(.02f);s.clock+=.02f;
                float step=Flat(foot-old).magnitude;metres+=step;
                stalled=step<.00001f?stalled+1:0;
                if(stalled>15)break;
            }
            inputStep=footVelocity=Vector3.zero;
            if(Flat(target-foot).magnitude<.1f&&Flat(foot-partner).magnitude<1.71f)return true;
            Debug.Log($"KERB missed {foot} second {partner} aim {target}");return false;
        }
        bool Cross(Vector3 end){
            s.clock+=Mathf.Repeat(17-s.clock,65)+.01f;
            return Go(end)&&WalkSeconds(3)>0;
        }
        var d=System.Array.Find(wanDoors,v=>v.code=="D");
        var front=home+Q(s.yaw)*Vector3.forward*3.52f;
        var porch=d.At(6.96f,0,-11);
        var start=mouths[7].At(-194,1.27f);
        var near=mouths[7].At(2.9f,1.93f);
        var far=mouths[6].At(2.9f,1.93f);
        var stop=restStops[1];var entry=stop.p+stop.f*1.53f;
        bool ok=Go(front)&&Go(porch)&&Go(XZ(79.3f,390))&&Go(start)&&Go(near)&&Cross(far)&&Go(entry)&&TakeSeat();
        if(ok){
            for(int i=0;i<94;i++)WalkTick(.02f);
            Dress(true);if(walkKid)switches++;
            TakeSeat();for(int i=0;i<94;i++)WalkTick(.02f);
            ok=Go(far)&&Cross(near)&&Go(start)&&Go(XZ(79.3f,390))&&Go(porch)&&Go(front)&&Go(home);
        }
        if(ok)Board();
        bool boarded=!walking;
        Debug.Log($"KERB outing {ok} switch {switches} boarded {boarded} metres {metres:F2}");
        if(walking)EndPair();
        return ok&&boarded;
    }
    IEnumerator CrossingViews(string dir){
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        if(walking)EndPair();
        if(mode!=0)Switch(0);
        SelectCar(0);s.basement=false;s.sky=0;s.p=P(66,.04f,165);s.yaw=90;Sync();Quality(2);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<40;i++)Stream(Interchange,true);
        Physics.SyncTransforms();LightPreset();
        int phases=0;
        for(int j=0;j<650;j++){
            s.clock=j*.1f;UpdateSignal();
            bool safe=true;
            for(int i=0;i<4;i++){
                bool walk=WalkSeconds(i)>0;
                var a=approaches[i];int phase=LegPhase(i>=2);
                if(walk&&(phase!=0||LegPhase(i<2)!=2))safe=false;
                for(int k=4*i;k<4*i+4;k++)safe&=walkLeds[k].activeSelf==(k%2==(walk?1:0));
                safe&=signals[a.index+phase].sharedMaterial==Mat(phase==0?"ff2821!":phase==1?"ff9a13!":"22ff83!");
            }
            if(safe)phases++;
        }
        int ramps=0,poles=0;
        foreach(var l in mouths){
            bool ok=true;
            for(int j=0;j<=18;j++){
                float x=j*.1f;
                var p=l.At(2.89f,x);
                ok&=CanStand(p,false)&&Mathf.Abs(WalkingHeight(p,false)-Ramp(2.89f,x))<.006f;
            }
            if(ok)ramps++;
        }
        foreach(var p in pedBases)if(!CanStand(p,false)&&StreetHit(CarAt(p,0)))poles++;
        Debug.Log($"KERB seams {joinedBends} corners {filletCount} ramps {ramps} poles {poles} phases {phases}");
        IEnumerator Shot(string name,Vector3 eye,Vector3 target,float lens){
            cam.transform.position=eye;cam.transform.LookAt(target);cam.fieldOfView=lens;
            yield return Capture(dir,name);
        }
        s.clock=0;UpdateSignal();
        yield return Shot("intersect",P(78,51,135),P(102,0,173),62);
        yield return Shot("kerb",P(77.1f,1.42f,160.24f),P(81,.3f,163.07f),63);
        yield return Shot("crossEye",P(78,1.63f,160.94f),P(78,1.44f,184),62);
        yield return Shot("highStreet",P(121,2.4f,121),P(109,2,184),48);
        yield return Shot("survey",P(102,71,172.99f),P(102,0,173),51);
        yield return Shot("turning",P(82,2.3f,154.5f),P(93,1.88f,174),66);
        s.sky=3;s.clock=24;UpdateSignal();LightPreset();
        yield return Shot("pedNight",P(81.65f,1.42f,170.1f),P(80.9f,2.1f,161),47);
        s.sky=0;LightPreset();
        // Start on each of the eight landings. Use the normal WALK speed
        // (including the child's shorter stride), acceleration and follow path.
        int pairs=0;float longest=0;float margin=100;
        for(int mouth=0;mouth<8;mouth++)for(int child=0;child<2;child++){
            int i=mouth/2;
            s.clock=i<2?52:17;UpdateSignal();
            var start=mouths[mouth].At(2.9f,1.93f);
            var goal=mouths[mouth^1].At(2.9f,2.01f);
            var axis=(goal-start).normalized;
            foot=start+Vector3.up*WalkingHeight(start,false);footBelow=false;
            walking=true;eyes=false;walkYaw=lookYaw=Yaw(axis);stride=walkPhase=stairOffset=0;
            inputStep=footVelocity=Vector3.zero;
            var second=foot-axis*.94f;second.y=WalkingHeight(second,false);
            StartPair(child==1,second);
            int ticks=0;float remaining=WalkSeconds(i);
            bool clear=CanStand(start,false)&&CanStand(second,false);
            while(ticks<1440&&Flat(goal-foot).sqrMagnitude>.01f){
                inputStep=axis*(child==1?1.344f:1.68f);
                WalkTick(.02f);s.clock+=.02f;ticks++;
                if(mouth==0&&child==1&&ticks==136){
                    inspecting=hideHud=false;lookPitch=14;lookYaw+=33;footZoom=3.91f;cameraArm=-1;WalkCamera();
                    yield return Capture(dir,"walkLight");
                    inspecting=hideHud=true;
                }
            }
            bool ok=clear&&Flat(goal-foot).magnitude<.12f&&WalkSeconds(i)>0&&Flat(partner-foot).magnitude<1.2f&&partner.y>.074f;
            if(ok)pairs++;else Debug.Log($"KERB blocked {mouth} kid {child} foot {foot} mate {partner} goal {goal}");
            longest=Mathf.Max(longest,ticks*.02f);margin=Mathf.Min(margin,remaining-ticks*.02f);
            inputStep=footVelocity=Vector3.zero;EndPair();
        }
        Debug.Log($"KERB pairs {pairs} longest {longest:F2} margin {margin:F2}");
        int seatedPairs=0;
        foreach(var bench in restStops){
            var entry=bench.p+bench.f*4.79f;
            foot=entry;footBelow=false;walking=true;eyes=false;
            walkYaw=Yaw(-bench.f);walkPhase=stride=0;
            StartPair(false,entry+bench.f*.91f);
            inputStep=-bench.f*1.68f;
            for(int j=0;j<105;j++)WalkTick(.02f);
            if(TakeSeat()){
                for(int j=0;j<90;j++)WalkTick(.02f);
                WalkCamera();
                bool ok=seated&&seatSite>=0&&cameraArm>2.2f&&Flat(avatar.root.position-bench.p).magnitude<.63f;
                if(seatSite==0){
                    inspecting=hideHud=false;yield return Capture(dir,"rest");
                    inspecting=hideHud=true;
                    yield return Shot("bench",bench.p+bench.f*4.6f+bench.r*2.25f+Vector3.up*1.4f,bench.p+Vector3.up*1.29f,46);
                    s.sky=3;LightPreset();
                    yield return Shot("lantern",bench.p+bench.f*6.41f-bench.r*3.25f+Vector3.up*1.65f,bench.p+Vector3.up*1.22f,46);
                    s.sky=0;LightPreset();
                }
                Dress(true);TakeSeat();for(int j=0;j<90;j++)WalkTick(.02f);
                if(ok&&walkKid&&!seated&&CanStand(foot,false)&&CanStand(partner,false))seatedPairs++;
                else Debug.Log($"KERB seat error {seatSite} camera {cameraArm} state {ok} at {foot}");
            }else Debug.Log($"KERB approach failed {foot} partner {partner}");
            EndPair();
        }
        Debug.Log($"KERB seats {seatedPairs}");
        StationTrip();
        Debug.Log("KERB COMPLETE");
    }
}
