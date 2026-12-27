using UnityEngine;

public partial class Chengdu {
    // Foot guidance is only offered for the tested parking bay. Match the
    // closest segment including height, so the garage does not grab a walker
    // directly over it. Never change driving navigation or player movement.
    int gardenGuide;
    static readonly Vector3[] courtTrail={
        P(18.92f,-4,7),P(18.92f,-4,2),P(-22,-4,2),XZ(-62,2),XZ(-66,2),
        XZ(-66,20),XZ(-25,20),XZ(-25,32),XZ(-25,37),XZ(-23.58f,45),
        XZ(-23,50),XZ(-25.65f,54.5f),XZ(-25.65f,57)
    };
    static readonly Vector3[] foyerTrail={
        courtTrail[0],courtTrail[1],courtTrail[2],courtTrail[3],courtTrail[4],courtTrail[5],
        XZ(3.02f,20),XZ(4,50)+Q(186)*XZ(0,12),XZ(4,50)+Q(186)*XZ(0,4.36f)
    };
    static readonly Vector3[] westTrail={
        courtTrail[0],courtTrail[1],courtTrail[2],courtTrail[3],courtTrail[4],
        XZ(-66,-20),XZ(-61.39f,-20),XZ(-60,-54)+Q(-6)*XZ(0,12),XZ(-60,-54)+Q(-6)*XZ(0,4.36f)
    };
    bool westGuide;
    void ToggleTerrace(bool west=false){
        if(!HomeBay()||rooftop!=null||ridingLift!=null||riding)return;
        gardenGuide=gardenGuide>=3&&westGuide==west?0:3;
        westGuide=west;
    }
    static readonly Vector3[] courtExit={XZ(-18,58.28f),XZ(-18,53.51f),XZ(-22,51)};
    bool HomeBay()=>walking&&!park&&garage&&(s.p-P(20.5f,-4,6.8f)).sqrMagnitude<.16f;
    void CycleGarden(){
        if(!HomeBay()&&!IslandBay()&&!CreekBay()&&!GinkgoBay())return;
        if(GinkgoBay()&&leafBack==null){
            leafBack=(Vector3[])leafRoute.Clone();System.Array.Reverse(leafBack);
        }
        if(CreekBay()||GinkgoBay()){
            if(Returning)ToggleReturn();
            mapDirty=true;lastMapCount=-1;
        }
        gardenGuide=gardenGuide>=3?0:(gardenGuide+1)%3;
    }
    float GardenDistance(out Vector3 towards,out string step){
        bool lift=gardenGuide>=3,back=gardenGuide==2||gardenGuide==4;
        var track=lift?(westGuide?westTrail:foyerTrail):courtTrail;
        bool east=!lift&&back&&foot.z>49&&foot.x> -23;
        int last=track.Length-1;
        // From the exit, rejoin the main path south of the slide.
        int end=east?courtExit.Length+9:last;
        Vector3 At(int i)=>east?(i<3?courtExit[i]:courtTrail[end-i]):track[back?last-i:i];
        int next=1;float best=float.MaxValue;
        Vector3 point=foot;
        for(int i=1;i<=end;i++){
            var a=At(i-1);var delta=At(i)-a;
            var p=a+delta*Mathf.Clamp01(Vector3.Dot(foot-a,delta)/delta.sqrMagnitude);
            float error=(p-foot).sqrMagnitude;
            if(error<best){best=error;next=i;point=p;}
        }
        float distance=Mathf.Sqrt(best)+Vector3.Distance(point,At(next));
        for(int i=next;i<end;i++)distance+=Vector3.Distance(At(i),At(i+1));
        if((point-At(next)).sqrMagnitude<.48f&&next<end)next++;
        towards=(best>2.25f?point:At(next))-foot;
        step=best>4?"回到步道":back?(footBelow?"B1 车位":Mathf.Abs(foot.z)>24?(lift?"返回中庭":"穿过凉亭"):"车库坡道"):
              footBelow?(foot.x> -22?"车库通道":"上行坡道"):lift&&westGuide&&foot.z< -14?"F3 门厅":foot.x< -61?"转入中庭":lift?"F2 门厅":foot.z<32?"本草荟凉亭":"熊猫滑梯";
        return distance;
    }
    void GardenCompass(){
        if(GinkgoBay()){LeafCompass();return;}
        if(CreekBay()){CreekCompass();return;}
        if(IslandBay()){IslandCompass();return;}
        if(!HomeBay()||riding||seatProgress>0||foot.x< -81||foot.x>52||Mathf.Abs(foot.z)>84)return;
        if(gardenGuide==0){
            if((footBelow&&Flat(foot-s.p).sqrMagnitude<81)||Flat(foot-playOrigin).sqrMagnitude<49){
                RectFill(24,611,389,42,Ink);TextAt(39,617,"F   中庭滑梯    /    L   空中花园    /    N   观山",16,Mint);
            }
            return;
        }
        float d=GardenDistance(out var dir,out string step);
        bool arrived=gardenGuide==3?d<1.25f:gardenGuide==1?AtStairs(foot,4.68f,1.36f):footBelow&&d<1.41f;
        WalkCompass(dir,arrived,
            arrived?(gardenGuide==3?"E   乘电梯上楼":gardenGuide==1?"E   一起玩滑梯":"E   返回车上"):step+"    "+Mathf.RoundToInt(d)+" m",
            gardenGuide==3?(westGuide?"F3 观山    /    N 关闭引导":"F2 空中花园    /    L 关闭引导"):gardenGuide==4?(westGuide?"回车位    /    N 关闭步行引导":"回车位    /    L 关闭步行引导"):gardenGuide==1?"去滑梯    /    F 切换为返回车位":"回车位    /    F 关闭步行引导");
    }
    void WalkCompass(Vector3 dir,bool arrived,string title,string caption){
        RectFill(24,569,278,90,Ink);
        RectFill(24,569,4,90,Mint);
        TextAt(81,580,title,18,Color.white);
        TextAt(41,621,caption,15,Mint);
        if(arrived){RectFill(47,589,14,14,Gold);return;}
        var matrix=GUI.matrix;
        var center=new Vector3(54,595,0);
        // Compose in the 720-unit canvas. GUIUtility.RotateAroundPivot
        // takes a screen pivot and would separate the arrow at other scales.
        Matrix4x4 Turn(Vector3 at,float angle)=>Matrix4x4.TRS(at,Quaternion.Euler(0,0,angle),Vector3.one)*Matrix4x4.Translate(-at);
        GUI.matrix=matrix*Turn(center,Mathf.DeltaAngle(lookYaw,Yaw(dir)));
        RectFill(52,583,4,24,Mint);
        for(int i=-1;i<=1;i+=2){
            var arrow=GUI.matrix;
            GUI.matrix=arrow*Turn(new Vector3(54,583,0),i*44);
            RectFill(52,582,4,15,Mint);GUI.matrix=arrow;
        }
        GUI.matrix=matrix;
    }
}
