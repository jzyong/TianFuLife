using UnityEngine;

public partial class Chengdu {
    // The trail remains authoritative on stairs, bridges and through doorways.
    // Leave it only when the two walkers have a clear, level path to each other.
    bool preferSide=true;
    float formationDelay,checkAgain,frameTogether;
    int flank;
    Vector3 checkedHeading;

    void ResetFormation(){
        flank=0;formationDelay=checkAgain=frameTogether=0;
    }
    void ChangeFormation(){
        preferSide=!preferSide;
        formationDelay=checkAgain=0;
        Tell(preferSide?"开阔处并肩走":"沿脚印跟随");
    }

    bool FlatPass(Vector3 p,bool pedestrian){
        if(footBelow||partnerBelow||foot.y>.16f||InLibrary(p)||Lower(foot,p,false))return false;
        if(p.z>7100&&p.z<7560&&DeckHeight(p,foot.y,out _))return false;
        if(pedestrian&&roadSurface.Hits(Foot(p)))return false;
        p.y=WalkingHeight(p,false);
        return Mathf.Abs(p.y-foot.y)<(pedestrian?.05f:.12f)&&CanStand(p,false);
    }
    bool OpenStrip(Vector3 heading,int side){
        var lateral=Right(heading)*(.89f*side);
        // Check a body width across the strip, including the approach to
        // the next metre. Area checks are amortised, actual steps never are.
        for(int j=0;j<4;j++){
            var row=foot+heading*(.46f*j-.29f);
            if(!FlatPass(row+lateral,true)||!FlatPass(row+.5f*lateral,true))return false;
        }
        return true;
    }
    bool Alongside(float dt,Vector3 moved){
        if(footBelow||partnerBelow||foot.y>.16f||partner.y>.16f||
           Flat(foot-partner).sqrMagnitude>1.58f*1.58f||trail.Count>13){
            formationDelay=checkAgain=0;flank=0;return false;
        }
        var offset=Flat(partner-foot);
        float gap=offset.magnitude;
        var forward=moved.normalized;
        float speed=moved.magnitude/dt;
        bool yielding=gap<.74f&&speed>.15f&&Vector3.Dot(offset,forward)>0;
        bool stroll=preferSide&&speed>.42f&&speed<1.94f&&inputStep.sqrMagnitude<3.8f&&
                   !roadSurface.Hits(Foot(foot))&&Flat(s.p-foot).sqrMagnitude>10;
        formationDelay=stroll?formationDelay+dt:0;
        checkAgain-=dt;
        if(!yielding&&(!stroll||formationDelay<.36f)){
            if(speed>.42f&&!stroll)flank=0;
            checkAgain=0;return false;
        }
        var right=Right(forward);
        float lateral=Vector3.Dot(offset,right);
        int preferred=Mathf.Abs(lateral)>.18f?(lateral>0?1:-1):flank==0?1:flank;
        if(!yielding&&(checkAgain<=0||Vector3.Dot(checkedHeading,forward)<.97f)){
            checkAgain=.11f;checkedHeading=forward;
            // Avoid switching across the leader at every tree. Fall back
            // to the trail until we are behind them again.
            flank=OpenStrip(forward,preferred)?preferred:
                Mathf.Abs(lateral)<.24f&&OpenStrip(forward,-preferred)?-preferred:0;
        }
        if(!yielding&&flank==0)return false;
        if(!FlatPass(foot+offset*.5f,false)||!FlatPass(foot+offset*.8f,false))return false;
        int side=yielding?preferred:flank;
        // Walk an arc around the leader instead of cutting across their feet.
        float angle=Mathf.Atan2(lateral*side,Vector3.Dot(offset,-forward));
        float target=Mathf.MoveTowards(angle,1.31f,dt*(yielding?3.6f:1.95f));
        var aim=right*(side*Mathf.Sin(target))-forward*Mathf.Cos(target);
        var next=Vector3.MoveTowards(offset,aim*.92f,(yielding?4.32f:2.91f)*dt);
        var point=foot+next;
        if(!FlatPass(point,!yielding)){
            flank=0;checkAgain=0;return false;
        }
        point.y=WalkingHeight(point,false);
        partner=point;
        trail.Clear();trail.Add((foot,false));
        return true;
    }
}
