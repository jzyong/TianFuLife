using System.Collections;
using System.IO;
using UnityEngine;

public partial class Chengdu {
    // Identical camera trajectories on an urban boulevard and a local arterial.
    // Read the presented pixels, after HDRP temporal or spatial AA and tone mapping.
    IEnumerator PigmentRun(string dir){
        Directory.CreateDirectory(dir);
        inspecting=hideHud=tripTesting=true;Time.timeScale=0;
        Random.InitState(7531);StartAt(0);s.basement=false;
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        int seams=0,breaks=0,reverse=0;
        foreach(var pair in branches){
            if(pair.Value.Count!=2)continue;
            var a=pair.Value[0];var b=pair.Value[1];var node=pair.Key;
            if(!HasDashes(a)||a.count!=b.count||float.IsNaN(node==a.a?a.seamIn:a.seamOut))continue;
            float Phase(Street e)=>e.dashOrigin+(node==e.b?Vector3.Distance(e.a,e.b):0);
            float sum=Phase(a);
            if((a.a==node)==(b.a==node)){sum=4-sum;reverse++;}
            float gap=Mathf.Abs(Mathf.Repeat(sum-Phase(b)+5,10)-5);
            if(float.IsNaN(gap)||gap>.002f)breaks++;
            seams++;
        }
        Debug.Log($"INK joints {seams} reversed {reverse} breaks {breaks}");
        cam.fieldOfView=56;cam.nearClipPlane=.15f;
        const int w=896,h=216;
        var crop=new Texture2D(w,h,TextureFormat.RGB24,false);
        var eof=new WaitForEndOfFrame();
        foreach(var avenue in new[]{true,false}){
            var edge=streets.Find(e=>Flat(e.a-(avenue?XZ(-2935.45f,10724.16f):XZ(-181.06f,172.74f))).sqrMagnitude<.01f&&
                (e.b-e.a).sqrMagnitude>225*225);
            var f=edge.Dir;var r=Right(f);
            var start=edge.a+f*(avenue?105:23)+r*(edge.Shift+edge.w*.5f-edge.pitch*1.5f);
            s.p=start-f*40;s.yaw=Yaw(f);Sync();
            for(int i=0;i<54;i++)Stream(start+f*52,true);
            LightPreset();exposure.fixedExposure.value=Daylight;
            foreach(int q in new[]{2,0}){
                Quality(q);
                string id=(avenue?"tianfu":"dingan")+q;
                cam.transform.rotation=Quaternion.LookRotation(f)*Quaternion.Euler(7,0,0);
                cam.transform.position=start+Vector3.up*2.54f;
                for(int i=0;i<30;i++)yield return null;
                var middle=cam.WorldToScreenPoint(start+f*56);
                int x0=Screen.width/2-w/2,y0=Mathf.RoundToInt(middle.y)-h/2;
                var rect=new Rect(x0,y0,w,h);
                Debug.Log($"INK {id} {edge.name} lanes {edge.count} pitch {edge.pitch:F3} size {Screen.width}x{Screen.height} centre {x0} {y0}");
                using var frames=new BinaryWriter(File.Create(System.IO.Path.Combine(dir,id+".rgb")));
                using var csv=new StreamWriter(System.IO.Path.Combine(dir,id+".csv"));
                csv.WriteLine("frame,distance,side,left120,right120,y120,left50,right50,y50");
                for(int j=0;j<108;j++){
                    float distance=Mathf.Max(0,j-17)*(.3f);
                    float side=.43f*Mathf.Sin(distance*.121f);
                    var pos=start+f*distance+r*side;
                    cam.transform.position=pos+Vector3.up*2.54f;
                    yield return eof;
                    crop.ReadPixels(rect,0,0,false);
                    frames.Write(crop.GetRawTextureData());
                    string row=System.FormattableString.Invariant($"{j},{distance:F3},{side:F5}");
                    foreach(float depth in new[]{120,50}){
                        var centre=start+f*(distance+depth)+Vector3.up*.024f;
                        var left=cam.WorldToScreenPoint(centre-r*(edge.pitch*.5f));
                        var right=cam.WorldToScreenPoint(centre+r*(edge.pitch*.5f));
                        row+=System.FormattableString.Invariant($",{left.x-x0:F4},{right.x-x0:F4},{left.y-y0:F4}");
                    }
                    csv.WriteLine(row);
                    if(j==51){
                        var t=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                        File.WriteAllBytes(System.IO.Path.Combine(dir,id+".png"),t.EncodeToPNG());Destroy(t);
                    }
                    yield return null;
                }
            }
        }
        Destroy(crop);Debug.Log("INK COMPLETE");Application.Quit();
    }
}
