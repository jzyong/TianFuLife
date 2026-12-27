using System.Linq;
using UnityEngine;

public partial class Chengdu {
    // The mapped lot is not the finished fence line. Reserve the 4 m lane,
    // sidewalk, planting strip and wall thickness on the two street fronts.
    Vector3[] SchoolFence(){
        var ring=school[0][1].Split(';').Select(Point).ToArray();
        var road=streets.First(e=>e.name=="志学巷"&&e.a.x< -420&&e.b.x> -310);
        var inward=-Right(road.Dir);
        schoolRoad=road;
        float length=(road.b-road.a).magnitude;
        schoolPanel=length/Mathf.Ceil(length/1.6f);
        schoolStop=road.a+road.Dir*(Vector3.Dot(ring[1]-road.a,road.Dir)+SchoolSign);
        schoolStation=Mathf.Round(Vector3.Dot(SchoolCrossing-road.a,road.Dir)/schoolPanel)*schoolPanel;
        lane[(road.a,schoolStop)]=lane[(road.a,road.b)];
        lane[(road.b,schoolStop)]=lane[(road.b,road.a)];
        for(int i=1;i<=2;i++)ring[i]+=inward*(8.35f-Vector3.Dot(ring[i]-road.a,inward));
        ring[3]+=XZ(-2.78f,2.72f);
        ring[4]+=XZ(-2.47f,2.38f);
        ring[5]+=XZ(-3.55f,0);
        return ring;
    }

    const float SchoolSign=95;
    void SchoolEdge(Batch b,Vector3 a,Vector3 end,int edge){
        var f=(end-a).normalized;var n=-Right(f);float yaw=Yaw(f),length=(end-a).magnitude;
        if(b==null)Solid((a+end)*.5f,.48f,length+.12f,yaw);
        if(edge==2){
            SchoolPorch(b,a+f*SchoolSign,f,n);
            SchoolCourt(b);
            SchoolNotice(b,1);
            SchoolNotice(b,-1);
        }
        if(b==null)return;
        var up=Vector3.up;
        void Run(float start,float stop){
            int bays=Mathf.CeilToInt((stop-start)/4.45f);
            float pitch=(stop-start)/bays;
            var mid=a+f*((start+stop)*.5f);
            b.Box("9a9d97",mid+up*.26f,P(.33f,.52f,stop-start),yaw);
            b.Box("5d6262",mid+up*.554f,P(.41f,.074f,stop-start),yaw);
            b.Box("344448",mid+up*1.72f,P(.075f,.073f,stop-start),yaw);
            if(edge>=2&&edge<=5){
                b.Box("a2a4a3slate",mid-n*.68f+up*.053f,P(1.42f,.106f,stop-start),yaw);
                Hedge(b,b.Trim(mid),mid+n*.93f,f,stop-start-.5f,.59f,1.03f);
            }
            for(int j=0;j<bays;j++){
                var p=a+f*(start+j*pitch);var trim=b.Trim(p);
                b.Box("e6e0d3",p+up*.94f,P(.435f,1.88f,.45f),yaw);
                trim.Box("5d6262",p+up*1.9f,P(.48f,.094f,.49f),yaw);
                trim.Box("344448",p+up*.69f+f*(pitch*.5f),P(.067f,.054f,pitch),yaw);
                for(int k=1;k<14;k++){
                    var q=p+f*(k*pitch/14);
                    var r=k%2==0?b:trim;
                    r.Box("344448",q+up*1.15f,P(.047f,1.14f,.041f),yaw,true);
                }
            }
        }
        if(edge!=2)Run(0,length);
        else {Run(0,SchoolSign-9);Run(SchoolSign+17,length);}
    }

