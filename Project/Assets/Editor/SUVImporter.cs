using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Metre-scale LOD meshes with individual pivots. Decode once during asset import.
[ScriptedImporter(3,"suvmesh")]
public sealed class SUVImporter:ScriptedImporter {
    public override void OnImportAsset(AssetImportContext ctx){
        using var input=new BinaryReader(File.OpenRead(ctx.assetPath));
        byte[] Blob()=>input.ReadBytes(input.ReadInt32());
        string Label()=>Encoding.UTF8.GetString(Blob());
        if(Encoding.ASCII.GetString(input.ReadBytes(4))!="SUV1")throw new InvalidDataException("SUV header");
        Texture2D Atlas(string channel){
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,true,channel!="Color"){
                name="SUV_"+channel,filterMode=FilterMode.Trilinear,anisoLevel=4};
            if(!tex.LoadImage(Blob())||tex.width!=2048||tex.height!=2048)throw new InvalidDataException(channel);
            if(channel=="MR"){
                // glTF roughness in green, metal in blue. HDRP smoothness in alpha.
                var pixels=tex.GetPixels32();
                tex.Reinitialize(2048,2048,TextureFormat.RGBA32,true);
                for(int j=0;j<pixels.Length;j++)pixels[j]=new Color32(pixels[j].b,255,255,(byte)(255-pixels[j].g));
                tex.SetPixels32(pixels);
            }
            tex.Apply(true,true);ctx.AddObjectToAsset(tex.name,tex);return tex;
        }
        var color=Atlas("Color");var mask=Atlas("MR");var normal=Atlas("Normal");
        var mats=new Dictionary<string,Material>();
        Material Finish(string name){
            if(mats.TryGetValue(name,out var mat))return mat;
            bool lit=name!="Stop"&&name!="DRL"&&name!="Dial";
            mat=new Material(Shader.Find(lit?"HDRP/Lit":"HDRP/Unlit")){name="SUV_"+name};
            if(lit){
                mat.SetFloat("_DoubleSidedEnable",1);
                mat.SetFloat("_DoubleSidedNormalMode",1);
                if(name=="Trim"){
                    mat.SetTexture("_BaseColorMap",color);mat.SetTexture("_MaskMap",mask);
                    mat.SetTexture("_NormalMap",normal);mat.SetColor("_BaseColor",Color.white);
                    mat.SetFloat("_NormalScale",1f);
                }else if(name=="Glass"||name=="Smoke"){
                    HDMaterial.SetSurfaceType(mat,true);
                    bool dark=name=="Smoke";
                    mat.SetColor("_BaseColor",dark?new Color(.051f,.084f,.134f,.67f):new Color(.072f,.13f,.172f,.49f));
                    mat.SetFloat("_Metallic",dark?.16f:.09f);mat.SetFloat("_Smoothness",dark?.906f:.929f);
                }else{

                    if(name!="Alaska")throw new InvalidDataException(name);
                    mat.SetFloat("_CoatMask",.62f);
                    mat.SetColor("_BaseColor",new Color(.954f,.962f,.97f));
                    mat.SetFloat("_Metallic",.24f);mat.SetFloat("_Smoothness",.765f);
                }
            }else{
                var tint=name=="Stop"?new Color(1,.055f,.12f):name=="Dial"?new Color(.46f,.8f,1):new Color(.86f,.945f,1);
                mat.SetColor("_UnlitColor",tint);mat.SetColor("_EmissiveColor",tint.linear*(name=="Stop"?1000:name=="Dial"?2720:5500));
            }
            HDMaterial.ValidateMaterial(mat);mats.Add(name,mat);ctx.AddObjectToAsset(mat.name,mat);
            return mat;
        }
        var car=new GameObject("RiverSUV");
        var nodes=new Dictionary<string,Transform>();
        Transform Pivot(string name,Vector3 pos){
            if(!nodes.TryGetValue(name,out var group)){
                group=new GameObject(name).transform;group.SetParent(car.transform,false);
                group.localPosition=pos;nodes[name]=group;
            }
            if(Vector3.Distance(group.localPosition,pos)>.0001f)throw new InvalidDataException(name);
            return group;
        }
        var lods=new LOD[3];var cuts=new[]{.38f,.134f,0};
        for(int i=0;i<3;i++){
            int count=input.ReadInt32();
            var renderers=new Renderer[count];
            for(int j=0;j<count;j++){
                string key=Label(),name=Label();
                var root=Pivot(key,new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle()));
                var vertices=Blob();var indices=Blob();
                var mesh=new Mesh{name=$"{key}_{name}_LOD{i}",indexFormat=IndexFormat.UInt32};
                mesh.SetVertexBufferParams(vertices.Length/48,new VertexAttributeDescriptor(VertexAttribute.Position),
                    new VertexAttributeDescriptor(VertexAttribute.Normal),
                    new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.Float32,4),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
                mesh.SetVertexBufferData(vertices,0,0,vertices.Length);
                var faces=new int[indices.Length/4];Buffer.BlockCopy(indices,0,faces,0,indices.Length);
                mesh.SetTriangles(faces,0,true);
                mesh.RecalculateBounds();
                if(mesh.bounds.size.sqrMagnitude<1e-8f)throw new InvalidDataException(mesh.name);
                mesh.UploadMeshData(key!="Body"&&key!="Glass");
                ctx.AddObjectToAsset(mesh.name,mesh);
                var o=new GameObject(mesh.name);o.transform.SetParent(root,false);
                o.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=o.AddComponent<MeshRenderer>();renderer.sharedMaterial=Finish(name);
                if(key=="Glass")renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderers[j]=renderer;
            }
            lods[i]=new LOD(cuts[i],renderers);
        }
        if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException("Trailing mesh data");
        var group=car.AddComponent<LODGroup>();group.SetLODs(lods);group.localReferencePoint=Vector3.up*.82f;group.size=4.602f;
        ctx.AddObjectToAsset("SUV",car);ctx.SetMainObject(car);
    }
}
