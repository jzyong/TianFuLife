using System.Collections.Generic;
using System.Linq;
using UnityEngine;
public partial class Chengdu {
    class Agent {
        public Transform t;
        public int kind;
        public GameObject[] fleet;
        public Vector3 cachedPosition,cachedForward,kick;
        public Vector3 prev,next;
        public float speed,actual,waiting,retreat,prioritySince,conflictWait;
        public bool yielding;
        public Damage damage=new Damage();
        public Hull hull;
    }
    class Activity {
        public Transform patch,incident,box;
        public Transform[,] soil=new Transform[13,13];
        public List<Agent> agents=new List<Agent>();
        public int calls,phase;
        public float progress;
        public Vector3 origin;
    }
    readonly Activity[] jobs=new Activity[3];
    Activity job=>jobs[mode];
    Transform joint,tool,blue,red,stream;
    void SetupExtras(){ReadTracks();}
    void Playground(Transform parent,bool race=false){
        var b=new Batch();
        b.Box("76a975",XZ(10000,0)-P(0,.5f,0),P(900,1,900));
        for(int i=0;i<2;i++){
            b.Box("485764",XZ(10000+65*i,0),P(11,.04f,141));
            b.Box("485764",XZ(10032.5f,i*130-65),P(76,.04f,11));
            for(int j=-60;j<65;j+=8)b.Box("ffea8a",P(10000+65*i,.04f,j),P(.22f,.015f,4));
        }
        for(int k=0;k<63;k++){
            Vector3 p=XZ(10000+Mathf.Sin(k*.1f)*121,Mathf.Cos(k*.1f)*121);
            Tree(b,p,1.6f);if(!race)Solid(p,11,1,k*5.73f);
            b.Box(k%2==0?"ed7e49":"f7cc66",p+P(0,.6f,0),P(11,1.2f,1),k*5.73f);
        }
        for(int j=-1;j<=1;j+=2){
            if(!race)Solid(XZ(10000+j*5,22),1,1);
            for(int k=0;k<8;k++)b.Box(k%2==0?"f9d47a":"26abc4",P(10000+j*5,k+.5f,22),P(1,1,1));
        }
        b.Box("e46751",P(10000,8,22),P(11,1,1));
        for(int k=0;k<15;k++)b.Box(k%2==0?"e56936":"eed646",P(10002+Mathf.Sin(k)*2,.35f,27+k*2),P(.46f,.7f,.46f));
        if(playTrees.Count==0)playTrees.AddRange(b.trees);b.Bake(this,"Playground",parent);
    }
    void Activities(){
        if(job!=null)return;
        jobs[mode]=new Activity();
        if(park)Playground(s.root);
        job.origin=park?XZ(9970,2):XZ(-8,-29);
        job.patch=Root("Work site",s.root);job.patch.position=job.origin;
        for(int x=0;x<13;x++)for(int z=0;z<13;z++){
            float r=Vector2.Distance(new Vector2(x,z),new Vector2(6,6));
            float h=.06f+Mathf.Max(0,1-r/5)*1.28f;
            job.soil[x,z]=Part(job.patch,(x+z)%3==0?"b68a56":"a97848",P(x-6,h/2,z-6),P(.999f,h,.999f));
        }
        for(int k=0;k<14;k++)Part(job.patch,k%2==0?"edaa39":"252e34",P(k-6.5f,.42f,7),P(1,.84f,.4f));
        job.box=Part(job.patch,"cd975a",P(0,1.8f,0),P(1.3f,.92f,1.27f));
        job.incident=Root("Incident",s.root);
        for(int k=0;k<10;k++){
            var t=Part(job.incident,k%2==0?"ff7923!":"ffd641!",P(Mathf.Cos(k*3.7f)*.84f,1,Mathf.Sin(k*3.7f)*.84f),P(.78f,2.1f+k*.11f,.8f),0,false,PrimitiveType.Sphere);
            t.localRotation=Quaternion.Euler(k*2-10,0,0);
        }
        job.incident.gameObject.SetActive(false);
        if(park)return;
        for(int k=0;k<25;k++){
            var a=new Agent{t=Root("Traffic",s.root),speed=6+k%7};
            string paint=new[]{"bdbeba","3e4a53","93635c","376986","78858b"}[k%5];
            if(k<22)Saloon(a.t,Vector3.zero,0,paint);else MakeFleet(a);
            LayerTree(a.t,CityActorLayer);job.agents.Add(a);a.t.position=a.cachedPosition=P(0,-90,0);
        }
    }
    readonly Dictionary<(Vector3,Vector3),Vector3> trafficLane=new Dictionary<(Vector3,Vector3),Vector3>();
    Vector3 TrafficOffset(Vector3 a,Vector3 b)=>trafficLane.GetValueOrDefault((a,b));
    // Reserve the swept lane through bends rather than testing a single point
    // three metres ahead. A vehicle already crossing must be free to clear it.
    float YieldDistance(Vector3 origin,Vector3 heading,float speed,int kind=0){
        // Measure to the front bumper. A bus stopped at the same centre
        // as a saloon would still project 2.5 metres into crossing traffic.
        float front=HalfLength(kind)+.86f;
        if(!s.pilot||s.parked||garage||s.route.Count==0||
            (origin-s.p).sqrMagnitude>34*34||Arriving(origin))return float.PositiveInfinity;
        float check=Mathf.Min(21,5+speed*speed/8);
        var start=Flat(s.p);
        float distance=0;
        for(int i=0;i<Mathf.Min(s.route.Count,12)&&distance<28;i++){
            var line=s.route[i]-start;float length=line.magnitude;
            if(length<.01f){start=s.route[i];continue;}
            var f=line/length;var right=Right(f);
            float crossing=Vector3.Dot(heading,right);
            if(Mathf.Abs(crossing)>.39f){
                float along=Vector3.Dot(start-origin,right)/crossing;
                if(along>0&&along<check+front+2.9f){
                    float at=Vector3.Dot(origin+heading*along-start,f);
                    if(at>=-2.5f&&at<=length+2.5f&&distance+at<28){
                        // When the player waits at the signal, release cross traffic.
                        if(distance+at>6&&s.speed<.2f&&s.held==0)return float.PositiveInfinity;
                        return Mathf.Max(0,along-front-1.55f/Mathf.Abs(crossing));
                    }
                }
            }
            distance+=length;start=s.route[i];
        }
        return float.PositiveInfinity;
    }
    // Resolve only crossing trajectories. The car already in the box exits first.
    // The arrival timestamp and stable pool index give both drivers the same winner.
    float JunctionGap(Agent car,Vector3 f){
        var p=car.cachedPosition;
        float front=HalfLength(car.kind)+1.4f;
        float clearance=float.PositiveInfinity;
        bool atJunction=false;
        foreach(var other in job.agents){
            if(other==car||other.cachedPosition.y<0||other.retreat>0)continue;
            var delta=other.cachedPosition-p;
            if(delta.sqrMagnitude>46*46)continue;
            var v=other.cachedForward;
            float cross=Vector3.Dot(v,Right(f));
            if(Mathf.Abs(cross)<.43f)continue;
            float b=-Vector3.Dot(delta,Right(f))/cross;
            float a=Vector3.Dot(delta+v*b,f);
            float otherFront=HalfLength(other.kind)+1.4f;
            if(a< -front||a>front+21||b< -otherFront||b>otherFront+21)continue;
            if(a>(car.next+TrafficOffset(car.prev,car.next)-p).magnitude+5)continue;
            atJunction=true;
            if(car.prioritySince==0)car.prioritySince=s.clock+.001f;
            bool inside=a<front-.2f,occupied=b<otherFront-.2f;
            bool wait=occupied!=inside?occupied:
                inside?b<a:other.prioritySince!=0&&other.prioritySince<car.prioritySince;
            if(inside==occupied&&(inside?Mathf.Abs(a-b)<.01f:car.prioritySince==other.prioritySince))
                wait=job.agents.IndexOf(other)<job.agents.IndexOf(car);
            if(!occupied&&ApproachSpeed(other.cachedPosition,v,14)<1)wait=false;
            if(!inside){
                // Do not enter if a stopped queue leaves no space after the crossing.
                foreach(var lead in job.agents){
                    if(lead==car||lead==other||lead.cachedPosition.y<0||lead.actual>1)continue;
                    var d=lead.cachedPosition-p;float exit=Vector3.Dot(d,f)-a;
                    if(exit>0&&exit<front*2+HalfLength(lead.kind)&&Mathf.Abs(Vector3.Dot(d,Right(f)))<2){
                        wait=true;break;
                    }
                }
            }
            if(wait)clearance=Mathf.Min(clearance,Mathf.Max(0,a-front-1.1f));
        }
        if(!atJunction)car.prioritySince=0;
        return clearance;
    }
    // Observe both walkers once per tick. Reserve both lanes on approach,
    // then release cars when the last walker reaches the opposite kerb.
    // Retain the exit side until they step away or turn back into the road.
    struct CrossingWatch {
        public bool reserved;
        bool crossing;
        int exitSide;
        public void Tick(Vector3 centre,Vector3 f,Vector3 a,Vector3 b,bool belowA,bool belowB,float halfWidth=4.5f){
            float margin=halfWidth+.24f;
            var side=Right(f);
            float Offset(Vector3 p,bool below){
                var v=p-centre;
                return below||Mathf.Abs(Vector3.Dot(f,v))>1.92f?
                    float.PositiveInfinity:Vector3.Dot(v,side);
            }
            float x=Offset(a,belowA),y=Offset(b,belowB);
            float nearest=Mathf.Min(Mathf.Abs(x),Mathf.Abs(y));
            if(nearest>margin){this=default;return;}
            if(nearest<=halfWidth){
                crossing=true;exitSide=0;reserved=true;return;
            }
            float last=Mathf.Abs(x)<Mathf.Abs(y)?x:y;
            if(crossing){
                exitSide=last>0?1:-1;
                crossing=false;
            }
            reserved=exitSide==0||last*exitSide<0||Mathf.Abs(x)<=margin&&Mathf.Abs(y)<=margin&&x*y<0;
        }
    }
    CrossingWatch schoolWatch,laneWatch;
    // The three zebra crossings share their positions and widths with the
    // painted junction. Test the vehicle's path against the finite stripe,
    // including approaches split into short links beside the central island.
    static readonly (Vector3 centre,Vector3 axis,float span,float stop)[] financeZebras={
        (XZ(-3320.45f,10020.83f),Vector3.right,21.45f,8.43f),
        (XZ(-3308.64f,10039.83f),Vector3.back,17.33f,5.53f),
        (XZ(-3307.14f,10006.07f),Vector3.forward,17.33f,5.53f),
        (XZ(-3483,10003.22f),Vector3.forward,18.1f,6.05f)
    };
    readonly CrossingWatch[] financeWatch=new CrossingWatch[financeZebras.Length];
    float FinanceGap(Vector3 origin,Vector3 f,float front){
        float result=float.PositiveInfinity;
        for(int j=0;j<financeWatch.Length;j++){
            if(!financeWatch[j].reserved)continue;
            var (centre,axis,span,_)=financeZebras[j];
            float dot=Vector3.Dot(f,axis);
            if(Mathf.Abs(dot)<.65f)continue;
            float centreDist=Vector3.Dot(centre-origin,axis)/dot;
            float gap=centreDist-front;
            if(gap<2.35f||gap>48)continue;
            float side=Vector3.Dot(origin+f*centreDist-centre,Right(axis));
            if(Mathf.Abs(side)>span*.5f+.75f)continue;
            result=Mathf.Min(result,gap<=3.042f?0:gap-3.04f);
        }
        return result;
    }
    float PedestrianGap(Agent a,Vector3 origin,Vector3 f){
        if(!walking)return float.PositiveInfinity;
        Vector3 centre;
        if(schoolWatch.reserved&&(a.prev==schoolRoad.a&&a.next==schoolRoad.b||
                                  a.prev==schoolRoad.b&&a.next==schoolRoad.a))centre=SchoolCrossing;
        else if(laneWatch.reserved&&(a.prev==LexueNode&&a.next==LexueNode-LexueAxis||
                a.next==LexueNode&&a.prev==LexueNode-LexueAxis))centre=LexueNode-LexueForward*11.05f;
        else return origin.z>9930?FinanceGap(origin,f,HalfLength(a.kind)):float.PositiveInfinity;
        float distance=Vector3.Dot(centre-origin,f)-HalfLength(a.kind);
        // Let vehicles that already passed the stop line clear the crossing.
        return distance<2.35f||distance>48?float.PositiveInfinity:Mathf.Max(0,distance-3.04f);
    }

