using System.Collections;
using UnityEngine;
using Unity.Profiling;
public partial class Chengdu {
    IEnumerator OrchardRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        tripTesting=true;Time.timeScale=0;Quality(2);Random.InitState(17095);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        StartAt(0);
        for(int i=0;i<32;i++)Stream(ShopBase,true);
        bool bench=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-shopbench")>=0;
        if(!bench){inspecting=true;yield return MarketViews(dir);inspecting=false;}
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
        if(bench){yield return ShopBench(Go,home,aisle,exit,crossing);yield break;}
        bool CheckDisplay(int missing){
            int hidden=0;
            if(!bottomFruit.enabled||!orchardDisplay.enabled)return false;
            for(int i=0;i<4;i++)for(int k=0;k<3;k++)for(int n=0;n<6;n++){
                bool absent=!portions[i,k,n].enabled;
                if(absent!=(n<order.taken[i,k]))return false;
                if(absent)hidden++;
            }
            return hidden==missing;
        }
        bool visual=true;
        void Expect(bool condition,string step){
            if(!condition){visual=false;Debug.LogError("SHOP failed "+step);}
        }
        IEnumerator ShowBag(string name){
            inspecting=true;
            var grip=walkers[0].Grip;
            var outward=Flat(grip-walkers[0].root.position).normalized;
            cam.transform.position=grip+outward*.89f+P(0,.46f,.16f);
            cam.transform.LookAt(grip-Vector3.up*.17f);cam.fieldOfView=31;
            yield return Capture(dir,name);
            inspecting=false;
        }
        // Back out before paying, leave the block and check no goods are carried away.
        bool cancel=Go(Shop(-12,-1.23f))&&Browse();
        if(cancel){
            AddFruit(1,1);LeaveStall();
            cancel=Go(Shop(-12,-7.4f));UpdateGrocer();
            cancel=cancel&&order.count==0&&!groceryBag.gameObject.activeSelf&&IsGrocerPin;
        }
        Debug.Log($"SHOP cancel {cancel}");
        Expect(cancel&&Go(Shop(-12,-3.61f)),"cancel");
        // Walk both sides of each aisle, including the indoor camera behind the glass.
        for(int i=0;i<4;i++){
            float depth=i%2==0?-1.23f:2.42f;
            bool opened=Go(Shop(-12,depth))&&Go(Shop(i<2?-12.34f:-11.66f,depth))&&Browse();
            Expect(opened&&shelf==i&&CheckDisplay(0),"shelf "+i);
            if(!opened){Application.Quit(1);yield break;}
            yield return Capture(dir,"shelf"+i);
            for(int n=0;n<7;n++)AddFruit(0,1);
            Expect(order.count==6&&order.taken[i,0]==6&&CheckDisplay(6),"six portions");
            if(i==0)yield return Capture(dir,"six");
            ClearBasket();LeaveStall();
            Expect(Go(Shop(-12,depth))&&CheckDisplay(0),"clear");
        }
        Expect(Go(Shop(-12,-1.23f))&&Go(Shop(-12.34f,-1.23f))&&Browse(),"front");
        AddFruit(0,1);AddFruit(0,1);
        var previous=cam.transform.position;
        cam.transform.position=Shop(-12,-52);UpdateGrocer();
        Expect(!orchardDisplay.enabled&&!bottomFruit.enabled&&!portions[1,0,0].enabled,"far");
        cam.transform.position=Shop(-12,-48);UpdateGrocer();
        Expect(!bottomFruit.enabled,"hysteresis");
        cam.transform.position=previous;UpdateGrocer();
        Expect(CheckDisplay(2),"near");
        LeaveStall();
        Expect(Go(Shop(-12,-1.23f))&&Go(Shop(-12,2.42f))&&Go(Shop(-11.66f,2.42f))&&Browse(),"inside");
        AddFruit(0,1);
        Expect(order.taken[0,0]==2&&order.taken[3,0]==1&&CheckDisplay(3),"mixed shelves");
        LeaveStall();
        Expect(Go(Shop(-12,2.42f))&&Go(Shop(-12,3.75f))&&Go(Shop(-10.51f,3.75f))&&Browse()&&stall==Stall.Till,"till");
        AddFruit(0,-1);
        Expect(order.taken[0,0]==2&&order.taken[3,0]==0&&CheckDisplay(2),"last picked returned");
        ClearBasket();LeaveStall();
        bool open=Go(Shop(-12,3.75f))&&Go(Shop(-12,-1.23f))&&Browse();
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
        Expect(Go(Shop(-12,-3.61f))&&Go(Shop(-12,-1.23f))&&!Browse()&&CheckDisplay(3),"paid revisit");
        bool back=Go(Shop(-12,-3.61f))&&Go(crossing)&&Go(exit)&&Go(aisle)&&Go(home);
        Board();
        yield return Capture(dir,"loaded");
        Debug.Log($"SHOP paid {pay} visible {loaded} exit {out1&&street} swap {swap} returned {back} boarded {!walking} stowed {order.loaded} hidden {!groceryBag.gameObject.activeSelf}");
        Expect(back&&!walking&&order.loaded==3&&CheckDisplay(0),"loaded");
        float slim=0;
        foreach(int pieces in new[]{1,6}){
            Leave();
            Expect(walking&&Go(aisle)&&Go(exit)&&Go(crossing)&&Go(Shop(-12,-3.61f))&&Go(Shop(-12,-1.23f))&&Browse(),"return to shop");
            for(int n=0;n<pieces;n++)AddFruit(0,1);
            Expect(CheckDisplay(pieces),"pick again");
            LeaveStall();
            Expect(Go(Shop(-12,3.75f))&&Go(Shop(-10.51f,3.75f))&&Browse()&&PayFruit(),"second payment");
            Expect(Go(Shop(-12,3.75f))&&Go(Shop(-12,-3.61f))&&groceryBag.gameObject.activeSelf,"carry");
            for(int n=0;n<packed.Length;n++){
                Expect(packed[n].gameObject.activeSelf==(n<pieces),"bag amount");
                if(n<pieces)Expect(packed[n].GetComponent<MeshFilter>().sharedMesh==bagKinds[0],"bag kind");
            }
            if(pieces==1)slim=paperBag.localScale.z;
            else Expect(paperBag.localScale.z>slim,"bag width");
            yield return ShowBag("bag"+pieces);
            Expect(Go(crossing)&&Go(exit)&&Go(aisle)&&Go(home),"back to car");
            Board();
            Expect(!walking&&order.loaded==(pieces==1?4:10)&&CheckDisplay(0),"restock");
        }
        Debug.Log($"SHOP displays {visual} shelves 4 return stock bag culling repeat loaded {order.loaded}");
        if(!visual){Application.Quit(1);yield break;}
        StartAt(0);
        Debug.Log($"SHOP reset {order.loaded==0&&order.count==0&&!order.paid}");
        Debug.Log("SHOP COMPLETE");Application.Quit();
    }
    // Repeat the same purchase circuit. Real-time simulation, no screenshot I/O.
    IEnumerator ShopBench(System.Func<Vector3,bool> go,Vector3 home,Vector3 aisle,Vector3 exit,Vector3 crossing){
        // Instant scripted crossings do not wait for a signal. Clear only
        // traffic in the crossing before the scripted walk, never in gameplay.
        void ClearCrossing(){
            foreach(var a in job.agents)
                if((a.cachedPosition-exit).sqrMagnitude<16*16)a.t.position=a.cachedPosition=P(0,-90,0);
        }
        Time.timeScale=1;
        Application.targetFrameRate=120;
        using var tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
        using var batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Total Batches Count");
        using var calls=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
        Debug.Log($"SHOPBENCH {Screen.width}x{Screen.height} quality {quality} tris {tris.Valid} batches {batches.Valid} draws {calls.Valid}");
        for(int pass=0;pass<=3;pass++){
            lookYaw=-90;lookPitch=11;footZoom=3;
            for(int i=0;i<30;i++)yield return null;
            var frames=new double[240];
            long faces=0,draws=0,groups=0;
            double last=Time.realtimeSinceStartupAsDouble;
            for(int i=0;i<frames.Length;i++){
                bool ok=true;
                if(i==32)ok=go(Shop(-12,-1.23f))&&Browse();
                if(i>=40&&i<70&&i%5==0)AddFruit(i%3,1);
                if(i==80){LeaveStall();ok=go(Shop(-12,2.38f));}
                if(i==110)ok=go(Shop(-12,3.75f))&&go(Shop(-10.51f,3.75f))&&Browse();
                if(i==144){ok=PayFruit()&&order.count==6;lookYaw=90;}
                if(i==164)ok=go(Shop(-12,3.75f))&&go(Shop(-12,-3.61f));
                if(i==186)ok=go(crossing);
                if(i==206){ClearCrossing();ok=go(exit)&&go(aisle)&&go(home);}
                if(i==224){Board();ok=!walking;}
                if(!ok){Debug.LogError($"SHOPBENCH failed {pass} {i}");Application.Quit(1);yield break;}
                yield return null;
                double now=Time.realtimeSinceStartupAsDouble;
                frames[i]=(now-last)*1000;last=now;
                if(tris.Valid)faces+=tris.LastValue;
                if(calls.Valid)draws+=calls.LastValue;
                if(batches.Valid)groups+=batches.LastValue;
            }
            System.Array.Sort(frames);
            Debug.Log($"SHOPBENCH pass {pass} p95 {frames[227]:F2} ms tris {faces/240} draws {draws/240} batches {groups/240} MiB {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576f:F1}");
            if(pass==3)break;
            ClearCrossing();Leave();
            if(!walking||!go(aisle)||!go(exit)||!go(crossing)||!go(Shop(-12,-3.61f))){
                Debug.LogError("SHOPBENCH re-entry failed");Application.Quit(1);yield break;
            }
        }
        Application.Quit();
    }
}
