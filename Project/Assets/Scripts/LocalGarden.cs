using UnityEngine;

public partial class Chengdu {
    static readonly string[] Rides={"熊猫滑梯","秋千","跷跷板","旋转木马"};
    static readonly Vector3[] Entries={Pad(-3,0,0),Pad(3.9f,0,2.8f),Pad(-3.9f,0,2.9f),Pad(4.8f,0,-3.4f)};
    Transform swingArm,seeBeam,roundabout;
    float carouselAngle;
    readonly int[] capacity={1,1,2,4};
    void InitGarden(){
        var root=Root("彩虹游园",session);
        Transform Branch(string name,int index){
            var t=Root(name,root);t.position=Entries[index]+Vector3.up*matY;return t;
        }
        var swing=Branch(Rides[1],1);
        for(int side=-1;side<=1;side+=2){
            for(int z=-1;z<=1;z+=2)
                Part(swing,teal,P(side*1.09f,1.26f,z*.52f),P(.105f,2.76f,.105f)).localRotation=Quaternion.Euler(-z*22,0,0);
        }
        Part(swing,saffron,P(0,2.53f,0),P(2.44f,.14f,.16f));
        swingArm=Root("suspension",swing);swingArm.localPosition=Vector3.up*2.48f;
        foreach(int side in new[]{-1,1})Part(swingArm,ivory,P(side*.38f,-1,0),P(.038f,2,.038f));
        Part(swingArm,"e47254",P(0,-2,0),P(.85f,.103f,.42f));
        var see=Branch(Rides[2],2);
        Part(see,teal,P(0,.27f,0),P(.37f,.58f,.52f));
        seeBeam=Part(see,saffron,P(0,.55f,0),P(3.4f,.125f,.29f));
        foreach(int side in new[]{-1,1}){
            Part(seeBeam,teal,P(side*.4f,.74f,0),P(.16f,.64f,1.46f));
            Part(seeBeam,ivory,P(side*.29f,1.8f,0),P(.02f,3.4f,.25f));
            Part(seeBeam,teal,P(side*.29f,3.3f,0),P(.02f,.55f,1.85f));
        }
        var baseT=Branch(Rides[3],3);
        roundabout=Root("Carousel",baseT);
        Transform Disc(string col,float y,float radius,float height)=>Part(roundabout,col,Vector3.up*y,P(radius*2,height*.5f,radius*2),0,false,PrimitiveType.Cylinder);
        Disc(teal,.11f,1.82f,.19f);Disc(ivory,.2f,1.77f,.052f);
        Disc("e17449",1.5f,.14f,2.9f);Disc(saffron,2.94f,1.98f,.17f);
        Disc("da664a",3.09f,1.64f,.18f);Disc(ivory,3.24f,1.16f,.18f);Disc(teal,3.4f,.55f,.19f);
        for(int i=0;i<4;i++){
            var horse=Root("Pony",roundabout);horse.localPosition=Q(i*90)*XZ(0,1.18f);
            horse.localRotation=Q(i*90+90);
            Part(horse,saffron,P(0,1.54f,.34f),P(.052f,2.79f,.052f));
            Part(horse,ivory,P(0,.64f,0),P(.38f,.44f,1.06f),0,false,PrimitiveType.Sphere);
            Part(horse,TeamColors[i],P(0,.82f,0),P(.39f,.146f,.41f));
            Part(horse,ivory,P(0,.96f,.39f),P(.28f,.64f,.27f),0,false,PrimitiveType.Sphere);
            Part(horse,ivory,P(0,1.22f,.53f),P(.28f,.27f,.47f),0,false,PrimitiveType.Sphere);
            for(int j=-1;j<=1;j+=2){
                Part(horse,dark,P(j*.126f,1.26f,.54f),Vector3.one*.06f,0,false,PrimitiveType.Sphere);
                Part(horse,cedar,P(j*.076f,1.37f,.38f),P(.06f,.16f,.08f));
                for(int z=-1;z<=1;z+=2)Part(horse,ivory,P(j*.1f,.42f,z*.31f),P(.08f,.42f,.08f));
            }
        }
        LayerTree(root,CityActorLayer);carouselAngle=0;
        CreateDogs();
    }
    int NearbyRide(LocalPlayer p){
        float best=2.45f;int index=-1;
        for(int i=0;i<4;i++){
            float d=Flat(Entries[i]-p.pos).magnitude;
            if(d<best){best=d;index=i;}
        }
        return index;
    }
    string GardenHint(LocalPlayer p){
        int i=NearbyRide(p);
        if(i>=0)return "互动   /   "+Rides[i];
        if(DogNear(p)!=null)return "互动抚摸   ·   遛狗或扔飞盘";
        return (p.car.p-p.pos).sqrMagnitude<25?"互动   /   上车":"";
    }
    bool GardenUse(LocalPlayer p){
        if(p.ride>=0){LeaveRide(p);return true;}
        int i=NearbyRide(p);
        if(i<0)return PetDog(p);
        for(int j=0;j<capacity[i];j++){
            bool used=false;
            foreach(var other in players)if(other.ride==i&&other.chair==j)used=true;
            if(used)continue;
            ReleaseDog(p);p.beforeRide=p.pos;p.ride=i;p.rideTime=0;p.chair=j;
            p.Note(Rides[i]+"    ·    再次互动离开");return true;
        }
        p.Note("设施使用中，请稍候");return true;
    }
    void LeaveRide(LocalPlayer p){
        var exit=p.ride==0?Pad(4,0,.35f):p.beforeRide;
        p.ride=-1;
        if(!FindSpot(p,exit,false,out p.pos))p.pos=p.beforeRide;
        p.yaw=p.orbit;
    }
    void RidePose(LocalPlayer p,float dt){
        float t=p.rideTime+=dt;
        var actor=p.actor;
        float hip=p.seat.kid?.496f:.52f;
        Vector3 seat;
        switch(p.ride){
            case 0:
                if(t<2.8f){
                    float u=t/2.8f;p.pos=Pad(Mathf.Lerp(-2.9f,bedStart,u),Mathf.Lerp(matY,deckTop,u),0);
                    actor.Pose(p.pos,90,t*2,.92f,s.clock);return;
                }
                float x=Mathf.Lerp(bedStart,bedEnd,Mathf.Pow(Mathf.Clamp01((t-3.3f)/1.58f),1.65f));
                p.pos=Pad(x,BedLevel(x)-hip+.1f,0);actor.Sit(p.pos,90,Mathf.Clamp01((t-2.8f)*2),s.clock);
                if(t>5.1f)LeaveRide(p);return;
            case 1:
                seat=swingArm.TransformPoint(P(0,-1.94f,.12f));p.yaw=0;break;
            case 2:
                int sign=p.chair==0?-1:1;
                seat=seeBeam.TransformPoint(P(.4f*sign,1.06f,0));p.yaw=-90*sign;break;
            default:
                seat=roundabout.TransformPoint(Q(90*p.chair)*P(0,.9f,1.18f));p.yaw=carouselAngle+90*p.chair+90;break;
        }
        p.pos=seat-Vector3.up*hip+Q(p.yaw)*Vector3.forward*(p.seat.kid?.69f:.76f);
        actor.Sit(p.pos,p.yaw,1,s.clock);
    }
    void GardenTick(float dt){
        int active=0;
        foreach(var p in players)if(p.ride>=0)active|=1<<p.ride;
        swingArm.localRotation=Quaternion.RotateTowards(swingArm.localRotation,
            Quaternion.Euler((active&2)!=0?Mathf.Sin(s.clock*2.2f)*31:0,0,0),dt*75);
        seeBeam.localRotation=Quaternion.RotateTowards(seeBeam.localRotation,
            Quaternion.Euler(0,0,(active&4)!=0?Mathf.Sin(s.clock*2.45f)*14:0),dt*42);
        if((active&8)!=0)carouselAngle=Mathf.Repeat(carouselAngle+32*dt,360);
        roundabout.localRotation=Q(carouselAngle);
        DogsTick(dt);
    }
}
