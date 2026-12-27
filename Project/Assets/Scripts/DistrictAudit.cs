using System.Collections;
using System.IO;
using Unity.Profiling;
using UnityEngine;

public partial class Chengdu {
    // Repeatable camera path through the Wan Dong bend. Fixed world, no
    // route solver, no changes in traffic or random signal waits across runs.
    IEnumerator DistrictRun(string dir){
        Directory.CreateDirectory(dir);
        tripTesting=true;Time.timeScale=0;StartAt(0);Quality(2);
        Application.targetFrameRate=60;
        s.basement=false;s.sky=2;s.mirror=true;LightPreset();
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<50;i++)Stream(XZ(-120,83),true);
        using var triangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
        using var calls=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
        var filters=city.GetComponentsInChildren<MeshFilter>();
        long Faces(Mesh m){
            long count=0;
            for(int i=0;i<m.subMeshCount;i++)count+=m.GetIndexCount(i);
            return count/3;
        }
        void Volume(string key,Camera view){
            var frustum=GeometryUtility.CalculateFrustumPlanes(view);
            long total=0;int objects=0,materials=0;
            foreach(var mf in filters){
                if(!mf||!mf.sharedMesh||!mf.gameObject.activeInHierarchy)continue;
                var r=mf.GetComponent<Renderer>();
                if(!r||!r.enabled||(view.cullingMask&(1<<mf.gameObject.layer))==0)continue;
                if(!GeometryUtility.TestPlanesAABB(frustum,r.bounds))continue;
                float cut=view==cam?ranges[mf.gameObject.layer]:0;
                if(cut>0&&r.bounds.SqrDistance(view.transform.position)>cut*cut)continue;
                objects++;materials+=mf.sharedMesh.subMeshCount;total+=Faces(mf.sharedMesh);
            }
            Debug.Log($"DISTRICT bounds {key} objects {objects} materials {materials} faces {total}");
        }
        var origin=P(-103.78f,.04f,63.26f);
        void Place(float t){
            s.yaw=-33.5f;s.p=origin+Q(s.yaw)*Vector3.forward*(t*59);
            s.spin=t*59/Chassis.Radius*Mathf.Rad2Deg;Sync();
        }
        Place(0);
        for(int i=0;i<95;i++)yield return null;
        Debug.Log($"DISTRICT counters tris {triangles.Valid} draws {calls.Valid} resolution {Screen.width}x{Screen.height}");
        const int frames=300;
        var samples=new double[frames];
        for(int run=0;run<3;run++){
            Place(0);
            for(int j=0;j<30;j++)yield return null;
            double start=Time.realtimeSinceStartupAsDouble,last=start;
            long tris=0,draws=0;int over=0;
            for(int i=0;i<frames;i++){
                Place(i/(frames-1f));
                yield return null;
                double now=Time.realtimeSinceStartupAsDouble;
                samples[i]=(now-last)*1000;last=now;
                if(samples[i]>33.34)over++;
                if(triangles.Valid)tris+=triangles.LastValue;
                if(calls.Valid)draws+=calls.LastValue;
            }
            System.Array.Sort(samples);
            Debug.Log($"DISTRICT pass {run} frames {frames} fps {frames/(last-start):F2} p95 {samples[284]:F2} max {samples[299]:F2} over33 {over} triangles {tris/frames} draws {draws/frames}");
        }
        foreach(int percent in new[]{0,50,90}){
            Place(percent*.01f);
            string key="road"+percent;
            yield return Capture(dir,key);
            Volume(key,cam);Volume(key+"Rear",rear);
        }
        inspecting=hideHud=true;
        IEnumerator View(string key,Vector3 pos,Vector3 aim,float fov,int sky){
            s.sky=sky;LightPreset();cam.transform.position=pos;cam.transform.LookAt(aim);cam.fieldOfView=fov;
            yield return Capture(dir,key);Volume(key,cam);
        }
        yield return View("windows",P(-126,14,187),P(-105,12,219),34,0);
        yield return View("night",P(-73,60,-2),P(-210,37,-53),44,3);
        yield return View("high",P(-86,235,110),P(-117,0,309),42,0);
        yield return View("zoom",P(-86,112,40),P(-105,32,313),7,1);
        Place(0);inspecting=hideHud=true;
        var lane=streets.Find(LexueMouth);
        var f=lane.Dir;var r=Right(f);
        var cross=LexueNode-f*11;
        int closed=0,broken=0,posts=0;
        foreach(var entry in branches){
            if(entry.Value.Count!=3)continue;
            int sides=0;
            foreach(var edge in entry.Value)for(int k=-1;k<=1;k+=2)
                if(ThroughShoulder(edge,entry.Key,k*(edge.w*.5f-WhiteInset),out _))sides++;
            if(sides==2)closed++;else if(sides!=0)broken++;
        }
        foreach(var p in new[]{LanePost(f),WanPost}){
            if(!roadSurface.Hits(Foot(p))&&!CanStand(p,false)&&StreetHit(CarAt(p,0))&&CanStand(p-Right(p==WanPost?WanTangent:f),false))posts++;
        }
        Debug.Log($"DISTRICT shoulders {closed} broken {broken} posts {posts} wan {ThroughShoulder(branches[LexueNode].Find(e=>e.name=="万东北一路"&&e.a==LexueNode),LexueNode,-3.8f,out _)}");
        int checkedPaths=0,missing=0,drops=0;
        foreach(var seg in streets){
            if(seg.b==GateNode||!WanBend(seg)||float.IsNaN(seg.seamOut)||!vergeOutgoing.TryGetValue((seg.name,seg.b),out var following))continue;
            var turn=Joint(seg,following);
            foreach(float distance in new[]{4.32f,4.86f,5.55f,6.85f})for(int sign=-1;sign<=1;sign+=2){
                var q=seg.b+turn*distance*sign;
                for(int j=-14;j<=14;j++){
                    var at=q+(j<0?seg.Dir:following.Dir)*(.045f*j);
                    checkedPaths++;
                    if(!paving.Hits(new Hull(at,0,.012f,.012f))&&!OnBendSlab(at))missing++;
                    if(WalkingHeight(at,false)<.1f)drops++;
                }
            }
        }
        Debug.Log($"DISTRICT bends restored {restoredSlabs} samples {checkedPaths} gaps {missing} drops {drops}");
        yield return View("bend",P(-94,6.2f,58),P(-110,0,67),49,0);
        yield return View("plan",LexueNode+P(-3,37,-4),LexueNode-f*6,46,0);
        yield return View("plate",WanPost-Right(WanTangent)*5-WanTangent*2+Vector3.up*1.7f,WanPost+Vector3.up*2.4f,37,0);
        yield return View("lane",cross-r*1.5f-f*4+Vector3.up*1.65f,LanePost(f)+Vector3.up*1.95f,34,0);
        walking=true;footBelow=eyes=false;walkYaw=lookYaw=Yaw(r);footZoom=3.65f;
        foot=cross-r*5.68f+Vector3.up*.14f;
        footVelocity=inputStep=Vector3.zero;StartPair(false,foot-r*.92f);
        bool WalkTo(Vector3 goal){
            for(int i=0;i<640&&Flat(foot-goal).sqrMagnitude>.0025f;i++){
                inputStep=Flat(goal-foot).normalized*(walkKid?1.344f:1.68f);
                WalkTick(.02f);s.clock+=.02f;
            }
            inputStep=footVelocity=Vector3.zero;
            return Flat(foot-goal).magnitude<.09f&&Flat(foot-partner).magnitude<1.55f&&CanStand(partner,false);
        }
        float maxStep=0,h=WalkingHeight(cross-r*5.68f,false);
        for(int i=1;i<=568;i++){
            float y=WalkingHeight(cross+r*(i*.02f-5.68f),false);
            maxStep=Mathf.Max(maxStep,Mathf.Abs(y-h));h=y;
        }
        Debug.Log($"DISTRICT curb mm {maxStep*1000:F3}");
        yield return View("ramp",cross-r*5.98f-f*2.1f+Vector3.up*1.8f,cross+r*1.3f,55,0);
        bool reached=WalkTo(cross+r*5.68f);
        lookPitch=6;lookYaw=Yaw(r-f*.58f);WalkCamera();yield return Capture(dir,"pair");
        Dress(true);
        bool returned=walkKid&&WalkTo(cross-r*5.68f);
        lookPitch=9;lookYaw=Yaw(f-r*.54f);WalkCamera();yield return Capture(dir,"back");
        Debug.Log($"DISTRICT walk {reached} return {returned} at {foot} {partner}");
        EndPair();
        Debug.Log("DISTRICT COMPLETE");Application.Quit();
    }
}
