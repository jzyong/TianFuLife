using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    // The committed endpoint is independent of the editable map pin.
    sealed class Guidance {
        public Vector3 anchor, end;
        public float stationary,gridlock, offCourse, retry, stalled, contactUntil, escapeUntil;
        public int attempts,passSign=1;
        public bool reversing;
        public Vector3 escape, progress;
        public void CancelAction(){
            reversing=false; stationary=gridlock=stalled=escapeUntil=0; attempts=0;
        }
    }
    void TakeWheel(){
        s.pilot=s.backing=false;
        s.guidance.CancelAction();
        s.held=s.pilotRemainder=s.pilotAcceleration=s.queueTime=0;
        s.queuedBehind=null;
        if(s.passNodes>0){
            int count=Mathf.Min(s.passNodes,s.route.Count);
            if(count<s.route.Count)s.route.RemoveRange(0,count);
            s.guidance.anchor=Flat(s.p);
            s.passNodes=0;
            if(s.turns.direction!=0)s.turns.Toggle(s.turns.direction);
        }
        s.chassis.sideSpeed=s.chassis.yawRate=0;
        if(s.destination<0)s.route.Clear();
        lastMapCount=-1;
    }
    bool ResumeGuidance(){
        if(s.destination<0||s.parked){Navigate(-1);return s.pilot;}
        if(s.route.Count==0)return Replan(true);
        if(s.guidance.offCourse>.3f&&!Replan(false))return false;
        s.pilot=true;s.parked=false;s.pilotAcceleration=s.pilotRemainder=0;
        s.backing=(garage&&s.route[0].z<2&&s.p.z>2&&s.p.x>18)||
            (!garage&&s.parking&&(s.route[0]-s.aisle).sqrMagnitude<.1f&&
            Vector3.Dot(s.route[0]-Flat(s.p),Q(s.yaw)*Vector3.forward)<0);
        return true;
    }
    Vector3 ForwardNode(Vector3 pos){
        if(ExitingCourt(pos))return GateNode;
        var f=Q(s.yaw)*Vector3.forward;
        var edge=NearestStreet(pos,f);
        if(edge==null)return Nearest(pos);
        return edge.one||Vector3.Dot(f,edge.Dir)>=0?edge.b:edge.a;
    }
    bool Replan(bool pilot){
        var g=s.guidance;
        if(s.destination<0||park)return false;
        var p=Flat(s.p);
        var path=Path(ForwardNode(p),g.end);
        if(path.Count<2&&!ExitingCourt(p))path=Path(Nearest(p),g.end);
        if(path.Count==0||(path[path.Count-1]-g.end).sqrMagnitude>1||
            path.Count==1&&s.destination!=0){
            g.retry=s.clock+3;
            Tell("暂时无法改道，保留原目的地");
            return false;
        }
        Navigate(s.destination,path, pilot);
        g.offCourse=0;g.retry=s.clock+1.5f;
        return true;
    }
    // Track progress on the polyline, including sparse edges hundreds of metres long.
    void ManualGuide(float dt){
        if(s.destination<0||s.route.Count==0||s.pilot||park||train)return;
        var g=s.guidance;var p=Flat(s.p);float best=float.PositiveInfinity;
        int passed=0;var a=g.anchor;
        for(int k=0;k<Mathf.Min(14,s.route.Count);k++){
            var b=s.route[k];var d=b-a;float len=d.sqrMagnitude;
            float t=len<.0001f?1:Mathf.Clamp01(Vector3.Dot(p-a,d)/len);
            float gap=(p-(a+t*d)).sqrMagnitude;
            if(gap<best){best=gap;passed=k;}
            if((p-b).sqrMagnitude<3.24f){passed=k+1;best=0;}
            if(k>0&&(b-p).sqrMagnitude>140*140)break;
            a=b;
        }
        if(passed>0&&best<64){
            g.anchor=s.route[passed-1];s.route.RemoveRange(0,passed);lastMapCount=-1;
            if(s.route.Count==0){Tell("已到达目的地");return;}
        }
        var line=s.route[0]-g.anchor;
        bool wrong=s.speed>3&&Vector3.Dot(line.normalized,Q(s.yaw)*Vector3.forward)<-.55f;
        g.offCourse=!garage&&(best>12*12||wrong)?g.offCourse+dt:0;
        if(g.offCourse>.85f&&s.clock>=g.retry)Replan(false);
    }
}
