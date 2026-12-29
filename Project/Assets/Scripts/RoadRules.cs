using System.Collections.Generic;
using UnityEngine;
public partial class Chengdu {
    readonly Dictionary<Vector3,List<Street>> branches=new();
    int waterLampSkips,placedPoles;
    // Detect crossing and merging ways using both incoming and outgoing edges.
    void RegisterArm(Vector3 at,Street edge){
        if(!branches.TryGetValue(at,out var list))branches.Add(at,list=new List<Street>(3));
        list.Add(edge);
    }
    float ClearEnd(Street edge,Vector3 at){
        var arms=branches[at];
        if(arms.Count<3)return 0;
        float cut=LexueMouth(edge)&&edge.b==at?13.6f:0;
        foreach(var other in arms){
            float sine=Mathf.Abs(Vector3.Dot(edge.Dir,Right(other.Dir)));
            if(sine<.32f)continue;
            cut=Mathf.Max(cut,(other.w*.5f+Mathf.Abs(other.Shift)+.52f)/sine);
        }
        return Mathf.Min(17,cut);
    }
    // Carry distance along a whole chain instead of restarting a dash at
    // each OSM vertex or tile boundary. Reversed segments mirror the 4 m
    // stroke in its 10 m repeat. A junction or lane-count change ends a run.
    static bool HasDashes(Street e)=>e.count>(e.one?1:2);
    void LinkPaint(){
        var todo=new Queue<Street>();
        foreach(var seed in streets){
            if(!HasDashes(seed)||!float.IsNaN(seed.dashOrigin))continue;
            var f=seed.Dir;var start=seed.a+Right(f)*seed.Shift;
            float phase=Mathf.Abs(f.x)>Mathf.Abs(f.z)?start.x*Mathf.Sign(f.x):start.z*Mathf.Sign(f.z);
            seed.dashOrigin=Mathf.Repeat(phase,10);
            todo.Enqueue(seed);
            while(todo.Count>0){
                var road=todo.Dequeue();
                void Extend(Vector3 node,bool atEnd){
                    var arms=branches[node];
                    var other=arms[0]==road?arms[1]:arms[0];
                    if(other.count!=road.count||!float.IsNaN(other.dashOrigin))return;
                    bool reverse=other.b==node;
                    float station=road.dashOrigin+(atEnd?(road.b-road.a).magnitude:0);
                    if(atEnd==reverse)station=4-station;
                    if(reverse)station-=(other.b-other.a).magnitude;
                    other.dashOrigin=Mathf.Repeat(station,10);
                    todo.Enqueue(other);
                }
                if(!float.IsNaN(road.seamIn))Extend(road.a,false);
                if(!float.IsNaN(road.seamOut))Extend(road.b,true);
            }
        }
    }
    // Keep a continuous gutter for the curb inlet and a small dry margin.
    // The same inset applies at both ends of a seam, even as the verge LOD changes.
    const float WhiteInset=.36f;
    void MarkRoad(Batch batch,Street edge,Vector3 start,float length){
        float from=edge.cutIn,to=length-edge.cutOut;
        if(to-from<.15f)return;
        var f=edge.Dir;var r=Right(f);
        // The two authored junctions include very short interior edges.
        // Clip each stripe to the stop lines, even across intermediate nodes.
        void Clip(Vector3 centre,float x,float z){
            var rel=start-centre;
            if(Mathf.Abs(rel.x)>length+x||Mathf.Abs(rel.z)>length+z)return;
            float enter=0,exit=length;
            bool Slab(float v,float d,float half){
                if(Mathf.Abs(d)<.0001f)return Mathf.Abs(v)<=half;
                float a=(-half-v)/d,b=(half-v)/d;
                enter=Mathf.Max(enter,Mathf.Min(a,b));
                exit=Mathf.Min(exit,Mathf.Max(a,b));
                return exit>enter;
            }
            if(!Slab(rel.x,f.x,x)||!Slab(rel.z,f.z,z))return;
            if(enter<=from)from=Mathf.Max(from,exit);
            else if(exit>=to)to=Mathf.Min(to,enter);
            else{
                Paint(from,enter);
                from=exit;
            }
        }
        Clip(Junction+XZ(0,3),21,18.6f);
        if(start.x< -3400&&start.z>9900&&start.z<10100)Clip(XZ(-3483,10003.22f),9,3.3f);
        if(JiaoziStreet(edge))Clip(XZ(-3307.8f,10022.99f),16.35f,20.42f);
        // Cut each arm against the actual skew stop line. A rectangular
        // cutout leaves yellow stripes passing through the opposing zebra.
        bool cut=false;
        if((start-Interchange).sqrMagnitude<(length+48)*(length+48)){
            foreach(var arm in approaches){
                float dot=Vector3.Dot(f,arm.f);
                if(Mathf.Abs(dot)<.97f)continue;
                float crossing=Vector3.Dot(arm.line-start,arm.f)/dot;
                if(crossing< -1||crossing>length+1)continue;
                float x=Vector3.Dot(start+f*crossing-arm.line,Right(arm.f));
                if(x< -21||x>6)continue;
                if(dot>0)to=Mathf.Min(to,crossing-.27f);
                else from=Mathf.Max(from,crossing+.27f);
                cut=true;
            }
            if(!cut)Clip(Interchange,25.8f,20.4f);
        }
        if(edge==schoolRoad){
            float mid=Vector3.Dot(SchoolCrossing-start,f);
            Paint(from,mid-2.82f);
            for(int i=-4;i<=4;i++){
                var stripe=SchoolCrossing+r*(i*.83f);
                batch.RoadPaint("dfded4",stripe-f*1.59f,stripe+f*1.59f,.418f,.024f);
            }
            for(int k=-1;k<=1;k+=2){
                var line=SchoolCrossing-f*(k*2.51f);
                batch.RoadPaint("dfded4",line+r*(k*.23f),line+r*(k*3.69f),.32f,.024f);
            }
            from=mid+2.82f;
        }
        if(to-from>.15f)Paint(from,to);
        void Paint(float from,float to){
            void Stripe(float offset,string ink,float width,bool dashed=false,bool border=false){
                Vector3 origin=start+r*offset;
                float lo=from==0&&!float.IsNaN(edge.seamIn)?(edge.Shift+offset)*edge.seamIn:from;
                float hi=to==length&&!float.IsNaN(edge.seamOut)?to+(edge.Shift+offset)*edge.seamOut:to;
                if(border&&from>0&&from==edge.cutIn&&ThroughShoulder(edge,edge.a,offset,out var enter))lo=enter;
                if(border&&to<length&&to==length-edge.cutOut&&ThroughShoulder(edge,edge.b,offset,out var leave))hi=length+leave;
                if(hi<=lo)return;
                if(!dashed){
                    batch.RoadPaint(ink,origin+f*lo,origin+f*hi,width,.024f);
                    return;
                }
                // At a bend the outside stripe is longer than the inside one.
                // Interpolate the same centreline station across the two mitres.
                float head=float.IsNaN(edge.seamIn)?0:(edge.Shift+offset)*edge.seamIn;
                float tail=float.IsNaN(edge.seamOut)?0:(edge.Shift+offset)*edge.seamOut;
                float rate=length/(length+tail-head);
                float phase=Mathf.Repeat(edge.dashOrigin+(lo-head)*rate,10);
                batch.RoadPaint(ink,origin+f*lo,origin+f*hi,width,.024f,phase,rate);
            }
            if(centurySeam.Count>1&&PairedCentre(edge))MedianPaint(batch,edge);
            else Stripe(-edge.w*.5f+(edge.one?.2f:WhiteInset),edge.one?"edb548":"dfded4",.145f,border:true);
            Stripe(edge.w*.5f-WhiteInset,"dfded4",.145f,border:true);
            if(!edge.one){Stripe(.135f,"edb548",.116f);Stripe(-.135f,"edb548",.116f);}
            for(int k=1;k<edge.count;k++){
                if(!edge.one&&k*2==edge.count)continue;
                Stripe(-edge.w*.5f+edge.pitch*k,"eeeee5",.158f,true);
            }
        }
    }
    // Visual tiles own each mesh once at its midpoint. A long arterial may
    // start several cells away, so index the entire segment for speed queries.
    readonly Dictionary<Vector2Int,List<Street>> roadLookup=new();
    void IndexStreet(Street edge){
        var margin=XZ(20,20);
        var low=Index(Vector3.Min(edge.a,edge.b)-margin);
        var high=Index(Vector3.Max(edge.a,edge.b)+margin);
        for(int x=low.x;x<=high.x;x++)for(int z=low.y;z<=high.y;z++){
            var id=new Vector2Int(x,z);
            if(!roadLookup.TryGetValue(id,out var list))roadLookup[id]=list=new();
            list.Add(edge);
        }
    }
    Street NearestStreet(Vector3 p,Vector3 heading){
        float best=400;Street found=null;
        if(!roadLookup.TryGetValue(Index(p),out var nearby))return null;
        foreach(var edge in nearby){
            var ray=edge.b-edge.a;
            var rel=Flat(p)-edge.a-Right(edge.Dir)*edge.Shift;
            float alignment=Vector3.Dot(heading,edge.Dir);
            float cost=(rel-ray*Mathf.Clamp01(Vector3.Dot(rel,ray)/ray.sqrMagnitude)).sqrMagnitude+
                12*(1-(edge.one?alignment:Mathf.Abs(alignment)));
            if(cost<best){best=cost;found=edge;}
        }
        return found;
    }
    Street currentRoad;
    Vector3 samplePos,sampleDir;
    int speedLimit=>garage?20:park?40:currentRoad?.limit??60;
    bool speeding=>Mathf.RoundToInt(Mathf.Abs(s.speed)*3.6f)>speedLimit;
    void RefreshRoad(bool force=false){
        var heading=Q(s.yaw)*Vector3.forward;
        if(!force&&(s.p-samplePos).sqrMagnitude<6&&Vector3.Dot(heading,sampleDir)>.95f)return;
        samplePos=s.p;sampleDir=heading;
        currentRoad=garage||park?null:NearestStreet(s.p,heading);
        road=garage?"本草荟  /  B1":park?"自由乐园":!string.IsNullOrEmpty(currentRoad?.name)?currentRoad.name:
            Flat(s.p-ExpoGate).sqrMagnitude<140*140?"世纪城新会展中心":"天府新区";
    }
    bool WaterPole(Vector3 p){
        bool WetAt(Vector3 v)=>WaterAt(v)||banks.Hits(Foot(v));
        return WetAt(p)||WetAt(p+XZ(.22f,0))||WetAt(p-XZ(.22f,0))||WetAt(p+XZ(0,.22f))||WetAt(p-XZ(0,.22f));
    }
}
