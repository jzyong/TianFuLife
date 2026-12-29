using UnityEngine;

public partial class Chengdu {
    const string silkDeck="beafa2silk",silkBand="bf4632silk";
    Material loom;
    RenderTexture silk;
    int silkTick=-2;
    Vector4 lastProjected;
    void ReleaseSilk(){
        if(silk){
            foreach(string id in new[]{silkDeck,silkBand})if(palette.TryGetValue(id,out var m)){
                m.SetTexture("_BaseColorMap",null);
                m.SetColor("_BaseColor",ColorOf(id));
                m.SetColor("_EmissiveColor",Color.black);
            }
            silk.Release();Destroy(silk);silk=null;
        }
        if(loom)Destroy(loom);
        loom=null;silkTick=-2;
    }
    static float RingVisitor(Vector3 point){
        var d=point-RingCentre;
        if(point.y<5.4f||point.y>7||d.x*d.x+d.z*d.z>55*55||d.x*d.x+d.z*d.z<45*45)return -1;
        return Mathf.Repeat(Mathf.Round(Mathf.Atan2(d.z,d.x)*512/Mathf.PI)/1024f,1);
    }
    // Both sides of the girder and all 256 paving bays share one small sheet.
    // Only the colour changes at night. HDRP continues to own depth, shadows,
    // bloom and the response to weather.
    void RingLight(Vector3 eye){
        float dist=Flat(eye-RingCentre).sqrMagnitude;
        if(InLocal)foreach(var p in players)dist=Mathf.Min(dist,Flat(p.At-RingCentre).sqrMagnitude);
        if(park||dist>720*720){
            if(loom)ReleaseSilk();
            return;
        }
        if(dist>655*655&&!loom)return;
        bool night=s.sky==3;
        int hz=quality<2||dist>205*205?8:20;
        int tick=night?Mathf.FloorToInt(s.clock*hz)*40/hz:-1;
        int width=quality<2?2048:4096;
        Vector4 guests=-Vector4.one;
        if(night){
            if(InLocal){
                for(int j=0;j<players.Count&&j<4;j++)if(!players[j].driving)guests[j]=RingVisitor(players[j].pos);
            }else if(walking){guests.x=RingVisitor(foot);guests.y=RingVisitor(partner);}
        }
        bool resize=!silk||silk.width!=width;
        if(!resize&&silk.IsCreated()&&tick==silkTick&&(guests-lastProjected).sqrMagnitude<.001f)return;
        if(!loom)loom=new Material(Resources.Load<Shader>("JiaoziSilk"));
        if(resize){
            if(silk){silk.Release();Destroy(silk);}
            silk=new RenderTexture(width,width/8,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                name="交子之环 · 锦纹",useMipMap=true,autoGenerateMips=true,
                filterMode=FilterMode.Trilinear,anisoLevel=4,wrapModeU=TextureWrapMode.Clamp,wrapModeV=TextureWrapMode.Clamp};
        }
        if(resize||night!=(silkTick>=0)){
            void Bind(string id,float power){
                var m=Mat(id);
                m.SetTexture("_BaseColorMap",silk);
                m.SetColor("_BaseColor",Color.white);
                m.SetFloat("_Smoothness",id==silkDeck?.31f:.57f);
                m.SetFloat("_AlbedoAffectEmissive",1);
                m.SetColor("_EmissiveColor",Color.white*(night?power:0));
            }
            Bind(silkDeck,1210);Bind(silkBand,3170);
        }
        var prior=RenderTexture.active;
        loom.SetFloat("_Phase",tick/40f);
        loom.SetVector("_Visitors",guests);
        Graphics.Blit(null,silk,loom,0);
        RenderTexture.active=prior;
        silkTick=tick;lastProjected=guests;
    }
}
