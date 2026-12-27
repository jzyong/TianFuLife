using UnityEngine;
public partial class Chengdu {
    // On the divided westbound Ding'an approach, leave the outside
    // through lane before turning left. Check each lane independently,
    // including faster traffic coming up behind. Retry if the gap is busy.
    bool PrepareLeft(Vector3 origin,Street edge){
        if(!edge.SixLane||edge.name!="定安路"||(edge.b-Junction).sqrMagnitude>15*15||
           s.route.Count<6||(s.route[0]-edge.b).sqrMagnitude>12*12)return false;
        var f=edge.Dir;var r=Right(f);
        var exit=s.route[5];var outgoing=(exit-s.route[4]).normalized;
        if(Vector3.Dot(outgoing,r)>-.65f)return false;
        float offset=Vector3.Dot(origin-edge.a,r);
        int laneIndex=Mathf.RoundToInt((edge.outer-offset)/edge.pitch);
        if(laneIndex<0||laneIndex>=edge.count-1)return false;
        float target=edge.outer-edge.pitch*(laneIndex+1);
        float shift=target-offset;
        const float span=48;
        if(Vector3.Dot(edge.b-origin,f)<span+42||Mathf.Abs(shift+edge.pitch)>.5f)return false;
        foreach(var car in job.agents){
            if(car.cachedPosition.y<0)continue;
            var delta=Flat(car.cachedPosition)-origin;
            float along=Vector3.Dot(delta,f);
            if(Mathf.Abs(Vector3.Dot(delta,r)-shift)>2.05f)continue;
            float closing=Mathf.Max(0,car.actual*Vector3.Dot(car.cachedForward,f)-s.speed);
            if(along> -16-closing*5&&along<span+16)return false;
        }
        Vector3 At(float t)=>origin+f*(t*span)+r*(shift*t*t*(3-2*t));
        // A moving lead car may occupy a future point now but will have
        // cleared it when we arrive. Live swept collisions still run each tick.
        for(int k=1;k<=48;k++){
            var p=At(k/span);
            var hull=CarAt(p,Yaw(p-At((k-1)/span)));
            if(solids.Hits(hull)||banks.Hits(hull)||walkOnly.Hits(hull)||s.parking&&hull.Hits(s.occupied))return false;
            foreach(var car in job.agents){
                if(car.cachedPosition.y<0)continue;
                var predicted=car.cachedPosition+car.cachedForward*car.actual*(k/Mathf.Max(6,s.speed));
                if((predicted-p).sqrMagnitude<100&&hull.Hits(TrafficHull(car,predicted,Yaw(car.cachedForward))))return false;
            }
        }
        // Refit the rounded corner to the new lane, retaining the exit.
        var axis=At(1);var normal=Right(outgoing);
        var centre=axis+f*(Vector3.Dot(exit-axis,normal)/Vector3.Dot(f,normal));
        float trim=Mathf.Min(8,Vector3.Dot(exit-centre,outgoing)*.8f);
        if(trim<2)return false;
        for(int i=0;i<=4;i++){
            float t=i*.25f;
            s.route[i]=centre+trim*(outgoing*(t*t)-f*((1-t)*(1-t)));
        }
        for(int i=1;i<=6;i++)s.route.Insert(i-1,At(i/6f));
        s.passNodes=6;
        if(s.turns.direction==0)s.turns.Toggle(-1);
        return true;
    }
    // Insert a complete lane change, passing stretch and return into the
    // driven route. The dashboard, minimap and distance all use these nodes.
    bool PlanPass(Vector3 origin,Street edge){
        if(edge==null||edge.count<(edge.one?2:4)||s.route.Count==0||s.backing||s.car!=0||
           garage||park||s.speed<0||s.passNodes>0||s.damage.loss>.45f)return false;
        var heading=(s.route[0]-origin).normalized;var f=edge.Dir;
        if(!edge.one&&Vector3.Dot(heading,f)<0)f=-f;
        if(Vector3.Dot(heading,f)<.998f)return false;
        if(s.speed>3&&PrepareLeft(origin,edge))return true;
        var right=Right(f);
        bool along=Vector3.Dot(f,edge.Dir)>0;
        var end=along?edge.b:edge.a;
        float run=Vector3.Dot(end-origin,f)-(along?edge.cutOut:edge.cutIn);
        int lanes=edge.one?edge.count:edge.count/2;
        float lateral=Vector3.Dot(origin-end,right);
        int index=Mathf.RoundToInt((edge.outer-lateral)/edge.pitch);
        if(index<0||index>=lanes||Mathf.Abs(lateral-edge.outer+index*edge.pitch)>.75f)return false;
        // Continue across straight map seams only, never across intersection cuts.
        var next=edge;
        while(run<245&&run>0){
            if((along?next.cutOut:next.cutIn)>.01f||!branches.TryGetValue(end,out var arms)||arms.Count!=2)break;
            var continuation=arms[0]==next?arms[1]:arms[0];
            along=continuation.a==end;
            if(!along&&continuation.one||continuation.one!=edge.one||continuation.count!=edge.count||
               Mathf.Abs(continuation.pitch-edge.pitch)>.15f||Vector3.Dot(along?continuation.Dir:-continuation.Dir,f)<.9998f)break;
            var far=along?continuation.b:continuation.a;
            float extension=Vector3.Dot(far-origin,f)-(along?continuation.cutOut:continuation.cutIn);
            if(extension<run+.1f)break;
            run=extension;end=far;next=continuation;
        }
        if(run<42||ApproachSpeed(origin,f,14)<13.9f)return false;
        float cruise=Mathf.Min(14,edge.limit/3.6f);
        Agent slow=null;float range=49;
        foreach(var a in job.agents){
            if(a.cachedPosition.y<0||Vector3.Dot(f,a.cachedForward)<.976f)continue;
            var delta=Flat(a.cachedPosition)-origin;
            float d=Vector3.Dot(delta,f);
            if(d<3||d>range||Mathf.Abs(Vector3.Dot(delta,right))>1.45f)continue;
            range=d;slow=a;
        }
        if(slow==null||slow.yielding||slow.actual>cruise*.79f||slow.retreat>0)return false;
        float gap=range-HalfLength(slow.kind)-2.34f;
        if(gap<3.5f)return false;
        float change=Mathf.Clamp(1.68f*s.speed,9,23);
        change=Mathf.Min(change,gap+Mathf.Max(0,slow.actual)*1.4f);
        if(change<7||change<1.23f*s.speed)return false;
        float merge=(range+HalfLength(slow.kind)+11)/(1-slow.actual/cruise)+9;
        float total=merge+change;
        if(total+9>run)return false;
        int skip=0;
        foreach(var pt in s.route){
            if(Mathf.Abs(Vector3.Dot(pt-origin,right))>1.1f)return false;
            if(Vector3.Dot(pt-origin,f)>total+5)break;
            skip++;
        }
        if(skip==s.route.Count)return false;
        bool Free(int sign){
            if(index+sign<0||index+sign>=lanes)return false;
            foreach(var a in job.agents){
                if(a==slow||a.cachedPosition.y<0)continue;
                var delta=Flat(a.cachedPosition)-origin;
                float d=Vector3.Dot(delta,f),side=Vector3.Dot(delta,right)*sign;
                if(side>2.25f||side< -edge.pitch-2.3f)continue;
                float closing=Mathf.Max(0,a.actual*Vector3.Dot(a.cachedForward,f)-s.speed);
                if(d>=-13-HalfLength(a.kind)-closing*4&&d<=total+19)return false;
            }
            return true;
        }
        int sign=Free(1)?1:Free(-1)?-1:0;
        if(sign==0)return false;
        Vector3 At(float d){
            float t=Mathf.Clamp01(Mathf.Min(d/change,(total-d)/change));
            return origin+f*d-right*sign*(edge.pitch*t*t*(3-2*t));
        }
        for(float d=0;d<=total;d+=1.1f){
            var sample=At(d);
            var h=CarAt(sample,Yaw(At(d+.1f)-sample));
            if(h.Hits(TrafficHull(slow,slow.cachedPosition+f*slow.actual*(d/cruise),Yaw(f))))return false;
            if(solids.Hits(h)||banks.Hits(h)||walkOnly.Hits(h)||s.parking&&s.occupied.Hits(h))return false;
        }
        s.route.RemoveRange(0,skip);
        s.guidance.passSign=sign;
        for(int i=0;i<6;i++)s.route.Insert(i,At(change*(i+1)/6));
        for(int i=0;i<=6;i++)s.route.Insert(i+6,At(merge+change*i/6));
        s.passNodes=13;if(s.turns.direction==0)s.turns.Toggle(-sign);return true;
    }
}
