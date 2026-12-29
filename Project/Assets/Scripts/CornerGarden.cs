using UnityEngine;

public partial class Chengdu {
    // Local origin under the middle of the seat. +Z looks across the street.
    readonly Grid lowFurniture=new Grid();
    readonly Hull[] restStops=new Hull[4];
    readonly Hull[] gardenSeats=new Hull[4];
    readonly Hull[] financeSeats=new Hull[4];
    int financeSeatStart=>restStops.Length+gardenSeats.Length;
    int strandSeatStart=>financeSeatStart+financeSeats.Length;
    int waterfrontStart=>strandSeatStart+riverSeats.Length;
    int terraceStart=>waterfrontStart+watersideSeats.Length;
    Hull SeatAt(int i)=>i>=terraceStart?rooftop.seats[i-terraceStart]:i<restStops.Length?restStops[i]:i<financeSeatStart?gardenSeats[i-restStops.Length]:i<strandSeatStart?financeSeats[i-financeSeatStart]:i<waterfrontStart?riverSeats[i-strandSeatStart]:watersideSeats[i-waterfrontStart];
    int NearbyBench(){
        if(footBelow||park)return -1;
        bool garden=(foot-playOrigin).sqrMagnitude<34*34;
        bool plaza=AtMallBench(foot)||ReadingDeck(foot)||Flat(foot-financeSeats[0].p).sqrMagnitude<12*12&&foot.z>9800;
        bool strand=Flat(foot-reedOrigin).sqrMagnitude<12*12&&foot.y<.18f;
        bool quay=foot.z>7440&&foot.z<7820&&foot.x< -1490&&foot.x> -1810&&foot.y<.18f;
        if(rooftop==null&&!quay&&!strand&&!garden&&!plaza&&(foot-Interchange).sqrMagnitude>49*49)return -1;
        var seats=rooftop!=null?rooftop.seats:quay?watersideSeats:strand?riverSeats:plaza?financeSeats:garden?gardenSeats:restStops;
        for(int i=0;i<seats.Length;i++){
            var seat=seats[i];
            bool Close(Vector3 p,float x,float z){
                var v=p-seat.p;
                float along=Vector3.Dot(v,seat.f);
                return along>.41f&&along<z&&Mathf.Abs(Vector3.Dot(v,seat.r))<x;
            }
            if(Close(foot,1.3f,2.13f)&&Close(partner,1.82f,3.35f))return i+(rooftop!=null?terraceStart:quay?waterfrontStart:strand?strandSeatStart:plaza?financeSeatStart:garden?restStops.Length:0);
        }
        return -1;
    }
    void CornerGardens(){
        for(int i=0;i<4;i++){
            var l=mouths[i];
            var p=l.At(i==1?1.13f:i==3?.39f:3.26f,i==1?6.45f:7.55f)+Vector3.up*.132f;
            float yaw=Yaw(-l.n);
            var seat=restStops[i]=new Hull(p,yaw,1.32f,.355f);
            var f=seat.f;var r=seat.r;
            var b=new Batch();var trim=b.Trim(p);
            Vector3 V(float x,float y,float z)=>p+r*x+f*z+Vector3.up*y;
            void Box(string id,float x,float y,float z,float w,float h,float d)=>
                b.Box(id,V(x,y,z),P(w,h,d),yaw);
            void Detail(string id,float x,float y,float z,float w,float h,float d)=>
                trim.Box(id,V(x,y,z),P(w,h,d),yaw);
            float front=i==1?3.47f:4.69f;
            Box("a2a4a3slate",0,-.078f,(front-1.85f)/2,7.48f,.156f,front+1.85f);
            paving.Add(new Hull(V(0,0,(front-1.85f)/2),yaw,3.74f,(front+1.85f)/2));
            walkOnly.Add(new Hull(V(0,0,(front-1.85f)/2),yaw,3.68f,(front+1.65f)/2));
            // Hardwood seat and back slats, recessed supports and steel footings.
            for(int j=0;j<7;j++)Box(j%3==1?"97623ewood":"865337wood",0,.401f,j*.086f-.238f,2.65f,.046f,.078f);
            for(int j=0;j<4;j++)Box("865337wood",0,.541f+j*.097f,-.307f-j*.018f,2.65f,.079f,.045f);
            lowFurniture.Add(new Hull(p,yaw,1.29f,.3285f));
            for(int k=-1;k<=1;k+=2){
                Box("354044",k*1.018f,.184f,.006f,.09f,.372f,.41f);
                Box("354044",k*1.018f,.46f,-.386f,.065f,.902f,.082f);
                Detail("414a50",k*1.018f,.02f,0,.28f,.041f,.53f);
                for(int j=0;j<7;j++)Detail("b3b4b4metal",k*1.018f,.427f,j*.086f-.238f,.013f,.006f,.014f);
                if(i==1)continue; // Narrow apron between the B2 air intake and the crossing.
                // Layered low flowering beds with two gaps in the facing kerb.
                Box("747b79",k*2.84f,.066f,1.51f,1.83f,.19f,5.58f);
                Box("3f352e",k*2.84f,.173f,1.51f,1.64f,.033f,5.4f);
                for(int h=0;h<3;h++){
                    Box("a2a4a3slate",k*1.973f,.18f,-.55f+2*h,.126f,.18f,1.49f);
                    Hedge(b,trim,V(k*3.14f,.192f,h*1.81f-.268f),f,1.86f,.48f,.52f-h*.12f);
                    Planting(trim,V(k*2.48f,.2f,h*1.81f-1.12f),f,13,.91f);
                }
                lowFurniture.Add(new Hull(V(k*2.84f,0,1.51f),yaw,.88f,2.735f));
                Box("354044",k*1.76f,.274f,3.96f,.123f,.55f,.123f);
                Box("f6efce!",k*1.76f,.493f,3.96f,.128f,.063f,.128f);
                Solid(V(k*1.76f,0,3.96f),.15f,.15f,yaw);
                RegisterLamp(V(k*1.76f,.63f,3.96f),2);
            }
            // Side screens stay below eye level at the corners.
            Hedge(b,trim,V(0,.005f,-1.37f),r,4.01f,.513f,.864f);
            Solid(V(0,0,-1.37f),3.96f,.94f,yaw);
            for(int k=-1;k<=1;k++){
                var point=V(k*4.45f,-.132f,-3.1f-Mathf.Abs(k)*1.46f);
                if(!solids.Hits(new Hull(point,0,.7f,.7f)))Tree(b,point,k==0?1.17f:.81f);
            }
            // Alternate open and shaded seats to preserve long sightlines.
            if(i==0||i==2){
                for(int k=-1;k<=1;k+=2){
                    Box("3f494d",k*1.65f,1.453f,-.58f,.135f,2.91f,.17f);
                    Box("3f494d",k*1.65f,2.93f,.284f,.113f,.138f,2.58f);
                    Solid(V(k*1.65f,0,-.58f),.132f,.167f,yaw);
                }
                for(int j=0;j<14;j++)
                    Box(j%4==1?"97623ewood":"805437wood",0,3.036f,-.99f+.197f*j,4.11f,.122f,.134f);
                Box("f6efce!",0,2.946f,.19f,2.88f,.028f,.039f);
                RegisterLamp(V(0,2.78f,.19f),5);
            }
            courtyard.AddRange(b.trees);
            b.Bake(this,"万安 · 街角花园 "+i,city);
        }
    }
}
