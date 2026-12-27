using System.Collections;
using UnityEngine;

public partial class Chengdu {
    IEnumerator RoamRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        tripTesting=true;Time.timeScale=0;StartAt(0);Quality(2);Random.InitState(17095);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<45;i++)Stream(GateNode,true);
        for(int i=0;i<24;i++)yield return null;
        AuditSUV();AuditVehicle();
        yield return Capture(dir,"exterior");
        s.view=1;Sync();yield return Capture(dir,"cabin");
        s.view=0;Sync();
        ShowRoute();
        FocusMap(XZ(-90,82),1.68f);
        var pane=new Rect(108,135,864,480);
        var cursor=new Vector2(217,365);
        Vector2 Mouse(Vector2 p)=>new Vector2(pane.x+pane.width*p.x/ChartW,pane.yMax-pane.height*p.y/ChartH);
        void Send(EventType type,Vector2 point,int key=0,float scroll=0){
            ChartInput(pane,new Event{type=type,mousePosition=Mouse(point),button=key,delta=new Vector2(0,scroll)});
        }
        var anchor=GroundAt(cursor);
        Send(EventType.ScrollWheel,cursor,0,-2);
        bool changed=pixelsPerMetre>2;
        float err=Vector3.Distance(GroundAt(cursor),anchor);
        var to=cursor+new Vector2(130,-75);
        Send(EventType.MouseDown,cursor);Send(EventType.MouseDrag,to);Send(EventType.MouseUp,to);
        bool pan=!s.pin.HasValue&&Vector3.Distance(GroundAt(to),anchor)<.01f;
        var target=LexueNode-LexueForward*11;
        FocusMap(XZ(-90,82),1.68f);
        void Pin(Vector3 p){var loc=PixelAt(p);Send(EventType.MouseDown,loc);Send(EventType.MouseUp,loc);}
        Pin(target);
        bool picked=s.pin.HasValue&&(s.pin.Value-target).magnitude<.01f;
        Debug.Log($"ROAM zoom {changed&&err<.01f} drag {pan} pin {picked}");
        yield return Capture(dir,"mark");
        DriveToMark();
        float initial=Remaining();
        ShowRoute();MarkPoint(XZ(25000,0));DriveToMark();
        bool keep=s.destination==MapStop&&menu==5&&Remaining()==initial&&s.pilot;
        MarkPoint(target);FitRoute();
        Debug.Log($"ROAM keep {keep} planned {initial:F2}");
        yield return Capture(dir,"route");
        CloseChart();RunPilot();Sync();
        bool parked=s.parked&&!garage&&s.parking&&(s.p-s.bay).magnitude<1&&!StreetHit(CarAt(s.p,s.yaw));
        Debug.Log($"ROAM parked {parked} at {s.p} gap {Flat(s.p-target).magnitude:F2}");
        if(BeginPhoto()){
            hideHud=true;
            yield return Capture(dir,"river");
            EndPhoto();
        }
        Leave();
        if(walking){
            ShoeCheck(false);
            bool Reach(Vector3 goal,int ticks){
                for(int i=0;i<ticks&&Flat(goal-foot).sqrMagnitude>.012f;i++){
                    inputStep=Flat(goal-foot).normalized*(walkKid?1.344f:1.68f);
                    WalkTick(.02f);s.clock+=.02f;
                }
                footVelocity=inputStep=Vector3.zero;
                return Flat(goal-foot).sqrMagnitude<.03f;
            }
            var door=foot;var outTo=s.aisle+door-s.bay;
            bool clearBay=Reach(outTo,270);
            var corner=foot;
            bool arrived=Reach(target,950);
            Debug.Log($"ROAM turnout {clearBay} at {corner} target {arrived} at {foot} bay {door} aisle {outTo}");
            lookYaw=Yaw(LanePost(LexueForward)-foot);lookPitch=10;WalkCamera();
            yield return Capture(dir,"foot");
            Dress(true);ShoeCheck(true);ShowRoute();ToggleReturn();
            float distance=BackDistance;FocusMap((s.p+foot)*.5f,6);
            bool kept=walkKid&&s.pin.HasValue&&(s.pin.Value-target).magnitude<.01f;
            yield return Capture(dir,"companion");
            Send(EventType.MouseDown,cursor,1);
            bool clear=!s.pin.HasValue;
            CloseChart();
            for(int i=0;i<1800&&BackDistance>.32f;i++){
                inputStep=Flat(footsteps[returnIndex].p-foot).normalized*1.344f;
                WalkTick(.02f);s.clock+=.02f;
                if(i==183){
                    lookYaw=Yaw(door-foot)-21;lookPitch=14;WalkCamera();
                    yield return Capture(dir,"return");
                }
            }
            Debug.Log($"ROAM return {BackDistance<.5f} walked {distance:F2} left {BackDistance:F2} at {foot} buddy {(partner-foot).magnitude:F2}");
            Board();
            Debug.Log($"ROAM walk {kept} clear {clear} boarded {!walking}");
        }
        StartAt(0);ShowRoute();FocusMap(Places[11],.41f);Pin(Places[11]);
        yield return Capture(dir,"bank");
        DriveToMark();
        Debug.Log($"ROAM landmark {s.destination==11&&s.pilot&&menu==0&&Remaining()>6000}");
        Switch(1);StartAt(0);s.view=1;Sync();
        yield return Capture(dir,"junior");
        Debug.Log("ROAM junior "+(mode==1&&hands.Length==2&&gripError<.012f)+" grip "+gripError);
        Debug.Log("ROAM COMPLETE");Application.Quit();
    }
}
