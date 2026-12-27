using System.Linq;
using UnityEngine;
public partial class Chengdu {
    // Share the same rig, optical surfaces and body across both distances.
    static void ConfigurePortraitLOD(Transform model){
        var meshes=model.GetComponentsInChildren<SkinnedMeshRenderer>();
        var near=meshes.Where(r=>r.name is "Face" or "Head" or "Jersey" or "Jacket").ToArray();
        var far=meshes.Where(r=>r.name is "FarFace" or "FarHead" or "FarGarment").ToArray();
        if(near.Length!=3||far.Length!=3){
            foreach(var r in far)r.enabled=false;
            Debug.LogWarning("Portrait LOD incomplete: "+model.name);return;
        }
        foreach(var r in far)r.enabled=true;
        var group=model.gameObject.AddComponent<LODGroup>();
        group.SetLODs(new[]{new LOD(.092f,near),new LOD(0,far)});
        group.localReferencePoint=model.InverseTransformPoint(near.First(r=>r.name=="Face").bounds.center);
        group.size=(model.name.StartsWith("Xiao")?.22f:.26f)/model.lossyScale.magnitude*Mathf.Sqrt(3f);
    }
    sealed class Portrait {
        readonly (SkinnedMeshRenderer mesh,int blink,int smile,int left,int right,int down,int part,int press)[] targets;
        readonly float phase,cheekLift;
        public Portrait(Transform model,float offset){
            phase=offset;cheekLift=model.name.StartsWith("Xiao")?.208f:.076f;
            targets=model.GetComponentsInChildren<SkinnedMeshRenderer>().Where(x=>x.name is "Face" or "FarFace" or "Cornea")
                .Select(x=>{
                    var m=x.sharedMesh;
                    int Index(string suffix)=>Enumerable.Range(0,m.blendShapeCount).Where(i=>m.GetBlendShapeName(i).EndsWith(suffix)).DefaultIfEmpty(-1).First();
                    return (x,Index("Blink"),Index("Smile"),Index("LookLeft"),Index("LookRight"),Index("LookDown"),Index("PartLips"),Index("PressLips"));
                }).ToArray();
            Debug.Log($"PORTRAIT controls {model.name} down {targets.Count(t=>t.down>=0)} part {targets.Count(t=>t.part>=0)}");
            Debug.Log($"PORTRAIT press {model.name} {targets.Count(t=>t.press>=0)}");
            var near=targets.Where(t=>t.mesh.name!="FarFace").ToArray();
            Debug.Log("FACE "+model.name+" "+near.Length+" "+string.Join(" ",near.Select(t=>t.mesh.name+"="+t.blink+"/"+t.smile+"/"+t.left+"/"+t.right)));
            foreach(var t in targets.Where(t=>t.mesh.name=="FarFace"))
                Debug.Log($"DISTANT FACE {model.name} {t.mesh.name} blink={t.blink} smile={t.smile}");
        }
        public void Pose(float close,float smile,float gaze=0,float down=0,float part=0,float press=0){
            close=Mathf.Lerp(close,1,cheekLift*smile);
            close=Mathf.Lerp(close,1,down*.24f);
            foreach(var t in targets){
                void Set(int i,float v){if(i>=0)t.mesh.SetBlendShapeWeight(i,100*Mathf.Clamp01(v));}
                Set(t.blink,close);Set(t.smile,smile);
                Set(t.left,-gaze*(1-close));Set(t.right,gaze*(1-close));
                Set(t.down,down*(1-close));
                Set(t.part,part*(1-smile));
                Set(t.press,press*(1-.35f*smile));
            }
        }
        public void Animate(float clock,bool driving,float steer){
            float t=clock+phase;
            // Fixations with short saccades, irregular bilateral blinks and
            // occasional double blinks. Animation follows the saved world clock.
            float at=Mathf.Repeat(t,14.92f);
            float Pulse(float start,float width){
                float u=(at-start)/width;
                return u<0||u>1?0:Mathf.SmoothStep(0,1,u<.38f?u/.38f:(1-u)/.62f);
            }
            float blink=Pulse(2.41f,.193f)+Pulse(7.18f,.246f)+Pulse(7.53f,.157f)+Pulse(10.59f,.218f);
            float smile=(driving?.12f:.18f)+(driving?.20f:.42f)*Mathf.SmoothStep(0,1,.5f+.5f*Mathf.Sin(t*.71f));
            float Fix(float start,float end)=>Mathf.SmoothStep(0,1,(at-start)*9)*Mathf.SmoothStep(0,1,(end-at)*8);
            float gaze=driving?.79f*steer-.42f*Fix(3.32f,3.93f)+.34f*Fix(8.35f,8.84f):
                .69f*Fix(.86f,2.52f)-.81f*Fix(4.67f,7.25f)+.45f*Fix(7.53f,8.25f)-.52f*Fix(10.68f,13.39f);
            gaze+=.026f*Mathf.Sin(t*7.43f)+.019f*Mathf.Sin(t*13.17f);
            // Passengers glance down. During a quiet breath their lips may
            // part without pulling the corners into an exaggerated smile.
            float down=driving?0:.81f*Fix(8.91f,10.27f)+.58f*Fix(13.38f,14.14f);
            float part=driving?0:.39f*Fix(8.75f,10.41f);
            float press=.49f*Pulse(4.14f,1.91f)+.26f*Pulse(11.72f,1.42f);
            Pose(blink,smile*(1-.89f*down),gaze,down,part,press);
        }
    }
    Portrait adult,boy;
}
