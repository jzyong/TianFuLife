using UnityEngine;

public partial class Chengdu {
    const float LaneAlignment=.86f;
    static bool ManagedApproach(Vector3 p)=>(p-Junction).sqrMagnitude<215*215||(p-Interchange).sqrMagnitude<215*215;
    // Speeds in m/s. Look through short map edges rather than braking at each node.
    float RouteSpeed(Vector3 pos,Vector3 direction,float cap,float dt){
        float target=Mathf.Min(cap,s.backing?2:cap*(1-.65f*s.damage.loss));
        float horizon=Mathf.Max(63,s.speed*s.speed/4.6f+Mathf.Abs(s.speed)*.6f+8);
        Vector3 from=pos,previous=direction;
        float distance=0;
        for(int i=0;i<s.route.Count&&distance<horizon;i++){
            Vector3 edge=s.route[i]-from;
            float length=edge.magnitude;
            bool stop=i==s.route.Count-1||s.backing;
            if(length>.001f){
                Vector3 f=edge/length;
                if(i>0){
                    float dot=Vector3.Dot(previous,f);
                    if(dot<.9986f){
                        // Approximate radius from the local chord and turn angle.
                        // Cap the chord on long, sharp, unrounded graph joins.
                        float span=Mathf.Clamp(length,ManagedApproach(from)?1.65f:.55f,6);
                        // Small map kinks on a straight are not tight bends.
                        // Use a longer support chord, limited to gentle joins.
                        if(dot>.99f&&i+1<s.route.Count){
                            float next=Vector3.Dot((s.route[i+1]-s.route[i]).normalized,previous);
                            if(next>.99f)span=Mathf.Max(span,18);
                        }
                        float radius=span/Mathf.Sqrt(2*(1-dot));
                        float corner=dot<-.3f?1.35f:Mathf.Sqrt((Wet?2.1f:2.85f)*radius);
                        target=Mathf.Min(target,Mathf.Sqrt(corner*corner+4.6f*distance));
                    }
                }
                previous=f;distance+=length;
            }
            if(stop){
                target=Mathf.Min(target,Mathf.Sqrt(4.6f*distance));
                break;
            }
            from=s.route[i];
        }
        if(park||garage||s.backing){s.queueTime=0;s.queuedBehind=null;return target;}
        target=ApproachSpeed(pos,direction,target,s.speed);
        // Same-lane following. A crossing car is handled by the junction reservation
        // and swept contact test, not mistaken for a slow lead vehicle.
        float unimpeded=target,nearest=float.PositiveInfinity;
        Agent waiting=null;
        foreach(var a in job.agents){
            if(a.cachedPosition.y<0||Vector3.Dot(a.cachedForward,direction)<LaneAlignment)continue;
            var delta=Flat(a.cachedPosition)-pos;
            float ahead=Vector3.Dot(delta,direction);
            if(ahead<0||ahead>horizon||Mathf.Abs(Vector3.Dot(delta,Right(direction)))>1.96f)continue;
            float gap=Mathf.Max(0,ahead-(s.car==0?3.96f:4.81f)-HalfLength(a.kind));
            float lead=Mathf.Max(0,a.actual);
            if(lead<.12f&&gap<1.35f&&ahead<nearest){waiting=a;nearest=ahead;}
            target=Mathf.Min(target,Mathf.Min(Mathf.Sqrt(lead*lead+5.8f*gap),(gap+.65f*lead)/1.9f));
        }
        // YieldDistance can otherwise hold both cars indefinitely on a blocked
        // graph edge. Only request a pull-over after both vehicles have stopped.
        if(waiting!=s.queuedBehind){s.queuedBehind=waiting;s.queueTime=0;}
        bool queue=waiting!=null&&Mathf.Abs(s.speed)<.2f&&unimpeded>.3f;
        if(queue){
            queue=ApproachSpeed(pos,direction,14)>=14&&ApproachSpeed(waiting.cachedPosition,waiting.cachedForward,14)>=14;
        }
        s.queueTime=queue?s.queueTime+dt:0;
        if(s.queueTime>2.75f&&s.queueTime<2.75f+dt&&!waiting.yielding&&waiting.retreat<=.25f)
            waiting.retreat=2.32f;
        // A normal queue must not disappear after an arbitrary timeout.
        if(waiting!=null&&waiting.yielding)s.queueTime=0;
        return target;
    }
    // A glancing impact can slide the centre past a short curve sample.
    // Rejoin the following edge only inside its corridor. Never skip a
    // gear change, parking manoeuvre, lane change or final destination.
    void RecoverPilot(Vector3 pos){
        if(garage||park||s.backing||s.passNodes>0||s.route.Count<3||
           s.parking&&(pos-s.bay).sqrMagnitude<16*16)return;
        var missed=pos-s.route[0];var run=s.route[1]-s.route[0];
        float projection=Vector3.Dot(missed,run);
        if(missed.sqrMagnitude>2.5f*2.5f||projection<=0||projection>=run.sqrMagnitude||
           Mathf.Abs(Vector3.Dot(missed,Right(run)))>1.2f)return;
        s.route.RemoveAt(0);s.pilotRemainder=0;
    }
    void PilotStep(ref Vector3 pos,float dt,float initial,float max,out bool reached){
        var delta=s.route[0]-pos;
        float dist=delta.magnitude;
        float heading=dist<.001f?s.yaw:Yaw(delta)+(s.backing?180:0);
        // Follow a short forward chord spanning the next sample. Keep the
        // wheel path and gear changes exact at parking and passing nodes.
        bool follow=!garage&&!s.backing&&s.passNodes==0&&s.route.Count>1&&
            (!s.parking||(pos-s.bay).sqrMagnitude>144);
        if(follow){
            float preview=Mathf.Clamp(Mathf.Abs(initial)*.28f,1.15f,3.6f);
            var aim=s.route[0];float span=dist;
            for(int i=1;i<s.route.Count&&span<preview&&i<8;i++){
                var step=s.route[i]-aim;
                if(Vector3.Dot(step,delta)<0)break;
                aim+=Vector3.ClampMagnitude(step,preview-span);
                span+=step.magnitude;
            }
            if((aim-pos).sqrMagnitude>.0001f)heading=Yaw(aim-pos);
        }
        float diff=Mathf.DeltaAngle(s.yaw,heading);
        float goal=RouteSpeed(pos,delta.normalized,max,dt);
        if(Mathf.Abs(diff)>45)goal=Mathf.Min(goal,Mathf.Lerp(3,1,Mathf.InverseLerp(45,90,Mathf.Abs(diff))));
        if(s.passNodes>0){
            // Do not turn into a newly occupied lane while executing a planned pass.
            var path=pos;
            for(int k=0;k<Mathf.Min(s.passNodes,6);k++){
                var leg=s.route[k]-path;
                if((path-pos).sqrMagnitude>144)break;
                var sample=path+Vector3.ClampMagnitude(leg,Mathf.Max(0,12-(path-pos).magnitude));
                var shape=CarAt(sample,Yaw(leg));
                foreach(var a in job.agents){
                    if(a.cachedPosition.y<0)continue;
                    float t=(sample-pos).magnitude/Mathf.Max(3,s.speed);
                    if(shape.Hits(TrafficHull(a,a.cachedPosition+a.cachedForward*a.actual*t,Yaw(a.cachedForward))))goal=0;
                }
                path=sample;
            }
        }
        if(s.backing)goal=-goal;
        // A bounded rate of change in acceleration smooths transitions across
        // the braking envelope without delaying a required stop.
        float error=goal-initial;
        float desired=Mathf.Clamp(error*(Mathf.Abs(goal)<4?10:4),-4.8f,initial<0?4.8f:2.95f);
        float jerk=Mathf.Abs(goal)<Mathf.Abs(initial)?19:10;
        s.pilotAcceleration=Mathf.MoveTowards(s.pilotAcceleration,desired,jerk*dt);
        s.speed=initial+s.pilotAcceleration*dt;
        if(error*(goal-s.speed)<=0){s.speed=goal;s.pilotAcceleration=0;}
        s.steer=Mathf.MoveTowards(s.steer,Mathf.Clamp(diff/30,-1,1),dt*3.8f);
        if(dist>.001f){
            float rate=follow?Mathf.Clamp(Mathf.Abs(diff)*14f,0,85):120;
            s.yaw=Mathf.MoveTowardsAngle(s.yaw,heading,dt*rate);
        }
        bool stopping=s.backing||s.route.Count==1;
        // Do not advance along a forward edge until the reverse shift is complete.
        float travel=Mathf.Max(0,(initial+s.speed)*.5f*(s.backing?-1:1))*dt;
        travel+=s.pilotRemainder;
        s.pilotRemainder=stopping?0:Mathf.Max(0,travel-dist);
        pos=Vector3.MoveTowards(pos,s.route[0],travel);
        reached=dist<=travel+.0005f&&(!stopping||Mathf.Abs(s.speed)<.075f);
        if(reached){
            pos=s.route[0];
            if(stopping){s.speed=0;s.pilotAcceleration=0;}
        }
        if(s.car==0)s.chassis.Pilot(s,dt,initial);
    }
}
