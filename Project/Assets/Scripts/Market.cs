using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
public partial class Chengdu {
    // Fictional tenant names. Unit centres are 8 m apart along the frontage.
    static readonly string[] shops={"小满生鲜","邻里诊所","青禾理发","爪印宠物"};
    // 当季鲜果 今日鲜蔬 收银 服务台 全科 等候区 洗护 生活馆
    static readonly Vector3 ShopBase=P(-111,.135f,31);
    static Vector3 Shop(float along,float depth,float height=0)=>ShopBase+P(-depth,height,along);
    static bool InMarket(Vector3 p)=>p.x> -119.2f&&p.x< -111&&p.z>14.8f&&p.z<47.2f;
    static bool RetailEdge(Vector3 p)=>p.x> -120&&p.x< -101&&p.z>13&&p.z<49;
    // Approximate the west sidewalk edge on the three OSM segments. The
    // paving overlaps its outer 20 cm but stays below the pedestrian surface.
    static float MarketEdge(float z)=>z<30.72f?-98.84f+4.41f*z/30.72f:
        z<47.3f?-94.43f-4.41f*(z-30.72f)/16.58f:-98.84f-6.61f*(z-47.3f)/14.86f;
    static float RetailGround(Vector3 p){
        if(p.z<14||p.z>48||p.x< -118.55f||p.x>MarketEdge(p.z)-4.15f)return .04f;
        return p.x< -109.7f?.135f:.133f;
    }
    readonly System.Collections.Generic.List<(Hull footprint,float top)> shopFixtures=new();
    void MarketFront(){
        var root=Model(city,"Market",ShopBase);
        root.localRotation=Q(-90)*root.localRotation;
        foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
            if(r.name is "MarketDetail" or "MarketGoods" or "MarketFit" or "FruitBase" || r.name.StartsWith("Pick_")){
                r.gameObject.layer=DetailLayer;
                if(r.name!="MarketFit")r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        AttachBag(root);
        // Quality() may have been called before the first model import.
        Quality(quality);
        foreach(var row in Rows("Market")){
            var p=Shop(Parse(row[0]),Parse(row[1]));
            var h=new Hull(p,0,Parse(row[3])*.5f,Parse(row[2])*.5f);
            shopFixtures.Add((h,p.y+Parse(row[4])));
            solids.Add(h);
        }
        // Prevent even a perfectly centred approach through the two-metre door.
        walkOnly.Add(new Hull(Shop(0,3.6f),0,3.77f,16.1f));
        var b=new Batch();var trim=b.Trim(ShopBase);
        Vector3 Edge(float z)=>P(MarketEdge(z)-6.72f,.131f,z);
        for(int k=0;k<34;k++){
            var a=Edge(k+14);var d=Edge(k+15);
            var start=P(-111,.131f,a.z);var end=P(-111,.131f,d.z);
            b.Face("9a9d97",start,end,d,a);
            trim.Strip("737873",start,Edge(k+14),.016f,.001f);
            if(k%2==1)trim.Strip("747b79",a-Vector3.right*.54f,d-Vector3.right*.54f,.111f,.001f);
        }
        b.Box("9a9d97",Shop(0,3.74f,-.077f),P(7.5f,.143f,34));
        for(int k=0;k<4;k++){
            float x=-12+k*8;
            RegisterLamp(Shop(x,2.36f,2.93f),4);
            RegisterLamp(Shop(x,-1.49f,2.23f),3);
            for(int n=0;n<5;n++){
                float depth=-.41f-n*.119f;
                trim.Box("495256",Shop(x,depth,.007f),P(.089f,.01f,2.04f));
            }
        }
        // Short cycle bay separated from entrances and the through sidewalk.
        var stand=Shop(-.15f,-6.27f);
        Solid(stand,1.9f,4.16f);
        for(int i=-1;i<=1;i+=2){
            trim.Box("eeeee5",stand+XZ(i*.97f,0),P(.046f,.011f,4.28f));
            trim.Box("eeeee5",stand+XZ(0,i*2.11f),P(1.94f,.011f,.05f));
        }
        for(int k=0;k<5;k++)if(k!=1)SharedCycle(trim,Shop(-1.84f+k*.81f,-6.27f),Q(89+k*1.74f),k%2==1?"dba942":"2ba9ac");
        foreach(float x in new[]{-8.26f,7.57f}){
            var bed=Shop(x,-5.32f);
            Solid(bed,.86f,2.56f);
            b.Box("707579",bed+Vector3.up*.211f,P(.86f,.412f,2.56f));
            trim.Box("514637",bed+Vector3.up*.419f,P(.79f,.017f,2.39f));
            Planting(trim,bed+P(0,.42f,-1.13f),Vector3.forward,19,1.37f);
        }
        b.Bake(this,"万东北一路 · 店前步道",city);
    }
    // Shallow pools of light stay under the awning. At dusk the street
    // lighting rig supplies the main illumination, so only keep a small fill.
    readonly Light[] fruitSpots=new Light[3];
    void FruitLighting(float sqDistance){
        float fade=1-Mathf.InverseLerp(14,24,Mathf.Sqrt(sqDistance));
        for(int i=0;i<fruitSpots.Length;i++){
            var lamp=fruitSpots[i];
            if(fade==0){if(lamp)lamp.enabled=false;continue;}
            if(!lamp){
                var source=Root("小满 · 陈列灯",city).gameObject;
                lamp=fruitSpots[i]=source.AddComponent<Light>();
                lamp.type=LightType.Point;
                source.AddComponent<HDAdditionalLightData>();
                lamp.shadows=LightShadows.None;
                lamp.color=new Color(1,.876f,.712f);
                lamp.range=i==2?4.3f:2.85f;
                lamp.transform.position=i==2?Shop(-11.6f,2.84f,2.8f):Shop(-12+(i==0?-2.25f:2.25f),-1.85f,2.37f);
            }
            lamp.enabled=true;
            lamp.intensity=fade*(i==2?18600:11500)*(s.sky==3?.23f:1);
        }
    }
    // Clip above low displays only up to their true height. Test lintels,
    // awnings and the roof separately from the ground navigation grid.
    bool MarketCamera(Vector3 p,Hull test){
        float depth=-111-p.x,along=p.z-31;
        if(depth>-.47f&&depth<7.6f&&p.y>3.48f)return true;
        if(Mathf.Abs(depth)<.24f&&p.y>2.4f)return true;
        if(depth> -2.08f&&depth<0&&p.y>2.42f&&p.y<3.21f){
            if(Mathf.Abs(along)>8||depth> -1.52f&&p.y>2.82f)return true;
        }
        foreach(var fixture in shopFixtures)
            if(p.y<fixture.top+.13f&&test.Hits(fixture.footprint))return true;
        return false;
    }
    PlanarReflectionProbe salonMirror;
    int salonFrame;
    void SalonReflection(Vector3 eye){
        // One coplanar capture for the three mirrors. Keep it off outside the salon.
        bool visible=quality>=2&&!park&&eye.z>29&&eye.z<41&&eye.x> -116.82f&&eye.x< -108.7f&&
            eye.y<3.52f&&cam.transform.forward.x<.12f;
        if(!visible){if(salonMirror)salonMirror.enabled=false;return;}
        if(!salonMirror){
            var host=Root("青禾 · 三联镜",city);host.position=Shop(4,5.95f,1.88f);
            salonMirror=host.gameObject.AddComponent<PlanarReflectionProbe>();
            salonMirror.mode=ProbeSettings.Mode.Realtime;
            salonMirror.realtimeMode=ProbeSettings.RealtimeMode.OnDemand;
            salonMirror.settingsRaw.proxySettings.mirrorRotationProxySpace=Quaternion.Euler(0,90,0);
            salonMirror.settingsRaw.proxySettings.mirrorPositionProxySpace=Vector3.zero;
            salonMirror.influenceVolume.boxSize=P(.16f,2.04f,7.18f);
            salonMirror.influenceVolume.boxBlendDistancePositive=salonMirror.influenceVolume.boxBlendDistanceNegative=Vector3.zero;
            salonMirror.settingsRaw.resolutionScalable.useOverride=true;
            salonMirror.settingsRaw.resolutionScalable.@override=PlanarReflectionAtlasResolution.Resolution512;
            salonMirror.settingsRaw.cameraSettings.customRenderingSettings=true;
            foreach(var field in new[]{FrameSettingsField.ShadowMaps,FrameSettingsField.SSR,FrameSettingsField.SSAO,
                    FrameSettingsField.Volumetrics,FrameSettingsField.PlanarProbe}){
                salonMirror.frameSettingsOverrideMask.mask[(uint)field]=true;
                salonMirror.frameSettings.SetEnabled(field,false);
            }
            salonMirror.fadeDistance=13;
            salonMirror.enabled=false;
        }
        if(!salonMirror.enabled||Time.frameCount-salonFrame>=(quality==3?1:2)){
            salonMirror.enabled=true;salonMirror.RequestRenderNextUpdate();salonFrame=Time.frameCount;
        }
    }
    void ShopHint(){
        bool inside=InMarket(foot);
        if(!inside&&(foot.x< -111||foot.x> -83||foot.z< -8||foot.z>54))return;
        float local=Mathf.Clamp(foot.z-31,-15.99f,15.99f);
        int k=Mathf.FloorToInt((local+16)/8);
        var to=Flat(Shop(-12+k*8,0)-foot);
        float angle=Mathf.DeltaAngle(lookYaw,Yaw(to));
        string side=Mathf.Abs(angle)>130?"后方":angle>30?"右侧":angle< -30?"左侧":"前方";
        RectFill(24,106,266,38,Ink);
        TextAt(41,110,shops[k]+(inside?"   /   万东北一路":"   "+side+"   "+to.magnitude.ToString("0")+" m"),16,Gold);
    }
}
