using UnityEngine;
public partial class Chengdu {
    // Small street props are merged into the station's distance-culled detail cell.
    void StationFurniture(Portal a,Batch mass,Batch trim){
        int side=a.street;
        var forward=a.q*Vector3.forward;
        var axis=a.q*Vector3.right;
        void Box(string c,float x,float y,float z,float w,float h,float d)=>
            trim.Box(c,a.At(x,y,z),P(w,h,d),a.yaw);
        // Planting along the garden side, leaving the through path open.
        for(int j=0;j<3;j++){
            float z=-4.65f+j*4.41f,x=-4.76f*side;
            Solid(a.At(x,0,z),1.24f,4.18f,a.yaw);
            mass.Box("707579",a.At(x,.351f,z),P(1.24f,.442f,4.18f),a.yaw);
            Box("b1b2ab",x,.574f,z,1.34f,.082f,4.27f);
            Box("4c453d",x,.619f,z,.99f,.033f,3.97f);
            var root=a.At(x,.64f,z);
            Hedge(mass,trim,root,forward,3.69f,.48f,.44f);
            if(j!=1){
                RailTube(mass,root,root+Vector3.up*2.5f,.093f,"695845");
                for(int k=0;k<25;k++){
                    float t=k*2.4f,dy=k*.062f;
                    var outwards=axis*Mathf.Sin(t)+forward*Mathf.Cos(t);
                    var tip=root+Vector3.up*(2.12f+dy)+outwards*(.9f-.26f*dy);
                    if(k%4==0)RailTube(trim,root+Vector3.up*1.71f,tip,.039f,"695845");
                    trim.Spray(k%3==0?"89a267spray":"739447spray",tip,Right(outwards)*.88f,Vector3.up*.75f,outwards);
                }
            }
        }
        // Keep the stands clear of the independent sign pole and the blind path.
        Solid(a.At(side*4.46f,0,-1.69f),1.87f,4.68f,a.yaw);
        for(int j=-1;j<=1;j+=2){
            Box("eeeee5",side*4.46f+j*.996f,.143f,-1.69f,.049f,.009f,4.91f);
            Box("eeeee5",side*4.46f,.143f,-1.69f+j*2.45f,2.03f,.009f,.047f);
        }
        for(int j=0;j<6;j++){
            if(j==2||a.code=="C1"&&j==4)continue;
            float z=-3.57f+j*.742f;
            var center=a.At(side*(4.43f+.086f*Mathf.Sin(z)),PlazaY,z);
            var q=Q(a.yaw+side*90+7*Mathf.Sin(3*z));
            SharedCycle(trim,center,q,j<3?"dba942":"2ba9ac");
        }
        // Seat faces the pavement, with a narrow backrest and granite end blocks.
        Solid(a.At(side*4.24f,0,4.56f),.77f,2.5f,a.yaw);
        for(int j=-1;j<=1;j+=2)Box("707579",side*4.24f,.37f,4.56f+j*1.11f,.73f,.455f,.23f);
        for(int j=-2;j<=2;j++){
            Box("986445",side*4.26f+j*.129f,.6f,4.56f,.115f,.07f,2.53f);
            Box("986445",side*3.941f,.929f+j*.094f,4.56f,.074f,.08f,2.53f);
        }
        for(int j=-1;j<=1;j+=2)Box("414a50",side*3.881f,.84f,4.56f+j*.91f,.063f,.665f,.056f);
    }
    static void SharedCycle(Batch b,Vector3 o,Quaternion q,string paint){
        const string tyre="252d33",rim="9fa8a8metal";
        Vector3 V(float z,float y,float x=0)=>o+q*P(x,y,z);
        void Link(Vector3 a,Vector3 c,float w,string id)=>RailTube(b,a,c,w,id);
        var head=V(.415f,.72f);var crank=V(-.046f,.314f);var seat=V(-.168f,.824f);
        Link(seat,crank,.028f,paint);Link(crank,head,.04f,paint);Link(V(-.111f,.537f),head,.027f,paint);
        Link(V(.535f,.31f),V(.335f,1.026f),.025f,paint);
        Link(V(.34f,1.018f,-.256f),V(.34f,1.018f,.256f),.018f,rim);
        float yaw=Yaw(q*Vector3.forward);
        b.Box(tyre,seat,P(.18f,.065f,.247f),yaw);
        b.Box("e8e5ca",V(.47f,.816f),P(.093f,.061f,.075f),yaw);
        for(int side=-1;side<=1;side+=2){
            Link(V(.34f,1.018f,side*.238f),V(.215f,1.024f,side*.236f),.022f,tyre);
            Link(V(-.535f,.313f,side*.054f),crank,.018f,paint);
            Link(V(-.535f,.313f,side*.054f),V(-.137f,.68f),.016f,paint);
            b.Box(tyre,V(-.04f,.314f+side*.106f,side*.117f),P(.11f,.03f,.073f),yaw);
            var hub=V(side*.535f,.312f);
            Vector3 Radial(int i,float radius)=>hub+q*P(0,Mathf.Sin(i*Mathf.PI/10),Mathf.Cos(i*Mathf.PI/10))*radius;
            for(int k=0;k<20;k++){
                var a=Radial(k,.285f);var t=Radial(k+1,.285f);
                Link(a,t,.027f,tyre);
                if(k%2==0)Link(hub,a,.004f,rim);
            }
            Link(hub+q*Vector3.right*.054f,hub-q*Vector3.right*.054f,.051f,paint);
            for(int k=0;k<3;k++){
                Link(V(.44f,.848f+k*.067f,side*.154f),V(.69f,.848f+k*.067f,side*.154f),.01f,tyre);
                if(side>0)Link(V(.69f,.848f+k*.067f,-.154f),V(.69f,.848f+k*.067f,.154f),.009f,tyre);
                Link(V(.443f+.121f*k,.848f,side*.154f),V(.443f+.121f*k,.983f,side*.154f),.009f,tyre);
            }
        }
    }
}
