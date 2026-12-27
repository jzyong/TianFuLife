using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    sealed class Hound {
        public Transform body,tail,head,disc;
        public readonly Transform[] paws=new Transform[4];
        public LocalPlayer owner;
        public Vector3 home,launch,target;
        public float fetch,pet,clock;
        public bool retrieving;
    }
    sealed class Stroller {
        public Walker actor;
        public Hound companion;
        public Vector3 at,from,to;
        public float stride,speed;
        public bool active;
    }
    readonly List<Hound> dogs=new();
    readonly List<Stroller> residents=new();
    System.Random wander=new System.Random();
    Hound MakeDog(Transform parent,Vector3 at,int i){
        var d=new Hound{home=at,body=Root("Shiba",parent)};
        var coat=i%2==0?"d18c4e":"5a4a43";
        Transform Fur(Transform t,string col,Vector3 a,Vector3 size)=>Part(t,col,a,size,0,false,PrimitiveType.Sphere);
        Fur(d.body,coat,P(0,.38f,0),P(.33f,.35f,.72f));
        Fur(d.body,ivory,P(0,.32f,.2f),P(.298f,.32f,.38f));
        d.head=Root("Head",d.body);d.head.localPosition=P(0,.596f,.286f);
        Fur(d.head,coat,Vector3.zero,P(.372f,.346f,.39f));
        Fur(d.head,ivory,P(0,-.05f,.143f),P(.29f,.184f,.216f));
        Fur(d.head,dark,P(0,-.016f,.243f),P(.086f,.054f,.048f));
        for(int side=-1;side<=1;side+=2){
            Fur(d.head,dark,P(side*.097f,.027f,.164f),Vector3.one*.042f);
            Fur(d.head,coat,P(side*.115f,.136f,-.04f),P(.103f,.21f,.109f)).localRotation=Quaternion.Euler(8,0,-side*15);
        }
        Fur(d.body,TeamColors[i%4],P(0,.47f,.243f),P(.35f,.108f,.323f));
        for(int k=0;k<4;k++){
            var limb=d.paws[k]=Root("Leg",d.body);
            limb.localPosition=P((k%2==0?-1:1)*.1f,.33f,(k<2?-1:1)*.213f);
            Fur(limb,coat,P(0,-.115f,0),P(.09f,.298f,.12f));
            Fur(limb,ivory,P(0,-.277f,.02f),P(.093f,.105f,.148f));
        }
        d.tail=Root("Tail",d.body);d.tail.localPosition=P(0,.42f,-.269f);
        Fur(d.tail,coat,P(0,.09f,-.12f),P(.125f,.32f,.128f)).localRotation=Quaternion.Euler(-35,0,0);
        Fur(d.tail,ivory,P(0,.23f,-.136f),P(.128f,.119f,.23f));
        d.body.position=at;LayerTree(d.body,CityActorLayer);
        return d;
    }
    void CreateDogs(){
        dogs.Clear();
        for(int i=0;i<2;i++){
            var d=MakeDog(session,Pad(i==0?-1.85f:1.8f,matY,-2.3f),i);
            d.disc=Part(session,"ff7734",d.home,P(.34f,.025f,.34f),0,false,PrimitiveType.Cylinder);
            d.disc.gameObject.SetActive(false);dogs.Add(d);
        }
    }
    Hound DogNear(LocalPlayer p){
        Hound near=null;float distance=2.3f;
        foreach(var d in dogs){
            if(d.owner==p)return d;
            float value=(p.pos-d.body.position).magnitude;
            if(value<distance){distance=value;near=d;}
        }
        return near;
    }
    void ReleaseDog(LocalPlayer p){
        foreach(var d in dogs)if(d.owner==p){
            d.home=d.body.position;d.owner=null;d.fetch=0;d.retrieving=false;d.disc.gameObject.SetActive(false);
        }
    }
    bool PetDog(LocalPlayer p){
        var d=DogNear(p);
        if(d==null||(d.body.position-p.pos).sqrMagnitude>5)return false;
        d.pet=1.8f;p.Note("轻轻抚摸    ·    小狗摇了摇尾巴");return true;
    }
    void DogAction(LocalPlayer p,bool throwDisc){
        if(p.driving||p.ride>=0)return;
        var d=DogNear(p);
        if(d==null){p.Note("请靠近乐园里的小狗");return;}
        if(d.owner!=null&&d.owner!=p){p.Note("小狗正在跟随队友");return;}
        if(!throwDisc&&d.owner==p){ReleaseDog(p);p.Note("小狗留在这里");return;}
        d.owner=p;
        if(!throwDisc){p.Note("小狗开始跟随你");return;}
        d.launch=p.pos+Vector3.up;d.target=p.pos;
        for(int i=1;i<=24;i++){
            var point=p.pos+Q(p.orbit)*Vector3.forward*(i*.35f);
            if(!AnimalClear(point))break;
            point.y=WalkingHeight(point,false)+.052f;d.target=point;
        }
        if((p.pos-d.target).sqrMagnitude<1){p.Note("请朝空旷处投掷");return;}
        d.fetch=.001f;d.retrieving=false;d.disc.gameObject.SetActive(true);
    }
    bool AnimalClear(Vector3 point){
        var h=Foot(point);
        return !lowFurniture.Hits(h)&&!roadSurface.Hits(h)&&!StreetHit(h,onFoot:true);
    }
    void DogMove(Hound d,Vector3 goal,float speed,float dt){
        var dir=Flat(goal-d.body.position);
        float run=Mathf.Clamp01(dir.magnitude*4);
        if(dir.sqrMagnitude>.003f){
            d.body.rotation=Quaternion.RotateTowards(d.body.rotation,Q(Yaw(dir)),dt*340);
            var step=Vector3.ClampMagnitude(dir,dt*speed);
            for(int i=0;i<5;i++){
                var next=d.body.position+Q(i==0?0:i==1?45:i==2?-45:i==3?83:-83)*step;
                if(!AnimalClear(next))continue;
                next.y=WalkingHeight(next,false);d.body.position=next;break;
            }
        }
        d.clock+=dt*(run*5+3);
        for(int k=0;k<4;k++)d.paws[k].localRotation=Quaternion.Euler(Mathf.Sin(d.clock*2)*27*run*(k==0||k==3?1:-1),0,0);
        d.tail.localRotation=Q(Mathf.Sin(d.clock*3)*(d.pet>0?72:31));
        d.head.localRotation=Quaternion.Euler(d.pet>0?-23:Mathf.Sin(d.clock*2)*5,0,d.pet>0?18:0);
        d.pet-=dt;
    }
    void DogsTick(float dt){
        foreach(var d in dogs){
            var goal=d.home+XZ(Mathf.Sin(s.clock*.52f),Mathf.Cos(s.clock*.47f))*.6f;
            if(d.owner!=null)goal=d.owner.pos+Q(d.owner.yaw)*P(.73f,0,-.66f);
            if(d.fetch>0){
                d.fetch+=dt;
                if(!d.retrieving){
                    float f=Mathf.Min(1,d.fetch/.94f);goal=d.target;
                    d.disc.position=Vector3.Lerp(d.launch,d.target,f)+Vector3.up*(4.8f*f*(1-f));
                    if(f>=1&&(d.body.position-goal).sqrMagnitude<.31f)d.retrieving=true;
                }else d.disc.position=d.body.TransformPoint(P(0,.478f,.51f));
                if(d.fetch>9||d.retrieving&&(d.body.position-goal).sqrMagnitude<.36f){
                    d.fetch=0;d.disc.gameObject.SetActive(false);
                    if(d.retrieving)d.owner.Note("小狗叼回了飞盘");
                }
            }
            DogMove(d,goal,d.fetch>0?5:3.1f,dt);
        }
    }
    bool CrowdHit(Hull h){
        foreach(var a in residents)if(a.active&&h.Hits(Foot(a.at)))return true;
        if(InLocal)foreach(var d in dogs)if(h.Hits(Foot(d.body.position)))return true;
        return false;
    }
    bool TryWalkway(Stroller a,Vector3 origin){
        bool garden=(origin-playOrigin).sqrMagnitude<95*95;
        for(int attempt=0;attempt<14;attempt++){
            if(garden&&attempt<3){
                float offset=(float)wander.NextDouble()*2.35f-1.17f;
                a.from=XZ(-25+offset,37);a.to=XZ(-22+offset,51);
            }else{
                var index=Index(origin);
                if(!tiles.TryGetValue(index,out var t)||t.roads.Count==0)return false;
                var road=t.roads[wander.Next(t.roads.Count)];
                if((road.b-road.a).sqrMagnitude<17*17)continue;
                var side=Right(road.Dir)*(road.Shift+(road.w*.5f+1.25f)*(wander.Next(2)*2-1));
                a.from=Vector3.Lerp(road.a,road.b,.14f)+side;
                a.to=Vector3.MoveTowards(a.from,Vector3.Lerp(road.a,road.b,.86f)+side,46);
                if((a.from-origin).sqrMagnitude>220*220)continue;
            }
            a.at=Vector3.Lerp(a.from,a.to,(float)wander.NextDouble());
            if(Flat(a.at-origin).sqrMagnitude<36||!AnimalClear(a.at)||!AnimalClear(a.from)||!AnimalClear(a.to)||CrowdHit(Foot(a.at)))continue;
            a.speed=.86f+(float)wander.NextDouble()*.62f;
            return true;
        }
        return false;
    }
    float nextResident;
    void StreetLife(float dt){
        if(!city||tripTesting||inspecting||enduranceActive)return;
        int desired=park||train?0:InLocal?Mathf.Min(8,centres.Count*2+2):garage&&!walking?0:4;
        if(desired>residents.Count&&Time.unscaledTime>=nextResident){
            int index=residents.Count;
            var a=new Stroller{actor=new Walker(this,index%3==2)};
            a.actor.root.SetParent(city);
            a.actor.SplitLod(SplitBudget);
            TintJacket(a.actor,new[]{"e2986a","87986a","eac851","9a82b0","467ba2","935849","8aa6a1","7b5954"}[index]);
            a.actor.root.gameObject.SetActive(false);
            LayerTree(a.actor.root,CityActorLayer);
            foreach(var l in a.actor.root.GetComponentsInChildren<Light>(true))l.enabled=false;
            if(index%3==0){
                a.companion=MakeDog(city,Vector3.zero,index);
                a.companion.body.gameObject.SetActive(false);
            }
            residents.Add(a);nextResident=Time.unscaledTime+.4f;
        }
        for(int i=0;i<residents.Count;i++){
            var a=residents[i];var p=InLocal?players[i%players.Count]:null;
            var origin=p==null?MapEye:p.At;
            if(a.active&&(i>=desired||(origin-a.at).sqrMagnitude>260*260||p!=null&&p.Racing)){
                a.active=false;a.actor.root.gameObject.SetActive(false);
                if(a.companion!=null)a.companion.body.gameObject.SetActive(false);
            }
            if(i>=desired||p!=null&&p.Racing)continue;
            if(!a.active){
                if(Time.frameCount%12!=i%12||!TryWalkway(a,origin))continue;
                a.active=true;a.actor.root.gameObject.SetActive(true);
                if(a.companion!=null){a.companion.body.position=a.at;a.companion.body.gameObject.SetActive(true);}
            }
            var next=Vector3.MoveTowards(Flat(a.at),a.to,dt*a.speed);
            if(InLocal){
                foreach(var player in players)if(!player.Racing&&(Foot(next).Hits(Sedan(player.car.p,player.car.yaw))||
                    !player.driving&&Foot(next).Hits(Foot(player.pos)))){next=a.at;break;}
            }else if(!garage&&Foot(next).Hits(CarAt(s.p,s.yaw)))next=a.at;
            if(!AnimalClear(next)||(next-a.to).sqrMagnitude<.01f)(a.from,a.to)=(a.to,a.from);
            else a.at=next;
            a.at.y=WalkingHeight(a.at,false);a.stride+=dt*a.speed/.59f;
            a.actor.Pose(a.at,Yaw(a.to-a.from),a.stride,.82f,s.clock);
            if(a.companion!=null)DogMove(a.companion,a.at+Right(a.to-a.from)*.6f,2.4f,dt);
        }
    }
}
