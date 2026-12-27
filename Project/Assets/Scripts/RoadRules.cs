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
        if(to-from>.15f)Paint(from,to);
        void Paint(float from,float to){
        void Stripe(float offset,string ink,float width,bool dashed=false,bool border=false){
            Vector3 origin=start+r*offset;
            float lo=from==0&&!float.IsNaN(edge.seamIn)?(edge.Shift+offset)*edge.seamIn:from;
            float hi=to==length&&!float.IsNaN(edge.seamOut)?to+(edge.Shift+offset)*edge.seamOut:to;
            if(border&&from>0&&from==edge.cutIn&&ThroughShoulder(edge,edge.a,offset,out var enter))lo=enter;
            if(border&&to<length&&to==length-edge.cutOut&&ThroughShoulder(edge,edge.b,offset,out var leave))hi=length+leave;
            if(hi<=lo)return;
            if(!dashed){batch.Strip(ink,origin+f*lo,origin+f*hi,width,.047f);return;}
            float phase=Mathf.Abs(f.x)>Mathf.Abs(f.z)?start.x*Mathf.Sign(f.x):start.z*Mathf.Sign(f.z);
            for(float k=lo-Mathf.Repeat(phase+lo,10);k<hi;k+=10)
                if(k+4>lo+.04f)batch.Strip(ink,origin+f*Mathf.Max(lo,k),origin+f*Mathf.Min(hi,k+4),width,.048f);
        }
        Stripe(-edge.w*.5f+.2f,edge.one?"edb548":"dfded4",.145f,border:true);
        Stripe(edge.w*.5f-.2f,"dfded4",.145f,border:true);
        if(!edge.one){Stripe(.135f,"edb548",.116f);Stripe(-.135f,"edb548",.116f);}
        for(int k=1;k<edge.count;k++){
            if(!edge.one&&k*2==edge.count)continue;
            Stripe(-edge.w*.5f+edge.pitch*k,"eeeee5",.158f,true);
        }
        }
    }
    Street NearestStreet(Vector3 p,Vector3 heading){
        float best=400;Street found=null;
        var cell=Index(p);
        for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
            if(!tiles.TryGetValue(cell+new Vector2Int(x,z),out var nearby))continue;
            foreach(var edge in nearby.roads){
                var ray=edge.b-edge.a;
                var rel=Flat(p)-edge.a-Right(edge.Dir)*edge.Shift;
                float alignment=Vector3.Dot(heading,edge.Dir);
                float cost=(rel-ray*Mathf.Clamp01(Vector3.Dot(rel,ray)/ray.sqrMagnitude)).sqrMagnitude+
                    12*(1-(edge.one?alignment:Mathf.Abs(alignment)));
                if(cost<best){best=cost;found=edge;}
            }
        }
        return found;
    }
    Street currentRoad;
    Vector3 samplePos,sampleDir;
    int speedLimit=>garage?20:park?40:currentRoad?.limit??30;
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
