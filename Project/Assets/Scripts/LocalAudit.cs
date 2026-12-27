using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public partial class Chengdu {
    bool localAudit;
    // Runs in the built player with -localtest <folder>. Devices here are
    // virtual. This exercises routing and split rendering, not hardware drivers.
    IEnumerator LocalCheck(string dir){
        System.IO.Directory.CreateDirectory(dir);
        localAudit=true;openingVisible=false;
        // The standalone test can launch behind a terminal. Its synthetic
        // devices must keep receiving events while this player is unfocused.
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        int failures=0;
        void Check(string name,bool pass){
            if(!pass)failures++;
            Debug.Log("LOCAL "+name+" "+pass);
        }
        IEnumerator Profile(string title){
            // Leave the capture/readback frame before sampling gameplay.
            for(int i=0;i<6;i++)yield return null;
            double start=Time.realtimeSinceStartupAsDouble;
            var frames=new double[52];double prev=start;
            for(int i=0;i<frames.Length;i++){
                yield return null;
                double now=Time.realtimeSinceStartupAsDouble;
                frames[i]=1000*(now-prev);prev=now;
            }
            System.Array.Sort(frames);
            Debug.Log($"LOCAL PERF {title} {Screen.width}x{Screen.height} {frames.Length/(prev-start):F1}fps p95 {frames[49]:F1}ms peak {frames[51]:F1}ms allocated {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576}MiB");
        }
        var pads=new Gamepad[4];
        for(int i=0;i<4;i++)pads[i]=InputSystem.AddDevice<Gamepad>();
        IEnumerator Push(int n,GamepadButton key){
            InputSystem.QueueStateEvent(pads[n],new GamepadState().WithButton(key));
            yield return null;
            if(key==GamepadButton.Start)Debug.Log($"PAD start {n} enabled={pads[n].enabled} focused={Application.isFocused} current={pads[n]==Gamepad.current} pressed={pads[n].startButton.wasPressedThisFrame} seats={seats.Count}");
            InputSystem.QueueStateEvent(pads[n],new GamepadState());
            yield return null;
        }
        SelectCar(0);s.basement=false;s.p=P(-1644,.04f,1080);s.yaw=0;s.sky=3;s.speed=0;
        LightPreset();Sync();for(int i=0;i<50;i++)Stream(s.p,true);
        yield return Capture(dir,"night");
        Check("night beams",lamps[0].enabled&&lamps[1].enabled);
        Time.timeScale=0;foreach(var l in lamps)l.enabled=false;
        yield return Capture(dir,"night-off");
        foreach(var l in lamps)l.enabled=true;
        s.view=1;yield return Capture(dir,"cab");s.view=0;
        Time.timeScale=1;Sync();
        LaunchDrone();Check("takeoff",flying);
        air+=P(0,182,-160);dronePitch=37;
        yield return Capture(dir,"sky-night");
        s.sky=0;LightPreset();yield return Capture(dir,"sky-day");
        yield return Profile("solo-air");
        returningFlight=true;
        for(int i=0;i<480&&flying;i++)yield return null;
        Check("return",!flying);
        yield return Push(0,GamepadButton.Start);
        Check("lobby",lobby&&seats.Count==1);
        for(int i=1;i<4;i++)yield return Push(i,GamepadButton.Start);
        yield return Capture(dir,"lobby");
        yield return Push(0,GamepadButton.South);
        Check("four seats",players.Count==4);
        if(players.Count!=4){Application.Quit(1);yield break;}
        var a=players[0];var b=players[1];var c=players[2];var d=players[3];
        var still=b.At;var before=a.At;
        InputSystem.QueueStateEvent(pads[0],new GamepadState{leftStick=Vector2.up});
        for(int i=0;i<10;i++)yield return null;
        InputSystem.QueueStateEvent(pads[0],new GamepadState());
        yield return null;
        Check("independent movement",a.At!=before&&b.At==still);
        yield return Push(1,GamepadButton.Start);
        Check("personal menu",b.menu&&!a.menu);
        yield return Capture(dir,"menu");
        yield return Push(1,GamepadButton.East);
        yield return Push(3,GamepadButton.DpadUp);Check("no multiplayer flight",!flying);
        yield return Capture(dir,"park");yield return Profile("garden");
        InputSystem.RemoveDevice(pads[3]);yield return null;
        Check("disconnected",!d.seat.Online);
        pads[3]=InputSystem.AddDevice<Gamepad>();
        yield return Push(3,GamepadButton.Start);
        Check("rebind",d.seat.Online&&d.seat.pad==pads[3]&&players[3]==d);
        if(d.menu)yield return Push(3,GamepadButton.East);
        EnterVehicle(c);
        var origin=c.At;
        InputSystem.QueueStateEvent(pads[2],new GamepadState{rightTrigger=1});
        for(int frame=0;frame<24;frame++)yield return null;
        InputSystem.QueueStateEvent(pads[2],new GamepadState());
        Check("drive",Flat(c.At-origin).magnitude>.025f);
        c.car.speed=0;c.car.chassis=new Chassis();
        GoTo(c,Pad(.5f,0,-4.5f),false);
        Check("gather park",!c.driving&&(c.At-playOrigin).magnitude<10);
        for(int i=0;i<4;i++){
            var p=players[i];p.pos=Entries[i];GardenUse(p);
            Check("ride "+i,p.ride==i&&(Entries[i]-playOrigin).sqrMagnitude<7*7);
        }
        yield return Capture(dir,"rides");
        foreach(var p in players)if(p.ride>=0)LeaveRide(p);
        a.pos=dogs[0].body.position;DogAction(a,false);
        Check("pet",dogs[0].owner==a&&PetDog(a));ReleaseDog(a);
        Invite(a,4);Reply(b,true);BeginActivity();eventTime=1;
        foreach(var point in marks){a.pos=point;TickActivity(.02f);}
        Check("hunt",found.Count==marks.Count&&found.Count>0);EndActivity();
        Invite(a,3);Reply(b,true);BeginActivity();eventTime=1;
        Check("run",Runner(a)&&Runner(b)&&!Runner(c));
        foreach(var point in marks){
            a.pos=point-Vector3.forward*.2f;TickActivity(.02f);
            a.pos=point+Vector3.forward*.2f;TickActivity(.02f);
        }
        Check("run finish",a.place==1);EndActivity();
        EnterVehicle(a);var parked=a.car;var start=b.At;
        a.laps=1;
        yield return Push(0,GamepadButton.Start);
        for(int k=0;k<4;k++)yield return Push(0,GamepadButton.DpadDown);
        yield return Push(0,GamepadButton.South);
        Check("invite sent",pendingInvite&&inviter==a);
        yield return Push(1,GamepadButton.North);yield return Push(2,GamepadButton.East);
        Check("invite reply",group.Contains(b)&&c.declined&&!group.Contains(c));
        yield return Push(0,GamepadButton.North);
        if(!a.Racing){Debug.LogError("LOCAL invite flow failed");Application.Quit(1);yield break;}
        Check("isolated",a.Racing&&b.Racing&&!c.Racing&&!d.Racing);
        yield return Capture(dir,"circuit");
        eventTime=1;yield return Profile("race-park");
        a.car.p=marks[2];TickActivity(.02f);Check("skip denied",a.check==0);
        for(int i=0;i<marks.Count;i++){
            a.car.p=marks[i]-GateAxis(i)*.2f;TickActivity(.02f);
            a.car.p=marks[i]+GateAxis(i)*.2f;TickActivity(.02f);
        }
        Check("lap finish",a.place==1);
        Check("finish cannot repeat",Rank(a)==1&&Rank(b)==2);
        Withdraw(b);Check("withdraw",!b.Racing&&b.At==start);
        EndActivity();Check("resume",a.car==parked&&a.driving);
        Invite(b,2);Reply(a,true);BeginActivity();
        yield return Capture(dir,"sprint");Check("sprint",a.Racing&&marks.Count==9);
        eventTime=1;
        foreach(var point in marks){
            a.car.p=point-sprintAxis*.2f;TickActivity(.02f);
            a.car.p=point+sprintAxis*.2f;TickActivity(.02f);
        }
        Check("sprint finish",a.place==1);
        EndActivity();
        s.sky=3;LightPreset();
        for(int i=0;i<4;i++)GoTo(players[i],Places[i+1],false);
        for(int i=0;i<65;i++)yield return null;
        Check("cross town",centres.Count==4&&centres.TrueForAll(k=>!tiles.ContainsKey(k)||resident.Contains(k)));
        yield return Capture(dir,"across");yield return Profile("cross-town");
        var teammate=b.At;GoTo(a,teammate,false);
        Check("reunite",b.At==teammate&&(a.At-b.At).magnitude<10);
        Check("different devices",a.seat.pad!=b.seat.pad);
        for(int i=0;i<4;i++)GoTo(players[i],Pad(i-1.5f,0,-4.2f),false);
        yield return Capture(dir,"reunion");
        EndLocal();Check("single restored",!InLocal&&body.gameObject.activeSelf);
        for(int n=2;n<=3;n++){
            Join(null);for(int i=1;i<n;i++)Join(pads[i]);StartLocal();
            Check("mixed "+n,players.Count==n&&seats[0].keyboard);
            if(n==2){EnterVehicle(players[0]);EnterVehicle(players[1]);}
            yield return Capture(dir,"mixed"+n);EndLocal();
        }
        foreach(var pad in pads)InputSystem.RemoveDevice(pad);
        Debug.Log("LOCAL COMPLETE failures="+failures);Application.Quit(failures==0?0:1);
    }
}
