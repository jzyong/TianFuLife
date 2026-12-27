using UnityEngine;

public partial class Chengdu {
    const string bayGlass="467286wan";
    RenderTexture apartmentSheet;
    Material panePainter;
    int windowState=-1;
    // One shared sheet and one Lit material independent of tile count.
    void WanLight(bool night){
        int state=night?1:0;
        if(!apartmentSheet){
            panePainter=new Material(Resources.Load<Shader>("WanLights"));
            apartmentSheet=new RenderTexture(1536,1536,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                name="万安 · 窗景",filterMode=FilterMode.Trilinear,anisoLevel=4,
                useMipMap=true,autoGenerateMips=true,wrapMode=TextureWrapMode.Clamp
            };
        }
        if(windowState==state&&apartmentSheet.IsCreated())return;
        var old=RenderTexture.active;
        panePainter.SetFloat("_Dusk",state);
        Graphics.Blit(null,apartmentSheet,panePainter,0);
        RenderTexture.active=old;
        var m=Mat(bayGlass);m.name="MAT_Glass_Wanan";
        m.SetTexture("_BaseColorMap",apartmentSheet);
        m.SetFloat("_AlbedoAffectEmissive",1);
        m.SetColor("_BaseColor",Color.white);
        m.SetFloat("_Smoothness",.78f);m.SetFloat("_Metallic",.27f);
        m.SetColor("_EmissiveColor",night?Color.white*1270:Color.black);
        windowState=state;
    }
}
