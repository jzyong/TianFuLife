using System.Collections;
using System.IO;
using UnityEngine;

public partial class Chengdu {
    IEnumerator AcademyRun(string dir){
        Directory.CreateDirectory(dir);
        inspecting=hideHud=tripTesting=true;Time.timeScale=0;
        Random.InitState(7531);StartAt(0);Quality(2);s.basement=false;
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        var p=XZ(-338,-1.43f);var f=XZ(1,-1).normalized;var n=-Right(f);
        s.p=p-n*11+f*27;s.yaw=Yaw(-f);Sync();
        for(int i=0;i<55;i++)Stream(XZ(-300,70),true);
        LightPreset();exposure.fixedExposure.value=Daylight;
        IEnumerator Shot(string id,Vector3 from,Vector3 to,float lens=48){
            cam.transform.position=from;cam.transform.LookAt(to);cam.fieldOfView=lens;
            yield return Capture(dir,id);
        }
        yield return Shot("campus",P(-245,78,180),P(-298,2,76),46);
        var ring=schoolLot;
        int missed=0,wall=0,walk=0,cars=0,blocked=0,curb=0;
        for(int j=1;j<ring.Length;j++){
            int count=Mathf.CeilToInt((ring[j]-ring[j-1]).magnitude*4);
            for(int i=0;i<count;i++){
                var q=Vector3.Lerp(ring[j-1],ring[j],i/(float)count);
                if(!StreetHit(Foot(q),null,true)||!StreetHit(CarAt(q,0)))missed++;
                if(roadSurface.Hits(Foot(q)))curb++;
                wall++;
            }
        }
        foreach(var road in streets){
            if(road.name!="志学巷"&&(road.name!="乐学巷"||road.a.x< -302||road.b.x> -179))continue;
            var left=-Right(road.Dir);
            for(float m=10;m<Vector3.Distance(road.a,road.b)-10;m+=.25f){
                var q=road.a+road.Dir*m;
                if(StreetHit(Foot(q+left*5.32f),null,true))blocked++;
                walk++;
                for(int k=-1;k<=1;k+=2){
                    if(StreetHit(CarAt(q+left*(2*k),Yaw(road.Dir))))blocked++;
                    cars++;
                }
            }
        }
        Debug.Log($"SCHOOL wall {wall} leaks {missed} roadOverlap {curb} walk {walk} cars {cars} blocked {blocked}");
        var sign=ring[1]+(ring[2]-ring[1]).normalized*SchoolSign;
        var axis=(ring[2]-ring[1]).normalized;
        yield return Shot("name",sign+Right(axis)*11+Vector3.up*1.7f,sign+Vector3.up*2.2f,51);
        yield return Shot("cross",SchoolCrossing+Right(axis)*10+Vector3.up*2.1f,sign+Vector3.up*1.12f,59);
        yield return Shot("curb",SchoolCrossing-Right(axis)*6.74f-axis*2.82f+Vector3.up*1.26f,SchoolCrossing-Right(axis)*4.51f+Vector3.up*.15f,56);
        yield return Shot("approachRoad",SchoolCrossing+Right(axis)*2-axis*24+Vector3.up*1.46f,SchoolCrossing+Vector3.up*.86f,45);
        yield return Shot("warning",SchoolCrossing+Right(axis)*1.7f-axis*25+Vector3.up*1.54f,SchoolCrossing+Right(axis)*4.4f-axis*16.55f+Vector3.up*2.89f,20);
        yield return Shot("court",schoolStop+Right(axis)*2-axis*1.3f+Vector3.up*5.45f,CourtCentre-Right(axis)*2,52);
        yield return Shot("approach",sign+Right(axis)*9-axis*15+Vector3.up*1.52f,sign+Vector3.up*2.2f,51);
        yield return Shot("front",p-n*14+Vector3.up*1.7f,p+Vector3.up*2.5f,55);
        yield return Shot("sidewalk",p-n*3-f*19+Vector3.up*1.7f,p+Vector3.up*2.1f,58);
        yield return Shot("lane",P(-217,29,1),P(-273,9,56),56);
        yield return Shot("lexue",P(-212,1.65f,36),P(-247,6,67),61);
        yield return Shot("west",P(-392,44,-43),P(-307,3,56),56);
        yield return Shot("drive",p-n*9+f*19+Vector3.up*1.4f,p+Vector3.up*2,50);
        s.sky=3;LightPreset();
        yield return Shot("night",p-n*12-f*9+Vector3.up*1.66f,p+Vector3.up*2.1f,48);
        SelectLanterns(SchoolCrossing);
        yield return Shot("evening",SchoolCrossing+Right(axis)*3-axis*11+Vector3.up*1.68f,sign+Vector3.up*1.35f,55);
        s.sky=0;StartAt(0);LightPreset();inspecting=hideHud=false;
        Debug.Log($"SCHOOL B1 {garage} start {s.p}");
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<45;i++)Stream(GateNode,true);
        ShowRoute();
        bool shown=SchoolLabel(out var badge);
        var pane=new Rect(108,135,864,480);
        var mouse=new Vector2(pane.x+pane.width*badge.center.x/ChartW,pane.yMax-pane.height*badge.center.y/ChartH);
        foreach(var type in new[]{EventType.MouseDown,EventType.MouseUp})
            ChartInput(pane,new Event{type=type,mousePosition=mouse,button=0});
        Debug.Log($"SCHOOL label {shown} picked {SchoolPin} preview {previewPath?.Count}");
        yield return Capture(dir,"map");
        if(SchoolPin){
            DriveToMark();
            float initial=Remaining();
            RunPilot();Sync();
            Debug.Log($"SCHOOL planned {initial:F1} parked {s.parked} bay {(bool)s.parking} at {s.p} gap {Flat(s.p-schoolWalk).magnitude:F2} clear {!StreetHit(CarAt(s.p,s.yaw))}");
            Leave();
            if(walking){
                lookYaw=Yaw(sign-foot);lookPitch=3;WalkCamera();
                yield return Capture(dir,"arrival");
                Debug.Log($"SCHOOL out {walking} pair {partner} foot {foot}");
                yield return CrossingTrafficRun(dir);
                bool WalkTo(Vector3 goal){
                    for(int i=0;i<650&&Flat(goal-foot).sqrMagnitude>.007f;i++){
                        inputStep=Flat(goal-foot).normalized*(walkKid?1.344f:1.68f);
                        WalkTick(.02f);s.clock+=.02f;
                    }
                    inputStep=footVelocity=Vector3.zero;
                    return Flat(goal-foot).sqrMagnitude<.025f;
                }
                var door=foot;var acrossRoad=Right(schoolRoad.Dir);
                var apron=door-acrossRoad*6.84f;
                var near=SchoolCrossing+acrossRoad*5.32f;
                var far=SchoolCrossing-acrossRoad*5.32f;
                bool ready=WalkTo(apron)&&WalkTo(near);
                var saved=job.agents;
                job.agents=saved.GetRange(0,2);
                var original=new[]{saved[0].speed,saved[1].speed};
                float Gap(int j){
                    var a=job.agents[j];
                    return Vector3.Dot(SchoolCrossing-a.cachedPosition,axis)*(j==0?1:-1)-HalfLength(a.kind);
                }
                for(int i=0;i<2;i++){
                    var a=job.agents[i];var heading=i==0?axis:-axis;
                    a.prev=i==0?schoolRoad.a:schoolRoad.b;a.next=i==0?schoolRoad.b:schoolRoad.a;
                    var start=SchoolCrossing-heading*25+TrafficOffset(a.prev,a.next);
                    a.actual=a.speed=8;
                    a.cachedForward=heading;a.cachedPosition=start;
                    a.hull=TrafficHull(a,start,Yaw(heading));
                    a.t.SetPositionAndRotation(start,Q(Yaw(heading)));
                }
                float minimum=100;int held=0;
                for(int i=0;i<600;i++){
                    inputStep=Flat(far-foot).sqrMagnitude>.008f?Flat(far-foot).normalized*1.68f:Vector3.zero;
                    WalkTick(.02f);Traffic(.02f);s.clock+=.02f;
                    if(Mathf.Abs(Vector3.Dot(foot-SchoolCrossing,acrossRoad))<=4.5f||
                       Mathf.Abs(Vector3.Dot(partner-SchoolCrossing,acrossRoad))<=4.5f){
                        minimum=Mathf.Min(minimum,Mathf.Min(Gap(0),Gap(1)));
                        if(saved[0].actual<.04f&&saved[1].actual<.04f)held++;
                    }
                    if(i==192){
                        inspecting=hideHud=true;
                        yield return Shot("yield",SchoolCrossing-acrossRoad*6.28f-axis*2.05f+Vector3.up*2.11f,
                            SchoolCrossing+Vector3.up*1.01f,60);
                        yield return Shot("yieldHigh",SchoolCrossing+acrossRoad*2.8f+axis*.2f+Vector3.up*10.8f,
                            SchoolCrossing+Vector3.up*.5f,44);
                        inspecting=hideHud=false;
                    }
                }
                bool released=Gap(0)<-5&&Gap(1)<-5;
                Debug.Log($"YIELD pair gap {minimum:F2} stoppedTicks {held} passed {released} foot {foot} companion {partner}");
                for(int i=0;i<2;i++){
                    var a=saved[i];a.speed=original[i];a.t.position=a.cachedPosition=P(0,-90,0);
                }
                job.agents=saved;
                bool across=ready&&Flat(foot-far).magnitude<.25f&&WalkTo(schoolWalk);
                Debug.Log($"SCHOOL crossed {across} foot {foot} buddy {Flat(partner-foot).magnitude:F2}");
                lookYaw=Yaw(sign-foot);lookPitch=-6;WalkCamera();
                yield return Capture(dir,"wall");
                Dress(true);
                bool second=false;
                bool back=WalkTo(far);
                for(int i=0;i<500&&Flat(foot-near).sqrMagnitude>.008f;i++){
                    inputStep=Flat(near-foot).normalized*1.344f;
                    WalkTick(.02f);s.clock+=.02f;
                    schoolWatch.Tick(SchoolCrossing,axis,foot,partner,footBelow,partnerBelow);
                    if(Flat(foot-SchoolCrossing).magnitude<.3f)second|=schoolWatch.reserved;
                }
                inputStep=footVelocity=Vector3.zero;
                back&=Flat(foot-near).magnitude<.2f&&WalkTo(apron)&&WalkTo(door);
                Debug.Log($"YIELD reverse {second}");
                bool switched=walkKid;Board();
                Debug.Log($"SCHOOL switch {switched} back {back} boarded {!walking} at {foot}");
            }
        }
        Debug.Log("SCHOOL COMPLETE");Application.Quit();
    }
}
