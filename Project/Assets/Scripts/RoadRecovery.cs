using UnityEngine;

public partial class Chengdu {
    // Use the same clearance test for recovery and R. Reserve space behind
    // against traffic already closing on a stationary vehicle.
    bool ClearLanding(Vector3 point,Vector3 f){
        if(point.x< -5596||point.x>2346||point.z< -11546||point.z>12996)return false;
        if(StreetHit(new Hull(point,Yaw(f),1.38f,4.6f)))return false;
        foreach(var car in job.agents){
            if(car.cachedPosition.y<0)continue;
            var v=point-car.cachedPosition;
            float along=Vector3.Dot(v,car.cachedForward);
            if(Mathf.Abs(Vector3.Dot(v,Right(car.cachedForward)))<2.7f&&
                along> -5-HalfLength(car.kind)&&along<6+HalfLength(car.kind)+car.actual*2)return false;
        }
        return true;
    }
    // At a turn, the closest lane in front of the bumper can be a one-way
    // road leading back around the block. Prefer the remaining route.
    bool AlongRoute(Vector3 here,Vector3 point,Vector3 direction){
        var from=here;
        for(int i=0;i<s.route.Count;i++){
            var to=s.route[i];var line=to-from;
            float along=Vector3.Dot(point-from,line);
            if(along>0&&along<=line.sqrMagnitude&&Vector3.Dot(line.normalized,direction)>.9f&&
               (point-from-line*(along/line.sqrMagnitude)).sqrMagnitude<36)return true;
            if((to-here).sqrMagnitude>100*100)break;
            from=to;
        }
        return false;
    }
    bool Relocate(bool automatic){
        if(park||train||garage)return false;
        var here=Flat(s.p);var g=s.guidance;
        var forward=Q(s.yaw)*Vector3.forward;
        float score=float.MaxValue;Vector3 best=default,heading=default;
        System.Collections.Generic.List<Vector3> selected=null;
        var cell=Index(here);
        for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
            if(!tiles.TryGetValue(cell+new Vector2Int(x,z),out var tile))continue;
            foreach(var edge in tile.roads){
                var f=edge.Dir;
                bool reverse=!edge.one&&Vector3.Dot(f,forward)<0;
                if(reverse)f=-f;
                float angle=Vector3.Dot(forward,f);
                var start=reverse?edge.b:edge.a;var end=reverse?edge.a:edge.b;
                float lo=6+(reverse?edge.cutOut:edge.cutIn),hi=(end-start).magnitude-6-(reverse?edge.cutIn:edge.cutOut);
                if(hi<lo)continue;
                var origin=start+Right(f)*edge.outer;
                float center=Mathf.Clamp(Vector3.Dot(here-origin,f),lo,hi);
                if((here-origin-f*center).sqrMagnitude>75*75)continue;
                for(int i=0;i<=12;i++){
                    float at=center+(i%2==1?-1:1)*((i+1)/2)*5;
                    if(at<lo||at>hi)continue;
                    var p=origin+f*at;
                    float cost=(p-here).sqrMagnitude+(1-angle)*190;
                    // After two failed attempts, prefer a clear forward position
                    // beyond the obstruction on the same carriageway.
                    if(automatic&&g.attempts>2){
                        float advance=Vector3.Dot(p-here,forward);
                        cost+=advance<9?1250:0;
                        cost+=(1-angle)*600;
                        if(!AlongRoute(here,p,f))cost+=2500;
                    }
                    if(cost>=score||!ClearLanding(p,f))continue;
                    var path=s.destination>=0&&s.route.Count>0?Path(end,g.end):null;
                    if(path!=null&&(path.Count<2||(path[path.Count-1]-g.end).sqrMagnitude>1))continue;
                    score=cost;best=p;heading=f;selected=path;
                }
            }
        }
        if(score==float.MaxValue)return false;
        s.p=best+Vector3.up*.04f;s.yaw=Yaw(heading);
        s.speed=s.steer=s.chassis.sideSpeed=s.chassis.yawRate=s.held=0;
        s.pilotAcceleration=s.pilotRemainder=0;g.CancelAction();
        if(selected!=null)Navigate(s.destination,selected,automatic);
        else if(automatic)Navigate(-1);
        RefreshRoad(true);lastMapCount=-1;
        return true;
    }
    void RepairHere(){
        if(train||park||s.car!=0){SelectCar(s.car);return;}
        bool stranded=s.held>1||s.guidance.reversing||s.clock<s.guidance.contactUntil&&Mathf.Abs(s.speed)<.6f||s.damage.overturned||s.damage.rolling;
        if(stranded&&!Relocate(s.pilot)&&s.damage.overturned&&StreetHit(CarAt(s.p,s.yaw))){
            Tell("周围没有安全复位点");return;
        }
        RestoreBody();
        s.guidance.CancelAction();s.guidance.contactUntil=0;
        s.chassis=new Chassis();s.steer=0;Sync();
        Tell("车辆已修复");
    }
    // Follow the stopped queue to distinguish a crossing lock or a failed
    // pull-over from normal following and waiting at a signal.
    bool CrossingLock(Vector3 p,Vector3 f,float dt){
        var g=s.guidance;var lead=s.queuedBehind;
        if(lead==null||lead.actual>.15f||ApproachSpeed(lead.cachedPosition,lead.cachedForward,14)<13.9f){
            g.gridlock=0;return false;
        }
        // A failed pull-over can wedge the lead between a second row and the
        // player. Stop repeatedly requesting the same displacement.
        // The lead's own wait timer can reset while several rows inch against
        // each other. queueTime requires the same stopped, non-yielding lead
        // and a clear signal for both vehicles. Still check the queue ahead.
        bool blocked=s.queueTime>35||s.queueTime>10&&!lead.yielding&&lead.waiting>2.4f&&
                     lead.retreat<=.25f&&Mathf.Abs(Vector3.Dot(lead.cachedPosition-p,Right(f)))<1.96f;
        var head=lead;
        // Follow stopped traffic around a bend, stopping at the first gap.
        for(int depth=0;depth<7;depth++){
            var axis=head.cachedForward;
            Agent next=null;float nearest=12;
            if(ApproachSpeed(head.cachedPosition,axis,14)<13.9f){g.gridlock=0;return false;}
            foreach(var other in job.agents){
                if(other==head||other.cachedPosition.y<0||other.actual>.15f)continue;
                var d=other.cachedPosition-head.cachedPosition;
                float ahead=Vector3.Dot(d,axis),side=Mathf.Abs(Vector3.Dot(d,Right(axis)));
                if(ahead< -1||ahead>12||side>4.5f)continue;
                // Use the pilot's lane alignment here too. A shallow merge
                // can otherwise look like a continuation of the waiting line.
                if(Vector3.Dot(other.cachedForward,axis)<LaneAlignment){
                    if(ApproachSpeed(other.cachedPosition,other.cachedForward,14)>=13.9f)blocked=true;
                }else if(ahead>1&&ahead<nearest&&side<2.5f){
                    next=other;nearest=ahead;
                }
            }
            if(next==null){
                blocked|=head.conflictWait>4||head.waiting>4||depth==0&&s.queueTime>7&&!lead.yielding;
                if(g.stationary>35&&head.yielding)blocked=true;
                break;
            }
            head=next;
        }
        g.gridlock=blocked?g.gridlock+dt:0;
        if(g.gridlock>=4&&g.gridlock<4+dt&&lead.retreat<=0&&s.queueTime<7)lead.retreat=2.32f;
        return g.gridlock>7;
    }
    bool RecoveryStep(float dt){
        var g=s.guidance;
        if(!s.pilot||garage||park||s.parked||s.route.Count==0||s.backing)return false;
        var p=Flat(s.p);var f=Q(s.yaw)*Vector3.forward;
        if(g.reversing){
            var to=Vector3.MoveTowards(p,g.escape,1.35f*dt);
            var end=to+Vector3.up*.04f;
            if(s.clock<g.escapeUntil&&(to-g.escape).sqrMagnitude>.001f&&
               !Blocked(end,s.yaw,s.yaw,false,out _,out _,out _)&&RearClear(to,f,1.6f)){
                s.p=end;s.speed=-1.35f;return true;
            }
            g.reversing=false;s.speed=0;s.held=0;g.stalled=0;g.contactUntil=0;
            s.pilotRemainder=s.pilotAcceleration=0;
            int tries=g.attempts;
            if(s.destination>=0)Replan(true);
            else Navigate(-1);
            g.attempts=tries;g.progress=Flat(s.p);return true;
        }
        if((p-g.progress).sqrMagnitude>10*10){g.progress=p;g.attempts=0;g.stalled=g.stationary=0;}
        // Small back-and-forth movements in a blocked merge can restart
        // individual contact timers. Track net progress across the whole queue.
        if(ApproachSpeed(p,f,14)<13.9f)g.stationary=0;
        else g.stationary+=dt;
        // A glancing collision can leave nonzero wheel speed while the swept
        // body stays pinned. Trust sustained contact only until it moves 50 cm.
        if(s.clock<g.retry||(Mathf.Abs(s.speed)>.55f&&s.held<.1f)||ApproachSpeed(p,f,14)<1){
            g.gridlock=g.stalled=0;return false;
        }
        // A predicted conflict can hold a lane change before contact. If the
        // gap stays closed and there is no signal or queue to wait for,
        // abandon the pass and follow a new route from the current lane.
        if(s.passNodes>0&&s.queuedBehind==null&&s.held==0&&Mathf.Abs(s.speed)<.1f&&
            ApproachSpeed(p,f,14)>=13.9f){
            g.stalled+=dt;
            if(g.stalled>=3){
                g.stalled=0;
                if(s.destination<0)Navigate(-1);
                if(s.destination<0?s.pilot:Replan(true)){
                    s.passTimer=s.clock+6;
                    if(s.turns.direction!=0)s.turns.Toggle(s.turns.direction);
                    return true;
                }
            }
            return false;
        }
        bool locked=CrossingLock(p,f,dt);
        if(g.stationary>35&&s.held>.01f&&s.queuedBehind==null)locked=true;
        if(!locked&&(s.queuedBehind!=null&&s.held<.2f||s.held<.1f&&s.clock>=g.contactUntil)){
            g.stalled=0;return false;
        }
        g.stalled+=dt;
        if(g.stalled<2.4f)return false;
        g.stalled=0;g.attempts++;
        if(g.attempts>2){
            if(Relocate(true)){Tell("已回到安全车道，继续导航");return true;}
            s.speed=0;g.retry=s.clock+1;Tell("等待安全车道");return true;
        }
        float distance=2.5f+g.attempts;
        for(int side=0;side<3;side++){
            var to=p-f*distance+Right(f)*(side==0?0:side==1?.8f:-.8f);
            if(!RearClear(p,f,distance)||Blocked(to+Vector3.up*.04f,s.yaw,s.yaw,false,out _,out _,out _))continue;
            g.escape=to;g.reversing=true;g.escapeUntil=s.clock+4;
            s.speed=s.pilotAcceleration=0;Tell("自动脱困  ·  倒车调整");return true;
        }
        s.speed=0;g.retry=s.clock+.5f;return true;
    }
    bool RearClear(Vector3 p,Vector3 forward,float distance){
        foreach(var c in job.agents){
            if(c.cachedPosition.y<0)continue;
            var v=p-c.cachedPosition;
            float d=Vector3.Dot(v,forward);
            if(d>0&&d<distance+3+HalfLength(c.kind)+Mathf.Max(0,c.actual*Vector3.Dot(c.cachedForward,forward))*1.7f&&
                Mathf.Abs(Vector3.Dot(v,Right(forward)))<2.45f)return false;
        }
        return true;
    }
}
