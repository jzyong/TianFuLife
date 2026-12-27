using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Small periodic height fields. The maps are generated locally and are independent of the portraits.
static class DriveDetail {
    const string Folder="Assets/Resources/Surfaces/";
    const int N=512;
    static float Noise(float u,float v,int frequency){
        float Sample(float x,float y)=>Mathf.PerlinNoise(8+frequency*x,8+frequency*y);
        return Mathf.Lerp(Mathf.Lerp(Sample(u,v),Sample(u-1,v),u),
            Mathf.Lerp(Sample(u,v-1),Sample(u-1,v-1),u),v);
    }
    static void Maps(string name){
        string normal=Folder+name+"Normal.png",diffuse=Folder+name+".png";
        if(File.Exists(normal)&&File.Exists(diffuse))return;
        int index(int x,int y)=>((x+N)%N)+N*((y+N)%N);
        var h=new float[N*N];var colors=new Color32[h.Length];
        for(int j=0;j<N;j++)for(int i=0;i<N;i++){
            float u=(float)i/N,v=(float)j/N;
            float grain=Noise(u,v,132),fine=Noise(u,v,237),field=Noise(u,v,16);
            float level=name=="Leather"?.72f*Noise(u,v,51)+.46f*grain+.27f*fine:
                name=="Pores"?.47f*grain+.55f*fine+.19f*field:
                .5f+.18f*Mathf.Sin((64*v+field*1.84f)*6.283f)+.3f*grain;
            h[index(i,j)]=level;
            float l=name=="Pores"?1:name=="Leather"?.81f+.18f*level:.53f+.55f*level;
            colors[index(i,j)]=new Color(l,l,l);
        }
        var tex=new Texture2D(N,N,TextureFormat.RGB24,false,true);
        void Save(string path){tex.SetPixels32(colors);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);}
        Save(diffuse);
        for(int j=0;j<N;j++)for(int i=0;i<N;i++){
            var n=new Vector3(h[index(i-1,j)]-h[index(i+1,j)],h[index(i,j-1)]-h[index(i,j+1)],.67f).normalized;
            colors[index(i,j)]=new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z);
        }
        Save(normal);Object.DestroyImmediate(tex);
    }
    static Texture2D SkinResponse(){
        const string path=Folder+"SkinResponse.png";
        if(!File.Exists(path)){
            var tex=new Texture2D(N,N,TextureFormat.RGBA32,false,true);
            var colors=new Color32[N*N];
            for(int j=0;j<N;j++)for(int i=0;i<N;i++){
                float u=(i+.5f)/N,v=(j+.5f)/N;
                float x=Mathf.Abs((u-.5f)/.91f),y=(v-.67f)/.88f;
                float Zone(float a,float b,float w,float h){
                    float dx=(x-a)/w,dy=(y-b)/h;return Mathf.Exp(-dx*dx-dy*dy);
                }
                float gloss=.284f+.145f*Zone(0,-.16f,.09f,.18f)+.093f*Zone(0,.167f,.29f,.143f)
                    +.17f*Zone(0,-.41f,.138f,.042f)+.069f*Zone(.213f,-.079f,.105f,.053f);
                colors[j*N+i]=new Color(0,1,1,gloss+.067f*(Noise(u,v,122)-.5f));
            }
            tex.SetPixels32(colors);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());
            Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    // Distances are measured in the same local millimetres as the Blender
    // atlas. Bake the normal once, then sample it at the usual HDRP UVs.
    static void PortraitRelief(string id,bool kid){
        const int size=1024;
        var path=Folder+id+"PortraitNormal.png";
        var height=new float[size*size];
        var pixels=new Color32[size*size];
        float Sq(float a)=>a*a;
        for(int j=0;j<size;j++){
            float y=((j+.5f)/size-.6f)*198;
            float mouthY=y+(kid?55.5f:65f);
            for(int i=0;i<size;i++){
                float x=((i+.5f)/size-.5f)*190-(kid?1.86f:.55f);
                float a=Mathf.Abs(x);
                float Zone(float dx,float dy,float sx,float sy)=>Mathf.Exp(-Sq((a-dx)/sx)-Sq((y-dy)/sy));
                float bridge=Zone(0,-19,12,19),cheek=Zone(27,-26,18,19);
                float eyelid=Zone(kid?28:32,0,14,8);
                float width=kid?17:21;
                float line=mouthY+.94f*Sq(x/width);
                float lips=Mathf.Exp(-Sq(Sq(x/width))-Sq(line/4.6f));
                float u=x+127,v=y+117;
                float n=Mathf.PerlinNoise(u*1.55f,v*1.55f);
                float d=Mathf.PerlinNoise(u*.53f,v*.53f);
                float pore=Mathf.Max(0,.425f-n);
                float grain=.068f*(d-.5f)+.048f*(n-.5f)-.315f*pore*pore;
                float strength=(kid?.63f:.89f)*(1+.51f*bridge+.22f*cheek-.55f*eyelid);
                float sulcus=Mathf.PerlinNoise((u+.009f*x*line+.37f*d)*1.82f,v*.18f);
                float lip=.084f*(sulcus-.5f)-.049f*Mathf.Exp(-Sq(line/.65f));
                float border=Mathf.Clamp01(Mathf.Min((83-a)/14,(91-Mathf.Abs(y+10))/16));
                height[j*size+i]=border*Mathf.Lerp(grain*strength,lip,lips);
            }
        }
        for(int j=0;j<size;j++)for(int i=0;i<size;i++){
            int k=j*size+i;
            float dx=i==0||i==size-1?0:height[k-1]-height[k+1];
            float dy=j==0||j==size-1?0:height[k-size]-height[k+size];
            var normal=new Vector3(dx*size/380f,dy*size/396f,1).normalized;
            pixels[k]=new Color(.5f+.5f*normal.x,.5f+.5f*normal.y,.5f+.5f*normal.z);
        }
        var tex=new Texture2D(size,size,TextureFormat.RGB24,false,true);
        tex.SetPixels32(pixels);tex.Apply();
        var png=tex.EncodeToPNG();
        Object.DestroyImmediate(tex);
        if(File.Exists(path)&&File.ReadAllBytes(path).SequenceEqual(png))return;
        File.WriteAllBytes(path,png);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
    }
    // Aligned with the new face unwrap. The eye line is at V=.60.
    static void PortraitMaps(){
        void Write(string name,System.Func<float,float,Color> sample){
            string path=Folder+name+".png";
            if(File.Exists(path)&&!name.EndsWith("SkinResponse"))return;
            var tex=new Texture2D(N,N,TextureFormat.RGBA32,false,true);
            var pixels=new Color32[N*N];
            for(int j=0;j<N;j++)for(int i=0;i<N;i++)
                pixels[j*N+i]=sample((i+.5f)/N,(j+.5f)/N);
            tex.SetPixels32(pixels);tex.Apply();
            var png=tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            if(File.Exists(path)&&File.ReadAllBytes(path).SequenceEqual(png))return;
            File.WriteAllBytes(path,png);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        }
        foreach(string id in new[]{"Lin","Xiao"}){
            bool kid=id=="Xiao";
            PortraitRelief(id,kid);
            Write(id+"SkinResponse",(u,v)=>{
                float x=Mathf.Abs((u-.5f)*190-(kid?1.86f:.55f)),y=(v-.6f)*198;
                float Lobe(float cx,float cy,float w,float h){
                    float dx=(x-cx)/w,dy=(y-cy)/h;
                    return Mathf.Exp(-dx*dx-dy*dy);
                }
                float lip=Lobe(0,kid?-55.5f:-64.8f,kid?15:20,4.9f);
                float orbit=Lobe(kid?28:32,1,15,8);
                float tip=Lobe(0,kid?-25:-31,8,7);
                float oil=.102f*Lobe(0,-20,12,21)+.05f*tip+.076f*Lobe(0,30,28,21)+.182f*lip+.083f*orbit;
                float pocket=.11f*orbit+.24f*Lobe(kid?8.05f:10.4f,kid?-31.67f:-38.44f,3.35f,1.6f);
                float gloss=.414f+oil+.104f*(Noise(u,v,175)-.5f)+.041f*(Noise(u,v,27)-.5f);
                return new Color(0,1-pocket,1,gloss);
            });
        }
        Write("CottonNormal",(u,v)=>{
            float warp=2*Mathf.PI*u*128,weft=2*Mathf.PI*v*128;
            var n=new Vector3(.48f*Mathf.Sin(warp)*Mathf.Cos(weft*.5f),
                .41f*Mathf.Sin(weft)*Mathf.Cos(warp*.5f),1).normalized;
            return new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z,1);
        });
    }
    public static void Prepare(){
        PortraitMaps();
        foreach(var name in new[]{"Pores","Leather","Walnut"}){
            Maps(name);
            var path=Folder+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.SetTexture("_NormalMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+name+"Normal.png"));
            m.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+name+".png"));
            m.SetFloat("_NormalScale",name=="Pores"?.155f:name=="Leather"?.52f:.17f);
            m.SetFloat("_Smoothness",name=="Pores"?.344f:name=="Leather"?.39f:.68f);
            if(name=="Pores"){
                m.SetTexture("_MaskMap",SkinResponse());
                m.SetFloat("_SmoothnessRemapMin",0);m.SetFloat("_SmoothnessRemapMax",1);
            }
            HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);
        }
    }
}
