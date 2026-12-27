using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public partial class Chengdu {
    HomeTower rooftop,ridingLift;
    Transform carInterior;
    readonly Transform[] innerLeaves=new Transform[2];
    readonly Vector3[] liftMark=new Vector3[2];
    readonly float[] doorYaw=new float[2];
    float rideClock,liftHeight,liftDuration;
    int leftRider;
    Light foyerLight;
    void LiftEntrance(Batch b,HomeTower h,int level,Transform parent){
        float y=level*h.roof;
        void Panel(string id,float x,float z,float up,float w,float d,float ht)=>
            b.Box(id,h.World(x,up+y,z),P(w,ht,d),h.yaw);
        for(int i=0;i<2;i++){
            int k=i*2-1;
            Panel(warmWall,2.41f*k,2.76f,1.37f,2.58f,.34f,2.74f);
            Panel("865337wood",2.69f*k,2.95f,1.37f,1.35f,.06f,2.74f);
            for(int j=0;j<8;j++)Panel("b79066wood",k*(2.1f+j*.17f),3,1.37f,.072f,.059f,2.74f);
            Panel(brassTrim,1.155f*k,2.96f,1.26f,.094f,.18f,2.54f);
            Panel(glowLine,1.92f*k,2.97f,1.38f,.063f,.05f,2.27f);
            Panel(darkEdge,1.52f*k,2.965f,1.24f,.164f,.054f,.41f);
            Panel(glowLine,1.52f*k,3.001f,1.26f,.069f,.021f,.07f);
            // Panel slides into the recess behind the stone return.
            var leaf=new Batch();
            leaf.Box("777b7fmetal",P(0,1.24f,0),P(1.11f,2.46f,.073f));
            leaf.Box("494743",P(-k*.539f,1.24f,.039f),P(.023f,2.46f,.018f));
            var t=h.doors[level,i]=leaf.Bake(this,"Landing door",parent).transform;
            t.rotation=h.q;
        }
        h.Doors(level,0);
        Panel(greenStone,0,2.88f,2.74f,3.94f,.37f,.49f);
        Panel(brassTrim,0,3.08f,2.49f,3.98f,.09f,.042f);
        Inscription(b,h.label,h.World(.87f,y+2.739f,3.078f),.336f,h.q*Vector3.left,glowLine);
        Inscription(b,level==1?"空中花园":"本草荟",h.World(-.22f,y+2.739f,3.079f),.218f,h.q*Vector3.left,glowLine);
        if(level==0){
            Panel(warmWall,0,2.81f,3.15f,7.35f,.47f,.33f);
            return;
        }
        Panel(darkEdge,0,3.27f,2.91f,11,.94f,.17f);
        Panel(glowLine,0,3.71f,2.832f,10.79f,.035f,.036f);
    }
    // Floor indicator lives on the wall inside the moving cabin.
    readonly GameObject[] floorSegments=new GameObject[14];
    static readonly int[] digitMasks={63,6,91,79,102,109,125,7,127,111,0,80};
    int displayLevel=-1;
    int LiftLevel(HomeTower h)=>liftHeight>h.roof-.15f?0:Mathf.Min(h.floors,Mathf.FloorToInt(liftHeight/3.25f)+1);
    void SetIndicator(int level){
        if(displayLevel==level)return;
        displayLevel=level;
        for(int i=0;i<14;i++){
            int digit=i<7?(level<10?10:level/10):level==0?11:level%10;
            floorSegments[i].SetActive((digitMasks[digit]&(1<<(i%7)))!=0);
        }
    }
    void PrepareCab(){
        if(carInterior)return;
        var b=new Batch();
        b.Box("cdbda4showfloor",P(0,-.012f,1.296f),P(3.1f,.08f,2.88f));
        b.Box("ded1ba",P(0,2.48f,1.253f),P(3.1f,.094f,2.78f));
        b.Box("865337wood",P(0,1.25f,-.097f),P(3.1f,2.5f,.1f));
        b.Box(greenStone,P(0,1.51f,0),P(2.75f,1.4f,.16f));
        Inscription(b,"本草荟",P(0,1.53f,.099f),.347f,Vector3.left,glowLine);
        for(int i=0;i<2;i++){
            int k=i*2-1;
            b.Box("97623ewood",P(1.515f*k,1.25f,1.262f),P(.07f,2.5f,2.83f));
            for(int m=0;m<5;m++)b.Box(brassTrim,P(1.475f*k,1.25f,.52f*m+.14f),P(.024f,2.49f,.029f));
            b.Box("dce3e8metal",P(1.385f*k,.95f,1.33f),P(.076f,.082f,2.43f));
            b.Box(glowLine,P(.96f*k,2.42f,1.21f),P(.23f,.052f,2.33f));
            b.Box("777b7fmetal",P(1.334f*k,1.25f,2.58f),P(.43f,2.5f,.088f));
            b.Box(darkEdge,P(1.3f*k,1.54f,2.526f),P(.292f,1.17f,.042f));
            for(int m=0;m<2;m++){
                b.Box(m==0?glowLine:"b9b6aa",P(1.31f*k,1.25f+.22f*m,2.49f),P(.11f,.106f,.03f));
            }
        }
        carInterior=b.Bake(this,"Courtyard lift",city).transform;
        Vector2[] offsets={new(0,1),new(.5f,.5f),new(.5f,-.5f),new(0,-1),new(-.5f,-.5f),new(-.5f,.5f),new(0,0)};
        for(int i=0;i<14;i++){
            var d=offsets[i%7];
            var size=d.x==0?P(.077f,.013f,.01f):P(.013f,.077f,.01f);
            var at=P(1.3f+(i<7?-.061f:.061f)+d.x*.094f,1.87f+d.y*.094f,2.496f);
            floorSegments[i]=Part(carInterior,glowLine,at,size).gameObject;
        }
        for(int i=0;i<2;i++)innerLeaves[i]=Part(carInterior,"777b7fmetal",Vector3.zero,P(1.11f,2.48f,.05f));
    }
    HomeTower Landing(Vector3 p){
        if(footBelow||park||Mathf.Abs(p.x)>105||Mathf.Abs(p.z)>90)return null;
        foreach(var h in homes){
            var v=h.Local(p);
            if(Mathf.Abs(v.x)<3.47f&&v.z>=2.6f&&v.z<14.4f)return h;
        }
        return null;
    }
    bool TryLift(){
        if(ridingLift!=null)return true;
        if(riding||touring||seated||seatProgress>0)return false;
        var h=rooftop??Landing(foot);
        if(h==null)return false;
        var a=h.Local(foot);var b=h.Local(partner);
        if(Mathf.Abs(a.x)>1.98f||a.z>5.64f||a.z<3)return false;
        if(Mathf.Abs(b.x)>2.38f||b.z>7.17f||b.z<3||Mathf.Abs(b.y-a.y)>.2f){
            Tell("请等同伴靠近电梯");return true;
        }
        ridingLift=h;rideClock=0;liftDuration=h.roof/6+2;
        liftHeight=rooftop!=null?h.roof:0;
        leftRider=(a.x<=b.x)==walkKid?1:0;
        int k=walkKid?1:0;
        liftMark[k]=a;liftMark[1-k]=b;doorYaw[k]=walkYaw;doorYaw[1-k]=companionYaw;
        PrepareCab();carInterior.gameObject.SetActive(true);
        footVelocity=inputStep=Vector3.zero;ResetFormation();
        jog=companionJog=stride=companionStride=stairOffset=0;
        cameraArm=-1;shoulder=0;lookPitch=4;lookYaw=h.yaw+180;
        LiftTick(0);return true;
    }
    // Constant acceleration for two seconds, cruise, symmetric brake.
    float RideMetres(float t){
        t=Mathf.Clamp(t,0,liftDuration);
        if(t<2)return 1.5f*t*t;
        float tail=liftDuration-t;
        return tail<2?ridingLift.roof-1.5f*tail*tail:6*(t-1);
    }
    void LiftTick(float dt){
        var h=ridingLift;rideClock+=dt;
        const float run=4.4f;
        float arrival=run+liftDuration;
        float Smooth(float begin,float time)=>Mathf.SmoothStep(0,1,(rideClock-begin)/time);
        float leave=Smooth(.79f,2.15f),emerge=Smooth(arrival+.89f,1.65f);
        float source=Smooth(.04f,.74f)-Smooth(run-1.02f,.78f);
        float dest=Smooth(arrival+.12f,.76f)-Smooth(arrival+2.65f,.75f);
        int first=rooftop==null?0:1;
        h.Doors(first,source);h.Doors(1-first,dest);
        for(int i=0;i<2;i++)innerLeaves[i].localPosition=P((i*2-1)*(.555f+1.14f*(source+dest)),1.24f,2.603f);
        float travel=RideMetres(rideClock-run);
        liftHeight=first==0?travel:h.roof-travel;
        SetIndicator(LiftLevel(h));
        carInterior.SetPositionAndRotation(h.World(0,liftHeight,0),h.q);
        for(int i=0;i<2;i++){
            float x=i==leftRider?-.46f:.46f;
            // Line up before crossing the jamb, even from the side of the lobby.
            var mark=liftMark[i];
            var local=Vector3.Lerp(mark,XZ(x,Mathf.Min(mark.z,3.66f)),Mathf.Clamp01(leave*2));
            local=Vector3.Lerp(local,XZ(x,1.27f),Mathf.Clamp01(leave*2-1));
            local=Vector3.Lerp(local,XZ(x,4.52f),emerge);
            var point=h.World(local.x,liftHeight+.062f,local.z);
            float yaw=Mathf.LerpAngle(doorYaw[i],h.yaw+180,Smooth(0,.67f));
            yaw=Mathf.LerpAngle(yaw,h.yaw,Smooth(2.81f,.98f));
            float gait=Mathf.Sin(Mathf.PI*(leave+emerge));
            walkers[i].Pose(point,yaw,(leave*6.4f+emerge*6.2f)*(i==1?1.36f:1),Mathf.Abs(gait),s.clock);
            if((i==1)==walkKid){foot=point;walkYaw=yaw;}
            else{partner=point;companionYaw=yaw;}
        }
        // The mouse remains live during the ride. Turn with the passengers
        // over the same interval as the character turns.
        if(dt>0&&rideClock>=2.81f&&rideClock<3.81f){
            float f=Mathf.Clamp01((rideClock-2.81f)/.98f);
            lookYaw+=180*(Mathf.SmoothStep(0,1,f)-Mathf.SmoothStep(0,1,(rideClock-dt-2.81f)/.98f));
        }
        if(rideClock<arrival+3.45f)return;
        rooftop=first==0?h:null;
        if(first==1&&gardenGuide==3)gardenGuide=4;
        carInterior.gameObject.SetActive(false);ridingLift=null;
        trail.Clear();trail.Add((foot,false));cameraArm=-1;
    }
    void ResetLift(){
        if(ridingLift!=null){
            ridingLift.Doors(0,0);ridingLift.Doors(1,0);carInterior.gameObject.SetActive(false);
        }
        rooftop=ridingLift=null;
    }
    bool RoofClear(Vector3 p,bool camera){
        var v=rooftop.Local(p);float x=Mathf.Abs(v.x);
        if(camera){
            if(v.y<rooftop.roof+.12f)return false;
            if(v.z<3.23f&&x<6.63f&&v.y<rooftop.roof+3.2f)return false;
            if(v.y>rooftop.roof+1.4f)return true;
            return v.z<8.29f&&x<9.21f&&v.z>3.13f&&(x<5.42f||v.z>4.21f);
        }
        return v.z>3.29f&&v.z<8.13f&&x<8.97f&&(x<5.46f||v.z>4.43f)
            &&!(x>2.12f&&x<5.46f&&v.z<4.22f);
    }
    void LobbyLighting(){
        HomeTower h=walking?(ridingLift??rooftop??Landing(foot)):null;
        bool on=h!=null&&(ridingLift!=null||rooftop==null&&h.Local(foot).z<13.4f);
        if(!on){if(foyerLight)foyerLight.enabled=false;return;}
        if(!foyerLight){
            var source=Root("Lobby bounce",city).gameObject;
            foyerLight=source.AddComponent<Light>();foyerLight.type=LightType.Point;
            source.AddComponent<HDAdditionalLightData>();foyerLight.color=new Color(1,.86f,.68f);
            foyerLight.shadows=LightShadows.None;
        }
        float cab=ridingLift==null?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.71f,1.94f,h.Local(foot).z));
        float y=ridingLift==null?0:liftHeight;
        foyerLight.enabled=true;foyerLight.range=Mathf.Lerp(6,4,cab);
        foyerLight.intensity=Mathf.Lerp(18800,7600,cab)*(s.sky==3?.23f:1);
        foyerLight.transform.position=h.World(0,y+Mathf.Lerp(2.68f,2.16f,cab),Mathf.Lerp(6,1.2f,cab));
    }
    bool LiftHUD(){
        var h=ridingLift??rooftop??Landing(foot);
        if(h==null)return false;
        var v=h.Local(foot);
        string action;
        if(ridingLift!=null){
            string floor=displayLevel==0?"R":displayLevel+" 层";
            action=(rooftop==null?"上行":"下行")+"    "+floor+"    "+liftHeight.ToString("0.0")+" m";
        }else if(rooftop!=null){
            action=seatProgress>0?"E 起身":NearbyBench()>=0?"E 一起坐下":
                Mathf.Abs(v.x)<1.98f&&v.z<5.64f?"E 乘电梯回一楼":h.label=="F3"?"按住 V 向西北远眺    285°":"靠近电梯回一楼    K 天色";
        }else if(gardenGuide==4)action="沿箭头出门    返回 B1 车位";
        else action=v.z<5.64f&&Mathf.Abs(v.x)<1.98f?"E 乘电梯上楼":"走近电梯    前往空中花园";
        RectFill(24,106,379,38,Ink);
        TextAt(41,110,h.label+(rooftop!=null&&ridingLift==null?"  空中花园":"  本草荟")+"   /   "+action,16,Gold);
        return true;
    }
}
