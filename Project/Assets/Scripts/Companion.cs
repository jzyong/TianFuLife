using System.Collections.Generic;
using UnityEngine;
public partial class Chengdu {
    // Both people keep their own position. Track the leader's actual path
    // through narrow doors, ramps and stacked bridge decks rather than
    // interpolating through a wall toward the latest player position.
    Walker buddy=>walkers[walkKid?0:1];
    Vector3 partner;
    bool partnerBelow;
    float companionYaw,companionPhase,companionStride;
    readonly List<(Vector3 p,bool below)> trail=new(96);
    bool PairSpace(Vector3 lead,out Vector3 second){
        var back=Q(s.yaw)*Vector3.back;
        foreach(float d in new[]{1.02f,-.91f,.76f,-.7f}){
            second=lead+back*d;second.y=WalkingHeight(second,garage);
            if(CanStand(second,garage))return true;
        }
        second=default;return false;
    }
    void StartPair(bool kid,Vector3 second){
        BeginOuting();
        ResetFormation();jog=companionJog=0;buddyOccluded=false;walkKid=kid;partner=second;partnerBelow=footBelow;
        for(int k=0;k<2;k++){
            walkers[k]??=new Walker(this,k==1);
            walkers[k].root.gameObject.SetActive(true);walkers[k].Visible(true);
        }
        lin.gameObject.SetActive(false);xiao.gameObject.SetActive(false);
        companionYaw=walkYaw;companionPhase=companionStride=0;
        trail.Clear();trail.Add((foot,footBelow));
        avatar.Pose(foot,walkYaw,walkPhase,stride,s.clock);
        buddy.Pose(partner,companionYaw,0,0,s.clock);
    }
    void EndPair(){
        if(StationRiding)StopStationLift();
        if(InsideMetro)CloseConcourse();
        EndDrinks();
        footsteps.Clear();returnIndex=-1;lastMapCount=-1;
        spotting=false;ResetLift();CancelTour();tourDone=false;gardenGuide=0;riding=false;seated=false;seatProgress=0;walking=false;WalkCursor();trail.Clear();inputStep=footVelocity=Vector3.zero;
        foreach(var person in walkers)person?.root.gameObject.SetActive(false);
        lin.gameObject.SetActive(true);xiao.gameObject.SetActive(true);
    }
    void Dress(bool kid){
        if(kid==walkKid||!walking)return;
        flank=-flank;checkAgain=0;buddyOccluded=false;
        (jog,companionJog)=(companionJog,jog);
        trail.Reverse();trail.Add((partner,partnerBelow));
        (foot,partner)=(partner,foot);(footBelow,partnerBelow)=(partnerBelow,footBelow);
        (walkYaw,companionYaw)=(companionYaw,walkYaw);
        (walkPhase,companionPhase)=(companionPhase,walkPhase);
        (stride,companionStride)=(companionStride,stride);
        walkKid=kid;footVelocity=inputStep=Vector3.zero;cameraArm=-1;stairOffset=0;
        avatar.Visible(!eyes);buddy.Visible(true);if(riding)RideLook();
    }
    // Slide resolves X and Z separately. Two valid samples a few centimetres
    // apart can therefore clip a corner if the follower takes the chord.
    bool RoundFootstep(Vector3 target,bool below){
        if(partnerBelow!=below||Mathf.Abs(partner.y-target.y)>.12f||
           Flat(target-partner).sqrMagnitude>.32f*.32f)return false;
        bool Clear(Vector3 a,Vector3 b){
            int n=Mathf.CeilToInt(Vector3.Distance(a,b)/.015f);
            for(int j=1;j<=n;j++){
                var p=Vector3.Lerp(a,b,(float)j/n);
                p.y=WalkingHeight(p,below);
                if(Mathf.Abs(p.y-partner.y)>.12f||!CanStand(p,below))return false;
            }
            return true;
        }
        bool Via(Vector3 p){
            if(Flat(p-partner).sqrMagnitude<.0001f||Flat(p-target).sqrMagnitude<.0001f||
               !Clear(partner,p)||!Clear(p,target))return false;
            p.y=WalkingHeight(p,below);trail.Insert(0,(p,below));return true;
        }
        if(Via(P(target.x,partner.y,partner.z))||Via(P(partner.x,partner.y,target.z)))return true;
        var side=Right(target-partner)*.047f;
        var mid=(partner+target)*.5f;
        return Via(mid+side)||Via(mid-side);
    }
    void FollowTrail(float dt){
        if(trail.Count==0||(trail[^1].p-foot).sqrMagnitude>.13f*.13f)trail.Add((foot,footBelow));
        // Ignore a loop ending beside us. A tall deck above us is not nearby.
        float gap=(partner-foot).magnitude;
        if(gap<.87f&&partnerBelow==footBelow){trail.Clear();trail.Add((foot,footBelow));}
        // Close up on the landing so a leader stopping at the tactile
        // strip doesn't strand the companion at the lip of the kerb.
        bool LandingOf(Vector3 centre,Vector3 axis){
            var v=foot-centre;
            if(v.sqrMagnitude>45||Mathf.Abs(Vector3.Dot(v,axis))>1.92f)return false;
            float x=Mathf.Abs(Vector3.Dot(v,Right(axis)));
            return x>4.56f&&x<6.35f;
        }
        bool landing=!footBelow&&!partnerBelow&&
            (schoolRoad!=null&&LandingOf(SchoolCrossing,schoolRoad.Dir)||LandingOf(LexueNode-LexueForward*11.05f,LexueForward));
        float spacing=landing?.66f:.91f;
        float budget=Mathf.Min(4.38f,Mathf.Max(0,(gap-spacing+.05f)*4.7f)+footVelocity.magnitude)*dt;
        if(trail.Count<10)budget=Mathf.Min(budget,Mathf.Max(0,gap-spacing));
        bool bent=false;
        while(budget>.0001f&&trail.Count>0){
            var target=trail[0];float length=Flat(target.p-partner).magnitude;
            if(length<.001f){trail.RemoveAt(0);continue;}
            var next=Vector3.MoveTowards(Flat(partner),Flat(target.p),budget);
            bool below=target.below;
            if(!below&&RingStep(partner,ref next)){
                if(next==partner)break;
            }else if(!below&&next.z>7100&&next.z<7560&&DeckHeight(next,partner.y,out var level))next.y=level;
            else {
                next.y=WalkingHeight(next,below);
                if(!CanStand(next,below)){
                    if(bent||!RoundFootstep(target.p,below))break;
                    bent=true;continue;
                }
            }
            if(Mathf.Abs(next.y-partner.y)>.24f)break;
            partner=next;partnerBelow=below;
            if(length<=budget)trail.RemoveAt(0);
            budget-=length;
        }
    }
    void FollowLeader(float dt,Vector3 moved){
        var old=partner;
        bool side=Alongside(dt,moved);
        if(!side)FollowTrail(dt);
        float lateral=Mathf.Abs(Vector3.Dot(Flat(partner-foot),Q(walkYaw)*Vector3.right));
        float framing=lateral>.49f&&(side||moved.sqrMagnitude<.00001f)&&Flat(partner-foot).sqrMagnitude<1.7f?1:0;
        frameTogether=Mathf.MoveTowards(frameTogether,framing,dt*2);
        float distance=Flat(partner-old).magnitude;
        if(distance>.0001f)companionYaw=Mathf.MoveTowardsAngle(companionYaw,Yaw(partner-old),dt*475);
        else if(AtCoffee(foot)&&AtCoffee(partner))
            companionYaw=Mathf.MoveTowardsAngle(companionYaw,Yaw(CoffeePoint(0,0,0)-partner),dt*315);
        float scale=walkKid?1:.735f;
        companionStride=Mathf.MoveTowards(companionStride,distance>.0001f?Mathf.Min(1,.62f+distance/(dt*scale)*.135f):0,dt*8);
        companionJog=Mathf.MoveTowards(companionJog,Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.05f,3.23f,distance/(dt*scale))),dt*4.5f);
        companionPhase=Mathf.Repeat(companionPhase+distance/(scale*Walker.StepLength(companionJog)*Mathf.Max(.5f,companionStride)),2);
        buddy.Pose(partner,companionYaw,companionPhase,companionStride,s.clock,companionJog);
        float turn=Mathf.DeltaAngle(companionYaw,Yaw(foot-partner));
        float interest=frameTogether*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.51f,.87f,Mathf.Sin(s.clock*1.27f)));
        buddy.Glance(Mathf.Clamp(turn,-38,38)*interest,(walkKid?13:-14)*interest,dt);
    }
}