    // Fictional closed frontage. Keep all ground-level detail behind the outer wall.
    void SchoolPorch(Batch b,Vector3 origin,Vector3 f,Vector3 n){
        float yaw=Yaw(n);
        Vector3 At(float x,float y,float z)=>origin+x*f+Vector3.up*y+z*n;
        if(b==null){Solid(At(4,0,1.88f),26,4.2f,yaw);return;}
        var trim=b.Trim(origin);
        void Mass(string c,float x,float y,float z,float w,float h,float d)=>
            b.Box(c,At(x,y,z),P(w,h,d),yaw);
        void Detail(string c,float x,float y,float z,float w,float h,float d)=>
            trim.Box(c,At(x,y,z),P(w,h,d),yaw);
        Mass("a2a4a3slate",4,.05f,.9f,26,.11f,4.6f);
        Mass("5d6262",-1,1.35f,.61f,15.99f,2.7f,.96f);
        Mass("344448",-1,.35f,.05f,16,.48f,.36f);
        for(int i=0;i<12;i++)for(int j=0;j<3;j++)
            Mass("e6e0d3",-9+(i+.5f)*1.3333f,.93f+j*.688f,0,1.323f,.679f,.29f);
        Mass("eeeee5",-1,2.72f,.47f,16.08f,.12f,1.39f);
        Detail(glowLine,-1,2.638f,-.159f,15.91f,.028f,.045f);
        Inscription(b,"四川天府新区第六小学",At(-.52f,1.81f,-.192f),.91f,f,"29393b");
        Inscription(trim,"TIANFU NO. 6 PRIMARY SCHOOL",At(-.53f,1.067f,-.187f),.316f,f,"905638");
        Mass("ae5538",-7.47f,1.62f,-.175f,1.93f,2.06f,.108f);
        Inscription(b,"6",At(-7.47f,1.64f,-.25f),1.72f,f,"eeeee5");
        // Sheltered forecourt with a shadow reveal and timber soffit.
        Mass("344448",7,4.25f,1.95f,21.4f,.51f,5.94f);
        Mass("e6e0d3",7,4.58f,1.95f,21.64f,.28f,6.15f);
        Mass("935635wood",7,3.95f,1.95f,21.32f,.113f,5.74f);
        for(int k=0;k<14;k++)Detail("653e2dwood",7,3.876f,-.78f+k*.41f,21.28f,.064f,.07f);
        Detail(glowLine,7,3.827f,-.625f,20.9f,.037f,.105f);
        for(int j=0;j<3;j++){
            float x=j==0?-2.6f:j==1?6.58f:16.52f;
            Mass("ae5538",x,2,1.95f,.95f,4,3.93f);
            Detail("5d6262",x,.39f,1.95f,1.01f,.78f,4.01f);
        }
        Mass("116465pane",6.59f,2.14f,-.115f,.74f,1.21f,.13f);
        Inscription(trim,"志学巷",At(6.59f,2.44f,-.197f),.195f,f,"eeeee5");
        Inscription(trim,"67",At(6.59f,1.952f,-.197f),.54f,f,"eeeee5");
        for(int k=0;k<44;k++)Mass("344448",7.1f+k*.206f,1.24f,.47f,.073f,2.35f,.16f);
        for(int j=0;j<3;j++)Mass("344448",11.55f,.25f+j*1.05f,.49f,9.13f,.13f,.23f);
        for(int k=0;k<7;k++)Mass("935635wood",7.5f+k*1.35f,1.25f,.36f,.16f,2.37f,.18f);
        Hedge(b,trim,At(-4.75f,0,2.5f),f,7,.8f,1.65f);
    }
    // A destination on the interior of a long road. Append a terminal
    // segment for the selected route only, without changing traffic links.
    Street schoolRoad;
    Vector3 schoolStop;
    float schoolStation,schoolPanel;
    float SchoolDip(float x,bool parkingSide){
        float panel=(x-schoolStation)/schoolPanel;
        // Continue the low kerb past the zebra to the parking entrance only.
        return Mathf.Clamp01(Mathf.Min(2+panel,(parkingSide?6:2)-panel));
    }
    float SchoolDrop(Vector3 point){
        if(schoolRoad==null||(point-SchoolCrossing).sqrMagnitude>196)return 0;
        var v=point-schoolRoad.a;
        float side=Vector3.Dot(v,Right(schoolRoad.Dir));
        float offset=Mathf.Abs(side)-4;
        return SchoolDip(Vector3.Dot(v,schoolRoad.Dir),side>0)*CurbDrop(offset);
    }
    Vector3 SchoolCrossing=>schoolStop-schoolRoad.Dir*4.34f;
    System.Collections.Generic.List<Vector3> SchoolRoute(Vector3 from){
        var west=Path(from,schoolRoad.a);
        var east=Path(from,schoolRoad.b);
        float Cost(System.Collections.Generic.List<Vector3> path,Vector3 endpoint){
            if(path.Count==0||path[path.Count-1]!=endpoint)return float.PositiveInfinity;
            float d=(schoolStop-endpoint).magnitude;
            for(int i=1;i<path.Count;i++)d+=(path[i]-path[i-1]).magnitude;
            return d;
        }
        float a=Cost(west,schoolRoad.a),b=Cost(east,schoolRoad.b);
        if(float.IsInfinity(Mathf.Min(a,b)))return west;
        var result=a<b?west:east;
        result.Add(schoolStop);
        return result;
    }
    Vector3 CourtCentre=>schoolStop+Right(schoolRoad.Dir)*12.6f;
    void SchoolCourt(Batch b){
        var axis=Right(schoolRoad.Dir);
        var along=schoolRoad.Dir;
        var at=CourtCentre;
        float yaw=Yaw(axis);
        var path=SchoolCrossing+axis*11.47f;
        var back=at+axis*4.15f;
        var divider=at-along*2.16f;
        if(b==null){
            Solid(back,11.86f,1.44f,yaw);
            Solid(divider,.4f,5.94f,yaw);
            paving.Add(new Hull(path,yaw,1.16f,4.47f));
            RegisterLamp(back-along*3.7f+Vector3.up*.91f,5);
            RegisterLamp(back+along*3.7f+Vector3.up*.91f,5);
            RegisterLamp(schoolStop-axis*8.04f+Vector3.up*3.28f,5);
            return;
        }
        b.Box("636d71",at-axis*1.34f+Vector3.up*.022f,P(11.94f,.044f,8.66f),yaw);
        b.Box("a2a4a3slate",path+Vector3.up*.0665f,P(2.32f,.133f,8.76f),yaw);
        b.Box("747b79",divider+Vector3.up*.101f,P(.41f,.202f,5.94f),yaw);
        b.Box("dfded4",divider+Vector3.up*.209f,P(.42f,.036f,5.96f),yaw);
        b.Box("747b79",back+Vector3.up*.158f,P(11.88f,.316f,1.44f),yaw);
        var trim=b.Trim(at);
        Hedge(b,trim,back+Vector3.up*.29f,along,11.62f,.63f,.8f);
        for(int k=-1;k<=1;k+=2){
            var post=back+along*(k*3.7f)-axis*.67f;
            b.Box("344448",post+Vector3.up*.46f,P(.147f,.92f,.147f),yaw);
            b.Box(glowLine,post+Vector3.up*.88f,P(.161f,.105f,.161f),yaw);
            b.Box("344448",post+Vector3.up*.964f,P(.17f,.067f,.17f),yaw);
        }
        for(int i=0;i<5;i++){
            var start=at-along*3.08f+axis*(i*1.15f-2.71f);
            b.Strip("dfded4",start,start+along*.59f+axis*.59f,.094f,.054f);
        }
        for(int j=0;j<=2;j++){
            var end=at+along*((j-.5f)*3.44f);
            b.Strip("f5f5eb",end-axis*3,end+axis*3,.105f,.053f);
            if(j==2)continue;
            b.Strip("f5f5eb",end+axis*3,end+along*3.44f+axis*3,.105f,.053f);
            for(int k=0;k<2;k++){
                var chock=end+along*(.91f+k*1.62f)+axis*2.03f;
                b.Box("344448",chock+Vector3.up*.119f,P(.68f,.13f,.17f),yaw);
                for(int side=-1;side<=1;side+=2)
                    trim.Box("eab744",chock+along*(.196f*side)+Vector3.up*.119f,P(.104f,.137f,.18f),yaw);
            }
        }
    }
    void SchoolBay(){
        var axis=Right(schoolRoad.Dir);
        s.bay=CourtCentre;s.aisle=s.bay-axis*5.4f;
        var occupied=s.bay+schoolRoad.Dir*3.44f;
        s.occupied=Sedan(occupied,Yaw(axis));
        // The pavement belongs to the street tile and survives rerouting.
        var b=new Batch();
        b.Box("374047",occupied+Vector3.up*.061f,P(1.64f,.019f,3.86f),Yaw(axis));
        s.parking=b.Bake(this,"P",s.root);
        Saloon(s.parking.transform,occupied+Vector3.up*.045f,Yaw(axis),"576e84");
        s.route.Add(s.aisle);s.route.Add(s.bay);
    }
}
