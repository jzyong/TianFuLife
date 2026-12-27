using System;
using System.Collections;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public partial class Chengdu {
    bool parkTrace;
    double traceStream,traceLife,traceTrees;
    IEnumerator ParkBench(string dir,bool probe){
        Directory.CreateDirectory(dir);
        localAudit=true;openingVisible=false;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        wander=new System.Random(9021);UnityEngine.Random.InitState(9021);
        for(int i=0;i<4;i++)Join(InputSystem.AddDevice<Gamepad>());
        yield return null;
        using var triangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
        using var calls=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
        using var alloc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
        parkTrace=true;
        RenderPipelineManager.endContextRendering+=EndRender;
        double launch=Time.realtimeSinceStartupAsDouble;
        StartLocal();
        Debug.Log($"PARK start {Screen.width}x{Screen.height} join {(Time.realtimeSinceStartupAsDouble-launch)*1000:F2}ms");
        IEnumerator Measure(string name,int n,bool orbit=false){
            int slow=0,stall=0,miss=0,changes=0,previous=quality,gc=GC.CollectionCount(0);
            long faces=0,draws=0,bytes=0;
            double[] times=new double[n];
            double render=0,physics=0,scene=0;
            var spikes=new string[10];int logged=0;
            tracePhysics=0;
            double start=Time.realtimeSinceStartupAsDouble,last=start;
            for(int i=0;i<n;i++){
                if(orbit)foreach(var p in players)p.orbit=(p.Id*90+i*360f/n)%360;
                yield return null;
                double now=Time.realtimeSinceStartupAsDouble,ms=(now-last)*1000;
                times[i]=ms;
                if(ms>20)miss++;
                if(ms>33.34)slow++;
                if(ms>50)stall++;
                double draw=(traceEnd-traceTrees)*1000;
                if(ms>40&&logged<spikes.Length)spikes[logged++]=$"PARK spike {name} frame {i} ms {ms:F2} sim {tracePhysics*1000:F2} stream {(traceStream-traceLate)*1000:F2} crowd {(traceLife-traceStream)*1000:F2} trees {(traceTrees-traceLife)*1000:F2} render {draw:F2} after {(now-traceEnd)*1000:F2} q {quality} gc {GC.CollectionCount(0)-gc}";
                last=now;render+=draw;physics+=tracePhysics*1000;scene+=(traceTrees-traceLate)*1000;
                tracePhysics=0;traceSteps=0;
                if(quality!=previous){changes++;previous=quality;}
                if(calls.Valid)draws+=calls.LastValue;
                if(triangles.Valid)faces+=triangles.LastValue;
                if(alloc.Valid)bytes+=alloc.LastValue;
            }
            Array.Sort(times);
            for(int i=0;i<logged;i++)Debug.Log(spikes[i]);
            Debug.Log($"PARK {name} n {n} fps {n/(last-start):F2} p95 {times[(n*95-1)/100]:F2} p99 {times[(n*99-1)/100]:F2} peak {times[n-1]:F2} over20 {miss} over33 {slow} over50 {stall} sim {physics/n:F2} scene {scene/n:F2} render {render/n:F2} draws {draws/n} tris {faces/n} alloc {(alloc.Valid?bytes/n:-1)} gc {GC.CollectionCount(0)-gc} q {quality} changes {changes}");
        }
        yield return Measure("entry",120);
        yield return Measure("garden",600);
        yield return Measure("orbit",600,true);
        foreach(var p in players){
            p.orbit=0;p.pos=Entries[p.Id];GardenUse(p);
            if((p.pos-playOrigin).sqrMagnitude>7*7||p.ride!=p.Id)
                Debug.LogError($"PARK FAIL ride {p.Id} at {p.pos} active {p.ride}");
        }
        yield return Measure("rides",360);
        if(probe)yield return Capture(dir,"rides");
        foreach(var p in players)if(p.ride>=0)LeaveRide(p);
        if(probe){
            adaptive=false;Quality(0);
            foreach(var p in players){p.pos=Pad(-2+p.Id*1.25f,matY,-4.35f);p.orbit=0;}
            yield return Capture(dir,"park");
            Quality(1);
            yield return Capture(dir,"balanced");
        }
        RenderPipelineManager.endContextRendering-=EndRender;
        parkTrace=false;EndLocal();Debug.Log("PARK COMPLETE");Application.Quit();
    }
}
