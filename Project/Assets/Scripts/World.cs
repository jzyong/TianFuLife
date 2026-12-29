using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public partial class Chengdu {
    class Street {
        public Vector3 a,b;
        // The 1.6 m longitudinal margin guards the ends of straight road
        // hulls. Curved pavement panels use the actual mitre at joins.
        public Hull Surface=>new Hull((a+b)*.5f+Right(Dir)*Shift,Yaw(Dir),Mathf.Max(2.52f,w*.5f),Vector3.Distance(a,b)*.5f+1.6f);
        public float w;
        public bool one,posted,century;
        public int limit,count;
        public float pitch=>w/count;
        public float cutIn,cutOut,seamIn,seamOut;
        public float dashOrigin=float.NaN;
        public float outer=>Shift+w*.5f-pitch*.5f;
        public bool SixLane=>one&&(name=="锦翰路"||name=="定安路"&&Mathf.Abs((a.x+b.x)*.5f-300)<810);
        // OSM stores separate carriageways. Move the reconstructed outer curb
        // away from the centre when the measured centreline spacing is narrow.
        public float Shift=>SixLane&&name=="定安路"?.66f:0;
        public string name;
        public Vector3 Dir => (b-a).normalized;
    }
    class Tile {
        public List<Street> roads=new List<Street>();
        public readonly List<(bool edge,Vector3[] v)> walkways=new();
        public List<string[]> blocks=new List<string[]>();
        public GameObject obj;
        public List<Matrix4x4> trees;
        public Bounds canopy;
    }
    const int Cell=400;
    readonly Dictionary<Vector2Int,Tile> tiles=new Dictionary<Vector2Int,Tile>();
    readonly Dictionary<Vector3,List<Vector3>> links=new Dictionary<Vector3,List<Vector3>>();
    readonly List<Street> streets=new List<Street>();
    static Vector2Int Index(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/Cell),Mathf.FloorToInt(p.z/Cell));
    Tile GetTile(Vector3 p){
        var id=Index(p); if(!tiles.TryGetValue(id,out var t))tiles[id]=t=new Tile();return t;
    }
    static IEnumerable<string[]> Rows(string file)=>Resources.Load<TextAsset>(file).text.Split('\n').Where(x=>x.Length>2).Select(x=>x.Trim().Split('|'));
    void Link(Vector3 a,Vector3 b){
        if(!links.TryGetValue(a,out var l))links[a]=l=new List<Vector3>();
        l.Add(b);
    }
    Transform city,gate;
    void ReadCity(){
        city=Root("天府 · 高新");
        var rules=Rows("RoadRules").ToDictionary(r=>r[0]);
        foreach(var r in Rows("Roads")){
            var s=new Street{a=Point(r[0]),b=Point(r[1]),w=Parse(r[2]),one=r[3]=="1",name=r[4],century=r[5] is "197986245" or "458903200"};
            if(s.SixLane&&s.name=="定安路")s.w=9.75f;
            var rule=rules[r[5]];
            s.limit=int.Parse(rule[1]);s.posted=rule[2]=="1";
            int lanes=int.Parse(rule[3]);
            // Only paint lanes that fit the physical carriageway we built.
            s.count=s.SixLane?3:s.one?Mathf.Clamp(lanes>0?lanes:Mathf.RoundToInt(s.w/3.56f),1,Mathf.FloorToInt(s.w/2.88f)):
                2*Mathf.Clamp(lanes>0?lanes/2:Mathf.RoundToInt(s.w/7.4f),1,Mathf.FloorToInt(s.w/5.8f));
            IndexStreet(s);RegisterArm(s.a,s);RegisterArm(s.b,s);
            var offset=Right(s.Dir)*s.outer;
            Link(s.a,s.b);trafficLane[(s.a,s.b)]=lane[(s.a,s.b)]=offset;
            if(!s.one){
                Link(s.b,s.a);trafficLane[(s.b,s.a)]=lane[(s.b,s.a)]=-offset;
            }
            GetTile((s.a+s.b)*.5f).roads.Add(s);streets.Add(s);
            roadSurface.Add(s.Surface);
        }
        foreach(var edge in streets){
            edge.seamIn=Seam(edge,edge.a);edge.seamOut=Seam(edge,edge.b);
            edge.cutIn=ClearEnd(edge,edge.a);edge.cutOut=ClearEnd(edge,edge.b);
        }
        ReadSignals();
        school=Rows("Campus").ToArray();
        schoolLot=SchoolFence();
        LinkPaint();CenturyMarkings();MapMouths();MapVerges();ReadWanan();PrepareAvenue();
        foreach(var road in streets)if(Landscaped(road))Boulevard(null,road,Vector3.Distance(road.a,road.b));
        hexu=Rows("Hexu").ToArray();
        ReadBookWalk();
        var flooded=new HashSet<string>();ReadRiver(flooded);CenturyConnection(null);ReadIsland();
        foreach(var row in Rows("Lakeside")){
            if(row[0]=="X"){flooded.Add(row[1]);continue;}
            var c=(Point(row[1])+Point(row[2]))*.5f;
            if(row[0]=="L"){RiverTriangle(Point(row[1]),Point(row[2]),Point(row[3]));c=(2*c+Point(row[3]))/3;}
            GetTile(c).blocks.Add(row);
        }
        GlobalCentre();
        var replacements=new HashSet<string>();ReadFubin(replacements);
        foreach(var row in Rows("Skyline")){
            replacements.Add(row[1]);
            var start=Point(row[3].Split(';')[0]);
            GetTile(start).blocks.Add(row);
        }
        foreach(var path in Rows("WanWalks")){
            var v=path[1].Split(';').Select(Point).ToArray();
            GetTile(v[0]).walkways.Add((path[0]=="Edge",v));
        }
        var housingLots=new HashSet<string>();
        foreach(var row in Rows("WanHomes")){
            housingLots.Add(row[7]);
            GetTile(Point(row[1])).blocks.Add(row);
        }
        foreach(var r in Rows("Urban")){
            if(r[0]=="I"&&housingLots.Contains(r[7]))continue;
            // The new surveyed river frontage supersedes the approximate infill.
            // Remove inferred infill at the forecourt and three gaps between
            // the radial offices. These rows aren't traced building footprints.
            if(r[0]=="I"&&r[1] is "-3360.66,10070.21" or "-3184.65,10171.28" or "-3077.58,9945.61" or "-3081.40,10116.57")continue;
            if(r[0]=="I"&&r[7]=="845754908")continue;
            // Land-use fill formerly placed 100 generic towers on the plaza.
            if(r[0]=="I"&&r[7]=="1126486146")continue;
            if(r[0]=="I"&&(flooded.Contains(r[1])||r[7]=="1256790330"))continue;
            if(r[0]=="I"&&r[7]==school[0][0])continue;
            if(r[0]=="W")RiverTriangle(Point(r[1]),Point(r[2]),Point(r[3]));
            GetTile(Point(r[1])).blocks.Add(r);
        }
        Debug.Log("AUDIT lanes "+streets.Count(s=>s.SixLane&&s.name=="定安路")+" "+streets.Count(s=>s.SixLane&&s.name=="锦翰路"));
        var footprints=Rows("Footprints").ToDictionary(row=>int.Parse(row[0]));
        int ordinal=0;
        foreach(var r in Rows("Districts")){
            var row=footprints.TryGetValue(ordinal++,out var shape)?new[]{r[0],r[1],r[2],r[3],shape[1],shape[2]}:r;
            if(r[0]=="B"){
                var key=r[3].Split(';')[0];
                if(replacements.Contains(key))continue;
                var first=Point(key);
                // These two small mapped attachments share boundary nodes with
                // the mall. Generic tower extrusion here would cover its doors.
                // Replace the three curved park shells only, keeping other mapped buildings.
                if((first-XZ(-1364.19f,7134.48f)).sqrMagnitude<.04f){
                    middleArc=row[3].Split(';').Select(Point).ToArray();continue;
                }
                if((first-XZ(-1319.90f,7033.24f)).sqrMagnitude<.04f){
                    southArc=row[3].Split(';').Select(Point).ToArray();continue;
                }
                if((first-XZ(-1374.48f,7142.89f)).sqrMagnitude<.04f)continue;
                if((first-XZ(-3218.91f,8586.76f)).sqrMagnitude<.04f||
                   (first-XZ(-3397.46f,8251.26f)).sqrMagnitude<.04f||InsideCentre(first)||(r[1]=="锦城广场"&&(first-centreOrigin).sqrMagnitude<550*550))continue;
            }
            if(r[0]!="W")GetTile(Point(r[3].Split(';')[0])).blocks.Add(row);
        }
        Debug.Log("Mapped shells "+footprints.Count);
        // Keep a compact collision layer independent of rendering range and tile eviction.
        foreach(var pair in tiles)foreach(var step in BuildTile(pair.Key,pair.Value,true)){}
        var g=new Batch();
        void Ground(float l,float r,float b,float t)=>BaySurface(g,"728459",XZ(l,b),XZ(l,t),XZ(r,t),XZ(r,b));
        Ground(-32000,-720,-30000,30000);Ground(720,32000,-30000,30000);
        Ground(-720,720,-30000,-720);Ground(-720,720,720,30000);
        // Tessellate only the local lawns to break up repeated top-down texture
        // patterns. The central gap must stay open down to the B1 ramp.
        void Lawn(float left,float right,float low,float high){
            for(float x=left;x<right;x+=12)
            for(float z=low;z<high;z+=12)
                Ground(x,Mathf.Min(x+12,right),z,Mathf.Min(z+12,high));
        }
        Lawn(-720,720,5,720);Lawn(-720,720,-720,-5);
        Lawn(-720,-62,-5,5);Lawn(-22,720,-5,5);
        g.Bake(this,"Ground",city).GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        BuildBasin();Garage();
        Debug.Log("Road graph "+streets.Count+" links in "+tiles.Count+" tiles");
    }
    readonly HashSet<Vector2Int> resident=new HashSet<Vector2Int>();
    readonly Batch tileBuilder=new Batch();
    readonly List<Vector2Int> retired=new List<Vector2Int>();
    Vector2Int? filledCell;
    // Only one iterator owns tileBuilder. Distant cells yield between roads and
    // buildings. Publish a complete mesh and tree list together, never half a tile.
    IEnumerator<int> pendingTile;
    Vector2Int pendingId;
    double streamPeak,streamTotal;
    int streamSlices,streamLoads,streamDrops;
    readonly List<MeshFilter> evictedMeshes=new();
    bool NearSeats(Vector2Int id,int distance){
        foreach(var c in centres)if(Mathf.Max(Mathf.Abs(id.x-c.x),Mathf.Abs(id.y-c.y))<=distance)return true;
        return false;
    }
    void StreamGroup(){
        double until=Time.realtimeSinceStartupAsDouble+.002;
        int radius=quality==0?1:quality==1?2:3;
        if(pendingTile!=null){
            if(NearSeats(pendingId,radius)){PumpTile(until);return;}
            pendingTile.Dispose();pendingTile=null;
        }
        // Share the mesh builder and prioritize every player's current tile.
        for(int r=0;r<=radius;r++)foreach(var centre in centres)
        for(int x=-r;x<=r;x++)for(int z=-r;z<=r;z++){
            if(Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))!=r)continue;
            var key=centre+new Vector2Int(x,z);
            if(!tiles.TryGetValue(key,out var tile)||tile.obj)continue;
            pendingId=key;pendingTile=BuildTile(key,tile).GetEnumerator();
            PumpTile(r==0?double.PositiveInfinity:until);
            if(pendingTile!=null||Time.realtimeSinceStartupAsDouble>=until)return;
        }
        retired.Clear();
        foreach(var id in resident)if(!NearSeats(id,radius+1))retired.Add(id);
        foreach(var id in retired){DropTile(id);if(Time.realtimeSinceStartupAsDouble>=until)break;}
    }
    void DropTile(Vector2Int id){
        var tile=tiles[id];
        UnloadLenses(id);
        ReleaseCell(tile.obj);
        tile.obj=null;tile.trees=null;resident.Remove(id);
    }
    void ReleaseCell(GameObject root){
        root.GetComponentsInChildren(true,evictedMeshes);
        foreach(var filter in evictedMeshes)Destroy(filter.sharedMesh);
        evictedMeshes.Clear();Destroy(root);
    }
    void Stream(Vector3 pos,bool immediate=false){
        if(!immediate&&filledCell==Index(pos))return;
        double before=Time.realtimeSinceStartupAsDouble;
        StreamStep(pos,immediate,before+.00135);
        if(enduranceActive){
            double elapsed=1000*(Time.realtimeSinceStartupAsDouble-before);
            streamTotal+=elapsed;streamPeak=Math.Max(streamPeak,elapsed);streamSlices++;
        }
    }
    void StreamStep(Vector3 pos,bool immediate,double deadline){
        var c=Index(pos);int n=0;
        if(pendingTile!=null){
            if(immediate||Mathf.Max(Mathf.Abs(c.x-pendingId.x),Mathf.Abs(c.y-pendingId.y))>3){
                pendingTile.Dispose();pendingTile=null;
            }else{
                PumpTile(deadline);return;
            }
        }
        filledCell=null;
        for(int radius=0;radius<=3;radius++)
        for(int x=-radius;x<=radius;x++)for(int z=-radius;z<=radius;z++){
            if(Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))!=radius)continue;
            var id=c+new Vector2Int(x,z);
            if(!tiles.TryGetValue(id,out var tile)||tile.obj)continue;
            if(n++>=1&&(!immediate||radius>1))return;
            pendingId=id;pendingTile=BuildTile(id,tile).GetEnumerator();
            PumpTile(immediate||radius==0?double.PositiveInfinity:deadline);
            if(!immediate)return;
        }
        retired.Clear();
        foreach(var k in resident)if(Mathf.Max(Mathf.Abs(k.x-c.x),Mathf.Abs(k.y-c.y))>4)retired.Add(k);
        foreach(var id in retired){
            DropTile(id);
            if(enduranceActive)streamDrops++;
            if(!immediate&&Time.realtimeSinceStartupAsDouble>=deadline)return;
        }
        filledCell=c;
    }
    void PumpTile(double deadline){
        while(pendingTile.MoveNext())if(Time.realtimeSinceStartupAsDouble>=deadline)return;
        pendingTile.Dispose();pendingTile=null;resident.Add(pendingId);
        if(enduranceActive)streamLoads++;
    }
    IEnumerable<int> BuildTile(Vector2Int id,Tile tile,bool layout=false){
        var b=tileBuilder;b.Rewind();
        if(id==Index(RingCentre))foreach(int step in RingStructure(layout?null:b))yield return step;
        if(!layout&&id==Index(XZ(-1592,7384))){
            foreach(int step in Wuchazi(b,upperBridge,false))yield return step;
            foreach(int step in Wuchazi(b,lowerBridge,true))yield return step;
        }
        if(!layout&&id==Index(parkLink[3][0]))CenturyConnection(b);
        if(id==Index(reedOrigin))StrandWalk(layout?null:b);
        if(id==Index(islandTile))foreach(int step in Furong(layout?null:b))yield return step;
        if(id==Index(XZ(148.57f,451.16f)))HexuBlock(layout?null:b);
        if(id==Index(XZ(-300,70)))SchoolBlock(layout?null:b);
        if(id==Index(twinAxis)){
            JiaoziCourt(layout?null:b);
            GinkgoLanding(layout?null:b);
        }
        if(id==Index(boxOrigin))foreach(int tick in StreetReading(layout?null:b))yield return tick;
        int steps=0;
        foreach(var s in tile.roads){
            if(!layout&&steps++%4==0)yield return 0;
            Vector3 f=s.Dir,d=Right(f),a=s.a,z=s.b;float length=(a-z).magnitude;
            a+=d*s.Shift;z+=d*s.Shift;
            if(!layout){
                RoadDeck(b,s,a,z,0,.022f,.55f,"414650");
                Corners(b,s,s.a);Corners(b,s,s.b);
                if(Landscaped(s))Boulevard(b,s,length);
                else if(a.sqrMagnitude<450*450&&length>31)Sidewalks(b,s,length);
                RoadDeck(b,s,a,z,1.25f,.01f,.7f,"707579");
            }
            if(!layout)MarkRoad(b,s,a,length);
            if(Avenue(s))AvenueSection(layout?null:b,s,length);
            if(!layout)DirectionBoard(b,s,length);
            if(LexueMouth(s))LexueCorner(layout?null:b,s);
            for(int side=-1;side<=1;side+=2){
                if((s.SixLane||Avenue(s)||s.century||s.name=="交子大道")&&side<0)continue;
                bool ginkgoRow=s.name=="交子大道"&&side>0;
                for(float j=10;j<length-3;j+=ginkgoRow?8:16){
                    if(LexueMouth(s)&&Mathf.Abs(length-j-11)<4.3f)continue;
                    Vector3 p=a+f*j+d*side*(s.w*.5f+2.3f);
                    if(WestCrossing(p)||RingClearance(p)||JiaoziStreet(s)&&InFinanceCrossing(p))continue;
                    if((p-Interchange).sqrMagnitude<31*31||(p-Junction).sqrMagnitude<23*23||(p-GateNode).sqrMagnitude<8*8)continue;
                    if(roadSurface.Hits(new Hull(p,0,.35f,.35f)))continue;
                    if(WaterAt(p)){if(layout&&j%48==10&&!StationCourt(p))waterLampSkips++;continue;}
                    if(ginkgoRow&&j%16!=10&&!FitsBed(p,f))continue;
                    bool planted=Tree(layout?null:b,p,ginkgoRow?1.065f+Mathf.Sin(p.x)*.12f:1+Mathf.Sin(p.x)*.23f);
                    if(layout&&planted&&ginkgoRow){
                        fanTrees[p]=f;
                        if(LeafBed(p,f))pavedFans.Add(p);
                    }
                    bool verge=Landscaped(s)&&(!s.one||side>0);
                    bool pit=verge&&FitsBed(p,f);
                    if(layout&&pit&&planted)plantedBeds.Add(new Hull(p+Vector3.up*.133f,Yaw(f),.63f,.77f));
                    if(!layout&&planted&&!pit&&(verge||a.sqrMagnitude<450*450&&length>31&&j<length-10&&(!s.one||side>0)))
                        TreeCover(b.Trim(p),p,f);
                    if(!Avenue(s)&&j%48==10&&!StationCourt(p)){
                        // Keep light poles off the tactile path and preserve the
                        // clear strip between that path and the tree line.
                        if(verge)p-=f*2.18f;
                        else p-=d*side*1.6f;
                        if(s.century&&parkTrails.Hits(Foot(p)))continue;
                        if(verge&&(StationCourt(p)||!paving.Hits(Foot(p))))continue;
                        if(roadSurface.Hits(new Hull(p,0,.12f,.12f))||(p-GateNode).sqrMagnitude<12*12)continue;
                        if(WaterPole(p)){if(layout)waterLampSkips++;continue;}
                        if(layout){placedPoles++;Solid(p,.19f,.19f);RegisterLamp(p+P(0,7.71f,0)-d*side*2,0);continue;}
                        b.Box("414a50",p+P(0,4,0),P(.13f,8,.13f));
                        if(verge){
                            var trim=b.Trim(p);
                            trim.Box("374047",p+Vector3.up*.217f,P(.34f,.154f,.34f),Yaw(f));
                            trim.Box("48515b",p+Vector3.up*.48f,P(.19f,.42f,.19f),Yaw(f));
                            trim.Box("c6a66c",p+Vector3.up*.718f,P(.15f,.061f,.15f),Yaw(f));
                        }
                        b.Box("48515b",p+P(0,8,0)-d*side,P(2.12f,.11f,.11f),Yaw(f));
                        b.Box("f6efce!",p+P(0,7.91f,0)-d*side*2,P(.92f,.12f,.35f),Yaw(f));
                    }
                }
            }
        }
        if(!layout){
            var y=Vector3.up*.033f;
            foreach(var (edge,v) in tile.walkways){
                b.Face(edge?"736b61":"c5bca9stone",v[0]+y,v[1]+y,v[2]+y,v[2]+y);
                if(++steps%128==0)yield return 0;
            }
        }
        foreach(var r in tile.blocks){
            if(!layout&&steps++%4==0)yield return 0;
            if(r[0]=="East"){
                foreach(int step in EastWing(layout?null:b,eastHomes[r[1]]))yield return step;
                continue;
            }
            if(r[0]=="EastTree"){Tree(layout?null:b,Point(r[1]),Parse(r[2]));continue;}
            if(r[0]=="Fubin"){
                foreach(int step in TideStreet(layout?null:b))yield return step;
                continue;
            }
            if(r[0]=="Expo"){
                ExhibitionWing(layout?null:b,r);
                continue;
            }
            if(r[0]=="Peak"||r[0]=="Pavilion"){
                foreach(int step in PeakTower(layout?null:b,r))yield return step;
                continue;
            }
            if(r[0]=="Grove"){
                var trunk=Point(r[1]);Tree(layout?null:b,trunk,1.13f+.3f*Mathf.Sin(trunk.x));continue;
            }
            if(r[0]=="Trail"){
                if(layout)continue;
                var start=Point(r[1]);var end=Point(r[2]);var forward=(end-start).normalized;
                b.Strip("9a9d97",start-forward*.67f,end+forward*.67f,3.68f,.031f);
                b.Strip("aa5947track",start-forward*.57f,end+forward*.57f,3.31f,.034f);
                continue;
            }
            if(r[0]=="Bank"){RiverBank(layout?null:b,Point(r[1]),Point(r[2]));continue;}
            if(r[0]=="Plaza"){
                if(!layout){
                    var tri=r[1].Split(';').Select(Point).ToArray();
                    var dy=Vector3.up*.038f;
                    BaySurface(b,"9a9d97",tri[0]+dy,tri[1]+dy,tri[2]+dy,tri[2]+dy);
                }
                continue;
            }
            if(r[0]=="Deck"||r[0]=="Path"){
                LakePath(layout?null:b,Point(r[1]),Point(r[2]),r[0]=="Deck");continue;
            }
            if(r[0]=="WanHome"){
                foreach(var phase in WanBuilding(layout?null:b,r))yield return phase;
                continue;
            }
            if(r[0]=="I"){
                var point=Point(r[1]);
                Tower(layout?null:b,point,Parse(r[3]),Parse(r[4]),Parse(r[5])*3.15f,Parse(r[6]),point.sqrMagnitude<310*310,riverHomes.Contains(point));
                continue;
            }
            if(r[0]=="S"){Shore(layout?null:b,Point(r[1]),Point(r[2]));continue;}
            if(r[0]=="W"||r[0]=="L"||r[0]=="J"){
                if(layout)continue;
                var dy=Vector3.up*(r[0]=="W"?.006f:r[0]=="J"?.012f:.014f);var last=Point(r[3])+dy;
                BaySurface(b,"427981",Point(r[1])+dy,Point(r[2])+dy,last,last);continue;
            }
            var a=r[3].Split(';').Select(Point).ToArray();
            if(r[0]=="E"){
                for(int k=1;k<a.Length;k++){
                    Vector3 delta=a[k]-a[k-1];
                    for(float j=0;j<delta.magnitude;j+=6){
                        Vector3 p=a[k-1]+delta.normalized*j;
                        if(Mathf.Abs(p.z)>8&&(p-Junction).sqrMagnitude>24*24)Tree(layout?null:b,p,1.25f);
                    }
                }
                continue;
            }
            if(r[0]=="B"&&r[1]=="中信书店"&&(a[0]-BookNorth).sqrMagnitude<4){
                Bookstore(layout?null:b);continue;
            }
            if(r.Length==6&&r[1].StartsWith("天府国际金融中心-")&&r[1].Length==12&&r[1][9] is >='1' and <='6'){
                foreach(var section in FinanceWing(layout?null:b,a,r[4]=="1"))yield return section;
                continue;
            }
            if(r[1]=="成都金融城双子塔（南塔）"||r[1]=="成都金融城双子塔（北塔）"){
                foreach(var section in FinanceTower(layout?null:b,a,r[1].Contains("北塔")))yield return section;
                continue;
            }
            if(r[0]=="B"&&r[1]=="东方希望中心"&&a.Length==9){
                foreach(var part in CrystalTower(layout?null:b,a))yield return part;
                continue;
            }
            if(r[0]=="B"&&r[1]=="成都悠方购物中心"&&a.Length==14){
                foreach(var part in FoldedMall(layout?null:b,a))yield return part;
                continue;
            }
            if(r.Length==6){MappedShell(layout?null:b,a,r);continue;}
            var f=Vector3.forward;float best=0;
            for(int i=1;i<a.Length;i++){var l=a[i]-a[i-1];if(l.sqrMagnitude>best){best=l.sqrMagnitude;f=l.normalized;}}
            var inv=Q(-Yaw(f));var bounds=new Bounds(inv*a[0],Vector3.zero);foreach(var p in a)bounds.Encapsulate(inv*p);
            var center=Q(Yaw(f))*bounds.center;
            if(center.magnitude<112||bounds.size.x>145||bounds.size.z>250)continue;
            float h=int.TryParse(r[2],out int floors)?Mathf.Clamp(floors,1,95)*3.2f:Mathf.Min(65,Mathf.Sqrt(bounds.size.x*bounds.size.z)*(.7f+Mathf.Abs(Mathf.Sin(center.x))*1.4f));
            Tower(layout?null:b,center,bounds.size.x*.9f,bounds.size.z*.91f,h,Yaw(f),center.sqrMagnitude<295*295&&bounds.size.x>8&&bounds.size.z>8,riverHomes.Contains(a[0]));
        }
        if(layout)yield break;
        SignalGeometry(id,b);
        yield return 0;
        // Keep the active tree list, renderers and tile lifetime in sync.
        // Teleporting or changing mode can Dispose the iterator at any yield.
        var key=id.ToString();
        var root=Root(key,city).gameObject;
        root.SetActive(false);
        try{
            foreach(int part in b.Upload(this,key,root))yield return part;
            LoadLenses(id,root.transform);
            tile.obj=root;
        }finally{
            if(root&&tile.obj!=root)ReleaseCell(root);
        }
        tile.trees=new List<Matrix4x4>(b.trees);
        if(tile.trees.Count>0){
            var first=tile.trees[0];
            tile.canopy=new Bounds(P(first.m03,first.m13+4,first.m23),Vector3.zero);
            foreach(var t in tile.trees)tile.canopy.Encapsulate(P(t.m03,t.m13+4,t.m23));
        }
        root.SetActive(true);
    }
    void Tower(Batch b,Vector3 p,float w,float d,float h,float angle,bool near,bool home){
        var shell=new Hull(p,angle,w*.5f+(near?1.04f:.17f),d*.5f+(near?1.04f:.17f));
        if(roadSurface.Hits(shell))return;
        if(b==null||b!=tileBuilder)solids.Add(shell);
        if(b==null){RecordBlock(p,w,d,h,angle);return;}
        if(!home&&p.x> -4170&&p.x< -3280&&p.z>9800&&p.z<10200&&h>34){
            BusinessBlock(b,p,w,d,h,angle);return;
        }
        void Box(string c,float x,float y,float z,float sx,float sy,float sz)=>b.Box(c,p+Q(angle)*P(x,y,z),P(sx,sy,sz),angle);
        bool glassTower=!home&&p.z>4900&&h>34;
        int type=Mathf.Abs(Mathf.RoundToInt(p.x+p.z))%4;
        string c=glassTower?"8a9ca6":type==0?"e1d7c6":type==1?"d1ba98":type==2?"b7b3ad":"c4b9a9";
        Box(c,0,h/2,0,w,h,d);Box("79828a",0,h+.8f,0,w*.55f,1.6f,d*.65f);
        for(float y=2;y<h-1;y+=3.25f){
            b.Box(glassTower?"506f80":type<2?"465966":"3e4f57",p+Vector3.up*y,P(w+.06f,glassTower?2.98f:1.83f,d+.06f),angle,!near);
            if(home&&y>4&&w>10){
                for(int k=-1;k<=1;k+=2){
                    Box("425462",k*w*.24f,y,0,w*.21f,2.57f,d+.36f);
                    Box("dad4c6",k*w*.24f,y-1.19f,0,w*.22f,.21f,d+.76f);
                    Box("76868c",k*w*.24f,y-.74f,0,w*.21f,.67f,d+.63f);
                }
            }
            if(near&&y>4){
                for(int k=-1;k<=1;k+=2){
                    Box("48535c",k*w*.27f,y-.5f,0,w*.18f,.57f,d+1.42f);
                    Box("beb5a6",k*w*.27f,y-.93f,0,w*.2f,.23f,d+1.56f);
                    Box("27333e",k*w*.27f,y-.14f,0,w*.18f,.065f,d+1.48f);
                }
            }
            if(near)Box("e7d9c6",0,y-1,0,w+.8f,.2f,d+.8f);
        }
        int columns=Mathf.Max(1,Mathf.RoundToInt(w/(near?2:3.8f)));
        int bays=Mathf.Max(1,Mathf.RoundToInt(d/(near?2:3.8f)));
        for(int i=0;i<columns;i++)Box(c,w*((i+.5f)/columns-.5f),h/2,0,near?.38f:.52f,h,d+.3f);
        for(int i=0;i<bays;i++)Box(c,0,h/2,d*((i+.5f)/bays-.5f),w+.3f,h,near?.38f:.52f);
        if((home||(p-XZ(-1592,7384)).sqrMagnitude<545*545)&&h>8)
            Apartments(b,p,w,d,h,angle,columns,bays);
        if(near){
            Frontage(b.Trim(p),p,w,d,h,angle);
            for(float i=1.1f;i<w-1;i+=6)Box("8b7761",i-w/2,h/2,0,.8f,h+.6f,d+1.2f);
            Box("857362",w*.21f,h+1,0,w*.2f,2,d*.58f);
            Box("e7d9c6",0,h+.19f,0,w+.94f,.43f,d+.94f);
            Box("857362",0,1.85f,0,w+1.4f,3.7f,d+1);
            Box("3a4348",0,1.5f,0,w+1.52f,3,d+1.2f);
            for(float x=-w/2;x<w/2;x+=2.5f)Box("857362",x,1.6f,0,.19f,3.3f,d+1.35f);
            Box("c4b9a9",0,3.28f,0,w+2.3f,.26f,d+2.4f);
        }
    }
    void Garage(){
        var b=new Batch();var t=Root("本草荟 · B1",city);
        void Box(string c,float x,float y,float z,float w,float h,float d)=>b.Box(c,P(x,y,z),P(w,h,d));
        void Wall(float x,float z,float w,float d)=>Part(t,"b6b9b6",P(x,-2,z),P(w,4,d),0,true);
        Box("636d71",10,-4.1f,0,65,.2f,40);
        Box("9a9d97",10,-.22f,0,64,.42f,40);
        Wall(42,0,.5f,40);
        for(int a=-1;a<=1;a+=2){
            Wall(10,a*20,64,.5f); Wall(-22,a*12.5f,.4f,15);
            Box("297575",10,-2.56f,a*19.73f,64,1,.09f);
            Box("1e5456",10,-3.57f,a*19.73f,64,1.02f,.1f);
            Box("15807a",10,-3.99f,a*7,63,.02f,5.5f);
            Box("f1be42",10,-3.97f,a*.1f,64,.01f,.08f);
            Box("e6e3ca",10,-1.24f,a*19.68f,64,.1f,.09f);
            for(int m=-18;m<42;m+=9){
                Box("177573",m,-2.25f,a*19.67f,6,2.27f,.12f);
            }
            for(int j=0;j<21;j++){
                float x=-20+j*3;
                Box("eeeeea",x,-3.965f,a*7,.11f,.012f,5.6f);
                Box("edefe6",x,-3.963f,a*4.24f,.8f,.014f,.14f);
                Box("262e31",x+1.5f,-3.9f,a*9,1.8f,.18f,.19f);
                if(j%3==0){
                    Part(t,"c1c4c2",P(x,-2,a*4.65f),P(.58f,4,.58f),0,true);
                    Box("147e7e",x,-2.4f,a*4.65f,.61f,1.9f,.61f);
                    for(int k=0;k<5;k++)Box(k%2==0?"f3bb2d":"252d33",x,-3.91f+k*.16f,a*4.65f,.635f,.16f,.635f);
                }else if(j%4!=1){
                    var p=P(x+1.5f,-4,a*6.8f);
                    string paint=new[]{"dadee0","445061","a1322d","244455","9c9b92"}[j%5];
                    var obstacle=Root("Parked",t);obstacle.position=p+P(0,.77f,0);
                    obstacle.gameObject.AddComponent<BoxCollider>().size=P(1.9f,1.45f,4.43f);
                    Saloon(t,p,a>0?180:0,paint);
                }
            }
            for(int j=0;j<3;j++)Box(j==1?"bd3b2e":"772b25",10,-.84f,a*(3.2f+.21f*j),64,.11f,.11f);
            for(int j=-20;j<=40;j+=6){
                Box("717579",j,-.66f,a*2,.23f,.47f,4);
                Box("e6faff!",j,-.95f,a*2.1f,.17f,.075f,2.86f);
                if((j+20)%12==0){
                    var lamp=Root("B1 lamp",t);lamp.position=P(j,-1.23f,2*a);
                    var l=lamp.gameObject.AddComponent<Light>();l.type=LightType.Point;
                    lamp.gameObject.AddComponent<HDAdditionalLightData>();l.range=10;l.intensity=700;l.shadows=LightShadows.None;
                }
            }
            for(int j=-14;j<=34;j+=12){
                Box("ecebe1",j,-3.958f,2*a,2.9f,.012f,.25f);
                for(int k=-1;k<=1;k+=2)b.Box("ecebe1",P(j-a,-3.95f,2*a+.415f*k),P(1.33f,.012f,.24f),-a*k*40);
            }
            Part(t,"a29986",P(-42,-2,a*5),P(40,5.3f,.25f),0,true).localRotation=Quaternion.Euler(0,0,-5.71f);
            b.Strip("ffd056",P(-22,-3.95f,a*4.5f),P(-62,.05f,a*4.5f),.18f,0);
            Part(t,"ad9271",P(-76,2.12f,5.3f*a),P(2,4.24f,1.2f),0,true);
            Box("595042",-76,4.36f,a*3,4,.44f,6);
            for(int i=0;i<(a>0?3:4);i++){
                var tower=new Batch();
                // Seven towers on the mapped lot. Placement, orientation and individual heights inferred.
                string block=a>0?(i==2?"G1":"F"+(i+1)):(i==3?"G2":"F"+(i+3));
                var site=XZ(a>0?-47+i*51:-60+i*49,a>0?41+i*9:-54-i*5);
                GardenResidence(tower,site,i>=2?27:30,i==1?31:32,a*6,block,t);
                tower.Bake(this,block,t);
            }
            for(int i=-77;i<90;i+=7)Tree(b,XZ(i,a*12),1.2f);
        }
        // Recessed concrete joints, wall lights, drain covers and striping along the ramp.
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<20;j++){
                float x=-23-j*2;float h=(-62-x)*.1f;
                Box("656965",x,h+1.18f,4.865f*side,.027f,2.42f,.02f);
                Box("48535c",x,h+.43f,4.848f*side,.29f,.19f,.066f);
                Box("ffedbc!",x,h+.43f,4.81f*side,.21f,.087f,.024f);
                Box("252d33",x,h+.04f,4.71f*side,.09f,.047f,.35f);
            }
            for(float h=.74f;h<1.02f;h+=.17f)
                b.RampBand("e4b347",4.848f*side,h);
            for(int j=0;j<3;j++){
                var m=-19+j*17;Box("ae382a",m,-2.66f,side*19.45f,.81f,1.32f,.24f);
                Box("e1ded8",m,-2.55f,side*19.31f,.59f,.57f,.024f);
                Box("ae382a",m,-2.55f,side*19.28f,.39f,.39f,.03f);
            }
        }
        b.Strip("5d6262",P(-22,-4,0),XZ(-62,0),10,0);
        b.Strip("edb548",P(-22,-3.95f,0),XZ(-62,0),.14f,.02f);
        b.Strip("4c5159",XZ(-62,0),XZ(-99,0),10,.021f);
        for(int i=0;i<38;i++)Box("93999b",-23-i,-3.886f+i*.1f,0,.14f,.025f,9.1f);
        for(int i=0;i<24;i++){
            float x=-18+i*2.4f;
            Box("959c9a",x,-.65f,0,.05f,.05f,8.4f);
            Box("eceadf",x,-.68f,19.48f,.03f,.82f,.2f);
        }
        Box("145456",-18,-1.17f,2,.12f,.76f,3.35f);
        Box("26454a",-76,3.86f,0,.4f,.72f,9.5f);
        gate=Root("Gate",t);gate.position=P(-73,1,4.6f);
        for(int k=0;k<12;k++)Part(gate,k%2==0?"ed7041":"faf3e9",P(0,0,-.2f-.38f*k),P(.11f,.16f,.39f),0,true);
        Part(t,"e69438",P(-73,.6f,4.77f),P(.46f,1.2f,.4f),0,true);
        courtyard.AddRange(b.trees);
        b.Bake(this,"Garage shell",t);
        b=new Batch();
        MarketFront();Forecourt(b,t);Court(b);Garden(b);WananPublicRealm();
        courtyard.AddRange(b.trees);
        b.Bake(this,"本草荟 · 西门",t);
        b=new Batch();
        CourtyardPaths(b);HerbalCourt(b);CourtPavilion(b);PlayCourt(b);
        courtyard.AddRange(b.trees);
        b.Bake(this,"Architecture",t);
        Debug.Log("Courtyard trees "+courtyard.Count);
    }
}
