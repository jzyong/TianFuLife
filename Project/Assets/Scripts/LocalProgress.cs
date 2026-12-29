using System;
using System.IO;
using UnityEngine;

public partial class Chengdu {
    // Do not serialize DriveState: it also owns Unity objects, transient physics,
    // traffic reservations and references into the current scene.
    [Serializable]
    sealed class LocalProgress {
        public int metroEntry,metroAim;
        public int version,mode,car,view,sky,line,destination;
        public float yaw,clock,rail,walkYaw;
        public Vector3 position,end,foot,partner;
        public bool basement,pilot,parked,walking,kid,footBelow,partnerBelow;
        public bool lamps,mirror;
        public bool Valid(){
            bool Finite(Vector3 v)=>float.IsFinite(v.sqrMagnitude);
            return version==1&&mode>=0&&mode<3&&car>=0&&car<Fleet.Length&&
                (destination==-1||destination==MapStop||destination>=0&&destination<Places.Length)&&
                Finite(position)&&Finite(end)&&float.IsFinite(yaw)&&float.IsFinite(rail)&&
                float.IsFinite(clock)&&clock>=0&&(!walking||car==0&&Finite(foot)&&Finite(partner)&&float.IsFinite(walkYaw))&&
                (car>=12||(mode==2?Mathf.Abs(position.x-10000)<=127&&Mathf.Abs(position.z)<=127:
                    position.x>=-5600&&position.x<=2350&&position.z>=-11550&&position.z<=13000));
        }
    }
    string progressFile;
    float saveAt;
    bool waitingForScene;
    void OpenProgress(){
        if(Application.isBatchMode)return;
        var directory=Application.persistentDataPath;
#if UNITY_EDITOR
        // Automation opens the same editor. Never read or overwrite a play-test profile.
        if(Directory.GetFiles(System.IO.Path.Combine(Application.dataPath,"../Temp"),"TianfuAutomation-*").Length>0)return;
        directory=System.IO.Path.Combine(directory,"Editor");
#endif
        UseProgress(directory);
    }
    void UseProgress(string directory){
        progressFile=System.IO.Path.Combine(directory,"journey.json");
        saveAt=Time.realtimeSinceStartup+15;
        var saved=ReadProgress(progressFile)??ReadProgress(progressFile+".bak");
        if(saved!=null)RestoreProgress(saved);
    }
    static LocalProgress ReadProgress(string path){
        try{
            if(!File.Exists(path))return null;
            var data=JsonUtility.FromJson<LocalProgress>(File.ReadAllText(path));
            if(data!=null&&data.Valid())return data;
        }catch(Exception ex) when(ex is IOException||ex is UnauthorizedAccessException||ex is ArgumentException){
            Debug.LogWarning("Journey read: "+ex.Message);
        }
        return null;
    }
    void SaveProgress(){
        if(progressFile==null||s==null||StationRiding||InLocal||lobby||s.damage.rolling||s.damage.overturned)return;
        var data=new LocalProgress{
            version=1,mode=mode,car=s.car,view=s.view,sky=s.sky,line=s.line,rail=s.rail,
            yaw=s.yaw,clock=s.clock,position=s.p,basement=garage,lamps=s.lamps,mirror=s.mirror,
            destination=s.destination,end=s.guidance.end,pilot=s.pilot,parked=s.parked,
            walking=walking,kid=walkKid,foot=foot,partner=partner,walkYaw=walkYaw,
            metroEntry=metroDoor+1,metroAim=metroTarget,footBelow=footBelow,partnerBelow=partnerBelow
        };
        if(!data.Valid())return;
        try{
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(progressFile));
            string next=progressFile+".tmp";
            File.WriteAllText(next,JsonUtility.ToJson(data));
            if(File.Exists(progressFile)){
                // A damaged primary must never displace the last good backup.
                string backup=ReadProgress(progressFile)!=null?progressFile+".bak":null;
                File.Replace(next,progressFile,backup);
            }else File.Move(next,progressFile);
        }catch(Exception ex) when(ex is IOException||ex is UnauthorizedAccessException){
            Debug.LogWarning("Journey save: "+ex.Message);
        }
    }
    void OnApplicationPause(bool paused){if(paused)SaveProgress();}
    void OnApplicationQuit(){SaveProgress();}

    void RestoreProgress(LocalProgress data){
        if(data.mode!=mode)Switch(data.mode);
        s.line=data.line;
        if(data.car!=s.car)SelectCar(data.car);
        s.clock=data.clock;s.sky=Mathf.Clamp(data.sky,0,SkyCount-1);
        s.view=Mathf.Clamp(data.view,0,s.car==0?4:1);
        s.lamps=data.lamps;s.mirror=data.mirror;
        s.speed=0;s.parked=data.parked;
        if(train){
            s.rail=Mathf.Clamp(data.rail,0,active.length);TickRail(0);
        }else{
            s.basement=data.basement&&!park;
            s.p=data.position;s.p.y=FloorY(s.p,garage);s.yaw=data.yaw;
        }
        if(!park)Stream(s.p,true);
        Physics.SyncTransforms();
        bool moved=false;
        if(!train&&Overlap(s.p,s.yaw,garage,out _,out _)){
            moved=true;
            if(!Relocate(false)){
                SelectCar(0);Tell("已回到安全车位");
                LightPreset();RefreshRoad(true);return;
            }
        }
        if(!train){
            s.destination=data.destination;s.guidance.end=data.end;
            if(s.parked&&!moved){
                s.pilot=data.pilot;
            }else if(s.destination>=0&&!park){
                if(!Replan(data.pilot&&!data.walking))Tell("请重新选择目的地");
            }else if(data.pilot&&!data.walking)Navigate(-1);
            if(data.walking)RestoreWalk(data);
        }
        waitingForScene=s.pilot;
        LightPreset();RefreshRoad(true);Sync();UpdateSignal();
    }
    void RestoreWalk(LocalProgress data){
        var a=data.foot;var b=data.partner;
        if(data.metroEntry!=0){
            if(park||data.metroEntry<1||data.metroEntry>metroLandings.Length||!data.footBelow||!data.partnerBelow||
                Mathf.Abs(a.y-MetroFloor)>.02f||Mathf.Abs(b.y-MetroFloor)>.02f){Leave();return;}
            OpenConcourse(data.metroEntry-1);
            metroTarget=Mathf.Clamp(data.metroAim,0,LiftTarget+1);
        }else if(!park)Stream(a,true);
        bool RestorePoint(ref Vector3 point,bool below){
            if(!below&&!park&&RingStep(point,ref point,restore:true))return true;
            point.y=WalkingHeight(point,below);
            return CanStand(point,below);
        }
        if(!RestorePoint(ref a,data.footBelow)||!RestorePoint(ref b,data.partnerBelow)){
            if(InsideMetro)CloseConcourse();
            Leave();return;
        }
        walking=true;foot=a;footBelow=data.footBelow;walkYaw=lookYaw=data.walkYaw;
        lookPitch=12;cameraArm=-1;storyTime=-1;StartPair(data.kid,b);
        partnerBelow=data.partnerBelow;WalkCursor();
    }
}
