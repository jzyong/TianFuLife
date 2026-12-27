using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public partial class Chengdu:MonoBehaviour {
    const int DetailLayer=12;
    readonly float[] ranges=new float[32];
    HDShadowSettings sunShadows;
    Fog haze;
    Camera cam;
    void Awake(){
        cam=new GameObject("Driver").AddComponent<Camera>();
        cam.gameObject.AddComponent<HDAdditionalCameraData>().antialiasing=HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing;
        cam.gameObject.AddComponent<AudioListener>();
        cam.transform.position=new Vector3(0,1.6f,-5);
        cam.nearClipPlane=.035f; cam.farClipPlane=1600;
        var sun=new GameObject("Afternoon").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.gameObject.AddComponent<HDAdditionalLightData>();
        sun.transform.rotation=Quaternion.Euler(36,-42,0);
        sun.color=new Color(1,.90f,.78f);
        sun.shadows=LightShadows.Soft;
        sun.intensity=45000;
        var v=new GameObject("Chengdu light").AddComponent<Volume>();
        v.isGlobal=true;v.priority=5;
        v.profile.Add<VisualEnvironment>().skyType.Override((int)SkyType.HDRI);
        var sky=dome=v.profile.Add<HDRISky>();
        var clouds=Resources.Load<Cubemap>("Surfaces/Clouds");
        Debug.Log("SKY "+clouds);
        sky.hdriSky.Override(clouds);
        sky.rotation.Override(135);
        sky.exposure.Override(13.5f);
        var contrast=gradeSettings=v.profile.Add<ColorAdjustments>();
        contrast.saturation.Override(-6);
        contrast.contrast.Override(5);
        haze=v.profile.Add<Fog>();
        haze.enabled.Override(true);
        haze.baseHeight.Override(3);haze.maximumHeight.Override(180);
        var shadow=sunShadows=v.profile.Add<HDShadowSettings>();
        shadow.maxShadowDistance.Override(124);
        ao=v.profile.Add<ScreenSpaceAmbientOcclusion>();
        ao.intensity.Override(1.26f);ao.directLightingStrength.Override(.32f);
        ao.radius.Override(.88f);
        var exp=v.profile.Add<Exposure>();
        exp.mode.Override(ExposureMode.Fixed);exp.fixedExposure.Override(12.6f);
        v.profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        WaterfrontSettings(v.profile);sunLight=sun;exposure=exp;Initialize();
    }
    ScreenSpaceAmbientOcclusion ao;
    Light sunLight;
    Exposure exposure;
}
