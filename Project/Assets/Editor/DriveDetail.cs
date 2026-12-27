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
    public static void Prepare(){
        foreach(var name in new[]{"Leather","Walnut"}){
            Maps(name);
            var path=Folder+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.SetTexture("_NormalMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+name+"Normal.png"));
            m.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+name+".png"));
            m.SetFloat("_NormalScale",name=="Pores"?.155f:name=="Leather"?.52f:.17f);
            m.SetFloat("_Smoothness",name=="Pores"?.344f:name=="Leather"?.39f:.68f);
            HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);
        }
    }
}
