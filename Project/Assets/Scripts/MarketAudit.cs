using UnityEngine;
using System.Collections;

public partial class Chengdu {
    IEnumerator MarketRun(string dir){
        System.IO.Directory.CreateDirectory(dir);Physics.SyncTransforms();
        inspecting=hideHud=true;SelectCar(0);
        yield return MarketWalk(dir);yield return MarketViews(dir);Application.Quit();
    }
    IEnumerator MarketWalk(string dir){
        // Go() runs a whole pedestrian route within one frame. Keep the crossing
        // deterministic instead of walking into a random car frozen mid-tick.
        var time=Time.timeScale;
        bool test=tripTesting;
        Time.timeScale=0;
        tripTesting=true;
        try {
            foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
            var car=job.agents[0];
            var crossing=P(-100.5f,.04f,1.91f);
            car.t.position=car.cachedPosition=crossing;
            car.hull=Sedan(crossing,0);
            var approach=P(-99.32f,.04f,1.91f);
            bool blocked=!CanStand(approach,false);
            car.t.position=car.cachedPosition=P(0,-90,0);
            bool cleared=CanStand(approach,false);
            Debug.Log($"AUDIT retail crossing blocked {blocked} cleared {cleared}");
            if(!blocked||!cleared)Debug.LogError("Retail crossing collision test failed");
            yield return MarketRoute(dir);
        } finally {
            tripTesting=test;
            Time.timeScale=time;
        }
    }
    IEnumerator MarketRoute(string dir){
        s.basement=false;s.p=P(-88,.04f,-2.35f);s.yaw=90;Sync();Leave();
        if(!walking){Debug.Log("AUDIT market exit False");yield break;}
        var home=foot;int entries=0,barriers=0,cameras=0;
        bool Go(Vector3 goal){
            for(int i=0;i<1200&&Flat(goal-foot).sqrMagnitude>.005f;i++){
                inputStep=Flat(goal-foot).normalized*2.4f;WalkTick(.02f);
            }
            inputStep=footVelocity=Vector3.zero;
            if(Flat(foot-goal).sqrMagnitude<.013f)return true;
            Debug.Log($"AUDIT retail obstruction {foot} heading to {goal}");return false;
        }
        bool open=Go(XZ(-88,1.91f))&&Go(XZ(-107.39f,1.91f));
        bool previous=inspecting,hud=hideHud;
        int preset=quality;
        Quality(2);
        float savedZoom=footZoom;
        for(int k=0;k<4;k++){
            float x=-12+8*k;
            bool inside=Go(Shop(x,-3.61f))&&Go(Shop(x,3.32f))&&InMarket(foot)&&Mathf.Abs(foot.y-.135f)<.003f;
            bool clear=CanStand(Shop(x,0),false)&&!CanStand(Shop(x+2,.066f),false)&&!CanStand(Shop(x+4,2),false)
                &&!CanStand(Shop(x,7.23f),false)&&StreetHit(CarAt(Shop(x,-2),-90));
            if(clear)barriers++;
            lookPitch=47;lookYaw=90;footZoom=5.1f;cameraArm=-1;
            WalkCamera();
            if(inside&&cam.transform.position.y<3.61f&&cameraArm<3.4f&&CameraObstacle(Shop(x,3,3.62f))
                &&CameraObstacle(Shop(x+2,0,1))&&!CameraObstacle(Shop(x,0,1.42f)))cameras++;
            if(inside&&k==2){
                inspecting=true;hideHud=true;
                lookYaw=walkYaw=-90;lookPitch=2;footZoom=2.19f;cameraArm=-1;
                avatar.Pose(foot,walkYaw,0,0,s.clock);WalkCamera();
                yield return Capture(dir,"salonVisit");
                inspecting=previous;hideHud=hud;
            }
            if(inside&&Go(Shop(x,-3.61f)))entries++;
        }
        Quality(preset);
        bool back=Go(XZ(-107.39f,1.91f))&&Go(XZ(-88,1.91f))&&Go(home);
        footZoom=savedZoom;Board();
        Debug.Log($"AUDIT market visits {entries} barriers {barriers} cameras {cameras} return {back&&open&&!walking} fixtures {shopFixtures.Count}");
        SelectCar(0);
    }
    IEnumerator MarketViews(string dir){
        int q=quality,sky=s.sky;bool hud=hideHud;float near=cam.nearClipPlane,angle=cam.fieldOfView;
        hideHud=true;Quality(2);s.sky=0;LightPreset();cam.nearClipPlane=.06f;
        for(int i=0;i<30;i++)Stream(ShopBase,true);
        IEnumerator View(string name,Vector3 from,Vector3 to,float lens){
            cam.transform.position=from;cam.transform.LookAt(to);cam.fieldOfView=lens;
            yield return Capture(dir,name);
        }
        yield return View("shops",Shop(-21,-13.22f,2.13f),Shop(-5,0,2.02f),38);
        yield return View("fresh",Shop(-13,-8.03f,1.52f),Shop(-12,0,1.96f),38);
        yield return View("fruit",Shop(-12.27f,-.36f,1.56f),Shop(-12,3.17f,1.24f),64);
        yield return View("clinic",Shop(-4.04f,-.04f,1.54f),Shop(-4,4.27f,1.28f),63);
        yield return View("salon",Shop(3.62f,.27f,1.33f),Shop(4,4.56f,1.29f),55);
        bool reflective=salonMirror&&salonMirror.enabled;
        Quality(0);yield return View("salonLow",Shop(3.62f,.27f,1.33f),Shop(4,4.56f,1.29f),55);
        Debug.Log($"AUDIT retail high {reflective} low {!salonMirror||!salonMirror.enabled}");
        Quality(2);
        yield return View("pets",Shop(12.48f,.49f,1.45f),Shop(10.08f,2.92f,1.06f),68);
        yield return View("shopStreet",Shop(-28,-12.24f,1.56f),Shop(-4,-7,2.3f),46);
        s.sky=3;LightPreset();
        yield return View("shopsNight",Shop(-21,-13.22f,2.13f),Shop(-5,0,2.02f),38);
        yield return View("freshNight",Shop(-13,-8.03f,1.52f),Shop(-12,0,1.96f),38);
        hideHud=hud;cam.nearClipPlane=near;cam.fieldOfView=angle;Quality(q);s.sky=sky;LightPreset();
    }
}
