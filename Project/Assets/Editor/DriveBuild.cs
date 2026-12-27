using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public static class DriveBuild {
    const string Scene = "Assets/Scenes/Chengdu.unity";
    public static void Prepare(){
        PlayerSettings.companyName="Lushan Drive";
        PlayerSettings.productName="TianfuLife";
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1440;
        PlayerSettings.defaultScreenHeight=810;
        PlayerSettings.runInBackground=true;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.lushandrive.chengdu");
        const string pipeline="Assets/ChengduHDRP.asset";
        var asset=AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(pipeline);
        if(!asset){
            asset=ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
            AssetDatabase.CreateAsset(asset,pipeline);
        }
        GraphicsSettings.defaultRenderPipeline=asset;
        var info=typeof(HDRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.HighDefinition.HDRenderPipelineGlobalSettings");
        info.GetMethod("Ensure",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{true});
        foreach(string name in new[]{"Lit","Unlit"}){
            string path="Assets/Resources/"+name+".mat";
            if(!File.Exists(path))AssetDatabase.CreateAsset(new Material(Shader.Find("HDRP/"+name)),path);
        }
        if(!File.Exists(Scene)){
            var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=new GameObject("TianfuLife");
            root.AddComponent<Chengdu>();
            EditorSceneManager.SaveScene(s,Scene);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("DRIVE PREPARED");
    }
    public static void Mac()=>Build(BuildTarget.StandaloneOSX,"TianfuLife.app");
    public static void Windows()=>Build(BuildTarget.StandaloneWindows64,"Windows/TianfuLife.exe");
    static void Build(BuildTarget target,string relative){
        DriveSurfaces.Prepare();
        // A fresh Library can import the SUV before the HDRP shaders are available.
        const string vehicle="Assets/Resources/RiverSUV.suvmesh";
        if(!AssetDatabase.LoadAssetAtPath<GameObject>(vehicle)){
            AssetDatabase.ImportAsset(vehicle,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
            if(!AssetDatabase.LoadAssetAtPath<GameObject>(vehicle))
                throw new InvalidOperationException("RiverSUV import failed. Check HDRP/Lit and HDRP/Unlit before building.");
            Debug.Log("Recovered RiverSUV after initial shader import");
        }
        var root=Environment.GetEnvironmentVariable("DRIVE_BUILD_ROOT")??"../Builds";
        var output=Path.GetFullPath(Path.Combine(root,relative));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target))
            throw new Exception("Missing playback module for "+target);
        var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{target=target,locationPathName=output,scenes=new[]{Scene}, options=BuildOptions.CompressWithLz4});
        Debug.Log($"DRIVE BUILD {target} {r.summary.result} {r.summary.totalSize} bytes");
        if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
    }
}
