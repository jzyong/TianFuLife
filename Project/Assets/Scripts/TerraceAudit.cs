using System.Collections;
using UnityEngine;

public partial class Chengdu {
    IEnumerator TerraceRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-liftMovie")>=0)yield return LiftMovie(dir);
        else yield return TerraceViews(dir);
        Application.Quit();
    }
    IEnumerator TerraceViews(string dir){
        if(walking)EndPair();if(mode!=0)Switch(0);
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        StartAt(0);Quality(2);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<36;i++)Stream(Vector3.zero,true);
        Physics.SyncTransforms();
        Vector3 V(float x,float y,float z)=>XZ(4,50)+Q(186)*P(x,y,z);
        IEnumerator Shot(string name,Vector3 pos,Vector3 target,float fov,int sky){
            s.sky=sky;LightPreset();cam.nearClipPlane=.049f;
            cam.transform.position=pos;cam.transform.LookAt(target);cam.fieldOfView=fov;
            yield return Capture(dir,"terrace"+name);
        }
        yield return Shot("Path",V(.14f,1.58f,24),V(0,2.91f,9),56,0);
        yield return Shot("Door",V(1.51f,1.54f,15),V(0,1.76f,8.46f),55,1);
        yield return Shot("Dark",V(1.51f,1.54f,15),V(0,1.76f,8.46f),55,3);
        yield return Shot("Window",V(11,11,18),V(1,12,9),41,0);
        yield return Shot("Roof",V(-14,110,23),V(0,100,4),47,1);
        yield return Shot("Crown",V(5,107,15),V(0,102,4),54,3);
        yield return Shot("Facade",V(16,26,49),V(0,26,6),55,3);
        IEnumerator Look(string name,float heading,float tilt,bool first=false,bool hud=false){
            eyes=first;lookYaw=heading;lookPitch=tilt;cameraArm=-1;
            WalkCamera();inspecting=hideHud=!hud;
            yield return Capture(dir,"terrace"+name);
            inspecting=hideHud=true;
        }
        void Step(){WalkTick(.02f);s.clock+=.02f;}
        bool Go(Vector3 goal){
            for(int i=0;i<4900&&Flat(foot-goal).sqrMagnitude>.003f;i++){
                inputStep=Flat(goal-foot).normalized*(walkKid?1.344f:1.68f);
                Step();
            }
            inputStep=footVelocity=Vector3.zero;
            if(Flat(foot-goal).magnitude<.09f&&Flat(foot-partner).magnitude<1.7f)return true;
            Debug.Log($"TERRACE missed {goal} at {foot} mate {partner}");return false;
        }
        bool transit=true;float maxStep=0;
        void RideSteps(int frames=1600){
            for(int i=0;i<frames&&ridingLift!=null;i++){
                var h=ridingLift;
                float prev=liftHeight;Step();
                maxStep=Mathf.Max(maxStep,Mathf.Abs(liftHeight-prev));
                if(liftHeight<.01f||liftHeight>h.roof-.01f)continue;
                transit&=displayLevel==LiftLevel(h)&&Mathf.Abs(foot.y-partner.y)<.01f&&Mathf.Abs(foot.y-liftHeight)<.08f&&
                    Mathf.Abs(h.Local(h.doors[0,1].position).x-.555f)<.001f&&
                    Mathf.Abs(h.Local(h.doors[1,1].position).x-.555f)<.001f&&
                    Mathf.Abs(innerLeaves[1].localPosition.x-.555f)<.001f;
            }
        }
        s.sky=0;LightPreset();Leave();ToggleTerrace();footZoom=3.2f;
        var home=foot;
        float length=GardenDistance(out var aim,out _);
        bool guided=gardenGuide==3&&aim.z<0;
        bool path=walking&&footBelow&&Go(XZ(home.x,2))&&Go(XZ(-66,2))&&Go(XZ(-66,20))&&Go(XZ(3.02f,20));
        if(path)yield return Look("Guide",6,11,false,true);
        path=path&&Go(V(0,0,12))&&Go(V(0,0,7.84f));
        if(path)yield return Look("Lobby",6,3,true,true);
        path=path&&Go(V(0,0,4.36f));
        guided&=GardenDistance(out _,out _)<1;
        bool up=path&&TryLift()&&ridingLift!=null;
        Debug.Log($"TERRACE path {path} enter {up} distance {length:F1}");
        if(up){
            RideSteps(38);
            yield return Look("Open",6,3,true);
            RideSteps(510);Dress(true);
            yield return Look("Cabin",207,-15,false,true);
            RideSteps();
            up=walkKid&&rooftop!=null&&rooftop.label=="F2"&&ridingLift==null;
        }
        bool seat=false,back=false;
        if(up){
            s.sky=1;LightPreset();
            var h=rooftop;
            if(Go(V(0,0,7.72f))){
                yield return Look("View",186,23,true);
                yield return Look("Walk",116,17);
                seat=Go(V(3.8f,0,5.12f))&&TakeSeat();
            }
            if(seat){
                for(int i=0;i<90;i++)Step();
                Dress(false);
                seat&=seatProgress>=.99f&&seatSite>=terraceStart;
                yield return Look("Bench",18,9);
                s.sky=3;LightPreset();
                yield return Look("Evening",34,11,false,true);
                TakeSeat();for(int i=0;i<90;i++)Step();
            }
            back=Go(V(0,0,5.1f))&&TryLift()&&ridingLift==h;
            RideSteps();back&=rooftop==null&&ridingLift==null;
            guided&=gardenGuide==4;
            if(back)yield return Look("Return",186,5,true,true);
            back=back&&Go(V(0,0,12))&&Go(XZ(3.02f,20))&&Go(XZ(-66,20))&&Go(XZ(-66,2))&&Go(XZ(home.x,2))&&Go(home);
            guided&=GardenDistance(out _,out _)<1;
            if(back)Board();back&=!walking&&gardenGuide==0;
        }
        Debug.Log($"TERRACE lift {up} seat {seat} board {back} guide {guided}");
        if(walking)EndPair();
        int passed=0;
        void Begin(HomeTower h){
            walking=true;footBelow=eyes=false;
            foot=h.World(0,.04f,13.7f);walkYaw=lookYaw=h.yaw+180;
            footVelocity=inputStep=Vector3.zero;StartPair(false,h.World(0,.04f,14.61f));
        }
        foreach(var h in homes){
            Begin(h);
            bool opened=Go(h.World(0,0,4.4f))&&!CanStand(h.World(0,.04f,2.82f),false)&&
                StreetHit(CarAt(h.World(0,.04f,7),h.yaw))&&TryLift()&&ridingLift==h;
            RideSteps();
            bool edge=opened&&rooftop==h&&Go(h.World(0,0,7.62f))&&
                !CanStand(h.World(0,h.roof,8.4f),false)&&!CanStand(h.World(-9.3f,h.roof,6),false)&&
                !CanStand(h.World(9.3f,h.roof,6),false)&&!CanStand(h.World(0,h.roof,2.73f),false);
            bool down=edge&&Go(h.World(0,0,4.43f))&&TryLift()&&ridingLift==h;
            RideSteps();
            if(down&&rooftop==null&&ridingLift==null&&Go(h.World(0,0,13.7f)))passed++;
            else Debug.Log($"TERRACE fail {h.label} {opened} {edge} {down} {h.Local(foot)} {h.Local(partner)}");
            EndPair();
        }
        var test=homes[0];Begin(test);
        bool reset=Go(test.World(0,0,4.3f))&&TryLift();
        RideSteps(365);reset&=ridingLift==test&&liftHeight>1;
        StartAt(0);
        reset&=!walking&&ridingLift==null&&rooftop==null&&carInterior&&!carInterior.gameObject.activeSelf;
        Debug.Log($"TERRACE buildings {passed}/{homes.Count} doors {transit} speed {maxStep/.02f:F2} reset {reset}");
        s.sky=0;LightPreset();
        Debug.Log("TERRACE COMPLETE");
    }
    IEnumerator LiftMovie(string dir){
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        StartAt(0);Quality(2);s.sky=1;LightPreset();
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        for(int i=0;i<36;i++)Stream(Vector3.zero,true);
        Physics.SyncTransforms();
        var h=homes.Find(x=>x.label=="F2");
        walking=true;footBelow=eyes=false;walkYaw=lookYaw=h.yaw+180;
        foot=h.World(0,.056f,20);
        StartPair(false,h.World(0,.056f,20.92f));
        var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        var end=new WaitForEndOfFrame();
        int number=0;
        void Move(Vector3 v){inputStep=v;WalkTick(.02f);s.clock+=.02f;}
        IEnumerator Clip(int count,Vector3 v,float from,float to,float pitch,bool first){
            cameraArm=-1;footZoom=3.5f;eyes=first;
            for(int i=-10;i<count;i++){
                if(i>=0){Move(v);Move(v);}
                lookYaw=h.yaw+Mathf.SmoothStep(from,to,i/(float)(count-1));lookPitch=pitch;
                WalkCamera();yield return end;
                if(i<0)continue;
                frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,number.ToString("D4")+".jpg"),frame.EncodeToJPG(95));number++;
            }
        }
        var forward=h.q*Vector3.forward;
        yield return Clip(145,-forward*1.68f,158,180,8,false);
        yield return Clip(89,-forward*1.68f,180,180,1,true);
        bool success=TryLift()&&ridingLift!=null;
        if(success){
            yield return Clip(71,Vector3.zero,180,180,3,true);
            for(int i=0;i<620;i++)Move(Vector3.zero);
            yield return Clip(65,Vector3.zero,-26,-45,-6,true);
            while(ridingLift!=null&&rideClock<liftDuration+4.32f)Move(Vector3.zero);
            yield return Clip(83,Vector3.zero,0,0,4,true);
            while(ridingLift!=null)Move(Vector3.zero);
            yield return Clip(49,forward*1.68f,16,-8,14,false);
            yield return Clip(70,Vector3.zero,-28,28,19,true);
            var target=h.World(3.8f,h.roof,5.14f);
            for(int i=0;i<280&&Flat(foot-target).magnitude>.06f;i++)Move(Flat(target-foot).normalized*1.68f);
            success&=TakeSeat();
            yield return Clip(82,Vector3.zero,185,216,10,false);
            s.sky=3;LightPreset();
            yield return Clip(75,Vector3.zero,163,187,8,false);
        }
        Destroy(frame);EndPair();
        Debug.Log($"MOVIE terrace {success} frames {number}");
    }
}
