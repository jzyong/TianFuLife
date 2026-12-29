using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    static readonly Vector3 boxOrigin=XZ(-3447.37f,9997.7f);
    static Vector3 Kiosk(float x,float y,float z)=>boxOrigin+P(x,y,z);
    static bool ReadingDeck(Vector3 p)=>Mathf.Abs(p.x-boxOrigin.x)<8.69f&&p.z>9992.72f&&p.z<10007.53f;
    bool GinkgoBay()=>walking&&!garage&&!park&&s.destination==3&&Flat(s.p-XZ(-3291.76f,10020.94f)).sqrMagnitude<.36f;
    // The forecourt includes a short exit along the passenger gap. This
    // corridor runs BETWEEN the two cars for the entire length of the bay.
    readonly Vector3[] leafRoute={
        XZ(-3293.34f,10021.1f),XZ(-3293.64f,10017),XZ(-3296,10012),
        XZ(-3296,10006.07f),XZ(-3320.45f,10006.07f),XZ(-3325,10008.75f),
        XZ(-3341,10009.15f),XZ(-3385,10009.93f),XZ(-3392,10010),XZ(-3447.37f,10008.25f),
        Kiosk(0,0,4.72f),Kiosk(0,0,-.96f)
    };
    Vector3[] leafBack;
    Vector3[] ringPath,ringBack;
    Vector3[] mallLink,coffeePath,coffeeBack;
    const int CoffeeOut=5,CoffeeHome=6;
    bool ByStairCafe(){
        var d=Flat(foot-RingCentre);var f=RingGateAxis(2);
        return Vector3.Dot(d,f)>55.4f&&Vector3.Dot(d,f)<97&&Mathf.Abs(Vector3.Dot(d,Right(f)))<27;
    }
    void CoffeeGuide(){
        if(Returning)ToggleReturn();
        PrepareRingGuide();
        gardenGuide=gardenGuide==CoffeeHome?0:gardenGuide==CoffeeOut||AtCoffee(foot)?CoffeeHome:CoffeeOut;
        mapDirty=true;lastMapCount=-1;
    }
    bool OnMallLink=>foot.x< -3734&&foot.x> -4100&&foot.z>10036&&foot.z<10074&&
        (foot.y<.18f||Flat(foot-RingCentre).sqrMagnitude>55.4f*55.4f);
    void RingGuide(){
        if(Returning)ToggleReturn();
        PrepareRingGuide();
        gardenGuide=gardenGuide==4||gardenGuide==CoffeeHome?0:
            gardenGuide==CoffeeOut||ByStairCafe()?CoffeeHome:gardenGuide==3||OnMallLink?4:3;
        mapDirty=true;lastMapCount=-1;
    }
    void PrepareRingGuide(){
        if(ringPath==null){
            // Continue along the south pavement past the reading room, then turn away
            // from traffic for the toe of the southeast ramp.
            var path=new List<Vector3>(leafRoute);
            path.RemoveRange(10,2);
            var f=RingGateAxis(3);
            path.AddRange(new[]{XZ(-3469,10007.92f),XZ(-3473,10003.22f),XZ(-3494,10003.22f),
                XZ(-3498,10006.99f),XZ(-3629,10001.46f),XZ(-3629,9948),RingCentre+f*87,RingCentre+f*50});
            mallLink=new[]{XZ(-3945,10071),XZ(-3945,10052),XZ(-3834,10054),XZ(-3760,10056),
                RingCentre+RingGateAxis(1)*73,RingCentre+RingGateAxis(1)*50};
            ringPath=path.ToArray();ringBack=(Vector3[])ringPath.Clone();System.Array.Reverse(ringBack);
            // Follow the southern quarter-circle. No straight diagonal over traffic.
            for(int j=1;j<=16;j++)path.Add(RingCentre+RingRay((-8-j)*Mathf.PI/32)*50);
            path.Add(RingCentre+RingGateAxis(2)*78);
            path.Add(CoffeePoint(4,0,4));
            path.Add(CoffeePoint(0,0,1.85f));
            coffeePath=path.ToArray();path.Reverse();coffeeBack=path.ToArray();
        }
    }
    Vector3[] LeafPath=>gardenGuide==CoffeeOut?coffeePath:gardenGuide==CoffeeHome?coffeeBack:gardenGuide==3?ringPath:gardenGuide==4?ringBack:gardenGuide==1?leafRoute:leafBack;
    bool LeafActive=>GinkgoBay()&&gardenGuide!=0&&!Returning;
    // Only take ownership on the stair or directly below its upper landing.
    // The bottom and upper landings project to the same map location.
    bool CoilLeg(out Spiral stair,out int next,out Vector3 aim,out float left){
        stair=default;next=-1;aim=Vector3.zero;left=0;
        if(gardenGuide<3||!NearRing(foot))return false;
        var delta=Flat(foot-RingCentre);
        int k=RingGate(delta);
        if(k==2||delta.sqrMagnitude<54.3f*54.3f)return false;
        stair=spirals[k];
        var v=Flat(foot-stair.centre);
        if(v.sqrMagnitude>70)return false;
        float z=Vector3.Dot(v,stair.outward),x=Vector3.Dot(v,stair.across);
        if(x<0&&z<0){
            if(foot.y>5.55f&&Mathf.Abs(x+CoilRadius)<CoilHalf){
                aim=stair.Landing(0,50)-Flat(foot);
                left=aim.magnitude;return true;
            }
            if(foot.y>.18f||Mathf.Abs(z+CoilRadius)>1.14f||x< -5)return false;
            // Aim past the first riser before the landing waypoint is
            // reached, otherwise its arrival tolerance can stall the arrow.
            next=x<-.42f?SpiralSteps:SpiralSteps-2;
        }else{
            if(foot.y<.18f||Mathf.Abs(v.magnitude-CoilRadius)>CoilHalf)return false;
            float angle=Mathf.Atan2(z,-x);
            if(angle<0)angle+=Mathf.PI*2;
            next=Mathf.Clamp(Mathf.FloorToInt(angle/CoilStep)-2,0,SpiralSteps-1);
        }
        aim=stair.Tread(next)-Flat(foot);
        if(next==0&&aim.magnitude<.32f){
            next=-1;aim=stair.Landing(0,50)-Flat(foot);
        }
        left=aim.magnitude+(next<0?0:next*CoilStep*CoilRadius+CoilStart-50);
        return true;
    }
    static float AngleToGate(Vector3 delta,int gate)=>
        Mathf.DeltaAngle(gate*90+45,Mathf.Atan2(delta.z,delta.x)*Mathf.Rad2Deg)*Mathf.Deg2Rad;
    float PastRing(){
        var path=gardenGuide==CoffeeOut?coffeePath:ringBack;
        float remain=0;
        for(int j=gardenGuide==CoffeeOut?path.Length-3:1;j<path.Length;j++)
            remain+=Flat(path[j]-path[j-1]).magnitude;
        return remain;
    }
    bool DeckLeg(out Spiral stair,out int next,out Vector3 aim,out float left,out int gate,out float turn){
        bool climb=CoilLeg(out stair,out next,out aim,out left);
        gate=gardenGuide==CoffeeOut?2:3;turn=0;
        if(!climb)stair=default;
        if(gardenGuide==3)return climb;
        if(gardenGuide<3)return false;
        var p=Flat(foot-RingCentre);
        if(!climb&&(foot.y<5.5f||p.sqrMagnitude>54.56f*54.56f))return false;
        turn=AngleToGate(climb?stair.outward:p,gate);
        if(!climb){
            if(Mathf.Abs(turn)<.024f)return false;
            aim=RingCentre+RingRay((gate*2+1)*Mathf.PI*.25f+Mathf.MoveTowards(turn,0,.136f))*50-Flat(foot);
        }
        left+=50*Mathf.Abs(turn)+PastRing();
        return true;
    }
    float LeafDistance(out Vector3 towards,out string label){
        if(DeckLeg(out var stair,out _,out towards,out float remainingLeg,out int gate,out _)){
            label=stair.top>0?"沿旋梯上桥":gate==2?"沿环廊到西南口":"沿环廊到东南口";
            return remainingLeg;
        }
        if(gardenGuide==CoffeeOut||gardenGuide==CoffeeHome){
            bool toCafe=gardenGuide==CoffeeOut;
            float distance=PathDistance(LeafPath,out towards,out int step,out float off);
            int segment=toCafe?step:LeafPath.Length-step;
            label=off>5?"回到步道":segment==4||segment==12?"过街，留意来车":
                segment==ringPath.Length-1?(toCafe?"沿东南坡道上桥":"从东南口下桥"):
                segment<ringPath.Length?(toCafe?"沿交子大道向西":"返回金融城车位"):
                segment<=ringPath.Length+15?(toCafe?"沿环廊到西南口":"沿环廊到东南口"):
                segment==ringPath.Length+16?(toCafe?"沿大台阶下桥":"沿大台阶上桥"):
                toCafe?"到咖啡厅窗口":"到西南大台阶";
            return distance;
        }
        if(gardenGuide>=3){
            if(gardenGuide==3&&OnMallLink){
                towards=Vector3.zero;label="悠方广场";return 0;
            }
            if(gardenGuide==3&&foot.y>5.5f&&Flat(foot-RingCentre).sqrMagnitude<54*54){
                towards=Vector3.zero;label="环廊观景";return 0;
            }
            if(gardenGuide==4&&OnMallLink){
                float remaining=PathDistance(mallLink,out towards,out int leg,out _)+50*Mathf.PI;
                for(int j=1;j<ringBack.Length;j++)remaining+=Flat(ringBack[j]-ringBack[j-1]).magnitude;
                label=leg==mallLink.Length-1?"从西北梯上桥":"沿悠方广场往西北梯";
                return remaining;
            }
        }
        float length=PathDistance(LeafPath,out towards,out var next,out var gap);
        if(gardenGuide>=3){
            int i=gardenGuide==3?next:LeafPath.Length-next;
            label=gap>5?"回到交子步道":i==4||i==12?"过街，留意来车":i==LeafPath.Length-1?
                (gardenGuide==3?"沿东南坡道上桥":"从东南坡道下桥"):i>=15?"沿广场步道走":gardenGuide==3?"沿交子大道向西":"返回金融城车位";
            return length;
        }
        label=gap>5?"回到银杏步道":gardenGuide==1?
            next<=2?"从两车之间走出":next<=3?"去南侧斑马线":next==4?"留意来车，过街":next<=9?"沿银杏步道向西":"进书亭，到长椅前":
            next<=2?"走出书亭":next<=7?"沿银杏步道向东":next==8?"留意来车，过街":"回到停车位";
        return length;
    }
    void LeafCompass(){
        if(Returning||seatProgress>0||Flat(foot-s.p).sqrMagnitude>830*830)return;
        if(gardenGuide==0){
            if(foot.x> -3285)return;
            if(OnMallLink){
                RectFill(24,611,385,42,Ink);
                TextAt(39,617,"悠方广场    /    J  经交子之环返回车位",16,Mint);
                return;
            }
            RectFill(24,611,512,42,Ink);TextAt(39,617,"F  银杏书亭    /    J  交子之环    /    I  咖啡厅    /    U  切换叶色",16,Mint,490);
            return;
        }
        float d=LeafDistance(out var dir,out string label);
        if(gardenGuide==CoffeeOut||gardenGuide==CoffeeHome){
            bool toCafe=gardenGuide==CoffeeOut;
            bool here=toCafe?AtCoffee(foot):d<1.1f;
            WalkCompass(dir,here,here?(toCafe?"E   调制饮品":"E   上车"):label+"    "+Mathf.CeilToInt(d)+" m",
                toCafe?"西南咖啡厅    /    I 返回车位":"返回车位    /    I 关闭引导");
            return;
        }
        if(gardenGuide>=3){
            bool arrived=d<1.1f;
            WalkCompass(dir,arrived,arrived?(gardenGuide==3?(OnMallLink?"西行至广场长椅":"交子之环   /   西北梯通往悠方"):"E   上车"):label+"    "+Mathf.RoundToInt(d)+" m",
                gardenGuide==3?(OnMallLink?"悠方广场    /    J 返回车位":"I 去咖啡厅    /    J 返回车位"):"返回车位    /    J 关闭引导");
            return;
        }
        bool back=gardenGuide==2,done=d<1.1f;
        WalkCompass(dir,done,done?(back?"E   上车":"银杏书亭   /   长椅旁按 E"):label+"    "+Mathf.RoundToInt(d)+" m",
            back?"返回车位    /    F 关闭引导":"银杏书亭    /    F 切到回车路线");
    }
    void GinkgoLanding(Batch b){
        if(b==null)return;
        var t=b.Trim(leafRoute[2]);
        // Keep the parking aisle and the approach to the junction clear.
        b.Box("a2a4a3slate",P(-3294.46f,.033f,10013.85f),P(5.28f,.055f,6.59f));
        for(int i=0;i<7;i++){
            float z=10011.02f+i*.96f;
            t.Box("707579",P(-3294.46f,.063f,z),P(5.24f,.004f,.018f));
        }
        for(int k=0;k<2;k++){
            float x=-3294.77f+.05f*k;
            t.Strip("cca462",XZ(x,10013.05f),XZ(x+.5f,10016.54f),.29f,.066f+k*.001f);
        }
        for(int j=0;j<5;j++)t.Box("cca462",P(-3297.48f,.042f,10005.45f+j*.297f),P(.62f,.006f,.185f));
        t.Box("243637",P(-3294.2f,1.15f,10008.87f),P(.135f,2.22f,1.03f));
        t.Box("c4995dmetal",P(-3294.2f,2.26f,10008.87f),P(.16f,.054f,1.03f));
        Inscription(t,"交子大道",P(-3294.275f,1.93f,10008.87f),.208f,Vector3.forward);
        Inscription(t,"JIAOZI AVE",P(-3294.275f,1.66f,10008.87f),.118f,Vector3.forward,"c7d2bd");
        Inscription(t,"银杏书亭",P(-3294.275f,1.04f,10008.87f),.19f,Vector3.forward);
        Inscription(t,"GINKGO",P(-3294.275f,.8f,10008.87f),.138f,Vector3.forward,"c7d2bd");
    }
    // Original street reading pavilion inspired by Jiaozi's public boxes.
    // Floor, bench and approach use the same world coordinates as the guide.
    IEnumerable<int> StreetReading(Batch b){
        var seat=new Hull(Kiosk(0,.133f,-2.18f),0,1.46f,.338f);
        if(b==null){
            financeSeats[2]=seat;
            lowFurniture.Add(seat);
            walkOnly.Add(new Hull(boxOrigin,0,8.66f,5.06f));
            Solid(Kiosk(0,0,-4.26f),15.4f,.92f);
            Solid(P(-3294.2f,0,10008.87f),.15f,1.04f);
            for(int k=-1;k<=1;k+=2){
                Solid(Kiosk(k*7.52f,0,0),.24f,9.32f);
                Solid(Kiosk(k*4.59f,0,4.55f),6.01f,.18f);
                Solid(Kiosk(k*5.22f,0,-.22f),.95f,4.38f);
                RegisterLamp(Kiosk(k*3.24f,3.21f,-1.66f),5);
                RegisterLamp(Kiosk(k*3.24f,3.21f,2.71f),5);
            }
            yield break;
        }
        var t=b.Trim(boxOrigin);
        const string steel="223134metal",bronze="ad8953metal",oak="9b6642wood",light="ffe2ad!",glassId="447e84shopglass";
        void Box(string key,float x,float y,float z,float w,float h,float d)=>b.Box(key,Kiosk(x,y,z),P(w,h,d));
        void Fine(string key,float x,float y,float z,float w,float h,float d)=>t.Box(key,Kiosk(x,y,z),P(w,h,d));
        Box("a2a4a3slate",0,.063f,2.41f,17.38f,.14f,14.78f);
        for(int i=-7;i<=7;i++)Fine("707579",i*1.13f,.136f,2.39f,.012f,.004f,14.76f);
        for(int i=-4;i<=8;i++)Fine("707579",0,.137f,1.11f*i,17.31f,.004f,.012f);
        Box("344244",0,2.46f,-4.55f,15.2f,4.7f,.22f);
        Box(steel,0,4.95f,0,15.87f,.21f,9.8f);
        Box(oak,0,4.8f,0,15.7f,.093f,9.62f);
        Box(steel,0,3.59f,5.38f,16.85f,.23f,2.61f);
        Box(oak,0,3.458f,5.38f,16.73f,.062f,2.54f);
        Box(steel,0,3.98f,6.64f,4.42f,.89f,.13f);
        Box(bronze,0,3.6f,6.69f,16.84f,.049f,.021f);
        Box(light,0,3.422f,6.46f,16.34f,.032f,.046f);
        Box(light,0,4.72f,-3.42f,14.75f,.062f,.11f);
        for(int i=-11;i<=11;i++){
            Fine("6e4732wood",i*.65f,4.7f,0,.075f,.115f,9.42f);
            Fine(bronze,i*.69f,5.11f,0,.039f,.135f,9.74f);
        }
        for(int i=-3;i<=3;i++){
            Fine("f5d79c!",i*2.03f,3.408f,5.56f,.29f,.046f,.29f);
        }
        Inscription(t,"银杏书亭",Kiosk(0,3.95f,6.71f),.61f,Vector3.left);
        Inscription(t,"GINKGO",Kiosk(0,3.04f,4.7f),.32f,Vector3.left);
        Box(steel,0,2.98f,4.55f,3.39f,.63f,.19f);
        Box(steel,0,4.17f,4.55f,15.29f,1.16f,.18f);
        for(int k=-1;k<=1;k+=2){
            Box(steel,k*4.56f,.26f,4.55f,6.01f,.25f,.193f);
            Box(steel,k*7.52f,.26f,0,.193f,.25f,9.16f);
            for(int i=0;i<=4;i++){
                float x=k*(1.59f+i*1.48f),z=i*2.27f-4.54f;
                Box(steel,x,1.93f,4.55f,.112f,3.62f,.158f);
                Box(steel,k*7.52f,2.5f,z,.143f,4.67f,.142f);
                if(i<4){
                    Box(glassId,x+k*.74f,1.87f,4.55f,1.46f,3.02f,.017f);
                    Box(glassId,k*7.52f,2.51f,z+1.135f,.017f,4.32f,2.22f);
                    Fine(bronze,x+k*.74f,1.36f,4.57f,1.46f,.029f,.026f);
                }
            }
            for(int j=0;j<11;j++)Fine(oak,k*(5.01f+.215f*j),2.4f,4.78f,.065f,4.58f,.206f);
            for(int i=-1;i<=1;i++){
                float x=k*3.24f,z=i*2.71f;
                Fine(steel,x,4.14f,z,.021f,1.21f,.021f);
                Fine(oak,x,3.51f,z,.58f,.235f,.58f);
                Box(light,x,3.38f,z,.53f,.046f,.53f);
            }
        }
        for(int i=-1;i<=1;i++)Fine(steel,i*1.22f,.31f,-2.18f,.085f,.36f,.6f);
        for(int j=0;j<7;j++)Box(oak,0,.504f,-1.92f-.087f*j,2.94f,.048f,.078f);
        for(int j=0;j<4;j++)Box(oak,0,.662f+.1f*j,-2.45f-.022f*j,2.94f,.083f,.043f);
        foreach(int k in new[]{-1,1})Fine(steel,k*1.24f,.62f,-2.53f,.058f,.84f,.086f);
        yield return 0;
        string[] colors={"e3cc99","864a39","6a8682","cadaaf","b08b60","48515a","f3e4c5"};
        var rng=new System.Random(152);
        // Full-height rear stacks and two lower islands leave the entrance open.
        for(int bank=-1;bank<=1;bank++){
            int bays=bank==0?12:4,rows=bank==0?8:4;
            float pitch=bank==0?1.17f:1.05f;
            for(int i=0;i<bays;i++){
                float offset=(i-(bays-1)*.5f)*pitch;
                var p=bank==0?Kiosk(offset,0,-4.21f):Kiosk(bank*5.22f,0,offset-.22f);
                var right=bank==0?Vector3.right:Vector3.forward;
                var front=bank==0?Vector3.forward:Vector3.left*bank;
                void Stack(string id,float x,float y,float z,float w,float h,float d){
                    var size=bank==0?P(w,h,d):P(d,h,w);
                    var at=p+right*x+front*z+Vector3.up*y;
                    t.Box(id,at,size);
                }
                float height=rows*.428f+.22f;
                b.Box(oak,p+Vector3.up*(height*.5f+.14f),bank==0?P(pitch,height,.45f):P(.84f,height,pitch));
                float lip=bank==0?.225f:.42f;
                Stack("392e23",0,.18f+height*.5f,lip+.005f,pitch-.065f,height-.12f,.014f);
                for(int j=0;j<=rows;j++){
                    float y=.274f+j*.428f;
                    Stack(oak,0,y,lip+.122f,pitch,.044f,.298f);
                    if(j==rows)break;
                    if(j%3==0)Stack(light,0,y+.38f,lip+.12f,pitch-.06f,.017f,.035f);
                    for(int m=0;m<11;m++){
                        float h=.241f+.118f*(float)rng.NextDouble();
                        Stack(colors[rng.Next(colors.Length)],(m-5)*.085f,y+.024f+h*.5f,lip+.143f,.078f,h,.188f);
                    }
                }
                if(i%2==0)yield return 0;
            }
        }
    }
}
