using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    static readonly string[] Outings={"自由活动","环道竞速","公路冲刺","步道赛跑","合作寻宝"};
    const int TrackLayer=24,CityActorLayer=25;
    int eventKind,lapGoal,finished,courseLength;
    float eventTime,inviteTime,resultsTime;
    bool pendingInvite;
    LocalPlayer inviter;
    Transform course,ring;
    readonly List<LocalPlayer> group=new();
    readonly List<Vector3> marks=new();
    readonly List<Transform> tokens=new();
    readonly HashSet<int> found=new();
    Vector3 sprintStart,sprintAxis;
    static void LayerTree(Transform root,int layer){
        foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=layer;
    }
    bool Runner(LocalPlayer p)=>eventKind==3&&!pendingInvite&&group.Contains(p);
    bool RaceHold(LocalPlayer p)=>group.Contains(p)&&!pendingInvite&&(eventTime<0||p.place>0);
    bool Competing(LocalPlayer p)=>group.Contains(p)&&!pendingInvite;
    void Invite(LocalPlayer p,int kind){
        if(eventKind!=0){p.Note("已有活动进行中");return;}
        if(p.Busy||p.driving&&p.car.basement){p.Note("请先回到室外自由活动");return;}
        if(players.Count<2&&kind!=4){p.Note("至少需要两人参加");return;}
        eventKind=kind;lapGoal=kind==1?p.laps:1;inviter=p;
        group.Add(p);p.menu=p.chart=false;inviteTime=15;pendingInvite=true;
        foreach(var q in players)q.declined=false;
        if(players.Count==1)BeginActivity();
    }
    void Reply(LocalPlayer p,bool accept){
        if(!accept){p.declined=true;return;}
        if(p.Busy||p.driving&&p.car.basement){p.Note("请先结束活动或驶出地库");return;}
        group.Add(p);p.menu=p.chart=false;
        if(group.Count==players.Count)BeginActivity();
    }
    void BeginActivity(){
        if(group.Count<2&&players.Count>1){EndActivity();return;}
        pendingInvite=false;eventTime=-3;resultsTime=0;finished=0;
        course=Root(Outings[eventKind],session);
        if(eventKind==1){
            if(!ring){
                ring=Root("天府环道");Playground(ring,true);
                for(int corner=0;corner<4;corner++){
                    var center=new[]{XZ(10000,65),XZ(10065,65),XZ(10065,-65),XZ(10000,-65)}[corner];
                    for(int k=0;k<7;k++){
                        var f=Q(corner*90-90+k*15)*Vector3.forward;
                        Part(ring,k%2==0?"eb6346":"fff0cc",center+f*6.5f+Vector3.up*.48f,P(1.72f,.91f,.36f),Yaw(f));
                    }
                }
                LayerTree(ring,TrackLayer);
            }
            ring.gameObject.SetActive(true);
            marks.AddRange(new[]{XZ(10000,53),XZ(10013,65),XZ(10052,65),XZ(10065,52),
                XZ(10065,-52),XZ(10052,-65),XZ(10013,-65),XZ(10000,-52),XZ(10000,0)});
        }else if(eventKind==2){
            // The 1.53 km northbound carriageway on Zizhou Avenue.
            sprintAxis=(XZ(-1647.58f,2184.01f)-XZ(-1642.50f,651.46f)).normalized;
            sprintStart=XZ(-1642.5f,651.46f)+sprintAxis*80;
            for(int i=1;i<=9;i++)marks.Add(sprintStart+sprintAxis*(i*150));
            // A private race surface follows the existing arterial exactly.
            // Avoid exposing traffic, checkpoints or markings to the city.
            float heading=Yaw(sprintAxis);
            var road=sprintStart+sprintAxis*675;
            Part(course,"414650",road+Vector3.up*.03f,P(11.55f,.012f,1490),heading);
            for(int side=-1;side<=1;side+=2){
                var edge=road+Right(sprintAxis)*(side*5.4f);
                Part(course,"fff4cb",edge+Vector3.up*.04f,P(.15f,.005f,1490),heading);
                Part(course,"5a6575",edge+Vector3.up*.43f,P(.17f,.42f,1490),heading);
            }
            for(int i=-5;i<142;i++)Part(course,"fcfbef",sprintStart+sprintAxis*(i*10)+Vector3.up*.04f,P(.13f,.005f,4),heading);
        }else if(eventKind==3){
            marks.AddRange(new[]{XZ(-24.7f,39),XZ(-23.2f,44),XZ(-22,50),Pad(0,0,-2.7f)});
        }else{
            marks.AddRange(new[]{XZ(-25,35),XZ(-23.8f,43),Pad(4,0,-3),Pad(-4,0,3),Pad(.6f,0,4.3f)});
        }
        courseLength=marks.Count;
        for(int i=0;i<courseLength;i++){
            var target=Root("Gate "+i,course);target.position=marks[i];tokens.Add(target);
            if(eventKind==4){
                Part(target,"ffbf46!",P(0,.95f,0),P(.36f,.36f,.36f)).localRotation=Quaternion.Euler(45,35,45);
                Part(target,"56e8dd!",P(0,.41f,0),P(.46f,.05f,.46f),0,false,PrimitiveType.Cylinder);
                continue;
            }
            target.rotation=Q(Yaw(GateAxis(i)));
            float w=eventKind==3?1.7f:5.1f,h=eventKind==3?2.6f:4.6f;
            for(int j=-1;j<=1;j+=2){
                Part(target,"193544",P(w*j,h/2,0),P(.12f,h,.12f));
                Part(target,i==courseLength-1?"ffba49!":"48eadc!",P(w*j,h*.68f,0),P(.18f,h*.58f,.18f));
            }
            Part(target,i==courseLength-1?"ffba49!":"48eadc!",P(0,h,0),P(w*2,.13f,.18f));
        }
        if(eventKind<=2)LayerTree(course,TrackLayer);
        for(int i=0;i<group.Count;i++){
            var p=group[i];p.check=p.place=0;p.lastSide=-1;p.finish=0;p.menu=p.chart=false;
            p.cmd=default;ReleaseDog(p);
            if(eventKind<=2){
                p.saved=p.car;p.wasDriving=p.driving;p.driving=true;p.returnOrbit=p.orbit;p.returnPitch=p.pitch;
                p.car=new DriveState{basement=false};p.until=0;
                LayerTree(p.vehicle,TrackLayer);
                ResetGrid(p);
            }else{
                p.driving=false;p.orbit=p.yaw=0;p.pitch=16;
                p.pos=P(-26.2f+i*.79f,.074f,36.5f);
            }
        }
    }
    Vector3 GateAxis(int i){
        if(eventKind==2)return sprintAxis;
        if(eventKind==3)return Vector3.forward;
        return (marks[i]-marks[(i+marks.Count-1)%marks.Count]).normalized;
    }
    void ResetGrid(LocalPlayer p){
        int i=group.IndexOf(p);
        var dir=p.check==0?(eventKind==1?Vector3.forward:sprintAxis):GateAxis((p.check-1)%courseLength);
        var start=p.check==0?(eventKind==1?XZ(10000,0):sprintStart):marks[(p.check-1)%courseLength];
        p.car.p=start+Right(dir)*(i%2==0?-1.65f:1.65f)-dir*(3+6*(i/2))+Vector3.up*.04f;
        p.car.yaw=p.orbit=Yaw(dir);p.pitch=16;p.car.speed=0;p.car.chassis=new Chassis();
    }
    bool RaceBlocked(Vector3 pos,float yaw){
        if(eventKind==2){
            var offset=pos-sprintStart;
            return Mathf.Abs(Vector3.Dot(offset,Right(sprintAxis)))>4.95f||Vector3.Dot(offset,sprintAxis)<-35;
        }
        float x=pos.x-10000,z=Mathf.Abs(pos.z);
        return x< -5.1f||x>70.1f||z>70.1f||x>5.1f&&x<59.9f&&z<59.9f;
    }
    void Restore(LocalPlayer p){
        if(p.saved!=null){
            p.car=p.saved;p.saved=null;p.driving=p.wasDriving;
            p.car.speed=0;p.car.chassis=new Chassis();p.orbit=p.returnOrbit;p.pitch=p.returnPitch;
            LayerTree(p.vehicle,CityActorLayer);
            if(!Free(p,p.car.p,true,p.car.yaw)&&FindSpot(p,p.car.p,true,out var safe))p.car.p=safe;
            if(!p.driving&&!Free(p,p.pos,false)&&FindSpot(p,p.pos,false,out var walk))p.pos=walk;
        }
        p.check=p.place=0;p.menu=p.chart=false;p.cmd=default;
    }
    void Withdraw(LocalPlayer p){
        if(!group.Remove(p))return;
        Restore(p);p.declined=true;
        if(group.Count==0||pendingInvite&&p==inviter)EndActivity();
        else if(p==inviter)inviter=group[0];
    }
    void EndActivity(){
        foreach(var p in group)Restore(p);
        if(course){course.gameObject.SetActive(false);Destroy(course.gameObject);}
        if(ring)ring.gameObject.SetActive(false);
        eventKind=0;pendingInvite=false;group.Clear();marks.Clear();tokens.Clear();found.Clear();
        resultsTime=0;inviter=null;
    }
    void TickActivity(float dt){
        if(eventKind==0)return;
        if(pendingInvite){
            inviteTime-=dt;
            if(inviteTime<=0)BeginActivity();
            return;
        }
        if(resultsTime>0){if((resultsTime-=dt)<=0)EndActivity();return;}
        eventTime+=dt;
        if(eventTime<0)return;
        if(eventKind==4){
            for(int i=0;i<marks.Count;i++){
                if(found.Contains(i))continue;
                tokens[i].Rotate(0,90*dt,0);
                foreach(var p in group)if((marks[i]-p.pos).sqrMagnitude<1.8f){
                    found.Add(i);tokens[i].gameObject.SetActive(false);break;
                }
            }
            if(found.Count==marks.Count)resultsTime=6;
            return;
        }
        int remaining=0;
        foreach(var p in group){
            if(p.place!=0)continue;
            int index=p.check%courseLength;
            var axis=GateAxis(index);
            float side=Vector3.Dot(p.At-marks[index],axis);
            var delta=p.At-marks[index];
            if(side>=0&&p.lastSide<0&&side<2&&Mathf.Abs(Vector3.Dot(delta,Right(axis)))<(eventKind==3?2.4f:6f)&&Mathf.Abs(delta.y)<1){
                p.check++;
                if(p.check==marks.Count*lapGoal){p.place=++finished;p.finish=eventTime;continue;}
                index=p.check%courseLength;
                side=Vector3.Dot(p.At-marks[index],GateAxis(index));
            }
            p.lastSide=side;remaining++;
        }
        if(remaining==0)resultsTime=7;
    }
    int Rank(LocalPlayer p){
        if(p.place>0)return p.place;
        int rank=1;
        float distance=(p.At-marks[p.check%courseLength]).sqrMagnitude;
        foreach(var q in group)if(q!=p&&(q.place>0||q.check>p.check||
            q.check==p.check&&(q.At-marks[p.check%courseLength]).sqrMagnitude<distance))rank++;
        return rank;
    }
}
