using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Profiling;

public partial class Chengdu {
    bool enduranceActive;
    double traceLate,tracePhysics,traceEnd,traceFirst;
    int traceSteps;
    void EndRender(UnityEngine.Rendering.ScriptableRenderContext ctx,System.Collections.Generic.List<Camera> cameras){
        traceEnd=Time.realtimeSinceStartupAsDouble;
    }
    // Ship the same opt-in benchmark that is used for release checks. Advance
    // the normal fixed-step player loop, including traffic, physics and UI.
    IEnumerator Endurance(int seconds){
        enduranceActive=true;
        AudioListener.pause=true;
        Quality(2);s.sky=2;LightPreset();s.mirror=true;
        for(int i=0;i<90;i++)yield return null;
        var routes=new[]{3,4,2,0};
        int leg=0;
        var samples=new double[12000];
        double distance=0;
        var prev=s.p;
        streamSlices=streamLoads=streamDrops=0;streamTotal=streamPeak=0;
        UnityEngine.Rendering.RenderPipelineManager.endContextRendering+=EndRender;
        Time.timeScale=4;
        Debug.Log($"SOAK start {Screen.width}x{Screen.height} duration {seconds} scale {Time.timeScale} quality {quality}");
        double origin=Time.realtimeSinceStartupAsDouble,stamp=origin,window=origin;
        int count=0,frames=0,hitches=0,slow=0,collections=GC.CollectionCount(0);
        Navigate(routes[0]);
        while(stamp-origin<seconds){
            yield return null;
            double now=Time.realtimeSinceStartupAsDouble;
            double dt=1000*(now-stamp);
            // Each interval goes from a coroutine resume to the next one.
            // Attribute stalls without enabling the development player/profiler.
            if(dt>50&&traceEnd>traceLate&&traceLate>stamp&&traceFirst>traceEnd)
                Debug.Log($"STALL t {now-origin:F3} frame {dt:F2} renderStage {(traceEnd-traceLate)*1000:F2} between {(traceFirst-traceEnd)*1000:F2} simulation {tracePhysics*1000:F2} steps {traceSteps} pos {s.p}");
            tracePhysics=0;traceSteps=0;
            stamp=now;frames++;samples[count++]=dt;
            if(dt>50)hitches++;
            if(dt>33.34)slow++;
            distance+=Vector3.Distance(prev,s.p);prev=s.p;
            if(s.parked){leg++;Navigate(routes[leg%routes.Length]);}
            if(stamp-window>=30||count==samples.Length||stamp-origin>=seconds){
                Array.Sort(samples,0,count);
                double fps=count/(stamp-window);
                int gc=GC.CollectionCount(0);
                Debug.Log($"SOAK segment {stamp-origin:F1} frames {count} fps {fps:F2} p95 {samples[(count-1)*95/100]:F2} p99 {samples[(count-1)*99/100]:F2} max {samples[count-1]:F2} over33 {slow} over50 {hitches} metres {distance:F1} tiles {resident.Count} gc {gc-collections} unityMiB {Profiler.GetTotalAllocatedMemoryLong()/1048576.0:F1} heapMiB {Profiler.GetMonoUsedSizeLong()/1048576.0:F1}");
                Debug.Log($"STREAM seconds {stamp-origin:F1} slices {streamSlices} built {streamLoads} evicted {streamDrops} totalMs {streamTotal:F3} peakMs {streamPeak:F3}");
                streamSlices=streamLoads=streamDrops=0;streamTotal=streamPeak=0;
                collections=gc;count=0;slow=hitches=0;window=stamp;
                if(seconds-(stamp-origin)<.05)break;
            }
        }
        Debug.Log($"SOAK complete wall {stamp-origin:F2} simulation {s.clock:F1} frames {frames} fps {frames/(stamp-origin):F2} metres {distance:F1} legs {leg}");
        UnityEngine.Rendering.RenderPipelineManager.endContextRendering-=EndRender;
        Time.timeScale=1;Application.Quit();
    }
}
