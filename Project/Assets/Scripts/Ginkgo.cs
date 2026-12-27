using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    // Only roadside trees planted along the outer kerbs of Jiaozi Avenue.
    // Capture positions once during layout. Streaming builds the same TRS.
    readonly Dictionary<Vector3,Vector3> fanTrees=new();
    static readonly string[] fanKeys={"ginkgo0spray","ginkgo1spray","ginkgo2spray"};
    bool golden=true;
    int Species(Vector3 p){
        float noise=Mathf.Sin(p.x*.27f+p.z*.11f);
        if(p.z>9900&&p.z<10100&&fanTrees.ContainsKey(p))return noise>0?2:3;
        return noise>.55f?1:0;
    }
    Color FanTint(string key){
        float level=key==fanKeys[0]?.66f:key==fanKeys[1]?.87f:1.08f;
        var tint=golden?new Color(1,.88f,.56f):new Color(.445f,.747f,.89f);
        return new Color(tint.r*level,tint.g*level,tint.b*level);
    }
    void ToggleGinkgo(){
        golden=!golden;
        foreach(string key in fanKeys)if(palette.TryGetValue(key,out var m))m.SetColor("_BaseColor",FanTint(key));
        Tell(golden?"交子大道   /   银杏金叶":"交子大道   /   银杏青叶");
    }
    // Small folded fans have actual depth at eye height. Bake the leaf and two
    // irregular pavement patches once, then issue only instanced transforms.
    readonly Grove[] litter=new Grove[3];
    int visibleFans,driftCount,patchCount;
    static void FanLeaf(Batch b,Vector3 p,Quaternion q,float size,string tone,int segments){
        Vector3 Pt(float x,float h,float z)=>p+q*(P(x,h,z)*size);

        var stem=Pt(.001f,.002f,-.041f);
        var tip=Pt(.0015f,.002f,.008f);
        void Both(Vector3 a,Vector3 z,Vector3 c,Vector3 d){
            b.Face(tone,a,z,c,d);b.Face(tone,d,c,z,a);
        }
        Both(stem,stem-q*Vector3.right*.002f,tip-q*Vector3.right*.003f,tip);
        Vector3 Leaf(float t,float r){
            float a=1.18f*t;
            float len=r*(.063f-.008f*t*t-(Mathf.Abs(t)<.01f?.012f:0));
            return Pt(Mathf.Sin(a)*len,.002f+.008f*r*t*t+.003f*r*r,Mathf.Cos(a)*len);
        }
        for(int i=0;i<segments;i++){
            float a=2f*i/segments-1,z=2f*(i+1)/segments-1;
            Both(Leaf(a,.035f),Leaf(a,1),Leaf(z,1),Leaf(z,.035f));
        }
    }
    Grove MakeFans(int id){
        var b=new Batch();
        if(id==0)FanLeaf(b,Vector3.zero,Quaternion.identity,1.24f,"f1b622",10);
        else{
            var seed=new System.Random(693+id*422);
            float R()=>(float)seed.NextDouble();
            for(int i=0;i<238;i++){
                float z=7.76f*(R()-.5f),x=-2.01f+R()*2.7f;
                if(i%2==0)x=i%4==0?-.65f-.61f*R():.65f-.23f*R();
                if(Mathf.Abs(z)<.91f&&Mathf.Abs(x)<.75f)continue;
                // Leave a dry gap over the guide strip. Keep curled tips off the kerb.
                if(x> -1.68f&&x< -1.21f)continue;
                string tone=i%5==0?"bb7418":i%3==1?"d79a23":i%7==0?"c2a440":"f3c744";
                FanLeaf(b,P(x,.137f+.005f*R(),z),Q(R()*360),.68f+.65f*R(),tone,4);
            }
        }
        var o=b.Bake(this,"SM_Env_GinkgoLeaves_"+id,city);o.SetActive(false);
        var g=new Grove{mesh=o.GetComponent<MeshFilter>().sharedMesh,mats=o.GetComponent<Renderer>().sharedMaterials};
        foreach(var m in g.mats)m.enableInstancing=true;
        return g;
    }
    // Phase is tied to the active world's clock. Respawn and evicting a
    // city block require no particle simulation or per-tree object pool.
    static Matrix4x4 WindFan(Vector3 root,Vector3 f,float time,int i,float phase){
        float a=phase+2.39996f*i;
        float u=Mathf.Repeat(time*(.123f+.034f*Mathf.Sin(a))+.618034f*i+phase,1);
        float spin=7.3f*u+a;
        float z=3.67f*Mathf.Sin(a)+.76f*Mathf.Sin(spin)+1.69f*u;
        float x=1.92f*Mathf.Cos(a)-.84f+.53f*Mathf.Cos(spin*1.52f);
        var position=root+f*z+Right(f)*x+Vector3.up*(.16f+(1-u)*(6.62f+.71f*Mathf.Cos(a)));
        float fade=Mathf.Clamp01(Mathf.Min(u*9,(1-u)*12));
        return Matrix4x4.TRS(position,Quaternion.Euler(66*Mathf.Sin(spin*2),a*58+614*u,39*Mathf.Cos(3*spin)),Vector3.one*(.001f+fade));
    }
    void Rustle(Vector3 root,float d2){
        visibleFans++;
        if(!golden||d2>52*52)return;
        var f=fanTrees[root];
        float phase=Mathf.Repeat(root.x*.17231f+root.z*.051f,1);
        if(d2<34*34&&pavedFans.Contains(root)){
            litter[phase<.5f?1:2].instances.Add(Matrix4x4.TRS(root,Q(Yaw(f)),Vector3.one));patchCount++;
        }
        int count=quality==0?3:quality==1?6:quality==2?11:16;
        if(d2>30*30)count/=2;
        for(int i=0;i<count;i++){
            litter[0].instances.Add(WindFan(root,f,s.clock,i,phase));driftCount++;
            if(litter[0].instances.Count==480)litter[0].Flush(cam,false);
        }
    }
    readonly HashSet<Vector3> pavedFans=new();
    bool LeafBed(Vector3 p,Vector3 f){
        for(int i=-4;i<=4;i++)for(float x=-1.99f;x<.7f;x+=2.68f)
            if(!paving.Hits(new Hull(p+f*i+Right(f)*x,0,.015f,.015f)))return false;
        return true;
    }
}
