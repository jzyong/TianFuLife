using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    // Keep graph vertices separate from smoothed lane points. A pass or a
    // recovery can edit the front of the route without losing its continuation.
    sealed class CruiseRoute {
        public Vector3 from,to;
        public bool ended;
        public float nextCheck;
        public readonly Queue<Vector3> recent=new();
    }
    static bool OnMap(Vector3 p)=>p.x> -5596&&p.x<2346&&p.z> -11546&&p.z<12996;

    // Reject a chain of short segments leading straight to a dead end or
    // the edge of the map before committing to it at the last fork.
    bool ThroughRoad(Vector3 previous,Vector3 at){
        for(int i=0;i<24;i++){
            if(!links.TryGetValue(at,out var options))return false;
            Vector3 next=default;int count=0;
            foreach(var p in options){
                if(p==previous||!OnMap(p))continue;
                if(++count>1)return true;
                next=p;
            }
            if(count==0)return false;
            previous=at;at=next;
        }
        return true;
    }
    bool ChooseExit(CruiseRoute route,out Vector3 best){
        var at=route.to;
        best=default;
        if(!links.TryGetValue(at,out var exits))return false;
        var forward=(at-route.from).normalized;
        float score=float.NegativeInfinity;
        foreach(var next in exits){
            if(next==route.from||!OnMap(next))continue;
            float alignment=Vector3.Dot(forward,(next-at).normalized);
            if(alignment<-.92f)continue;
            float rank=alignment-(route.recent.Contains(next)?3:0);
            if(exits.Count>1&&!ThroughRoad(at,next))rank-=6;
            if(rank>score){score=rank;best=next;}
        }
        return score>float.NegativeInfinity;
    }
    List<Vector3> CruisePath(bool exit){
        var p=Flat(s.p);
        var heading=Q(s.yaw)*Vector3.forward;
        var road=exit?null:NearestStreet(p,heading);
        var route=s.cruise=new CruiseRoute();
        if(road==null){
            route.from=p;
            route.to=exit?GateNode:Nearest(p);
            if(!exit&&(route.to-p).sqrMagnitude>25*25)return null;
        }else{
            bool reverse=!road.one&&Vector3.Dot(road.Dir,heading)<0;
            route.from=reverse?road.b:road.a;
            route.to=reverse?road.a:road.b;
        }
        if(!OnMap(route.to))return null;
        var path=new List<Vector3>{route.to};
        AppendCruise(route,path);
        return path;
    }
    void AppendCruise(CruiseRoute route,List<Vector3> path){
        float length=0;
        while(length<650&&path.Count<160){
            if(!ChooseExit(route,out var next)){route.ended=true;break;}
            length+=(next-route.to).magnitude;
            route.recent.Enqueue(route.from);
            if(route.recent.Count>18)route.recent.Dequeue();
            route.from=route.to;route.to=next;
            path.Add(next);
        }
    }
    void ContinueCruise(){
        var route=s.cruise;
        if(route==null||route.ended||s.clock<route.nextCheck)return;
        route.nextCheck=s.clock+.5f;
        if(Remaining()>420)return;
        var path=new List<Vector3>{route.from,route.to};
        AppendCruise(route,path);
        if(path.Count<=2)return;
        // Only replace the final, unrounded point. Keep speed, acceleration,
        // current waypoint and manoeuvres intact across a planning boundary.
        s.route.RemoveAt(s.route.Count-1);
        AddRoadPath(path,-1,1);
        s.guidance.end=route.to;mapDirty=true;
    }
    void StopCruise(){
        TakeWheel();s.speed=0;s.cruise=null;
        Tell("前方道路不通，请手动驾驶");
    }
}
