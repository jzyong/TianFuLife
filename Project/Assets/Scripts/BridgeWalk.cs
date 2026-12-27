using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    const float TerracePitch=.53f,TerraceRise=.183f;
    const int TerraceCount=4;
    static bool Seats(float station)=>station>47&&station<106;
    static float StepLevel(float lateral,float width){
        return TerraceRise*Mathf.Clamp(1+Mathf.FloorToInt((lateral-width+2.5f)/TerracePitch),0,TerraceCount);
    }
    static float GirderDepth(float run,bool low){
        float Haunch(float centre)=>Mathf.Exp(-Mathf.Abs(run-centre)/9);
        return low?1.44f+1.7f*(Haunch(32)+Haunch(91)+Haunch(169)):
            1.02f+1.36f*(Haunch(56)+Haunch(162)+Haunch(245)+Haunch(291)+Haunch(319));
    }
    readonly Dictionary<Vector2Int,List<(Span a,Span b,bool low)>> bridgeCells=new();
    static Vector2Int SpanKey(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/9),Mathf.FloorToInt(p.z/9));
    void AddSegment(Span a,Span b,bool low){
        float radius=Mathf.Max(a.width,b.width)+.6f;
        var padding=XZ(radius,radius);
        var lo=SpanKey(Vector3.Min(a.p,b.p)-padding);var hi=SpanKey(Vector3.Max(a.p,b.p)+padding);
        for(int i=lo.x;i<=hi.x;i++)for(int j=lo.y;j<=hi.y;j++){
            var key=new Vector2Int(i,j);
            if(!bridgeCells.TryGetValue(key,out var nearby))bridgeCells[key]=nearby=new();
            nearby.Add((a,b,low));
        }
    }
    bool DeckHeight(Vector3 p,float previous,out float y)=>BridgeSurface(p,previous,false,out y);
    // Walking and camera obstruction query the same local cross-section.
    // Resolve the nearest projection per deck before checking riser height.
    bool BridgeSurface(Vector3 p,float previous,bool camera,out float y){
        y=.04f;
        if(!bridgeCells.TryGetValue(SpanKey(p),out var nearby))return false;
        float best=float.MaxValue;
        foreach(var (a,b,low) in nearby){
            if(a.roof&&Vector3.Dot(Flat(p-galleryToe),galleryAxis)>roofRun+(camera?.16f:-.33f))continue;
            var d=Flat(p-a.p);var v=Flat(b.p-a.p);
            float t=Mathf.Clamp01(Vector3.Dot(d,v)/v.sqrMagnitude);
            var delta=d-v*t;
            float height=Mathf.Lerp(a.p.y,b.p.y,t),w=Mathf.Lerp(a.width,b.width,t);
            float dist=delta.sqrMagnitude;
            var axis=Vector3.Lerp(a.right,b.right,t).normalized;
            float side=Vector3.Dot(delta,axis);
            float step=low&&Seats(a.station)?StepLevel(side,w):0;
            if(camera){
                if(dist>(w+.15f)*(w+.15f)||Mathf.Abs(Vector3.Dot(delta,Right(axis)))>.46f)continue;
                float rim=Mathf.Abs(side);
                bool gap=!a.island&&(low?a.station<4.8f:side<0&&Mathf.Abs(a.station-splitAt)<5.8f);
                float cap=gap?0:rim>w-.28f?1.4f+step:0;
                if(a.roof&&Vector3.Dot(Flat(p-galleryToe),galleryAxis)>roofRun-.22f)cap=1.3f;
                float top=Mathf.Max(step+.13f,cap);
                float baseY=a.island?.42f:Mathf.Lerp(GirderDepth(a.station,low),.41f,Mathf.InverseLerp(w*.64f,w,rim));
                if(p.y>=height-baseY-.12f&&p.y<height+top)return true;
                continue;
            }
            float width=w-.47f;
            if(dist>width*width||dist>=best||Mathf.Abs(previous-height)>1.1f)continue;
            best=dist;y=height+step;
        }
        return best<float.MaxValue&&Mathf.Abs(previous-y)<=.217f;
    }
}
