using System.Collections;
using UnityEngine;

public partial class Chengdu {
    IEnumerator ConcourseRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        Random.InitState(4371);StartAt(1);Quality(2);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<48;i++)Stream(s.p,true);
        Leave();
        int errors=0;float metres=0;
        void Check(string label,bool ok){
            if(!ok)errors++;
            Debug.Log($"CONCOURSE {label} {ok} at {foot} second {partner} total {metres:F1}");
        }
        bool Go(Vector3 goal){
            int stuck=0;
            for(int k=0;k<7500&&Flat(goal-foot).sqrMagnitude>.0064f;k++){
                var old=foot;
                inputStep=Flat(goal-foot).normalized*2.68f;WalkTick(.02f);s.clock+=.02f;
                var delta=Flat(foot-old).magnitude;metres+=delta;
                stuck=delta<.00001f?stuck+1:0;
                if(stuck>12)break;
                if(InsideMetro&&(!MetroClear(foot)||!MetroClear(partner)||!footBelow||!partnerBelow||Flat(foot-partner).sqrMagnitude>3.8f))return false;
            }
            footVelocity=inputStep=Vector3.zero;
            return Flat(goal-foot).sqrMagnitude<.012f&&Flat(foot-partner).magnitude<1.75f;
        }
        IEnumerator View(string name,float yaw,bool map=false){
            cameraArm=-1;lookPitch=6;lookYaw=yaw;metroMap=map;WalkCamera();
            inspecting=hideHud=false;yield return Capture(dir,name);
            inspecting=hideHud=true;metroMap=false;
        }
        var d=wanDoors[5];var home=foot;
        var corner=home+Q(s.yaw)*Vector3.forward*3.52f;
        var porch=d.At(6.96f,0,-11);var start=d.At(1.21f,0,-10.9f);
        Check("approach",walking&&Go(corner)&&Go(porch)&&Go(start)&&Go(d.At(1.21f,0,-5.71f))&&StreetLanding()==5);
        double peak=0;int slices=0;
        do {
            double tick=Time.realtimeSinceStartupAsDouble;
            ApproachConcourse();
            peak=System.Math.Max(peak,Time.realtimeSinceStartupAsDouble-tick);
            slices++;yield return null;
        }while(stationBuilder!=null&&slices<40);
        Check("prefetch",stationInterior&&!stationInterior.gameObject.activeSelf&&slices>1&&stationBuilder==null);
        Debug.Log($"CONCOURSE preload {slices} frames max slice {peak*1000:F2} ms");
        yield return View("entry",d.yaw);
        double before=Time.realtimeSinceStartupAsDouble;
        Check("in",UseConcourse()&&InsideMetro&&metroDoor==5&&MetroClear(partner));
        Debug.Log($"CONCOURSE first use {(Time.realtimeSinceStartupAsDouble-before)*1000:F2} ms");
        if(!InsideMetro){Application.Quit();yield break;}
        Check("barriers",!MetroClear(MetroWorld(-5,0,40))&&!MetroClear(MetroWorld(1.72f,0,16))&&!MetroClear(MetroWorld(9.32f,0,0))&&!MetroClear(MetroWorld(5,0,112)));
        void RestoreStation(int entry,int goal,bool child,string file){
            var lead=foot;var second=partner;
            string savedPath=progressFile;
            progressFile=System.IO.Path.Combine(dir,file);
            SaveProgress();
            var data=ReadProgress(progressFile);
            progressFile=savedPath;
            EndPair();if(data!=null)RestoreProgress(data);
            Check("restore-"+entry,walking&&InsideMetro&&metroDoor==entry&&metroTarget==goal&&
                walkKid==child&&foot==lead&&partner==second&&menu==0);
        }
        IEnumerator Transfer(int id,bool up){
            int level=up?1:0;
            var lobby=stationLifts[id,level];
            Check($"call-{id}-{up}",AtStationLift()==id&&CallStationLift()&&StationRiding);
            if(!StationRiding)yield break;
            var other=stationLifts[id,1-level];
            bool sealedTrip=true;int ticks=0;float gap=9;
            while(StationRiding&&ticks++<700){
                if(ticks==150){
                    var frozen=stationTime;var position=foot;
                    menu=4;Simulate();menu=0;
                    Check("pause-"+id,stationTime==frozen&&position==foot);
                }
                WalkTick(.02f);s.clock+=.02f;
                if(stationTime>StationDeparture+.05f&&stationTime<StationArrival-.05f)
                    sealedTrip&=Mathf.Abs(cabShutters[0].localPosition.x+.526f)<.001f&&
                        Mathf.Abs(lobby.Local(lobby.door[0].position).x+.526f)<.002f&&
                        Mathf.Abs(other.Local(other.door[0].position).x+.526f)<.002f;
                gap=Mathf.Min(gap,Flat(foot-partner).magnitude);
                if((id==0&&ticks==235)||(id==1&&up&&ticks==524)){
                    StationLiftCamera();inspecting=hideHud=false;
                    yield return Capture(dir,id==0?(up?"liftCab":"liftDown"):"liftExit");
                    inspecting=hideHud=true;
                }
            }
            Check($"ride-{id}-{up} gap={gap:F2}",!StationRiding&&sealedTrip&&gap>.42f&&InsideMetro!=up&&AtStationLift()==id&&
                CanStand(foot,footBelow)&&CanStand(partner,partnerBelow)&&!transitCab.gameObject.activeSelf&&
                (!up||StreetHit(CarAt(foot,other.yaw))));
        }
        IEnumerator VisitLift(int id){
            var door=stationLifts[id,1];metroTarget=LiftTarget+id;
            var direction=MetroRoute(metroTarget,out float distance);
            Check("lift-approach-"+id,distance>0&&Go(foot+direction)&&AtStationLift()==id);
            if(id==0)yield return View("liftMap",door.yaw,true);
            yield return Transfer(id,true);
            if(InsideMetro)yield break;
            var a=wanDoors[StationPortal(id)];
            var top=stationLifts[id,0];
            Check("lift-road-"+id,!roadSurface.Hits(new Hull(top.At(0,0,1.54f),a.yaw,2.26f,1.68f))&&
                !CanStand(top.At(0,0,.36f),false)&&!MetroClear(door.At(0,0,.36f)));
            var turn=a.At(LiftApronX,0,-11);
            var stair=a.At(1.21f,0,-11);
            Check("lift-link-"+id,Go(turn)&&Go(stair)&&Go(a.At(1.21f,0,-5.7f))&&StreetLanding()==StationPortal(id));
            for(int k=0;k<12;k++)Stream(a.p,true);
            s.sky=id==0?0:3;LightPreset();exposure.fixedExposure.value=Daylight;
            cam.transform.position=a.At(3,1.78f,-15.8f);
            if(id==1)SelectLanterns(cam.transform.position);
            cam.transform.LookAt(a.At(6.54f,1.78f,-6.41f));cam.fieldOfView=42;
            yield return Capture(dir,id==0?"liftCourt":"liftStreet");
            Check("lift-back-"+id,Go(stair)&&Go(turn)&&Go(top.At(0,0,-1.94f)));
            Dress(!walkKid);yield return Transfer(id,false);Dress(false);
            s.sky=0;LightPreset();
        }
        Check("north-turn",Go(MetroWorld(5,0,97)));
        metroTarget=LiftTarget;
        RestoreStation(5,LiftTarget,false,"lift-profile.json");
        yield return VisitLift(0);
        Check("north",Go(MetroWorld(5,0,97))&&Go(MetroWorld(5,0,81)));
        MetroLighting();exposure.fixedExposure.value=MetroEV;cam.transform.position=MetroWorld(5.4f,1.68f,84);
        cam.transform.LookAt(MetroWorld(-.14f,1.64f,72));cam.fieldOfView=62;
        yield return Capture(dir,"atrium");
        Dress(true);metroTarget=1;
        Check("east",walkKid&&Go(MetroWorld(5,0,16)));
        yield return View("hall",MetroYaw+180,true);
        RestoreStation(0,1,true,"station-test.json");
        eyes=true;avatar.Visible(false);
        Check("ticketing",Go(MetroWorld(5,0,5)));
        int sky=s.sky;
        s.sky=3;LightPreset();
        yield return View("mezzanine",MetroYaw+142);
        s.sky=sky;LightPreset();
        Scrape(9,1);Sound();
        // No unmuted replay sound. Check the same distance/level filter as the interactive mix.
        Check("quiet",!scrapeSource.isPlaying&&siren.volume==0&&engine.volume==0&&ImpactGain(1,foot+Vector3.up*10)==0);
        eyes=false;avatar.Visible(true);Dress(false);
        Check("south-turn",Go(MetroWorld(5,0,-97)));
        yield return VisitLift(1);
        foreach(int index in new[]{1,2,3,4,0,5}){
            metroTarget=index;
            bool reached=true;
            for(int step=0;step<6&&HallLanding()!=index;step++){
                var v=MetroRoute(index,out float remaining);
                if(remaining<0||!Go(foot+v)){reached=false;break;}
            }
            Check("route-"+index,reached&&HallLanding()==index);
            if(index==3)yield return View("transfer",MetroYaw+90);
            Check("out-"+index,UseConcourse()&&!InsideMetro&&StreetLanding()==index&&!stationInterior.gameObject.activeSelf
                &&CanStand(foot,false)&&CanStand(partner,false));
            if(index!=5)Check("in-"+index,UseConcourse()&&metroDoor==index&&MetroClear(foot)&&MetroClear(partner));
        }
        Check("return",Go(start)&&Go(porch)&&Go(corner)&&Go(home));
        Board();Check("board",!walking&&!InsideMetro&&ImpactGain(1,s.p)>.99f);
        Debug.Log($"CONCOURSE COMPLETE errors={errors}");Application.Quit();
    }
}
