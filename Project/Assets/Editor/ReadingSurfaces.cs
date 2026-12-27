using UnityEditor;
using UnityEngine;
using System.IO;
using System.Collections.Generic;

// Site-specific maps, baked once in the editor. No external textures.
public static class ReadingSurfaces {
    const string Folder="Assets/Resources/Surfaces/";
    internal static void Bake(string file,int width,int height,System.Func<float,float,Color> pixel,bool repeat){
        var path=Folder+file+".png";
        if(File.Exists(path))return;
        var map=new Texture2D(width,height,TextureFormat.RGB24,false);
        var data=new Color32[width*height];
        for(int j=0;j<height;j++)for(int i=0;i<width;i++)
            data[j*width+i]=pixel((i+.5f)/width,(j+.5f)/height);
        map.SetPixels32(data);map.Apply();File.WriteAllBytes(path,map.EncodeToPNG());
        Object.DestroyImmediate(map);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode=repeat?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
        importer.anisoLevel=8;importer.mipmapEnabled=true;importer.SaveAndReimport();
    }
    public static void Prepare(){
        // Penumbrae and light falloff under the immovable furniture.
        var items=new List<Vector4>{
            new(9.24f,-18.3f,1.74f,.51f),new(7.25f,-14.74f,2.65f,.105f),new(2.15f,-11.9f,1.74f,.115f),
            new(6,13.64f,3.64f,1.47f)
        };
        for(int n=0;n<3;n++)items.Add(new Vector4(8.93f,-4.25f+n*6.22f,.413f,1.99f));
        for(int n=0;n<2;n++)items.Add(new Vector4(5.57f,-3.2f+n*7.2f,.413f,1.99f));
        for(int n=0;n<6;n++){
            items.Add(new Vector4(1.02f,-5.6f+n*2.97f,.29f,.29f));
            items.Add(new Vector4(2,-5.6f+n*2.97f,.22f,.215f));
        }
        var rng=new System.Random(819);
        float N(float x,float y)=>Mathf.PerlinNoise(110+x,150+y)-.5f;
        Bake("ReadingFloor",512,2048,(u,v)=>{
            float x=u*12,z=v*40-20;
            float near=Mathf.Min(Mathf.Min(x-.21f,11.76f-x),20-Mathf.Abs(z));
            float gap=near*near;
            foreach(var p in items){
                float d=Mathf.Max(0,Mathf.Abs(z-p.y)-p.w);
                if(d>1)continue;
                float w=Mathf.Max(0,Mathf.Abs(x-p.x)-p.z);
                gap=Mathf.Min(gap,d*d+w*w);
            }
            float shade=1-.28f*Mathf.Exp(-gap*8)-.32f*Mathf.Exp(-gap*107);
            float grain=.705f+.059f*N(x*2,z*2)+.052f*N(x*9,z*9)+.038f*(float)rng.NextDouble();
            grain+=.04f*N(Mathf.Floor(x/1.2f)*2.42f,Mathf.Floor((z+8.06f)/1.2f)*3.71f);
            grain+=.091f*Mathf.Exp(-.53f*x)-.083f*u;
            return new Color(grain*shade,grain*shade*.945f,grain*shade*.87f);
        },false);
        // A periodic, refracted network in changing cyan, sampled below the sill.
        Bake("LakeCaustic",512,512,(u,v)=>{
            float a=u*2*Mathf.PI,b=v*2*Mathf.PI;
            float p=a*4+1.26f*Mathf.Sin(3*b+a)+.53f*Mathf.Sin(a*6-3*b);
            float q=b*4+1.15f*Mathf.Cos(3*a-b)+.48f*Mathf.Cos(b*5+3*a);
            float f=Mathf.Abs(Mathf.Sin(p)+.86f*Mathf.Cos(q)+.21f*Mathf.Sin(p*2+q));
            float wave=.4f*Mathf.Exp(-f*5)+.32f*Mathf.Exp(-f*18);
            return new Color(.16f+wave*.77f,.58f+.10f*Mathf.Sin(q)+wave,.59f+.085f*Mathf.Cos(p)+wave);
        },true);
    }
}
