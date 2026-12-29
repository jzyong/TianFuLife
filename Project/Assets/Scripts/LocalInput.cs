using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public partial class Chengdu {
    // One device per seat. A missing pad never falls back to the keyboard.
    sealed class Seat {
        public Gamepad pad;
        public readonly bool keyboard;
        public bool kid;
        public int id;
        public bool Online=>keyboard||pad!=null&&pad.added&&pad.enabled;
        public Seat(Gamepad device,int index){keyboard=device==null;pad=device;id=index;kid=index%2==1;}
        public Command Read(Chengdu game)=>Online?game.ReadControls(pad):default;
    }
    struct Command {
        public Vector2 move,look;
        public float gas,lift,zoom;
        public bool ok,back,menu,action,map,swap,run,brake,sky,fly,extra,reset;
        public int step,side;
    }
    Command ReadControls(Gamepad g){
        if(!Application.isFocused&&!localAudit)return default;
        if(g!=null){
            var d=g.dpad;
            return new Command{
                move=g.leftStick.ReadValue(),look=g.rightStick.ReadValue(),
                gas=g.rightTrigger.ReadValue()-g.leftTrigger.ReadValue(),
                lift=(g.rightShoulder.isPressed?1:0)-(g.leftShoulder.isPressed?1:0),
                zoom=g.rightTrigger.ReadValue()-g.leftTrigger.ReadValue(),
                ok=g.buttonSouth.wasPressedThisFrame,back=g.buttonEast.wasPressedThisFrame,
                menu=g.startButton.wasPressedThisFrame,action=g.buttonWest.wasPressedThisFrame,
                map=g.selectButton.wasPressedThisFrame,swap=g.buttonNorth.wasPressedThisFrame,
                run=g.rightTrigger.isPressed||g.leftStickButton.isPressed,brake=g.buttonSouth.isPressed,
                sky=d.right.wasPressedThisFrame,fly=d.up.wasPressedThisFrame,
                reset=d.down.wasPressedThisFrame,extra=g.rightShoulder.wasPressedThisFrame,
                step=(d.down.wasPressedThisFrame?1:0)-(d.up.wasPressedThisFrame?1:0),
                side=(d.right.wasPressedThisFrame?1:0)-(d.left.wasPressedThisFrame?1:0)};
        }
        bool D(KeyCode k)=>Input.GetKeyDown(k);
        int H(KeyCode k)=>Input.GetKey(k)?1:0;
        var v=new Vector2(H(KeyCode.D)-H(KeyCode.A),H(KeyCode.W)-H(KeyCode.S));
        var look=new Vector2(H(KeyCode.RightArrow)-H(KeyCode.LeftArrow),H(KeyCode.UpArrow)-H(KeyCode.DownArrow));
        if(Input.GetMouseButton(1))look+=new Vector2(Input.GetAxis("Mouse X"),Input.GetAxis("Mouse Y"))*.7f;
        return new Command{move=Vector2.ClampMagnitude(v,1),look=look,gas=v.y,lift=H(KeyCode.E)-H(KeyCode.Q),
            zoom=Input.mouseScrollDelta.y*8,ok=D(KeyCode.Return)||D(KeyCode.KeypadEnter),
            back=D(KeyCode.Backspace)||D(KeyCode.Escape),menu=D(KeyCode.Escape),action=D(KeyCode.E),
            map=D(KeyCode.M),swap=D(KeyCode.T),run=H(KeyCode.LeftShift)>0,brake=H(KeyCode.Space)>0,
            sky=D(KeyCode.K),fly=D(KeyCode.F3),extra=D(KeyCode.F),reset=D(KeyCode.R),
            step=(D(KeyCode.DownArrow)?1:0)-(D(KeyCode.UpArrow)?1:0),
            side=(D(KeyCode.RightArrow)?1:0)-(D(KeyCode.LeftArrow)?1:0)};
    }
    readonly List<Seat> seats=new();
    bool lobby;
    Gamepad soloPad;
    Command solo;
    bool InLocal=>players.Count!=0;
    // Request dependencies while people choose seats. Keep the asset
    // handles for repeat visits, without instantiating more scene objects.
    ResourceRequest adultAssets,childAssets,contactAssets;
    void Join(Gamepad g){
        if(seats.Count==4)return;
        foreach(var seat in seats)if(seat.pad==g)return;
        if(seats.Count==0){
            adultAssets??=Resources.LoadAsync<GameObject>("Models/LinWalk");
            childAssets??=Resources.LoadAsync<GameObject>("Models/XiaoWalk");
            contactAssets??=Resources.LoadAsync<Shader>("ParkContact");
        }
        seats.Add(new Seat(g,seats.Count));
    }
    void OpenLobby(Gamepad g){
        if(park||train||photoAngle>=0||menu!=0||riding||ridingLift!=null||rooftop!=null||touring||seated){
            Tell("请先回到城市自由活动");return;
        }
        StopContacts();engine.volume=siren.volume=0;
        seats.Clear();Join(g);lobby=true;openingVisible=false;
        if(rear)rear.enabled=false;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    void UpdateLobby(){
        if(Input.GetKeyDown(KeyCode.Space))Join(null);
        foreach(var g in Gamepad.all)if(g.startButton.wasPressedThisFrame)Join(g);
        for(int i=seats.Count-1;i>=0;i--){
            var slot=seats[i];var c=slot.Read(this);
            if(!slot.Online||c.back){
                seats.RemoveAt(i);
                for(int j=i;j<seats.Count;j++)seats[j].id=j;
                continue;
            }
            if(c.side!=0||c.swap)slot.kid=!slot.kid;
            if(i==0&&c.ok){StartLocal();return;}
        }
        if(seats.Count==0||Input.GetKeyDown(KeyCode.F2)){lobby=false;seats.Clear();WalkCursor();}
    }
    bool PlayInput(){
        if(lobby){UpdateLobby();return true;}
        if(InLocal){LocalInput();return true;}
        if(Input.GetKeyDown(KeyCode.F4)){
            soloAdaptive=!soloAdaptive;sampleTime=samples=0;qualityWait=2;
            Tell(soloAdaptive?"智能画质已开启":"已切换手动画质");
        }
        if(Input.GetKeyDown(KeyCode.G))soloAdaptive=false;
        if(soloAdaptive)AdaptQuality(Time.unscaledDeltaTime);
        var g=Gamepad.current;
        soloPad=g!=null&&g.added?g:null;
        solo=soloPad==null?default:ReadControls(soloPad);
        if(tray){CoffeeInput();return true;}
        if(menu!=0&&solo.back){if(menu==5)CloseChart();else menu=0;WalkCursor();return true;}
        if(flying){Fly(Input.GetKeyDown(KeyCode.F3)?ReadControls(null):FlightCommand());return true;}
        if(menu==0&&(Application.isFocused||localAudit)){
            if(Input.GetKeyDown(KeyCode.F2)){OpenLobby(null);return true;}
            foreach(var pad in Gamepad.all)if(pad.startButton.wasPressedThisFrame){OpenLobby(pad);return true;}
        }
        if(menu!=0||photoAngle>=0)return false;
        if(Input.GetKeyDown(KeyCode.F3)||solo.fly){LaunchDrone();return true;}
        if(!InsideMetro&&solo.map&&!train&&!park){ShowRoute();return true;}
        if(solo.sky){s.sky=(s.sky+1)%SkyCount;LightPreset();}
        if(solo.reset&&!walking&&!train)RepairHere();
        if(solo.extra&&!walking&&!park&&!train){if(s.pilot)TakeWheel();else ResumeGuidance();}
        return false;
    }
    bool flying,returningFlight;
    Vector3 launch,air,velocityAir;
    float droneYaw,dronePitch,droneFov,oldFov;
    Command FlightCommand(){
        var c=ReadControls(null);
        if(soloPad!=null){
            c.move=Vector2.ClampMagnitude(c.move+solo.move,1);c.look+=solo.look;
            c.lift+=solo.lift;c.zoom+=solo.zoom;c.back|=solo.back;c.run|=solo.run;
            c.sky|=solo.sky;c.fly|=solo.fly;
        }
        return c;
    }
    void LaunchDrone(){
        if(park||train||(walking?footBelow||riding||ridingLift!=null||touring||seated:garage||Mathf.Abs(s.speed)>.15f)){
            Tell("请在室外步行或停车后起飞");return;
        }
        if(!walking){TakeWheel();s.speed=0;}
        StopContacts();engine.volume=siren.volume=0;
        throttle=turn=0;inputStep=footVelocity=Vector3.zero;
        launch=air=(walking?foot:s.p)+Vector3.up*4;
        velocityAir=Vector3.zero;droneYaw=walking?lookYaw:s.yaw;dronePitch=22;
        oldFov=cam.fieldOfView;droneFov=62;flying=true;returningFlight=false;hideHud=false;
        if(rear)rear.enabled=false;
        if(glass)glass.gameObject.SetActive(true);
        if(walking)avatar.Visible(true);
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    void Fly(Command c){
        float dt=Mathf.Min(.08f,Time.unscaledDeltaTime);
        if(c.sky){s.sky=(s.sky+1)%SkyCount;LightPreset();}
        if(c.back||c.fly)returningFlight=true;
        if(returningFlight){
            float d=Vector3.Distance(air,launch);
            air=Vector3.MoveTowards(air,launch,dt*Mathf.Max(28,d*2));
            if((air-launch).sqrMagnitude<.01f){
                flying=false;cam.fieldOfView=oldFov;Stream(launch,true);WalkCursor();
                Tell("已返航");return;
            }
        }else{
            droneYaw+=c.look.x*105*dt;
            dronePitch=Mathf.Clamp(dronePitch-c.look.y*77*dt,-28,89);
            droneFov=Mathf.Clamp(droneFov-c.zoom*48*dt,21,85);
            var goal=Q(droneYaw)*P(c.move.x,c.lift*.64f,c.move.y)*(c.run?83:18);
            velocityAir=Vector3.Lerp(velocityAir,goal,1-Mathf.Exp(-6*dt));
            air+=velocityAir*dt;
            air.x=Mathf.Clamp(air.x,-5600,2350);air.z=Mathf.Clamp(air.z,-11550,13000);air.y=Mathf.Clamp(air.y,3,480);
        }
    }
    Mesh lightDot;
    Material warmDot;
    readonly List<Matrix4x4> airLights=new();
    void DrawDistantLights(){
        if(s.sky!=3||air.y<65)return;
        if(!lightDot){
            var point=Part(city,"ffcf85!",Vector3.zero,Vector3.one,0,false,PrimitiveType.Sphere);
            lightDot=point.GetComponent<MeshFilter>().sharedMesh;
            warmDot=point.GetComponent<Renderer>().sharedMaterial;warmDot.enableInstancing=true;
            Destroy(point.gameObject);
        }
        // Distant lamps read as points of light from above. Do not allocate
        // hundreds of HDRP local lights or give them four shadow maps each.
        var settings=new RenderParams(warmDot){camera=cam,shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off,receiveShadows=false};
        airLights.Clear();
        foreach(var id in resident)if(lanterns.TryGetValue(id,out var lights))foreach(var entry in lights){
            float d=(entry.pos-air).magnitude;
            if(d>1150||d<85)continue;
            airLights.Add(Matrix4x4.TRS(entry.pos,Quaternion.identity,Vector3.one*Mathf.Clamp(d*.0025f,.36f,2)));
            if(airLights.Count==480){Graphics.RenderMeshInstanced(settings,lightDot,0,airLights);airLights.Clear();}
        }
        if(airLights.Count>0)Graphics.RenderMeshInstanced(settings,lightDot,0,airLights);
    }
    void DroneView(){
        cam.transform.SetPositionAndRotation(air,Quaternion.Euler(dronePitch,droneYaw,0));
        cam.fieldOfView=droneFov;exposure.fixedExposure.value=Daylight;
        Stream(air);WaterfrontView();DrawTrees();DrawDistantLights();
    }
}
