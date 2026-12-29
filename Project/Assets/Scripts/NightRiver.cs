using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public partial class Chengdu {
    const int SkyCount=4;
    ScreenSpaceReflection reflections;
    Bloom cityBloom;
    HDAdditionalCameraData driverSettings;
    // The rear feed has its own frame settings. Enable the reflection pass
    // only for the main view near water and only on High and Ultra.
    void WaterfrontSettings(UnityEngine.Rendering.VolumeProfile profile){
        driverSettings=cam.GetComponent<HDAdditionalCameraData>();
        driverSettings.customRenderingSettings=true;
        driverSettings.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.SSR]=true;
        driverSettings.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.PlanarProbe]=true;
        driverSettings.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.PlanarProbe,true);
        reflections=profile.Add<ScreenSpaceReflection>();
        reflections.enabled.Override(false);reflections.reflectSky.Override(false);
        reflections.depthBufferThickness.Override(.035f);reflections.screenFadeDistance.Override(.14f);
        cityBloom=profile.Add<Bloom>();
        cityBloom.threshold.Override(.93f);cityBloom.intensity.Override(.17f);
        cityBloom.active=false;
    }
    // Only a small set of nearby lights is rendered. Anchor positions live
    // with the collision layout so unloading and revisiting a tile is stable.
    readonly Dictionary<Vector2Int,List<(Vector3 pos,int style)>> lanterns=new();
    readonly Light[] lampPool=new Light[28];
    readonly (Vector3 pos,int style,float distance)[] closest=new (Vector3,int,float)[28];
    Vector3 lastEye;
    int lampLimit;
    bool lampsDirty;
    void RegisterLamp(Vector3 p,int style){
        var id=Index(p);
        if(!lanterns.TryGetValue(id,out var lamps))lanterns.Add(id,lamps=new());
        lamps.Add((p,style));
    }
    void SelectLanterns(Vector3 eye){
        int limit=quality==0?5:quality==1?10:quality==2?20:28;
        if(!InLocal&&!lampsDirty&&lampLimit==limit&&(lastEye-eye).sqrMagnitude<4)return;
        lampsDirty=false;lastEye=eye;lampLimit=limit;
        int count=0;
        for(int slot=0;slot<(InLocal?players.Count:1);slot++){
        var origin=InLocal?players[slot].At:eye;
        var key=Index(origin);
        int start=count,quota=InLocal?Mathf.Max(1,limit/players.Count):limit;
        for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
            if(!lanterns.TryGetValue(key+new Vector2Int(x,z),out var points))continue;
            foreach(var (p,style) in points){
                float dist=(origin-p).sqrMagnitude;
                bool used=false;
                for(int j=0;j<start;j++)if(closest[j].pos==p)used=true;
                if(used||count==start+quota&&dist>=closest[count-1].distance)continue;
                if(dist>185*185||count==limit&&dist>=closest[count-1].distance)continue;
                int i=Mathf.Min(start+quota-1,count);
                while(i>start&&closest[i-1].distance>dist){closest[i]=closest[i-1];i--;}
                closest[i]=(p,style,dist);count=Mathf.Min(count+1,start+quota);
            }
            }
        }
        for(int i=0;i<lampPool.Length;i++){
            var lamp=lampPool[i];
            if(i>=count){if(lamp)lamp.enabled=false;continue;}
            if(!lamp){
                var go=Root("Evening lighting",city).gameObject;
                lamp=lampPool[i]=go.AddComponent<Light>();lamp.type=LightType.Point;
                go.AddComponent<HDAdditionalLightData>();lamp.shadows=LightShadows.None;
            }
            var point=closest[i];bool tall=point.style==0;
            lamp.transform.position=point.pos;
            lamp.range=point.style==6?5.8f:tall?18:point.style==3?14:10;
            lamp.color=point.style==6?new Color(1,.68f,.38f):point.style>=4?new Color(1,.925f,.78f):point.style==1?new Color(.74f,.89f,1):tall?new Color(1,.84f,.62f):new Color(1,.57f,.26f);
            lamp.intensity=point.style==6?2470:point.style==5?6600:point.style==4?21900:tall?15700:point.style==3?4100:930;
            lamp.enabled=true;
        }
    }
    PlanarReflectionProbe mirrorWater;
    Vector3 previousMirrorEye;
    Quaternion previousMirrorAim;
    int lastMirrorSky=-1,mirrorFrame;
    void RiverMirror(Vector3 eye,bool active){
        if(!active){if(mirrorWater)mirrorWater.enabled=false;return;}
        if(!mirrorWater){
            var host=Root("锦江 · 兴隆湖水面倒影",city);
            host.position=P(-1592,.012f,7384);
            mirrorWater=host.gameObject.AddComponent<PlanarReflectionProbe>();
            mirrorWater.mode=ProbeSettings.Mode.Realtime;
            mirrorWater.realtimeMode=ProbeSettings.RealtimeMode.OnDemand;
            mirrorWater.settingsRaw.proxySettings.mirrorRotationProxySpace=Quaternion.Euler(-90,0,0);
            mirrorWater.settingsRaw.proxySettings.mirrorPositionProxySpace=Vector3.zero;
            mirrorWater.influenceVolume.boxSize=P(640,.085f,640);
            mirrorWater.influenceVolume.boxBlendDistancePositive=mirrorWater.influenceVolume.boxBlendDistanceNegative=P(30,0,30);
            mirrorWater.settingsRaw.resolutionScalable.useOverride=true;
            mirrorWater.settingsRaw.resolutionScalable.@override=PlanarReflectionAtlasResolution.Resolution512;
            mirrorWater.settingsRaw.cameraSettings.culling.cullingMask=~(1<<DetailLayer);
            mirrorWater.settingsRaw.cameraSettings.customRenderingSettings=true;
            foreach(var item in new[]{FrameSettingsField.ShadowMaps,FrameSettingsField.SSR,FrameSettingsField.SSAO,
                    FrameSettingsField.Volumetrics,FrameSettingsField.PlanarProbe}){
                mirrorWater.frameSettingsOverrideMask.mask[(uint)item]=true;
                mirrorWater.frameSettings.SetEnabled(item,false);
            }
            mirrorWater.fadeDistance=525;
        }
        var plane=InHall(eye)?Hall(80,.042f,0):eye.z<0?BookPoint(-84,.014f,0):P(-1592,.012f,7384);
        if((mirrorWater.transform.position-plane).sqrMagnitude>1){
            mirrorWater.enabled=false;
            mirrorWater.transform.position=plane;
        }
        var aim=cam.transform.rotation;
        int age=Time.frameCount-mirrorFrame;
        if(!mirrorWater.enabled||s.sky!=lastMirrorSky||age>=18||
           (age>=(quality==3?1:3)&&((eye-previousMirrorEye).sqrMagnitude>.0064f||Quaternion.Angle(aim,previousMirrorAim)>.65f))){
            mirrorWater.enabled=true;mirrorWater.RequestRenderNextUpdate();mirrorFrame=Time.frameCount;
            previousMirrorAim=aim;previousMirrorEye=eye;lastMirrorSky=s.sky;
        }
    }
    bool WaterfrontActive;
    void WaterfrontView(){
        var eye=cam.transform.position;
        bool near=quality>=2&&!park&&(InHall(eye)||Flat(eye-XZ(-1592,7384)).sqrMagnitude<330*330||
                   Flat(eye-BookOrigin).sqrMagnitude<315*315);
        if(s.sky==3&&!park)SelectLanterns(eye);
        LakeLife(eye);RiverBird(eye);
        ExhibitionView(eye);
        SalonReflection(eye);
        RiverMirror(eye,near&&eye.y>.14f);
        if(WaterfrontActive==near)return;
        WaterfrontActive=near;reflections.enabled.value=near;
        driverSettings.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.SSR,near);
    }
    // Mat() caches these shared instances across streamed chunks, including
    // tiles that are loaded after the player has changed the time of day.
    const string bridgeWhite="d7d8ceCove",bridgeAmber="b98356Cove",bridgeBlue="a4bdcfCove";
    const string room="435766Room",office="586e7aRoom",shade="344453Room";
    void CityLights(bool night){
        cityBloom.active=night;
        lampsDirty=true;
        if(!night||park)foreach(var lamp in lampPool)if(lamp)lamp.enabled=false;
        void Set(string key,Color color,float power){
            var surface=Mat(key);
            surface.SetColor("_EmissiveColor",night?color*power:Color.black);
        }
        Set(bridgeWhite,new Color(.68f,.83f,1),8400);
        Set("bf4632Ring",new Color(1,.068f,.015f),2950);
        Set(bridgeAmber,new Color(1,.265f,.033f),6850);
        Set(lanternPaper,new Color(1,.105f,.02f),840);
        Set(bridgeBlue,new Color(.12f,.34f,1),1200);
        Set(seaGold,new Color(1,.55f,.13f),1250);
        Set(seaPearl,new Color(1,.93f,.72f),930);
        Set(seaRed,new Color(1,.091f,.036f),820);
        Set(seaAmber,new Color(1,.62f,.11f),975);
        Set(room,new Color(1,.55f,.26f),1070);
        Set(office,new Color(.58f,.76f,1),512);
        Set(shade,new Color(1,.69f,.4f),275);
    }
    // Narrow openings inset between the existing verticals. The sequence is
    // deterministic and independent of tile order and the traffic RNG.
    static void Apartments(Batch b,Vector3 p,float w,float d,float h,float angle,int nx,int nz){
        var rot=Q(angle);
        int seed=Mathf.RoundToInt(p.x*31+p.z*371);
        // Vary lift overruns, service rooms and recessed crown bands.
        int profile=Mathf.Abs(seed%5);
        if(h>28){
            float extra=1.1f+profile*.61f;
            b.Box("829199",p+Vector3.up*(h+.16f),P(w+.46f,.31f,d+.46f),angle);
            b.Box("435766",p+rot*P(-w*.17f,h+extra*.5f,d*.11f),P(w*.29f,extra,d*.3f),angle);
            b.Box("c4b9a9",p+rot*P(-w*.17f,h+extra,d*.11f),P(w*.316f,.31f,d*.325f),angle);
            if(profile==1||profile==4)b.Box(office,p+Vector3.up*(h-.51f),P(w+.38f,.124f,d+.38f),angle,true);
        }
        for(int side=0;side<4;side++){
            var outward=rot*Q(90*side)*Vector3.forward;
            int count=side%2==0?nx:nz;
            float width=side%2==0?w:d,offset=(side%2==0?d:w)*.5f;
            var axis=Right(outward);
            var col=axis*(width/count);
            if(h>23&&count>3){
                for(int k=0;k<count;k+=profile%3+3){
                    var spine=p+outward*(offset+.221f)+col*(k+.5f-count*.5f);
                    b.Box(profile%2==0?"a99887":"657780",spine+Vector3.up*h*.5f,
                        P(.65f,h+.62f,.31f),angle+90*side);
                }
            }
            for(int row=1;row*3.25f+3<h;row++){
                var face=p+outward*(offset+.052f)+Vector3.up*(2+row*3.25f);
                for(int i=1;i<count;i++){
                    uint key=unchecked((uint)(seed+side*10009+row*89+i)*2654435761u);
                    key^=key>>16;
                    if(key%13>=4)continue;
                    float along=i/(float)count-.5f;
                    var pos=face+along*width*axis;
                    var dx=col*(key%6==0?.178f:.358f);
                    var dy=Vector3.up*(key%4==0?.55f:.803f);
                    b.Face(key%7<2?office:key%5<2?room:shade,pos-dx-dy,pos+dx-dy,pos+dx+dy,pos-dx+dy);
                }
            }
        }
    }
}
