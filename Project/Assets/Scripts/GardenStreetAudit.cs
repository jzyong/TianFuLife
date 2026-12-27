using UnityEngine;
using System.Collections;
public partial class Chengdu {
    IEnumerator GardenStreetRun(string dir){
        System.IO.Directory.CreateDirectory(dir);Physics.SyncTransforms();
        inspecting=hideHud=true;SelectCar(0);
        yield return GardenStreetViews(dir);
        yield return MarketWalk(dir);
        yield return MarketViews(dir);
        Application.Quit();
    }
    IEnumerator GardenStreetViews(string dir){
        bool inspect=inspecting,hud=hideHud;
        inspecting=hideHud=true;
        int preset=quality,sky=s.sky;
        Quality(2);
        var pos=cam.transform.position;var rot=cam.transform.rotation;var lens=cam.fieldOfView;
        SelectCar(0);s.basement=false;s.p=P(-88,.04f,-2.35f);s.yaw=90;Sync();
        for(int i=0;i<30;i++)Stream(ShopBase,true);
        int rooted=0,linked=0;
        var chosen=default(Hull);float nearest=100000;
        foreach(var bed in plantedBeds){
            if(solids.Hits(Foot(bed.p)))rooted++;
            if(FitsBed(bed.p,bed.f))linked++;
            float d=(bed.p-XZ(-102,22)).sqrMagnitude;
            if(d<nearest){chosen=bed;nearest=d;}
        }
        var anchor=chosen.p;
        Debug.Log($"AUDIT arbor beds {plantedBeds.Count} rooted {rooted} paving {linked} nearest {anchor}");
        if(nearest>4)yield break;
        var across=-chosen.r;var along=-chosen.f;
        s.sky=0;LightPreset();
        IEnumerator Shot(string name,Vector3 eye,Vector3 look,float angle){
            cam.transform.position=eye;cam.transform.LookAt(look);cam.fieldOfView=angle;
            yield return Capture(dir,name);
        }
        yield return Shot("treePit",anchor+across*1.37f-along*1.68f+Vector3.up*1.06f,anchor+Vector3.up*.28f,44);
        yield return Shot("leaves",anchor+across*2.7f-along*4.5f+Vector3.up*1.39f,anchor+Vector3.up*4.76f,64);
        yield return Shot("shade",P(-95,1.65f,12),P(-105,1.56f,60),53);
        s.sky=1;LightPreset();
        yield return Shot("walkSun",anchor+across*1.15f-along*4.33f+Vector3.up*1.48f,anchor+along*10+Vector3.up*1.74f,58);
        s.sky=2;LightPreset();
        yield return Shot("walkRain",anchor+across*1.15f-along*4.33f+Vector3.up*1.48f,anchor+along*10+Vector3.up*1.74f,58);
        s.sky=0;LightPreset();
        Leave();
        if(walking){
            var basePt=anchor+across*1.45f-along*4.3f;
            float savedTime=Time.timeScale;Time.timeScale=0;
            foot=basePt;partner=basePt-along;trail.Clear();inputStep=along*1.68f;footVelocity=Vector3.zero;
            int correct=0;
            for(int j=0;j<258;j++){
                WalkTick(.02f);
                if(Mathf.Abs(foot.y-.133f)<.001f)correct++;
                if(j==77){
                    float zoom=footZoom;
                    lookYaw=Yaw(along);lookPitch=11;footZoom=2.28f;cameraArm=-1;
                    WalkCamera();yield return Capture(dir,"walkPaving");footZoom=zoom;inputStep=along*1.68f;
                }
            }
            float distance=Vector3.Dot(foot-basePt,along);
            foot=anchor+across*1.45f;inputStep=-across*1.68f;footVelocity=Vector3.zero;
            for(int j=0;j<76;j++)WalkTick(.02f);
            bool trunk=!CanStand(anchor,false)&&Vector3.Dot(foot-anchor,across)>.27f;
            Debug.Log($"AUDIT arbor walkway {correct} travel {distance:F2} trunk {trunk} road {WalkingHeight(anchor+across*4,false):F3}");
            Time.timeScale=savedTime;inputStep=footVelocity=Vector3.zero;EndPair();
        }
        Debug.Log($"AUDIT arbor lod {bedding[0]?.mesh.vertexCount} {bedding[1]?.mesh.vertexCount} bark {Mat("bark").GetTexture("_NormalMap")!=null}");
        SelectCar(0);cam.transform.SetPositionAndRotation(pos,rot);cam.fieldOfView=lens;
        inspecting=inspect;hideHud=hud;Quality(preset);s.sky=sky;LightPreset();
    }
}
