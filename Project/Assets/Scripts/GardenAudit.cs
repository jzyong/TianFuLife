using System.Collections;
using UnityEngine;
public partial class Chengdu {
    IEnumerator GardenRun(string dir){
        System.IO.Directory.CreateDirectory(dir);
        Physics.SyncTransforms();inspecting=true;hideHud=true;
        SelectCar(0);Navigate(4);
        for(int j=0;j<145000&&!s.parked&&s.pilot&&s.held<18;j++){
            if(j<1600){FixedUpdate();Physics.SyncTransforms();}
            else {s.clock+=.02f;Drive(.02f);Traffic(.02f);}
        }
        Debug.Log($"AUDIT arrival {Labels[4]} {s.parked} {s.p}");
        PlazaArrival();
        yield return GardenAudit(dir);
        Application.Quit();
    }
    void PlazaArrival(){
        if(!s.parked)return;
        Physics.SyncTransforms();
        Leave();
        if(!walking)return;
        var start=foot;
        Debug.Log($"AUDIT plaza bay {CentreUV(s.p)} yaw {s.yaw} exit {CentreUV(start)}");
        bool Reach(float x,float z){
            var goal=CentrePoint(x,0,z);
            for(int i=0;i<1800&&(Flat(goal-foot)).sqrMagnitude>.0225f;i++){
                inputStep=Flat(goal-foot).normalized*3.45f;
                WalkTick(.02f);
            }
            return Flat(goal-foot).sqrMagnitude<.04f;
        }
        // Walk parallel to the parked car before crossing in front of it.
        var ahead=CentreUV(start+Q(s.yaw)*Vector3.forward*3.7f);
        bool ok=Reach(ahead.x,ahead.z)&&Reach(282,7)&&Reach(216,7);
        Debug.Log($"AUDIT plaza parking walk {ok} at {CentreUV(foot)}");
        inputStep=footVelocity=Vector3.zero;foot=start;Board();
    }
    IEnumerator GardenAudit(string dir){
        bool saved=inspecting,hud=hideHud;int level=quality,sky=s.sky;
        var pos=cam.transform.position;var rot=cam.transform.rotation;
        float fov=cam.fieldOfView,near=cam.nearClipPlane;
        inspecting=hideHud=true;Quality(2);s.sky=0;LightPreset();cam.nearClipPlane=.09f;
        void Load(Vector3 p){for(int i=0;i<54;i++)Stream(p,true);}
        IEnumerator Shot(string label,Vector3 eye,Vector3 aim,float lens){
            cam.transform.position=eye;cam.transform.LookAt(aim);cam.fieldOfView=lens;
            yield return Capture(dir,label);
        }
        Load(Junction);
        bool path=true;
        for(int i=0;i<=66;i++)path&=CanStand(teaCourt+P(0,.04f,-12+i*.25f),false);
        bool seats=!CanStand(teaCourt+XZ(2.75f,0),false)&&!CanStand(teaCourt-XZ(2.75f,0),false)&&StreetHit(CarAt(teaCourt,0));
        Debug.Log($"AUDIT pavilion passage {path} seats {seats}");
        yield return Shot("pavilion",P(-22,1.62f,21),P(-25,2.48f,32),53);
        s.sky=1;LightPreset();
        yield return Shot("timber",P(-26,1.58f,30),P(-22,1.95f,33),67);
        s.sky=0;LightPreset();
        yield return Shot("verge",P(-95,1.65f,12),P(-105,1.56f,60),53);
        yield return Shot("treeLine",P(-138,15,141),P(-108,0,176),58);
        yield return Shot("junction",P(-215,2.83f,172.7f),P(-181,2.8f,173),46);
        yield return Shot("gateWalk",P(-100,1.92f,2.1f),P(-80,1.91f,0),51);
        Load(Places[4]);
        bool clear=true,blocked=true;
        for(int z=-172;z<173;z+=4){
            blocked&=solids.Hits(Foot(CentrePoint(189,0,z)));
            clear&=!solids.Hits(Foot(CentrePoint(232,0,z)));
        }
        bool roadFree=true;
        for(int z=-66;z<69;z+=2)roadFree&=!solids.Hits(CarAt(CentrePoint(293,0,z),centreYaw));
        Debug.Log($"AUDIT plaza walkway {clear} wall {blocked} road {roadFree}");
        yield return Shot("loop",CentrePoint(340,9,-233),CentrePoint(395,3,-163),69);
        yield return Shot("eastLot",CentrePoint(439,6,-34),CentrePoint(258,4,0),63);
        yield return Shot("plaza",CentrePoint(474,3,12),CentrePoint(210,40,0),65);
        yield return Shot("centre",CentrePoint(564,22,169),CentrePoint(170,38,14),51);
        yield return Shot("crest",CentrePoint(511,290,-445),CentrePoint(0,30,40),51);
        yield return Shot("entrance",CentrePoint(278,1.65f,16),CentrePoint(211,29,1),66);
        s.sky=1;LightPreset();
        yield return Shot("centreSun",CentrePoint(399,7,-74),CentrePoint(193,33,21),65);
        cam.transform.SetPositionAndRotation(pos,rot);cam.fieldOfView=fov;cam.nearClipPlane=near;
        inspecting=saved;hideHud=hud;Quality(level);s.sky=sky;LightPreset();Load(s.p);
    }
}
