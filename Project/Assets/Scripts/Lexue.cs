using UnityEngine;
public partial class Chengdu {
    static readonly Vector3 LexueNode=XZ(-143.06f,118.99f);
    static bool LexueMouth(Street s)=>s.name=="乐学巷"&&s.b==LexueNode;

    // Mitre the unbroken shoulder opposite a side street. Check both trunk
    // segments so neither half can extend into a fork on its own.
    bool ThroughShoulder(Street edge,Vector3 at,float offset,out float run){
        run=0;
        var arms=branches[at];
        if(arms.Count!=3||edge.one||string.IsNullOrEmpty(edge.name))return false;
        var ray=RayOut(edge,at);
        Street trunk=null,branch=null;
        foreach(var s in arms){
            if(s==edge)continue;
            if(!s.one&&s.w==edge.w&&s.name==edge.name&&Vector3.Dot(ray,RayOut(s,at))<-.966f)trunk=s;
            else branch=s;
        }
        if(trunk==null||branch==null)return false;
        var next=RayOut(trunk,at)*(edge.b==at?1:-1);
        var arm=RayOut(branch,at)*Mathf.Sign(offset);
        if(Vector3.Dot(Right(edge.Dir),arm)>-.7f||Vector3.Dot(Right(next),arm)>-.7f)return false;
        run=offset*Vector3.Dot(edge.Dir,Right(next))/(1+Vector3.Dot(edge.Dir,next));
        return true;
    }

    // The last 50.42 m edge is paved in 32 panels. Keep the ramp breakpoints
    // snapped to the joints used by Boulevard and by the walking height query.
    static readonly Vector3 LexueAxis=LexueNode-XZ(-179.92f,84.59f);
    static readonly Vector3 LexueForward=LexueAxis.normalized;
    static readonly float Panel=LexueAxis.magnitude/Mathf.Ceil(LexueAxis.magnitude/1.6f);
    static float RampWeight(float dist)=>Mathf.Clamp01(2-Mathf.Abs(dist/Panel-7));
    static float CurbDrop(float offset)=>.093f*Mathf.Clamp01((1.63f-offset)/(1.63f-.219f));
    static float WalkDrop(Vector3 p){
        var v=LexueNode-p;
        if(v.sqrMagnitude>17*17)return 0;
        float offset=Mathf.Abs(Vector3.Dot(v,Right(LexueForward)))-4;
        if(offset<-.02f||offset>1.63f)return 0;
        return RampWeight(Vector3.Dot(v,LexueForward))*CurbDrop(offset);
    }

    static Vector3 WanTangent=>XZ(-38,53.75f).normalized;
    static Vector3 LanePost(Vector3 f)=>LexueNode-f*16+Right(f)*6.32f;
    static Vector3 WanPost=>LexueNode+Right(WanTangent)*6.32f+WanTangent*1.75f;
    void LexueCorner(Batch b,Street lane){
        var f=lane.Dir;var r=Right(f);
        void Nameplate(Vector3 p,Vector3 dir,string name,string latin,string left,string right){
            if(b==null){Solid(p,.33f,.33f);return;}
            var up=Vector3.up;var yaw=Yaw(dir);
            var trim=b.Trim(p);
            b.Box("50595b",p+up*1.39f,P(.105f,2.56f,.105f),yaw);
            b.Box("42494d",p+up*.32f,P(.24f,.39f,.24f),yaw);
            b.Box("929c99",p+up*.521f,P(.255f,.024f,.255f),yaw);
            var top=p+up*2.65f;
            b.Box("b3bab7",top,P(.124f,.69f,2.46f),yaw);
            for(int side=-1;side<=1;side+=2){
                var across=dir*side;var face=Vector3.Cross(up,across);
                var v=top+face*.071f;
                b.Box("39434b",v,P(.023f,.639f,2.41f),yaw);
                var mid=v+face*.018f;
                Inscription(trim,name,mid+up*.083f,.326f,across,"fffdf0");
                Inscription(trim,latin,mid-up*.183f,.142f,across,"ecefe6");
                for(int end=-1;end<=1;end+=2){
                    var point=mid+across*(1.054f*end);
                    trim.Box("aab6b7",point-across*(.145f*end),P(.013f,.51f,.013f),yaw);
                    Inscription(trim,end*side>0?right:left,point,.202f,across,"f6f4e5");
                }
            }
        }
        Nameplate(LanePost(f),f,"乐学巷","LEXUE LANE","西","东");
        Nameplate(WanPost,WanTangent,"万东北一路","WANDONGBEI 1ST RD","南","北");
        if(b==null)return;
        Vector3 At(float x,float d)=>LexueNode-f*d+r*x;
        for(int k=-4;k<=4;k++)b.Strip("e6e5dc",At(k*.825f,9.5f),At(k*.825f,12.6f),.444f,.051f);
        b.Strip("e6e5dc",At(.14f,13.44f),At(3.7f,13.44f),.31f,.051f);
    }
}
