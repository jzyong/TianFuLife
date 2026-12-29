using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public partial class Chengdu {
    static readonly string[] TeamColors={"4cdace","ffbb53","e58bbe","88acff"};
    sealed class LocalPlayer {
        public Seat seat;
        public int Id=>seat.id;
        public Camera view;
        public RenderTexture feed;
        public Exposure light;
        public Volume localVolume;
        public HDAdditionalCameraData hd;
        public int detail=-1;
        public bool close;
        public readonly float[] limits=new float[32];
        public Rect rect;
        public Command cmd;
        public DriveState car=new DriveState{basement=false};
        public Transform vehicle;
        public readonly Light[] beams=new Light[2];
        public Walker actor;
        public Vector3 pos;
        public bool driving;
        public float yaw,orbit,pitch=15,phase,stride;
        public bool menu,chart,declined;
        public float lastSide,returnPitch,returnOrbit;
        public int option,target,laps=2;
        public string notice="";
        public float until;
        public int ride=-1,chair;
        public float rideTime;
        public Vector3 beforeRide;
        public int check,place;
        public float finish;
        public DriveState saved;
        public bool wasDriving;
        public Vector3 At=>driving?car.p:pos;
        public bool Racing=>saved!=null;
        public bool Busy=>ride>=0||Racing;
        public void Note(string message){notice=message;until=Time.unscaledTime+3.5f;}
    }
    readonly List<LocalPlayer> players=new();
    Transform session;
    int priorQuality,priorSky;
    bool adaptive,soloAdaptive;
    float sampleTime,qualityWait;int samples;
    readonly List<Vector2Int> centres=new();
    static Rect ViewRect(int n,int i){
        if(n==1)return new Rect(0,0,1,1);
        if(n==2)return new Rect(i*.5f,0,.5f,1);
        if(n==3)return i==0?new Rect(0,0,.5f,1):new Rect(.5f,(i-1)*.5f,.5f,.5f);
        return new Rect((i%2)*.5f,(i/2)*.5f,.5f,.5f);
    }
    static void TintJacket(Walker walker,string hex){
        var block=new MaterialPropertyBlock();
        block.SetColor("_BaseColor",Color.Lerp(ColorOf(hex),Color.white,.21f));
        foreach(var mesh in walker.root.GetComponentsInChildren<SkinnedMeshRenderer>())
            if(mesh.name is "FarGarment" or "Jersey" or "Jacket")mesh.SetPropertyBlock(block);
    }
    void StartLocal(){
        lobby=false;openingVisible=false;savedMask=cam.cullingMask;cam.enabled=false;body.gameObject.SetActive(false);
        if(walking)foreach(var a in walkers)a.root.gameObject.SetActive(false);
        if(InsideMetro)stationInterior.gameObject.SetActive(false);
        if(rear)rear.enabled=false;
        RiverMirror(Vector3.zero,false);
        exitAsked=-1;
        session=Root("本地同游");priorQuality=quality;priorSky=s.sky;
        adaptive=true;sampleTime=samples=busyFrames=0;qualityWait=2;splitLoad=0;
        foreach(var seat in seats){
            int i=seat.id;
            var p=new LocalPlayer{seat=seat,rect=ViewRect(seats.Count,i),target=(i+1)%seats.Count};
            p.view=Root("Player "+(i+1),session).gameObject.AddComponent<Camera>();
            p.view.CopyFrom(cam);p.view.enabled=true;p.view.rect=new Rect(0,0,1,1);
            var hd=p.hd=p.view.gameObject.AddComponent<HDAdditionalCameraData>();
            hd.customRenderingSettings=true;
            foreach(var f in new[]{FrameSettingsField.SSR,FrameSettingsField.PlanarProbe,FrameSettingsField.Volumetrics}){
                hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)f]=true;
                hd.renderingPathCustomFrameSettings.SetEnabled(f,false);
            }
            var v=Root("Individual exposure",p.view.transform).gameObject;
            v.layer=20+i;hd.volumeLayerMask=1|(1<<v.layer);
            var volume=p.localVolume=v.AddComponent<Volume>();volume.isGlobal=true;volume.priority=20;
            p.light=volume.profile.Add<Exposure>();p.light.mode.Override(ExposureMode.Fixed);
            p.light.fixedExposure.Override(Daylight);
            p.actor=new Walker(this,seat.kid);p.actor.root.SetParent(session);TintJacket(p.actor,TeamColors[i]);
            p.vehicle=Root("P"+(i+1)+" sedan",session);
            Saloon(p.vehicle,Vector3.zero,0,TeamColors[i]);FitBeams(p.vehicle,p.beams,2.25f,.76f);
            p.car.p=P(-86-i*6,.04f,2);p.car.yaw=-90;
            p.pos=Pad(-2+i*1.25f,matY,-4.35f);
            LayerTree(p.vehicle,CityActorLayer);LayerTree(p.actor.root,CityActorLayer);
            players.Add(p);
            if(!Free(p,p.car.p,true,p.car.yaw)&&FindSpot(p,p.car.p,true,out var free))p.car.p=free;
        }
        // The main camera composites only the per-seat render textures via IMGUI.
        // A backbuffer camera is needed for IMGUI, but its sky and
        // postprocessing are hidden underneath opaque player textures.
        backdrop=driverSettings.clearColorMode;
        driverSettings.clearColorMode=HDAdditionalCameraData.ClearColorMode.Color;
        savedOverrides=driverSettings.renderingPathCustomFrameSettingsOverrideMask;
        savedFrame=driverSettings.renderingPathCustomFrameSettings;
        foreach(var f in new[]{FrameSettingsField.ShadowMaps,FrameSettingsField.SSR,FrameSettingsField.PlanarProbe,
                FrameSettingsField.Postprocess,FrameSettingsField.SSAO,FrameSettingsField.Volumetrics,
                FrameSettingsField.MotionVectors,FrameSettingsField.Decals}){
            driverSettings.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)f]=true;
            driverSettings.renderingPathCustomFrameSettings.SetEnabled(f,false);
        }
        cam.enabled=true;cam.cullingMask=0;
        var sun=sunLight.GetComponent<HDAdditionalLightData>();
        priorShadowSize=sun.shadowResolution.@override;
        priorShadowOverride=sun.shadowResolution.useOverride;
        filledCell=null;gate.localRotation=Quaternion.identity;
        Quality(seats.Count>=3?0:1);
        InitGarden();LocalViews();
    }
    HDAdditionalCameraData.ClearColorMode backdrop;
    FrameSettingsOverrideMask savedOverrides;
    FrameSettings savedFrame;
    int savedMask,priorShadowSize;
    bool priorShadowOverride;
    const int GarageCarLayer=26;
    float splitLoad;
    int busyFrames;
    bool SplitBudget=>players.Count>=3&&quality<=1;
    void SplitShadows(){
        var sun=sunLight.GetComponent<HDAdditionalLightData>();
        sun.SetShadowResolution(SplitBudget?640:priorShadowSize);
        sun.SetShadowResolutionOverride(SplitBudget||priorShadowOverride);
        foreach(var p in players)p.actor.SplitLod(SplitBudget);
        foreach(var a in residents)a.actor.SplitLod(SplitBudget);
        if(SplitBudget){
            sunShadows.maxShadowDistance.value=quality==0?16:32;
            sunShadows.cascadeShadowSplitCount.Override(1);
        }
    }
    // Project one soft contact patch per subject into every garden view.
    // No per-camera mesh, secondary light or render target is required.
    Mesh contactPatch;
    Material contactInk;
    readonly List<Vector3> patchVerts=new(128);
    readonly List<Vector2> patchUv=new(128);
    readonly List<int> patchIndices=new(192);
    void GardenContacts(){
        if(!players.Exists(p=>p.close))return;
        if(!contactPatch){
            contactPatch=new Mesh{name="Garden contact shadows"};
            contactPatch.MarkDynamic();
            contactInk=new Material(Resources.Load<Shader>("ParkContact"));
        }
        patchVerts.Clear();patchUv.Clear();patchIndices.Clear();
        void Patch(Vector3 point,float w,float d){
            if((point-playOrigin).sqrMagnitude>48*48)return;
            point.y=WalkingHeight(point,false)+.012f;
            int n=patchVerts.Count;
            for(int k=0;k<4;k++){
                float x=k<2?-1:1,z=k==0||k==3?-1:1;
                patchVerts.Add(point+XZ(x*w,z*d));patchUv.Add(new Vector2(x,z));
            }
            patchIndices.Add(n);patchIndices.Add(n+1);patchIndices.Add(n+2);
            patchIndices.Add(n);patchIndices.Add(n+2);patchIndices.Add(n+3);
        }
        foreach(var p in players)if(!p.driving)Patch(p.pos,p.seat.kid?.37f:.48f,.39f);
        foreach(var a in residents)if(a.active){
            Patch(a.at,.41f,.39f);
            if(a.companion!=null)Patch(a.companion.body.position,.48f,.49f);
        }
        foreach(var d in dogs)Patch(d.body.position,.48f,.49f);
        Patch(Entries[1],1.4f,1.05f);
        Patch(Entries[2],1.98f,.66f);
        contactPatch.Clear();
        contactPatch.SetVertices(patchVerts);contactPatch.SetUVs(0,patchUv);
        contactPatch.SetTriangles(patchIndices,0);
        foreach(var p in players)if(p.close){
            var draw=new RenderParams(contactInk){camera=p.view,shadowCastingMode=ShadowCastingMode.Off,
                receiveShadows=false,lightProbeUsage=LightProbeUsage.Off};
            Graphics.RenderMesh(draw,contactPatch,0,Matrix4x4.identity);
        }
    }
    void EndLocal(){
        EndActivity();dogs.Clear();
        if(contactPatch){Destroy(contactPatch);Destroy(contactInk);}
        sampleTime=samples=0;qualityWait=2;
        foreach(var p in players){
            Destroy(p.light);Destroy(p.localVolume.profile);
            p.view.targetTexture=null;
            if(p.feed){p.feed.Release();Destroy(p.feed);}
        }
        players.Clear();seats.Clear();session.gameObject.SetActive(false);Destroy(session.gameObject);
        driverSettings.clearColorMode=backdrop;
        driverSettings.renderingPathCustomFrameSettingsOverrideMask=savedOverrides;
        driverSettings.renderingPathCustomFrameSettings=savedFrame;
        SplitShadows();
        cam.cullingMask=savedMask;cam.enabled=true;
        body.gameObject.SetActive(true);
        if(walking)foreach(var a in walkers)a.root.gameObject.SetActive(true);
        if(InsideMetro)stationInterior.gameObject.SetActive(true);
        s.sky=priorSky;Quality(priorQuality);LightPreset();lampsDirty=true;
        filledCell=null;Stream(MapEye,true);WalkCursor();
        if(!walking)Sync();
    }
    bool OccupiedLocal(Hull h,LocalPlayer except=null){
        foreach(var p in players){
            if(p==except)continue;
            if(!p.Racing&&!p.car.basement&&h.Hits(Sedan(p.car.p,p.car.yaw)))return true;
            if(!p.driving&&(!NearRing(p.pos)||p.pos.y<1.94f)&&h.Hits(Foot(p.pos)))return true;
        }
        return CrowdHit(h);
    }
    bool Free(LocalPlayer p,Vector3 pos,bool driving,float yaw=0){
        if(pos.x< -5600||pos.x>2350||pos.z< -11550||pos.z>13000)return false;
        var h=driving?Sedan(pos,yaw):Foot(pos);
        if(StreetHit(h,onFoot:!driving)||OccupiedLocal(h,p)||!driving&&lowFurniture.Hits(h))return false;
        if(!driving&&!p.car.basement&&h.Hits(Sedan(p.car.p,p.car.yaw)))return false;
        if(h.Hits(new Hull(XZ(-42,0),0,20,5))&&!(driving&&pos.x< -60&&Mathf.Abs(pos.z)<4))return false;
        return !Physics.CheckBox(pos+Vector3.up*.84f,P(h.w,.73f,h.l),Q(yaw));
    }
    bool FindSpot(LocalPlayer p,Vector3 origin,bool vehicle,out Vector3 result){
        for(int ring=0;ring<14;ring++)for(int j=0;j<(ring==0?1:16);j++){
            var pos=Flat(origin)+Q(j*22.5f)*Vector3.forward*(ring*(vehicle?2.8f:.65f));
            pos.y=vehicle?.04f:WalkingHeight(pos,false);
            if(!Free(p,pos,vehicle,p.car.yaw)||vehicle&&roadSurface.Hits(Sedan(pos,p.car.yaw))||
                !vehicle&&roadSurface.Hits(Foot(pos)))continue;
            result=pos;return true;
        }
        result=origin;return false;
    }
    void GoTo(LocalPlayer p,Vector3 dest,bool asCar){
        if(p.Busy||p.car.basement&&p.driving){p.Note("请先结束活动或驶出地库");return;}
        if(!FindSpot(p,dest,asCar,out var spot)){p.Note("附近没有安全位置");return;}
        ReleaseDog(p);p.driving=asCar;
        if(asCar){p.car.p=spot;p.car.speed=0;p.car.chassis=new Chassis();p.orbit=p.car.yaw;}
        else {p.pos=spot;p.orbit=p.yaw=0;}
        p.menu=p.chart=false;
    }
    void Interact(LocalPlayer p){
        if(p.driving){
            if(Mathf.Abs(p.car.speed)>.2f||p.car.basement){p.Note("请在室外停稳");return;}
            GoTo(p,p.car.p,false);return;
        }
        if(GardenUse(p))return;
        if((p.car.p-p.pos).sqrMagnitude>25){p.Note("请靠近自己的车，或从菜单返回车辆");return;}
        EnterVehicle(p);
    }
    void EnterVehicle(LocalPlayer p){
        if(p.Busy)return;
        ReleaseDog(p);p.driving=true;p.orbit=p.car.yaw;p.pitch=15;p.menu=false;
    }
    void LocalWalk(LocalPlayer p,float dt){
        var c=RaceHold(p)?default:p.cmd;var move=Q(p.orbit)*XZ(c.move.x,c.move.y);
        float speed=(c.run?3.45f:1.68f)*(p.seat.kid&&!Runner(p)?.8f:1);
        if(move.sqrMagnitude>.001f)p.yaw=Mathf.MoveTowardsAngle(p.yaw,Yaw(move),dt*475);
        var old=p.pos;
        var delta=move*speed*dt;
        void Slide(Vector3 d){
            if(d.sqrMagnitude<1e-10f)return;
            var to=p.pos+d;
            if(RingStep(p.pos,ref to)){
                foreach(var other in players)
                    if(other!=p&&!other.driving&&Mathf.Abs(other.pos.y-to.y)<1.5f&&Foot(to).Hits(Foot(other.pos)))return;
                p.pos=to;return;
            }
            to.y=WalkingHeight(to,false);
            if(Free(p,to,false))p.pos=to;
        }
        Slide(XZ(delta.x,0));Slide(XZ(0,delta.z));
        var travel=Flat(p.pos-old).magnitude;
        p.stride=Mathf.MoveTowards(p.stride,Mathf.Clamp01(travel/(dt*1.62f)),dt*7);
        p.phase+=travel/(Walker.StepLength(c.run?1:0)*(p.seat.kid?.735f:1));
        p.actor.Pose(p.pos,p.yaw,p.phase,p.stride,s.clock,c.run?1:0);
    }
    void LocalDrive(LocalPlayer p,float dt){
        var a=p.car;var c=p.cmd;
        bool held=p.menu||p.chart||!p.seat.Online||RaceHold(p);
        float old=a.speed,angle=a.yaw;
        a.chassis.Manual(a,dt,held?0:c.gas,held?0:c.move.x,held||c.brake,0,a.basement?6:Chassis.TopSpeed,s.sky==2?.66f:1);
        var delta=Q(a.yaw)*P(a.chassis.sideSpeed,0,(old+a.speed)*.5f)*dt;
        int count=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.16f));
        for(int i=0;i<count;i++){
            var to=a.p+delta/count;
            bool lower=!p.Racing&&Lower(a.p,to,a.basement);
            to.y=FloorY(to,lower);
            bool blocked=p.Racing?RaceBlocked(to,a.yaw):lower?
                Physics.CheckBox(to+Vector3.up*.84f,P(.96f,.74f,2.24f),Q(a.yaw)):!Free(p,to,true,a.yaw);
            if(blocked){
                a.speed=a.chassis.sideSpeed=a.chassis.yawRate=0;a.yaw=angle;break;
            }
            a.p=to;a.basement=lower;
        }
        if(c.look.sqrMagnitude<.02f)p.orbit=Mathf.LerpAngle(p.orbit,a.yaw,1-Mathf.Exp(-6*dt));
        a.chassis.Road(a,dt);
    }
    void LocalPhysics(float dt){
        s.clock+=dt;
        bool open=false;
        foreach(var p in players){
            if(p.driving)LocalDrive(p,dt);
            else if(p.ride>=0)RidePose(p,dt);
            else LocalWalk(p,dt);
            open|=Mathf.Abs(p.At.x+73)<14&&Mathf.Abs(p.At.z)<8;
        }
        s.gate=Mathf.MoveTowards(s.gate,open?1:0,dt);gate.localRotation=Quaternion.Euler(0,0,105*s.gate);
        TickActivity(dt);GardenTick(dt);Traffic(dt);UpdateSignal();
    }
    void AdaptQuality(float dt){
        if(players.Count>=3&&dt>.020f)busyFrames++;
        sampleTime+=dt;samples++;qualityWait-=dt;
        if(sampleTime<2)return;
        float fps=samples/sampleTime;
        if(players.Count>=3){
            // Keep the compositor and all four texture sizes stable.
            // Respond to repeated missed deadlines, not one loading frame.
            if(busyFrames>samples*.05f)splitLoad=Mathf.Min(1,splitLoad+.5f);
            else if(busyFrames<2&&fps>59)splitLoad=Mathf.Max(0,splitLoad-.125f);
            sunShadows.maxShadowDistance.value=16-5*splitLoad;
            busyFrames=samples=0;sampleTime=0;return;
        }
        if(qualityWait<=0&&(fps<32&&quality>0||fps>53&&quality<3)){
            Quality(quality+(fps<32?-1:1));qualityWait=6;
        }
        samples=0;sampleTime=0;
    }
    void LocalViews(){
        float dt=Time.unscaledDeltaTime;
        if(adaptive)AdaptQuality(dt);
        float fastest=0;
        foreach(var driver in players)if(driver.driving)fastest=Mathf.Max(fastest,Mathf.Abs(driver.car.speed));
        engine.volume=Mathf.Min(.22f,fastest*.016f);engine.pitch=.75f+fastest*.046f;
        siren.volume=scrapeSource.volume=0;
        centres.Clear();
        // Long roads are owned by the tile at their midpoint, even when
        // the starting grid is several tiles away.
        if(eventKind==2&&!pendingInvite)centres.Add(Index(sprintStart+sprintAxis*675));
        foreach(var p in players){
            var a=p.car;var view=p.view;
            p.actor.root.gameObject.SetActive(!p.driving);
            p.vehicle.SetPositionAndRotation(a.p+Vector3.up*a.chassis.heave,Quaternion.Euler(a.chassis.pitch,a.yaw,a.chassis.roll));
            AimBeams(p.beams,p.driving&&(s.sky!=0||a.basement),a.basement);
            var at=p.At+Vector3.up*(p.driving?1.12f:p.seat.kid?1.01f:1.32f);
            var rot=Quaternion.Euler(a.basement&&p.driving?6:p.pitch,p.orbit,0);
            float distance=p.driving?6.8f:3.8f;
            if(Physics.SphereCast(at,.15f,rot*Vector3.back,out var hit,distance))distance=Mathf.Max(.4f,hit.distance-.12f);
            view.transform.SetPositionAndRotation(at+rot*Vector3.back*distance,rot);
            view.fieldOfView=p.rect.width<p.rect.height?70:58;
            // The enclosed garden hides the relief, underground parking and
            // distant districts. This is per camera, never a shared world toggle.
            float radius=p.close?42:36;
            bool close=SplitBudget&&!p.driving&&(p.At-playOrigin).sqrMagnitude<radius*radius;
            p.light.fixedExposure.value=a.basement?10.79f:Daylight+(close&&quality==0&&s.sky!=3?.53f:0);
            view.cullingMask=savedMask&~(1<<(p.Racing?CityActorLayer:TrackLayer));
            if(close)view.cullingMask&=~((1<<BasinLayer)|(1<<FarBlockLayer)|(1<<GarageCarLayer));
            view.farClipPlane=close?(quality==0?95-15*splitLoad:155):15500;
            if(p.detail!=quality||p.close!=close){
                p.hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.ShadowMaps]=true;
                p.hd.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.ShadowMaps,!close||quality>0);
                p.detail=quality;p.close=close;
                if(SplitBudget){
                    System.Array.Copy(ranges,p.limits,ranges.Length);
                    p.limits[DetailLayer]=quality==0?19:44;
                    p.limits[CityActorLayer]=close?42:150;
                    view.layerCullDistances=p.limits;
                }else view.layerCullDistances=ranges;
                var hd=p.hd;
                foreach(var field in new[]{FrameSettingsField.SSAO,FrameSettingsField.ContactShadows,FrameSettingsField.MotionVectors}){
                    hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field]=true;
                    hd.renderingPathCustomFrameSettings.SetEnabled(field,quality>1);
                }
                hd.antialiasing=quality>1?HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing:HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing;
            }
            // Only scale the 3D target. The compositor draws all text at native resolution.
            float scale=quality==0?(SplitBudget?.74f:.78f):quality==1?.91f:1;
            int w=Mathf.Max(64,Mathf.RoundToInt(Screen.width*p.rect.width*scale));
            int h=Mathf.Max(64,Mathf.RoundToInt(Screen.height*p.rect.height*scale));
            if(!p.feed||p.feed.width!=w||p.feed.height!=h){
                if(p.feed){view.targetTexture=null;p.feed.Release();Destroy(p.feed);}
                p.feed=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);
                view.targetTexture=p.feed;view.aspect=(float)w/h;
            }
            if(!p.Racing||eventKind!=1){
                var key=Index(p.At);if(!centres.Contains(key))centres.Add(key);
            }
        }
        cam.transform.SetPositionAndRotation(players[0].view.transform.position,players[0].view.transform.rotation);
        if(parkTrace)traceLate=Time.realtimeSinceStartupAsDouble;
        StreamGroup();
        if(parkTrace)traceStream=Time.realtimeSinceStartupAsDouble;
        StreetLife(dt);
        if(parkTrace)traceLife=Time.realtimeSinceStartupAsDouble;
        DrawTrees();
        if(SplitBudget&&quality==0)GardenContacts();
        if(parkTrace)traceTrees=Time.realtimeSinceStartupAsDouble;
        if(s.sky==3)SelectLanterns(players[0].At);
    }
}
