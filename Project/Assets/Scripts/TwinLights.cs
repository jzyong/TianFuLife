using UnityEngine;

public partial class Chengdu {
    const string southSkin="427085south",northSkin="427085north";
    static Vector3 twinAxis=>XZ(-3248,10024);
    readonly RenderTexture[] towerPrint=new RenderTexture[2];
    Material iceBrush;
    RenderTexture petalPrint;
    int printTick=-2,printWidth;
    void ReleaseTwinLights(){
        for(int i=0;i<2;i++){
            if(!towerPrint[i])continue;
            if(palette.TryGetValue(i==0?southSkin:northSkin,out var skin))skin.SetTexture("_BaseColorMap",null);
            towerPrint[i].Release();Destroy(towerPrint[i]);towerPrint[i]=null;
        }
        if(petalPrint){
            Mat(petalSkin).SetTexture("_BaseColorMap",null);
            petalPrint.Release();Destroy(petalPrint);petalPrint=null;
        }
        if(iceBrush)Destroy(iceBrush);
        iceBrush=null;printTick=-2;printWidth=0;
    }
    // Paint the pattern in UV space, then let HDRP light the curved glass.
    // Albedo tint also drives emission so the night image stays in register.
    void TwinLights(Vector3 eye){
        float distance=Flat(eye-twinAxis).sqrMagnitude;
        if(park||distance>1600*1600){
            if(iceBrush)ReleaseTwinLights();
            return;
        }
        if(distance>1500*1500)return;
        if(!iceBrush)iceBrush=new Material(Resources.Load<Shader>("IceBloom"));
        bool evening=s.sky==3;
        int width=evening?(quality<2?256:512):(quality<2?512:1024);
        int tick=evening?Mathf.FloorToInt(s.clock*16):-1;
        if(tick==printTick&&width==printWidth&&towerPrint[0].IsCreated()&&towerPrint[1].IsCreated())return;
        var prior=RenderTexture.active;
        for(int i=0;i<2;i++){
            var m=Mat(i==0?southSkin:northSkin);
            if(printWidth!=width){
                if(towerPrint[i]){towerPrint[i].Release();Destroy(towerPrint[i]);}
                var sheet=towerPrint[i]=new RenderTexture(width,width*2,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                    name=i==0?"南塔冰花":"北塔冰花",useMipMap=true,autoGenerateMips=true,
                    filterMode=FilterMode.Trilinear,anisoLevel=4,wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
                m.SetTexture("_BaseColorMap",sheet);
            }
            if(printWidth!=width||printTick<0||!evening){
                m.SetColor("_BaseColor",Color.white);m.SetFloat("_Smoothness",.77f);
                m.SetFloat("_Metallic",.33f);m.SetFloat("_AlbedoAffectEmissive",1);
                m.SetColor("_EmissiveColor",Color.white*(evening?2270:0));
            }
            iceBrush.SetFloat("_Clock",tick/16f);iceBrush.SetFloat("_Side",i);
            iceBrush.SetFloat("_Stories",i==0?46:56);
            Graphics.Blit(null,towerPrint[i],iceBrush,0);
        }
        var wings=Mat(petalSkin);
        if(!petalPrint||!petalPrint.IsCreated()){
            if(!petalPrint)petalPrint=new RenderTexture(2048,512,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                name="花瓣楼",useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear,anisoLevel=4};
            iceBrush.SetFloat("_Clock",-1);iceBrush.SetFloat("_Stories",14);
            Graphics.Blit(null,petalPrint,iceBrush,0);
            wings.SetTexture("_BaseColorMap",petalPrint);
            wings.SetFloat("_Smoothness",.7f);wings.SetFloat("_Metallic",.28f);
            wings.SetFloat("_AlbedoAffectEmissive",1);
        }
        wings.SetColor("_BaseColor",new Color(.84f,.86f,.91f));
        wings.SetColor("_EmissiveColor",evening?new Color(180,164,126):Color.black);
        RenderTexture.active=prior;printWidth=width;printTick=tick;
    }
}
