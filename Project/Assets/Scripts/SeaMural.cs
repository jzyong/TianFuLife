using UnityEngine;

public partial class Chengdu {
    const string seaDisplay="112537SeaLED";
    RenderTexture tideScreen;
    Material waveBrush;
    int tideTheme,tideFrame=-1,tideSky=-1;
    static readonly string[] tideNames={"晨海","落霞","月湾"};
    static Vector3 ScreenCentre=>CentrePoint(226.96f,12.42f,0);
    void SeaMural(Batch b){
        var p=ScreenCentre;
        var x=centreFrame*Vector3.forward*45;var y=Vector3.up*5.62f;
        var n=centreFrame*Vector3.right;
        b.Curtain(seaDisplay,p+x-y,p-x-y,p-x+y,p+x+y,1,0,0,1,n,n);
    }
    bool AtSeaScreen(){
        if(!walking||park||footBelow||rooftop!=null||riding||touring||seatProgress>0||
            Flat(s.p-foot).sqrMagnitude<25)return false;
        var p=CentreUV(foot);
        return p.x>=249&&p.x<281&&Mathf.Abs(p.z)<33;
    }
    bool ChangeSeaScreen(){
        if(!AtSeaScreen())return false;
        tideTheme=(tideTheme+1)%tideNames.Length;
        tideFrame=-1;
        lookYaw=Yaw(ScreenCentre-foot);
        lookPitch=-Mathf.Atan2(11,Flat(ScreenCentre-foot).magnitude)*Mathf.Rad2Deg;
        return true;
    }
    void ReleaseSea(){
        if(tideScreen){
            var m=Mat(seaDisplay);
            m.SetTexture("_BaseColorMap",null);
            m.SetColor("_BaseColor",ColorOf(seaDisplay));
            m.SetColor("_EmissiveColor",Color.black);
            tideScreen.Release();Destroy(tideScreen);tideScreen=null;
        }
        if(waveBrush)Destroy(waveBrush);
        waveBrush=null;tideFrame=tideSky=-1;
    }
    void UpdateSea(){
        var centre=ScreenCentre;
        float d2=(cam.transform.position-centre).sqrMagnitude;
        if(InLocal)foreach(var player in players)d2=Mathf.Min(d2,(player.view.transform.position-centre).sqrMagnitude);
        if(park||d2>740*740){
            if(waveBrush)ReleaseSea();
            return;
        }
        if(d2>690*690&&!waveBrush)return;
        int tick=Mathf.FloorToInt(s.clock*(d2>220*220?6:quality<2?14:24));
        int width=quality<2?1024:2048;
        if(tideScreen&&tideScreen.width!=width)ReleaseSea();
        if(tick==tideFrame&&tideSky==s.sky&&tideScreen&&tideScreen.IsCreated())return;
        var mat=Mat(seaDisplay);
        if(!waveBrush)waveBrush=new Material(Resources.Load<Shader>("SeaMural"));
        if(!tideScreen){
            tideScreen=new RenderTexture(width,width/8,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                name="环球中心 · 海上三景",useMipMap=true,autoGenerateMips=true,
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4};
            mat.SetTexture("_BaseColorMap",tideScreen);
            mat.SetFloat("_Smoothness",.32f);mat.SetFloat("_AlbedoAffectEmissive",1);
            mat.SetColor("_BaseColor",Color.white);
        }
        var prior=RenderTexture.active;
        waveBrush.SetFloat("_Mood",tideTheme);
        waveBrush.SetFloat("_Clock",s.clock);
        Graphics.Blit(null,tideScreen,waveBrush);
        RenderTexture.active=prior;
        mat.SetColor("_EmissiveColor",Color.white*(s.sky==3?458:s.sky==1?1560:3240));
        tideFrame=tick;tideSky=s.sky;
    }
}
