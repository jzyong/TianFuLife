using UnityEngine;
using System.Collections;
using System.Linq;

public partial class Chengdu {
    void CheckFinanceYield(){
        var saved=job.agents;
        var a=saved[0];var bus=saved[^1];var kind=bus.kind;
        var oldFoot=foot;var oldPartner=partner;
        var cross=financeZebras[2].centre;
        job.agents=new System.Collections.Generic.List<Agent>(1);
        SetFleet(bus,5);
        foreach(var actor in new[]{a,bus})foreach(int dir in new[]{-1,1}){
            // Use mapped lane centres in both directions of Jiaozi S. 1st Road.
            var r=streets.Find(edge=>edge.name=="交子南一路"&&edge.Dir.z*dir>0&&
                Mathf.Min(edge.a.z,edge.b.z)<cross.z&&Mathf.Max(edge.a.z,edge.b.z)>cross.z);
            var f=r.Dir;
            var hit=r.a+TrafficOffset(r.a,r.b);
            hit+=f*((cross.z-hit.z)/f.z);
            var pos=hit-f*(dir<0?7.9f:27);
            job.agents.Clear();job.agents.Add(actor);
            actor.prev=r.a;actor.next=r.b;actor.actual=actor.speed=dir<0?1.5f:9;
            actor.cachedPosition=pos;actor.cachedForward=f;actor.hull=TrafficHull(actor,pos,Yaw(f));
            actor.t.SetPositionAndRotation(pos,Q(Yaw(f)));
            actor.waiting=actor.retreat=actor.conflictWait=actor.prioritySince=0;
            foot=cross+Vector3.right*11;partner=cross+Vector3.right*9;
            float Gap()=>Vector3.Dot(hit-actor.cachedPosition,f)-HalfLength(actor.kind);
            void Advance(int n){for(int j=0;j<n;j++){Traffic(.02f);s.clock+=.02f;}}
            Advance(325);
            float speed=actor.actual;float gap=Gap();bool stopped=actor.actual<.02f&&gap>=2.68f&&gap<=3.7f;
            foot=cross-Vector3.right*12;partner=cross;
            Advance(54);float after=Gap();bool held=Mathf.Abs(gap-Gap())<.03f;
            partner=cross-Vector3.right*11;
            Advance(170);bool clear=Gap()<0&&actor.actual>1;
            Debug.Log($"GINKGO yield {actor.kind} dir {dir} gap {gap:F2} stopped {stopped} held {held} clear {clear} speed {speed:F3} after {after:F3}");
            actor.t.position=actor.cachedPosition=P(0,-90,0);
        }
        if(kind>0)SetFleet(bus,kind);else{bus.fleet[bus.kind].SetActive(false);bus.kind=0;}
        foot=oldFoot;partner=oldPartner;job.agents=saved;
    }
    IEnumerator GinkgoRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        StartAt(3);Quality(2);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<60;i++)Stream(XZ(-3453,10007),true);
        IEnumerator Shot(string id,Vector3 p,Vector3 look,float lens=60,int sky=0){
            s.sky=sky;LightPreset();exposure.fixedExposure.value=Daylight;
            cam.transform.position=p;cam.transform.LookAt(look);cam.fieldOfView=lens;
            yield return Capture(dir,id);
        }
        var a1=P(-3385,1.61f,10009.65f);var a2=P(-3352,4.15f,10009.58f);
        yield return Shot("row",a1,a2,59);
        yield return Shot("axis",P(-3500,1.72f,10012),P(-3248,45,10024),48);
        yield return Shot("path",P(-3441,1.67f,10007.78f),P(-3369,5.6f,10010.3f),54,1);
        yield return Shot("fork",P(-3371,1.75f,10010),P(-3366,5.2f,10007.8f),68);
        yield return Shot("floor",P(-3370,1.28f,10009.4f),P(-3366,.05f,10008.6f),49,1);
        yield return Shot("canopy",P(-3395,14,10021),P(-3520,5,10010),53);
        yield return Shot("north",P(-3358,1.72f,10032.15f),P(-3486,6.9f,10026.72f),59);
        yield return Shot("damp",a1,a2,59,2);
        yield return Shot("blue",a1,a2,59,3);
        yield return Shot("west",P(-3570,1.64f,10014),P(-3670,8,10010),53,1);
        yield return Shot("light",P(-3420,1.56f,10011),P(-3450,6.3f,10007.72f),58,1);
        var walkEye=P(-3373,1.63f,10009.67f);
        var walkLook=P(-3476,12,10007);
        yield return Shot("promenade",walkEye,walkLook,63,1);
        Debug.Log($"GINKGO gold {golden} visible {visibleFans} fall {driftCount} carpet {patchCount}");
        ToggleGinkgo();
        yield return Shot("green",walkEye,walkLook,63,1);
        Debug.Log($"GINKGO green {!golden} visible {visibleFans} fall {driftCount} carpet {patchCount}");
        ToggleGinkgo();
        yield return Shot("sign",P(-3391,1.61f,10016),P(-3340,6,10015),41);
        int wet=0,road=0,missing=0,intersect=0,clip=0,block=0,fans=0,gaps=0;
        foreach(var pair in fanTrees){
            var pos=pair.Key;
            if(WaterAt(pos))wet++;
            if(roadSurface.Hits(new Hull(pos,0,.38f,.38f)))road++;
            if(!StreetHit(Foot(pos),null,true)||!StreetHit(CarAt(pos,0)))missing++;
            if(InFinanceCrossing(pos))intersect++;
            if(!paving.Hits(Foot(pos)))gaps++;
            var rib=pos-Right(pair.Value)*1.45f;
            if(StreetHit(Foot(rib),null,true))block++;
            if(Species(pos)<2)clip++;
        }
        foreach(var id in resident)foreach(var m in tiles[id].trees)
            if(Species(P(m.m03,m.m13,m.m23))>=2)fans++;
        Debug.Log($"GINKGO trees {fanTrees.Count} carpet {pavedFans.Count} water {wet} asphalt {road} miss {missing} zebra {intersect} wrong {clip} blocked {block} active {fans} offPaving {gaps}");
        int bad=0;
        foreach(var g in groves){
            var bounds=g.mesh.bounds;
            if(bounds.size.y<6||bounds.size.y>16||bounds.size.x>15||g.mats.Any(m=>!m||!m.enableInstancing))bad++;
        }
        bool texture=fanKeys.All(k=>Mat(k).GetTexture("_BaseColorMap")?.name=="Ginkgo");
        var sample=WindFan(Vector3.zero,Vector3.right,0,2,.15f);
        Debug.Log($"GINKGO meshes {groves.Length} bad {bad} texture {texture} still {sample==WindFan(Vector3.zero,Vector3.right,0,2,.15f)} move {sample!=WindFan(Vector3.zero,Vector3.right,.5f,2,.15f)}");
        for(int i=0;i<4;i++){
            Quality(i);
            yield return Shot("tier"+i,walkEye,walkLook,63,1);
            Debug.Log($"GINKGO tier {i} visible {visibleFans} fall {driftCount} carpet {patchCount}");
        }
        Quality(2);
        for(int i=0;i<18;i++)yield return null;
        double stamp=Time.realtimeSinceStartupAsDouble;
        var frames=new double[300];
        for(int i=0;i<frames.Length;i++){
            s.clock+=1f/60;
            var t=Time.realtimeSinceStartupAsDouble;yield return null;
            frames[i]=1000*(Time.realtimeSinceStartupAsDouble-t);
        }
        double elapsed=Time.realtimeSinceStartupAsDouble-stamp;
        System.Array.Sort(frames);
        Debug.Log($"GINKGO motion fps {300/elapsed:F2} p95 {frames[284]:F2} max {frames[299]:F2}");
        s.sky=0;LightPreset();exposure.fixedExposure.value=Daylight;
        bool mirror=s.mirror;
        var home=s.p;float facing=s.yaw;
        s.p=P(-3435,.04f,10011.2f);s.yaw=88;s.mirror=true;
        inspecting=hideHud=false;Sync();
        yield return Capture(dir,"mirror");
        Debug.Log($"GINKGO mirror {RearVisible} texture {reverseFeed!=null}");
        s.mirror=mirror;s.p=home;s.yaw=facing;Sync();
        inspecting=hideHud=true;
        Leave();var start=foot;
        Debug.Log($"GINKGO start {foot} car {home}");
        float separation=0,distance=0;
        bool ok=walking;
        void Go(Vector3 p){
            if(!ok)return;
            for(int k=0;k<1600&&Flat(foot-p).sqrMagnitude>.01f;k++){
                inputStep=Flat(p-foot).normalized*2.87f;
                var prev=foot;
                WalkTick(.02f);s.clock+=.02f;
                distance+=Flat(foot-prev).magnitude;
                separation=Mathf.Max(separation,(foot-partner).magnitude);
            }
            if(Flat(foot-p).magnitude>.2f){ok=false;Debug.Log($"GINKGO halt {foot} goal {p}");}
        }
        yield return Shot("landing",P(-3304,33,10018.4f),P(-3304,0,10018),50);
        yield return Shot("foyer",P(-3295.6f,1.66f,10017.3f),P(-3293.7f,1.26f,10010),64);
        yield return Shot("kiosk",Kiosk(9.75f,2.04f,13.47f),Kiosk(.5f,2.2f,2),65);
        yield return Shot("entrance",Kiosk(0,1.67f,10.32f),Kiosk(0,2.38f,3),65,1);
        yield return Shot("books",Kiosk(2.06f,1.68f,3.6f),Kiosk(-1.45f,1.62f,-2.21f),72);
        yield return Shot("evening",Kiosk(-5.98f,1.66f,11.62f),Kiosk(0,2.23f,2),66,3);
        yield return Shot("lit",Kiosk(-3.06f,1.68f,3.6f),Kiosk(1.45f,1.62f,-2.21f),72,3);
        s.sky=0;LightPreset();exposure.fixedExposure.value=Daylight;
        CycleGarden();
        Debug.Log($"GINKGO guide {LeafActive} parked {s.occupied.Hits(Foot(XZ(-3296,10023)))} door {CanStand(Kiosk(0,.13f,4.55f),false)} glass {!CanStand(Kiosk(4,.13f,4.55f),false)} barrier {StreetHit(CarAt(boxOrigin,0))}");
        if(!LeafActive){Application.Quit();yield break;}
        CheckFinanceYield();
        inspecting=hideHud=false;
        ShowRoute();yield return Capture(dir,"chart");CloseChart();
        inspecting=hideHud=true;
        float Follow(){
            for(int k=0;k<42;k++){
                var left=LeafDistance(out var v,out _);
                if(left<.42f||!ok)return left;
                Go(foot+v);
            }
            return -1;
        }
        float outward=Follow();
        inputStep=footVelocity=Vector3.zero;
        bool sat=ok&&TakeSeat();
        for(int i=0;i<96;i++)WalkTick(.02f);
        sat&=seatProgress==1&&seatSite==financeSeatStart+2;
        Debug.Log($"GINKGO arrived {ok} {foot} buddy {partner} remain {outward:F2} seat {sat}");
        if(sat){
            WalkCamera();inspecting=hideHud=false;
            yield return Capture(dir,"pair");
            inspecting=hideHud=true;TakeSeat();
            for(int i=0;i<96;i++)WalkTick(.02f);
        }
        bool kid=walkKid;
        if(ok)Dress(!walkKid);
        CycleGarden();
        float homeLeft=Follow();
        Debug.Log($"GINKGO return {ok} switched {kid!=walkKid} left {homeLeft:F2}");
        CycleGarden();CycleGarden();ToggleReturn();
        Debug.Log($"GINKGO alternate {Returning&&!LeafActive&&gardenGuide==0}");
        Go(start);footVelocity=inputStep=Vector3.zero;
        if(ok)Board();
        Debug.Log($"GINKGO walk {ok} boarded {!walking} distance {distance:F1} max {separation:F2}");
        Debug.Log("GINKGO COMPLETE");Application.Quit();
    }
}
