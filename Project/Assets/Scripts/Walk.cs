using UnityEngine;
using System.Linq;

public partial class Chengdu {
    // A separate rig shares the face atlas. Seat belts and wheel IK stay with the car.
    sealed partial class Walker {
        public Transform root;
        readonly Transform[] joints;
        readonly Quaternion[] rest;
        readonly Vector3[] axes,rollAxes;
        readonly Portrait portrait;
        readonly float size;
        readonly Renderer[] renderers;
        public Vector3 Ankle(int side)=>joints[8+side].position;
        bool? visible;
        public void Visible(bool show){
            if(visible==show)return;
            visible=show;
            foreach(var r in renderers)r.enabled=show;
        }
        public void SplitLod(bool compact){
            // The far face has matching blink/smile shapes. Avoid showing
            // the portrait groom for a single frame as a walker crosses a lens.
            var group=root.GetComponentInChildren<LODGroup>(true);
            if(group)group.ForceLOD(compact?1:-1);
            foreach(var r in renderers)if(r is SkinnedMeshRenderer skin&&skin.sharedMesh.lodCount>1)
                skin.forceMeshLod=(short)(compact?skin.sharedMesh.lodCount-1:0);
        }
        public Walker(Chengdu game,bool kid){
            root=game.Root(kid?"Xiao on foot":"Lin on foot");
            var model=game.Model(root,kid?"XiaoWalk":"LinWalk",Vector3.zero);
            size=kid?.735f:1;
            var bounce=game.Root("Skylight bounce",root);bounce.localPosition=P(.26f,.75f*size+.12f,.46f);
            var fill=bounce.gameObject.AddComponent<Light>();fill.type=LightType.Point;
            bounce.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            fill.range=1.04f;fill.intensity=532;fill.color=new Color(1,.936f,.855f);
            renderers=model.GetComponentsInChildren<Renderer>();
            portrait=new Portrait(model,kid?1.7f:0);
            var bones=model.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(r=>r.bones).Where(x=>x).Distinct().ToArray();
            string[] names={"Thigh.L","Leg.L","Arm.L","Forearm.L","Thigh.R","Leg.R","Arm.R","Forearm.R","Shoe.L","Shoe.R","Head"};
            joints=names.Select(n=>bones.First(t=>t.name==n)).ToArray();
            rest=joints.Select(t=>t.localRotation).ToArray();
            LocateGrip();
            rollAxes=joints.Select(t=>t.parent.InverseTransformDirection(Vector3.forward)).ToArray();
            axes=joints.Select(t=>t.parent.InverseTransformDirection(Vector3.right)).ToArray();
            foreach(var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())renderer.updateWhenOffscreen=true;
        }
        public void Sit(Vector3 p,float yaw,float t,float clock){
            float hip=.428f+.093f*size;
            root.SetPositionAndRotation(p+Q(yaw)*P(0,Mathf.Lerp(.87f*size,hip,t),-t*(.49f+.27f*size)),Q(yaw));
            void Bend(int i,float angle)=>joints[i].localRotation=Quaternion.AngleAxis(angle*t,axes[i])*rest[i];
            for(int k=0;k<=4;k+=4){
                Bend(k,-81.5f);Bend(k+1,85);Bend(8+k/4,-3.5f);
                Bend(k+2,-23);Bend(k+3,-49);
            }
            Bend(10,4+1.3f*Mathf.Sin(clock*1.37f));portrait.Animate(clock,false,0);
        }
        float headYaw,headPitch;
        public void Glance(float yaw,float pitch,float dt){
            headYaw=Mathf.MoveTowardsAngle(headYaw,yaw,dt*113);
            headPitch=Mathf.MoveTowardsAngle(headPitch,pitch,dt*74);
            var turn=root.rotation*Quaternion.Euler(headPitch,headYaw,0)*Quaternion.Inverse(root.rotation);
            joints[10].rotation=turn*joints[10].rotation;
        }
        public static float StepLength(float jog)=>Mathf.Lerp(.59f,1.01f,jog);
        public void Pose(Vector3 p,float yaw,float phase,float stride,float clock,float jog=0){
            // Solve in metres in the character's sagittal plane. The stance
            // shoe retreats linearly at ground speed, then swings forward on
            // a Hermite arc whose endpoint velocities match the planted phase.
            const float upper=.40318f, lower=.39018f;
            // Shift shortens the contact time and introduces a flight
            // interval while preserving distance travelled per planted step.
            float support=1-.36f*jog;
            float length=StepLength(jog)*stride,reach=.5f*length*support;
            float t=Mathf.Repeat(phase,1);
            float stance=reach*(1-2*t/support);
            float walkHeight=Mathf.Sqrt(.790f*.790f-.087025f*stride*stride*(1-2*t)*(1-2*t));
            float airborne=Mathf.Sin((t-.5f*support)*Mathf.PI);
            float hipY=Mathf.Lerp(walkHeight,.660f+.084f*airborne*airborne,jog);
            if(t<support)hipY=Mathf.Min(hipY,Mathf.Sqrt(.790f*.790f-stance*stance));
            float sway=.012f*stride*Mathf.Sin(phase*Mathf.PI);
            root.SetPositionAndRotation(p+Q(yaw)*P(sway,.08f+hipY,0)*size,Q(yaw));
            void Bend(int i,float angle)=>joints[i].localRotation=Quaternion.AngleAxis(angle,axes[i])*rest[i];
            for(int k=0;k<=4;k+=4){
                float u=Mathf.Repeat(phase+k*.25f,2);
                bool swing=u>=support;
                float f=swing?(u-support)/(2-support):0;
                float arc=swing?Mathf.Pow(Mathf.Sin(f*Mathf.PI),2):0;
                float forward=swing?-reach-length*(2-support)*f+2*length*f*f*(3-2*f):reach-u*length;
                float down=hipY-(.121f+jog*(.12f+.074f*Mathf.Sin(2*Mathf.PI*f)))*arc*stride;
                float dist=Mathf.Sqrt(forward*forward+down*down);
                float Acos(float x)=>Mathf.Rad2Deg*Mathf.Acos(Mathf.Clamp(x,-1,1));
                float thigh=-Mathf.Atan2(forward,down)*Mathf.Rad2Deg-Acos((upper*upper+dist*dist-lower*lower)/(2*upper*dist))+1.706f;
                float knee=Acos((dist*dist-upper*upper-lower*lower)/(2*upper*lower))-3.469f;
                Bend(k,thigh);
                // Cancel pelvis shift at the planted ankle, retaining hip sway.
                float lean=-Mathf.Atan2(sway,down)*Mathf.Rad2Deg;
                joints[k].localRotation=Quaternion.AngleAxis(lean,rollAxes[k])*joints[k].localRotation;
                Bend(k+1,knee);
                Bend(8+k/4,12*arc*stride-thigh-knee);
                joints[8+k/4].rotation=Quaternion.AngleAxis(-lean,root.forward)*joints[8+k/4].rotation;
                float step=Mathf.Cos((u+.14f*jog)*Mathf.PI)*stride;
                Bend(k+2,(21+10*jog)*step+19*jog+1.4f*Mathf.Sin(clock*1.6f+k));
                Bend(k+3,-5-12*stride+6*step-47*jog);
            }
            if(shopping){
                Bend(6,3*stride*Mathf.Cos(phase*Mathf.PI));
                Bend(7,-7);
                var arm=joints[6];
                arm.rotation=Quaternion.AngleAxis(7*Mathf.Sign(Vector3.Dot(arm.position-root.position,root.right)),root.forward)*arm.rotation;
            }
            Bend(10,.7f*Mathf.Sin(clock*1.6f)+.8f*stride*Mathf.Cos(phase*2*Mathf.PI));
            portrait.Animate(clock,false,0);
        }
    }
    readonly Walker[] walkers=new Walker[2];
    Walker avatar=>walkers[walkKid?1:0];
    bool walking,walkKid,footBelow,eyes;
    Vector3 footVelocity;
    int shoulder;
    float shoulderOffset, cameraArm=-1;
    float jog,companionJog;
    float walkYaw,lookYaw,lookPitch,walkPhase,stride,footZoom=3.65f;
    Vector3 foot,inputStep;
    static Hull Foot(Vector3 p)=>new Hull(p,0,.265f,.265f);
    bool CanStand(Vector3 p,bool below){
        if(InsideMetro&&below)return MetroClear(p);
        if(rooftop!=null)return RoofClear(p,false);
        if(park&&(Mathf.Abs(p.x-10000)>127||Mathf.Abs(p.z)>127))return false;
        if(!park&&(p.x< -5600||p.x>2350||p.z>13000||p.z< -11550))return false;
        var h=Foot(p);
        if(!below&&!touring&&trolleyHull.Hits(h))return false;
        if(garage==below&&h.Hits(CarAt(s.p,s.yaw)))return false;
        if(!below&&(lowFurniture.Hits(h)||StreetHit(h,onFoot:true)||p.x> -62&&p.x< -21.8f&&Mathf.Abs(p.z)<5.05f))return false;
        return !Physics.CheckBox(p+Vector3.up*.83f,P(.265f,.79f,.265f));
    }
    float stairOffset;
    void Leave(){
        if(s.car!=0||walking)return;
        if(Mathf.Abs(s.speed)>.1f){Tell("请先停稳，再下车");return;}
        for(int i=0;i<6;i++){
            var candidate=s.p+Q(s.yaw)*P(i%2==0?-1.58f:1.58f,0,.2f-i/2*.67f);
            candidate.y=WalkingHeight(candidate,garage);
            if(!CanStand(candidate,garage)||!PairSpace(candidate,out var second))continue;
            storyTime=-1;storyLift=0;walking=true;eyes=false;cameraArm=-1;stairOffset=shoulderOffset=0;footVelocity=Vector3.zero;foot=candidate;footBelow=garage;
            walkYaw=lookYaw=s.yaw;lookPitch=12;stride=walkPhase=0;inputStep=Vector3.zero;
            TakeWheel();s.parked=false;s.view=0;s.speed=0;
            s.chassis.sideSpeed=s.chassis.yawRate=0;throttle=turn=0;brake=false;
            noteEnd=0;Sync();glass.gameObject.SetActive(true);StartPair(mode!=0,second);if(IslandBay())SetIslandTrail();else if(CreekBay())SetCreekTrail();return;
        }
        Tell("两侧空间不足，请移动车辆");
    }
    void Board(){
        var d=Q(-s.yaw)*(foot-s.p);
        if(Mathf.Abs(foot.y-s.p.y)>.52f||footBelow!=garage||Mathf.Abs(d.x)>2.72f||Mathf.Abs(d.z)>2.1f){Tell("请靠近车门再上车");return;}
        EndPair();
        noteEnd=0;PutInCar();Sync();
    }
    bool captureMouse=true;
    void WalkCursor(){
        bool locked=walking&&menu==0&&Application.isFocused&&captureMouse;
        var state=locked?CursorLockMode.Locked:CursorLockMode.None;
        if(Cursor.lockState!=state)Cursor.lockState=state;
        Cursor.visible=!locked;
    }
    void OnApplicationFocus(bool focus){
        SetOutput(interactiveAudio&&focus);
        if(tripTesting||!walking||lobby||InLocal||flying)return;
        if(!focus){
            if(menu==OrchardMenu)LeaveStall();
            menu=4;inputStep=footVelocity=Vector3.zero;
        }
        WalkCursor();
    }
    void MouseLook(float dx,float dy){
        if(spotting){dx/=glassPower;dy/=glassPower;}
        lookYaw=Mathf.Repeat(lookYaw+dx*3,360);
        lookPitch=Mathf.Clamp(lookPitch-dy*2.2f,-82,48);
    }
    const float PortraitDistance=.72f;
    void FramePortrait(){
        eyes=false;avatar.Visible(true);
        footZoom=PortraitDistance;lookYaw=walkYaw+194;lookPitch=3;
    }
    void WalkKeys(){
        if(Input.GetKeyDown(KeyCode.Escape))menu=menu==0?4:0;
        if(Input.GetKeyDown(KeyCode.Tab)&&menu==0)captureMouse=!captureMouse;
        WalkCursor();
        Spot(Input.GetKey(KeyCode.V)&&menu==0&&Application.isFocused,Input.mouseScrollDelta.y);
        if(menu!=0||!Application.isFocused){inputStep=Vector3.zero;return;}
        if((solo.action||Input.GetKeyDown(KeyCode.E))&&!spotting){if(!CallStationLift()&&!UseConcourse()&&!BeginDrinks()&&!ChangeSeaScreen()&&!ReadTale()&&!Browse()&&!TryLift()&&!riding&&!StartTour()&&!StartSlide()&&!TakeSeat())Board();return;}
        if(Input.GetKeyDown(KeyCode.R)){
            EndPair();SelectCar(0);return;
        }
        if(InsideMetro){
            if(Input.GetKeyDown(KeyCode.M)||Input.GetKeyDown(KeyCode.Y)||solo.map)metroMap=!metroMap;
            if(Input.GetKeyDown(KeyCode.J)||solo.extra)metroTarget=(metroTarget+1)%(LiftTarget+2);
        }else{
            if(Input.GetKeyDown(KeyCode.I)&&GinkgoBay()&&!seated&&seatProgress==0&&!spotting)CoffeeGuide();
            if(Input.GetKeyDown(KeyCode.J)&&GinkgoBay()&&!seated&&seatProgress==0&&!spotting)RingGuide();
            if(Input.GetKeyDown(KeyCode.L))ToggleTerrace();
            if(Input.GetKeyDown(KeyCode.N))ToggleTerrace(true);
            if(Input.GetKeyDown(KeyCode.F)&&!riding&&rooftop==null&&ridingLift==null)CycleGarden();
        }
        if(solo.swap||Input.GetKeyDown(KeyCode.T))Dress(!walkKid);
        if(Input.GetKeyDown(KeyCode.B)&&ridingLift==null&&!touring&&!riding)ChangeFormation();
        if(Input.GetKeyDown(KeyCode.Q)&&ridingLift==null&&!eyes)shoulder=shoulder==0?1:shoulder==1?-1:0;
        if(Input.GetKeyDown(KeyCode.C)&&!spotting&&ridingLift==null){cameraArm=-1;eyes=!eyes;avatar.Visible(!eyes);if(riding)RideLook();}
        if(Input.GetKeyDown(KeyCode.Z)&&!spotting&&ridingLift==null){
            if(!eyes&&footZoom<=PortraitDistance+.01f){footZoom=3.65f;lookYaw=walkYaw;lookPitch=12;}
            else FramePortrait();
        }
        if(Input.GetKeyDown(KeyCode.K)){s.sky=(s.sky+1)%SkyCount;LightPreset();}
        if(Input.GetKeyDown(KeyCode.P))hideHud=!hideHud;
        if(Input.GetKeyDown(KeyCode.G))Quality((quality+1)%4);
        if(captureMouse||Input.GetMouseButton(1))MouseLook(Input.GetAxis("Mouse X"),Input.GetAxis("Mouse Y"));
        lookYaw+=Axis(KeyCode.RightArrow,KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.LeftArrow)*118*Time.deltaTime/(spotting?glassPower:1);
        if(spotting){inputStep=Vector3.zero;return;}
        footZoom=Mathf.Clamp(footZoom-Input.mouseScrollDelta.y*.22f,PortraitDistance,5.4f);
        var move=XZ(Axis(KeyCode.D,KeyCode.A,KeyCode.D,KeyCode.A),Axis(KeyCode.W,KeyCode.S,KeyCode.UpArrow,KeyCode.DownArrow));
        lookYaw+=solo.look.x*120*Time.deltaTime;
        lookPitch=Mathf.Clamp(lookPitch-solo.look.y*90*Time.deltaTime,-32,68);
        if(move==Vector3.zero)move=XZ(solo.move.x,solo.move.y);
        inputStep=Q(lookYaw)*Vector3.ClampMagnitude(move,1)*((Input.GetKey(KeyCode.LeftShift)||solo.run)?3.45f:1.68f)*(walkKid?.8f:1);
    }
    void WalkTick(float dt){
        if(StationRiding){StationLiftStep(dt);return;}
        if(holdPortraitPose||tray)return;
        StoryTick(dt);
        if(ridingLift!=null){LiftTick(dt);return;}
        if(touring){TourTick(dt);return;}
        if(riding){RideTick(dt);return;}
        if(seated||seatProgress>0){SeatTick(dt);return;}
        if(inputStep.sqrMagnitude>0)walkYaw=Mathf.MoveTowardsAngle(walkYaw,Yaw(inputStep),dt*475);
        footVelocity=Vector3.MoveTowards(footVelocity,inputStep,(inputStep==Vector3.zero?21:14)*dt);
        Vector3 delta=footVelocity*dt;
        Vector3 start=foot;
        void Slide(Vector3 offset){
            var next=foot+offset;
            if(InsideMetro){if(MetroClear(next))foot=next;return;}
            bool down=!park&&Lower(foot,next,footBelow);
            if(!park&&!down&&RingStep(foot,ref next)){foot=next;footBelow=false;return;}
            if(!park&&!down&&next.z>7100&&next.z<7560){
                if(DeckHeight(next,foot.y,out float height)){
                    next.y=height;foot=next;footBelow=false;return;
                }
                if(foot.y>.17f)return;
            }
            next.y=WalkingHeight(next,down);
            if((NearWanan(next)||InLibrary(next))&&Mathf.Abs(next.y-foot.y)>.218f)return;
            if(CanStand(next,down)){foot=next;footBelow=down;}
        }
        Slide(XZ(delta.x,0));Slide(XZ(0,delta.z));
        // Keep shoes grounded while the eye follows the step over multiple ticks.
        float rise=foot.y-start.y;
        if(Mathf.Abs(rise)>.08f)stairOffset=Mathf.Clamp(stairOffset-rise,-.24f,.24f);
        stairOffset=Mathf.MoveTowards(stairOffset,0,dt*1.35f);
        float travel=Flat(foot-start).magnitude;
        float scale=walkKid?.735f:1;
        float speed=travel/(scale*dt);
        stride=Mathf.MoveTowards(stride,speed>.005f?Mathf.Min(1,.62f+speed*.135f):0,dt*8);
        jog=Mathf.MoveTowards(jog,Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.05f,3.23f,speed)),dt*4.5f);
        walkPhase=Mathf.Repeat(walkPhase+travel/(scale*Walker.StepLength(jog)*Mathf.Max(.5f,stride)),2);
        if(travel<.0001f&&!eyes&&!spotting&&AtCoffee(foot))
            walkYaw=Mathf.MoveTowardsAngle(walkYaw,Yaw(CoffeePoint(0,0,0)-foot),dt*315);
        avatar.Pose(foot,walkYaw,walkPhase,stride,s.clock,jog);
        float glance=Mathf.DeltaAngle(walkYaw,lookYaw);
        float engage=Mathf.InverseLerp(145,75,Mathf.Abs(glance))*Mathf.InverseLerp(1.7f,2.45f,footZoom);
        avatar.Glance(Mathf.Clamp(glance*.56f,-48,48)*engage,Mathf.Clamp((lookPitch-10)*.47f,-29,17)*engage,dt);
        if(!InsideMetro)TraceStep();
        if(walking&&buddy!=null)FollowLeader(dt,Flat(foot-start));
    }
    bool CameraObstacle(Vector3 p){
        if(InsideMetro)return !MetroClear(p)||p.y>MetroFloor+3.24f||p.y<MetroFloor+.14f;
        if(rooftop!=null)return !RoofClear(p,true);
        if(!footBelow&&NearRing(p)&&RingCamera(p))return true;
        if(!footBelow&&p.y>3.02f&&p.z> -86&&p.z<85&&Mathf.Abs(p.x)<108&&Landing(p)!=null)return true;
        var test=new Hull(p,0,.145f,.145f);
        if(!footBelow&&p.z>7100&&p.z<7560&&BridgeSurface(p,p.y,true,out _))return true;
        if(footBelow==garage&&p.y<s.p.y+1.76f&&test.Hits(CarAt(s.p,s.yaw)))return true;
        if(footBelow)return false;
        if(!touring&&p.y<1.65f&&trolleyHull.Hits(test))return true;
        if((p-playOrigin).sqrMagnitude<49){
            // Clip against the equipment's real height. A ray leaving the
            // moving rider starts inside the chute, so ignore its own proxy.
            var v=p-playOrigin;
            if(v.x> -2.6f&&v.x<3.63f&&Mathf.Abs(v.z)<.72f){
                if(riding)return false;
                return p.y<(v.x<-.69f?2.06f+.59f*(v.x+.69f):v.x<.44f?2.95f:BedLevel(v.x)+.32f);
            }
        }
        if((p-BookOrigin).sqrMagnitude<27*27){
            if(LibraryCamera(p,test))return true;
        }else if(p.x< -108.74f&&p.x> -119.2f&&p.z>14.55f&&p.z<47.45f){
            if(MarketCamera(p,test))return true;
        }else if(StationRoof(p)||foot.y<2&&solids.Hits(test)&&!AboveGallery(p)||p.y<.78f&&lowFurniture.Hits(test))return true;
        if(p.y>1.78f)return false;
        if(s.parking&&test.Hits(s.occupied))return true;
        foreach(var car in job.agents)
            if(car.cachedPosition.y>=0&&test.Hits(car.hull))return true;
        return false;
    }
    bool buddyOccluded;
    void ClearView(Vector3 eye,Vector3 direction,bool first){
        // Hide only when the camera enters the body or a very near torso
        // crosses the sightline. Hysteresis prevents toggling at the border.
        Vector3 v=eye-buddy.root.position;
        float radius=buddyOccluded?.405f:.335f;
        float chest=walkKid?1:.735f;
        float distance=Mathf.Clamp(-Vector3.Dot(Flat(v),Flat(direction))/
            Mathf.Max(.001f,Flat(direction).sqrMagnitude),0,first?.5f:.28f);
        v+=direction*distance;
        buddyOccluded=v.y>-.89f*chest&&v.y<.88f*chest&&Flat(v).sqrMagnitude<radius*radius;
        buddy.Visible(!buddyOccluded);
    }
    void WalkCamera(){
        if(StationRiding){StationLiftCamera();return;}
        if(InsideMetro)MetroLighting();
        else if(!park){
            Stream(foot);
            if(!footBelow&&NearWanan(foot))ApproachConcourse();
        }
        exposure.fixedExposure.value=InsideMetro?MetroEV:Mathf.Lerp(Daylight,10.79f,Mathf.InverseLerp(-33,-19,foot.x)*(footBelow?1:0));
        if(tray){CoffeeCamera();return;}
        Vector3 pivot=foot;
        if(riding&&walkKid)pivot=avatar.root.position-Vector3.up*(.87f*.735f);
        if(seatProgress>.58f){
            float size=walkKid?.735f:1;
            pivot=avatar.root.position-Vector3.up*(.87f*size);
        }
        if(touring){
            // Sit() positions the pelvis behind the standing reference.
            pivot=Vector3.Lerp(foot,avatar.root.position-Vector3.up*(walkKid?.64f:.87f),tourSeat);
        }
        if(touring&&tourSeat>.95f&&eyes)pivot+=Q(tourHeading)*P(0,.095f,.175f);
        if(eyes||spotting||ridingLift!=null){
            avatar.Visible(false);
            cam.nearClipPlane=.045f;cam.fieldOfView=spotting?SightFov:68;
            cam.transform.SetPositionAndRotation(pivot+Vector3.up*(stairOffset+(walkKid?1.155f:1.577f)+.012f*stride*Mathf.Cos(walkPhase*2*Mathf.PI)),Quaternion.Euler(lookPitch,lookYaw,0));
            ClearView(cam.transform.position,cam.transform.forward,true);
            return;
        }
        float close=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.58f,PortraitDistance,footZoom));
        // Compensate for the shaded face when the sun is behind the walker.
        if(!footBelow){
            float backlit=Mathf.Clamp01(Vector3.Dot(Q(walkYaw)*Vector3.forward,sunLight.transform.forward));
            exposure.fixedExposure.value-=.54f*close*backlit;
        }
        if(touring&&tourSeat>.9f&&close<1)pivot+=Flat(partner-foot)*.5f*(1-close);
        float target=Mathf.Lerp(walkKid?.88f:1.23f,walkKid?1.133f:1.554f,close);
        if(seatSite>=0&&seatProgress>.58f&&close<1){
            // Frame both people. Keep the boom above the backrest even
            // with the shorter child's lower seated pivot.
            float weight=(1-close)*Mathf.SmoothStep(0,1,(seatProgress-.58f)/.42f);
            pivot=Vector3.Lerp(pivot,SeatAt(seatSite).p,weight);
            target=Mathf.Lerp(target,.98f,weight);
        }
        if(storyLift>0)target=Mathf.Lerp(target,2.01f,storyLift*(1-close));
        var focus=pivot+Vector3.up*(target+stairOffset*(1-close));
        if(riding&&!walkKid&&close<1){
            // Wide two-shot, still orbiting freely with the mouse.
            var boy=walkers[1].root.position+Vector3.up*.21f;
            focus=Vector3.Lerp(focus,boy,(1-close)*.52f);
        }
        // Aim between the walkers only when there is room. Respect
        // a manual shoulder selection, close portraits and steep views.
        if(!touring&&!riding&&seatProgress==0&&shoulder==0&&frameTogether>0){
            float blend=frameTogether*Mathf.InverseLerp(1.7f,3.1f,footZoom)*Mathf.InverseLerp(36,12,-lookPitch);
            var aim=Flat(partner-foot)*(.45f*blend);
            if(aim.sqrMagnitude<.48f&&!CameraObstacle(focus+aim))focus+=aim;
        }
        // Ease between shoulders, clipping the pivot as well as the camera arm.
        float desired=shoulder*(walkKid?.34f:.47f)*(1-close);
        shoulderOffset=Mathf.MoveTowards(shoulderOffset,desired,Time.deltaTime*3.5f);
        var lateral=Q(lookYaw)*Vector3.right*Mathf.Sign(shoulderOffset);
        float shift=Mathf.Abs(shoulderOffset);
        if(shift>.001f){
            if(Physics.SphereCast(focus,.12f,lateral,out var wall,shift))shift=Mathf.Max(0,wall.distance-.035f);
            for(float d=.065f;d<shift+.065f;d+=.065f){
                float sample=Mathf.Min(shift,d);
                if(CameraObstacle(focus+lateral*sample)){shift=Mathf.Max(0,sample-.07f);break;}
            }
            focus+=lateral*shift;
        }
        var offset=Quaternion.Euler(lookPitch,lookYaw,0)*Vector3.back;
        float range=footZoom;
        if(riding&&!walkKid&&close<1)range+=Mathf.Max(0,(partner-foot).magnitude-2)*.57f*(1-close);
        // At a steep upward gaze, move from the normal boom to the
        // character's eye. Keep the camera clear of pavement and elevated decks.
        float tilt=Mathf.SmoothStep(0,1,Mathf.InverseLerp(20,59,-lookPitch));
        if(offset.y<-.005f){
            float baseY=foot.y+stairOffset;
            range=Mathf.Min(range,Mathf.Max(.22f,(focus.y-baseY-.22f)/-offset.y));
            range=Mathf.Lerp(range,.085f,tilt);
        }
        if(footBelow&&offset.y>0)range=Mathf.Min(range,1.03f/offset.y);
        if(Physics.SphereCast(focus,.13f,offset,out var hit,range))range=Mathf.Max(.41f,hit.distance-.08f);
        for(float d=.34f;d<range;d+=.12f){
            if(CameraObstacle(focus+offset*d)){
                range=d-.1f;break;
            }
        }
        cam.nearClipPlane=.047f;cam.fieldOfView=Mathf.Lerp(51,walkKid?27:31,close);
        // Pull in immediately at walls. Restore distance gradually after clearing them.
        if(cameraArm<0||range<cameraArm||close>.99f)cameraArm=range;
        else cameraArm=Mathf.MoveTowards(cameraArm,range,Time.deltaTime*6.8f);
        // At a tight garage bay the requested orbit may end inside the
        // shoulder. Shift up to eye level, then release as the boom recovers.
        float inside=close>.9f?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.27f,.68f,cameraArm));
        inside=Mathf.Max(inside,tilt);
        avatar.Visible(inside<.72f);
        focus+=Vector3.up*(inside*(walkKid?.275f:.347f));
        cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,68,inside);
        cam.transform.position=focus+offset*cameraArm;cam.transform.LookAt(focus);
        ClearView(cam.transform.position,cam.transform.forward,inside>.72f);
    }
}
