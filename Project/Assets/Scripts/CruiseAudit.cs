using System.Collections;
using System.Linq;
using UnityEngine;

public partial class Chengdu {
    int cruiseErrors;
    void CruiseCheck(string name,bool pass){
        if(!pass)cruiseErrors++;
        Debug.Log($"CRUISE check {name} {pass}");
    }
    void TestRoad(Street e){
        SelectCar(0);s.basement=false;
        s.p=e.a+e.Dir*60+Right(e.Dir)*e.outer+Vector3.up*.04f;
        s.yaw=Yaw(e.Dir);RefreshRoad(true);Stream(s.p,true);Sync();
        Navigate(-1);
    }
    CitySignal TestLight()=>signalTiles.Values.SelectMany(list=>list)
        .First(l=>(l.line-XZ(-2653.99f,-112.56f)).sqrMagnitude<1);
    IEnumerator CruiseAudit(string dir,bool resume){
        System.IO.Directory.CreateDirectory(dir);
        tripTesting=true;Time.timeScale=0;Random.InitState(17098);
        string profile=System.IO.Path.Combine(dir,"profile");
        if(resume){
            UseProgress(profile);
            var signal=TestLight();
            float distance=Vector3.Dot(signal.line-s.p,signal.forward);
            CruiseCheck("cold-start",s.pilot&&s.destination<0&&s.speed==0&&distance>2.3f&&distance<3.3f&&signal.Phase(s.clock)==0);
            for(int tick=0;tick<30;tick++){s.clock+=.02f;Drive(.02f);}
            CruiseCheck("wait-red",s.speed<.05f);
            s.clock=96-signal.offset;UpdateSignal();
            for(int tick=0;tick<95;tick++){s.clock+=.02f;Drive(.02f);}
            CruiseCheck("green",s.speed>3&&Vector3.Dot(s.p-signal.line,signal.forward)>0);
            Sync();yield return Capture(dir,"green");
            SelectCar(0);Navigate(3);
            for(int i=0;i<1200;i++){s.clock+=.02f;Drive(.02f);}
            var position=s.p;var end=s.guidance.end;
            SaveProgress();SelectCar(0);UseProgress(profile);
            CruiseCheck("destination",s.pilot&&s.destination==3&&s.route.Count>0&&(s.p-position).magnitude<.05f&&(s.guidance.end-end).magnitude<.05f);
            TakeWheel();SaveProgress();SaveProgress();
            System.IO.File.WriteAllText(progressFile,"{broken");
            SelectCar(0);UseProgress(profile);
            CruiseCheck("manual-backup",!s.pilot&&s.destination==3&&s.route.Count>0&&(s.p-position).magnitude<.05f);
            SelectCar(0);Leave();var savedFoot=foot;
            SaveProgress();EndPair();SelectCar(0);UseProgress(profile);
            CruiseCheck("walking",walking&&(savedFoot-foot).magnitude<.1f);
            progressFile=null;
        }else{
            var edge=streets.First(e=>e.name=="梓州大道"&&e.limit==80&&e.Dir.z<0&&(e.b-e.a).magnitude>1500);
            TestRoad(edge);
            for(int i=0;i<35;i++)Stream(s.p,true);
            yield return null;
            // Same 320 m boundary as the original replay. The next leg now
            // exists before the speed planner sees the boundary.
            s.route.Insert(0,Flat(s.p)+edge.Dir*320);
            float peak=0;int stops=0;
            double physics=0;
            for(int i=0;i<1500;i++){
                var before=s.speed;
                var start=Time.realtimeSinceStartupAsDouble;
                s.clock+=.02f;Drive(.02f);
                physics+=Time.realtimeSinceStartupAsDouble-start;
                if(before>.1f&&s.speed<=.1f)stops++;
                peak=Mathf.Max(peak,s.speed*3.6f);
            }
            Sync();
            for(int i=0;i<15;i++)yield return null;
            double begin=Time.realtimeSinceStartupAsDouble;
            for(int i=0;i<60;i++)yield return null;
            Debug.Log($"CRUISE peak={peak:F2} end={s.speed*3.6f:F2} stops={stops} physics_ms={physics*1000/1500:F4} frame_ms={(Time.realtimeSinceStartupAsDouble-begin)*1000/60:F2} at={s.p}");
            CruiseCheck("simulated-80",stops==0&&Mathf.Abs(s.speed*3.6f-80)<.5f);
            yield return Capture(dir,"straight");
            var tail=s.guidance.end;
            for(int i=0;i<5000&&s.pilot&&s.guidance.end==tail;i++){s.clock+=.02f;Drive(.02f);}
            CruiseCheck("renew",s.pilot&&s.guidance.end!=tail&&s.speed>0);
            TestRoad(streets.First(e=>e.posted&&e.limit==80&&(e.a-XZ(-4514.10f,-756.32f)).magnitude<1));
            for(int i=0;i<550;i++){s.clock+=.02f;Drive(.02f);}
            CruiseCheck("posted-80",currentRoad!=null&&currentRoad.posted&&Mathf.Abs(s.speed*3.6f-80)<.5f);
            s.p=P(-4470,.04f,-4200);s.yaw=0;s.speed=0;s.destination=1;
            s.route.Clear();s.route.Add(Flat(s.p)+Vector3.forward*252);
            RefreshRoad(true);
            CruiseCheck("fallback-60",currentRoad==null&&speedLimit==60&&
                Mathf.Abs(RouteSpeed(Flat(s.p),Vector3.forward,speedLimit/3.6f,.02f)*3.6f-60)<.1f);
            TakeWheel();
            var signal=TestLight();
            TestRoad(streets.First(e=>(e.b-signal.line).sqrMagnitude<1));
            s.speed=80/3.6f;s.clock=48-signal.offset+24;
            UpdateSignal();
            for(int i=0;i<750;i++){s.clock+=.02f;Drive(.02f);}
            float gap=Vector3.Dot(signal.line-s.p,signal.forward);
            Debug.Log($"CRUISE red pos={s.p} gap={gap} speed={s.speed} phase={signal.Phase(s.clock)}");
            CruiseCheck("red",gap>2.3f&&gap<3.3f&&s.speed<.05f&&signal.Phase(s.clock)==0);
            Sync();UpdateSignal();
            CruiseCheck("background-stop",ApproachSpeed(signal.line-signal.forward*2.65f,signal.forward,10)<.1f);
            yield return Capture(dir,"red");
            progressFile=System.IO.Path.Combine(profile,"journey.json");
            SaveProgress();
        }
        Debug.Log($"CRUISE COMPLETE resume={resume} errors={cruiseErrors}");
        Application.Quit(cruiseErrors==0?0:1);
    }
}
