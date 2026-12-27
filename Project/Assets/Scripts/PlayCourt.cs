using UnityEngine;

public partial class Chengdu {
    // The shared landscape is inferred. Distances are in metres, along +X
    // from the west stair towards the east landing. The same spline drives
    // the stainless bed, coloured cheeks, rails and the rider's pelvis.
    // LocalGarden's static entrance offsets also use Pad(). Partial class
    // field initializers have no guaranteed order across files.
    static Vector3 playOrigin=>XZ(-22,57);
    const float matY=.074f,deckTop=1.194f,bedStart=.38f,bedEnd=3.18f;
    const string cedar="ae7547",teal="236f68",ivory="ffedcf",saffron="ec9938",dark="27333e";
    static Vector3 Pad(float x,float y,float z)=>playOrigin+P(x,y,z);
    static float BedLevel(float x){
        float u=Mathf.InverseLerp(bedStart,bedEnd,x);
        return Mathf.Lerp(deckTop,.286f,u*u*(3-2*u));
    }
    static float BedGrade(float x){
        float u=Mathf.InverseLerp(bedStart,bedEnd,x);
        return (deckTop-.286f)*6*u*(1-u)/(bedEnd-bedStart);
    }
    static void Tube(Batch b,string c,Vector3 a,Vector3 z,float radius,int n=10){
        var f=(z-a).normalized;
        var r=Vector3.Cross(f,Mathf.Abs(f.y)>.95f?Vector3.right:Vector3.up).normalized*radius;
        var u=Vector3.Cross(f,r);
        var prev=r;
        for(int i=1;i<=n;i++){
            float angle=2*Mathf.PI*i/n;
            var v=r*Mathf.Cos(angle)+u*Mathf.Sin(angle);
            b.Face(c,a+prev,a+v,z+v,z+prev);
            b.Face(c,z,z+prev,z+v,z);
            b.Face(c,a,a+v,a+prev,a);
            prev=v;
        }
    }
    void PlayCourt(Batch b){
        var trim=b.Trim(playOrigin);
        // Layered leaf cards break up the clipped hedge tops close to a walker.
        var seed=new System.Random(473);
        float Rand()=>(float)seed.NextDouble();
        void Fringe(Vector3 c,Vector3 along,float length,float height){
            for(int i=0;i<length*24;i++){
                float x=Rand()*2-1;
                var p=c+along*(length*(Rand()-.5f))+Right(along)*x;
                var up=Vector3.up;var cross=Q(Rand()*360)*Vector3.right;
                float high=height*(1.13f-.44f*x*x)+.19f*Rand();
                trim.Spray(i%7==0?"89a267spray":"63855aspray",p+up*(high-.14f),cross*.275f,up*.274f+Right(cross)*.092f,up);
                if(i%5!=0)continue;
                var top=p+up*(high+.089f);
                for(int j=0;j<5;j++){
                    var f=Q(72*j)*cross*.063f;var r=Right(f)*.034f;
                    Top(trim,i%3==0?"f0c5c4":"c99094",top,top+f-r,top+f*1.49f+up*.056f,top+f+r);
                }
            }
        }
        walkOnly.Add(new Hull(playOrigin,0,7.81f,7.47f));
        walkOnly.Add(new Hull(teaCourt,0,5.08f,4.57f));
        RegisterLamp(Pad(1.03f,2.55f,-.16f),5);
        RegisterLamp(teaCourt+Vector3.up*2.91f,5);
        // The path continues through the open back of the pavilion.
        Vector3 prev=XZ(-25,36.46f);
        for(int k=1;k<=24;k++){
            float t=k/24f;
            var p=XZ(-25+3*t*t*(3-2*t),36.46f+14.8f*t);
            var half=Vector3.right*1.86f;var level=Vector3.up*.057f;
            b.Face("a2a4a3slate",prev-half+level,p-half+level,p+half+level,prev+half+level);
            for(int s=-1;s<=1;s+=2){
                var r=Vector3.right*1.86f*s;
                var edge=r+Vector3.up*.063f;
                var rim=Vector3.right*.064f;
                b.Face("c4ad86",prev+edge-rim,p+edge-rim,p+edge+rim,prev+edge+rim);
            }
            prev=p;
        }
        for(int k=0;k<2;k++){
            int s=k*2-1;
            gardenSeats[k]=new Hull(teaCourt+P(2.71f*s,.015f,0),-90*s,2.25f,.31f);
            for(int i=0;i<4;i++){
                float z=38.51f+i*3.34f;
                float edge=-25+3*Mathf.SmoothStep(0,1,(z-36.46f)/14.8f);
                var post=P(edge+2.43f*s,0,z);
                var border=post+P(1.54f*s,0,.08f);
                Hedge(b,trim,border,Vector3.forward,3.34f,1.05f,.71f+.07f*(i%2));
                Fringe(border,Vector3.forward,3.3f,.72f);
                Planting(trim,post+P(.7f*s,.04f,-1.5f),Vector3.forward,22,1.13f);
                b.Box(dark,post+Vector3.up*.336f,P(.146f,.67f,.146f));
                b.Box("ffedbc!",post+Vector3.up*.57f,P(.159f,.117f,.159f));
                Solid(post,.15f,.15f);
                if(i%2==k)RegisterLamp(post+Vector3.up*.68f,2);
            }
            for(int j=0;j<2;j++){
                var p=Pad(7.69f*s,0,-4.44f+j*8.35f);
                Tree(b,p,1.18f+j*.125f);
                Hedge(b,trim,p,Vector3.forward,5.59f,1.07f,.83f);Fringe(p,Vector3.forward,5.56f,.85f);
                Planting(trim,p+P(-.87f*s,.04f,-2.65f),Vector3.forward,39,.94f);
            }
            if(k==0)for(int j=0;j<3;j++)Tree(b,Pad(-6+j*6,.01f,8.28f),1.07f+j*.052f);
            var hedge=Pad(3.6f*s,0,7.13f);
            Hedge(b,trim,hedge,Vector3.right,7.13f,1.09f,.78f);Fringe(hedge,Vector3.right,7.13f,.78f);
            Planting(trim,hedge+P(-3.47f,.02f,-.81f),Vector3.right,48,1.1f);
            var seat=Pad(3.27f*s,.028f,5.41f);
            gardenSeats[k+2]=new Hull(seat,180,1.35f,.31f);
            lowFurniture.Add(gardenSeats[k+2]);
            for(int i=-1;i<=1;i+=2)b.Box(dark,seat+P(i, .21f,0),P(.126f,.43f,.52f));
            for(int i=0;i<6;i++){
                b.Box("d9b98fwood",seat+P(0,.434f,i*.097f-.25f),P(2.65f,.074f,.087f));
                if(i<4)b.Box("d9b98fwood",seat+P(0,.55f+i*.105f,.27f),P(2.65f,.087f,.059f));
            }
            for(int l=-1;l<=1;l+=2){
                var p=Pad(6.37f*s,0,4.49f*l);
                Tube(b,dark,p,p+Vector3.up*2.79f,.056f);
                Tube(b,"ffedbc!",p+Vector3.up*2.78f,p+Vector3.up*3.11f,.115f);
                Tube(b,dark,p+Vector3.up*3.11f,p+Vector3.up*3.165f,.19f);
                Solid(p,.21f,.21f);RegisterLamp(p+Vector3.up*2.85f,5);
            }
        }
        // Rounded EPDM play surface with an inlaid track and stepping stones.
        void Oval(string ink,float x,float z,float y,float w,float d,int n=48){
            var c=Pad(x,y,z);var p=c+Vector3.right*w;
            for(int i=1;i<=n;i++){
                float a=i*2*Mathf.PI/n;
                var q=c+XZ(Mathf.Cos(a)*w,Mathf.Sin(a)*d);
                b.Face(ink,c,q,p,c);p=q;
            }
        }
        Oval("cda979epdm",0,0,.061f,7.28f,6.76f,80);
        Oval("659f94epdm",0,0,.065f,6.91f,6.39f,80);
        Oval("ffedcfepdm",0,0,.068f,5.94f,5.2f,80);
        Oval("d87b4eepdm",0,0,.071f,5.82f,5.08f,80);
        Oval("edba69epdm",0,0,matY,4.76f,3.78f);
        for(int i=0;i<12;i++){
            float a=(i-5.5f)*.187f;
            Oval(i%2==0?ivory:teal,5.35f*Mathf.Sin(a),-4.44f*Mathf.Cos(a),.078f,.155f,.148f,16);
        }
        // Side-by-side solid guards, individual stair nosings and grab rails.
        lowFurniture.Add(new Hull(Pad(-1.06f,0,0),0,1.465f,.63f));
        lowFurniture.Add(new Hull(Pad(1.985f,0,0),0,1.61f,.54f));
        for(int i=0;i<7;i++){
            float x=-2.49f+(i+.5f)*.27f,h=matY+(i+1)*.16f;
            b.Box(cedar,Pad(x,h-.084f,0),P(.269f,.164f,1.08f));
            trim.Box(ivory,Pad(x-.104f,h+.002f,0),P(.041f,.006f,1.04f));
        }
        b.Box(cedar,Pad(-.11f,deckTop-.079f,0),P(.98f,.158f,1.11f));
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<=6;i++){
                float x=-2.355f+i*.27f,h=matY+.16f*(i+1);
                Tube(b,teal,Pad(x,.064f,.526f*s),Pad(x,h+.64f,.526f*s),.037f);
            }
            Tube(b,teal,Pad(-2.51f,.78f,.526f*s),Pad(-.611f,1.91f,.526f*s),.057f);
            Tube(b,teal,Pad(-2.55f,.09f,.526f*s),Pad(-.51f,1.3f,.526f*s),.086f);
            foreach(float x in new[]{-.58f,.355f}){
                Tube(b,teal,Pad(x,.069f,.565f*s),Pad(x,2.95f,.565f*s),.074f);
                Tube(b,saffron,Pad(x,.072f,.565f*s),Pad(x,.32f,.565f*s),.099f);
            }
            // Original panda motif facing both sides of the platform.
            void Button(string c,float x,float y,float z,float radius,float deep)=>
                Tube(b,c,Pad(x,y,(z-deep)*s),Pad(x,y,z*s),radius,24);
            Button(dark,-.384f,1.98f,.622f,.154f,.091f);
            Button(dark,.169f,1.98f,.622f,.154f,.091f);
            Button(ivory,-.11f,1.65f,.652f,.493f,.098f);
            Button(dark,-.11f,1.56f,.669f,.053f,.019f);
            for(int j=-1;j<=1;j+=2){
                Button(dark,-.11f+j*.19f,1.708f,.666f,.112f,.018f);
                Button(ivory,-.11f+j*.158f,1.74f,.673f,.025f,.01f);
                Button("d87b4e",-.11f+j*.27f,1.536f,.663f,.05f,.016f);
            }
            if(s==1)for(int i=0;i<10;i++){
                float z=(i-4.5f)*.173f;
                Tube(b,i%2==0?teal:"409380",Pad(-.94f,2.76f-.31f*Mathf.Abs(z),z),Pad(.79f,2.76f-.31f*Mathf.Abs(z),z),.096f);
            }
            Tube(b,"ffedbc!",Pad(.744f,2.586f,s*.25f),Pad(.75f,2.594f,s*.25f),.063f);
            Tube(b,ivory,Pad(1.21f,.07f,.35f*s),Pad(1.21f,BedLevel(1.21f),.35f*s),.066f);
            Tube(b,teal,Pad(3.27f,.06f,.36f*s),Pad(3.27f,.264f,.36f*s),.059f);
        }
        for(int j=0;j<48;j++){
            float x=bedStart+3.2f*j/48,z=bedStart+3.2f*(j+1)/48;
            Vector3 V(float at,float across,float dy)=>Pad(at,BedLevel(at)+dy,across);
            b.Face("d4dfdcmetal",V(x,-.42f,0),V(x,.42f,0),V(z,.42f,0),V(z,-.42f,0));
            b.Face(teal,V(x,-.5f,-.067f),V(z,-.5f,-.067f),V(z,.5f,-.067f),V(x,.5f,-.067f));
            for(int s=-1;s<=1;s+=2){
                float Lip(float a)=>.144f+.161f*Mathf.Clamp01(1-(a-.38f)/.92f)-.114f*Mathf.InverseLerp(3.12f,3.58f,a);
                var p=V(x,.458f*s,Lip(x));var q=V(z,.458f*s,Lip(z));
                Tube(b,saffron,p,q,.067f);
                foreach(int k in new[]{-1,1}){
                    float w=(.458f+k*.041f)*s;
                    var a=V(x,w,-.067f);var d=V(z,w,-.067f);
                    var l=V(x,w,Lip(x));var r=V(z,w,Lip(z));
                    if(s*k>0)b.Face(saffron,a,d,r,l);else b.Face(saffron,d,a,l,r);
                }
            }
        }
        b.Box(teal,Pad(3.577f,.252f,0),P(.014f,.067f,1));
    }
}
