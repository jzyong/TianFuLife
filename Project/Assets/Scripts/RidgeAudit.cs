using System.Collections;
using UnityEngine;

public partial class Chengdu {
    IEnumerator RidgeRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        yield return RidgeViews(dir);Application.Quit();
    }
    IEnumerator RidgeViews(string dir){
        if(walking)EndPair();if(mode!=0)Switch(0);
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        StartAt(0);Quality(2);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        void Visit(Vector3 pos){
            for(int i=0;i<49;i++)Stream(pos,true);
            Physics.SyncTransforms();
        }
        IEnumerator Shot(string name,Vector3 pos,float yaw,float pitch,float lens,int sky){
            s.sky=sky;LightPreset();cam.nearClipPlane=.045f;
            cam.transform.SetPositionAndRotation(pos,Quaternion.Euler(pitch,yaw,0));
            cam.fieldOfView=lens;yield return Capture(dir,"ridge"+name);
        }
        Visit(Vector3.zero);
        Vector3 Roof(string label,float x){
            var h=homes.Find(v=>v.label==label);return h.World(x,h.roof+1.577f,7.57f);
        }
        var west=Roof("F3",-8.16f);
        var east=Roof("G1",-8.16f);
        yield return Shot("Home",west,271,3,34,0);
        yield return Shot("Alps",west,277,-.67f,7,0);
        yield return Shot("Sun",west,277,-.67f,7,1);
        yield return Shot("Mist",west,277,-.67f,7,2);
        yield return Shot("East",east,91,-.6f,10,0);
        yield return Shot("EastBlue",east,91,-.6f,10,3);
        yield return Shot("City",Roof("F2",0),188,10,45,1);
        yield return Shot("Night",Roof("F2",0),188,10,45,3);
        var h=homes.Find(x=>x.label=="F3");
        void Step(){WalkTick(.02f);s.clock+=.02f;}
        bool To(Vector3 goal){
            for(int i=0;i<2500&&Flat(foot-goal).sqrMagnitude>.0025f;i++){
                inputStep=Flat(goal-foot).normalized*(walkKid?1.344f:1.68f);Step();
            }
            inputStep=footVelocity=Vector3.zero;
            bool ok=Flat(foot-goal).magnitude<.09f&&Flat(foot-partner).magnitude<1.55f;
            if(!ok)Debug.Log($"RIDGE stuck {foot} {partner} target {goal}");
            return ok;
        }
        bool Ride(){
            if(!TryLift()||ridingLift!=h)return false;
            for(int i=0;i<1600&&ridingLift!=null;i++)Step();
            return ridingLift==null;
        }
        Leave();ToggleTerrace(true);
        var departure=foot;
        float length=GardenDistance(out _,out _);
        bool safe=walking&&gardenGuide==3&&westGuide;
        for(int i=1;i<westTrail.Length&&safe;i++)safe=To(westTrail[i]);
        safe=safe&&GardenDistance(out _,out _)<.7f&&Ride()&&rooftop==h&&To(h.World(0,h.roof,7.57f))&&To(west);
        Debug.Log($"RIDGE from B1 {safe} distance {length:F1}");
        if(!safe){EndPair();yield break;}
        safe&=CanStand(foot,false)&&CanStand(partner,false);
        walkYaw=lookYaw=285;lookPitch=-1.1f;
        glassPower=8;Spot(true,0);WalkCamera();s.sky=0;LightPreset();
        inspecting=hideHud=false;yield return Capture(dir,"ridgeGlass");
        bool zoom=spotting&&Mathf.Abs(cam.fieldOfView-SightFov)<.01f;
        Spot(true,26);MouseLook(16,0);WalkCamera();
        zoom&=glassPower==16&&Mathf.Abs(lookYaw-288)<.01f;
        yield return Capture(dir,"ridgeSnow");
        s.sky=1;LightPreset();lookYaw=301;WalkCamera();
        yield return Capture(dir,"ridgeLight");
        inspecting=hideHud=true;
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-ridgeMovie")>=0){
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var end=new WaitForEndOfFrame();
            int number=0;
            IEnumerator Clip(int sky,float from,float to,float power,float target,float pitch){
                s.sky=sky;LightPreset();
                for(int i=-12;i<150;i++){
                    float t=Mathf.SmoothStep(0,1,i/149f);
                    lookYaw=Mathf.Lerp(from,to,t);lookPitch=pitch;
                    glassPower=Mathf.Lerp(power,target,t);
                    WalkCamera();yield return end;
                    if(i<0)continue;
                    frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,number.ToString("D4")+".jpg"),frame.EncodeToJPG(95));number++;
                }
            }
            yield return Clip(0,275,285,3,11,-1.1f);
            yield return Clip(0,285,291,11,16,-1.1f);
            yield return Clip(1,296,302,13,16,-1.14f);
            Destroy(frame);EndPair();
            Debug.Log($"MOVIE peaks {safe&&zoom} frames {number}");yield break;
        }
        lookPitch=-1.28f;
        var ms=new double[240];double sum=0;
        for(int i=0;i<12;i++){lookYaw=278;WalkCamera();yield return null;}
        double stamp=Time.realtimeSinceStartupAsDouble;
        for(int i=0;i<ms.Length;i++){
            lookYaw=278+i*.108f;WalkCamera();yield return null;
            double now=Time.realtimeSinceStartupAsDouble;
            ms[i]=(now-stamp)*1000;stamp=now;sum+=ms[i];
        }
        System.Array.Sort(ms);
        Debug.Log($"RIDGE pan {ms.Length} fps {240000/sum:F2} p95 {ms[227]:F2} max {ms[239]:F2}");
        Dress(true);Spot(true,-50);WalkCamera();zoom&=walkKid&&glassPower==2;
        Spot(false,0);WalkCamera();zoom&=!spotting&&!eyes;
        bool returned=To(h.World(0,h.roof,6.74f))&&To(h.World(0,h.roof,4.47f))&&Ride()&&rooftop==null&&gardenGuide==4;
        for(int i=westTrail.Length-2;i>0&&returned;i--)returned=To(westTrail[i]);
        if(returned&&To(departure))Board();
        returned&=!walking&&gardenGuide==0;
        if(walking)EndPair();
        Debug.Log($"RIDGE back {returned}");
        zoom&=!spotting&&rooftop==null;
        inspecting=hideHud=true;glassPower=8;
        Debug.Log($"RIDGE lookout {safe} controls {zoom}");
        yield return Shot("Drive",P(-96,1.7f,67),355,3,53,0);
        Visit(Places[7]);
        yield return Shot("Lake",P(-1635,4,-10356),266,-.73f,11,1);
        yield return Shot("Park",P(-1830,61,-10200),285,8,33,0);
        Visit(Places[10]);
        yield return Shot("River",P(-1575,140,7117),280,6,34,0);
        yield return Shot("Jinjiang",P(-1808,206,7117),63,3,29,1);
        Visit(Places[3]);
        yield return Shot("Finance",P(-2853,157,9611),315,2,28,1);
        yield return Shot("High",P(-3150,202,9741),268,-.1f,10,0);
        Debug.Log("RIDGE COMPLETE");
    }
}
