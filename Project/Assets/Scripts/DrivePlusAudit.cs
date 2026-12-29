using System.Collections;
using System.Linq;
using UnityEngine;

public partial class Chengdu {
    IEnumerator DrivePlusRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        tripTesting=true;Time.timeScale=0;Quality(2);Random.InitState(17093);
        int errors=0;
        void Check(string label,bool value){
            if(!value)errors++;
            Debug.Log($"PLUS {label} {value}");
        }
        Check("quiet-replay",engine.mute&&siren.mute&&impacts.mute&&scrapeSource.mute);
        Scrape(0,4);Scrape(14,0);
        Check("quiet-contact",!scrapeSource.isPlaying);
        float savedSpeed=s.speed;
        s.speed=9;
        Scrape(9,1);
        Check("scrape-start",scrapeSource.isPlaying&&!scrapeSource.loop&&scrapeSource.clip.length<.22f);
        // Replay timeScale remains zero throughout. No contact refresh or simulation timer.
        yield return new WaitForSecondsRealtime(.38f);
        Check("scrape-decay",!scrapeSource.isPlaying);
        Scrape(9,1);
        bool repeated=false;
        double until=Time.unscaledTimeAsDouble+.85;
        while(Time.unscaledTimeAsDouble<until){
            yield return null;
            Scrape(9,1);
            if(Time.unscaledTimeAsDouble>=until-.5&&scrapeSource.isPlaying)repeated=true;
        }
        Check("scrape-held",!repeated&&!scrapeSource.isPlaying);
        yield return new WaitForSecondsRealtime(.4f);
        Scrape(9,1);
        Check("scrape-reentry",scrapeSource.isPlaying);
        s.speed=0;Sound();
        Check("scrape-stop",!scrapeSource.isPlaying);
        s.speed=savedSpeed;
        var test=new DriveState();
        float sprint=0;
        for(int i=0;i<6000;i++){
            test.chassis.Manual(test,.02f,1,0,false,0,Chassis.TopSpeed);
            if(test.speed<100/3.6f)sprint+=.02f;
        }
        Debug.Log($"PLUS SUV speed {test.speed*3.6f:F2} sprint {sprint:F2}");
        Check("governor",Mathf.Abs(test.speed*3.6f-210)<1);
        StartAt(0);ShowRoute();MarkPoint(Places[7],7);FitRoute();
        yield return Capture(dir,"destination");
        DriveToMark(false);
        Check("manual",!s.pilot&&s.route.Count>1&&s.destination==7);
        float remaining=Remaining();
        ResumeGuidance();Check("resume",s.pilot&&s.destination==7);
        TakeWheel();Check("takeover",!s.pilot&&s.destination==7&&Mathf.Abs(remaining-Remaining())<.01f);
        MarkPoint(null);Check("clear-pin",s.destination==7&&s.route.Count>0);
        var start=streets.First(e=>e.name=="天府大道南二段"&&e.a.z< -8700&&e.Dir.z<-.9f&&(e.b-e.a).magnitude>150);
        s.basement=false;s.p=start.a+start.Dir*46+Right(start.Dir)*start.outer+Vector3.up*.04f;s.yaw=Yaw(start.Dir);
        for(int i=0;i<100;i++){s.clock+=.02f;ManualGuide(.02f);}
        Check("reroute",s.destination==7&&!s.pilot&&s.route.Count>0&&(s.guidance.anchor-Flat(s.p)).sqrMagnitude<1);
        for(int i=0;i<35;i++)Stream(s.p,true);
        Sync();RefreshRoad(true);
        yield return Capture(dir,"avenue");
        var before=s.p;
        var hit=Q(s.yaw)*Vector3.forward;
        Strike(s.damage,body,s.p,s.yaw,-hit,26,2.3f,.94f,true);
        Check("sound",impacts&&scrapeSource&&strikes.All(clip=>clip&&clip.samples>8000));
        Check("heavy",s.damage.loss>=.95f&&s.damage.glassBroken&&s.damage.partLost&&s.damage.originals.Count>0);
        float initialLoss=s.damage.loss;int initialMeshes=s.damage.originals.Count;
        Strike(s.damage,body,s.p,s.yaw,-hit,18,2.3f,.94f,true);
        Check("debounce",s.damage.loss==initialLoss&&s.damage.originals.Count==initialMeshes&&s.damage.hitAgain>s.clock);
        for(int i=0;i<160;i++)TickWreck(.02f);
        Check("partial",s.damage.loss>0&&s.damage.loss<.95f&&s.damage.glassBroken&&s.destination==7);
        RepairHere();
        Check("full",s.damage.loss==0&&s.damage.originals.Count==0&&s.p==before&&s.destination==7&&!s.pilot);
        s.damage.StartRoll(22);
        bool tilted=false;
        for(int i=0;i<250;i++){TickWreck(.02f);tilted|=Mathf.Abs(s.damage.roll)>65;}
        Check("roll",tilted&&!s.damage.rolling);
        s.damage.overturned=true;RepairHere();
        Check("recover",s.destination==7&&!s.damage.overturned&&!StreetHit(CarAt(s.p,s.yaw))&&s.route.Count>0);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        var east=job.agents[0];var north=job.agents[1];
        ResumeGuidance();
        var g=s.guidance;var axis=Q(s.yaw)*Vector3.forward;
        east.cachedPosition=Flat(s.p)+axis*6;east.cachedForward=axis;east.actual=0;
        s.queuedBehind=east;s.speed=0;g.contactUntil=0;
        bool normal=true;
        for(int i=0;i<600;i++){s.clock+=.02f;normal&=!RecoveryStep(.02f);}
        Check("ordinary-queue",normal&&g.attempts==0);
        s.queuedBehind=null;east.cachedPosition=Flat(s.p)-axis*5;
        var stranded=s.p;
        for(int i=0;i<550&&s.p==stranded;i++){
            s.clock+=.02f;s.held=3;RecoveryStep(.02f);
            if(s.held==0)break;
        }
        Check("blocked-rear",!g.reversing&&s.held==0&&s.pilot&&s.destination==7&&s.route.Count>0);
        east.cachedPosition=P(0,-90,0);
        s.held=3;g.stalled=2.41f;g.retry=0;
        Check("reverse-escape",RecoveryStep(.02f)&&g.reversing);
        TakeWheel();Check("interrupt-escape",!s.pilot&&!g.reversing&&s.destination==7);
        s.held=0;
        void Place(Agent a,Vector3 f){
            a.prev=XZ(-4200,-4500)-f*11;a.next=a.prev+f*32;
            a.cachedForward=f;a.t.position=a.cachedPosition=a.prev;a.prioritySince=0;a.retreat=0;
            a.hull=Sedan(a.prev,Yaw(f));a.actual=6;
        }
        Place(east,Vector3.right);Place(north,Vector3.forward);
        JunctionGap(east,Vector3.right);JunctionGap(north,Vector3.forward);
        Check("one-priority",float.IsInfinity(JunctionGap(east,Vector3.right))!=float.IsInfinity(JunctionGap(north,Vector3.forward)));
        east.cachedPosition=north.cachedPosition=P(0,-90,0);
        AuditPass();
        bool low=false;
        foreach(var edge in streets){
            if(!edge.one||edge.count<2||edge.limit<50||(edge.b-edge.a).magnitude<190)continue;
            var f=edge.Dir;var origin=edge.a+f*28+Right(f)*edge.outer;
            s.speed=2;s.passNodes=0;s.p=origin+Vector3.up*.04f;s.yaw=Yaw(f);
            s.route.Clear();for(int i=1;i<=14;i++)s.route.Add(origin+f*(i*10));
            east.cachedPosition=origin+f*19;east.cachedForward=f;east.actual=2;east.yielding=false;
            east.hull=Sedan(east.cachedPosition,s.yaw);
            if(PlanPass(origin,edge)){low=true;break;}
        }
        Check("slow-follow",low);
        Check("atlas",roadLetters.Length>300&&avenueBeds.Count>0);
        Check("lexue-lock",JamReplay(false));
        Check("fuzhou-merge",JamReplay(true));
        Debug.Log($"PLUS COMPLETE failures={errors}");
        Application.Quit(errors==0?0:1);
    }

    // Replay the two stationary traffic clusters from -contacts. Keep the
    // obstacles in place so a lucky gap cannot mask a repeated recovery.
    bool JamReplay(bool merge){
        SelectCar(0);s.basement=false;s.clock=0;
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        int index=0;
        void Stop(float x,float z,Vector3 forward,bool yielding=false,float wait=0,int kind=0){
            var a=job.agents[index++];
            a.kind=kind;a.kick=Vector3.zero;
            a.t.position=a.cachedPosition=XZ(x,z);a.cachedForward=forward.normalized;
            a.hull=TrafficHull(a,a.cachedPosition,Yaw(forward));
            a.actual=a.conflictWait=a.retreat=0;a.waiting=wait;a.yielding=yielding;
        }
        int dest=merge?6:2;
        var aim=merge?XZ(-2043.48f,-7456.65f):XZ(-141.43f,120.14f);
        var axis=merge?XZ(-.83f,-.56f).normalized:Approach;
        if(merge){
            var west=XZ(-1,-.01f);
            Stop(-2037.81f,-7456.83f,west,false,2.38f);
            Stop(-2026.21f,-7456.70f,west);
            Stop(-2020.41f,-7456.69f,west,true);
            Stop(-2032.01f,-7456.77f,west);
            Stop(-2027.70f,-7447.22f,axis,true);
            Stop(-2037.74f,-7453.84f,axis,true,20);
            Stop(-2022.87f,-7444.01f,axis,true);
            Stop(-2033.02f,-7453.56f,axis,true);
            s.p=P(-2032.84f,.04f,-7449.98f);
        }else{
            Stop(-150.36f,109.44f,LexueForward);
            Stop(-146.12f,113.40f,LexueForward,true);
            Stop(-149.58f,123.10f,axis);
            Stop(-146.80f,124.87f,axis);
            // Use the bus footprint to exercise the tightest clearance.
            Stop(-142.70f,116.54f,XZ(.54f,.84f),kind:5);
            s.p=P(-138.54f,.04f,115.87f);
        }
        s.yaw=Yaw(axis);Navigate(dest);s.route[0]=aim;
        bool clear=!StreetHit(CarAt(s.p,s.yaw));
        for(int tick=0;tick<2000;tick++){
            s.clock+=.02f;Drive(.02f);
            clear&=!StreetHit(CarAt(s.p,s.yaw));
            if(Vector3.Dot(Flat(s.p)-aim,axis)>14){
                Debug.Log($"JAM {Labels[dest]} cleared in {tick+1} ticks at {s.p} clear {clear}");
                return clear&&s.pilot&&s.destination==dest&&s.route.Count>0;
            }
        }
        Debug.LogWarning($"JAM {Labels[dest]} timeout at {s.p} held {s.held} gridlock {s.guidance.gridlock}");
        return false;
    }
}
