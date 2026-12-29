using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    // Three secondary accesses published for the crossing. Sweep, radius and
    // direction are fitted to the available space, not survey measurements.
    const int SpiralSteps=36;
    const float CoilRadius=3.32f,CoilHalf=1.35f,CoilStart=60.3f;
    const float CoilStep=1.5f*Mathf.PI/SpiralSteps;
    static int CoilSide(int k)=>k==0?1:-1;
    readonly struct Spiral {
        public readonly Vector3 outward,across;
        public Vector3 centre=>RingCentre+outward*CoilStart+across*CoilRadius;
        public readonly float top;
        public Spiral(int k){
            int side=CoilSide(k);
            float angle=(k*64+32+8*side)*RingArc;
            outward=RingRay(angle);across=-side*Right(outward);
            top=RingLevel(angle);
        }
        public Vector3 Landing(float x,float z,float y=0)=>RingCentre+outward*z+across*x+Vector3.up*y;
        public float Height(float i)=>Mathf.Lerp(top,.04f,i/SpiralSteps);
        public Vector3 Tread(float i,float edge=0,float y=0){
            float a=i*CoilStep;
            return centre+(outward*Mathf.Sin(a)-across*Mathf.Cos(a))*(CoilRadius+edge)+Vector3.up*y;
        }
        public bool Surface(Vector3 point,out float height,out float offset,out bool exit){
            var v=Flat(point-centre);
            float x=Vector3.Dot(v,across),z=Vector3.Dot(v,outward);
            height=0;offset=0;exit=false;
            if(x<0&&z<0){
                // The level upper landing passes over the bottom exit. At
                // street level its shadow must never lift a pedestrian.
                if(z>=54.43f-CoilStart){
                    height=top;offset=Mathf.Abs(x+CoilRadius);
                }
                exit=x> -1&&Mathf.Abs(z+CoilRadius)<CoilHalf-.30f;
                return height>0;
            }
            offset=Mathf.Abs(v.magnitude-CoilRadius);
            if(offset>CoilHalf+.24f)return false;
            float a=Mathf.Atan2(z,-x);
            if(a<0)a+=Mathf.PI*2;
            height=Height(Mathf.Min(SpiralSteps-1,Mathf.Floor(a/CoilStep)));
            return true;
        }
    }
    static readonly Spiral[] spirals={new Spiral(0),new Spiral(1),default,new Spiral(3)};
    static bool CoilSurface(int k,Vector3 p,out float height,out float offset,out bool exit){
        height=offset=0;exit=false;
        if(k==2||Flat(p-spirals[k].centre).sqrMagnitude>71)return false;
        return spirals[k].Surface(p,out height,out offset,out exit);
    }
    IEnumerable<int> BuildSpiral(Batch b,int k){
        var c=spirals[k];var up=Vector3.up;
        if(b==null){
            Solid(c.centre,1.12f,1.12f,Yaw(c.outward));
            for(int j=20;j<SpiralSteps;j++){
                Vector3 a=c.Tread(j),z=c.Tread(j+1);
                var blocker=new Hull((a+z)*.5f,Yaw(z-a),CoilHalf,(a-z).magnitude*.71f);
                walkOnly.Add(blocker);
                // The foot box extends past the last tread. Stop the
                // pedestrian hull short of its nose, keeping both rails solid.
                if(j<SpiralSteps-2)lowFurniture.Add(blocker);
                if(j==SpiralSteps-2)
                    lowFurniture.Add(new Hull(c.Tread(j+.24f),Yaw(z-a),CoilHalf,.14f));
                if(j==SpiralSteps-1)for(int sign=-1;sign<=1;sign+=2)
                    lowFurniture.Add(new Hull(c.Tread(j+.58f,sign*CoilHalf),Yaw(z-a),.065f,.28f));
            }
            for(int j=5;j<SpiralSteps;j+=13)RegisterLamp(c.Tread(j,-1,c.Height(j)+1.54f),6);
            yield break;
        }
        var shell=b.Section(c.centre);var trim=b.Trim(c.centre);
        float yaw=Yaw(c.outward);
        const string ivory="dfd9ca",bronze="b69768metal",coral="bf4632Ring";
        Vector3 Landing(float x,float z,float h)=>c.Landing(x,z,c.top+h);
        shell.Box("a2a4a3slate",Landing(0,(54.9f+CoilStart)*.5f,-.16f),P(2*CoilHalf,.32f,CoilStart-54.9f),yaw);
        for(int j=0;j<6;j++)trim.Box(bronze,Landing(0,55.3f+j*.875f,.005f),P(2.68f,.01f,.029f),yaw);
        for(int sign=-1;sign<=1;sign+=2){
            float x=sign*CoilHalf;
            for(int j=0;j<5;j++){
                float z=Mathf.Lerp(54.96f,CoilStart,j/5f),w=Mathf.Lerp(54.96f,CoilStart,(j+1)/5f);
                TwoFaces(trim,"6290a1shopglass",Landing(x,z,.1f),Landing(x,w,.1f),Landing(x,w,1.14f),Landing(x,z,1.14f));
                trim.Box("63504cmetal",Landing(x,z,.59f),P(.055f,1.18f,.064f),yaw);
            }
            RailTube(shell,Landing(x,54.94f,1.18f),Landing(x,CoilStart,1.18f),.049f,bronze);
            shell.Box(coral,Landing(x,57.62f,-.12f),P(.08f,.45f,5.36f),yaw);
            shell.Box(bridgeAmber,Landing(x,57.62f,.09f),P(.086f,.04f,5.36f),yaw);
        }
        // Radial support ribs run into a tapered mast. No stacked cylinders
        // or individual game objects per step.
        for(int j=0;j<24;j++){
            Vector3 Core(int n,float radius,float y)=>c.centre+RingRay(n*Mathf.PI/12)*radius+up*y;
            TwoFaces(shell,"bf4632",Core(j,.58f,0),Core(j+1,.58f,0),Core(j+1,.41f,c.top),Core(j,.41f,c.top));
            shell.Face(ivory,Core(j,.41f,c.top),Core(j+1,.41f,c.top),Core(j+1,.005f,c.top),Core(j,.005f,c.top));
        }
        for(int i=0;i<SpiralSteps;i++){
            float h=c.Height(i),next=c.Height(i+1);
            Vector3 A(float x,float y)=>c.Tread(i,x,h+y);
            Vector3 B(float x,float y)=>c.Tread(i+1,x,h+y);
            Vector3 End(float x,float y)=>c.Tread(i+1,x,next+y);
            TwoFaces(shell,"a2a4a3slate",A(-CoilHalf,0),A(CoilHalf,0),B(CoilHalf,0),B(-CoilHalf,0));
            TwoFaces(shell,ivory,B(-CoilHalf,0),B(CoilHalf,0),End(CoilHalf,0),End(-CoilHalf,0));
            TwoFaces(shell,ivory,A(-CoilHalf,-.34f),A(CoilHalf,-.34f),End(CoilHalf,-.34f),End(-CoilHalf,-.34f));
            var nose=c.Tread(i+.92f,0,h+.006f);
            trim.Box(i%3==2?bridgeAmber:bronze,nose,P(.047f,.01f,2*CoilHalf-.1f),Yaw(nose-c.centre));
            if(i%5==0&&i<31)RailTube(shell,c.centre+up*(h-.77f),A(-CoilHalf,-.22f),.131f,ivory);
            for(int sign=-1;sign<=1;sign+=2){
                float x=sign*CoilHalf;
                void Rim(string mat,float high,float low,float d){
                    float r=x+sign*d;
                    TwoFaces(shell,mat,A(r,high),End(r,high),End(r,low),A(r,low));
                }
                Rim(coral,.20f,-.34f,0);
                Rim(ivory,-.26f,-.34f,.012f);
                Rim(bridgeAmber,.19f,.14f,.012f);
                Rim("6290a1shopglass",1.13f,.20f,0);
                if(i%2==0)trim.Box("63504cmetal",A(x,.69f),P(.056f,1.02f,.057f),Yaw(A(x,0)-c.centre));
                RailTube(shell,A(x,1.18f),End(x,1.18f),.049f,bronze);
                if(i==SpiralSteps-1)trim.Box("63504cmetal",End(x,.6f),P(.058f,1.18f,.058f),yaw);
            }
            if(i%9==8)yield return 0;
        }
    }
}
