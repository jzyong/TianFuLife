using System.Collections;
using UnityEngine;
public partial class Chengdu {
    IEnumerator WanHomesRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        yield return WanHomesViews(dir);Application.Quit();
    }
    IEnumerator WanHomesViews(string dir){
        if(walking)EndPair();if(mode!=0)Switch(0);
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        StartAt(0);Quality(2);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<49;i++)Stream(Vector3.zero,true);
        Physics.SyncTransforms();
        IEnumerator See(string name,Vector3 eye,Vector3 target,float lens,int sky=0){
            s.sky=sky;LightPreset();cam.nearClipPlane=.045f;
            cam.transform.position=eye;cam.transform.LookAt(target);cam.fieldOfView=lens;
            yield return Capture(dir,"bay"+name);
        }
        yield return See("Gate",P(-92,1.64f,-6),P(-151,26,-42),53);
        yield return See("West",P(-74,74,-24),P(-210,37,-53),52);
        yield return See("Park",P(-134,1.6f,-28),P(-145,6,-51),44);
        yield return See("Balcony",P(-130,18,-26),P(-145,16,-53),31,1);
        yield return See("Dusk",P(-73,60,-2),P(-210,37,-53),44,3);
        yield return See("South",P(15,60,-88),P(38,9,-166),45);
        yield return See("Homes",P(13,1.67f,-113),P(38,13,-143),48,1);
        yield return See("Door",P(33,1.63f,-125),P(37,2.46f,-134),42);
        yield return See("North",P(-86,4,165),P(-115,16,219),51);
        yield return See("Avenue",P(-64,1.6f,165),P(-172,9,218),38);
        yield return See("Glass",P(-126,14,187),P(-105,12,219),34);
        yield return See("Lights",P(-126,14,187),P(-105,12,219),34,3);
        yield return See("Rain",P(-124,1.65f,198),P(-105,5,219),49,2);
        yield return See("Plan",P(-86,235,110),P(-117,0,309),42);
        yield return See("Spring",P(-425,80,-117),P(-565,36,-2),48,1);
        yield return See("Court",P(-137,41,-98),P(-180,21,-179),55);
        yield return See("Verge",P(-190,26,55),P(-210,0,35),48);
        yield return See("Kerb",P(-119,25,444),P(-105,0,422),48);
        int blocked=0,access=0,trimmed=0,overlap=0;
        foreach(var wall in wanWalls){
            if(!CanStand(wall.p,false)&&StreetHit(CarAt(wall.p,0))&&!roadSurface.Hits(wall))blocked++;
            for(int k=-1;k<=1;k+=2){
                Vector3 dirOut=wall.f*k;
                float yaw=Yaw(dirOut),approach=ApproachLength(wall.p,yaw);
                if(approach<4.19f)trimmed++;
                if(roadSurface.Hits(new Hull(wall.p+dirOut*10.4f,yaw,wall.w+.07f,2.535f))||
                   approach>0&&roadSurface.Hits(new Hull(wall.p+dirOut*(12.76f+approach*.5f),yaw,2.35f,approach*.5f)))overlap++;
                if(CanStand(wall.p+wall.f*(k*9.76f),false))access++;
                else Debug.Log($"BAYS obstructed {wall.p} {k}");
            }
        }
        Debug.Log($"BAYS paving trimmed {trimmed} overlap {overlap}");
        Debug.Log($"BAYS shells {blocked}/{wanWalls.Count} entrances {access}");
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-bayMovie")>=0){
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var end=new WaitForEndOfFrame();
            int number=0;
            IEnumerator Clip(int sky,Vector3 from,Vector3 to,Vector3 target,float fov){
                s.sky=sky;LightPreset();cam.fieldOfView=fov;
                for(int i=-12;i<150;i++){
                    float t=Mathf.SmoothStep(0,1,i/149f);
                    cam.transform.position=Vector3.Lerp(from,to,t);cam.transform.LookAt(target);
                    yield return end;
                    if(i<0)continue;
                    frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,number.ToString("D4")+".jpg"),frame.EncodeToJPG(95));number++;
                }
            }
            yield return Clip(0,P(-91,94,-2),P(-73,44,-24),P(-210,37,-53),52);
            yield return Clip(1,P(13,24,-108),P(40,1.67f,-121),P(37,6,-143),51);
            yield return Clip(3,P(-126,14,187),P(-95,7,194),P(-105,11,219),43);
            Destroy(frame);Debug.Log($"MOVIE bays True frames {number}");
        }
        walking=true;footBelow=eyes=false;walkYaw=lookYaw=0;footZoom=3.65f;
        foot=P(-105.29f,.04f,203.42f);
        footVelocity=inputStep=Vector3.zero;StartPair(false,foot-Vector3.forward*.97f);
        bool WalkTo(float z){
            var goal=XZ(-105.29f,z);
            for(int i=0;i<640&&Flat(foot-goal).sqrMagnitude>.0025f;i++){
                inputStep=Flat(goal-foot).normalized*(walkKid?1.344f:1.68f);
                WalkTick(.02f);s.clock+=.02f;
            }
            inputStep=footVelocity=Vector3.zero;
            return Flat(foot-goal).magnitude<.09f&&Flat(foot-partner).magnitude<1.55f&&CanStand(partner,false);
        }
        s.sky=0;LightPreset();
        bool reached=WalkTo(210.55f);
        lookPitch=6;lookYaw=16;WalkCamera();yield return Capture(dir,"bayWalk");
        Dress(true);
        bool returned=walkKid&&WalkTo(203.42f);
        lookPitch=8;lookYaw=143;WalkCamera();yield return Capture(dir,"bayPair");
        Debug.Log($"BAYS walk {reached} return {returned} at {foot} {partner}");
        EndPair();
        Debug.Log("BAYS COMPLETE");
    }
}
