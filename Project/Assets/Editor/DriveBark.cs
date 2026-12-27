using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.HighDefinition;
using System.IO;

// Seamless vertical bark furrows. Both colour and tangent-space relief come
// from the same height field, produced only during an editor build.
public static class DriveBark {
    const int N=512;
    const string Path="Assets/Resources/Surfaces/CamphorBark";
    static void MakeMaps(){
        var height=new float[N*N];var rgb=new Color32[height.Length];var normals=new Color32[height.Length];
        float Noise(float x,float y,int a,int b){
            float X=x*a+51.87f,Y=y*b+36.12f;
            float t=Mathf.SmoothStep(0,1,x),v=Mathf.SmoothStep(0,1,y);
            return Mathf.Lerp(Mathf.Lerp(Mathf.PerlinNoise(X,Y),Mathf.PerlinNoise(X-a,Y),t),
                Mathf.Lerp(Mathf.PerlinNoise(X,Y-b),Mathf.PerlinNoise(X-a,Y-b),t),v);
        }
        for(int j=0;j<N;j++)for(int i=0;i<N;i++){
            float x=(float)i/N,y=(float)j/N;
            float warp=Noise(x,y,8,5),patch=Noise(x,y,17,22),fine=Noise(x,y,186,193);
            float s=Mathf.Repeat(x+.051f*warp+.009f*patch+.003f*fine,1);
            float plate=Noise(s,y,37,6),grain=Noise(s,y,106,24);
            float split=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.042f,.167f,Mathf.Abs(plate-.46f)+.085f*grain));
            float h=.38f*split+.33f*grain+.15f*patch+.14f*fine;
            height[j*N+i]=h;
            var c=Color.Lerp(new Color(.134f,.127f,.103f),new Color(.567f,.504f,.42f),h);
            c=Color.Lerp(c,new Color(.59f,.62f,.49f),Mathf.InverseLerp(.65f,.88f,patch+.19f*fine-.08f*grain)*.57f);
            rgb[j*N+i]=c;
        }
        float H(int i,int j)=>height[((j+N)%N)*N+(i+N)%N];
        for(int j=0;j<N;j++)for(int i=0;i<N;i++){
            var n=new Vector3((H(i-1,j)-H(i+1,j))*2.1f,(H(i,j-1)-H(i,j+1))*1.6f,1).normalized;
            normals[j*N+i]=new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f);
        }
        void Write(string file,Color32[] colors){
            var t=new Texture2D(N,N,TextureFormat.RGB24,false);
            t.SetPixels32(colors);t.Apply();
            File.WriteAllBytes(file,t.EncodeToPNG());Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
        }
        Write(Path+".png",rgb);Write(Path+"Normal.png",normals);
    }
    public static void Prepare(){
        if(!File.Exists(Path+".png")||!File.Exists(Path+"Normal.png"))MakeMaps();
        var m=AssetDatabase.LoadAssetAtPath<Material>(Path+".mat");
        if(!m){m=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(m,Path+".mat");}
        m.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Path+".png"));
        m.SetTexture("_NormalMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Path+"Normal.png"));
        m.SetFloat("_NormalScale",.77f);m.SetFloat("_Smoothness",.19f);m.enableInstancing=true;
        HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);
    }
}
