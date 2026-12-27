using UnityEngine;
using System.Collections;
using System.Linq;

public partial class Chengdu {
    IEnumerator RiverRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        Physics.SyncTransforms();inspecting=true;hideHud=true;
        SelectCar(0);Navigate(10);
        for(int j=0;j<145000&&!s.parked&&s.pilot&&s.held<18;j++){
            if(j<1600){FixedUpdate();Physics.SyncTransforms();}
            else {s.clock+=.02f;Drive(.02f);Traffic(.02f);}
        }
        Debug.Log($"AUDIT arrival {Labels[10]} {s.parked} {s.p}");
        yield return RiverAudit(dir);
        Application.Quit();
    }
    IEnumerator RiverFrames(){
        var origin=cam.transform.position;
        for(int i=0;i<15;i++)yield return null;
        double start=Time.realtimeSinceStartupAsDouble;
        for(int i=0;i<90;i++){
            cam.transform.position=origin+Vector3.right*(i*.028f);
            yield return null;
        }
        Debug.Log($"AUDIT waterfront {quality} frames 90 fps {90/(Time.realtimeSinceStartupAsDouble-start):F2}");
        cam.transform.position=origin;
    }
    IEnumerator RiverAudit(string dir){
        int backupQuality=quality,backupSky=s.sky;bool backupHud=hideHud;
        hideHud=true;Quality(2);s.sky=0;LightPreset();
        var cross=XZ(-1592.21f,7383.90f);
        for(int j=0;j<54;j++)Stream(cross,true);
        bool high=DeckHeight(cross,12,out float h)||DeckHeight(cross,11.95f,out h);
        bool low=DeckHeight(cross,2.94f,out float l);
        Debug.Log($"AUDIT river crossing {high} {low} {h} {l} wet {InRiver(cross)} ramp {StreetHit(CarAt(Places[10],0))}");
        cam.nearClipPlane=.09f;
        foreach(var view in new[]{
            ("riverBend",P(-1488,57,7338),P(-1607,3,7378),53f),
            ("riverArch",P(-1673,4,7405),P(-1586,6,7382),42f),
            ("riverWalk",P(-1594,13.76f,7379),P(-1578,10,7424),68f),
            ("riverSun",P(-1510,9,7392),P(-1601,6,7368),51f)}){
            if(view.Item1=="riverSun"){s.sky=1;LightPreset();}
            cam.transform.position=view.Item2;cam.transform.LookAt(view.Item3);cam.fieldOfView=view.Item4;
            yield return Capture(dir,view.Item1);
        }
        s.sky=3;LightPreset();
        yield return Capture(dir,"bridgeBlue");
        cam.transform.position=P(-1673,4,7405);cam.transform.LookAt(P(-1586,6,7382));cam.fieldOfView=43;
        yield return Capture(dir,"bridgeLight");
        Debug.Log($"AUDIT blue {cityBloom.active} reflection {WaterfrontActive} planar {mirrorWater&&mirrorWater.realtimeTexture} lamps {lampPool.Count(l=>l&&l.enabled)}");
        yield return RiverFrames();
        Quality(0);yield return Capture(dir,"bridgeLow");
        yield return RiverFrames();
        Debug.Log($"AUDIT river economy {!WaterfrontActive&&(!mirrorWater||!mirrorWater.enabled)} lamps {lampPool.Count(l=>l&&l.enabled)}");
        Quality(2);s.sky=0;LightPreset();
        bool Approach(Span[] path,bool reverse){
            int j=reverse?path.Length-1:0,dirStep=reverse?-1:1;
            for(;j>=0&&j<path.Length;j+=dirStep){
                var goal=path[j].p;
                for(int k=0;k<680&&(Flat(foot-goal)).sqrMagnitude>.0144f;k++){
                    inputStep=Flat(goal-foot).normalized*3.45f;WalkTick(.02f);
                }
                if((goal-foot).magnitude>.32f){Debug.Log($"AUDIT river interrupted at {j} want {goal} got {foot}");return false;}
            }
            return true;
        }
        Leave();
        if(walking){
            var start=foot;
            // Follow the park trail from the parking turnout, pass beneath the
            // elevated ramp, and walk up through the open end.
            bool link=Approach(new[]{
                new Span{p=P(-1637,.04f,7252)},new Span{p=P(-1637,.04f,7249)},new Span{p=P(-1643,.04f,7249)},new Span{p=P(-1662,.04f,7249)},
                new Span{p=P(-1659,.04f,7223)},new Span{p=P(-1656,.04f,7216)},
                new Span{p=P(-1648,.04f,7184)},upperBridge[0]},false);
            Debug.Log($"AUDIT bridge link {link} from {start} reached {foot}");
            bool across=link&&Approach(upperBridge,false)&&Approach(upperBridge,true);
            var topJunction=upperBridge.TakeWhile(v=>v.station<=splitAt).ToArray();
            bool branch=across&&Approach(topJunction,false);
            bool dip=branch&&Approach(lowerBridge,false)&&Approach(lowerBridge,true);
            Debug.Log($"AUDIT bridge walk {across} lower {dip} parking {Vector3.Distance(start,Places[10]):F1}");
            var middle=upperBridge.First(v=>v.station>175);
            foot=middle.p;inputStep=middle.right*3.45f;footVelocity=Vector3.zero;
            for(int j=0;j<130;j++)WalkTick(.02f);
            Debug.Log($"AUDIT bridge rail {(foot-middle.p).magnitude<middle.width&&foot.y>11} reach {Vector3.Distance(foot,middle.p)}");
            inputStep=footVelocity=Vector3.zero;foot=lowerBridge.First(v=>v.station>64).p;
            walkYaw=lookYaw=54;lookPitch=6;eyes=true;avatar.Visible(false);WalkCamera();
            yield return Capture(dir,"riverLower");
            s.sky=3;LightPreset();WalkCamera();
            yield return Capture(dir,"stepsBlue");
            s.sky=0;LightPreset();
            var seat=lowerBridge.First(v=>v.station>73);
            foot=seat.p;footVelocity=Vector3.zero;
            float peak=0,maxEyeStep=0;int levels=0;
            for(int j=0;j<240;j++){
                float eye=foot.y+stairOffset;
                inputStep=seat.right*1.68f;WalkTick(.02f);
                maxEyeStep=Mathf.Max(maxEyeStep,Mathf.Abs(foot.y+stairOffset-eye));
                float rise=foot.y-seat.p.y;
                peak=Mathf.Max(peak,rise);
                levels|=1<<Mathf.RoundToInt(rise/TerraceRise);
            }
            bool up=levels==31&&peak>.69f&&peak<.79f;
            walkYaw=lookYaw=Yaw(-seat.right);lookPitch=8;
            inputStep=footVelocity=Vector3.zero;WalkCamera();
            yield return Capture(dir,"lookout");
            bool shell=CameraObstacle(seat.p-Vector3.up*.65f)&&!CameraObstacle(seat.p+Vector3.up*1.55f)
                &&CameraObstacle(seat.At(-seat.width+.12f,1.1f));
            bool down=Approach(new[]{seat},false);
            Debug.Log($"AUDIT step climb {up} levels {levels} rise {peak:F3} return {down} camera {shell} smooth {maxEyeStep<.04f&&stairOffset==0} peak {maxEyeStep:F3}");
            eyes=false;avatar.Visible(true);foot=start;Board();
        }
        hideHud=backupHud;Quality(backupQuality);s.sky=backupSky;LightPreset();
    }
}
