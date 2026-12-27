using UnityEngine;
using System.Collections;
using System.IO;
using System.Linq;
public partial class Chengdu {
    IEnumerator Capture(string dir,string name){
        for(int i=0;i<12;i++)yield return null;
        yield return new WaitForEndOfFrame();
        var t=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        t.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);t.Apply();
        if(name=="twinBlue"||name=="twinFlow")CheckLightFrame(t,name=="twinBlue");
        if(name=="Lin0"||name=="Xiao0"){
            // Verify that the imported material sampled the face atlas in the actual frame.
            int warm=0;
            for(int i=-7;i<=7;i++)for(int j=-5;j<=5;j++){
                var c=t.GetPixelBilinear(.5f+i*.006f,.47f+j*.012f);
                if(c.r>.19f&&c.r>c.b*1.1f)warm++;
            }
            Debug.Log("AUDIT "+name+"Atlas "+(warm>=82)+" samples "+warm);
        }
        File.WriteAllBytes(System.IO.Path.Combine(dir,name+".png"),t.EncodeToPNG());Destroy(t);
        Debug.Log("AUDIT "+name+" "+s.p);
    }
    bool inspecting;
    bool portraitBench,holdPortraitPose;
    IEnumerator PortraitSample(string label,bool stepping=false){
        for(int i=0;i<18;i++)yield return null;
        double time=Time.realtimeSinceStartupAsDouble;
        var ms=new double[120];
        holdPortraitPose=stepping;
        for(int i=0;i<ms.Length;i++){
            if(stepping)avatar.Pose(foot,walkYaw,i/30f,.87f,s.clock+i/60f);
            yield return null;
            double t=Time.realtimeSinceStartupAsDouble;
            ms[i]=(t-time)*1000;time=t;
        }
        System.Array.Sort(ms);
        Debug.Log($"PORTRAIT {label} frames 120 fps {1000/ms.Average():F2} p95 {ms[113]:F2} quality {quality}");
        if(stepping)avatar.Pose(foot,walkYaw,0,0,s.clock);
        holdPortraitPose=false;
    }
    IEnumerator AuditPortraitDistances(string dir,string label){
        var group=avatar.root.GetComponentInChildren<LODGroup>();
        if(!group||group.lodCount!=2){Debug.LogError("Missing portrait LOD "+label);yield break;}
        var levels=group.GetLODs();
        long Count(int k,bool clothes=false)=>levels[k].renderers.OfType<SkinnedMeshRenderer>()
            .Where(r=>(r.name is "Jacket" or "Jersey" or "FarGarment")==clothes)
            .Select(r=>r.sharedMesh).Sum(m=>Enumerable.Range(0,m.subMeshCount).Sum(i=>(long)m.GetIndexCount(i)/3));
        Debug.Log($"PORTRAIT geometry {label} near {Count(0)} far {Count(1)}");
        Debug.Log($"PORTRAIT garment {label} near {Count(0,true)} far {Count(1,true)}");
        var save=cam.transform.position;var rot=cam.transform.rotation;var fov=cam.fieldOfView;
        bool hud=hideHud;hideHud=true;inspecting=true;
        var center=group.transform.TransformPoint(group.localReferencePoint);
        var forward=Q(walkYaw)*Vector3.forward;
        foreach(float gap in new[]{1.1f,3.1f,5.2f}){
            cam.transform.position=center+forward*gap;
            cam.transform.LookAt(center-Vector3.up*(gap<2?.13f:.58f));cam.fieldOfView=51;
            yield return Capture(dir,label+"Distance"+Mathf.RoundToInt(10*gap));
            Debug.Log($"PORTRAIT distance {label} {gap} near {levels[0].renderers[0].isVisible} far {levels[1].renderers[0].isVisible}");
        }
        // Inspect the bent and standing knees on opposite steps, from the side.
        holdPortraitPose=true;
        for(int i=0;i<2;i++){
            avatar.Pose(foot,walkYaw,i+.28f,.95f,s.clock);
            var pelvis=foot+Vector3.up*(label=="Lin"?.76f:.56f);
            cam.transform.position=pelvis+Q(walkYaw-58)*Vector3.forward*(label=="Lin"?2.2f:1.68f);
            cam.transform.LookAt(pelvis);
            yield return Capture(dir,label+"Stride"+i);
        }
        avatar.Pose(foot,walkYaw,0,0,s.clock);
        holdPortraitPose=false;
        cam.transform.SetPositionAndRotation(save,rot);cam.fieldOfView=fov;
        inspecting=false;hideHud=hud;
    }
    IEnumerator Portraits(string dir){
        inspecting=true;adult.Pose(0,.14f);boy.Pose(0,.2f);
        for(int i=0;i<2;i++){
            var center=i==0?P(-.39f,1.345f,.12f):P(.39f,1.242f,-.884f);
            foreach(var yaw in new[]{0,45,90}){
                // Place the child's lens at eye level, clear of the front seat.
                var eye=center+Q(i==0?yaw:-yaw)*Vector3.forward*(i==0?.41f:.384f)+Vector3.up*(i==0?0:.039f);
                cam.transform.position=body.TransformPoint(eye);
                cam.transform.LookAt(body.TransformPoint(center+Vector3.up*(i==0?.006f:.018f)));
                cam.fieldOfView=46;
                string id=i==0?"Lin":"Xiao";
                yield return Capture(dir,id+yaw);
                if(yaw==45&&portraitBench){
                    var subject=i==0?adult:boy;
                    subject.Pose(0,.88f,-.72f);yield return Capture(dir,id+"SmileTurn");
                    subject.Pose(1,.55f,0);yield return Capture(dir,id+"BlinkTurn");
                    subject.Pose(0,.18f);
                }
                if(yaw==0){
                    if(portraitBench)yield return PortraitSample(id+"Close");
                    cam.transform.LookAt(body.TransformPoint(center+Vector3.up*(i==0?.026f:.032f)));
                    cam.fieldOfView=15;yield return Capture(dir,id+"Lids");
                    cam.transform.LookAt(body.TransformPoint(center));cam.fieldOfView=45;
                    var person=i==0?adult:boy;
                    person.Pose(i==0?.07f:0,i==0?.26f:.06f,i==0?-.96f:.75f,press:i==0?1:0);
                    cam.transform.position=body.TransformPoint(center+Q(i==0?-14:-12)*Vector3.forward*(i==0?.49f:.42f)+Vector3.up*(i==0?.07f:.046f));
                    cam.transform.LookAt(body.TransformPoint(center+Vector3.down*.009f));
                    if(i==0)cam.transform.Rotate(0,0,12,Space.Self);
                    cam.fieldOfView=49;yield return Capture(dir,id+"Target");
                    cam.transform.position=body.TransformPoint(eye);
                    cam.transform.LookAt(body.TransformPoint(center+Vector3.up*(i==0?.006f:.018f)));cam.fieldOfView=46;
                    person.Pose(0,.12f,-1);yield return Capture(dir,id+"Gaze");
                    if(portraitBench){
                        if(i==0){
                            person.Pose(.07f,.26f,press:1);
                            yield return Capture(dir,id+"Press");
                        }
                        person.Pose(0,.12f,1);yield return Capture(dir,id+"GazeRight");
                        person.Pose(0,0,.19f,.95f,.55f);yield return Capture(dir,id+"Focus");
                        person.Pose(.5f,.45f,1);yield return Capture(dir,id+"Half");
                    }
                    person.Pose(1,0);yield return Capture(dir,id+"Blink");
                    person.Pose(0,1);yield return Capture(dir,id+"Smile");person.Pose(0,.18f);
                }
            }
        }
        inspecting=false;
    }
    IEnumerator Bench(string dir,int preset,string area="bench"){
        Quality(preset);
        for(int frame=0;frame<40;frame++)yield return null;
        double start=Time.realtimeSinceStartupAsDouble;
        for(int frame=0;frame<100;frame++)yield return null;
        Debug.Log("AUDIT "+area+" "+preset+" "+Screen.width+"x"+Screen.height+" 100 frames "+(Time.realtimeSinceStartupAsDouble-start).ToString("F3")+" s");
    }
    IEnumerator MovingBench(){
        // Exercise streaming, vehicle following, the second HDRP camera and signals
        // under a repeatable accelerated drive. Measure rendered frames, not sim time.
        SelectCar(0);Quality(2);s.clock=0;s.mirror=true;
        s.sky=2;LightPreset();Navigate(1);
        for(int i=0;i<20;i++)yield return null;
        var times=new double[380];
        double stamp=Time.realtimeSinceStartupAsDouble;
        float travel=0;
        for(int i=0;i<times.Length;i++){
            var previous=s.p;
            for(int j=0;j<5;j++)FixedUpdate();
            Physics.SyncTransforms();
            yield return null;
            travel+=Vector3.Distance(s.p,previous);
            double next=Time.realtimeSinceStartupAsDouble;
            times[i]=(next-stamp)*1000;
            stamp=next;
        }
        System.Array.Sort(times);
        Debug.Log($"AUDIT moving {Screen.width}x{Screen.height} frames {times.Length} meanFPS {1000/times.Average():F2} p95ms {times[360]:F2} maxms {times.Last():F2} metres {travel:F1}");
        s.mirror=false;s.sky=0;LightPreset();
    }
    void MotionAudit(){
        var car=new DriveState();
        var power=car.chassis;
        float dt=.02f;int frames=0;int last=1;
        while(car.speed<100/3.6f&&frames++<800){
            power.Manual(car,dt,1,0,false,0,39);
            if(power.gear!=last){Debug.Log("SHIFT "+power.gear+" "+car.speed*3.6f);last=power.gear;}
        }
        car.speed=100/3.6f;
        float distance=0;
        for(int k=0;k<300&&car.speed>0;k++){
            float v=car.speed;
            power.Manual(car,dt,0,0,true,0,39);distance+=(v+car.speed)*dt*.5f;
        }
        Debug.Log("AUDIT sprint "+frames*dt+" stop "+distance+" final "+car.speed);
        for(int sign=-1;sign<=1;sign+=2){
            car=new DriveState{speed=17};power=car.chassis;
            for(int k=0;k<120;k++)power.Manual(car,dt,0,sign,false,0,39);
            Debug.Log("AUDIT turn "+sign+" yaw "+car.yaw+" roll "+power.roll+" angles "+power.Knuckle(-.8f)+" "+power.Knuckle(.8f));
        }
        car=new DriveState{speed=25};power=car.chassis;
        for(int i=0;i<200;i++)power.Manual(car,dt,0,1,true,0,39);
        Debug.Log("AUDIT evasive "+(car.speed==0&&car.yaw>0&&car.yaw<110&&Mathf.Abs(power.sideSpeed)<.01f)+" yaw "+car.yaw);
        var wet=new DriveState{speed=100/3.6f};
        float wetStop=0;bool limited=false;
        for(int k=0;k<400&&wet.speed>0;k++){
            float old=wet.speed;
            wet.chassis.Manual(wet,dt,0,0,true,0,39,.66f);
            wetStop+=(old+wet.speed)*dt*.5f;limited|=wet.chassis.limiting;
        }
        Debug.Log("AUDIT wet "+(wetStop>distance*1.25f&&wet.speed==0&&limited)+" metres "+wetStop);
        var circle=new DriveState{speed=1.5f,steer=1};
        circle.chassis.Manual(circle,dt,0,1,false,0,10);
        Debug.Log("AUDIT radius "+circle.speed/circle.chassis.yawRate);
        var bump=new DriveState{p=P(-65,.04f,2),yaw=-90};
        float peak=0,up=0,down=0;
        for(int k=0;k<240;k++){
            bump.p.x-=dt*4;
            bump.chassis.Road(bump,dt);
            peak=Mathf.Max(peak,bump.chassis.heave);
            up=Mathf.Min(up,bump.chassis.roadPitch);down=Mathf.Max(down,bump.chassis.roadPitch);
        }
        Debug.Log("AUDIT bump "+(peak>.005f&&peak<.05f&&up<-.1f&&down>.1f&&Mathf.Abs(bump.chassis.heave)<.0001f)+" lift "+peak+" pitch "+up+" "+down);
        var split=new DriveState{p=P(-65,.04f,4.51f),yaw=-90};
        float tilt=0;
        for(int i=0;i<210;i++){
            split.p.x-=dt*4;
            split.chassis.Road(split,dt);
            tilt=Mathf.Max(tilt,Mathf.Abs(split.chassis.roadBank));
        }
        Debug.Log($"AUDIT bank {tilt>.15f&&tilt<2&&Mathf.Abs(split.chassis.roadBank)<.001f} peak {tilt} residual {split.chassis.roadBank}");
        var release=new DriveState{speed=20};
        for(int i=0;i<6;i++)release.chassis.Manual(release,dt,0,0,true,0,39);
        float full=-release.chassis.acceleration;
        release.chassis.Manual(release,dt,0,0,false,0,39);
        float partial=-release.chassis.acceleration;
        for(int i=0;i<5;i++)release.chassis.Manual(release,dt,0,0,false,0,39);
        float off=-release.chassis.acceleration;
        Debug.Log($"AUDIT release {full>partial&&partial>off&&off<1.5f} full {full} residual {partial} coast {off}");
        // Release steering and throttle, then check the residual yaw and coast-down.
        var unwind=new DriveState{speed=18};
        for(int i=0;i<48;i++)unwind.chassis.Manual(unwind,dt,0,.72f,false,0,39);
        float peakYaw=unwind.chassis.yawRate;
        for(int i=0;i<120;i++)unwind.chassis.Manual(unwind,dt,0,0,false,0,39);
        Debug.Log($"AUDIT unwind {peakYaw>.05f&&Mathf.Abs(unwind.chassis.yawRate)<.01f&&unwind.steer==0&&unwind.speed>10&&unwind.speed<18} peak {peakYaw} residual {unwind.chassis.yawRate} coast {unwind.speed}");
        foreach(float grip in new[]{1f,.66f}){
            var bend=new DriveState{speed=19};
            for(int i=0;i<40;i++)bend.chassis.Manual(bend,dt,0,.43f,false,0,39,grip);
            float path=0,slip=0;
            for(int i=0;i<300&&bend.speed>0;i++){
                float before=bend.speed;
                bend.chassis.Manual(bend,dt,0,.43f,true,0,39,grip);
                path+=(before+bend.speed)*.5f*dt;
                slip=Mathf.Max(slip,Mathf.Abs(bend.chassis.sideSpeed));
            }
            Debug.Log($"AUDIT bend {bend.speed==0&&bend.yaw>0&&bend.yaw<105&&slip<4} grip {grip} path {path} yaw {bend.yaw} lateral {slip}");
        }
        var level=new DriveState();var hill=new DriveState();
        for(int j=0;j<65;j++){
            level.chassis.Manual(level,dt,1,0,false,0,39);
            hill.chassis.Manual(hill,dt,1,0,false,.976f,39);
        }
        Debug.Log("AUDIT grade "+(level.speed>hill.speed&&hill.speed>0)+" "+level.speed+" "+hill.speed);
    }
    IEnumerator Audit(string dir){
        Directory.CreateDirectory(dir);
        portraitBench=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-portraitBench")>=0;
        if(portraitBench)Quality(2);
        Random.InitState(17091);
        Physics.SyncTransforms();
        MotionAudit();
        ContactAudit();
        AuditSUV();
        AuditVehicle();
        Debug.Log("AUDIT wall "+Physics.CheckBox(P(42,-2,0),Vector3.one*.1f));
        SelectCar(0);s.p=P(37,-4,0);s.yaw=90;throttle=1;
        for(int k=0;k<150;k++)Drive(.02f);
        Debug.Log("AUDIT blocked "+(s.p.x<39.7f&&s.speed==0)+" "+s.p);
        SelectCar(0);throttle=-1;
        for(int j=0;j<50;j++)Drive(.02f);
        Debug.Log("AUDIT reverse "+s.speed+" "+s.p);
        brake=true;for(int j=0;j<35;j++)Drive(.02f);
        Debug.Log("AUDIT brake "+s.speed);
        brake=false;throttle=1;
        for(int j=0;j<35;j++)Drive(.02f);
        Debug.Log("AUDIT forward "+s.speed);
        SelectCar(0);s.basement=false;s.yaw=89;s.p=P(-120,.04f,171.72f);
        for(int k=0;k<200;k++)Drive(.02f);
        float v=s.speed;var coast=s.p;brake=true;
        int delay=0;
        while(s.speed>0&&delay<300){Drive(.02f);delay++;}
        Debug.Log("AUDIT straight "+v+" brakeMeters "+Vector3.Distance(coast,s.p)+" seconds "+delay*.02f);
        brake=false;SelectCar(0);
        s.p=P(-38,-2.4f,2);s.yaw=-90;s.speed=0;
        for(int j=0;j<75;j++)Drive(.02f);
        Debug.Log("AUDIT hill "+(s.p.y> -2.15f&&s.speed>0)+" "+s.p);
        throttle=0;SelectCar(0);
        float err=0;
        for(int j=-10;j<=10;j++){s.steer=j*.1f;Sync();err=Mathf.Max(err,gripError);}
        Debug.Log("AUDIT grip "+err);
        s.steer=0;Sync();
        Debug.Log("AUDIT Materials "+string.Join(" ",palette.Keys));
        foreach(var r in body.GetComponentsInChildren<Renderer>())Debug.Log("PART "+r.name+" "+body.InverseTransformPoint(r.bounds.center)+" "+r.bounds.size);
        exposure.fixedExposure.value=10.79f;
        if(portraitBench){
            inspecting=true;
            cam.transform.position=body.TransformPoint(P(.154f,1.23f,.25f));
            cam.transform.LookAt(body.TransformPoint(P(-.39f,1.063f,.51f)));
            cam.fieldOfView=63;
            for(int i=0;i<3;i++){
                s.steer=i-1;Sync();yield return Capture(dir,"LinGrip"+i);
            }
            s.steer=0;Sync();
            cam.transform.position=body.TransformPoint(P(-.132f,1.19f,-.432f));
            cam.transform.LookAt(body.TransformPoint(P(.39f,1.019f,-.82f)));
            cam.fieldOfView=70;yield return Capture(dir,"XiaoPassenger");
            inspecting=false;
        }
        yield return Portraits(dir);
        inspecting=true;
        cam.transform.position=body.TransformPoint(P(.108f,1.251f,-.794f));
        cam.transform.LookAt(body.TransformPoint(P(.384f,1.207f,-.146f)));
        cam.fieldOfView=38;yield return Capture(dir,"seat");
        cam.transform.position=body.TransformPoint(P(-.073f,1.204f,.079f));
        cam.transform.LookAt(body.TransformPoint(P(-.215f,.999f,.62f)));
        cam.fieldOfView=56;yield return Capture(dir,"console");
        inspecting=false;
        s.view=1;s.mirror=true;yield return Capture(dir,"mirror");s.mirror=false;
        for(s.view=0;s.view<5;s.view++)yield return Capture(dir,"view"+s.view);
        if(portraitBench){
            // Frame both faces between the rear-view mirror and the front passenger headrest.
            var previousHUD=hideHud;hideHud=true;inspecting=true;
            cam.transform.position=body.TransformPoint(P(-.205f,1.215f,.539f));
            cam.transform.LookAt(body.TransformPoint(P(-.218f,1.244f,.02f)));
            cam.fieldOfView=54;
            yield return Capture(dir,"Cabin");
            yield return PortraitSample("Cabin");
            inspecting=false;hideHud=previousHUD;
        }
        s.view=0;
        SelectCar(0);
        for(int k=1;k<Places.Length;k++){
            var path=Path(GateNode,Nearest(Places[k]));Debug.Log("AUDIT path "+Labels[k]+" "+path.Count+" error "+Vector3.Distance(path.Last(),Places[k]));
        }
        s.basement=false;s.p=P(-84,.04f,-1.4f);s.yaw=-90;Sync();
        var prePhoto=s.p;var savedView=s.view;var originalSky=s.sky;bool savedHud=hideHud;
        bool photoOK=BeginPhoto();
        if(photoOK){
            for(int i=0;i<carAngles.Length;i++){
                SetPhoto(i);PhotoPose();
                var aim=(body.TransformPoint(P(0,.858f,0))-cam.transform.position).normalized;
                photoOK&=Vector3.Dot(aim,cam.transform.forward)>.999f&&cam.fieldOfView>=7&&cam.fieldOfView<=74;
            }
            SetPhoto(-1);photoOK&=photoAngle==5;
            SetPhoto(6);photoOK&=photoAngle==0;
            float clock=s.clock;
            hideHud=false;
            yield return Capture(dir,"xtPhotoMode");
            photoOK&=clock==s.clock;
            hideHud=!savedHud;s.sky=(s.sky+1)%3;LightPreset();EndPhoto();
        }
        Debug.Log("AUDIT xtPhoto "+(photoOK&&originalSky==s.sky&&s.p==prePhoto&&photoAngle<0&&hideHud==savedHud&&s.view==savedView));
        inspecting=true;exposure.fixedExposure.value=12.2f;
        foreach(int yaw in new[]{-35,-140,-90}){
            cam.transform.position=body.TransformPoint(Q(yaw)*P(0,1.62f,yaw==-90?8:6.9f));
            cam.transform.LookAt(body.TransformPoint(P(0,.86f,0)));cam.fieldOfView=26;
            yield return Capture(dir,"SUV-"+Mathf.Abs(yaw));
            if(yaw!=-90){
                s.turns.Toggle(-1);brake=true;Sync();
                yield return Capture(dir,yaw==-35?"turnFront":"turnRear");
                s.turns.Toggle(-1);brake=false;Sync();
            }
        }
        cam.transform.position=body.TransformPoint(P(-2.36f,.622f,1.82f));
        cam.transform.LookAt(body.TransformPoint(P(-.82f,.43f,1.389f)));cam.fieldOfView=34;
        yield return Capture(dir,"alloy");
        cam.transform.position=body.TransformPoint(P(-1.42f,1.17f,3.96f));
        cam.transform.LookAt(body.TransformPoint(P(-.33f,.808f,2.184f)));
        cam.fieldOfView=29;yield return Capture(dir,"nose");
        cam.transform.position=body.TransformPoint(P(-8.3f,1.82f,7.75f));
        cam.transform.LookAt(body.TransformPoint(P(0,.83f,.14f)));
        cam.fieldOfView=16;yield return Capture(dir,"xtHero");
        cam.transform.position=body.TransformPoint(P(0,14,0));
        cam.transform.rotation=Quaternion.LookRotation(-body.up,body.forward);
        cam.fieldOfView=22;yield return Capture(dir,"xtTop");
        // Frontal, fuel door, tail lamp and panoramic roof reference angles.
        foreach(var view in new[]{
            ("xtFace",P(0,1.48f,5.58f),P(0,.87f,1.52f),29f),
            ("xtRight",P(12,1.34f,.08f),P(0,.82f,0),15f),
            ("xtRear",P(3.15f,1.89f,-5.65f),P(0,.88f,-.88f),32f),
            ("xtHigh",P(-7,4.88f,-3.45f),P(0,.83f,0),23f)
        }){
            cam.transform.position=body.TransformPoint(view.Item2);
            cam.transform.LookAt(body.TransformPoint(view.Item3));
            cam.fieldOfView=view.Item4;
            float near=cam.nearClipPlane;
            if(view.Item1=="xtHigh")cam.nearClipPlane=4.9f;
            yield return Capture(dir,view.Item1);
            cam.nearClipPlane=near;
        }
        yield return PortalViews(dir);
        yield return MarketViews(dir);
        cam.transform.position=P(225,112,292);cam.transform.LookAt(P(221,22,497));cam.fieldOfView=51;
        yield return Capture(dir,"hexu");
        bool block=hexu.Length==25&&hexu.Select(r=>r[0]).Distinct().Count()==10&&
            hexu.All(r=>solids.Hits(Foot(Point(r[2]))))&&!solids.Hits(Foot(XZ(205,495)));
        Debug.Log("AUDIT hexu "+block);
        cam.transform.position=P(-112,68,-127);cam.transform.LookAt(P(3,45,-3));cam.fieldOfView=56;
        yield return Capture(dir,"courtyard");
        bool courtClear=!solids.Hits(Foot(XZ(-39,72)))&&!solids.Hits(Foot(XZ(14,85)));
        bool covered=true;
        for(int k=-1;k<=1;k+=2)for(int j=0;j<(k>0?3:4);j++)
            covered&=solids.Hits(Foot(XZ(k>0?-47+j*51:-60+j*49,k>0?41+j*9:-54-j*5)));
        Debug.Log("AUDIT residences "+covered+" courtClear "+courtClear+" corridors "+streets.Count(Landscaped));
        cam.transform.position=P(-56,1.61f,20);cam.transform.LookAt(P(-15,1.28f,18));cam.fieldOfView=60;
        yield return Capture(dir,"herbs");
        cam.transform.position=P(-8,3.4f,21);cam.transform.LookAt(P(4,8,46));cam.fieldOfView=48;
        yield return Capture(dir,"residence");
        cam.transform.position=P(-95,1.65f,12);cam.transform.LookAt(P(-105,1.56f,60));cam.fieldOfView=53;
        yield return Capture(dir,"wanDong");
        s.p=P(-89,.04f,-2.16f);s.yaw=-52;Sync();
        cam.transform.position=P(-100,1.92f,2.1f);
        cam.transform.LookAt(P(-78,2.46f,-5.7f));cam.fieldOfView=46;
        yield return Capture(dir,"estate");
        cam.transform.position=P(-66.3f,1.52f,2.62f);cam.transform.LookAt(P(-75,1.96f,.17f));
        cam.fieldOfView=42;yield return Capture(dir,"pavilion");
        cam.transform.position=P(-111.3f,1.62f,71.87f);cam.transform.LookAt(P(-120.4f,1.48f,70.26f));
        cam.fieldOfView=33;yield return Capture(dir,"shelter");
        cam.transform.position=P(-89.2f,1.24f,-7.84f);cam.transform.LookAt(P(-80.5f,1.41f,-10.21f));
        cam.fieldOfView=37;yield return Capture(dir,"garden");
        cam.transform.position=P(-100,1.92f,2.1f);
        cam.transform.LookAt(P(-78,2.46f,-5.7f));cam.fieldOfView=46;
        s.sky=1;LightPreset();yield return Capture(dir,"golden");
        s.sky=2;LightPreset();yield return Capture(dir,"rain");
        s.sky=0;LightPreset();
        inspecting=false;
        SelectCar(0);
        yield return WalkAudit(dir);
        yield return MarketWalk(dir);
        yield return GardenStreetViews(dir);
        bool safe=true;
        for(int step=0;step<260;step++){
            s.clock=step*.1f;
            safe&=SignalPhase!=2||CrossPhase!=2;
            for(int a=-1;a<=1;a+=2){
                float cap=ApproachSpeed(XZ(-181.06f-a*24.5f,a>0?172.74f:182.33f),Vector3.right*a,13);
                safe&=CrossPhase==0?cap<.05f:cap==13;
            }
        }
        Debug.Log("AUDIT cross "+safe);
        s.basement=false;s.p=Junction-Approach*43+Right(Approach)*1.85f;
        s.p.y=.04f;s.yaw=Yaw(Approach);s.speed=9;s.pilot=true;s.destination=1;
        s.route.Add(Junction+Right(Approach)*1.85f);
        s.clock=16;
        for(int k=0;k<270;k++)FixedUpdate();
        float gap=Vector3.Dot(Junction-s.p,Approach);
        Debug.Log("AUDIT red "+(s.speed<.05f&&Mathf.Abs(gap-18.6f)<.3f)+" gap "+gap);
        yield return Capture(dir,"signal");
        inspecting=true;
        cam.transform.position=P(-215,2.83f,172.7f);
        cam.transform.LookAt(P(-181,2.8f,173));cam.fieldOfView=46;
        yield return Capture(dir,"dingan");
        cam.transform.position=P(-138,15,141);
        cam.transform.LookAt(P(-108,0,176));cam.fieldOfView=58;
        yield return Capture(dir,"avenue");
        cam.transform.position=P(-245,78,180);
        cam.transform.LookAt(P(-298,2,76));cam.fieldOfView=46;
        yield return Capture(dir,"campus");inspecting=false;
        s.clock=26;
        for(int k=0;k<60;k++)FixedUpdate();
        Debug.Log("AUDIT green "+(s.speed>2&&Vector3.Dot(Junction-s.p,Approach)<gap));
        s.pilot=false;s.speed=0;s.view=0;s.route.Clear();
        s.p=Junction-Approach*38+Right(Approach)*1.85f;s.p.y=.04f;Sync();
        yield return Capture(dir,"crossing");
        inspecting=true;
        cam.transform.position=body.TransformPoint(P(-3.68f,1.16f,6.12f));
        cam.transform.LookAt(body.TransformPoint(P(0,.93f,0)));cam.fieldOfView=29;
        yield return Capture(dir,"Wanan");
        s.sky=1;LightPreset();yield return Capture(dir,"WananSun");s.sky=0;LightPreset();inspecting=false;
        yield return Bench(dir,1,"street");yield return Bench(dir,2,"street");
        Quality(1);
        // The signal and camera fixtures above jump in space and time.
        // Start a reproducible traffic stream here, then keep the same
        // vehicles and clock running through all six consecutive legs.
        float previousScale=Time.timeScale;
        Time.timeScale=0;
        Random.InitState(17091);
        foreach(var car in job.agents)car.t.position=car.cachedPosition=P(0,-90,0);
        SelectCar(0);s.clock=0;
        StreetLife(0);
        Navigate(1);
        int approachTicks=0;
        for(int k=0;k<PilotBudget&&!s.parked;k++){
            approachTicks++;
            FixedUpdate();Physics.SyncTransforms();
            if(k==520||k==870||k==1280||k==1400)yield return CaptureDriveFrame(dir,"route"+k);
        }
        Debug.Log("AUDIT approachTicks "+approachTicks);
        Debug.Log("AUDIT parked="+s.parked+" position="+s.p);
        yield return CaptureDriveFrame(dir,"city");
        Debug.Log("AUDIT driveClock "+(Mathf.Abs(s.clock-approachTicks*Time.fixedDeltaTime)<.05f)+" seconds "+s.clock);
        for(int trial=0;trial<3;trial++){
            if(trial>0){Navigate(1);RunPilot();}
            Debug.Log("AUDIT WanAn "+trial+" "+s.parked+" "+s.p);
            if(trial==0)PortalWalk();
            Navigate(0);RunPilot();
            Debug.Log("AUDIT B1 "+trial+" "+s.parked+" "+s.p);
        }
        // Keep the interrupted parking leg in this traffic stream, before
        // switching worlds and running the unrelated rail and fleet fixtures.
        MidBayAudit();
        Time.timeScale=previousScale;
        for(int i=0;i<4;i++){Quality(i);yield return null;Debug.Log("AUDIT preset "+quality+" range "+cam.farClipPlane);}
        Quality(1);
        var keep=s.p;Switch(1);yield return Capture(dir,"child");Debug.Log("AUDIT childGrip "+gripError);
        if(portraitBench){
            inspecting=true;
            cam.transform.position=body.TransformPoint(P(-.145f,1.267f,.47f));
            cam.transform.LookAt(body.TransformPoint(P(.39f,1.035f,.27f)));
            cam.fieldOfView=76;yield return Capture(dir,"LinPassenger");
            inspecting=false;
        }
        s.view=1;yield return Capture(dir,"childPilot");
        s.view=4;yield return Capture(dir,"childSeat");
        Switch(2);
        yield return Capture(dir,"playground");Switch(0);Debug.Log("AUDIT restore "+(keep==s.p));
        menu=1;yield return Capture(dir,"fleet");menu=0;
        for(int i=1;i<Fleet.Length;i++){
            SelectCar(i);action=true;
            float volume=job.soil.Cast<Transform>().Sum(t=>t.localScale.y);
            for(int k=0;k<90;k++)TickExtras(.02f);
            if(i==1)Debug.Log("AUDIT soil "+(volume-job.soil.Cast<Transform>().Sum(t=>t.localScale.y)));
            if(i==1||i==10||i==15)yield return Capture(dir,"vehicle"+i);
            Debug.Log("AUDIT vehicle "+Fleet[i]+" load "+s.load+" progress "+job.progress);
            if(i==10){
                action=true;
                for(int j=0;j<90;j++)TickExtras(.02f);
                Debug.Log("AUDIT fire calls "+job.calls);
            }
            if(i==15){
                s.line=1;SelectCar(15);
                float dest=active.stops[1].d;
                throttle=1;
                for(int k=0;k<20000;k++){
                    brake=dest-s.rail<s.speed*s.speed/4.4f+.5f;
                    TickRail(.02f);
                    if(brake&&s.speed==0)break;
                }
                brake=false;throttle=0;
                s.doors=Mathf.Abs(s.rail-dest)<9;
                Debug.Log("AUDIT metro stop "+s.doors+" error "+Mathf.Abs(s.rail-dest));
                TickRail(.02f);Sync();
                yield return Capture(dir,"metro6");
                inspecting=true;
                cam.transform.position=body.TransformPoint(P(3.7f,2.42f,8.6f));
                cam.transform.LookAt(body.TransformPoint(P(2.65f,2.5f,-5.25f)));cam.fieldOfView=65;
                yield return Capture(dir,"platform");inspecting=false;
                Debug.Log("AUDIT stops "+active.stops.Count+" "+RailLabel());
            }
        }
        SelectCar(0);s.p=P(-54,-.8f,2);s.yaw=-90;Sync();
        yield return Capture(dir,"gate");
        Time.timeScale=0;
        yield return LongRoutes();
        Time.timeScale=previousScale;
        inspecting=true;
        var shore=XZ(-2084.66f,-9776.35f);
        for(int j=0;j<54;j++)Stream(shore,true);
        Debug.Log("AUDIT lake "+(banks.Hits(Foot(shore))&&!banks.Hits(Foot(shore+Vector3.forward*3))));
        cam.transform.position=shore+P(-26,6.2f,5.7f);
        cam.transform.LookAt(shore+P(57,1,-23));cam.fieldOfView=51;
        yield return Capture(dir,"luxi");
        yield return BayAudit(dir);
        yield return RiverAudit(dir);
        yield return GardenAudit(dir);
        inspecting=false;
        SelectCar(0);yield return Capture(dir,"start");
        yield return Bench(dir,0);yield return Bench(dir,2);
        yield return MovingBench();
        yield return TripViews(dir);
        yield return ReadingViews(dir);
        yield return CrossingViews(dir);
        yield return PlayViews(dir);
        yield return IslandViews(dir);
        yield return SkylineViews(dir);
        yield return HallViews(dir);
        yield return TwinViews(dir);
        yield return StrollViews(dir);
        yield return TerraceViews(dir);
        yield return RidgeViews(dir);
        yield return WanHomesViews(dir);
        Debug.Log("AUDIT COMPLETE");
        Application.Quit();
    }
    IEnumerator BayRun(string dir){
        Directory.CreateDirectory(dir);
        Physics.SyncTransforms();
        yield return WalkAudit(dir);
        inspecting=true;
        SelectCar(0);s.basement=false;s.p=P(-1988,.04f,-10984);Sync();
        yield return BayAudit(dir);Application.Quit();
    }
    IEnumerator BayAudit(string dir){
        for(int i=0;i<55;i++)Stream(BookOrigin,true);
        bool shop=StreetHit(CarAt(BookPoint(6,0,0),Yaw(BookAxis)))&&
            !solids.Hits(Foot(BookPoint(6,0,-22)))&&CanStand(BookPoint(6,.048f,-20),false);
        Debug.Log("AUDIT bookstore "+shop+" axis "+(BookNorth-BookSouth).magnitude);
        bool PathOpen(Vector3[] path){
            for(int j=1;j<path.Length;j++){
                int count=Mathf.CeilToInt(Vector3.Distance(path[j-1],path[j])/.14f);
                for(int k=0;k<=count;k++){
                    var p=Vector3.Lerp(path[j-1],path[j],(float)k/count);
                    if(!CanStand(p+Vector3.up*.04f,false)){Debug.Log("Blocked walkway "+p);return false;}
                }
            }
            return true;
        }
        bool walkable=PathOpen(bridgeRoute)&&PathOpen(plazaRoute.Skip(1).Concat(new[]{XZ(-1963,-10898),BookPoint(6,0,-22)}).ToArray());
        Debug.Log("AUDIT bayWalk "+walkable);
        var rail=bridgeRoute[3]+Right((bridgeRoute[4]-bridgeRoute[3]).normalized)*1.79f;
        bool edges=!CanStand(rail,false)&&StreetHit(CarAt(bridgeRoute[0],0));
        Debug.Log("AUDIT bayRail "+edges+" bank "+banks.Hits(CarAt(bridgeRoute[0],0)));
        
        var eye=bridgeRoute[3]+P(0,1.62f,0);
        cam.transform.position=eye;
        cam.transform.LookAt(BookPoint(2,5,0));cam.fieldOfView=30;
        yield return Capture(dir,"bookstore");
        cam.transform.position=BookPoint(24,16,-44);
        cam.transform.LookAt(BookPoint(4,3,0));cam.fieldOfView=41;
        yield return Capture(dir,"bookRoof");
        cam.transform.position=bridgeRoute[2]+P(0,1.62f,0);
        cam.transform.LookAt(bridgeRoute[1]+P(0,1.46f,0));cam.fieldOfView=61;
        yield return Capture(dir,"boardwalk");
    }
    IEnumerator CaptureDriveFrame(string dir,string name){
        // Drawing a frame may consume random numbers unrelated to traffic.
        var state=Random.state;
        bool previousTest=tripTesting;
        tripTesting=true;
        yield return Capture(dir,name);
        tripTesting=previousTest;
        Random.state=state;
    }
    IEnumerator RoutesOnly(){
        inspecting=hideHud=true;
        Time.timeScale=0;Random.InitState(17095);
        yield return LongRoutes();Application.Quit();
    }
    IEnumerator LongRoutes(){
        // RiverAudit continues on foot from the actual Wuchazi arrival.
        // Keep it last even after more destinations are appended.
        foreach(int id in Enumerable.Range(2,Places.Length-2).OrderBy(id=>id==10)){
            SelectCar(0);Navigate(id);
            int j=0;
            for(;j<145000&&!s.parked&&s.pilot&&s.held<18;j++){
                var prev=s.p;
                if(j<1600){FixedUpdate();Physics.SyncTransforms();}
                else {s.clock+=.02f;Drive(.02f);Traffic(.02f);}
                if((prev-s.p).sqrMagnitude>4||j%20000==0)
                    Debug.Log($"ROUTE progress {Labels[id]} tick {j} {prev} to {s.p} left {s.route.Count} goal {s.route.FirstOrDefault()}");
            }
            Debug.Log($"ROUTE ticks {Labels[id]} {j}");
            if(!s.parked){
                Debug.Log($"ROUTE stalled speed {s.speed} held {s.held} queue {s.queueTime} behind {s.queuedBehind!=null} gridlock {s.guidance.gridlock} attempts {s.guidance.attempts} pass {s.passNodes} left {s.route.Count} goal {s.route.FirstOrDefault()}");
                foreach(var a in job.agents)if((a.cachedPosition-s.p).sqrMagnitude<300)
                    Debug.Log($"ROUTE car {a.cachedPosition} forward {a.cachedForward} speed {a.actual} wait {a.waiting} conflict {a.conflictWait} yield {a.yielding} retreat {a.retreat} kind {a.kind}");
            }
            Debug.Log("AUDIT arrival "+Labels[id]+" "+s.parked+" "+s.p);
            if(id==4)PlazaArrival();
            var state=Random.state;
            yield return null;
            Random.state=state;
        }
    }
    IEnumerator ContactRun(){
        // All driving ticks below are stepped explicitly. Rendering the walk
        // captures must not inject extra traffic ticks or shift signal phases.
        Time.timeScale=0;Random.InitState(17091);
        Physics.SyncTransforms();ContactAudit();
        yield return WalkAudit(Application.temporaryCachePath);
        // WalkAudit returns to B1 without a rendered frame. Run the normal
        // garage crowd update once, so pedestrians from the walk are not
        // left standing still in simulation for the entire driving circuit.
        StreetLife(0);
        // A physics tick can already be queued when the player starts.
        // Use the same initial conditions as the full audit, once only.
        foreach(var car in job.agents)car.t.position=car.cachedPosition=P(0,-90,0);
        s.clock=0;
        Random.InitState(17091);
        for(int trial=0;trial<3;trial++){
            SelectCar(0);Navigate(1);RunPilot();
            Debug.Log("AUDIT WanAn "+trial+" "+s.parked+" "+s.p);
            Navigate(0);RunPilot();Debug.Log("AUDIT B1 "+trial+" "+s.parked+" "+s.p);
        }
        MidBayAudit();
        yield return LongRoutes();
        Debug.Log("AUDIT COMPLETE");Application.Quit();
    }
    void ContactAudit(){
        SelectCar(0);s.basement=false;
        throttle=1;s.p=P(-90,.04f,10);s.yaw=90;s.speed=38;
        // Hard impacts should rebound while never crossing the contact plane.
        bool Wall(int frames,bool alongX,float lo,float hi){
            float edge=-1000,rebound=0;bool clear=true;
            for(int i=0;i<frames;i++){
                Drive(.02f);
                edge=Mathf.Max(edge,alongX?s.p.x:s.p.z);
                rebound=Mathf.Min(rebound,s.speed);
                clear&=!solids.Hits(CarAt(s.p,s.yaw));
            }
            Debug.Log($"HANDLING fixed peak {edge:F3} rebound {rebound:F2} clear {clear}");
            return edge>lo&&edge<hi&&clear&&rebound< -1&&rebound> -5;
        }
        Debug.Log("AUDIT entrance "+Wall(25,true,-86,-85)+" "+s.p);
        float impact=s.p.x;throttle=-1;
        // Include the breakdown recovery interval before measuring reverse clearance.
        for(int i=0;i<180&&s.damage.loss>=.95f;i++)Drive(.02f);
        for(int i=0;i<80;i++)Drive(.02f);
        Debug.Log("AUDIT escape "+(s.p.x<impact-.4f));
        RestoreBody();s.chassis=new Chassis();s.p=P(0,.04f,3);s.yaw=0;s.speed=38;throttle=1;
        Debug.Log("AUDIT trunk "+Wall(35,false,8,10)+" "+s.p);
        RestoreBody();s.chassis=new Chassis();s.p=P(-47,.04f,21);s.speed=38;
        Debug.Log("AUDIT tower "+Wall(38,false,27,31)+" "+s.p);
        var a=job.agents[0];
        bool Crash(bool tail){
            RestoreBody();ResetTrafficDamage(a);
            s.chassis=new Chassis();s.p=tail?P(-107,.04f,0):P(-98,.04f,-9);
            s.yaw=tail?90:0;s.speed=tail?37:36;
            a.prev=XZ(-98,0);a.next=XZ(-72,0);
            a.t.position=a.cachedPosition=a.prev;a.t.rotation=Q(90);a.hull=Sedan(a.prev,90);
            a.actual=0;a.cachedForward=Vector3.right;a.kick=Vector3.zero;a.retreat=2;
            bool clear=true;float transfer=0,at=0,remaining=0;
            for(int i=0;i<30;i++){
                Drive(.02f);
                if(transfer==0&&a.kick.magnitude>.01f){
                    transfer=a.kick.magnitude;at=tail?s.p.x:s.p.z;remaining=s.speed;
                }
                clear&=!CarAt(s.p,s.yaw).Hits(a.hull);
                Traffic(.02f);
                clear&=!CarAt(s.p,s.yaw).Hits(a.hull)&&!solids.Hits(a.hull);
            }
            float pushed=Vector3.Dot(a.cachedPosition-a.prev,tail?Vector3.right:Vector3.forward);
            Debug.Log($"HANDLING car tail {tail} at {at:F2} retained {remaining:F2} transferred {transfer:F2} pushed {pushed:F2} clear {clear}");
            return clear&&transfer>1&&pushed>.5f&&remaining>0&&remaining<28&&
                (tail?at< -102.55f&&at> -103.5f:at< -3.27f&&at> -4.2f);
        }
        Debug.Log("AUDIT sideImpact "+Crash(false)+" "+s.p);
        Debug.Log("AUDIT tailImpact "+Crash(true)+" "+s.p);
        a.kick=Vector3.zero;
        // A moving traffic car must also stop for a stationary player and another traffic car.
        var other=job.agents[1];s.p=P(-98,.04f,0);s.yaw=0;
        void Approach(){
            // Each stop-distance fixture starts with a roadworthy car.
            ResetTrafficDamage(a);a.prioritySince=0;
            a.kick=Vector3.zero;a.prev=XZ(-98,-14);a.next=XZ(-98,20);a.t.rotation=Quaternion.identity;
            a.t.position=a.cachedPosition=a.prev;a.cachedForward=Vector3.forward;a.actual=a.speed=12;
            a.hull=Sedan(a.prev,0);a.waiting=a.retreat=0;
        }
        Approach();
        bool clear=true;
        for(int j=0;j<130;j++){Traffic(.02f);clear&=!CarAt(s.p,s.yaw).Hits(a.hull);}
        Debug.Log("AUDIT trafficPlayer "+(clear&&a.cachedPosition.z> -10&&a.cachedPosition.z< -4.5f));
        s.p=P(-92,.04f,11);
        other.t.position=other.cachedPosition=XZ(-98,0);other.cachedForward=Vector3.right;
        other.hull=Sedan(other.cachedPosition,90);other.retreat=5;
        Approach();clear=true;
        for(int j=0;j<130;j++){Traffic(.02f);clear&=!other.hull.Hits(a.hull);}
        Debug.Log("AUDIT trafficCross "+(clear&&a.cachedPosition.z> -4&&a.cachedPosition.z< -3.1f));
        s.pilot=true;s.speed=9;s.parked=false;s.p=P(-115,.04f,0);s.route.Clear();
        s.route.Add(XZ(-101,0));s.route.Add(XZ(-82,0));
        float gap=YieldDistance(XZ(-98,-12),Vector3.forward,10);
        float busGap=YieldDistance(XZ(-98,-12),Vector3.forward,10,5);
        Debug.Log($"AUDIT busClearance {Mathf.Abs(gap-busGap-2.5f)<.001f} gap {busGap:F2}");
        bool pass=float.IsPositiveInfinity(YieldDistance(XZ(-98,1),Vector3.forward,10));
        s.speed=0;
        bool red=float.IsPositiveInfinity(YieldDistance(XZ(-98,-12),Vector3.forward,10));
        Debug.Log("AUDIT yielding "+(gap>7&&gap<8&&pass&&red)+" gap "+gap);
        s.pilot=false;s.route.Clear();
        foreach(var car in job.agents){car.t.position=car.cachedPosition=P(0,-90,0);car.retreat=0;}
        throttle=0;
        SelectCar(0);
    }
    // Test both imported armatures in world coordinates, including their
    // Blender rest angles, FBX axis conversion and the knee skinning hierarchy.
    void ShoeCheck(bool kid){
        float error=0,slip=0,clearance=0;
        float scale=kid?.735f:1;
        for(int k=0;k<2;k++){
            Vector3 planted=default;
            for(int i=0;i<=40;i++){
                float u=i/40f;
                avatar.Pose(foot+Vector3.forward*(.59f*scale*u),0,u+k,1,s.clock);
                var ankle=avatar.Ankle(k);
                if(i==0)planted=ankle;
                slip=Mathf.Max(slip,Vector3.Distance(ankle,planted));
                error=Mathf.Max(error,Mathf.Abs(ankle.y-foot.y-.088f*scale));
                clearance=Mathf.Max(clearance,avatar.Ankle(1-k).y-ankle.y);
            }
        }
        Debug.Log("AUDIT shoe"+(kid?"Xiao":"Lin")+" "+(error<.002f&&slip<.003f&&clearance>.08f)+" maxY "+error+" drift "+slip+" lift "+clearance);
        avatar.Pose(foot,walkYaw,walkPhase,stride,s.clock);
    }
    IEnumerator CapturePortrait(string dir,string name){
        var oldSky=s.sky;bool hud=hideHud;float yaw=lookYaw,pitch=lookPitch,zoom=footZoom;
        s.sky=1;LightPreset();hideHud=true;FramePortrait();WalkCamera();
        Debug.Log("AUDIT "+name+"Frame "+(cam.fieldOfView<32&&Vector3.Dot(cam.transform.forward,Q(walkYaw)*Vector3.forward)<-.91f));
        yield return Capture(dir,name);
        s.sky=oldSky;LightPreset();hideHud=hud;lookYaw=yaw;lookPitch=pitch;footZoom=zoom;WalkCamera();
    }
    IEnumerator WalkAudit(string dir){
        SelectCar(0);Leave();var start=foot;
        inputStep=Vector3.back*1.4f;
        for(int i=0;i<32;i++)WalkTick(.02f);
        bool moved=walking&&footBelow&&Vector3.Distance(foot,start)>.6f;
        Board();
        Debug.Log("AUDIT walkGarage "+(moved&&!walking));
        s.basement=false;s.p=P(-88,.04f,-2.35f);s.yaw=90;Sync();Leave();
        lookYaw=lookPitch=0;
        MouseLook(30,-35);
        Debug.Log("AUDIT walkMouse "+(Mathf.Abs(lookYaw-90)<.01f&&lookPitch==48&&
            (Q(lookYaw)*Vector3.forward).x>.999f));
        lookYaw=252;lookPitch=5;footZoom=2.86f;
        // Start at the near door, turn, walk into the flank, then back away.
        var origin=foot;float savedWalk=walkYaw;
        inputStep=(s.p-foot).normalized*1.68f;
        for(int i=0;i<45;i++)WalkTick(.02f);
        bool clear=!Foot(foot).Hits(CarAt(s.p,s.yaw));
        var flank=foot;
        inputStep=-inputStep;
        for(int i=0;i<48;i++)WalkTick(.02f);
        bool turned=Mathf.Abs(Mathf.DeltaAngle(walkYaw,Yaw(inputStep)))<1;
        Debug.Log("AUDIT walkTurn "+(clear&&turned&&Vector3.Distance(foot,flank)>.65f)+" away "+Vector3.Distance(foot,flank));
        foot=origin;walkYaw=savedWalk;stride=walkPhase=0;inputStep=footVelocity=Vector3.zero;
        float oldYaw=lookYaw,oldPitch=lookPitch,oldZoom=footZoom;
        lookYaw=0;lookPitch=0;footZoom=3.65f;shoulder=1;shoulderOffset=.47f;
        WalkCamera();float right=cam.transform.position.x-foot.x;
        shoulder=-1;shoulderOffset=-.47f;WalkCamera();float left=cam.transform.position.x-foot.x;
        lookYaw=Yaw(foot-s.p);shoulder=0;shoulderOffset=0;WalkCamera();
        Debug.Log("AUDIT shoulder "+(right>.4f&&left<-.4f&&cameraArm<1.1f)+" offsets "+right+" "+left+" arm "+cameraArm);
        lookYaw=oldYaw;lookPitch=oldPitch;footZoom=oldZoom;cameraArm=-1;
        ShoeCheck(false);
        yield return Capture(dir,"walkLin");
        if(portraitBench){
            yield return PortraitSample("LinWalk",true);
            yield return AuditPortraitDistances(dir,"Lin");
        }
        yield return CapturePortrait(dir,"LinGold");
        float timeScale=Time.timeScale;Time.timeScale=0;
        avatar.Pose(foot,walkYaw,.19f,.92f,s.clock);lookYaw=182;footZoom=3.19f;
        yield return Capture(dir,"stepLin");
        Time.timeScale=timeScale;lookYaw=252;
        Dress(true);footZoom=2.19f;
        ShoeCheck(true);
        yield return Capture(dir,"walkXiao");
        if(portraitBench){
            yield return PortraitSample("XiaoWalk",true);
            yield return AuditPortraitDistances(dir,"Xiao");
        }
        yield return CapturePortrait(dir,"XiaoGold");
        eyes=true;avatar.Visible(false);lookYaw=92;lookPitch=2;
        WalkCamera();
        Debug.Log("AUDIT walkEyes "+(Mathf.Abs(cam.transform.position.y-foot.y-1.155f)<.015f&&cam.transform.forward.x>.99f));
        yield return Capture(dir,"walkEyes");
        eyes=false;avatar.Visible(true);lookYaw=252;
        bool swapped=walking&&walkKid&&!lin.gameObject.activeSelf&&!xiao.gameObject.activeSelf&&buddy.root.gameObject.activeSelf&&avatar.root.gameObject.activeSelf;
        inputStep=Vector3.back*1.5f;
        for(int i=0;i<62;i++)WalkTick(.02f);
        inputStep=Vector3.zero;Board();
        Debug.Log("AUDIT walkCity "+(swapped&&!walking&&lin.gameObject.activeSelf&&xiao.gameObject.activeSelf));
        SelectCar(0);
    }
    // Exercise the same interruption as a navigation command during entry.
    // The normal parking trials above must still reach a complete stop.
    void MidBayAudit(){
        SelectCar(0);Navigate(1);
        for(int k=0;k<PilotBudget&&!s.parked;k++){
            FixedUpdate();Physics.SyncTransforms();
            if(!garage&&s.route.Count==1&&s.parking&&(s.bay-Flat(s.p)).magnitude<3.25f)break;
        }
        var aisle=s.aisle;
        var gap=(s.bay-Flat(s.p)).magnitude;
        Navigate(0);
        bool retreat=gap>2.9f&&gap<3.3f&&s.backing&&s.route.Count>0&&s.route[0]==aisle;
        bool clear=true;
        for(int k=0;k<PilotBudget&&!s.parked;k++){
            FixedUpdate();Physics.SyncTransforms();
            if(!garage&&s.occupied.Hits(CarAt(s.p,s.yaw)))clear=false;
        }
        if(!s.parked||!garage)Debug.LogWarning($"Mid-bay return failed at {s.p} retreat {retreat} held {s.held} queue {s.queueTime} next {s.route.FirstOrDefault()}");
        Debug.Log("AUDIT midBay "+(retreat&&clear&&s.parked&&garage)+" gap "+gap+" clear "+clear);
    }
    const int PilotBudget=7000;
    void RunPilot(){
        for(int k=0;k<PilotBudget&&!s.parked;k++){FixedUpdate();Physics.SyncTransforms();}
    }
}
