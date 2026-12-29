using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public partial class Chengdu {
    Camera rear;
    Exposure rearExposure;
    RenderTexture reverseFeed;
    bool RearVisible=>photoAngle<0&&!walking&&s.car==0&&!hideHud&&menu==0&&!inspecting&&(s.mirror||s.speed<-.05f||s.backing);
    int lastRearFrame=-5;
    void RearCamera(){
        if(!RearVisible){lastRearFrame=-5;if(rear)rear.enabled=false;return;}
        if(!rear){
            rear=Root("Tailgate camera").gameObject.AddComponent<Camera>();
            var hd=rear.gameObject.AddComponent<HDAdditionalCameraData>();
            hd.customRenderingSettings=true;
            foreach(var field in new[]{FrameSettingsField.PlanarProbe,FrameSettingsField.SSR,FrameSettingsField.ShadowMaps,FrameSettingsField.ContactShadows,
                FrameSettingsField.SSAO,FrameSettingsField.MotionVectors,FrameSettingsField.Volumetrics}){
                hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field]=true;
                hd.renderingPathCustomFrameSettings.SetEnabled(field,false);
            }
            // The rear camera ends at 72 m. Terrain relief starts outside the
            // driveable area, land cover at 360 m, proxy blocks beyond 490 m.
            // Their world-sized bounds otherwise intersect even the B1 view.
            rear.cullingMask&=~((1<<DetailLayer)|(1<<BasinLayer)|(1<<FarBlockLayer));
            rear.nearClipPlane=.05f;rear.farClipPlane=72;rear.fieldOfView=63;
            reverseFeed=new RenderTexture(512,256,24,RenderTextureFormat.ARGB32);
            rear.targetTexture=reverseFeed;
            // A separate exposure avoids the blown highlights caused by
            // disabling shadows for the low-cost rear camera in the garage.
            var root=Root("Tailgate exposure",rear.transform);
            root.gameObject.layer=13;
            var exposureVolume=root.gameObject.AddComponent<UnityEngine.Rendering.Volume>();
            exposureVolume.isGlobal=true;exposureVolume.priority=10;
            hd.volumeLayerMask=(1<<13)|1;
            rearExposure=exposureVolume.profile.Add<Exposure>();
            rearExposure.mode.Override(ExposureMode.Fixed);rearExposure.fixedExposure.Override(Daylight);
        }
        // Keep the existing texture between updates. Never skip reversing frames.
        rearExposure.fixedExposure.value=garage?11.92f:Daylight;
        rear.enabled=s.backing||s.speed<0||Time.frameCount-lastRearFrame>=2;
        if(rear.enabled)lastRearFrame=Time.frameCount;
        rear.transform.SetPositionAndRotation(body.TransformPoint(P(0,.954f,-2.41f)),body.rotation*Quaternion.Euler(18,180,0));
    }
    void RearDisplay(float center){
        if(!RearVisible||!reverseFeed||!rear)return;
        RectFill(center-166,18,332,174,Ink);
        GUI.DrawTextureWithTexCoords(new Rect(center-160,24,320,160),reverseFeed,new Rect(1,0,-1,1));
        // Project the tire tracks in the same mirror space as the camera.
        for(int a=-1;a<=1;a+=2){
            float k=-Mathf.Tan(s.steer*.52f)/2.779f;
            for(int i=0;i<50;i++){
                float d=.55f+.085f*i,angle=k*d;
                float lateral=Mathf.Abs(k)<.0001f?0:(1-Mathf.Cos(angle))/k;
                float run=Mathf.Abs(k)<.0001f?d:Mathf.Sin(angle)/k;
                Vector3 p=body.TransformPoint(P(lateral+.9f*a*Mathf.Cos(angle),.02f,-2.4f-run+.9f*a*Mathf.Sin(angle)));
                var v=rear.WorldToViewportPoint(p);
                if(v.y<.035f||v.y>.94f||v.x<.035f||v.x>.965f)continue;
                RectFill(center+160-320*v.x-1.5f,184-v.y*160,3,4,d<1.2f?Color.red:d<2?Gold:Mint);
            }
        }
        RectFill(center-156,28,78,23,Ink);
        TextAt(center-149,26,"后视   /   B",13,Color.white,75);
    }
    void OnDestroy(){
        foreach(var mesh in barMeshes)if(mesh)Destroy(mesh);
        if(chart)Destroy(chart);
        if(miniMap)Destroy(miniMap);
        ReleaseSilk();ReleaseTwinLights();ReleaseSea();
        if(apartmentSheet){apartmentSheet.Release();Destroy(apartmentSheet);}
        if(panePainter)Destroy(panePainter);
        if(officeSheet){officeSheet.Release();Destroy(officeSheet);}
        if(shopSheet){shopSheet.Release();Destroy(shopSheet);}
        if(officePainter)Destroy(officePainter);
        if(shoal)Destroy(shoal);
        if(rear){rear.targetTexture=null;Destroy(rear.gameObject);}
        if(reverseFeed){reverseFeed.Release();Destroy(reverseFeed);}
    }
}
