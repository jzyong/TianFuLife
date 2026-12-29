using System.Collections;
using UnityEngine;

public partial class Chengdu {
    // Isolated near-field sample. Feed the same walk/camera code one 1/60
    // second tick per rendered frame and keep loading screenshots out of it.
    IEnumerator BarTiming(string stage,int count,System.Action<int> tick){
        var samples=new double[count];
        inspecting=hideHud=false;
        for(int i=0;i<30;i++){WalkCamera();yield return null;}
        int slow=0;
        double start=Time.realtimeSinceStartupAsDouble,last=start;
        for(int i=0;i<count;i++){
            tick(i);yield return null;
            double now=Time.realtimeSinceStartupAsDouble,ms=(now-last)*1000;
            samples[i]=ms;last=now;
            if(ms>33.34)slow++;
        }
        System.Array.Sort(samples);
        Debug.Log($"RINGPERF {stage} {Screen.width}x{Screen.height} q {quality} frames {count} fps {count/(last-start):F2} p95 {samples[(count-1)*95/100]:F2} p99 {samples[(count-1)*99/100]:F2} max {samples[count-1]:F2} over33 {slow}");
        inspecting=hideHud=true;
    }
    IEnumerator HaloRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        Random.InitState(4371);StartAt(3);Quality(2);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        int errors=0;
        void Test(string id,bool ok){
            if(!ok)errors++;
            Debug.Log($"HALO {id} {ok} lead {foot} buddy {partner}");
        }
        var origin=RingCentre;
        for(int i=0;i<60;i++)Stream(origin,true);
        IEnumerator Shot(string name,Vector3 from,Vector3 to,float lens,int sky){
            s.sky=sky;LightPreset();exposure.fixedExposure.value=Daylight;
            cam.transform.position=origin+from;cam.transform.LookAt(origin+to);cam.fieldOfView=lens;
            if(sky==3)SelectLanterns(origin+from);
            yield return Capture(dir,name);
        }
        yield return Shot("axis",P(-86,1.64f,-6),P(4,6,1),57,0);
        yield return Shot("aerial",P(-119,99,-62),P(0,1,0),60,1);
        yield return Shot("evening",P(-94,3,8),P(8,8,0),54,3);
        yield return Shot("approach",P(68.8f,1.69f,-9.2f),P(68.8f,1.4f,-41),68,0);
        yield return Shot("zebra",P(215,21,-15),P(215,0,-7),54,0);
        yield return Shot("steps",P(-64,1.6f,-61),P(-39,7,-39),55,1);
        yield return Shot("folds",P(-204,3,28),P(-260,13,62),60,0);
        yield return Shot("terrace",P(-196,1.64f,50.3f),P(-208.7f,2.47f,53.6f),57,1);
        yield return Shot("shops",P(-249,1.66f,33),P(-253,8,62),67,3);
        yield return Shot("hope",P(146,8,-12),P(98,44,-100),65,0);
        yield return Shot("west",P(-76,88,-20),P(-212,9,64),63,1);
        Test("facades",solids.Hits(Sedan(XZ(-3945,10073),0))&&solids.Hits(Sedan(XZ(-3600,9931),0)));
        bool through=true;
        for(int axis=0;axis<2;axis++)for(int j=-70;j<=70;j++)for(int sign=-1;sign<=1;sign+=2){
            var p=origin+(axis==0?P(j,.04f,6.3f*sign):P(10*sign,.04f,j));
            var probe=p;
            if(RingStep(p,ref probe)||StreetHit(Sedan(p,axis==0?90:0))){
                if(through)Debug.Log($"HALO lane obstruction {p}");
                through=false;
            }
        }
        Test("clear-underpass",through);
        // The west crossing spans two one-way roads. Check the finite stop distance
        // for both directions and release the reservation once the last walker exits.
        int zebra=financeZebras.Length-1;
        var (centre,axisZ,width,_)=financeZebras[zebra];
        financeWatch[zebra]=default;
        financeWatch[zebra].Tick(centre,axisZ,centre,centre+Vector3.right,false,false,width*.5f+.55f);
        bool held=true;
        for(int direction=-1;direction<=1;direction+=2){
            var lead=centre+XZ(5.73f*direction,-21*direction);
            held&=Mathf.Abs(FinanceGap(lead,axisZ*direction,2.25f)-15.71f)<.01f;
        }
        financeWatch[zebra].Tick(centre,axisZ,centre+Vector3.right*13,centre+Vector3.right*12,false,false,width*.5f+.55f);
        Test("west crossing",held&&!financeWatch[zebra].reserved);
        s.sky=0;LightPreset();exposure.fixedExposure.value=Daylight;
        Leave();RingGuide();
        Test("guide",walking&&LeafActive&&LeafPath==ringPath);
        if(!walking){Application.Quit();yield break;}
        inspecting=hideHud=false;ShowRoute();yield return Capture(dir,"map");CloseChart();inspecting=hideHud=true;
        float gap=0;
        float metres=0;
        bool Go(Vector3 point){
            int stalled=0;
            for(int i=0;i<3600&&Flat(point-foot).magnitude>.09f;i++){
                inputStep=Flat(point-foot).normalized*2.85f;
                var before=foot;
                WalkTick(.02f);s.clock+=.02f;
                gap=Mathf.Max(gap,(foot-partner).magnitude);
                metres+=Flat(foot-before).magnitude;
                if(before==foot){if(++stalled>12)break;}else stalled=0;
            }
            if(Flat(point-foot).magnitude<.16f)return true;
            Debug.Log($"HALO blocked at {foot} objective {point}");
            return false;
        }
        bool Path(){
            if(!LeafActive)return false;
            for(int j=0;j<72;j++){
                if(LeafDistance(out var v,out _)<.3f)return true;
                if(!Go(foot+v))break;
            }
            return false;
        }
        for(int j=10;j<ringPath.Length-1;j++){
            bool prev=false;
            var a=ringPath[j-1];var v=ringPath[j]-a;
            for(float t=0;t<v.magnitude;t+=.12f){
                var pt=a+v.normalized*t;pt.y=WalkingHeight(pt,false);
                bool bad=!CanStand(pt,false);
                if(bad&&!prev){
                    errors++;
                    solids.First(Foot(pt),out var hit);
                    Debug.Log($"HALO path probe {j} {pt} obstacle {hit.p} {hit.w} {hit.l}");
                }
                prev=bad;
            }
        }
        bool outward=Path();
        Test($"from-bay metres={metres:F1} gap={gap:F2}",outward&&foot.y>5&&partner.y>5&&gap<2.7f);
        void Place(int k){
            foot=origin+RingGateAxis(k)*50+Vector3.up*5.72f;
            partner=foot+RingGateAxis(k);
            trail.Clear();trail.Add((foot,false));footVelocity=inputStep=Vector3.zero;
        }
        if(!outward)Place(3);
        yield return Shot("onring",P(-50,8.3f,-1),P(10,12,0),58,1);
        gap=0;bool lap=true;
        for(int i=1;i<=128;i++){
            if(!Go(origin+RingRay((224+2*i)*RingArc)*50)){lap=false;break;}
            if(i==16){
                lookYaw=walkYaw;lookPitch=7;cameraArm=-1;WalkCamera();
                yield return Capture(dir,"deck");
            }
            if(i==64){
                RingGuide();
                var remain=LeafDistance(out var turnTo,out _);
                Test($"route along deck {remain:F1}m",remain>590&&remain<615&&turnTo.magnitude<8);
                inspecting=hideHud=false;ShowRoute();yield return Capture(dir,"home");CloseChart();inspecting=hideHud=true;
                RingGuide();RingGuide();
                var oldKid=walkKid;Dress(!walkKid);Test("switch",oldKid!=walkKid);
            }
        }
        Test($"circuit gap={gap:F2}",lap&&foot.y>5&&partner.y>5&&gap<2.7f);
        if(outward){
            RingGuide();gap=0;
            bool back=Path();Test($"back total={metres:F1} gap={gap:F2}",back&&gap<2.7f);
            if(back){Board();Test("board",!walking);Leave();}
        }
        for(int k=0;k<4;k++){
            Place(k);gap=0;
            var axis=RingGateAxis(k);
            bool exit=Go(origin+axis*(57+GateRun(k)))&&foot.y<.16f&&partner.y<.16f;
            bool enter=Go(origin+axis*50)&&foot.y>5&&partner.y>5;
            Test($"access {k} exit={exit} climb={enter} gap={gap:F2}",exit&&enter&&gap<2.7f);
            Test($"pier {k}",solids.Hits(Sedan(origin+axis*49,0)));
        }
        for(int k=0;k<4;k++){
            if(k==2)continue;
            Place(k);gap=0;
            var coil=spirals[k];
            var hub=coil.centre-origin;
            if(k==3){
                yield return Shot("spiral",hub+coil.outward*11+coil.across*8+Vector3.up*2.1f,hub+Vector3.up*3.18f,55,1);
                yield return Shot("coilnight",hub+coil.outward*8.4f+coil.across*7+Vector3.up*7.2f,hub+Vector3.up*2.95f,60,3);
                s.sky=0;LightPreset();exposure.fixedExposure.value=Daylight;
            }
            bool ok=Go(coil.Landing(0,50))&&Go(coil.Tread(0));
            for(int j=1;ok&&j<=SpiralSteps;j++){
                ok=Go(coil.Tread(j));
                if(j==16){
                    var level=foot;
                    var blocked=coil.Tread(j,CoilHalf,foot.y);
                    Test($"spiral rail {k}",RingStep(foot,ref blocked)&&blocked==foot&&RingStep(level,ref level,true));
                    if(k==3){
                        var pos=new LocalProgress{kid=walkKid,foot=foot,partner=partner,walkYaw=walkYaw};
                        EndPair();RestoreWalk(pos);
                        Test("spiral resume",walking&&(foot-pos.foot).magnitude<.02f&&(partner-pos.partner).magnitude<.02f);
                        lookPitch=16;lookYaw=walkYaw;cameraArm=-1;WalkCamera();
                        yield return Capture(dir,"spiralwalk");
                    }
                }
            }
            var bottom=coil.Tread(SpiralSteps)-coil.across*3.3f;
            bool landed=ok&&Go(bottom)&&foot.y<.16f&&partner.y<.16f;
            if(!landed){
                var at=bottom+coil.across*3.28f;
                lowFurniture.First(Foot(at),out var low);
                Debug.Log($"HALO exit stand={CanStand(at,false)} low={low.p} street={StreetHit(Foot(at),onFoot:true)}");
            }
            Test($"spiral down {k} gap={gap:F2}",landed&&gap<2.7f);
            gap=0;
            gardenGuide=3;
            if(k==0){
                inspecting=hideHud=false;ShowRoute();yield return Capture(dir,"coilmap");CloseChart();inspecting=hideHud=true;
            }
            float climb=LeafDistance(out _,out string prompt);
            ok=landed&&climb>26&&climb<32&&prompt=="沿旋梯上桥"&&Path();
            Test($"spiral up {k} route={climb:F1}",ok&&foot.y>5&&partner.y>5&&gap<2.7f);
            gardenGuide=0;
        }
        // Compare a fixed region at the exact same phase with and without
        // occupants. Sampling the ribbon itself excludes silhouettes and sky.
        Place(3);
        bool visit=Go(origin+RingRay(-.54f)*50)&&Go(origin+RingRay(-.25f)*50);
        float cue=s.clock;
        yield return Shot("silk",P(47.52f,10.35f,-5),P(47.52f,6.6f,1.15f),58,3);
        Color32[] Projected(){
            var previous=RenderTexture.active;
            RenderTexture.active=silk;
            var sample=new Texture2D(48,32,TextureFormat.RGBA32,false);
            sample.ReadPixels(new Rect(22,28,48,32),0,0);
            var pixels=sample.GetPixels32();
            Destroy(sample);RenderTexture.active=previous;
            return pixels;
        }
        float Delta(Color32[] a,Color32[] b){
            float sum=0;
            for(int j=0;j<a.Length;j++)sum+=Mathf.Abs(a[j].r-b[j].r)+Mathf.Abs(a[j].g-b[j].g)+Mathf.Abs(a[j].b-b[j].b);
            return sum/a.Length;
        }
        var plain=Projected();
        visit&=Go(origin+XZ(48.44f,0));
        s.clock=cue;
        yield return Shot("silkvisit",P(47.52f,10.35f,-5),P(47.52f,6.6f,1.15f),58,3);
        var response=Projected();
        float glow=Delta(plain,response);
        s.clock+=2;
        yield return Shot("silkflow",P(47.52f,10.35f,-5),P(47.52f,6.6f,1.15f),58,3);
        float motion=Delta(response,Projected());
        Test($"silk guests={glow:F2} flow={motion:F2}",visit&&glow>5&&motion>3);
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-ringprobe")>=0){
            float startAngle=Mathf.Atan2(foot.z-origin.z,foot.x-origin.x);
            lookPitch=23;cameraArm=-1;
            yield return BarTiming("glow",720,t=>{
                float angle=startAngle+(t+4)*.00085f;
                var aim=origin+RingRay(angle)*48.4f;
                inputStep=Vector3.ClampMagnitude(Flat(aim-foot)*22,2.74f);
                lookYaw=-angle*Mathf.Rad2Deg;
                WalkTick(1f/60);s.clock+=1f/60;WalkCamera();
            });
            Test("lit walk",foot.y>5&&partner.y>5&&foot.z-origin.z>25&&Flat(foot-partner).magnitude<2);
        }
        Quality(0);
        yield return Shot("silklow",P(-79,2.7f,-5.82f),P(9,9,0),54,3);
        Test("silk low",silk&&silk.width==2048);
        Quality(2);s.sky=0;LightPreset();exposure.fixedExposure.value=Daylight;
        RingLight(Vector3.zero);Test("silk release",!silk&&!loom);
        RingLight(origin);Test("silk rebuild",silk&&silk.width==4096&&silkTick==-1);
        // Re-enter the scene directly above the northbound lanes without
        // opening or writing the user profile.
        var saved=new LocalProgress{
            kid=true,walkYaw=45,foot=origin+P(10,0,-49),partner=origin+P(10,0,-50)
        };
        saved.foot.y=RingLevel(Mathf.Atan2(-49,10));
        saved.partner.y=RingLevel(Mathf.Atan2(-50,10));
        EndPair();RestoreWalk(saved);
        Test("resume above traffic",walking&&walkKid&&(foot-saved.foot).magnitude<.01f&&(partner-saved.partner).magnitude<.01f);
        var invalid=origin+P(0,6,0);
        Test("reject void",!RingStep(invalid,ref invalid,restore:true));
        Place(1);
        RingGuide();RingGuide();gap=0;
        bool farReturn=Path();
        Test($"opposite return gap={gap:F2}",farReturn&&gap<2.7f&&Flat(foot-s.p).magnitude<2.4f);
        Place(0);
        inputStep=-RingGateAxis(0)*2.85f;
        for(int i=0;i<180;i++)WalkTick(.02f);
        Test("rail",foot.y>5&&Flat(foot-origin).magnitude>45.32f);
        Place(1);gap=0;
        bool square=Go(origin+RingGateAxis(1)*73)&&Go(XZ(-3760,10056))&&Go(XZ(-3834,10054))&&Go(XZ(-3930,10052))&&Go(MallBench+Vector3.forward*1.34f);
        Test($"forecourt gap={gap:F2}",square&&gap<2.7f);
        bool sit=square&&TakeSeat();
        if(sit){
            for(int i=0;i<105;i++)WalkTick(.02f);
            Test("seat",seatSite==financeSeatStart+3&&seatProgress==1);
            TakeSeat();
            for(int i=0;i<105;i++)WalkTick(.02f);
        }
        Test("stand",sit&&seatProgress==0&&Go(XZ(-3945,10051))&&Go(XZ(-3945,10071)));
        gardenGuide=0;
        RingGuide();gap=0;
        float startDistance=LeafDistance(out _,out _);
        inspecting=hideHud=false;ShowRoute();yield return Capture(dir,"squaremap");CloseChart();inspecting=hideHud=true;
        bool parked=Path();
        Test($"mall return predicted={startDistance:F1} gap={gap:F2}",parked&&gap<2.7f&&startDistance>800&&Flat(foot-s.p).magnitude<2.4f);
        IEnumerator CafeShot(string name,Vector3 from,Vector3 target,float lens,int sky){
            yield return Shot(name,from-origin,target-origin,lens,sky);
        }
        yield return CafeShot("pavilion",CoffeePoint(9,2.15f,10),CoffeePoint(0,2,0),52,1);
        yield return CafeShot("eveningbar",CoffeePoint(2,1.55f,8),CoffeePoint(0,2.06f,0),53,3);
        yield return CafeShot("quarter",CoffeePoint(13,23,18),CoffeePoint(-9,1,8),58,0);
        Test("bar solid",solids.Hits(Sedan(CoffeePoint(0,0,.56f),CoffeeYaw)));
        gardenGuide=0;
        CoffeeGuide();gap=0;
        float cafeMetres=LeafDistance(out _,out _);
        inspecting=hideHud=false;ShowRoute();yield return Capture(dir,"coffeemap");CloseChart();inspecting=hideHud=true;
        bool timedRun=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-ringprobe")>=0;
        if(timedRun){
            Place(2);lookYaw=Yaw(RingGateAxis(2));lookPitch=19;eyes=false;cameraArm=-1;
            s.sky=1;LightPreset();
            yield return BarTiming("stairs",800,t=>{
                float dist=LeafDistance(out var v,out _);
                if(dist>.1f)lookYaw=Mathf.MoveTowardsAngle(lookYaw,Yaw(v),2.5f);
                inputStep=dist>.1f?Flat(v).normalized*3.45f:Vector3.zero;
                WalkTick(1f/60);s.clock+=1f/60;WalkCamera();
            });
            Test("rendered approach",AtCoffee(foot));
            CoffeeGuide();Test("probe rewind",Path());CoffeeGuide();
            Test("end return",!LeafActive);
            CoffeeGuide();Test("restart cafe",LeafActive&&LeafPath==coffeePath);gap=0;
        }
        bool reached=Path();
        Test($"from bay to cafe {cafeMetres:F1} gap={gap:F2}",reached&&AtCoffee(foot)&&gap<2.7f);
        lookYaw=CoffeeYaw;lookPitch=12;cameraArm=-1;eyes=false;
        inputStep=footVelocity=Vector3.zero;
        for(int i=0;i<38;i++)WalkTick(.02f);
        Test("window facing",Mathf.Abs(Mathf.DeltaAngle(walkYaw,CoffeeYaw))<10);
        WalkCamera();inspecting=hideHud=false;yield return Capture(dir,"window");inspecting=hideHud=true;
        if(reached&&BeginDrinks()){
            if(timedRun){
                yield return BarTiming("tray",260,t=>{
                    Pour(t>=10&&t<117||t>=140&&t<206,1f/60);
                    WalkCamera();
                });
                Test("rendered drinks",pouring==2&&DrinkScore()>=97);EndDrinks();BeginDrinks();
            }
            Pour(true,.6f);Test("entry latch",!flowing&&levels[0]==0);
            Pour(false,0);Pour(true,.51f);Pour(false,0);
            Test("short pour",missed&&pouring==0);
            Pour(true,3);Test("overflow",waitUp&&missed&&pouring==0);
            EndDrinks();Test("cancel",!tray&&walking&&BeginDrinks());
            Pour(false,0);Pour(true,1.78f);Pour(false,0);
            Test("latte",pouring==1&&!missed);
            Pour(true,.88f);WalkCamera();
            inspecting=hideHud=false;yield return Capture(dir,"pour");
            Pour(true,.21f);Pour(false,0);
            Test("pair drinks",pouring==2&&DrinkScore()>=97);
            yield return Capture(dir,"twocups");
            Pour(true,.02f);Test("finish",!tray&&walking);
            inspecting=hideHud=true;
        }else Test("service",false);
        CoffeeGuide();gap=0;
        parked=Path();
        Test($"cafe return gap={gap:F2}",parked&&gap<2.7f&&Flat(foot-s.p).magnitude<2.4f);
        // Follow a moving contact through the actual mall facade and car
        // solver. Run muted as in every replay, and let the audio clock run.
        if(parked)Board();
        SelectCar(0);s.basement=false;s.p=P(-3950,.04f,10069.15f);
        throttle=turn=0;brake=false;s.yaw=72;s.speed=15;
        bool touched=false,clear=true;
        for(int i=0;i<45;i++){
            Drive(.02f);
            touched|=scrapeSource.isPlaying;
            clear&=!solids.Hits(CarAt(s.p,s.yaw));
        }
        Test($"shop scrape triggered={touched} clear={clear} along={s.p.x+3950:F2} speed={s.speed:F2}",
            touched&&clear&&s.speed>2&&s.p.x> -3944&&scrapeSource.mute);
        yield return new WaitForSecondsRealtime(.4f);
        Test("shop scrape ended",!scrapeSource.isPlaying);
        Debug.Log($"HALO COMPLETE errors={errors}");Application.Quit();
    }
}
