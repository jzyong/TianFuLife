using UnityEngine;
using System.Collections;
using System.Linq;

public partial class Chengdu {
    IEnumerator PortalRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        Physics.SyncTransforms();inspecting=hideHud=true;
        SelectCar(0);Navigate(1);RunPilot();
        Debug.Log($"AUDIT station parked {s.parked} at {s.p} yaw {s.yaw}");
        PortalWalk();
        yield return PortalViews(dir);
        Application.Quit();
    }
    void PortalWalk(){
        if(!s.parked)return;
        Leave();if(!walking)return;
        var home=foot;
        float clock=s.clock;int phases=0;
        foreach(var arm in approaches){
            bool main=arm.index>=15;
            s.clock=main?19:4;UpdateSignal();
            bool red=ApproachSpeed(arm.line-arm.f*2.62f,arm.f,14)<.01f&&signals[arm.index].sharedMaterial==Mat("ff2821!");
            s.clock=main?4:19;UpdateSignal();
            if(red&&ApproachSpeed(arm.line-arm.f*2.62f,arm.f,14)==14&&signals[arm.index+2].sharedMaterial==Mat("22ff83!"))phases++;
        }
        s.clock=clock;UpdateSignal();Debug.Log($"AUDIT station phases {phases}");
        bool Go(Vector3 goal){
            for(int i=0;i<750&&Flat(goal-foot).sqrMagnitude>.005f;i++){
                inputStep=Flat(goal-foot).normalized*2.38f;WalkTick(.02f);
            }
            footVelocity=inputStep=Vector3.zero;
            return Flat(foot-goal).sqrMagnitude<.015f;
        }
        var d=wanDoors.Single(a=>a.code=="D");
        var around=home+Q(s.yaw)*Vector3.forward*3.52f;
        var middle=d.At(6.96f,0,-11);
        var landing=d.At(1.21f,0,-10.9f);
        bool link=Go(around)&&Go(middle)&&Go(landing)&&Go(d.At(1.21f,0,-5.71f))&&foot.y>.56f
            &&Go(landing)&&Go(middle)&&Go(around)&&Go(home);
        Debug.Log($"AUDIT transfer walk {link} home {home} via {middle} reached {foot}");
        int walks=0,rails=0,stops=0,doors=0;
        foreach(var a in wanDoors){
            var nose=a.At(1.21f,PlazaY,-11);
            foot=a.At((a.path-.45f)*a.street,.135f,a.approach);stairOffset=0;
            var turn=a.At(0,0,-11);
            bool connected=a.path<22&&(a.code!="D"||Go(a.At(6.96f,0,a.approach))&&Go(middle))&&Go(turn)&&Go(nose);
            bool ok=connected&&Go(a.At(1.21f,0,-5.69f))&&foot.y>.56f;
            bool rail=!CanStand(a.At(0,.57f,-6.21f),false)&&!CanStand(a.At(1.21f,.57f,-4.32f),false)
                &&CameraObstacle(a.At(0,3.48f,-7.65f))&&!CameraObstacle(a.At(1.1f,2.18f,-7.65f));
            if(rail)rails++;
            if(ok&&Go(nose)&&foot.y<.15f)walks++;
            if(!roadSurface.Hits(new Hull(a.p,a.yaw,3.22f,8.34f))&&StreetHit(CarAt(a.At(0,0,-9.61f),a.yaw)))stops++;
            if(city.GetComponentsInChildren<MeshRenderer>().Any(r=>r.name=="Exit"+a.code&&r.bounds.size.y>.6f
                &&Vector3.Distance(r.bounds.center,a.p)<13))doors++;
            Debug.Log($"AUDIT portal {a.code} path {a.path:F2} connected {connected} enter {ok} rails {rail} return {foot}");
        }
        foot=home;stairOffset=0;Board();
        Debug.Log($"AUDIT portal totals walks {walks} rails {rails} stops {stops} labels {doors} boarded {!walking}");
    }
    IEnumerator PortalViews(string dir){
        int q=quality,sky=s.sky;bool hud=hideHud;var near=cam.nearClipPlane;
        hideHud=true;Quality(2);s.sky=0;LightPreset();cam.nearClipPlane=.085f;
        for(int i=0;i<50;i++)Stream(Places[1],true);
        IEnumerator View(string name,string code,Vector3 eye,Vector3 aim,float lens){
            var a=wanDoors.Single(o=>o.code==code);
            cam.transform.position=a.p+a.q*eye;cam.transform.LookAt(a.p+a.q*aim);cam.fieldOfView=lens;
            yield return Capture(dir,name);
        }
        yield return View("wananB2","B2",P(10.8f,2.26f,-16.96f),P(0,1.59f,-3),40);
        yield return View("wananD","D",P(-1.48f,1.78f,-18.5f),P(0,1.97f,-7),38);
        yield return View("wananStreet","C1",P(-23,19,-38),P(-7,1,5),41);
        yield return View("wananBike","B2",P(6.51f,1.37f,-9.06f),P(4.12f,.92f,-2.1f),45);
        yield return View("wananApproach","A",P(-9.87f,1.62f,-18.7f),P(0,1.73f,-4),45);
        cam.transform.position=P(35,4.9f,166.5f);cam.transform.LookAt(P(116,.3f,174.6f));cam.fieldOfView=37;
        yield return Capture(dir,"dinganEast");
        s.sky=3;LightPreset();
        yield return View("wananLight","B2",P(10.8f,2.26f,-16.96f),P(0,1.59f,-3),40);
        yield return View("wananWalk","D",P(3.9f,1.7f,-13.63f),P(0,1.89f,-6.15f),48);
        hideHud=hud;cam.nearClipPlane=near;Quality(q);s.sky=sky;LightPreset();
    }
}
