using UnityEngine;

public partial class Chengdu {
    // Both people keep their identity while moving to a pair of cushions.
    // The standing marks remain clear of the riser, so standing up restores
    // the same collision rules and follow trail as normal walking.
    bool seated;
    int seatSite=-1;
    float seatHeading;
    float seatProgress;
    readonly Vector3[] approachMark=new Vector3[2],seatMark=new Vector3[2];
    readonly float[] arriveYaw=new float[2];
    bool AtForum(){
        if(footBelow||!InLibrary(foot))return false;
        var p=RoomSpace(foot);var q=RoomSpace(partner);
        return p.x>2.44f&&p.x<9.61f&&p.z>=10.54f&&p.z<12.18f&&q.z>9.26f&&q.z<12.2f&&q.x>1.2f&&q.x<10.85f;
    }
    bool TakeSeat(){
        if(seated){seated=false;return true;}
        if(seatProgress>0)return true;
        seatSite=NearbyBench();
        if(seatSite<0&&!AtForum())return false;
        var seat=seatSite<0?default:SeatAt(seatSite);
        seatHeading=seatSite<0?Yaw(BookAxis)+180:Yaw(seat.f);
        var p=RoomSpace(foot);var q=RoomSpace(partner);
        bool leadLeft=seatSite<0?p.x<q.x:Vector3.Dot(foot-partner,seat.r)<0;
        int left=Mathf.Clamp(Mathf.RoundToInt(((p.x+q.x)*.5f-3.88f)/1.42f),0,3);
        for(int i=0;i<2;i++){
            bool lead=(i==1)==walkKid;
            approachMark[i]=lead?foot:partner;
            arriveYaw[i]=lead?walkYaw:companionYaw;
            seatMark[i]=seatSite>=0?seat.p+seat.f*.75f+seat.r*(lead==leadLeft?-.54f:.54f):BookPoint(3.17f+(left+(lead==leadLeft?0:1))*1.42f,ReadingFloor,11.65f);
        }
        seated=true;
        footVelocity=inputStep=Vector3.zero;
        stride=companionStride=stairOffset=0;
        lookYaw=seatHeading+(eyes?0:-168);lookPitch=eyes?3:7;
        cameraArm=-1;footZoom=3.42f;shoulder=0;
        return true;
    }
    void SeatTick(float dt){
        float prev=seatProgress;
        seatProgress=Mathf.MoveTowards(prev,seated?1:0,dt*.64f);
        float t=Mathf.SmoothStep(0,1,Mathf.Min(1,seatProgress/.58f));
        float sit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.58f,1,seatProgress));
        float angle=seatHeading;
        for(int i=0;i<2;i++){
            var path=seatMark[i]-approachMark[i];
            float dist=Flat(path).magnitude;
            var p=Vector3.Lerp(approachMark[i],seatMark[i],t);
            float a=dist>.15f?Yaw(path):angle;
            var yaw=Mathf.LerpAngle(Mathf.LerpAngle(arriveYaw[i],a,Mathf.Clamp01(t*5)),angle,Mathf.Clamp01((t-.53f)*2.13f));
            float gait=Mathf.Sin(t*Mathf.PI)*Mathf.Min(1,dist);
            if(sit>0)walkers[i].Sit(p,angle,sit,s.clock);
            else walkers[i].Pose(p,yaw,t*dist/.51f,gait,s.clock);
            if((i==1)==walkKid){foot=p;walkYaw=yaw;}
            else{partner=p;companionYaw=yaw;}
        }
        if(seatProgress==0){trail.Clear();trail.Add((foot,footBelow));cameraArm=-1;}
    }
}
