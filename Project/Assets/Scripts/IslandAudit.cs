using System.Collections;
using UnityEngine;

public partial class Chengdu {
    IEnumerator IslandRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        yield return IslandViews(dir);
        Application.Quit();
    }
    IEnumerator IslandViews(string dir){
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        if(walking)EndPair();if(mode!=0)Switch(0);
        foreach(var car in job.agents)car.t.position=car.cachedPosition=P(0,-90,0);
        StartAt(11);s.sky=0;Quality(2);
        for(int i=0;i<60;i++)Stream(islandTile,true);
        Physics.SyncTransforms();LightPreset();
        IEnumerator Shot(string name,Vector3 eye,Vector3 aim,float fov){
            cam.transform.position=eye;cam.transform.LookAt(aim);cam.fieldOfView=fov;
            yield return Capture(dir,name);
        }
        yield return Shot("islandPlan",P(-1340,224,7180),XZ(-1340,7180.1f),60);
        yield return Shot("islandGallery",Gallery(-22,3.6f,65),Gallery(0,2,38),48);
        yield return Shot("islandBridge",P(-1300,4.2f,7181),P(-1323,2,7191),49);
        yield return Shot("islandAerial",P(-1442,51,7254),P(-1350,0,7157),44);
        yield return Shot("islandCrescent",P(-1388,36,7110),P(-1344,2,7105),54);
        yield return Shot("islandSouth",P(-1286,29,6976),P(-1327,3,7015),42);
        bool Enclosed(Vector3[] arc){
            if(arc==null)return false;
            for(int i=1;i<arc.Length;i++){
                var mid=(arc[i]+arc[i-1])*.5f;
                if(CanStand(mid,false)||!StreetHit(CarAt(mid,0)))return false;
            }
            return true;
        }
        Debug.Log($"ISLE arcs {Enclosed(middleArc)} {Enclosed(southArc)}");
        yield return Shot("islandBank",P(-1267,19,7120),P(-1296,0,7126),47);
        int samples=0,wet=0;
        foreach(var (line,width,id) in islandPaths){
            for(int i=1;i<line.Length;i++){
                int count=Mathf.CeilToInt((line[i]-line[i-1]).magnitude*4);
                for(int side=-1;side<=1;side+=2){
                    float edge=side*(width*.5f+.135f);
                    var a=Flat(line[i-1])+Mitre(line,i-1)*edge;
                    var z=Flat(line[i])+Mitre(line,i)*edge;
                    for(int j=0;j<=count;j++){
                        var p=Vector3.Lerp(a,z,j/(float)count);
                        samples++;if(WaterAt(p))wet++;
                    }
                }
            }
        }
        Debug.Log($"ISLE edges {samples} wet {wet}");
        Leave();
        CycleGarden();
        if(!IslandBay()||gardenGuide!=1){Debug.Log("ISLE missed start");yield break;}
        float forward=IslandDistance(out _,out _);
        bool Guard(Span a)=>!DeckHeight(a.At(a.width+.08f,0),a.p.y,out _)&&!DeckHeight(a.At(-a.width-.08f,0),a.p.y,out _)
            &&StreetHit(CarAt(a.p,0))&&BridgeSurface(a.At(a.width-.05f,.78f),0,true,out _);
        bool end=!DeckHeight(Gallery(0,5.52f,46.03f),5.52f,out _);
        Debug.Log($"ISLE guard {Guard(northWalk[32])} east {Guard(eastWalk[29])} roof {Guard(RoofSpan(42))} end {end}");
        IEnumerator Guide(string name,float yaw){
            lookYaw=yaw;lookPitch=9;cameraArm=-1;WalkCamera();inspecting=hideHud=false;
            yield return Capture(dir,name);
            inspecting=hideHud=true;
        }
        yield return Guide("islandGuide",Yaw(islandOut[1]-foot));
        Debug.Log($"ISLE bay {s.p} yaw {s.yaw} door {foot} second {partner}");
        float metres=0,rise=0,gap=0;
        bool Go(Vector3 dest){
            if(!walking)return false;
            for(int k=0;k<2300&&Flat(dest-foot).sqrMagnitude>.004f;k++){
                var last=foot;inputStep=Flat(dest-foot).normalized*2.31f;WalkTick(.02f);
                metres+=(foot-last).magnitude;rise=Mathf.Max(rise,Mathf.Abs(foot.y-last.y));gap=Mathf.Max(gap,(foot-partner).magnitude);
            }
            inputStep=footVelocity=Vector3.zero;
            bool ok=Flat(dest-foot).sqrMagnitude<.016f;
            if(!ok)Debug.Log($"ISLE blocked {foot} to {dest} partner {partner}");
            return ok;
        }
        bool Leg(Vector3[] route,int from,int to){
            for(int i=from;i<=to;i++)if(!Go(route[i]))return false;
            return true;
        }
        bool shore=Leg(islandOut,1,4);
        bool north=shore&&Go(islandOut[5]);
        bool ReverseGuide(Vector3 to){
            CycleGarden();
            if(gardenGuide==0)CycleGarden();
            float distance=IslandDistance(out var aim,out _);
            bool along=distance>20&&Vector3.Dot(aim.normalized,Flat(to-foot).normalized)>.98f;
            CycleGarden();if(gardenGuide==0)CycleGarden();
            return along;
        }
        bool turnNorth=ReverseGuide(islandOut[4]);
        yield return Shot("islandCross",northWalk[41].At(-1,1.56f),northWalk[31].At(0,1),47);
        bool enter=north&&Leg(islandOut,6,8);
        bool summit=enter&&Go(islandOut[9])&&foot.y>5&&partner.y>5&&IslandDistance(out _,out _)<1;
        if(summit)Dress(true);
        lookYaw=-44;lookPitch=7;cameraArm=-1;WalkCamera();
        yield return Capture(dir,"islandRoof");
        CycleGarden();float returning=IslandDistance(out _,out _);
        bool swapped=walkKid&&gardenGuide==2;
        bool east=summit&&Leg(islandBack,1,6);
        bool turnEast=ReverseGuide(islandBack[5]);
        Debug.Log($"ISLE reverse {turnNorth} {turnEast}");
        yield return Guide("islandReturn",Yaw(islandBack[7]-foot));
        bool back=east&&Leg(islandBack,7,islandBack.Length-1)&&IslandDistance(out _,out _)<1;
        if(back)Board();
        Debug.Log($"ISLE compass {forward:F2} {returning:F2} swapped {swapped} cleared {gardenGuide==0}");
        Debug.Log($"ISLE shore {shore} north {north} entered {enter} roof {summit} east {east} return {back} boarded {!walking} run {metres:F2} rise {rise:F3} gap {gap:F2}");
        if(walking)EndPair();
        s.sky=3;LightPreset();
        yield return Shot("islandBlue",P(-1300,4.2f,7181),P(-1323,2,7191),49);
        yield return Shot("islandDusk",Gallery(19,3.6f,65),Gallery(0,2,38),48);
        Debug.Log("ISLE COMPLETE");
    }
}
