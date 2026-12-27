using System.Collections;
using UnityEngine;

public partial class Chengdu {
    IEnumerator StrollRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-walkMovie")>=0)
            yield return WalkMovie(dir);
        else yield return StrollViews(dir);
        Application.Quit();
    }
    IEnumerator StrollViews(string dir){
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        if(walking)EndPair();if(mode!=0)Switch(0);
        StartAt(3);Quality(2);s.sky=1;LightPreset();
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<56;i++)Stream(s.p,true);
        Physics.SyncTransforms();Leave();
        shoulder=0;footZoom=3.65f;
        int errors=0,steps=0;
        float min=50,max=0,jump=0;
        void Tick(Vector3 move){
            var old=partner;
            inputStep=move;WalkTick(.02f);s.clock+=.02f;steps++;
            if(!CanStand(partner,false))errors++;
            float gap=Flat(foot-partner).magnitude;
            jump=Mathf.Max(jump,Flat(old-partner).magnitude);
            min=Mathf.Min(gap,min);max=Mathf.Max(gap,max);
        }
        bool Go(float x,float z){
            var p=XZ(x,z);
            for(int j=0;j<1900&&Flat(p-foot).magnitude>.04f;j++)
                Tick(Flat(p-foot).normalized*(walkKid?1.344f:1.68f));
            if(Flat(p-foot).magnitude<.05f)return true;
            Debug.Log($"STROLL blocked {foot} partner {partner} aim {p}");return false;
        }
        IEnumerator View(string id,float yaw,float pitch,bool first=false){
            eyes=first;lookYaw=yaw;lookPitch=pitch;cameraArm=-1;WalkCamera();
            yield return Capture(dir,"stroll"+id);
        }
        bool early=walking&&Go(-3293.38f,10024.7f)&&Go(-3285,10024)&&Go(-3268,10024);
        Debug.Log($"STROLL early {early} foot {foot} partner {partner}");
        yield return View("Back",90,11);
        yield return View("Profile",218,6);
        yield return View("Front",270,7);
        var a1=foot;var b1=partner;Dress(true);
        bool swap=foot==b1&&partner==a1&&walkKid;
        yield return View("Child",90,1,true);
        float after=foot.z;
        bool open=Go(-3248,after);
        float lateral=Mathf.Abs(foot.z-partner.z),lag=foot.x-partner.x;
        yield return View("Lead",90,10);
        yield return View("Aside",walkYaw-93,-9,true);
        Dress(false);
        bool approach=Go(-3210.415f,10024)&&Go(-3210.415f,10031.8f);
        float neck=Mathf.Abs(foot.x-partner.x),behind=foot.z-partner.z;
        Debug.Log($"STROLL switch {swap} open {open} side {lateral:F3} lag {lag:F3} narrow {approach} spread {neck:F3} behind {behind:F3} at {foot} buddy {partner}");
        yield return View("Gap",0,24);
        bool exit=Go(-3210.415f,10038);
        for(int i=0;i<25;i++)Tick(Vector3.zero);
        yield return View("Clear",153,10);
        bool back=Go(-3210.415f,10024)&&Go(-3228,10024);
        s.sky=3;LightPreset();
        yield return View("Evening",270,6);
        Debug.Log($"STROLL return {exit&&back} steps {steps} hits {errors} gap {min:F3} {max:F3} jump {jump:F4} finish {foot} partner {partner}");
        ChangeFormation();
        bool single=Go(-3240,10024)&&Mathf.Abs(foot.z-partner.z)<.04f&&partner.x-foot.x>.84f;
        yield return View("Single",270,24);
        ChangeFormation();min=10;max=jump=0;errors=steps=0;
        bool turn=Go(-3228,10024)&&Go(-3258,10024);
        float drift=0,ground=0,air=0;int contacts=0;
        for(int k=0;k<2;k++){
            Dress(k==1);
            float size=walkKid?.735f:1;
            for(int leg=0;leg<2;leg++){
                Vector3 planted=default;
                for(int j=0;j<=50;j++){
                    float u=j*.0128f;
                    avatar.Pose(foot+Vector3.right*(size*1.01f*u),90,u+leg,1,s.clock,1);
                    var ankle=avatar.Ankle(leg);
                    if(j==0)planted=ankle;
                    drift=Mathf.Max(drift,(ankle-planted).magnitude);
                    ground=Mathf.Max(ground,Mathf.Abs(ankle.y-foot.y-.088f*size));
                    contacts++;
                }
                avatar.Pose(foot,90,.82f+leg,1,s.clock,1);
                air=Mathf.Max(air,Mathf.Min(avatar.Ankle(0).y,avatar.Ankle(1).y)-foot.y-.088f*size);
            }
            for(int i=0;i<136;i++)Tick(Vector3.left*(walkKid?2.76f:3.45f));
            turn&=jog>.99f;
            if(k==0)yield return View("Run",164,6);
        }
        Debug.Log($"STROLL sprint {turn} single {single} steps {steps} hits {errors} gap {min:F3} {max:F3} jump {jump:F4}");
        Debug.Log($"STROLL contacts {contacts} drift {drift:F5} vertical {ground:F5} flight {air:F4}");
        eyes=true;lookPitch=0;lookYaw=90;
        var oldPartner=partner;
        partner=foot+Vector3.right*.54f;
        buddy.Pose(partner,90,0,0,s.clock);WalkCamera();
        bool hidden=buddyOccluded;
        yield return Capture(dir,"strollNear");
        lookYaw=0;WalkCamera();bool restored=!buddyOccluded;
        partner=oldPartner;buddy.Pose(partner,90,0,0,s.clock);
        Debug.Log($"STROLL camera near {hidden} clear {restored}");
        EndPair();Debug.Log("STROLL COMPLETE");
    }

    // Reproducible capture. Two simulation ticks per recorded frame.
    // Reuse the actual walking controller and orbit camera throughout.
    IEnumerator WalkMovie(string dir){
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        StartAt(3);Quality(2);s.sky=1;LightPreset();
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<56;i++)Stream(s.p,true);
        Physics.SyncTransforms();Leave();
        var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        var end=new WaitForEndOfFrame();
        int number=0;
        void Move(Vector3 d){
            inputStep=d;WalkTick(.02f);s.clock+=.02f;
        }
        bool Go(float x,float z){
            var p=XZ(x,z);
            for(int j=0;j<1600&&Flat(p-foot).magnitude>.04f;j++)
                Move(Flat(p-foot).normalized*1.68f);
            return Flat(p-foot).magnitude<.05f;
        }
        IEnumerator Shoot(int length,Vector3 velocity,float from,float to,float down){
            cameraArm=-1;footZoom=3.8f;
            for(int i=-12;i<length;i++){
                if(i>=0){Move(velocity);Move(velocity);}
                lookYaw=Mathf.SmoothStep(from,to,i/(float)(length-1));lookPitch=down;
                WalkCamera();yield return end;
                if(i<0)continue;
                frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,number.ToString("D4")+".jpg"),frame.EncodeToJPG(96));number++;
            }
        }
        bool route=Go(-3293.38f,10024.7f)&&Go(-3285,10024)&&Go(-3266,10024);
        yield return Shoot(135,Vector3.right*1.68f,90,212,9);
        Dress(true);eyes=true;
        yield return Shoot(85,Vector3.right*1.344f,90,-7,-7);
        eyes=false;
        yield return Shoot(90,Vector3.right*1.344f,65,110,10);
        Dress(false);
        route&=Go(-3210.415f,10024);
        yield return Shoot(178,Vector3.forward*1.68f,0,0,26);
        route&=Go(-3210.415f,10024)&&Go(-3224,10024);
        s.sky=3;LightPreset();
        yield return Shoot(120,Vector3.left*3.45f,205,265,7);
        Destroy(frame);EndPair();
        Debug.Log($"MOVIE walk {route} frames {number} finish {foot}");
    }
}
