using UnityEditor;
using UnityEngine;

// Only the walking rigs use these extra index buffers. Keep the original
// UVs, normals, skin weights and material sections, including the scalp.
// Blinking and other facial morphs always use their authored geometry.
sealed class WalkMeshLods : AssetPostprocessor {
    public override uint GetVersion()=>1;
    void OnPostprocessModel(GameObject model){
        if(assetPath!="Assets/Resources/Models/LinWalk.fbx"&&assetPath!="Assets/Resources/Models/XiaoWalk.fbx")return;
        foreach(var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
            Mesh m=renderer.sharedMesh;
            if(!m||m.blendShapeCount>0||renderer.name=="Head"||m.vertexCount<800)continue;
            MeshLodUtility.GenerateMeshLods(m,2);
            renderer.forceMeshLod=0;
            long Count(int level){
                long count=0;
                for(int i=0;i<m.subMeshCount;i++)count+=m.GetIndexCount(i,level);
                return count/3;
            }
            if(m.lodCount>1)Debug.Log($"WALK LOD {renderer.name} {Count(0)} -> {Count(m.lodCount-1)}");
        }
    }
}
