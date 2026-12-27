using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public sealed class DriveSurfaces : AssetPostprocessor {
    void OnPreprocessTexture(){
        if(assetPath.StartsWith("Assets/Resources/Models/")&&assetPath.EndsWith("Face.png")){
            var face=(TextureImporter)assetImporter;
            face.mipmapEnabled=true;face.textureCompression=TextureImporterCompression.Uncompressed;
            face.filterMode=FilterMode.Trilinear;face.anisoLevel=4;return;
        }
        if(!assetPath.StartsWith("Assets/Resources/Surfaces/"))return;
        var t=(TextureImporter)assetImporter;
        if(assetPath.EndsWith(".hdr")){
            t.textureShape=TextureImporterShape.TextureCube;
            t.generateCubemap=TextureImporterGenerateCubemap.Cylindrical;
            t.sRGBTexture=false;
        }else{
            if(assetPath.EndsWith("Normal.jpg")||assetPath.EndsWith("Normal.png"))t.textureType=TextureImporterType.NormalMap;
            if(assetPath.EndsWith("SkinResponse.png"))t.sRGBTexture=false;
            t.anisoLevel=8;
        }
    }
    public static void Prepare(){
        const string folder="Assets/Resources/Surfaces/";
        foreach(var name in new[]{"Road","Concrete","Grass","Window","Pearl"}){
            var path=folder+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(m,path);}
            if(name=="Window"){
                HDMaterial.SetSurfaceType(m,true);
                m.SetColor("_BaseColor",new Color(.09f,.16f,.22f,.62f));m.SetFloat("_Smoothness",.953f);
            }else if(name=="Pearl"){
                m.SetFloat("_CoatMask",1);m.SetFloat("_Smoothness",.82f);m.SetFloat("_Metallic",.26f);
                m.SetColor("_BaseColor",new Color(.91f,.912f,.927f));
            }else{
                m.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+name+".jpg"));
                m.SetTexture("_NormalMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+name+"Normal.jpg"));
                m.SetFloat("_NormalScale",name=="Concrete"?.32f:.58f);
                m.SetFloat("_Smoothness",name=="Concrete"?.54f:.25f);
            }
            HDMaterial.ValidateMaterial(m);
            EditorUtility.SetDirty(m);
        }
        DriveFoliage.Prepare();
        DriveBark.Prepare();
        ReadingSurfaces.Prepare();
        StreetStone.Prepare();
        DriveDetail.Prepare();
        PortraitRootsImporter.Prepare();
        AssetDatabase.SaveAssets();
    }
}
