using UnityEngine;
using System.Collections;
using System.IO;

public partial class Chengdu {
    IEnumerator TideRun(string dir){
        Directory.CreateDirectory(dir);
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        StartAt(4);Quality(2);
        Vector3 V(float x,float h,float z)=>CentrePoint(x,h,z);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<65;i++)Stream(s.p,true);
        IEnumerator Frame(string id,Vector3 p,Vector3 target,float lens,int sky){
            s.sky=sky;LightPreset();cam.transform.position=p;cam.transform.LookAt(target);cam.fieldOfView=lens;
            yield return Capture(dir,id);
        }
        yield return Frame("axis",V(547,18,0),V(212,54,0),58,0);
        yield return Frame("sun",V(562,25,-182),V(212,49,-30),56,1);
        yield return Frame("portal",V(259,2,114),V(222,8,128),43,0);
        yield return Frame("night",V(546,24,-130),V(212,43,0),59,3);
        yield return Frame("door",V(235,1.65f,13),V(215,3,7),57,2);
        yield return Frame("forecourt",V(260,2,29),V(219,5,8),67,3);
        yield return Frame("arc",V(280,12,-23),V(239,1,8),58,1);
        bool clear=true,solid=true,road=true;
        for(int z=-70;z<=70;z++){
            clear&=CanStand(V(232,.04f,z),false);
            road&=!solids.Hits(CarAt(V(293,.04f,z),centreYaw));
            solid&=!CanStand(V(214.49f+.00038f*z*z,.04f,z),false);
        }
        foreach(int z in new[]{-230,-128,128,230})solid&=!CanStand(V(Mathf.Abs(z)>200?227:220,.04f,z),false);
        foreach(int side in new[]{-1,1})foreach(float x in new[]{237f,264f}){
            var post=V(x,0,side*39);
            solid&=!CanStand(post,false)&&StreetHit(CarAt(post,centreYaw));
        }
        Debug.Log($"TIDE collision clear {clear} road {road} walls {solid}");
        Leave();var start=foot;var ahead=foot+Q(s.yaw)*Vector3.forward*3.7f;
        float maxGap=0,distance=0;
        bool Go(Vector3 p){
            for(int k=0;k<2000&&Flat(foot-p).sqrMagnitude>.01f;k++){
                inputStep=Flat(p-foot).normalized*2.87f;
                var prev=foot;
                WalkTick(.02f);s.clock+=.02f;
                maxGap=Mathf.Max(maxGap,Flat(foot-partner).magnitude);
                distance+=Flat(foot-prev).magnitude;
            }
            inputStep=footVelocity=Vector3.zero;
            return Flat(foot-p).sqrMagnitude<.0225f;
        }
        bool arrived=walking&&!ChangeSeaScreen()&&Go(ahead)&&Go(V(282,0,7))&&Go(V(269,0,0));
        Debug.Log($"TIDE approach {arrived} at {CentreUV(foot)}");
        bool themes=true;
        for(int i=0;i<3;i++){
            var prev=tideFrame;
            themes&=ChangeSeaScreen()&&tideTheme==(i+1)%3;
            s.clock+=2;
            yield return Frame("theme"+tideTheme,V(274,2,0),ScreenCentre,33,i==0?1:i==1?3:0);
            themes&=tideScreen&&tideScreen.IsCreated()&&tideFrame!=prev;
        }
        s.clock+=2;
        yield return Frame("motion",V(274,2,0),ScreenCentre,33,0);
        for(int q=0;q<=3;q++){
            Quality(q);yield return null;yield return null;
            themes&=tideScreen&&tideScreen.width==(q<2?1024:2048);
        }
        Quality(2);
        for(int n=0;n<65;n++)WalkTick(.02f);
        inspecting=hideHud=false;
        yield return Capture(dir,"play");
        inspecting=hideHud=true;
        bool before=walkKid;Dress(!walkKid);
        bool back=Go(V(282,0,7))&&Go(ahead)&&Go(start);
        bool swap=walkKid!=before;
        var dest=CentreUV(foot);
        Board();
        Debug.Log($"TIDE pair back {back} switch {swap} boarded {!walking} length {distance:F1} max {maxGap:F2} at {dest}");
        var eye=cam.transform.position;cam.transform.position=V(1200,0,0);
        yield return null;yield return null;
        bool released=!tideScreen&&!waveBrush;
        cam.transform.position=eye;yield return null;yield return null;
        Debug.Log($"TIDE mural {themes} released {released} restored {tideScreen&&tideScreen.IsCreated()}");
        Debug.Log("TIDE COMPLETE");Application.Quit();
    }
}
