using System.Collections;
using UnityEngine;

public partial class Chengdu {
    readonly Color[] blueSamples=new Color[2*16*36];
    void CheckLightFrame(Texture2D image,bool first){
        int[] changed=new int[2],error=new int[2];
        for(int k=0;k<2;k++)for(int i=0;i<16;i++)for(int j=0;j<36;j++){
            var c=image.GetPixelBilinear(.402f+.118f*k+.0047f*i,.26f+.016f*j);
            int index=k*576+i*36+j;
            if(first){blueSamples[index]=c;continue;}
            var delta=c-blueSamples[index];
            if(Mathf.Abs(delta.r)+Mathf.Abs(delta.g)+Mathf.Abs(delta.b)>.11f)changed[k]++;
            if(c.g<.03f&&c.b>.62f&&c.r>.62f)error[k]++;
        }
        if(!first)Debug.Log($"TWINS pixels {changed[0]} {changed[1]} magenta {error[0]} {error[1]}");
    }
    IEnumerator TwinRun(string dir){
        System.IO.Directory.CreateDirectory(dir);yield return TwinViews(dir);Application.Quit();
    }
    IEnumerator TwinViews(string dir){
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        if(walking)EndPair();if(mode!=0)Switch(0);
        StartAt(3);Quality(2);
        foreach(var car in job.agents)car.t.position=car.cachedPosition=P(0,-90,0);
        for(int i=0;i<56;i++)Stream(s.p,true);
        Physics.SyncTransforms();
        Debug.Log($"TWINS bay {s.p} yaw {s.yaw} aisle {s.aisle}");
        IEnumerator Shot(string name,Vector3 p,Vector3 target,float angle,int sky,float time=0){
            s.sky=sky;s.clock=time;LightPreset();
            cam.transform.position=p;cam.transform.LookAt(target);cam.fieldOfView=angle;
            yield return Capture(dir,"twin"+name);
        }
        var axis=P(-3248,102,10024);
        yield return Shot("Axis",P(-3555,16,10014),axis,43,0);
        yield return Shot("Blue",P(-3555,16,10014),axis,43,3,1.25f);
        yield return Shot("Dusk",P(-3030,119,9948),axis,66,1);
        yield return Shot("Road",P(-3386,2.45f,10015),P(-3244,21,10023),62,0);
        yield return Shot("Plan",P(-3314,78,10024),P(-3244,0,10024),61,0);
        yield return Shot("Door",P(-3295,1.63f,10015),P(-3245,8,10020),68,1);
        yield return Shot("Weave",P(-3290,72,9946),P(-3259,80,9990),45,0);
        yield return Shot("Silk",P(-3415,42,10014),axis,73,3,10);
        yield return Shot("Garden",P(-3160,2,10024),P(-3248,14,10024),65,3,10);
        yield return Shot("Walkway",P(-3333,1.6f,10008.86f),P(-3277,4,10021),61,0);
        yield return Shot("Crossing",P(-3356,42,10020),P(-3302,0,10021),49,0);
        yield return Shot("Street",P(-3438,1.75f,10014),P(-3248,82,10024),70,3,6);
        int count=0,misses=0,wrong=0;
        foreach(var family in new[]{financeOutlines,petalOutlines})foreach(var ring in family){
            float area=0;
            for(int i=0;i<ring.Length-1;i++){
                var p=(ring[i]+ring[i+1])*.5f;
                area+=Vector3.Cross(ring[i]-ring[0],ring[i+1]-ring[0]).y;
                if(!solids.Hits(Foot(p))||CanStand(p,false)||!StreetHit(CarAt(p,0)))misses++;
                count++;
            }
            if(area<=0)wrong++;
        }
        Debug.Log($"TWINS hulls {financeOutlines.Count} petals {petalOutlines.Count} edges {count} misses {misses} winding {wrong}");
        bool free=CanStand(twinAxis,false)&&StreetHit(CarAt(twinAxis,90));
        Leave();var start=foot;
        float largest=0,total=0;
        bool Go(Vector3 p){
            if(!walking)return false;
            for(int i=0;i<3200&&Flat(p-foot).sqrMagnitude>.003f;i++){
                var last=foot;
                inputStep=Flat(p-foot).normalized*2.76f;WalkTick(.02f);
                total+=Flat(last-foot).magnitude;
                largest=Mathf.Max(largest,Flat(foot-partner).magnitude);
            }
            footVelocity=inputStep=Vector3.zero;
            if(Flat(p-foot).sqrMagnitude<.025f)return true;
            Debug.Log($"TWINS blocked at {foot} aim {p} partner {partner}");return false;
        }
        IEnumerator Look(string name,float yaw,float pitch,bool hud=false){
            lookYaw=yaw;lookPitch=pitch;cameraArm=-1;WalkCamera();
            if(hud){menu=0;inspecting=hideHud=false;}
            yield return Capture(dir,"twin"+name);
            inspecting=hideHud=true;
        }
        bool Sweep(){
            bool clear=true;
            lookPitch=0;lookYaw=90;
            for(int i=0;i<84;i++){
                MouseLook(4.6f,.5f);WalkCamera();
                clear&=cam.transform.position.y>foot.y+.16f&&Vector3.Dot(cam.transform.forward,Quaternion.Euler(lookPitch,lookYaw,0)*Vector3.forward)>.999f;
            }
            return clear&&lookPitch==-82;
        }
        var apron=XZ(-3293.38f,10024.7f);
        bool reach=Go(apron)&&Go(XZ(-3285,10024))&&Go(twinAxis);
        bool orbit=Sweep();
        yield return Look("Crown",181,-76);
        Dress(true);orbit&=Sweep();
        yield return Look("Pair",120,9);
        var mark=XZ(-3151,10024);
        bool grove=Go(mark)&&Go(XZ(-3145.21f,10020.75f));
        yield return Look("Bench",82,8,true);
        bool sit=TakeSeat();
        for(int i=0;i<90;i++)WalkTick(.02f);
        sit&=seatSite==financeSeatStart&&seatProgress==1;
        Dress(false);
        yield return Look("Rest",63,10);
        eyes=true;
        yield return Look("Sky",-90,-32);
        eyes=false;avatar.Visible(true);
        if(seated)TakeSeat();
        for(int i=0;i<90;i++)WalkTick(.02f);
        bool back=Go(mark)&&Go(twinAxis)&&Go(XZ(-3285,10024))&&Go(apron)&&Go(start);
        if(back)Board();
        Debug.Log($"TWINS plaza {free} axis {reach} look {orbit} grove {grove} seat {sit} back {back} car {!walking} length {total:F2} gap {largest:F3}");
        if(walking)EndPair();
        // Repeat the identical camera at a later simulation time to verify both screens.
        yield return Shot("Flow",P(-3555,16,10014),axis,43,3,10);
        int changed=0,lastTick=printTick;
        var ms=new double[240];double sum=0;
        double stamp=Time.realtimeSinceStartupAsDouble;
        for(int i=0;i<ms.Length;i++){
            s.clock=10+i/60f;
            cam.transform.position=P(-3555+i*.36f,16,10014);
            cam.transform.LookAt(axis);cam.fieldOfView=43+i*.056f;
            yield return null;
            if(printTick!=lastTick){changed++;lastTick=printTick;}
            double now=Time.realtimeSinceStartupAsDouble;ms[i]=(now-stamp)*1000;stamp=now;sum+=ms[i];
        }
        System.Array.Sort(ms);
        bool maps=iceBrush&&iceBrush.shader.isSupported&&towerPrint[0].IsCreated()&&towerPrint[1].IsCreated()&&petalPrint.IsCreated();
        Debug.Log($"TWINS lights {maps} changes {changed} frames {ms.Length} fps {240000/sum:F2} p95 {ms[227]:F2} max {ms[239]:F2}");
        TwinLights(Vector3.zero);
        bool release=!towerPrint[0]&&!towerPrint[1]&&!petalPrint&&!iceBrush;
        s.sky=0;LightPreset();TwinLights(axis);
        Debug.Log($"TWINS release {release} restore {towerPrint[0].IsCreated()&&towerPrint[1].IsCreated()&&petalPrint.IsCreated()}");
        Debug.Log("TWINS COMPLETE");
    }
}
