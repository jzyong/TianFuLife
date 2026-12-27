using System.Collections;
using System.Linq;
using UnityEngine;

public partial class Chengdu {
    bool tripTesting;
    IEnumerator TripsRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        tripTesting=true;Time.timeScale=0;Physics.SyncTransforms();
        yield return TripViews(dir);
        yield return GardenStreetViews(dir);
        yield return MarketWalk(dir);
        Application.Quit();
    }
    IEnumerator TripViews(string dir){
        float time=Time.timeScale;Time.timeScale=0;
        bool saved=tripTesting,wasInspecting=inspecting,hud=hideHud;
        tripTesting=true;inspecting=hideHud=false;
        Random.InitState(167);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        SelectCar(0);Navigate(3);
        float remaining=Remaining();
        for(int k=0;k<130;k++)Drive(.02f);
        ShowRoute();
        Debug.Log($"TRIP chart {menu==5&&remaining>9000&&Remaining()<remaining} distance {remaining:F1} now {Remaining():F1}");
        yield return Capture(dir,"chart");
        menu=6;yield return Capture(dir,"startMenu");
        int spawned=0,pairs=0;
        for(int k=0;k<Places.Length;k++){
            StartAt(k);
            bool ready=k==0?garage:!garage&&s.parked&&s.destination==k&&!StreetHit(CarAt(s.p,s.yaw));
            if(ready)spawned++;
            Leave();
            if(walking){
                if(!adultSeat.gameObject.activeSelf&&!juniorSeat.gameObject.activeSelf&&buddy.root.gameObject.activeSelf)pairs++;
                Board();
            }
            Debug.Log($"TRIP born {k} ready {ready} board {!walking} pair {pairs}");
        }
        Debug.Log($"TRIP starts {spawned} pairs {pairs} water {waterLampSkips} poles {placedPoles} cuts {streets.Count(r=>r.cutIn>0||r.cutOut>0)}");
        StartAt(0);s.basement=false;s.p=P(-88,.04f,-2.35f);s.yaw=90;Sync();Leave();
        if(walking){
            bool Go(Vector3 dest){
                for(int i=0;i<1000&&Flat(dest-foot).sqrMagnitude>.004f;i++){
                    inputStep=Flat(dest-foot).normalized*2.02f;WalkTick(.02f);
                }
                footVelocity=inputStep=Vector3.zero;
                return Flat(dest-foot).sqrMagnitude<.02f;
            }
            bool front=Go(XZ(-88,1.91f))&&Go(XZ(-107.39f,1.91f))&&Go(Shop(-12,-3.61f));
            float distance=(foot-partner).magnitude;
            lookYaw=walkYaw-142;lookPitch=8;cameraArm=-1;footZoom=3.83f;WalkCamera();
            yield return Capture(dir,"together");
            bool shop=Go(Shop(-12,3.32f))&&InMarket(partner);
            var previous=partner;var player=foot;Dress(true);
            bool swap=walkKid&&foot==previous&&partner==player;
            bool back=Go(Shop(-12,-3.61f))&&Go(XZ(-107.39f,1.91f))&&Go(XZ(-88,1.91f))&&Go(XZ(-88,-.77f));
            float gap=(foot-partner).magnitude;
            Board();
            Debug.Log($"TRIP family outside {front} gap {distance:F2} shop {shop} swap {swap} return {back} gap {gap:F2} boarded {!walking&&!buddy.root.gameObject.activeSelf}");
            if(walking)EndPair();
        }
        SelectCar(0);s.basement=false;s.p=P(-95,.04f,12);s.yaw=-5;s.speed=14;RefreshRoad(true);Sync();LightPreset();
        for(int k=0;k<20;k++)Stream(s.p,true);
        Debug.Log($"TRIP speed {road} limit {speedLimit} warning {speeding}");
        yield return Capture(dir,"speedAlert");
        s.speed=0;Navigate(1);yield return Capture(dir,"routeHud");
        inspecting=hideHud=true;
        cam.transform.position=P(89,32,139);cam.transform.LookAt(Interchange);cam.fieldOfView=48;
        yield return Capture(dir,"lines");
        var fleet=job.agents.Last();
        var trafficRoot=Root("Traffic preview",city);
        for(int k=1;k<=5;k++){
            SetFleet(fleet,k);
            var v=Instantiate(fleet.fleet[k],trafficRoot,false);
            v.transform.SetPositionAndRotation(Interchange+P((k-3)*3.47f,.06f,0),Q(193));
        }
        cam.transform.position=Interchange+P(5,4.6f,-14);cam.transform.LookAt(Interchange+P(.1f,1.12f,0));cam.fieldOfView=47;
        yield return Capture(dir,"services");Destroy(trafficRoot.gameObject);
        Debug.Log($"TRIP fleet {fleet.fleet.Skip(1).Count(x=>x)}");
        AuditPass();SelectCar(0);
        inspecting=wasInspecting;hideHud=hud;tripTesting=saved;Time.timeScale=time;
    }
    void AuditPass(){
        var slow=job.agents[0];var other=job.agents[1];
        SelectCar(0);s.basement=false;s.pilot=true;s.destination=1;
        foreach(var edge in streets){
            if(!edge.one||edge.count<2||edge.limit<50||(edge.b-edge.a).magnitude<180)continue;
            var f=edge.Dir;var r=Right(f);var origin=edge.a+f*24+r*edge.outer;
            s.speed=10;s.p=origin+Vector3.up*.04f;s.yaw=Yaw(f);
            s.route.Clear();s.route.Add(origin+f*140);
            slow.actual=3;slow.cachedForward=f;slow.cachedPosition=origin+f*28;slow.hull=Sedan(slow.cachedPosition,s.yaw);
            other.cachedPosition=origin-r*edge.pitch+f*4;
            bool refused=!PlanPass(origin,edge);
            other.cachedPosition=P(0,-90,0);
            if(!PlanPass(origin,edge))continue;
            bool clear=true;float side=0;
            for(int i=0;i<700&&s.passNodes>0;i++){
                slow.cachedPosition+=f*.06f;slow.hull=Sedan(slow.cachedPosition,Yaw(f));
                Drive(.02f);side=Mathf.Max(side,Vector3.Dot(origin-s.p,r));
                clear&=!CarAt(s.p,s.yaw).Hits(slow.hull);
            }
            Debug.Log($"TRIP pass {edge.name} blocked {refused} clear {clear} shift {side:F2} pitch {edge.pitch:F2} returned {s.passNodes==0&&Vector3.Dot(s.p-slow.cachedPosition,f)>5} error {Vector3.Dot(s.p-origin,r):F2}");
            break;
        }
        slow.cachedPosition=P(0,-90,0);
    }
}
