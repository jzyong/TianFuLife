using UnityEngine;
public partial class Chengdu {
    // A seam is shared by asphalt, shoulders and paint. The correction runs
    // along each segment, so the lane width measured normal to it stays fixed.
    int joinedBends, filletCount;
    static Vector3 RayOut(Street s,Vector3 at)=>at==s.a?s.Dir:-s.Dir;
    float Seam(Street s,Vector3 at){
        var arms=branches[at];
        if(arms.Count!=2)return float.NaN;
        var other=arms[arms[0]==s?1:0];
        if(s.w!=other.w||s.one!=other.one||s.Shift!=other.Shift||s.one&&(s.a==at)==(other.a==at))return float.NaN;
        var next=RayOut(other,at)*(s.b==at?1:-1);
        float cos=Vector3.Dot(s.Dir,next);
        if(cos<.48f)return float.NaN;
        float tangent=Vector3.Dot(s.Dir,Right(next))/(1+cos);
        float need=(s.w*.5f+1.25f+s.Shift)*Mathf.Abs(tangent);
        if(need*2.2f>Mathf.Min((s.a-s.b).magnitude,(other.a-other.b).magnitude))return float.NaN;
        if(s==arms[0])joinedBends++;
        return tangent;
    }
    static void RoadDeck(Batch b,Street s,Vector3 start,Vector3 end,float extra,float y,float overlap,string material){
        var n=Right(s.Dir);
        Vector3 Point(bool first,float x){
            float tangent=first?s.seamIn:s.seamOut;
            float z=float.IsNaN(tangent)?(first?-overlap:overlap):tangent*(s.Shift+x);
            return (first?start:end)+n*x+s.Dir*z+Vector3.up*y;
        }
        float w=s.w*.5f+extra;
        b.Face(material,Point(true,-w),Point(false,-w),Point(false,w),Point(true,w));
    }
    // Round the inside of intersecting curbs. Reject sharp forks and tiny
    // links instead of extending a fillet across an adjacent intersection.
    void Corners(Batch b,Street s,Vector3 at){
        var arms=branches[at];
        if(arms[0]!=s||arms.Count<3||arms.Count>6||(at-Interchange).sqrMagnitude<32*32)return;
        foreach(var a in arms){
            var u=RayOut(a,at);var right=Right(u);
            float best=-1;
            Street next=null;
            foreach(var candidate in arms){
                if(a==candidate)continue;
                var v=RayOut(candidate,at);
                if(Vector3.Dot(v,right)<=0)continue;
                float score=Vector3.Dot(u,v);
                if(score>best){next=candidate;best=score;}
            }
            if(next==null||best> .54f||best<-.77f)continue;
            var w=RayOut(next,at);
            float sine=Vector3.Dot(w,right);
            float x=a.w*.5f+(a.a==at?a.Shift:-a.Shift);
            float z=next.w*.5f+(next.a==at?-next.Shift:next.Shift);
            float tu=(z+best*x)/sine,tv=(x+best*z)/sine;
            float depth=Mathf.Min(3.6f,(a.a-a.b).magnitude-tu,(next.a-next.b).magnitude-tv);
            if(depth<.75f||tu<0||tv<0)continue;
            var apex=at+right*x+u*tu+Vector3.up*.024f;
            var inside=apex-(u+w)*.63f;
            var last=apex+u*depth;
            for(int k=1;k<=5;k++){
                float t=k*.2f;
                var p=apex+depth*(u*((1-t)*(1-t))+w*(t*t));
                b.Face("414650",inside,last,p,p);
                last=p;
            }
            if(b==tileBuilder)filletCount++;
        }
    }
}
