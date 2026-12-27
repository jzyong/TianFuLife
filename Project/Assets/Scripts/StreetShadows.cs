using UnityEngine;
using UnityEngine.Rendering;
using System.Linq;

public partial class Chengdu {
    // Reuse the existing low-detail meshes only for the directional shadow.
    // The main camera continues to choose its LOD by projected size.
    Renderer[] shadowSources;
    (MeshFilter filter, Material material)[] shadowParts;
    bool simpleShadow;
    LODGroup exterior;
    bool chaseLOD;
    void ExteriorDetail(){
        if(s.car!=0||!exterior)return;
        // A normal chase view covers only a fraction of the screen. Use the
        // authored middle LOD here. Restore automatic selection for closeups.
        bool chase=quality<3&&!walking&&s.view==0&&photoAngle<0&&!inspecting&&
            (cam.transform.position-body.position).sqrMagnitude>36;
        if(chase==chaseLOD)return;
        exterior.ForceLOD(chase?1:-1);
        chaseLOD=chase;
    }
    void PrepareVehicleShadows(Transform model){
        simpleShadow=false;
        exterior=model.GetComponent<LODGroup>();
        chaseLOD=false;
        var levels=exterior.GetLODs();
        shadowSources=levels.SelectMany(l=>l.renderers)
            .Where(r=>r.shadowCastingMode==ShadowCastingMode.On).ToArray();
        shadowParts=levels[^1].renderers.Where(r=>r.shadowCastingMode==ShadowCastingMode.On)
            .Select(r=>(r.GetComponent<MeshFilter>(),r.sharedMaterial)).ToArray();
    }
    void DrawVehicleShadows(){
        if(s.car!=0||shadowParts==null)return;
        ExteriorDetail();
        bool simple=quality<3&&!walking&&s.view==0&&photoAngle<0&&!inspecting;
        if(simple!=simpleShadow){
            foreach(var r in shadowSources)r.shadowCastingMode=simple?ShadowCastingMode.Off:ShadowCastingMode.On;
            simpleShadow=simple;
        }
        if(!simple)return;
        foreach(var (filter,material) in shadowParts){
            if(!filter.gameObject.activeInHierarchy)continue;
            var settings=new RenderParams(material){
                camera=cam,shadowCastingMode=ShadowCastingMode.ShadowsOnly,
                receiveShadows=false,lightProbeUsage=LightProbeUsage.Off
            };
            // Read the live filter so impact deformation and repairs stay in sync.
            Graphics.RenderMesh(settings,filter.sharedMesh,0,filter.transform.localToWorldMatrix);
        }
    }
}
