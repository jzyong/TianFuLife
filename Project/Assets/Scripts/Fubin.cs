using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    // Distance along OSM way 243150586. The pedestrian surfacing widens
    // riverwards at the close line of houses, with no change to road routing.
    Vector3[] quayLine;
    float[] quayStations;
    readonly Vector3[] bridgeSquare={XZ(-1518.59f,7500.33f),XZ(-1515.58f,7502.94f),XZ(-1521.5f,7506.4f),
        XZ(-1536,7495),XZ(-1547,7487),XZ(-1553.12f,7477.14f)};
    float quayLength=>quayStations[^1];
    readonly Hull[] watersideSeats=new Hull[3];
    void MakeQuay(){
        quayStations=new float[quayLine.Length];
        for(int i=1;i<quayLine.Length;i++)
            quayStations[i]=quayStations[i-1]+Vector3.Distance(quayLine[i-1],quayLine[i]);
        for(int i=1;i<bridgeSquare.Length;i++){
            var a=bridgeSquare[i-1];var z=bridgeSquare[i];
            parkTrails.Add(new Hull((a+z)*.5f,Yaw(z-a),2.31f,(z-a).magnitude*.5f+1));
        }
        for(float t=7;t<quayLength-22;t+=3)
            parkTrails.Add(new Hull(NorthWalk(t),Yaw(QuayHeading(t)),3.38f,1.84f));
    }
    Vector3 QuayAxis(float t){
        int i=1;
        while(i<quayLine.Length-1&&quayStations[i]<t)i++;
        return Vector3.Lerp(quayLine[i-1],quayLine[i],Mathf.InverseLerp(quayStations[i-1],quayStations[i],t));
    }
    Vector3 QuayHeading(float t)=>(QuayAxis(t+2.5f)-QuayAxis(t-2.5f)).normalized;
    Vector3 NorthWalk(float t){
        float tight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(46,68,t))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(240,209,t));
        return QuayAxis(t)-Right(QuayHeading(t))*(2.62f*tight);
    }
    static float ShelterAt(int j)=>j==0?39:j==1?168:352;
    // A sheltered resting place with open views to the river. Seats share the
    // collision and animation rules used by the west bank and Jiaozi Plaza.
    void QuayShelter(Batch b,int index){
        float t=ShelterAt(index);
        var f=QuayHeading(t);var river=-Right(f);
        var p=NorthWalk(t)+river*9.7f;
        var yaw=Yaw(river);var up=Vector3.up;
        Vector3 V(float x,float y,float z)=>p+f*x+river*z+up*y;
        var seat=watersideSeats[index]=new Hull(V(0,.045f,-.88f),yaw,1.34f,.37f);
        if(b==null){
            lowFurniture.Add(seat);walkOnly.Add(seat);
            RegisterLamp(V(0,2.92f,.08f),5);
            for(int k=-1;k<=1;k+=2)for(int j=-1;j<=1;j+=2)Solid(V(3.73f*k,0,1.79f*j),.23f,.23f,yaw);
            return;
        }
        var near=b.Trim(p);
        void Box(string id,float x,float y,float z,float w,float h,float d)=>b.Box(id,V(x,y,z),P(w,h,d),yaw);
        Box("5d6262",0,.014f,2.38f,10.34f,.052f,18.45f);
        for(int i=-22;i<=22;i++)Box(i%4==0?"865337wood":"97623ewood",i*.227f,.033f,2.38f,.222f,.029f,18.39f);
        for(int k=-1;k<=1;k+=2){
            for(int j=-1;j<=1;j+=2){
                Box("473b36",3.73f*k,1.75f,1.79f*j,.224f,3.54f,.224f);
                Box("636d71",3.73f*k,.29f,1.79f*j,.31f,.53f,.31f);
            }
            Box("483c33",0,3.34f,k*1.79f,8.42f,.25f,.18f);
            Box(bridgeAmber,0,3.216f,k*1.79f,7.22f,.028f,.11f);
            Box("354044",0,3.41f,k*2.86f,9.59f,.181f,.15f);
            var a=V(-4.75f,3.4f,k*2.86f);var d=V(4.75f,3.4f,k*2.86f);
            var c=V(4.75f,4.72f,0);var e=V(-4.75f,4.72f,0);
            b.Face(k<0?"87583fwood":"49545b",a,d,c,e);
            b.Face(k<0?"49545b":"87583fwood",d,a,e,c);
            for(int j=-11;j<=11;j++)
                RailTube(near,V(j*.413f,3.41f,k*2.86f),V(j*.413f,4.73f,0),.046f,mullion);
            for(int j=-8;j<=8;j++)
                Box("97623ewood",3.73f*k,1.74f,j*.19f,.11f,3.32f,.064f);
            Box("354044",k*.98f,.22f,-.88f,.116f,.42f,.43f);
            Box("354044",k*.98f,.50f,-1.246f,.078f,.91f,.074f);
            // Glass at the raised deck edges, with openings beside the bench.
            Box("43616apane",k*5.09f,.54f,6.33f,.065f,.92f,10.33f);
            Box(mullion,k*5.09f,1.05f,6.33f,.098f,.078f,10.37f);
        }
        for(int i=0;i<7;i++)Box("97623ewood",0,.446f,-.618f-.087f*i,2.61f,.054f,.08f);
        for(int i=0;i<4;i++)Box("865337wood",0,.58f+i*.096f,-1.145f-.022f*i,2.61f,.077f,.052f);
        Box("354044",0,4.73f,0,9.65f,.16f,.21f);
        Box("483c33",0,2.923f,-1.82f,2.56f,.57f,.135f);
        Inscription(near,index==0?"府滨北路":index==1?"水岸":"锦江",V(0,2.921f,-1.895f),.393f,f,"e8d4a6");
    }
    IEnumerable<int> TideStreet(Batch b){
        QuayStage(b);
        for(int i=0;i<watersideSeats.Length;i++){
            QuayShelter(b,i);
            if(b==null){
                var t=ShelterAt(i);var d=QuayHeading(t);
                for(int k=-1;k<=1;k+=2){
                    Solid(NorthWalk(t)+d*(k*3.73f)-Right(d)*9.7f,.22f,3.35f,Yaw(-Right(d)));
                    Solid(NorthWalk(t)+d*(k*5.09f)-Right(d)*16.03f,.114f,10.37f,Yaw(-Right(d)));
                }
            }
        }
        if(b!=null){
            for(int j=1;j<bridgeSquare.Length;j++){
                var a=bridgeSquare[j-1];var z=bridgeSquare[j];var d=(z-a).normalized;
                b.Strip("636d71",a-d*.57f,z+d*.57f,3.98f,.032f);
                b.Strip("a2a4a3slate",a-d*.6f,z+d*.6f,3.68f,.035f);
            }
        }
        const float end=460;
        for(int j=7;j<end;j++){
            var p=NorthWalk(j);var f=QuayHeading(j);var land=Right(f);
            float yaw=Yaw(f);
            if(j%20==0&&b!=null)yield return 0;
            if(b!=null){
                Vector3 V(float t,float x)=>NorthWalk(t)+Right(QuayHeading(t))*x+Vector3.up*.04f;
                void Band(string id,float x,float z)=>b.Face(id,V(j,x),V(j+1,x),V(j+1,z),V(j,z));
                Band("707579",-3.19f,-2.95f);
                Band("a2a4a3slate",-2.95f,-1.67f);
                Band("636d71",-1.67f,-1.59f);
                Band("9a9d97",-1.59f,1.59f);
                Band("636d71",1.59f,1.67f);
                Band("a2a4a3slate",1.67f,2.95f);
                Band("707579",2.95f,3.19f);
                var near=b.Trim(p);
                near.Strip("707579",V(j,-2.95f),V(j,2.95f),.016f,.003f);
            }
            if(j%11==0&&j>12&&Mathf.Abs(j-theatreStation)>9){
                var pole=p-land*2.7f;
                if(b==null){Solid(pole,.205f,.205f,yaw);RegisterLamp(pole+land*.38f+Vector3.up*3.12f,5);}
                else{
                    b.Box(mullion,pole+Vector3.up*1.74f,P(.146f,3.46f,.146f),yaw);
                    b.Box(mullion,pole+land*.28f+Vector3.up*3.42f,P(.79f,.15f,.18f),yaw);
                    b.Box(bridgeAmber,pole+land*.39f+Vector3.up*3.334f,P(.52f,.034f,.122f),yaw);
                    b.Box("865337wood",pole+land*.074f+Vector3.up*1.85f,P(.016f,2.94f,.106f),yaw);
                }
            }
            float gap=500;
            for(int i=0;i<3;i++)gap=Mathf.Min(gap,Mathf.Abs(j-ShelterAt(i)));
            if(gap<7||j<21||Mathf.Abs(j-theatreStation)<11)continue;
            if(j%8==3){
                var tree=p-land*(4.66f+.32f*Mathf.Sin(j));
                Tree(b,tree,.95f+.24f*Mathf.Cos(j*.61f));
                if(b!=null)Hedge(b,b.Trim(p),p-land*4.36f,f,2.89f,.65f,.56f);
            }
            if(j%12==4&&j<400){
                var q=p-land*(10.18f+2.64f*Mathf.Cos(j*.57f));
                Tree(b,q,1.12f+.23f*Mathf.Cos(j*.33f));
            }
        }
    }
}