    // A non-overlapping hull alone is not enough space to join a queue
    // at cruising speed. Reserve a headway in front and behind before spawn.
    bool SafeTrafficEntry(Agent car,Vector3 start,Vector3 heading){
        var lateral=Right(heading);
        int nearby=0;
        foreach(var other in job.agents){
            if(other==car||other.cachedPosition.y<0)continue;
            var delta=other.cachedPosition-start;
            // Count moving vehicles as well: several incoming platoons
            // can otherwise all be spawned before the first reaches red.
            if(delta.sqrMagnitude<95*95&&++nearby>=4)return false;
            if(Mathf.Abs(Vector3.Dot(delta,lateral))>2.4f)continue;
            float along=Vector3.Dot(delta,heading);
            float speed=along>=0?car.speed:Mathf.Max(0,other.actual);
            if(Mathf.Abs(along)<HalfLength(car.kind)+HalfLength(other.kind)+3+1.45f*speed)return false;
        }
        return true;
    }
    void Traffic(float dt){
        if(!InLocal&&(park||train||garage&&s.p.x> -40&&!walking))return;
        int n=0;
        if(walking){
            schoolWatch.Tick(SchoolCrossing,schoolRoad.Dir,foot,partner,footBelow,partnerBelow);
            laneWatch.Tick(LexueNode-LexueForward*11.05f,LexueForward,foot,partner,footBelow,partnerBelow);
            for(int i=0;i<financeWatch.Length;i++){
                var (p,axis,width,_)=financeZebras[i];
                financeWatch[i].Tick(p,axis,foot,partner,footBelow,partnerBelow,width*.5f+.55f);
            }
        }else schoolWatch=laneWatch=default;
        var observer=walking?foot:s.p;
        int observerSlot=0;
        foreach(var a in job.agents){
            if(InLocal)observer=players[observerSlot++%players.Count].At;
            if((a.cachedPosition-observer).sqrMagnitude>370*370||a.cachedPosition.y<0){
                if(n>=2)continue;
                var id=Index(observer)+new Vector2Int(Random.Range(-1,2),Random.Range(-1,2));
                if(!tiles.TryGetValue(id,out var tile)||tile.roads.Count==0)continue;
                var r=tile.roads[Random.Range(0,tile.roads.Count)];
                float d=Vector3.Distance(observer,r.a);if(d<40||d>350)continue;

                var heading=(r.b-r.a).normalized;
                if(a.fleet!=null){
                    if(r.pitch<2.96f||(r.b-r.a).sqrMagnitude<400)continue;
                    SetFleet(a,Random.Range(1,6));
                }
                // A graph node may be the middle of a junction. Insert past
                // the conflict area with the rear bumper clear of the box.
                float entry=r.cutIn>0?r.cutIn+HalfLength(a.kind)+1.32f:0;
                if(entry>0&&(r.b-r.a).magnitude-entry-r.cutOut<HalfLength(a.kind)+1.32f)continue;
                var start=r.a+TrafficOffset(r.a,r.b)+heading*entry;
                if(Arriving(start)||StreetHit(TrafficHull(a,start,Yaw(heading)),a)||!SafeTrafficEntry(a,start,heading))continue;
                n++;a.prioritySince=a.conflictWait=0;a.yielding=false;ResetTrafficDamage(a);a.prev=r.a;a.next=r.b;
                a.t.SetPositionAndRotation(start,Q(Yaw(heading)));
                a.kick=Vector3.zero;a.actual=a.speed;a.waiting=a.retreat=0;a.cachedPosition=start;a.cachedForward=heading;a.hull=TrafficHull(a,start,Yaw(heading));
            }
            Vector3 f=(a.next-a.prev).normalized;
            var across=Right(f);var origin=a.cachedPosition;
            if(CrashTraffic(a,dt))continue;
            if(a.kick.sqrMagnitude>.0001f){
                // Sweep transferred momentum against third parties.
                int steps=Mathf.Max(1,Mathf.CeilToInt(a.kick.magnitude*dt/.12f));
                for(int i=0;i<steps;i++){
                    var displaced=origin+a.kick*(dt/steps);
                    var shape=TrafficHull(a,displaced,Yaw(a.cachedForward));
                    if(StreetHit(shape,a)){ChainHit(a,shape);a.kick=Vector3.zero;break;}
                    origin=displaced;a.t.position=a.cachedPosition=origin;a.hull=shape;
                }
                a.kick=Vector3.MoveTowards(a.kick,Vector3.zero,dt*8);
            }
            if(s.pilot&&!garage&&s.held>.6f&&(s.p-origin).sqrMagnitude<112&&
                a.hull.Hits(new Hull(s.p,s.yaw,1.45f,s.car==0?2.87f:3.52f))){
                // Clear a blocked junction by backing the NPC out, testing the reverse path too.
                var away=Flat(origin-s.p).normalized;
                var reverse=origin+away*dt*2.3f;
                var nextHull=TrafficHull(a,reverse,Yaw(a.cachedForward));
                a.actual=0;a.retreat=1.25f;
                if(!StreetHit(nextHull,a)){
                    a.t.position=a.cachedPosition=reverse;a.hull=nextHull;
                }
                continue;
            }
            if(a.retreat>0){
                // Keep the cleared shoulder while the lead vehicle is still
                // beside us. Otherwise it repeatedly merges back into its flank.
                var rel=Flat(origin-s.p);
                bool beside=s.pilot&&!s.parked&&!garage&&rel.sqrMagnitude<58&&
                          Vector3.Dot(rel,Q(s.yaw)*Vector3.forward)>-3.5f;
                // A car trapped by traffic on its shoulder may still occupy
                // our lane. Let it drive forward again instead of freezing
                // both vehicles with the last quarter-second held forever.
                bool clear=beside&&Mathf.Abs(Vector3.Dot(rel,Q(s.yaw)*Vector3.right))>2.4f;
                if(!clear||a.retreat>.25f)a.retreat-=dt;
                // Finish clearing the lane even when the lead car has begun moving again.
                if(!garage&&s.pilot&&a.retreat>.25f&&(s.p-origin).sqrMagnitude<81){
                    Vector3 dir=Q(s.yaw)*Vector3.right;
                    var slide=origin+dir*Mathf.Sign(Vector3.Dot(dir,origin-s.p))*dt*1.65f;
                    var vacate=TrafficHull(a,slide,Yaw(a.cachedForward));
                    if(StreetHit(vacate,a)){
                        // When blocked from the side, back off at walking speed
                        // and check the whole footprint before trying again.
                        slide=origin-a.cachedForward*(dt*1.2f);
                        vacate=TrafficHull(a,slide,Yaw(a.cachedForward));
                        if(Vector3.Dot(slide-s.p,Q(s.yaw)*Vector3.forward)<5.1f||StreetHit(vacate,a))continue;
                    }
                    a.t.position=a.cachedPosition=slide;a.hull=vacate;
                }
                continue;
            }
            Vector3 goal=a.next+TrafficOffset(a.prev,a.next);
            float target=ApproachSpeed(origin+f*(HalfLength(a.kind)-2.24f),f,a.speed*(1-a.damage.loss*.85f),a.actual);
            float reservation=YieldDistance(origin,f,a.actual,a.kind);
            float junction=JunctionGap(a,f);
            a.conflictWait=target>1&&a.actual<1.2f&&Mathf.Min(reservation,junction)<.5f?a.conflictWait+dt:0;
            // Break a cycle of stationary reservations at walking speed. Keep
            // signal, pedestrian, following, player and swept hull tests active.
            if(a.conflictWait>4&&reservation>1&&junction<.5f){
                bool first=true;
                foreach(var rival in job.agents){
                    if(rival==a||rival.cachedPosition.y<0||(origin-rival.cachedPosition).sqrMagnitude>16*16)continue;
                    if(rival.actual>.25f&&Vector3.Dot(rival.cachedForward,f)<.78f||
                       rival.conflictWait>=4&&job.agents.IndexOf(rival)<job.agents.IndexOf(a)){first=false;break;}
                }
                if(first){junction=1.2f;target=Mathf.Min(target,1.1f);}
            }
            float crossing=PedestrianGap(a,origin,f);
            float available=Mathf.Min(crossing,Mathf.Min(reservation,junction));
            a.yielding=target<a.speed-.1f||available<float.PositiveInfinity;
            if(available<float.PositiveInfinity)target=Mathf.Min(target,Mathf.Sqrt(7.6f*available));
            void Follow(Vector3 other,float length=2.24f){
                var delta=Flat(other-origin);
                float along=Vector3.Dot(delta,f);
                if(along<=0||along>38||Mathf.Abs(Vector3.Dot(delta,across))>1.93f)return;
                // Time headway belongs to this leader, not to a nearer stop line.
                float headway=Mathf.Max(0,along-1.32f-HalfLength(a.kind)-length);
                available=Mathf.Min(available,headway);
                target=Mathf.Min(target,headway/1.18f);
            }
            foreach(var person in residents)if(person.active)Follow(person.at,.34f);
            if(InLocal){
                foreach(var lp in players)if(!lp.Racing){
                    if(!lp.car.basement)Follow(lp.car.p);
                    if(!lp.driving)Follow(lp.pos);
                }
            }else if(!garage&&!train)Follow(s.p);
            // Reserve a pedestrian buffer instead of half a saloon beyond the stripe.
            if(walking&&!footBelow)Follow(foot,1.35f);
            if(walking&&!partnerBelow)Follow(partner,1.35f);
            foreach(var other in job.agents){
                if(other==a||other.cachedPosition.y<0||Vector3.Dot(f,other.cachedForward)<.78f)continue;
                Follow(other.cachedPosition,HalfLength(other.kind));
            }
            a.actual=Mathf.MoveTowards(a.actual,target,dt*(a.actual>target?4.6f:2.35f));
            var rotation=Mathf.Abs(a.damage.spinYaw)>1?a.t.rotation:Quaternion.RotateTowards(a.t.rotation,Q(Yaw(f)),dt*115);
            var proposal=Vector3.MoveTowards(origin,goal,Mathf.Min(available,a.actual*dt));
            var hull=TrafficHull(a,proposal,rotation.eulerAngles.y);
            if(StreetHit(hull,a)){
                a.actual=0;a.waiting+=dt;
                if(a.waiting>2.5f&&!a.yielding){
                    var retreat=origin-a.cachedForward*dt*1.4f;
                    var rear=TrafficHull(a,retreat,Yaw(a.cachedForward));
                    if(!StreetHit(rear,a)){
                        a.t.position=a.cachedPosition=retreat;a.hull=rear;
                        if(a.waiting>3.6f){a.waiting=0;a.prioritySince=0;}
                    }
                }
                continue;
            }
            a.waiting=0;a.hull=hull;a.cachedPosition=proposal;a.cachedForward=hull.f;
            a.t.SetPositionAndRotation(proposal,rotation);
            if((proposal-goal).sqrMagnitude<.06f){
                if(!links.TryGetValue(a.next,out var next)){a.t.position=a.cachedPosition=P(0,-90,0);continue;}
                Vector3 best=next[0];float score=-3;
                foreach(var q in next){float u=Vector3.Dot(f,(q-a.next).normalized)+Random.Range(0,.47f);if(u>score){score=u;best=q;}}
                a.prev=a.next;a.next=best;
            }
        }
    }
    void FleetModel(){
        if(train){TrainModel();return;}
        int car=s.car;bool work=car<=8;
        string paint=work?"f5a324":car==10?"c33436":"edf0ec";
        Transform Box(string c,float x,float y,float z,float w,float h,float d)=>Part(body,c,P(x,y,z),P(w,h,d));
        Box("292f34",0,.64f,0,2.15f,.45f,5.6f);
        Box(paint,0,1.18f,0,2.24f,.69f,5.77f);
        float front=work&&car!=4&&car!=6?-.48f:1.66f;
        Box("243f4c",0,2,front,2.08f,1.11f,2.16f);
        Box(paint,0,2.56f,front,2.22f,.17f,2.31f);
        for(int a=-1;a<=1;a+=2){
            Box("eefff6!",.77f*a,1.12f,2.9f,.41f,.2f,.07f);
            Box("fc2638!",.77f*a,1.12f,-2.9f,.41f,.2f,.07f);
            Box(paint,a*1.03f,2,front+1,.095f,1.12f,.096f);
            for(int j=-1;j<=1;j++)Part(body,"24282c",P(a*1.035f,.52f,1.93f*j),P(1.06f,.219f,1.06f),0,false,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
        }
        joint=Root("Hydraulics",body);joint.localPosition=P(0,1.55f,1.32f);
        tool=Root("Tool",joint);
        if(car==1||car==2||car==5){
            float length=car==2?2.4f:3.5f;
            Part(joint,paint,P(0,.27f,length/2),P(.41f,.43f,length));
            Part(joint,"42454bmetal",P(0,.53f,1),P(.27f,.17f,1.86f));
            tool.localPosition=P(0,.25f,length);
            Part(tool,car==5?"242931":paint,P(0,-.68f,0),P(.26f,1.48f,.29f));
            Part(tool,"4b5054",P(0,-1.48f,0),P(car==5?.48f:1.91f,.45f,.82f));
            if(car!=5)for(int j=-3;j<=3;j++)Part(tool,"585c5d",P(j*.28f,-1.74f,-.42f),P(.14f,.25f,.36f));
        }else if(car==3||car==8){
            for(int i=-1;i<=1;i+=2){
                Box("3c4349",.65f*i,1.68f,2.84f,.17f,3.1f,.17f);
                Part(tool,"393d3f",P(.65f*i,0,1.38f),P(.19f,.12f,2.74f));
            }
            if(car==3)Part(tool,paint,P(0,.64f,2.78f),P(3,.96f,.31f));
        }else if(car==4){
            joint.localPosition=P(0,1.49f,-2.85f);
            Part(joint,"c17e2c",P(0,.16f,1.69f),P(2.43f,.32f,3.48f));
            for(int j=-1;j<=1;j+=2)Part(joint,paint,P(j*1.17f,.7f,1.69f),P(.16f,1.2f,3.49f));
        }else if(car==6||car==7){
            joint.localPosition=car==6?P(0,2.32f,-1.08f):P(0,.85f,3.23f);
            Part(joint,car==6?"e3ddd3":"60666bmetal",Vector3.zero,car==6?P(2.27f,1.65f,2.27f):P(1.72f,1.25f,1.72f),0,false,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(car==6?90:0,0,car==7?90:0);
            if(car==6)Part(joint,"d26041",P(0,1.11f,0),P(.26f,.08f,3.08f));
        }else{
            Box(paint,0,2.07f,-1.09f,2.16f,1.34f,3.43f);
            for(int a=-1;a<=1;a+=2){
                Box(car==9?"174b91":"f2c356",a*1.1f,1.34f,0,.072f,.28f,5.59f);
                if(car==10)for(int j=0;j<7;j++)Box("bdc6cc",a*1.09f,1.63f+j*.136f,-1,.06f,.12f,3);
                if(car==11){Box("c63235",a*1.1f,2.11f,-1,.04f,.25f,1);Box("c63235",a*1.1f,2.11f,-1,.04f,1,.25f);}
            }
            red=Box("f82d44!",-.44f,2.75f,1.62f,.84f,.16f,.32f);blue=Box("276dff!",.44f,2.75f,1.62f,.84f,.16f,.32f);
            if(car==10){
                Box("323c47",0,2.96f,1.56f,.24f,.23f,1.89f);
                stream=Root("Water",body);
                for(int k=0;k<32;k++)Part(stream,"87d8ff!",P(0,2.98f-.003f*k*k,2.5f+k*.39f),P(.15f+k*.009f,.16f+k*.009f,.52f),0,false,PrimitiveType.Sphere);
            }
        }
    }
    void Order(){
        job.phase=0;job.progress=0;
        job.incident.position=park?XZ(10000,Random.Range(11,19)):XZ(-94,Random.Range(1,4));
        job.incident.gameObject.SetActive(true);
        for(int i=0;i<job.incident.childCount;i++){
            var t=job.incident.GetChild(i);
            t.GetComponent<Renderer>().sharedMaterial=Mat(s.car==10?(i%2==0?"ff7923!":"ffd641!"):s.car==9?"eca93c":"38b4b8");
            t.localScale=s.car==10?P(.78f,2.1f+i*.11f,.8f):P(.4f,1,.4f);
        }
    }
    bool action,unload;
    void UpdateExtras(){
        action=Input.GetKey(KeyCode.E);unload=Input.GetKey(KeyCode.Q);
        if(Input.GetKeyDown(KeyCode.H))s.beacon=!s.beacon;
        if(train){
            if(Input.GetKeyDown(KeyCode.L)&&s.car==15&&!park){s.line=s.line==1?0:1;SelectCar(15);}
            if(Input.GetKeyDown(KeyCode.E)){
                if(Mathf.Abs(s.speed)<.1f&&active.stops.Any(k=>Mathf.Abs(k.d-s.rail)<9)){
                    s.doors=!s.doors;s.speed=0;
                }else Tell("请在站台 9 米内停稳");
            }
        }
    }
    void TickExtras(float dt){
        Traffic(dt);if(s.car==0||train)return;
        if(s.car>=9){
            red.gameObject.SetActive(s.beacon&&s.clock%.6f<.3f);
            blue.gameObject.SetActive(s.beacon&&s.clock%.6f>=.3f);
            if(s.car==10)stream.gameObject.SetActive(action);
            Vector3 delta=body.InverseTransformPoint(job.incident.position);
            bool valid=s.car==10?Mathf.Abs(delta.x)<3&&delta.z>=3&&delta.z<=16:delta.magnitude<7&&Mathf.Abs(s.speed)<.4f;
            if(action&&valid){
                job.progress+=dt*.33f;
                if(s.car==10)job.incident.localScale=Vector3.one*Mathf.Max(.03f,1-job.progress);
                if(job.progress>=1){
                    if(s.car==11&&job.phase==0){job.phase=1;job.progress=0;job.incident.position=park?XZ(10000,57):XZ(-94,31);Tell("转送到接应点");}
                    else{job.calls++;Tell("任务完成  ·  新事件已生成");job.incident.localScale=Vector3.one;Order();}
                }
            }
            return;
        }
        s.work=Mathf.Clamp01(s.work+dt*(action?1:unload?-1:0)*.69f);
        int car=s.car;
        if(car==1||car==2||car==5){
            joint.localRotation=Quaternion.Euler(4-35*s.work,0,0);tool.localRotation=Quaternion.Inverse(joint.localRotation);
        }else if(car==3||car==8)tool.localPosition=P(0,-1.43f+s.work*2,0);
        else if(car==4)joint.localRotation=Quaternion.Euler(-43*s.work,0,0);
        else if(car==6)joint.localRotation=Quaternion.Euler(-15,0,s.clock*87);
        else if(car==7)joint.localRotation=Quaternion.Euler(s.spin,0,0);
        if(car==5||car==8){
            var p=body.TransformPoint(P(0,.53f+s.work*2,car==5?4.6f:3.6f));
            if(action&&(job.box.position-p).magnitude<2.75f)s.load=1;
            if(s.load>0){job.box.position=p;if(unload&&s.work<=.01f)s.load=0;}
            return;
        }
        var tip=body.TransformPoint(P(0,0,car==4||car==6?-3.5f:car==7?3.25f:4.45f))-job.origin;
        int x=Mathf.RoundToInt(tip.x)+6,z=Mathf.RoundToInt(tip.z)+6;
        if(x<0||x>=13||z<0||z>=13)return;
        var tile=job.soil[x,z];float h=tile.localScale.y;
        float deltaH=0;
        if(car==4||car==6){if(action)deltaH=Mathf.Min(dt*.55f,s.load);}
        else if(car==7){if(action)deltaH=-dt*.46f;}
        else if(action)deltaH=-Mathf.Min(dt*.64f,1.5f-s.load);
        else if(unload)deltaH=Mathf.Min(dt*.76f,s.load);
        float after=Mathf.Clamp(h+deltaH,.035f,3);
        if(car!=7)s.load+=h-after;
        tile.localScale=P(.999f,after,.999f);tile.localPosition=P(x-6,after*.5f,z-6);
        if(car==6&&action)tile.GetComponent<Renderer>().sharedMaterial=Mat("a5a6a7");
    }
    string Status()=>train?s.doors?"车门已开":"车门已关":s.car>=9?"完成 "+job.calls+"   /   "+Mathf.RoundToInt(job.progress*100)+" %":"载荷   "+s.load.ToString("0.00");
    string Hint(){
        if(train)return "E  站台开关门    空格  制动"+(s.car==15&&!park?"    L  切换地铁线路":"");
        if(s.car>=9)return "H  警灯     E  "+(s.car==10?"对准火点喷水":s.car==9?"停车处置":job.phase==0?"停车接送":"送至接应点")+"    "+Mathf.RoundToInt(Vector3.Distance(job.incident.position,s.p))+" m";
        if(s.car>0)return s.car==4||s.car==6?"E  卸料   /   在工地倒车靠近土堆":s.car==7?"E  压实土方":"E  取料或举升     Q  卸料或下降";
        return garage?"本草荟  B1    /    模拟布局    ·    S 倒车    W 前进    Tab 托管":"";
    }
}
