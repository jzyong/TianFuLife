using UnityEngine;
using System.Collections;
using System.Linq;

public partial class Chengdu {
    IEnumerator PeakRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        tripTesting=inspecting=hideHud=true;Time.timeScale=0;
        Random.InitState(2285); StartAt(10);Quality(2);
        foreach(var a in job.agents)a.t.position=a.cachedPosition=P(0,-90,0);
        s.sky=0;Sync();
        for(int i=0;i<55;i++)Stream(XZ(-1770,7105),true);
        void TimeOfDay(int t){s.sky=t;LightPreset();exposure.fixedExposure.value=Daylight;}
        TimeOfDay(0);
        IEnumerator Shot(string id,Vector3 p,Vector3 t,float lens=51){
            cam.transform.position=p;cam.transform.LookAt(t);cam.fieldOfView=lens;
            yield return Capture(dir,id);
        }
        yield return Shot("avenue",P(-1762,1.62f,7102),P(-1789,14,7170),64);
        yield return Shot("crest",P(-1587,30,7256),P(-1830,67,7110),43);
        yield return Shot("lobby",P(-1780,1.72f,7110),P(-1800,4,7107),60);
        yield return Shot("verge",P(-1776,1.65f,7102),P(-1780,2,7128),58);
        yield return Shot("park",P(-1756,2,7108),P(-1713,4,7161),64);
        yield return Shot("court",P(-1696,119,7169),P(-1773,0,7121),55);
        yield return Shot("walk",P(-1756,1.63f,7102),P(-1759,5,7142),60);
        yield return Shot("river",P(-1540,17,7256),P(-1830,62,7110),40);
        yield return RiverFrames();
        TimeOfDay(1);
        yield return Shot("terrace",P(-1777,56,7053),P(-1814,68,7160),61);
        yield return Shot("gold",P(-1584,12,7295),P(-1804,30,7158),62);
        TimeOfDay(3);
        yield return Shot("blue",P(-1540,17,7256),P(-1830,62,7110),40);
        yield return Shot("room",P(-1777,56,7053),P(-1814,68,7160),61);
        yield return Shot("lamps",P(-1762,1.62f,7102),P(-1789,14,7170),64);
        TimeOfDay(0);
        float clearance=10,high=0;
        foreach(var pair in centurySeam){
            clearance=Mathf.Min(clearance,pair.east.x-pair.west.x);high=Mathf.Max(high,pair.east.x-pair.west.x);
        }
        Debug.Log($"PEAK centre {centurySeam.Count} gap {clearance:F3} max {high:F3}");
        yield return Shot("median",P(-1769,46,7021),P(-1760,0,7063),53);
        yield return Shot("track",P(-1731,2,7201),P(-1741,1.2f,7234),55);
        yield return Shot("gate",P(-1778,1.72f,7215),entryStone+Vector3.up*1.36f,39);
        TimeOfDay(3);
        var nightDeck=creekBridges[0];
        yield return Shot("dusk",nightDeck[1].At(.12f,1.55f),nightDeck[^2].At(0,1.67f),57);
        TimeOfDay(0);
        Leave();
        int rail=0,slips=0,stands=0,edge=0,miss=0,overlap=0;
        foreach(var line in creekBridges)foreach(var node in line){
            foreach(int k in new[]{-1,1}){
                rail++;
                if(DeckHeight(node.At(k*1.88f,0),node.p.y,out _))slips++;
                if(DeckHeight(node.At(k*.97f,0),node.p.y,out float y)&&Mathf.Abs(y-node.p.y)<.14f)stands++;
            }
        }
        foreach(var row in Rows("Skyline").Where(r=>r[0]=="Peak")){
            var ring=row[3].Split(';').Select(Point).ToArray();
            for(int j=0;j<ring.Length;j++){
                var l=ring[j];var r=ring[(j+1)%ring.Length];
                int samples=Mathf.CeilToInt((l-r).magnitude*2);
                for(int k=0;k<samples;k++){
                    var pos=Vector3.Lerp(l,r,(float)k/samples);
                    edge++;
                    if(!StreetHit(Foot(pos),null,true)||!StreetHit(CarAt(pos,0)))miss++;
                    if(roadSurface.Hits(Foot(pos)))overlap++;
                }
            }
        }
        Debug.Log($"PEAK deck {rail} stands {stands} slips {slips} towers {residenceCenters.Count} edge {edge} miss {miss} road {overlap}");
        var origin=foot;
        Debug.Log($"PEAK bay {CreekBay()} id {s.destination} pos {s.p} gap {Flat(s.p-Places[10]).magnitude}");
        if(!CreekBay()){Application.Quit();yield break;}
        CycleGarden();
        float peak=0,metres=0;
        bool ok=walking;
        void Go(Vector3 p){
            if(!ok)return;
            for(int k=0;k<2000&&Flat(foot-p).sqrMagnitude>.009f;k++){
                inputStep=Flat(p-foot).normalized*3.02f;var prev=foot;WalkTick(.02f);s.clock+=.02f;
                metres+=Flat(foot-prev).magnitude;
                peak=Mathf.Max(peak,(foot-partner).magnitude);
            }
            if(Flat(foot-p).magnitude>.17f){Debug.Log($"PEAK halt {foot} target {p}");ok=false;}
        }
        var rows=streets.Where(r=>r.century).ToArray();
        foreach(int dirSign in new[]{1,-1}){
            int n=0,gap=0,hit=0,wet=0;
            float run=0;
            var chain=rows.Where(r=>dirSign*r.Dir.z>0).OrderBy(r=>r.a.z*dirSign).ToArray();
            foreach(var r in chain){
                float length=(r.b-r.a).magnitude;run+=length;
                for(float t=0;t<length;t+=.25f){
                    var p=r.a+r.Dir*t+Right(r.Dir)*(r.w*.5f+1.17f);
                    if(p.z<6820||p.z>7350)continue;
                    n++;
                    if(WalkingHeight(p,false)<.12f){
                        if(gap++<4)Debug.Log($"PEAK gap {p}");
                    }
                    if(!CanStand(p,false)){
                        if(hit++<4)Debug.Log($"PEAK block {p}");
                    }
                    if(WaterAt(p))wet++;
                }
            }
            Debug.Log($"PEAK lane {dirSign} count {chain.Length} length {run:F1} points {n} gap {gap} hit {hit} wet {wet}");
        }
        foreach(var c in creekBridges){
            var mid=c[c.Length/2];
            yield return Shot(c==creekBridges[0]?"bend":"creek",mid.At(15,4),mid.p,57);
        }
        float Follow(){
            for(int k=0;k<480;k++){
                var left=CreekDistance(out var v,out _);
                if(left<.42f||!ok)return left;
                Go(foot+v);
            }
            return -1;
        }
        float outLeft=Follow();
        Debug.Log($"PEAK north {ok} {foot} remaining {outLeft:F2}");
        inputStep=footVelocity=Vector3.zero;
        if(ok){
            for(int k=0;k<64;k++)WalkTick(.02f);
            lookYaw=Yaw(parkLink[7][1]-foot)-18;lookPitch=5;cameraArm=-1;WalkCamera();
            inspecting=hideHud=false;
            yield return Capture(dir,"arrival");
            ShowRoute();FocusMap(XZ(-1710,7222),3.85f);yield return Capture(dir,"chart");CloseChart();
            inspecting=hideHud=true;
        }
        var way=rows.Where(r=>r.Dir.z>0).OrderByDescending(r=>r.a.z)
            .SelectMany(r=>Enumerable.Range(0,Mathf.CeilToInt((r.b-r.a).magnitude))
            .Select(k=>r.a+r.Dir*k+Right(r.Dir)*(r.w*.5f+1.17f)).Reverse())
            .Where(p=>p.z<=7215&&p.z>=6850).ToArray();
        foreach(var p in way)Go(p);
        if(ok){Dress(!walkKid);CycleGarden();}
        foreach(var p in way.Reverse())Go(p);
        float homeLeft=Follow();
        Debug.Log($"PEAK south {ok} {foot} remaining {homeLeft:F2}");
        CycleGarden();ok&=outLeft>=0&&outLeft<.42f&&homeLeft>=0&&homeLeft<.42f&&gardenGuide==0;
        CycleGarden();ToggleReturn();
        Debug.Log($"PEAK alternate {Returning&&gardenGuide==0}");
        Go(origin);inputStep=footVelocity=Vector3.zero;
        if(ok)Board();
        Debug.Log($"PEAK walk {ok} boarded {!walking} peak {peak:F2} metres {metres:F1}");
        Debug.Log("PEAK COMPLETE");Application.Quit();
    }
}
