using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// One stable, mipmapped spray drawn from tapered twigs and pointed leaves.
// Generated in the editor. Players only read the packed texture.
public static class DriveFoliage {
    const int Size=512;
    const string Folder="Assets/Resources/Surfaces/";
    static Texture2D Spray(){
        var random=new System.Random(4519);
        float Random(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)random.NextDouble());
        var pixels=new Color32[Size*Size];
        for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(106,137,67,0);
        Vector2 Dir(float a)=>new Vector2(Mathf.Sin(a),Mathf.Cos(a));
        void Paint(Vector2 a,Vector2 b,float half,Color tone,bool leaf){
            var axis=b-a;
            float len=axis.magnitude;
            if(len<.05f)return;
            axis/=len;
            int lo=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,b.x)-half-1)),
                hi=Mathf.Min(Size-1,Mathf.CeilToInt(Mathf.Max(a.x,b.x)+half+1));
            int bottom=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,b.y)-half-1)),
                top=Mathf.Min(Size-1,Mathf.CeilToInt(Mathf.Max(a.y,b.y)+half+1));
            for(int y=bottom;y<=top;y++)for(int x=lo;x<=hi;x++){
                var p=new Vector2(x-a.x,y-a.y);
                float u=Vector2.Dot(p,axis)/len;
                if(u<0||u>1)continue;
                float d=(axis.y*p.x-axis.x*p.y)/half;
                float width=leaf?4*u*(1-u)*(1.15f-.31f*u):1-.47f*u;
                if(Mathf.Abs(d)>width)continue;
                var c=tone*(leaf?(.76f+.25f*u+(d<0?.13f:0)+(Mathf.Abs(d)<.052f?.19f:0)):1);
                c.a=1;pixels[y*Size+x]=c;
            }
        }
        void Twig(Vector2 origin,float angle,float length,int depth){
            var end=origin+Dir(angle)*length;
            Paint(origin,end,depth==2?4:depth==1?2.6f:1.25f,new Color(.28f,.248f,.144f),false);
            int count=depth==0?8:depth==1?7:9;
            for(int j=0;j<count;j++){
                float t=(j+Random(.3f,.86f))/count;
                var p=Vector2.Lerp(origin,end,.09f+.9f*t);
                float dir=angle+(j%2==0?1:-1)*Random(.57f,1.22f)*(1-.4f*t);
                if(depth>0){
                    float scale=depth==2?.49f:.54f;
                    Twig(p,dir,scale*length*Random(.87f,1.13f)*(1-.45f*t),depth-1);
                }else{
                    float h=Random(20,43);
                    var tone=Color.Lerp(new Color(.19f,.347f,.162f),new Color(.66f,.755f,.343f),
                        Mathf.Clamp01(Random(-.27f,.53f)+.64f*p.y/Size));
                    Paint(p,p+Dir(dir+Random(-.36f,.36f))*h,h*Random(.147f,.229f),tone,true);
                }
            }
        }
        Twig(new Vector2(263,8),-.036f,359,2);
        Twig(new Vector2(262,76),.71f,182,1);
        var texture=new Texture2D(Size,Size,TextureFormat.RGBA32,true,false);
        texture.name="Camphor";texture.wrapMode=TextureWrapMode.Clamp;
        texture.filterMode=FilterMode.Trilinear;texture.anisoLevel=2;
        texture.SetPixels32(pixels);texture.Apply();
        // Preserve leaf mass as alpha-tested fragments approach pixel size.
        for(int level=1;level<texture.mipmapCount;level++){
            var mip=texture.GetPixels32(level);
            for(int i=0;i<mip.Length;i++)mip[i].a=(byte)Mathf.Min(255,mip[i].a*(1+.157f*level));
            texture.SetPixels32(mip,level);
        }
        texture.Apply(false);
        return texture;
    }
    public static void Prepare(){
        string path=Folder+"Camphor.asset";
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        const string revision="Camphor-v2";
        if(!tex){
            tex=Spray();AssetDatabase.CreateAsset(tex,path);
        }else if(!System.Array.Exists(AssetDatabase.GetLabels(tex),v=>v==revision)){
            var generated=Spray();
            EditorUtility.CopySerialized(generated,tex);
            Object.DestroyImmediate(generated);
        }
        var labels=AssetDatabase.GetLabels(tex);
        if(!System.Array.Exists(labels,v=>v==revision)){
            System.Array.Resize(ref labels,labels.Length+1);
            labels[labels.Length-1]=revision;
            AssetDatabase.SetLabels(tex,labels);EditorUtility.SetDirty(tex);
        }
        path=Folder+"Spray.mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){
            mat=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(mat,path);
        }
        mat.SetTexture("_BaseColorMap",tex);
        mat.SetFloat("_AlphaCutoffEnable",1);mat.SetFloat("_AlphaCutoff",.39f);
        mat.SetFloat("_DoubleSidedEnable",1);mat.SetFloat("_DoubleSidedNormalMode",2);
        mat.SetFloat("_Smoothness",.29f);mat.enableInstancing=true;
        HDMaterial.ValidateMaterial(mat);EditorUtility.SetDirty(mat);
    }
}
