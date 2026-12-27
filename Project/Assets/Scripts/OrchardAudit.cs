using System.Collections;
using UnityEngine;
public partial class Chengdu {
    IEnumerator OrchardRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        tripTesting=true;Time.timeScale=0;Quality(2);Random.InitState(17095);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        StartAt(0);
        for(int i=0;i<32;i++)Stream(ShopBase,true);
        inspecting=true;yield return MarketViews(dir);inspecting=false;
        ShowRoute();MarkGrocer();
        yield return Capture(dir,"shopMap");
        DriveToMark();
        bool route=s.pilot&&s.destination==MapStop&&IsGrocerPin;
        float initial=Remaining();
        if(route){RunPilot();Sync();}
        bool parked=s.parked&&!garage&&s.parking&&(s.p-s.bay).magnitude<1&&!StreetHit(CarAt(s.p,s.yaw));
        Debug.Log($"SHOP route {route} length {initial:F2} parked {parked} spot {s.p} aisle {s.aisle} yaw {s.yaw:F1} gap {Flat(s.p-ShopDoor).magnitude:F2}");
        if(!parked){Application.Quit(1);yield break;}
        yield return Capture(dir,"parked");
        Leave();
        var home=foot;
        bool Go(Vector3 goal){
            for(int i=0;i<1200&&Flat(goal-foot).sqrMagnitude>.005f;i++){
                inputStep=Flat(goal-foot).normalized*1.68f;WalkTick(.02f);s.clock+=.02f;
                CarryFruit();
            }
            inputStep=footVelocity=Vector3.zero;
            if(Flat(foot-goal).sqrMagnitude<.015f)return true;
            Debug.Log($"SHOP blocked {foot} heading to {goal}");return false;
        }
        var aisle=s.aisle+Flat(home-s.bay);
        var exit=XZ(-95,47.2f);var crossing=XZ(-107.39f,44);
        bool a1=walking&&!Browse()&&Go(aisle)&&Go(exit)&&Go(crossing)&&Go(Shop(-12,-3.61f));
        // Back out before paying, leave the block and check no goods are carried away.
        bool cancel=Go(Shop(-12,-1.23f))&&Browse();
        if(cancel){
            AddFruit(1,1);LeaveStall();
            cancel=Go(Shop(-12,-7.4f));UpdateGrocer();
            cancel=cancel&&order.count==0&&!groceryBag.gameObject.activeSelf&&IsGrocerPin;
        }
        Debug.Log($"SHOP cancel {cancel}");
        bool open=Go(Shop(-12,-1.23f))&&Browse();
        Debug.Log($"SHOP street {a1} open {open} goods {orchardDisplay!=null} meshes {packed[0]!=null&&packed[1]!=null&&packed[2]!=null}");
        if(!open){Application.Quit(1);yield break;}
        AddFruit(0,1);AddFruit(2,1);
        bool unpaid=!PayFruit()&&order.cost==1130;
        yield return Capture(dir,"select");
        LeaveStall();Dress(true);
        bool enter=Go(Shop(-12,-1.23f))&&Go(Shop(-12,2.38f))&&Browse();
        AddFruit(1,1);
        int subtotal=order.cost;
        for(int i=0;i<7;i++)AddFruit(0,1);
        bool full=order.count==6;
        for(int i=0;i<3;i++)AddFruit(0,-1);
        bool kept=walkKid&&order.count==3&&subtotal==1720&&order.cost==subtotal;
        LeaveStall();
        bool till=Go(Shop(-12,3.75f))&&Go(Shop(-10.51f,3.75f))&&Browse()&&stall==Stall.Till;
        Debug.Log($"SHOP child {enter} kept {kept} limit {full} unpaid {unpaid} checkout {till} fen {order.cost}");
        yield return Capture(dir,"pay");
        bool pay=PayFruit()&&!PayFruit()&&!s.pin.HasValue;
        bool out1=Go(Shop(-12,3.75f))&&Go(Shop(-12,-3.61f));
        bool loaded=order.paid&&groceryBag.gameObject.activeSelf&&packed[1].gameObject.activeSelf;
        lookYaw=89;lookPitch=9;footZoom=3.8f;cameraArm=-1;WalkCamera();
        yield return Capture(dir,"parcel");
        Dress(false);
        bool swap=order.paid&&!walkKid;
        bool street=Go(Shop(-12,-5.8f));
        lookYaw=-111;lookPitch=7;cameraArm=-1;WalkCamera();
        yield return Capture(dir,"carry");
        inspecting=true;
        var hand=walkers[0].Grip;
        var side=(hand-walkers[0].root.position).normalized;
        cam.transform.position=hand+Flat(side).normalized*1.24f+P(0,.33f,.31f);
        cam.transform.LookAt(hand-Vector3.up*.15f);cam.fieldOfView=32;
        yield return Capture(dir,"bag");
        inspecting=false;
        bool back=Go(Shop(-12,-3.61f))&&Go(crossing)&&Go(exit)&&Go(aisle)&&Go(home);
        Board();
        yield return Capture(dir,"loaded");
        Debug.Log($"SHOP paid {pay} visible {loaded} exit {out1&&street} swap {swap} returned {back} boarded {!walking} stowed {order.loaded} hidden {!groceryBag.gameObject.activeSelf}");
        StartAt(0);
        Debug.Log($"SHOP reset {order.loaded==0&&order.count==0&&!order.paid}");
        Debug.Log("SHOP COMPLETE");Application.Quit();
    }
}
