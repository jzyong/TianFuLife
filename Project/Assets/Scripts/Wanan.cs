using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    readonly Dictionary<(Vector3,Vector3),Vector3> lane=new Dictionary<(Vector3,Vector3),Vector3>();
    static readonly Vector3 Junction=XZ(-181.06f,172.74f);
    static readonly Vector3 Approach=(Junction-XZ(-143.06f,118.99f)).normalized;
    readonly Renderer[] signals=new Renderer[21];
    int previousPhase=-1;
    int SignalPhase=>s.clock%26<14?2:s.clock%26<16?1:0;
    int CrossPhase=>s.clock%26<17?0:s.clock%26<23?2:s.clock%26<25?1:0;
    void UpdateSignal(){
        if(park)return;
        foreach(var light in visibleSignals)SetLenses(light);
        RefreshLeds();
        int signature=SignalPhase*27+CrossPhase*9+LegPhase(true)*3+LegPhase(false);
        if(signature==previousPhase)return;
        previousPhase=signature;
        for(int j=0;j<signals.Length;j++){
            int i=j%3, phase=j>=9?LegPhase(j>=15):j<3?SignalPhase:CrossPhase;
            signals[j].sharedMaterial=Mat(phase!=i?"252d33":i==0?"ff2821!":i==1?"ff9a13!":"22ff83!");
        }
    }
    float ApproachSpeed(Vector3 p,Vector3 f,float max,float speed=0){
        max=CityApproach(p,f,max,speed);
        float stop;int phase;
        float preview=Mathf.Clamp(speed*speed/5.4f+speed*.6f+6,47,SignalRange);
        if((p-Interchange).sqrMagnitude<(preview+32)*(preview+32)){
            foreach(var arm in approaches){
                var delta=arm.line-p;
                if(Vector3.Dot(arm.f,f)<.9f||Mathf.Abs(Vector3.Dot(delta,Right(arm.f)))>arm.width*.5f+.31f)continue;
                stop=Vector3.Dot(delta,arm.f)-2.62f;
                phase=LegPhase(arm.index>=15);
                if(stop< -1||stop>preview)continue;
                return SignalSpeed(max,stop,phase,speed);
            }
        }
        if(Vector3.Dot(Approach,f)>.83f&&Mathf.Abs(Vector3.Dot(Junction-p,Right(Approach)))<4.5f){
            stop=Vector3.Dot(Junction-p,Approach)-18.6f;phase=SignalPhase;
        }else{
            if(Mathf.Abs(f.x)<.92f)return max;
            float laneZ=f.x>0?172.74f:182.33f;
            if(Mathf.Abs(p.z-laneZ) > 5)return max;
            stop=(Junction.x-p.x)*Mathf.Sign(f.x)-24.5f;phase=CrossPhase;
        }
        return SignalSpeed(max,stop,phase,speed);
    }
    static readonly Vector3 sideMast=Junction-Approach*13+Right(Approach)*5.25f;
    // Offset poles clear of the lane edges. Signs use the same anchors as Tools/wayfinding.py.
    void SignalHead(Batch b,Transform t,Vector3 mast,Vector3 f,int index){
        var r=Right(f);float yaw=Yaw(f);
        bool main=index!=0;
        float reach=main?5.6f:3.17f,plate=main?2.08f:.72f;
        float span=main?3.55f:2.83f;
        var trim=b.Trim(mast);
        void Box(string id,float x,float y,float z,float w,float h,float d)=>
            b.Box(id,mast+r*x+Vector3.up*y+f*z,P(w,h,d),yaw);
        Solid(mast,.41f,.41f,yaw);
        Box("414a50",0,3.07f,0,.195f,6.14f,.195f);
        Box("48535c",0,.48f,0,.283f,.96f,.283f);
        Box("747b79",0,.175f,0,.4f,.35f,.4f);
        Box("414a50",-reach*.5f,5.97f,0,reach+2.62f,.165f,.19f);
        for(int k=-1;k<=1;k+=2){
            Box("626a6d",-reach+.68f*k,5.76f,0,.09f,.41f,.112f);
            Box("626a6d",-plate+span*.32f*k,5.78f,0,.09f,.37f,.116f);
        }
        Box("f4efde",-plate,5.36f,0,span,.94f,.164f);
        Box("21519c",-plate,5.36f,-.086f,span-.08f,.85f,.041f);
        Box("1b2328",-reach,5.38f,0,2.02f,.71f,.248f);
        for(int i=0;i<3;i++){
            var c=mast+Vector3.up*5.38f+r*((i-1)*.61f-reach)-f*.139f;
            signals[index+i]=Part(t,"252d33",c,P(.423f,.423f,.125f),yaw,false,PrimitiveType.Sphere).GetComponent<Renderer>();
            // A half-cylinder shields each lens without covering the light at street level.
            Vector3 Edge(int j)=>c+.259f*(Mathf.Cos(j*Mathf.PI/12)*r+Mathf.Sin(j*Mathf.PI/12)*Vector3.up);
            for(int j=0;j<12;j++){
                var a=Edge(j);var z=Edge(j+1);var depth=f*(.19f+.067f*Mathf.Sin((j+.5f)*Mathf.PI/12));
                trim.Face("252d33",a,z,z-depth,a-depth);
                trim.Face("252d33",a-depth,z-depth,z,a);
            }
        }
    }
    void CrossStreet(Batch b,Transform t){
        for(int a=-1;a<=1;a+=2){
            Vector3 f=Vector3.right*a, r=Right(f);
            var mast=P(-181.06f-a*16,0,177.53f-a*11.27f);
            SignalHead(b,t,mast,f,a<0?3:6);
            var stop=XZ(-181.06f-a*21.4f,177.53f-a*5.46f);
            b.RoadPaint("eeeee5",stop-r*4.83f,stop+r*4.83f,.4f,.081f);
            for(int j=-1;j<=1;j++){
                var p=stop+r*j*3.25f-f*8;
                b.RoadPaint("eeeee5",p-f*2.6f,p+f*1.98f,.24f,.08f);
                for(int side=-1;side<=1;side+=2)
                    b.RoadPaint("eeeee5",p+f*2.06f,p+f*.55f+r*.78f*side,.25f,.081f);
            }
        }
    }
    // Interpret the gate in layers, leaving the signed clearance, lane edges and solids intact.
    void GardenPortal(Batch b){
        var trim=b.Trim(XZ(-76,0));
        void Detail(string id,float x,float y,float z,float w,float h,float d)=>
            trim.Box(id,P(x,y,z),P(w,h,d));
        b.Box("353c40",P(-76,4.95f,0),P(6.88f,.16f,15.38f));
        b.Box("645447",P(-76,5.09f,0),P(6.42f,.12f,14.91f));
        b.Box("48535c",P(-76,5.2f,0),P(5.82f,.1f,14.3f));
        for(int side=-1;side<=1;side+=2){
            float fascia=-76+side*3.44f;
            Detail("ad9271",fascia,4.921f,0,.044f,.057f,15.4f);
            Detail(seaPearl,fascia-side*.16f,4.862f,0,.066f,.018f,15);
            float post=side*5.23f,z=side*10.37f;
            b.Box("353c40",P(-76,.29f,post),P(2.67f,.58f,1.4f));
            b.Box("645447",P(-76,4.27f,post),P(2.78f,.4f,1.43f));
            for(int face=-1;face<=1;face+=2){
                float x=-76+face*1.28f;
                Detail("353c40",x,2.34f,post,.073f,3.52f,1.26f);
                for(int j=-5;j<=5;j++)
                    Detail(j==0?seaGold:"ad9271",x+face*.059f,2.34f,post+j*.112f,.068f,3.51f,.048f);
                Detail("ad9271",x,4.1f,post,.28f,.07f,1.41f);
                Detail("ad9271",x,.61f,post,.2f,.06f,1.35f);
            }
            RegisterLamp(P(-77.92f,3.81f,side*3.96f),6);
            RegisterLamp(P(-82.45f,2.04f,z),6);
            Detail("645447",-82.79f,.49f,z,.13f,.085f,8.23f);
            Detail(seaGold,-82.812f,.42f,z,.031f,.027f,8.12f);
            for(int row=0;row<2;row++){
                float span=side*(5.92f+row*8.91f);
                Detail("5d6262",-86.72f,.057f,span,9.84f,.009f,.31f);
                Detail("c5bca9stone",-86.72f,.057f,span+.21f*side,9.84f,.01f,.073f);
            }
            Detail("353c40",-89.25f,.057f,z,.19f,.01f,8.57f);
            for(int j=-41;j<=41;j++)Detail("707579",-89.25f,.065f,z+j*.102f,.18f,.009f,.046f);
            Hedge(b,trim,P(-81.72f,.52f,z),Vector3.forward,7.95f,.43f,.53f);
            FlowerDrift(trim,P(-82.36f,.53f,z),Vector3.forward,7.7f);
        }
    }
    void EntranceDetails(Batch b,Transform t){
        GardenPortal(b);
        Model(t,"Wayfinding",Vector3.zero);
        void Box(string c,float x,float y,float z,float w,float h,float d)=>b.Box(c,P(x,y,z),P(w,h,d));
        for(int a=-1;a<=1;a+=2){
            float z=10.37f*a;
            Box("9a9d97",-86.1f,.028f,z,11.3f,.046f,10.7f);
            for(int j=0;j<9;j++){
                Box("707579",-86.1f,.052f,a*(5.5f+1.21f*j),11.1f,.006f,.031f);
                Box("707579",-81.2f-1.27f*j,.052f,z,.028f,.006f,10.7f);
            }
            Box("9a9d97",-82,.26f,z,1.61f,.52f,8.2f);
            Part(t,"48535c",P(-80.46f,1.31f,z),P(.97f,2.62f,8.61f),0,true);
            Box("857362",-80.4f,2.69f,z,1.24f,.18f,8.93f);
            Box("e5bf7dmetal",-80.96f,2.48f,z,.045f,.062f,8.62f);
            Box("ffedbc!",-80.96f,.44f,z,.054f,.028f,8.62f);
            for(int j=-1;j<=1;j+=2){
                Box("9a9d97",-80.39f,1.61f,z+j*4.31f,1.52f,3.22f,.8f);
                Box("645447",-80.39f,3.24f,z+j*4.31f,1.68f,.19f,1.07f);
                Box("ffedbc!",-81.18f,1.86f,z+j*4.31f,.13f,1.11f,.21f);
            }
            for(int j=0;j<10;j++){
                float q=a*(15+j*2.13f);
                Box("9a9d97",-80,.45f,q,1.27f,.9f,2.17f);
                Box("355833",-80,1.04f,q,1.32f,.41f,2.13f);
                Box("857362",-79.6f,1.32f,q,.28f,2.64f,.25f);
                for(int n=1;n<=8;n++)Box("48535c",-79.6f,1.86f,q+a*n*.237f,.084f,1.51f,.051f);
                Box("857362",-79.6f,2.56f,q+a*1.065f,.16f,.12f,2.17f);
            }
        }
        // Recessed soffit, bronze fins and island controls are art direction.
        var details=b.Trim(XZ(-75,0));
        for(int i=0;i<31;i++)
            details.Box(i%9==1?"ffedbc!":"645447",P(-76,4.435f,-4.35f+i*.29f),P(5.94f,.086f,.094f));
        for(int a=-1;a<=1;a+=2){
            float x=-73.98f+a*.755f;
            details.Box("253d47",P(x,1.52f,0),P(.064f,.732f,.513f));
            details.Box("242f38",P(x+a*.047f,1.536f,0),P(.053f,.524f,.393f));
            for(int i=0;i<6;i++)details.Box(i==0?"23bdab!":"738478",P(x+a*.078f,1.711f-i*.062f,0),P(.008f,.014f,.235f));
            details.Box("48535c",P(-71.51f,.77f,.166f*a),P(.125f,1.12f,.11f));
            details.Box("c4b9a9",P(-71.51f,1.35f,.166f*a),P(.319f,.175f,.184f));
            details.Box("202934",P(-71.51f+a*.16f,1.35f,.166f*a),P(.033f,.131f,.146f));
            for(int j=0;j<6;j++)details.Box("e7a430",P(-72.96f+j*.56f,.145f,a*.318f),P(.28f,.162f,.016f));
            for(int j=0;j<6;j++){
                var p=P(-85.34f,.05f,a*(6.25f+j*1.48f));
                details.Box("48535c",p+Vector3.up*.28f,P(.104f,.56f,.104f));
                details.Box("ffedbc!",p+Vector3.up*.543f,P(.108f,.069f,.108f));
                details.Box("857362",p+Vector3.up*.595f,P(.125f,.039f,.125f));
            }
        }
        // Align to the sloped Wanan segment. Centre 8 m off its centreline.
        var rotation=Q(-33.5f);
        var anchor=XZ(-120.4f,70.26f);
        var shelter=b.Trim(anchor);
        Solid(anchor,3.75f,9,-33.5f);
        Vector3 StopPoint(Vector3 p)=>anchor+rotation*(p-XZ(-115,69));
        void StopBox(string id,Vector3 pos,Vector3 size)=>shelter.Box(id,StopPoint(pos),size,-33.5f);
        StopBox("9a9d97",P(-115,.12f,69),P(3.75f,.24f,9));
        StopBox("414a50",P(-115,3.18f,69),P(3.61f,.21f,8.73f));
        StopBox("21519c",P(-114.13f,2.73f,69),P(.21f,.68f,7.25f));
        StopBox("2e414d",P(-116.34f,1.68f,69),P(.08f,2.75f,7.78f));

        for(int k=-1;k<=1;k+=2){
            StopBox("ad9271",P(-115,3.18f,69+k*4.38f),P(3.62f,.19f,.064f));
            StopBox(seaPearl,P(-113.28f,3.058f,69+2*k),P(.057f,.043f,3.98f));
            RegisterLamp(StopPoint(P(-114.94f,2.93f,69+2*k)),6);
            FlowerDrift(shelter,StopPoint(P(-115,.72f,69+k*4.57f)),rotation*Vector3.right,2.4f);
            StopBox("ffedbc!",P(-115,3.058f,69+2*k),P(.11f,.04f,3.42f));
            StopBox("9a9d97",P(-115,.34f,69+4.57f*k),P(2.94f,.68f,1.19f));
            StopBox("645447",P(-115,.694f,69+4.57f*k),P(2.78f,.042f,1.06f));
            Planting(shelter,StopPoint(P(-116.22f,.716f,69+4.57f*k)),rotation*Vector3.right,20,1.43f);
        }
        for(int n=-2;n<=2;n++){
            for(int j=0;j<5;j++)StopBox("857362",P(-115.82f+.14f*j,.797f,69+n*1.36f),P(.123f,.053f,1.31f));
            StopBox("48535c",P(-115.64f,.93f,69+n*1.36f+.654f),P(.471f,.055f,.049f));
            StopBox("48535c",P(-115.84f,.82f,69+n*1.36f+.654f),P(.055f,.244f,.049f));
            StopBox("48535c",P(-116.12f,1.6f,69+n*1.94f),P(.13f,3.2f,.12f));
            StopBox("c4b9a9",P(-115.54f,.71f,69+n*1.36f),P(.62f,.13f,1.29f));
            StopBox("48535c",P(-115.54f,.48f,69+n*1.36f),P(.33f,.42f,.22f));
        }
    }
    void Sidewalks(Batch b,Street road,float length){
        var f=road.Dir;var r=Right(f);
        for(int k=-1;k<=1;k+=2){
            if(road.one&&k<0)continue;
            var p=road.a+f*length*.5f+r*k*(road.w*.5f+.11f+road.Shift);
            b.Box("bbc0b8",p+Vector3.up*.073f,P(.21f,.146f,length-19),Yaw(f));
            b.Box("9a9d97",p+r*k*1.5f+Vector3.up*.058f,P(2.86f,.116f,length-19),Yaw(f));
            b.Box("bca777",p+r*k*.92f+Vector3.up*.12f,P(.32f,.016f,length-19),Yaw(f));
            for(float z=12;z<length-10;z+=4){
                var q=p+f*(z-length*.5f);
                b.Box("626a6d",q+Vector3.up*.15f,P(.215f,.01f,.036f),Yaw(f));
                if(z%12==0){
                    var grate=q-r*k*.218f;
                    b.Box("374047",grate+Vector3.up*.034f,P(.188f,.025f,.63f),Yaw(f));
                    for(int n=-3;n<=3;n++)b.Box("858580",grate+f*n*.082f+Vector3.up*.047f,P(.153f,.01f,.029f),Yaw(f));
                }
            }
        }
    }
    void Forecourt(Batch b,Transform t){
        void Box(string c,float x,float y,float z,float w,float h,float d)=>b.Box(c,P(x,y,z),P(w,h,d));
        Solid(XZ(-73,0),7,.67f);
        for(int side=-1;side<=1;side+=2){
            Solid(XZ(-79.3f,side*10.32f),7.26f,9.56f);
            Solid(XZ(-76,side*5.23f),2.33f,1.31f);
            Solid(XZ(-80,side*25.1f),1.38f,22.48f);
            Solid(XZ(-33,side*7),60,.5f);
            for(int j=0;j<6;j++)Solid(XZ(-80-j*1.77f,side*5.21f),.16f,.16f);
            for(int j=0;j<9;j++)Solid(XZ(-63+j*6,side*5.54f),.2f,.2f);
        }
        // Estimated B1 entry pavilion, with two separate lanes.
        for(int k=-1;k<=1;k+=2){
            Box("9a9d97",-75,.16f,k*8.7f,20,.32f,7.2f);
            Box("857362",-76,1.09f,k*10,1.05f,2.18f,8.5f);
            for(int j=0;j<24;j++)Box("c4b9a9",-76.57f,1.3f,k*(6+j*.34f),.21f,2.6f,.094f);
            Box("9a9d97",-78,.42f,k*10,1.8f,.84f,7.6f);
            var bed=P(-78,.84f,k*10);
            Hedge(b,b.Trim(bed),bed,Vector3.forward,7.4f,.78f,.56f);
            Box("48535c",-76,4.58f,k*3.7f,6,.2f,7.41f);
            Box("c4b9a9",-76,4.76f,k*3.65f,6.26f,.22f,7.3f);
            Box("ffedbc!",-76,4.11f,k*4.6f,3.88f,.037f,.037f);
            Box("645447",-76,2.04f,k*5.23f,2.33f,4.08f,1.31f);
            for(int i=0;i<8;i++)Box("ad9271",-74.81f,2.1f,k*(4.66f+i*.16f),.09f,4.2f,.077f);
            for(int j=0;j<6;j++){
                Box("262e31",-80-j*1.77f,.36f,k*5.21f,.135f,.72f,.135f);
                Box("f1be42",-80-j*1.77f,.62f,k*5.21f,.145f,.078f,.145f);
            }
            for(int j=0;j<24;j++){
                Box("645447",-61.8f+j*2.5f,1.13f,k*7,.14f,2.26f,.15f);
                Box("9a9d97",-61.8f+j*2.5f,.44f,k*7,2.5f,.88f,.48f);
            }
            for(float y=1;y<2.3f;y+=.31f)Box("333943",-33,y,k*7,60,.06f,.069f);
            // Follow the same cosine profile as the chassis contact sampler.
            for(int i=0;i<18;i++){
                float x=-70.64f+(i+.5f)*.06f;
                float dy=Chassis.Contact(XZ(x,0));
                for(int j=0;j<12;j++)Box(j%2==0?"252d33":"e7a430",x,.023f+.5f*dy,k*(.39f+j*.379f),.061f,dy+.003f,.379f);
            }
            for(int i=0;i<7;i++)Box("edb548",-66-i*.43f,.036f,k*2.52f,.21f,.029f,4.42f);
        }
        Box("9a9d97",-73,.13f,0,7,.23f,.62f);
        Box("48535c",-74,1,0,1.42f,2,.54f);
        Box("2d4452",-74,1.68f,0,1.46f,.82f,.56f);
        Box("ad9271",-74,2.16f,0,1.74f,.16f,.66f);
        Box("21519c",-72.94f,1.21f,0,.43f,.55f,.41f);
        Box("22ff83!",-72.71f,1.32f,0,.044f,.08f,.23f);
        for(int j=0;j<7;j++)Box("eeeeea",-80-j*1.91f,.039f,0,1.17f,.012f,.15f);
        EntranceDetails(b,t);
        var crossing=new Batch();
        CrossStreet(crossing,t);TransferJunction(crossing,t);
        courtyard.AddRange(crossing.trees);
        crossing.Bake(this,"万东 · 换乘路口",t);
        b=b.Section(Junction);
        var f=Approach;var r=Right(f);
        // Mask through-lines within the two carriageways before marking pedestrian space.
        b.Strip("414650",XZ(-182,167.2f),XZ(-182,187.4f),29,.055f);
        for(int i=-4;i<=4;i++){
            var p=Junction+r*(i*.823f);
            b.RoadPaint("eeeee5",p-f*14.2f,p-f*10,.49f,.061f);
        }
        b.RoadPaint("eeeee5",Junction-f*15.6f,Junction-f*15.6f+r*3.87f,.39f,.061f);
        for(int k=-1;k<=1;k+=2){
            var a=Junction+XZ(18*k,0);
            for(int m=-5;m<=14;m++){
                var p=a+XZ(0,m*.99f);
                b.RoadPaint("eeeee5",p-XZ(1.71f,0),p+XZ(1.71f,0),.49f,.078f);
            }
        }
        SignalHead(b,t,sideMast,f,0);
        // Combined left/right arrow for the terminating two-way approach.
        var arrow=Junction-f*24+r*1.95f;
        b.RoadPaint("eeeee5",arrow-f*2.5f,arrow+f*.92f,.22f,.075f);
        for(int k=-1;k<=1;k+=2){
            var tip=arrow+f*.83f+r*(1.22f*k);
            b.RoadPaint("eeeee5",arrow+f*.83f,tip,.22f,.075f);
            for(int j=-1;j<=1;j+=2)b.RoadPaint("eeeee5",tip,tip-r*(.53f*k)+f*(.52f*j),.197f,.076f);
        }
        // Leave both crosswalks open. Reflective sleeves and tactile landings outside the lanes.
        for(int side=-1;side<=1;side+=2)for(int end=-1;end<=1;end+=2){
            var p=XZ(-181.06f+18*side,end==1?187.87f-side*.184f:167.19f-side*.295f);
            var inward=Vector3.forward*end;
            var landing=p+inward*1.86f;
            if(roadSurface.Hits(new Hull(landing,0,2.26f,1.38f)))continue;
            b.Box("9a9d97",landing+Vector3.up*.068f,P(4.64f,.136f,3.11f));
            b.Box("c6a66c",landing-inward*.86f+Vector3.up*.143f,P(3.61f,.014f,.45f));
            for(int edge=-1;edge<=1;edge+=2){
                var post=landing+Vector3.right*(edge*2.06f)-inward*.42f;
                if((post-sideMast).sqrMagnitude<1.4f||Mathf.Abs(Mathf.Abs(post.x+181.06f)-16)<.2f&&side*end==1)continue;
                Solid(post,.156f,.156f);
                b.Box("343e43",post+Vector3.up*.48f,P(.14f,.96f,.14f));
                for(int j=0;j<2;j++)b.Box("e7a430",post+Vector3.up*(.69f+j*.142f),P(.148f,.059f,.148f));
            }
        }
    }
}
