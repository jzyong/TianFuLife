using UnityEngine;
using System.Collections;
public partial class Chengdu {
    IEnumerator HandlingRun(){
        Random.InitState(17091);Physics.SyncTransforms();
        MotionAudit();ContactAudit();HandlingAudit();ReturnAudit();
        yield return null;
        Debug.Log("HANDLING COMPLETE");Application.Quit();
    }
    // Replay the two traffic patterns which missed the 140 s return budget.
    // Do not change the light clocks, clear live traffic or skip physical ticks.
    void ReturnAudit(){
        SelectCar(0);s.basement=false;
        s.p=P(-92.12f,.04f,-.49f);
        Navigate(1);
        bool outward=s.route[0].x<s.p.x;
        Navigate(0);
        bool inward=s.route[0]==XZ(-75,-2)&&s.route[1]==XZ(-22,-2);
        s.route.Clear();s.route.AddRange(new[]{XZ(85,183),XZ(80,183),XZ(56,184)});
        RecoverPilot(XZ(84,185));
        bool saved=s.route.Count==3;
        RecoverPilot(XZ(84,183.25f));
        Debug.Log($"HANDLING reroute {outward&&inward} recover {saved&&s.route.Count==2&&s.route[0]==XZ(80,183)}");
        foreach(int seed in new[]{17093,17095}){
            Random.InitState(seed);SelectCar(0);s.clock=0;
            foreach(var car in job.agents)car.t.position=car.cachedPosition=P(0,-90,0);
            Navigate(1);RunPilot();
            bool outbound=s.parked&&!garage;
            Navigate(0);
            int ticks=0,changes=0;
            bool inner=false;
            for(;ticks<PilotBudget&&!s.parked;ticks++){
                int previous=s.passNodes;
                FixedUpdate();Physics.SyncTransforms();
                if(s.p.x<56&&s.p.x> -154&&s.p.z>175&&s.p.z<186&&previous==0&&s.passNodes==6)changes++;
                if(s.p.x< -145&&s.p.x> -150&&s.p.z>178&&s.p.z<180.6f)inner=true;
            }
            if(!s.parked)Debug.LogWarning($"RETURN timeout {seed} pos {s.p} yaw {s.yaw} speed {s.speed} held {s.held} nodes {s.route.Count} next {(s.route.Count>0?s.route[0]:s.p)}");
            Debug.Log($"HANDLING return {seed} out {outbound} B1 {s.parked&&garage} shifts {changes} inner {inner} ticks {ticks}");
        }
    }
    void HandlingAudit(){
        // Use an empty straight with closely spaced collinear map nodes.
        const float dt=.02f;
        throttle=turn=0;brake=false;
        SelectCar(0);s.basement=false;s.p=P(-4470,.04f,-4200);
        s.yaw=0;s.speed=14;s.pilot=true;s.destination=1;
        for(int i=1;i<=42;i++)s.route.Add(Flat(s.p)+Vector3.forward*(6*i));
        float min=14,peak=0;
        for(int i=0;i<570;i++){
            float before=s.speed;Drive(dt);
            min=Mathf.Min(min,s.speed);peak=Mathf.Max(peak,Mathf.Abs(s.speed-before)/dt);
        }
        Debug.Log($"HANDLING nodes min {min:F3} peakAcc {peak:F3} distance {s.p.z+4200:F2}");
        SelectCar(0);s.basement=false;s.p=P(-50,.04f,10.26f);s.yaw=110;s.speed=19;
        float after=-100;bool clear=true;
        for(int i=0;i<45;i++){
            float before=s.speed;Drive(dt);
            if(after< -90&&before-s.speed>.09f)after=s.speed;
            clear&=!solids.Hits(CarAt(s.p,s.yaw));
        }
        Debug.Log($"HANDLING scrape after {after:F2} final {s.speed:F2} along {s.p.x+50:F2} clear {clear} pos {s.p}");
        foreach(float grip in new[]{1f,.66f})foreach(int sign in new[]{1,-1}){
            var car=new DriveState{speed=100/3.6f};var pt=Vector3.zero;
            float slip=0;
            for(int i=0;i<60;i++){
                car.chassis.Manual(car,dt,1,sign,false,0,39,grip);
                pt+=Q(car.yaw)*P(car.chassis.sideSpeed,0,car.speed)*dt;
                slip=Mathf.Max(slip,Mathf.Abs(car.chassis.sideSpeed));
            }
            Debug.Log($"HANDLING fast grip {grip} sign {sign} lateral {pt.x:F3} yaw {car.yaw:F3} slip {slip:F3} angle {car.chassis.Knuckle(0):F3}");
        }
        SelectCar(0);s.basement=false;s.p=P(-4470,.04f,-4200);
        s.yaw=0;s.speed=14;s.pilot=true;s.destination=1;
        s.route.Add(XZ(-4470,-3800));
        var lead=job.agents[0];lead.cachedForward=Vector3.forward;
        lead.cachedPosition=XZ(-4470,-4160);lead.actual=6;
        float closest=100,emergency=0;
        for(int i=0;i<750;i++){
            if(i>250&&i<=350)lead.actual=Mathf.MoveTowards(lead.actual,0,dt*3);
            if(i>520)lead.actual=Mathf.MoveTowards(lead.actual,8,dt*2);
            lead.cachedPosition+=lead.cachedForward*lead.actual*dt;
            lead.hull=Sedan(lead.cachedPosition,0);
            float prev=s.speed;Drive(dt);
            closest=Mathf.Min(closest,lead.cachedPosition.z-s.p.z);
            emergency=Mathf.Max(emergency,(prev-s.speed)/dt);
        }
        Debug.Log($"HANDLING follow gap {closest:F2} brake {emergency:F2} resume {s.speed:F2}");
        lead.t.position=lead.cachedPosition=P(0,-90,0);
        Random.InitState(17091);
        SelectCar(0);s.clock=0;Navigate(1);
        float maxBrake=0;int hard=0,holds=0;bool stopped=false;
        var east=approaches[0];bool halted=false,restarted=false;
        float clearance=100;
        for(int i=0;i<PilotBudget&&!s.parked;i++){
            float prev=s.speed;FixedUpdate();Physics.SyncTransforms();
            float decel=(Mathf.Abs(prev)-Mathf.Abs(s.speed))/dt;
            if(decel>7)hard++;
            var delta=east.line-s.p;
            if(Mathf.Abs(Vector3.Dot(delta,Right(east.f)))<4.88f&&Mathf.Abs(Vector3.Dot(delta,east.f))<7){
                float gap=Vector3.Dot(delta,east.f)-2.34f;
                if(LegPhase(false)==0&&gap> -1&&s.speed<.1f){
                    halted=true;clearance=Mathf.Min(clearance,gap);
                }
                if(halted&&LegPhase(false)==2&&gap<0&&s.speed>.4f)restarted=true;
            }
            maxBrake=Mathf.Max(maxBrake,decel);
            if(!stopped&&Mathf.Abs(prev)>.1f&&Mathf.Abs(s.speed)<=.1f){
                Debug.Log($"HANDLING stop {s.p} time {s.clock:F2} held {s.held}");holds++;stopped=true;
            }else if(Mathf.Abs(s.speed)>1)stopped=false;
        }

        Debug.Log($"HANDLING WanAn parked {s.parked} maxBrake {maxBrake:F2} hard {hard} holds {holds} seconds {s.clock:F2}");
        // A random traffic queue may deliver us during green. Force a
        // second approach at a known red phase, independently of that trip.
        SelectCar(0);s.basement=false;s.clock=10;
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        s.p=east.line+Right(east.f)*3.25f-east.f*27+Vector3.up*.04f;
        s.yaw=Yaw(east.f);s.speed=9;s.pilot=true;s.destination=1;
        s.route.Add(Flat(s.p)+east.f*60);
        halted=restarted=false;clearance=100;
        for(int i=0;i<530;i++){
            s.clock+=dt;Drive(dt);
            float gap=Vector3.Dot(east.line-s.p,east.f)-2.34f;
            if(LegPhase(false)==0){
                clearance=Mathf.Min(clearance,gap);
                if(s.speed<.1f)halted=true;
            }
            if(halted&&LegPhase(false)==2&&gap<0&&s.speed>.4f)restarted=true;
        }
        Debug.Log($"HANDLING transfer red {halted} green {restarted} clearance {clearance:F3}");
        SelectCar(0);
    }
}
