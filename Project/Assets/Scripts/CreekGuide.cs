using UnityEngine;
using System.Linq;

public partial class Chengdu {
    Vector3[] creekOut,creekHome;
    bool CreekActive=>gardenGuide!=0&&CreekBay()&&!Returning&&foot.y<=1.1f&&Flat(foot-parkLink[0][3]).sqrMagnitude<=230*230;
    bool CreekBay()=>walking&&!park&&!garage&&s.destination==10&&Flat(s.p-XZ(-1640.14f,7255.75f)).sqrMagnitude<16;
    void SetCreekTrail(){
        var approach=new[]{foot,XZ(-1637,7252),XZ(-1637,7249),XZ(-1643,7249),XZ(-1662,7249),XZ(-1675.88f,7235.53f)}
            .Concat(parkLink[6]).ToArray();
        creekOut=approach.Concat(parkLink[4].Reverse().Skip(1)).Concat(parkLink[0].Reverse().Skip(1))
            .Concat(parkLink[2].Skip(2).Reverse().Skip(1)).Concat(parkLink[7].Skip(1)).ToArray();
        creekHome=parkLink[7].Reverse().Concat(parkLink[2].Take(2).Reverse()).Concat(parkLink[1].Skip(1))
            .Concat(parkLink[3].Skip(1)).Concat(approach.Reverse().Skip(1)).ToArray();
    }
    float PathDistance(Vector3[] path,out Vector3 towards,out int next,out float nearest){
        nearest=float.MaxValue;
        next=1;
        var here=Flat(foot);
        var closest=here;
        for(int i=1;i<path.Length;i++){
            var d=Flat(path[i]-path[i-1]);
            var p=Flat(path[i-1])+d*Mathf.Clamp01(Vector3.Dot(here-path[i-1],d)/d.sqrMagnitude);
            if((here-p).sqrMagnitude>=nearest)continue;
            nearest=(here-p).sqrMagnitude;
            next=i;closest=p;
        }
        float length=Mathf.Sqrt(nearest)+Flat(path[next]-closest).magnitude;
        for(int i=next+1;i<path.Length;i++)length+=Flat(path[i]-path[i-1]).magnitude;
        if(next+1<path.Length&&Flat(path[next]-closest).sqrMagnitude<.34f)next++;
        towards=(nearest>2.25f?closest:Flat(path[next]))-here;
        return length;
    }
    float CreekDistance(out Vector3 towards,out string label){
        float length=PathDistance(gardenGuide==1?creekOut:creekHome,out towards,out var next,out var nearest);
        label=nearest>5?"回到步道":gardenGuide==1?(next<=9?"去北侧木桥":next<=16?"走过北桥":"去世纪城路"):
            next<=4?"去南侧木桥":next<=7?"走过南桥":"回到停车位";
        return length;
    }
    void CreekCompass(){
        if(Returning||foot.y>1.1f||Flat(foot-parkLink[0][3]).sqrMagnitude>230*230)return;
        if(gardenGuide==0){
            RectFill(24,611,270,42,Ink);TextAt(39,617,"F   双桥散步    /    世纪城路",16,Mint);
            return;
        }
        float d=CreekDistance(out var dir,out string label);
        bool back=gardenGuide==2,at=d<1.1f;
        WalkCompass(dir,at,at?(back?"E   上车":"已到世纪城路"):label+"    "+Mathf.RoundToInt(d)+" m",
            back?"南桥回车    /    F 关闭引导":"北桥去程    /    F 切到南桥回车");
    }
}
