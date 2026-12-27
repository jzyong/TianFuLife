using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    // One shared outing, independent of which walker is leading. Keep height
    // for overlapping decks. Long transfers (lifts, ride exits) break the line.
    readonly List<(Vector3 p,float metres)> footsteps=new();
    int returnIndex=-1;
    bool Returning=>walking&&returnIndex>=0;
    void BeginOuting(){
        footsteps.Clear();returnIndex=-1;
        if(!park)footsteps.Add((foot,0));
        lastMapCount=-1;
    }
    void TraceStep(){
        if(park||footsteps.Count==0)return;
        if(Returning){
            int nearest=returnIndex;
            float best=1.44f;
            for(int i=returnIndex;i>=Mathf.Max(0,returnIndex-16);i--){
                var gap=footsteps[i].p-foot;
                if(Mathf.Abs(gap.y)>.5f||gap.sqrMagnitude>=best)continue;
                nearest=i;best=gap.sqrMagnitude;
            }
            if(best<1.44f)returnIndex=Mathf.Max(0,nearest-1);
            return;
        }
        var prev=footsteps[^1];var delta=foot-prev.p;
        if(delta.sqrMagnitude<.49f)return;
        // Trim a recently retraced path when backtracking through an aisle.
        for(int i=footsteps.Count-2;i>=Mathf.Max(0,footsteps.Count-24);i--){
            if((footsteps[i].p-foot).sqrMagnitude>.105f)continue;
            footsteps.RemoveRange(i+1,footsteps.Count-i-1);return;
        }
        footsteps.Add((foot,prev.metres+delta.magnitude));
    }
    void ToggleReturn(){
        if(!walking||footsteps.Count==0)return;
        if(CreekBay()||GinkgoBay())gardenGuide=0;
        if(Returning){
            footsteps.RemoveRange(returnIndex+1,footsteps.Count-1-returnIndex);
            returnIndex=-1;TraceStep();
        }else{
            TraceStep();returnIndex=footsteps.Count-1;TraceStep();
        }
        lastMapCount=-1;FitRoute();
    }
    float BackDistance=>footsteps[returnIndex].metres+(footsteps[returnIndex].p-foot).magnitude;
    void GuideBack(float w){
        var d=footsteps[returnIndex].p-foot;
        string hint;
        if(footBelow==garage&&Mathf.Abs(foot.y-s.p.y)<.52f&&(foot-s.p).sqrMagnitude<5.4f)hint="已到车旁   E 上车";
        else if(Mathf.Abs(d.y)>2)hint=d.y>0?"回程   请先上楼":"回程   请先下楼";
        else{
            float a=Mathf.DeltaAngle(lookYaw,Yaw(d));
            hint="原路回车   "+(Mathf.Abs(a)>130?"后方":a>28?"右侧":a< -28?"左侧":"前方")+"   "+DistanceText(BackDistance);
        }
        RectFill(w-248,24,224,42,Ink);RectFill(w-248,24,3,42,Gold);
        TextAt(w-235,31,hint,15,Gold,207);
    }
    void ReturnLine(bool small){
        void Trace(Vector3 a,Vector3 b){
            if((a-b).sqrMagnitude>16)return;
            if(!small)Stroke(chartData,ChartW,ChartH,PixelAt(a),PixelAt(b),5,Gold);
            else{
                Vector2 Local(Vector3 p)=>new Vector2(164,146)+new Vector2(p.x-foot.x,p.z-foot.z)*1.12f;
                MapStroke(Local(a),Local(b),5,Gold);
            }
        }
        var p=foot;
        for(int i=returnIndex;i>=0;i--){
            var q=footsteps[i].p;
            if(small&&(foot-q).sqrMagnitude>220*220)break;
            Trace(p,q);p=q;
        }
    }
}
