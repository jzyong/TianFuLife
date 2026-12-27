using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public partial class Chengdu {
    IEnumerator CrownRun(string dir){
        Directory.CreateDirectory(dir);
        tripTesting=true;Time.timeScale=0;
        Quality(2);StartAt(0);
        s.sky=0;LightPreset();s.mirror=true;
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<60;i++)Stream(XZ(-103,63),true);
        bool mirror=true;
        foreach(var sign in new[]{-1,1}){
            s.speed=-1;s.steer=sign*.85f;s.chassis.steering=s.steer*.49f;Sync();
            yield return Capture(dir,sign<0?"left":"right");
            mirror&=RearVisible&&rear.enabled&&lastRearFrame==Time.frameCount;
        }
        s.mirror=false;s.speed=0;s.steer=s.chassis.steering=0;Sync();
        yield return Capture(dir,"bay");
        Debug.Log($"CROWN rear {mirror} off {!rear.enabled&&!RearVisible}");
        s.mirror=true;s.yaw=-90;
        foreach(int x in new[]{-20,-34,-51,-66}){
            s.p=XZ(x,2);s.p.y=FloorY(s.p,true);Sync();
            yield return Capture(dir,"ramp"+(-x));
        }
        s.basement=false;s.p=P(-103.78f,.04f,63.26f);s.yaw=-33.5f;Sync();
        for(int q=0;q<=3;q++){
            Quality(q);
            yield return Capture(dir,"quality"+q);
            bool shortView=chaseLOD&&simpleShadow;
            bool valid=shadowParts.Length>0&&shadowSources.Length>0&&
                shadowSources.All(r=>r.shadowCastingMode==(q==3?ShadowCastingMode.On:ShadowCastingMode.Off))&&
                canopyCasters.All(g=>g.mesh&&g.mesh.vertexCount>0&&g.instances.Count==0);
            Debug.Log($"CROWN quality {q} shadow {valid} chase {shortView}");
        }
        Quality(2);s.view=1;Sync();
        yield return Capture(dir,"driver");
        Debug.Log($"CROWN driver {!chaseLOD&&!simpleShadow}");
        s.view=0;Sync();
        yield return Capture(dir,"chase");
        var part=shadowParts.First(e=>e.filter.sharedMesh.name.StartsWith("Body_")).filter;
        var clean=part.sharedMesh;var original=clean.vertices;
        s.damage.Bend(body,true,P(-.42f,.69f,-2.15f),.32f);
        yield return Capture(dir,"impact");
        bool bent=part.sharedMesh!=clean&&part.sharedMesh.vertices.Where((v,i)=>(v-original[i]).sqrMagnitude>.001f).Any();
        s.damage.Release();
        yield return Capture(dir,"fixed");
        Debug.Log($"CROWN impact {bent} restored {part.sharedMesh==clean} shadow {simpleShadow}");
        StartAt(3);Leave();
        yield return Capture(dir,"foot");
        Debug.Log($"CROWN foot {walking&&!simpleShadow&&!chaseLOD}");
        Debug.Log("CROWN COMPLETE");Application.Quit();
    }
}
