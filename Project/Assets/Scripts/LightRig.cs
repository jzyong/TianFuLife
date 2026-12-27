using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public partial class Chengdu {
    HDRISky dome;
    ColorAdjustments gradeSettings;
    bool Wet=>s.sky==2&&!garage&&!park;
    float Daylight=>s.sky==3?8.75f:s.sky==1?10.93f:s.sky==2?11.32f:12.14f;
    string SkyName=>s.sky==3?"蓝调夜景":s.sky==1?"斜阳":s.sky==2?"雨后":"晴天";
    void LightPreset(){
        bool warm=s.sky==1,damp=s.sky==2;
        sunLight.transform.rotation=Quaternion.Euler(warm?14:damp?48:32,warm?64:damp?-16:-42,0);
        sunLight.intensity=warm?19800:damp?10500:48500;
        sunLight.color=warm?new Color(1,.714f,.472f):damp?new Color(.84f,.91f,1):new Color(1,.946f,.865f);
        haze.meanFreePath.Override(warm?810:damp?570:1110);
        haze.tint.Override(warm?new Color(1,.824f,.692f):damp?new Color(.75f,.842f,.928f):Color.white);
        dome.rotation.value=warm?31:damp?252:135;
        dome.exposure.value=warm?12.03f:damp?13.12f:13.54f;
        gradeSettings.saturation.value=warm?1:damp?-13:-5;
        gradeSettings.contrast.value=damp?4:6;
        bool dusk=s.sky==3;
        if(dusk){
            sunLight.transform.rotation=Quaternion.Euler(22,121,0);
            sunLight.intensity=1760;sunLight.color=new Color(.61f,.72f,1);
            haze.meanFreePath.value=792;haze.tint.value=new Color(.23f,.39f,.7f);
            dome.exposure.value=8.28f;
            gradeSettings.saturation.value=6;gradeSettings.contrast.value=10;
        }
        gradeSettings.colorFilter.Override(dusk?new Color(.87f,.91f,1):Color.white);
        CityLights(dusk);BasinWeather();WanLight(dusk);
        foreach(string key in new[]{"414650","4c5159"}){
            var roadMat=Mat(key);
            roadMat.SetFloat("_Smoothness",damp?.68f:.29f);
            roadMat.SetFloat("_NormalScale",damp?.37f:.49f);
            roadMat.SetColor("_BaseColor",ColorOf(damp?"7e8590":"adb2ba"));
        }
        if(exposure!=null)exposure.fixedExposure.value=Daylight;
    }
}
