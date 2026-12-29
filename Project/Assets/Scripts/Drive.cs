using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
public partial class Chengdu {
    static readonly Vector3 GateNode=XZ(-98.84f,0);
    static readonly Vector3[] Places={GateNode,XZ(71,320),XZ(196,2580),XZ(-3317,10007),XZ(-3134,8513),XZ(-2002,-6548),XZ(-2202,-7464),XZ(-2141,-9646),XZ(-2472,-11165),XZ(-1986.72f,-10986.06f),XZ(-1647.43f,7185.64f),XZ(-1271.86f,7289.03f),XZ(-2156.94f,7085.96f)};
    static readonly string[] Labels={"本草荟 B1","万安","新川路","金融城","锦城广场","天府公园","西博城","兴隆湖","科学城","兴隆湖书店","五岔子大桥","芙蓉岛公园","世纪城新会展中心"};
    static readonly string[] Fleet={"SUV","挖掘机","装载机","推土机","自卸车","汽车起重机","混凝土搅拌车","压路机","叉车","巡逻警车","消防车","救护车","高速列车","客运列车","货运列车","地铁","蒸汽列车"};
    class DriveState {
        public Errand fruit=new Errand();
        public Vector3 p=P(20.5f,-4,6.8f);
        public Damage damage=new Damage();
        public CruiseRoute cruise;
        public Guidance guidance=new Guidance();
        public Chassis chassis=new Chassis();
        public float yaw=0,speed,steer,spin,clock,gate,rail,work,load;
        public bool mirror,lamps;
        public TurnCircuit turns=new TurnCircuit();
        public int sky;
        public int view,car,destination=-1,line;
        public bool backing;
        public Vector3? pin;
        public int landmark=-1;
        public bool basement=true,pilot,parked,doors,beacon;
        public List<Vector3> route=new List<Vector3>();
        public Transform root;
        public GameObject parking;
        public Hull occupied;
        public Vector3 bay,aisle;
        public Vector3 contactStart;
        public Agent queuedBehind;
        public int passNodes;public float passTimer;
        public float held,queueTime,pilotRemainder,pilotAcceleration;
    }
    int mode,menu,quality=1;
    readonly DriveState[] saves=new DriveState[3];
    DriveState s=>saves[mode];
    Transform glass,body,lin,xiao,steering;
    Transform[] wheels;
    Quaternion[] rest;
    bool train=>s.car>=12;
    bool park=>mode==2;
    bool garage=>s.basement;
    string road="本草荟",note="";
    float noteEnd;
    void Tell(string msg){note=msg;noteEnd=Time.unscaledTime+4;}
    void Initialize(){
        Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        publicParking=Rows("Parking").Select(r=>Point(r[0])).ToArray();
        AudioSetup();ReadCity();SetupExtras();Switch(0);Quality(1);
        string[] args=Environment.GetCommandLineArgs();int test=Array.IndexOf(args,"-audit");
        int cruiseTest=Array.IndexOf(args,"-cruisecheck");
        if(cruiseTest>=0&&cruiseTest+1<args.Length){
            StartCoroutine(CruiseAudit(args[cruiseTest+1],Array.IndexOf(args,"-reloadjourney")>=0));return;
        }
        int concourse=Array.IndexOf(args,"-concourse");
        if(concourse>=0&&concourse+1<args.Length){StartCoroutine(ConcourseRun(args[concourse+1]));return;}
        int halo=Array.IndexOf(args,"-halo");
        if(halo>=0&&halo+1<args.Length){StartCoroutine(HaloRun(args[halo+1]));return;}
        int parkBench=Array.IndexOf(args,"-parkbench");
        if(parkBench>=0&&parkBench+1<args.Length){StartCoroutine(ParkBench(args[parkBench+1],Array.IndexOf(args,"-parkprobe")>=0));return;}
        int localTest=Array.IndexOf(args,"-localtest");
        if(localTest>=0&&localTest+1<args.Length){StartCoroutine(LocalCheck(args[localTest+1]));return;}
        int tideTest=Array.IndexOf(args,"-tide");
        if(tideTest>=0&&tideTest+1<args.Length){StartCoroutine(TideRun(args[tideTest+1]));return;}
        int crownTest=Array.IndexOf(args,"-crown");
        if(crownTest>=0&&crownTest+1<args.Length){StartCoroutine(CrownRun(args[crownTest+1]));return;}
        int endurance=Array.IndexOf(args,"-endurance");
        int drivePlus=Array.IndexOf(args,"-driveplus");
        if(drivePlus>=0&&drivePlus+1<args.Length){StartCoroutine(DrivePlusRun(args[drivePlus+1]));return;}
        int fubinTest=Array.IndexOf(args,"-fubin");if(fubinTest>=0&&fubinTest+1<args.Length){StartCoroutine(FubinRun(args[fubinTest+1]));return;}
        int reedTest=Array.IndexOf(args,"-reed");if(reedTest>=0&&reedTest+1<args.Length){StartCoroutine(ReedRun(args[reedTest+1]));return;}
        int schoolTest=Array.IndexOf(args,"-academy");
        if(schoolTest>=0&&schoolTest+1<args.Length){StartCoroutine(AcademyRun(args[schoolTest+1]));return;}
        int inkTest=Array.IndexOf(args,"-pigment");
        if(inkTest>=0&&inkTest+1<args.Length){StartCoroutine(PigmentRun(args[inkTest+1]));return;}
        int fruitTest=Array.IndexOf(args,"-orchard");
        if(fruitTest>=0&&fruitTest+1<args.Length){StartCoroutine(OrchardRun(args[fruitTest+1]));return;}
        int roam=Array.IndexOf(args,"-roam");
        if(roam>=0&&roam+1<args.Length){StartCoroutine(RoamRun(args[roam+1]));return;}
        int district=Array.IndexOf(args,"-district");
        if(district>=0&&district+1<args.Length){StartCoroutine(DistrictRun(args[district+1]));return;}
        int bays=Array.IndexOf(args,"-bays");
        if(bays>=0&&bays+1<args.Length){StartCoroutine(WanHomesRun(args[bays+1]));return;}
        int peaks=Array.IndexOf(args,"-peaks");
        if(peaks>=0&&peaks+1<args.Length){StartCoroutine(RidgeRun(args[peaks+1]));return;}
        int terrace=Array.IndexOf(args,"-terrace");
        if(terrace>=0&&terrace+1<args.Length){StartCoroutine(TerraceRun(args[terrace+1]));return;}
        int stroll=Array.IndexOf(args,"-stroll");
        if(stroll>=0&&stroll+1<args.Length){StartCoroutine(StrollRun(args[stroll+1]));return;}
        int twins=Array.IndexOf(args,"-twins");
        if(twins>=0&&twins+1<args.Length){StartCoroutine(TwinRun(args[twins+1]));return;}
        int show=Array.IndexOf(args,"-hall");
        if(show>=0&&show+1<args.Length){StartCoroutine(HallRun(args[show+1]));return;}
        int ginkgoTest=Array.IndexOf(args,"-ginkgo");
        if(ginkgoTest>=0&&ginkgoTest+1<args.Length){StartCoroutine(GinkgoRun(args[ginkgoTest+1]));return;}
        int peakTest=Array.IndexOf(args,"-peakview");
        if(peakTest>=0&&peakTest+1<args.Length){StartCoroutine(PeakRun(args[peakTest+1]));return;}
        int skyTest=Array.IndexOf(args,"-sky");
        if(skyTest>=0&&skyTest+1<args.Length){StartCoroutine(SkylineRun(args[skyTest+1]));return;}
        int island=Array.IndexOf(args,"-isle");
        if(island>=0&&island+1<args.Length){StartCoroutine(IslandRun(args[island+1]));return;}
        int sprout=Array.IndexOf(args,"-sprout");
        if(sprout>=0&&sprout+1<args.Length){StartCoroutine(PlayRun(args[sprout+1]));return;}
        int crossing=Array.IndexOf(args,"-crossing");
        if(crossing>=0&&crossing+1<args.Length){StartCoroutine(CrossingRun(args[crossing+1]));return;}
        int trips=Array.IndexOf(args,"-trips");
        if(trips>=0&&trips+1<args.Length){StartCoroutine(TripsRun(args[trips+1]));return;}
        if(Array.IndexOf(args,"-routes")>=0){StartCoroutine(RoutesOnly());return;}
        if(Array.IndexOf(args,"-handling")>=0){StartCoroutine(HandlingRun());return;}
        int arbor=Array.IndexOf(args,"-arbor");
        if(arbor>=0&&arbor+1<args.Length){StartCoroutine(GardenStreetRun(args[arbor+1]));return;}
        int market=Array.IndexOf(args,"-market");
        if(market>=0&&market+1<args.Length){StartCoroutine(MarketRun(args[market+1]));return;}
        int portals=Array.IndexOf(args,"-portals");
        if(portals>=0&&portals+1<args.Length){StartCoroutine(PortalRun(args[portals+1]));return;}
        int garden=Array.IndexOf(args,"-garden");
        if(garden>=0&&garden+1<args.Length){StartCoroutine(GardenRun(args[garden+1]));return;}
        int river=Array.IndexOf(args,"-river");
        if(river>=0&&river+1<args.Length){StartCoroutine(RiverRun(args[river+1]));return;}
        int reading=Array.IndexOf(args,"-reading");
        if(reading>=0&&reading+1<args.Length){StartCoroutine(ReadingRun(args[reading+1]));return;}
        int bay=Array.IndexOf(args,"-bay");
        if(bay>=0&&bay+1<args.Length){StartCoroutine(BayRun(args[bay+1]));return;}
        if(Array.IndexOf(args,"-contacts")>=0){StartCoroutine(ContactRun());return;}
        if(endurance>=0&&endurance+1<args.Length&&int.TryParse(args[endurance+1],out int seconds)){StartCoroutine(Endurance(Mathf.Clamp(seconds,30,3600)));return;}
        if(test>=0&&test+1<args.Length){StartCoroutine(Audit(args[test+1]));return;}
        // All automated runs above start directly with the gameplay HUD.
        interactiveAudio=!Application.isBatchMode;
        SetOutput(interactiveAudio&&Application.isFocused);
        openingVisible=!Application.isBatchMode;
        OpenProgress();
    }
    void Quality(int q){
        // The low presets omit planar captures. Keep the studio glass satin
        // indoors instead of reflecting the outdoor sky cubemap.
        if(palette.TryGetValue("d4dcdfmirror",out var salon)){
            salon.SetColor("_BaseColor",ColorOf(q>=2?"d4dcdf":"687881"));
            salon.SetFloat("_Metallic",q>=2?1:0);
            salon.SetFloat("_Smoothness",q>=2?.996f:.33f);
        }
        cam.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>().antialiasing=
            q>=1?UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing:
            UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing;
        ao.active=q>0;quality=q;cam.farClipPlane=15500;QualitySettings.lodBias=.65f+q*.4f;
        ranges[0]=new[]{560,900,1200,1450}[q];
        ranges[FarBlockLayer]=new[]{2900,4250,6300,8100}[q];
        blockMaterial.SetFloat("_NearRing",Mathf.Min(ranges[0]*.881f,975));
        blockMaterial.SetFloat("_FarRing",ranges[FarBlockLayer]);
        ranges[DetailLayer]=new[]{77,116,157,215}[q];
        cam.layerCullDistances=ranges;
        sunShadows.maxShadowDistance.value=new[]{42,74,108,154}[q];
        // Keep the full shadow reach. Put the complete chase car (about
        // 5-10 metres from the camera) in one near cascade. Film quality
        // retains a fourth partition for close walk/portrait framing.
        sunShadows.cascadeShadowSplitCount.Override(q==3?4:3);
        sunShadows.cascadeShadowSplit2.Override(.34f);
        sunShadows.cascadeShadowSplit1.Override(q==3?.14f:.30f);
        sunShadows.cascadeShadowSplit0.Override(q==3?.042f:q==2?.102f:q==1?.14f:.19f);
        sunLight.shadows=q==0?LightShadows.Hard:LightShadows.Soft;
        if(InLocal)SplitShadows();
    }
    void Switch(int m){
        StopContacts();
        if(m==mode&&s!=null){menu=0;return;}
        if(s!=null)s.root.gameObject.SetActive(false);
        mode=m;menu=0;
        if(s==null){saves[m]=new DriveState{root=Root("World "+m)};ResetCar(0);}
        s.root.gameObject.SetActive(true);city.gameObject.SetActive(!park);
        Spawn();Stream(s.p,true);LightPreset();Sync();
    }
    void ResetCar(int index){
        StopContacts();
        s.fruit=new Errand();
        s.passNodes=0;s.passTimer=0;s.queuedBehind=null;s.held=s.queueTime=s.pilotRemainder=s.pilotAcceleration=0;s.turns=new TurnCircuit();
        s.cruise=null;s.damage.Release();s.damage=new Damage();s.guidance=new Guidance();s.pin=null;s.landmark=-1;
        s.chassis=new Chassis();s.car=index;s.speed=s.steer=s.spin=s.rail=s.work=s.load=0;s.view=0;
        s.backing=s.beacon=s.doors=s.pilot=s.parked=false;s.route.Clear();s.destination=-1;
        s.basement=index==0&&!park;
        s.p=garage?P(20.5f,-4,6.8f):park?XZ(10000,0):XZ(-82,2);s.yaw=garage||park?0:-90;
        if(index>0&&index<=8){
            s.p=(park?XZ(9970,2):XZ(-8,-29))+XZ(0,index==4||index==6?3.5f:-4.5f);
            s.yaw=0;if(index==4||index==6)s.load=2;
        }
        if(train)ResetRail();
        if(job!=null&&!garage&&!train){
            foreach(var a in job.agents)if(a.cachedPosition.y>=0&&CarAt(s.p,s.yaw).Hits(a.hull))
                a.t.position=a.cachedPosition=P(0,-90,0);
        }
    }
    void Spawn(){
        noteEnd=0;ClearRail();Activities();action=unload=false;
        if(body){foreach(var state in saves)state?.damage.Release();body.gameObject.SetActive(false);Destroy(body.gameObject);}
        body=Root(Fleet[s.car],s.root);
        wheels=null;steering=null;
        if(s.car==0){
            var car=Instantiate(Resources.Load<GameObject>("RiverSUV"),body,false).transform;
            car.name="RiverSUV";
            var parts=car.GetComponentsInChildren<Transform>();
            glass=parts.First(x=>x.name=="Glass");
            wheels=new[]{"WheelFL","WheelFR","WheelRL","WheelRR"}.Select(car.Find).ToArray();
            VehicleHardware(parts);
            PrepareVehicleShadows(car);
            if(s.damage.crush>0)s.damage.Bend(body,true,s.damage.dent,s.damage.crush);
            wheelCentres=wheels.Select(t=>body.InverseTransformPoint(t.position)).ToArray();
            steering=parts.First(x=>x.name=="Steering");
            rest=wheels.Select(x=>Quaternion.Inverse(body.rotation)*x.rotation).Concat(new[]{Quaternion.Inverse(body.rotation)*steering.rotation}).ToArray();
            lin=Model(body,"Lin",mode==0?P(-.39f,.67f,.12f):P(.39f,.67f,.12f));
            xiao=Model(body,"Xiao",mode==0?P(.39f,.76f,-.884f):P(-.39f,.826f,.18f));
            Part(body,"32364a",mode==0?P(.39f,.71f,-.884f):P(-.39f,.74f,.18f),P(.4f,.14f,.38f));
            if(mode!=0)Part(body,"409baf",P(-.39f,1,.424f),P(.279f,.035f,.04f));
            Interior();
        }else FleetModel();
        if(!train)FitBeams(body,lamps,s.car==0?2.42f:3.12f,s.car==0?.78f:1.05f);
        if(s.car>=9&&s.car<=11){if(!job.incident.gameObject.activeSelf)Order();}
        else job.incident.gameObject.SetActive(false);
        job.box.gameObject.SetActive(s.car==5||s.car==8);
        Sync();menu=0;
    }
    void SelectCar(int i){job.incident.gameObject.SetActive(false);ResetCar(i);Spawn();}
    Vector3 Nearest(Vector3 a){
        float best=float.MaxValue;Vector3 p=default;
        foreach(var v in links.Keys){float d=(v-a).sqrMagnitude;if(d<best){p=v;best=d;}}
        return p;
    }
    // Directed A* with a nearest reachable endpoint for fragmented OSM ways.
    List<Vector3> Path(Vector3 from,Vector3 to){
        if(schoolRoad!=null&&to==schoolStop)return SchoolRoute(from);
        var open=new SortedSet<(float cost,int tie,Vector3 node)>(Comparer<(float,int,Vector3)>.Create((a,b)=>a.Item1==b.Item1?a.Item2.CompareTo(b.Item2):a.Item1.CompareTo(b.Item1)));
        var g=new Dictionary<Vector3,float>{{from,0}};
        var prev=new Dictionary<Vector3,Vector3>();
        var closed=new HashSet<Vector3>();int next=0;
        open.Add((0,next++,from));Vector3 end=from;float best=float.MaxValue;
        while(open.Count>0){
            var item=open.Min;open.Remove(item);var p=item.node;
            if(!closed.Add(p))continue;
            float h=Vector3.Distance(p,to);if(h<best){end=p;best=h;}
            if(h<.05f)break;
            if(!links.TryGetValue(p,out var vs))continue;
            foreach(var v in vs){
                float d=g[p]+Vector3.Distance(p,v);
                if(g.TryGetValue(v,out float old)&&old<=d)continue;
                g[v]=d;prev[v]=p;open.Add((d+Vector3.Distance(v,to),next++,v));
            }
        }
        var list=new List<Vector3>{end};
        while(prev.TryGetValue(end,out var u)){list.Add(u);end=u;}
        list.Reverse();return list;
    }
    Vector3[] publicParking;
    Vector3 ParkingTarget(int stop){
        var target=Places[stop];
        if(stop==10||stop==11||stop==12)return target; // use the selected bank or forecourt approach
        var site=publicParking.OrderBy(p=>(p-target).sqrMagnitude).First();
        if(Vector3.Distance(site,target)>400)return target;
        var entrance=Nearest(site);
        if(Vector3.Distance(site,entrance)>120)return target;
        Debug.Log("PARKING "+Labels[stop]+" amenity offset "+Vector3.Distance(site,target));
        return site;
    }
    void ParkRoadside(List<Vector3> path){
        var last=path.Last();var f=(last-path[path.Count-2]).normalized;
        var r=Right(f);
        if(s.parking){
            Destroy(s.parking.GetComponent<MeshFilter>().sharedMesh);Destroy(s.parking);
        }
        s.parking=null;
        if(schoolRoad!=null&&last==schoolStop){SchoolBay();return;}
        Vector3 center=default;
        // Require space for the parked pair, a straight reversing path and the turnout.
        bool Bay(){
            var forward=f;
            for(int i=0;i<24;i++){
                f=Q((i%2==0?1:-1)*((i+1)/2)*15)*forward;r=Right(f);
                center=last+r*10+f*7;
                float a=Yaw(f);
                if(roadSurface.Hits(new Hull(center,a,4.4f,2.7f)))continue;
                if(solids.Hits(new Hull(center,a,4.5f,3.1f))||banks.Hits(new Hull(center,a,4.5f,3.1f)))continue;
                if(solids.Hits(new Hull(center-f*6,a,2.9f,3.5f))||banks.Hits(new Hull(center-f*6,a,2.9f,3.5f)))continue;
                if(solids.Hits(new Hull(last+r*5-f*.7f,a,5.8f,2.8f))||banks.Hits(new Hull(last+r*5-f*.7f,a,5.8f,2.8f)))continue;
                if(StreetHit(Sedan(center-r*3.2f,a)))continue;
                return true;
            }
            return false;
        }
        if(!Bay()){
            bool found=false;
            // Try an earlier junction if the closest mapped endpoint is built up.
            for(int i=path.Count-2;i>=1;i--){
                last=path[i];f=(last-path[i-1]).normalized;
                if(!Bay())continue;
                s.route.RemoveRange(s.route.Count-(path.Count-i-1),path.Count-i-1);
                path.RemoveRange(i+1,path.Count-i-1);found=true;break;
            }
            if(!found){Tell("附近无空车位，将停在路边");return;}
        }
        var b=new Batch();
        b.Box("616569",center,P(10.2f,.13f,8.5f),Yaw(f));
        b.Box("616569",last+r*7,P(16,.11f,6),Yaw(f));
        for(int k=-1;k<=2;k++){
            var strip=center+r*((k-.5f)*3.2f);
            b.Strip("f5f5eb",strip-f*3.58f,strip+f*3.58f,.12f,.08f);
        }
        var occupied=center-r*3.2f;
        s.parking=b.Bake(this,"P",s.root);
        s.occupied=Sedan(occupied,Yaw(f));
        Saloon(s.parking.transform,occupied+Vector3.up*.061f,Yaw(f),"576e84");
        Vector3 bay=center;
        for(int k=0;k<=1;k++){
            var candidate=center+r*k*3.2f;
            if(job.agents.All(a=>(a.t.position-candidate).sqrMagnitude>15)){bay=candidate;break;}
        }
        s.route.Add(last+r*6-f*.7f);
        s.bay=bay;s.aisle=bay-f*5.4f;
        s.route.Add(s.aisle);s.route.Add(bay);
    }
    const int MapStop=100;
    static string StopName(int id)=>id==MapStop?"地图标记":id<0?"自由巡游":Labels[id];
    bool ExitingCourt(Vector3 p)=>garage||p.x>-96&&p.x<40&&Mathf.Abs(p.z)<5;
    void Navigate(int dest,List<Vector3> markedPath=null,bool automatic=true){
        var p=Flat(s.p);
        bool exit=ExitingCourt(p);
        var path=markedPath==null?null:new List<Vector3>(markedPath);
        if(!park&&dest<0){
            path=CruisePath(exit);
            if(path==null){StopCruise();return;}
        }else if(!park&&path==null&&!(exit&&dest==0)){
            path=Path(exit?GateNode:Nearest(p),Nearest(dest>0?ParkingTarget(dest):Places[dest]));
            if((path[path.Count-1]-Places[dest]).magnitude>600){
                mapStatus="当前路网未连通，请选择其他地点";Tell(mapStatus);return;
            }
        }
        if(dest>=0||park)s.cruise=null;
        s.guidance.anchor=p;s.guidance.end=path==null?GateNode:path[path.Count-1];
        s.guidance.offCourse=s.guidance.retry=0;s.guidance.CancelAction();s.guidance.progress=p;
        mapDirty=true;lastMapCount=-1;
        menu=0;s.passNodes=0;s.passTimer=0;s.queuedBehind=null;s.held=s.queueTime=s.pilotRemainder=s.pilotAcceleration=0;s.pilot=automatic;s.parked=false;s.destination=dest;s.route.Clear();
        if(park){s.route.AddRange(new[]{XZ(10000,65),XZ(10065,65),XZ(10065,-65),XZ(10000,-65)});return;}
        s.backing=garage&&Mathf.Abs(p.x-20.5f)<1.4f&&p.z>2.2f;
        if(s.backing&&dest==0){s.backing=false;s.parked=true;s.speed=0;return;}
        if(s.backing)s.route.Add(XZ(20.5f,1.25f));
        // Navigation may change while approaching or leaving a bay. Keep
        // the nose clear of the neighbouring saloon until we reach the aisle.
        if(!garage&&s.parking){
            var run=s.bay-s.aisle;
            var axis=run.normalized;
            var offset=p-s.aisle;
            float depth=Vector3.Dot(axis,offset);
            if(depth>.12f&&depth<run.magnitude+1&&Mathf.Abs(Vector3.Dot(Right(axis),offset))<1){
                s.backing=Vector3.Dot(Q(s.yaw)*Vector3.forward,axis)>0;
                s.route.Add(s.aisle);
            }
        }
        if(exit&&dest==0){
            if(p.x< -75)s.route.Add(XZ(-75,-2));
            if(p.x< -22)s.route.Add(XZ(-22,-2));
            ParkHome();return;
        }
        if(exit){
            if(p.x>-22)s.route.Add(XZ(-22,2));
            if(p.x>-72)s.route.Add(XZ(-72,2));
        }
        AddRoadPath(path,dest,0);
        Tell(dest<0?"自动巡游":StopName(dest)+(automatic?"  ·  自动驾驶":"  ·  手动导航"));
    }
    void AddRoadPath(List<Vector3> path,int dest,int skip){
        int start=s.route.Count-skip;
        for(int i=skip;i<path.Count;i++){
            var pt=path[i];var offset=Vector3.zero;
            if(i>0)offset+=lane.GetValueOrDefault((path[i-1],pt));
            if(i+1<path.Count)offset+=lane.GetValueOrDefault((pt,path[i+1]));
            if(i>0&&i+1<path.Count){
                offset*=.5f;
                // Intersect the two outer lane axes on a right turn. Averaging
                // offsets sent the front bumper into the next lane at Wanan.
                if((pt-Interchange).sqrMagnitude<18*18){
                    var f=(pt-path[i-1]).normalized;
                    var r=Right(path[i+1]-pt);
                    float cross=Vector3.Dot(f,r);
                    if(cross<-.65f){
                        var entry=lane[(path[i-1],pt)];
                        var exitLane=lane[(pt,path[i+1])];
                        offset=entry+f*(Vector3.Dot(exitLane-entry,r)/cross);
                    }
                }
            }
            s.route.Add(pt+offset);
        }
        if(dest==0){s.route.Add(XZ(-75,-2));s.route.Add(XZ(-22,-2));ParkHome();}
        else if(dest>0&&path.Count>1)ParkRoadside(path);
        // Round street bends while preserving the exact reversing and parking poses.
        for(int i=start+path.Count-2;i>=Mathf.Max(1,start);i--){
            var p0=s.route[i-1];var c=s.route[i];var p2=s.route[i+1];
            var incoming=c-p0;var outgoing=p2-c;
            float dot=Vector3.Dot(incoming.normalized,outgoing.normalized);
            // Preserve the lane-change and signal approach geometry. Steering
            // still looks ahead along the curve through these junctions.
            bool transfer=ManagedApproach(c);
            if(dot>(transfer?.91f:.989f)||dot<-.78f)continue;
            float trim=Mathf.Min(6.2f,.32f*Mathf.Min(incoming.magnitude,outgoing.magnitude));
            if(trim<(transfer?1.8f:.85f))continue;
            var a=c-incoming.normalized*trim;var b=c+outgoing.normalized*trim;
            s.route.RemoveAt(i);
            // PrepareLeft refits a five-point curve on the divided approach.
            int samples=transfer?4:Mathf.Clamp(Mathf.CeilToInt(Vector3.Angle(incoming,outgoing)/9),4,16);
            for(int k=samples;k>=0;k--){
                float t=(float)k/samples;
                s.route.Insert(i,Vector3.Lerp(Vector3.Lerp(a,c,t),Vector3.Lerp(c,b,t),t));
            }
        }
    }
    void ParkHome(){
        s.route.Add(XZ(16,-1.9f));
        for(int j=1;j<=10;j++){
            float a=j*Mathf.PI/20;
            s.route.Add(XZ(16+4.5f*Mathf.Sin(a),2.6f-4.5f*Mathf.Cos(a)));
        }
        s.route.Add(XZ(20.5f,6.8f));
    }
    static float Axis(KeyCode up,KeyCode down,KeyCode a,KeyCode b)=>(Input.GetKey(up)||Input.GetKey(a)?1:0)-(Input.GetKey(down)||Input.GetKey(b)?1:0);
    float orbit,elevation,zoom=1;bool hideHud;
    // Photo angles in vehicle space. Keep the original route, pilot, time
    // and cabin view intact while the player inspects a stopped vehicle.
    static readonly (string label, float yaw, float pitch, float distance, float lens)[] carAngles={
        ("左前", -46, 6, 9.1f, 20), ("正前", 0, 7, 6.1f, 29),
        ("左侧", -90, 3, 10, 19), ("右侧", 90, 3, 10, 19),
        ("右后", 148, 10, 7.1f, 25), ("左后俯视", -116, 28, 8.1f, 23)
    };
    int photoAngle=-1,photoSky;
    float photoYaw,photoPitch,photoFov;
    bool photoClean;
    bool BeginPhoto(){
        if(s.car!=0||walking||garage||Mathf.Abs(s.speed)>.1f)return false;
        StopContacts();siren.volume=0;
        photoClean=hideHud;photoSky=s.sky;SetPhoto(0);return true;
    }
    void SetPhoto(int i){
        photoAngle=(i+carAngles.Length)%carAngles.Length;
        var shot=carAngles[photoAngle];
        photoYaw=shot.yaw;photoPitch=shot.pitch;photoFov=shot.lens;
    }
    void EndPhoto(){
        photoAngle=-1;hideHud=photoClean;
        if(s.sky!=photoSky){s.sky=photoSky;LightPreset();}
        if(glass)glass.gameObject.SetActive(s.view==0);
    }
    void PhotoInput(){
        if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.O)){EndPhoto();return;}
        if(Input.GetKeyDown(KeyCode.LeftArrow))SetPhoto(photoAngle-1);
        if(Input.GetKeyDown(KeyCode.RightArrow))SetPhoto(photoAngle+1);
        if(Input.GetKeyDown(KeyCode.P))hideHud=!hideHud;
        if(Input.GetMouseButtonDown(2))SetPhoto(photoAngle);
        if(Input.GetKeyDown(KeyCode.K)){s.sky=(s.sky+1)%SkyCount;LightPreset();}
        if(Input.GetMouseButton(1)){
            photoYaw+=Input.GetAxis("Mouse X")*3;
            photoPitch=Mathf.Clamp(photoPitch-Input.GetAxis("Mouse Y")*2.5f,-3,88);
        }
        photoFov=Mathf.Clamp(photoFov-Input.mouseScrollDelta.y*1.4f,7,55);
    }
    void PhotoPose(){
        glass.gameObject.SetActive(true);
        exposure.fixedExposure.value=Daylight;
        engine.volume=0;
        var target=body.TransformPoint(P(0,.858f,0));
        var arm=Q(s.yaw+photoYaw)*Quaternion.Euler(-photoPitch,0,0)*Vector3.forward;
        float range=carAngles[photoAngle].distance;
        // Shorten the arm at concrete walls and street geometry. Widen
        // the lens to retain framing as long as a full view is possible.
        for(float d=1.1f;d<range;d+=.125f){
            var at=target+d*arm;
            if((at.y<2.35f&&solids.Hits(new Hull(at,0,.14f,.14f)))||Physics.CheckSphere(at,.12f)){
                range=Mathf.Max(2.85f,d-.18f);break;
            }
        }
        cam.nearClipPlane=.12f;
        cam.fieldOfView=Mathf.Min(74,2*Mathf.Rad2Deg*Mathf.Atan(Mathf.Tan(photoFov*.5f*Mathf.Deg2Rad)*carAngles[photoAngle].distance/range));
        cam.transform.position=target+arm*range;
        cam.transform.LookAt(target);
    }
    float throttle,turn;bool brake;
    void Update(){
        // Let the same input reach the normal driving and menu handlers below.
        if(openingVisible && Input.anyKeyDown)openingVisible=false;
        if(enduranceActive||tripTesting)return;
        if(progressFile!=null&&Time.realtimeSinceStartup>=saveAt){
            saveAt=Time.realtimeSinceStartup+15;SaveProgress();
        }
        if(StationRiding){
            if(Input.GetKeyDown(KeyCode.Escape)){menu=menu==0?4:0;WalkCursor();}
            if(Input.GetKeyDown(KeyCode.P))hideHud=!hideHud;
            return;
        }
        if(PlayInput())return;
        if(menu==0&&photoAngle<0)StreetLife(Time.deltaTime);
        if(photoAngle>=0){PhotoInput();return;}
        if(menu==OrchardMenu){OrchardKeys();return;}
        if(!walking&&menu==0&&Input.GetKeyDown(KeyCode.O)){
            if(!BeginPhoto())Tell("请将 SUV 停稳在室外空地");
            return;
        }
        if(!InsideMetro&&!train&&!park&&(menu==0||menu==5)&&
           (Input.GetKeyDown(KeyCode.Y)||Input.GetKeyDown(KeyCode.M))){
            if(menu==5)CloseChart();else ShowRoute();
            return;
        }
        if(menu==5&&(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.JoystickButton7))){
            CloseChart();return;
        }
        if(Input.GetKeyDown(KeyCode.H)){
            menu=menu==6?0:6;hideHud=false;
            if(walking)WalkCursor();
            return;
        }
        if(walking&&menu==6){if(Input.GetKeyDown(KeyCode.Escape)){menu=0;WalkCursor();}return;}
        if(menu==0&&!park&&!train&&Input.GetKeyDown(KeyCode.U))ToggleGinkgo();
        if(walking){WalkKeys();return;}
        if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.JoystickButton7))menu=menu==0?3:0;
        if(Input.GetKeyDown(KeyCode.V))menu=menu==1?0:1;
        if(Input.GetKeyDown(KeyCode.M)&&menu==2){ShowRoute();return;}
        if(Input.GetKeyDown(KeyCode.F))Switch((mode+1)%3);
        if(Input.GetKeyDown(KeyCode.G))Quality((quality+1)%4);
        if(menu!=0){Sound();return;}
        if(s.car==0&&(solo.action||Input.GetKeyDown(KeyCode.E))){Leave();return;}
        if(Input.GetKeyDown(KeyCode.K)){s.sky=(s.sky+1)%SkyCount;LightPreset();Tell(SkyName);}
        if(s.car==0)IndicatorKeys();
        if(!train&&Input.GetKeyDown(KeyCode.J)){s.lamps=!s.lamps;Tell(s.lamps?"近光灯常开":"近光灯自动");}
        if(s.car==0&&Input.GetKeyDown(KeyCode.B))s.mirror=!s.mirror;
        if(Input.GetKeyDown(KeyCode.P))hideHud=!hideHud;
        if(Input.GetKeyDown(KeyCode.R))RepairHere();
        if(Input.GetKeyDown(KeyCode.C)||solo.swap)s.view=(s.view+1)%(s.car==0?5:2);
        if(Input.GetKeyDown(KeyCode.Tab)&&!train){
            if(s.pilot)TakeWheel();
            else ResumeGuidance();
        }

        throttle=Axis(KeyCode.W,KeyCode.S,KeyCode.UpArrow,KeyCode.DownArrow);
        turn=Axis(KeyCode.D,KeyCode.A,KeyCode.RightArrow,KeyCode.LeftArrow);
        brake=Input.GetKey(KeyCode.Space)||solo.brake;
        if(turn==0)turn=solo.move.x;
        if(throttle==0)throttle=solo.gas;
        if(s.pilot&&(brake||throttle!=0||turn!=0||Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.A)
                ||Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.D)))TakeWheel();
        if((throttle!=0||turn!=0)&&!s.pilot)s.parked=false;


        UpdateExtras();
    }
    void FixedUpdate(){
        if(!enduranceActive&&!parkTrace){Simulate();return;}
        double before=Time.realtimeSinceStartupAsDouble;
        if(traceSteps++==0)traceFirst=before;
        Simulate();
        tracePhysics+=Time.realtimeSinceStartupAsDouble-before;
    }
    void Simulate(){
        if(lobby)return;
        if(InLocal){LocalPhysics(Time.fixedDeltaTime);return;}
        if(flying){s.clock+=Time.fixedDeltaTime;Traffic(Time.fixedDeltaTime);UpdateSignal();return;}
        if(photoAngle>=0)return;
        if(menu!=0){Sound();return;}
        var dt=Time.fixedDeltaTime;s.clock+=dt;
        s.gate=Mathf.MoveTowards(s.gate,(Mathf.Abs(s.p.x+73)<13&&Mathf.Abs(s.p.z)<7||walking&&Mathf.Abs(foot.x+73)<8&&Mathf.Abs(foot.z)<7)?90:0,105*dt);
        gate.localRotation=Quaternion.Euler(s.gate,0,0);
        if(walking){s.turns.Advance(dt,0,0);IndicatorLights();WalkTick(dt);Traffic(dt);UpdateSignal();return;}
        float previousYaw=s.yaw;
        if(waitingForScene){
            if(!park)Traffic(dt);
            UpdateSignal();
            waitingForScene=openingVisible;
            return;
        }
        if(train)TickRail(dt);
        else {Drive(dt);ManualGuide(dt);}
        if(s.car==0){
            s.turns.Advance(dt,s.steer,Mathf.DeltaAngle(previousYaw,s.yaw));
            s.chassis.Road(s,dt);
        }
        TickExtras(dt);
        if(s.car!=0)Sync();
        else cabinDirty=true;
        UpdateSignal();
    }
    void Drive(float dt){
        float max=garage?6:mode!=0?12:s.car==0?Chassis.TopSpeed:s.car<9?9:29;
        float initial=s.speed,oldYaw=s.yaw;bool reached=false;
        Vector3 pos=Flat(s.p);
        if(TickWreck(dt)||RecoveryStep(dt))return;
        if(s.pilot){
            RefreshRoad();
            if(!garage&&!park)max=Mathf.Min(max,speedLimit/3.6f);
            if(s.parked){s.speed=0;if(s.car==0)s.chassis.Pilot(s,dt,0);return;}
            if(s.route.Count==0){
                if(s.destination<0){if(park)Navigate(-1);else StopCruise();}
                else{s.parked=true;s.speed=0;Tell("已停入车位");}return;
            }
            if(s.destination<0&&!park)ContinueCruise();
            if(s.clock>=s.passTimer){s.passTimer=s.clock+.45f;PlanPass(pos,currentRoad);}
            if(s.held>0)RecoverPilot(pos);
            PilotStep(ref pos,dt,initial,max,out reached);
        }else if(s.car==0){
            float grade=garage&&pos.x< -22&&pos.x> -62?-.976f*Mathf.Sin(s.yaw*Mathf.Deg2Rad):0;
            s.chassis.Manual(s,dt,throttle,turn,brake,grade,max,Wet?.66f:1);
            pos+=Q(s.yaw)*P(s.chassis.sideSpeed,0,(initial+s.speed)*.5f)*dt;
        }else{
            s.steer=Mathf.MoveTowards(s.steer,turn,dt*2.6f);
            float accel=brake?10:throttle*s.speed<0?8:s.car==0?5:3;
            s.speed=Mathf.MoveTowards(s.speed,brake?0:throttle>0?max:throttle<0?-5:0,dt*(throttle==0&&!brake?1.15f:accel));
            s.yaw+=Mathf.Rad2Deg*s.speed*dt/2.779f*Mathf.Tan(s.steer*.59f/(1+Mathf.Abs(s.speed)*.085f));
            s.chassis.sideSpeed=Mathf.MoveTowards(s.chassis.sideSpeed,0,dt*7);
            pos+=Q(s.yaw)*P(s.chassis.sideSpeed,0,s.speed)*dt;
        }
        bool below=!park&&Lower(s.p,pos,garage);
        pos.y=FloorY(pos,below);
        float safe=0;Vector3 normal=default;Agent other=null;
        if(park&&(Mathf.Abs(pos.x-10000)>127||Mathf.Abs(pos.z)>127)||!park&&(pos.x< -5600||pos.x>2350||pos.z>13000||pos.z< -11550)||
            Blocked(pos,s.yaw,oldYaw,below,out safe,out normal,out other)){
            s.guidance.contactUntil=s.clock+3.2f;
            if(s.pilot){
                if(s.held==0||(s.p-s.contactStart).sqrMagnitude>.25f){
                    s.contactStart=s.p;s.held=0;
                }
                s.held+=dt;
                s.pilotRemainder=0;
                if(s.held>=3&&s.held<3+dt)Debug.Log($"Contact {s.p} yaw {s.yaw} to {s.route[0]} solid {solids.Hits(CarAt(pos,s.yaw))} occupied {s.parking&&s.occupied.Hits(CarAt(pos,s.yaw))}");
            }
            if(safe>0&&below==garage){
                s.p=Vector3.Lerp(s.p,pos,safe);s.yaw=Mathf.LerpAngle(oldYaw,s.yaw,safe);
            }else s.yaw=oldYaw;
            if(normal.sqrMagnitude>.5f&&below==garage){
                s.pilotAcceleration=0;
                ResolveImpact(normal,other,(1-safe)*dt);
                s.spin=Mathf.Repeat(s.spin+s.speed*dt*Mathf.Rad2Deg/Chassis.Radius,360);
            }else{
                s.speed=s.chassis.sideSpeed=s.chassis.yawRate=s.pilotAcceleration=0;
            }
            return;
        }
        // A sub-millimetre creep step can round to the previous position
        // kilometres away from the origin. Only release after actually clearing.
        if(s.held>0){
            if(!s.pilot||(pos-s.contactStart).sqrMagnitude>.25f||ApproachSpeed(pos,Q(s.yaw)*Vector3.forward,14)<.5f)s.held=0;
            else s.held+=dt;
        }
        if(reached){
            if(s.passNodes>0){
                s.passNodes--;
                if(s.passNodes==7&&s.turns.direction==-s.guidance.passSign)s.turns.Toggle(-s.guidance.passSign);
                if(s.passNodes==6&&s.turns.direction==0)s.turns.Toggle(s.guidance.passSign);
                if(s.passNodes==0&&Mathf.Abs(s.turns.direction)==1)s.turns.Toggle(s.turns.direction);
            }
            s.guidance.anchor=s.route[0];s.route.RemoveAt(0);s.backing=false;
        }
        s.p=pos;s.basement=below;s.spin=Mathf.Repeat(s.spin+s.speed*dt*Mathf.Rad2Deg/Chassis.Radius,360);
    }
    bool cabinDirty;
    void Sync(){
        cabinDirty=false;
        if(!train)AimBeams(lamps,garage||s.lamps||s.sky!=0,garage);
        float pitch=garage?Mathf.Clamp((s.p.x+62)/3,0,1)*Mathf.Clamp((-22-s.p.x)/3,0,1)*5.71f*Mathf.Sin(s.yaw*Mathf.Deg2Rad):0;
        var level=Quaternion.Euler(pitch,s.yaw,0);
        var c=s.chassis;
        bool tipped=s.damage.rolling||s.damage.overturned;
        if(tipped)level*=Quaternion.AngleAxis(s.damage.roll,Vector3.forward);
        var basePoint=s.p+Vector3.up*(tipped?s.damage.Height(.82f,.96f):0);
        body.SetPositionAndRotation(basePoint+Vector3.up*(tipped?0:c.heave),tipped?level:level*Quaternion.Euler(c.pitch+c.roadPitch,0,c.roll+c.roadBank));
        if(wheels!=null){
            for(int i=0;i<wheels.Length;i++){
                float toe=wheels[i].name.StartsWith("WheelF")?s.chassis.Knuckle(wheelCentres[i].x):0;
                var center=basePoint+level*wheelCentres[i];
                var hub=center+Vector3.up*Chassis.Contact(center);
                var knuckle=level*Q(toe);
                wheels[i].SetPositionAndRotation(hub,knuckle*Quaternion.Euler(s.spin,0,0)*rest[i]);
                calipers[i].SetPositionAndRotation(hub,knuckle*rest[i]);
            }
            UpdateInterior();
        }
    }
    void LateUpdate(){
        if(lobby)return;
        UpdateSea();
        if(InLocal){LocalViews();RingLight(players[0].At);return;}
        if(flying){DroneView();RingLight(cam.transform.position);return;}
        if(enduranceActive)traceLate=Time.realtimeSinceStartupAsDouble;
        if(cabinDirty)Sync();
        CameraPose();UpdateGrocer();LobbyLighting();TwinLights(cam.transform.position);RingLight(cam.transform.position);WaterfrontView();RearCamera();DrawTrees();DrawVehicleShadows();
        if(menu==0&&palette.TryGetValue("427981",out var lake))
            lake.SetTextureOffset("_BaseColorMap",new Vector2(.021f,.007f)*s.clock);
    }
    void CameraPose(){
        if(inspecting)return;
        if(menu!=0){Sound();return;}
        if(walking){WalkCamera();Sound();return;}
        if(photoAngle>=0){PhotoPose();return;}
        if(!park)Stream(s.p);
        if(s.car==0&&glass)glass.gameObject.SetActive(s.view==0);
        Sound();
        RefreshRoad();
        bool inside=garage&&s.p.x> -27;
        if(exposure!=null)exposure.fixedExposure.value=Mathf.Lerp(Daylight,10.79f,Mathf.InverseLerp(-33,-19,s.p.x)*(garage?1:0));
        Vector3 eye,target;float fov=58;
        if(s.car==0&&s.view>0){
            eye=s.view==1?P(-.39f,1.335f,mode==0?.226f:.281f):s.view==2?P(.035f,1.305f,-.613f):s.view==3?(mode==0?P(.139f,1.31f,-.38f):P(-.17f,1.365f,.895f)):P(-.17f,1.365f,.895f);
            target=s.view==1?P(-.31f,-.32f,4):s.view==2?P(-.13f,1.14f,1):s.view==3?(mode==0?P(.39f,1.217f,-.884f):P(.39f,1.286f,.12f)):P(-.39f,1.286f,.12f);
            fov=s.view<=2?78:64;
        }else if(s.view==1){eye=P(0,2.75f,train?10:3);target=eye+P(0,-1,9);}
        else{
            eye=inside?P(.26f,2.23f,-6.45f):train?P(-9,6.7f,-15):s.car!=0?P(-5.6f,5.12f,-8.48f):P(0,3.02f,-6.75f);
            target=P(0,train?1.5f:s.car!=0?1.25f:.89f,1);fov=inside?54:56;
        }
        if(s.view==0&&!train&&(Input.GetMouseButton(1)||solo.look.sqrMagnitude>.001f)){
            orbit+=Input.GetAxis("Mouse X")*3+solo.look.x*125*Time.deltaTime;
            elevation=Mathf.Clamp(elevation+Input.GetAxis("Mouse Y")*2.5f+solo.look.y*75*Time.deltaTime,-10,inside?0:42);
            zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.037f,.71f,1.55f);
            var pivot=P(0,target.y,0);
            eye=pivot+Quaternion.Euler(elevation,orbit,0)*(eye-pivot)*zoom;
            target=pivot;
        }else {orbit=elevation=0;zoom=1;}
        cam.nearClipPlane=s.view==0?.25f:.035f;cam.fieldOfView=fov;cam.transform.position=body.TransformPoint(eye);cam.transform.LookAt(body.TransformPoint(target));
    }
}
