using UnityEngine;

public partial class Chengdu {
    Vector3[] islandOut,islandBack;
    bool IslandBay()=>walking&&!park&&!garage&&s.destination==11&&Flat(s.p-Places[11]).sqrMagnitude<30*30;
    void SetIslandTrail(){
        var nose=Flat(s.p)+Q(s.yaw)*XZ(-1.58f,5.4f);
        var meet=XZ(-1337.37f,7148.01f);
        var drive=XZ(-1284,7282);var turn=XZ(-1303,7249.79f);
        var high=Gallery(0,RoofGrade(44),44);
        islandOut=new[]{foot,nose,drive,turn,northWalk[^1].p,northWalk[34].p,northWalk[0].p,meet,galleryToe,high};
        islandBack=new[]{high,galleryToe,meet,XZ(-1336.45f,7131.93f),XZ(-1328.52f,7131.82f),eastWalk[0].p,
            eastWalk[39].p,eastWalk[^1].p,XZ(-1266.8f,7209.41f),XZ(-1278.37f,7229.14f),turn,drive,nose,foot};
    }
    float IslandDistance(out Vector3 dir,out string label){
        var back=gardenGuide==2;
        // If F changes the destination mid-bridge, turn along that bridge.
        // Projecting to the opposite leg alone can point into the river.
        var route=back?islandBack:islandOut;
        var other=back?islandOut:islandBack;
        int segment=1;float best=float.MaxValue;
        var point=foot;
        void Project(Vector3[] path,float margin){
            for(int i=1;i<path.Length;i++){
                var a=path[i-1];var v=Flat(path[i]-a);
                var q=a+v*Mathf.Clamp01(Vector3.Dot(foot-a,v)/Mathf.Max(.001f,v.sqrMagnitude));
                float error=Flat(q-foot).sqrMagnitude;
                if(error+margin>=best)continue;
                best=error;point=q;segment=i;route=path;
            }
        }
        Project(route,0);Project(other,1);
        bool reverse=route==other;
        int step=reverse?-1:1;
        int next=reverse?segment-1:segment;
        int last=reverse?0:route.Length-1;
        float dist=Mathf.Sqrt(best)+Flat(point-route[next]).magnitude;
        for(int i=next;i!=last;i+=step)dist+=Vector3.Distance(route[i],route[i+step]);
        if(Flat(point-route[next]).sqrMagnitude<.39f&&next!=last)next+=step;
        dir=Flat((best>3?point:route[next])-foot);
        if(best>5)label="回到步道";
        else if(route==islandOut)label=back?(next<4?"回车位":next<6?"过北桥":"去北桥"):
            next<=4?"去北桥":next<=6?"过北桥":next<=8?"去花园坡道":"上观景台";
        else label=back?(next<=1?"下坡":next<=5?"去东桥":next<=7?"过东桥":"回车位"):
            next>=7?"去东桥":next>=5?"过东桥":next>0?"去花园坡道":"上观景台";
        return dist;
    }
    void IslandCompass(){
        if(gardenGuide==0){
            RectFill(24,611,252,42,Ink);TextAt(39,617,"F   步行引导    /    芙蓉岛公园",16,Mint);
            return;
        }
        float d=IslandDistance(out var dir,out string label);
        bool back=gardenGuide==2;
        bool done=back?d<1.23f:d<2.35f&&foot.y>5;
        WalkCompass(dir,done,done?(back?"E   返回车上":"已到屋顶观景台"):label+"    "+Mathf.RoundToInt(d)+" m",
            back?"返回车位    /    F 关闭引导":"去观景台    /    F 切换返程");
    }
}
