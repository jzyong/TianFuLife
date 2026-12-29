using System.Collections.Generic;
using UnityEngine;
public partial class Chengdu {
    readonly List<Vector3[]> financeOutlines=new();
    // Separate CCW rings surveyed at ground level. The two-storey entrance
    // occupies the first ten metres. Elevations above that are interpolated.
    IEnumerable<int> FinanceTower(Batch b,Vector3[] edge,bool north){
        // Unity outward normals require clockwise order in the XZ plane.
        System.Array.Reverse(edge);
        int n=edge.Length-1;
        Vector3 centre=Vector3.zero,up=Vector3.up;
        float length=0;
        for(int i=0;i<n;i++){
            var v=edge[i+1]-edge[i];
            centre+=edge[i];length+=v.magnitude;
            if(b==null)Solid(edge[i]+v*.5f,.72f,v.magnitude+.51f,Yaw(v));
        }
        centre/=n;
        if(b==null){
            financeOutlines.Add(edge);
            Solid(centre,21,21);
            yield break;
        }
        string skin=north?northSkin:southSkin;
        var trim=b.Trim(centre);
        float distance=0;
        float[] heights={10,16,36,65,103,140,170,192,208,215,218};
        float[] radius={1,1.015f,1.047f,1.076f,1.09f,1.08f,1.05f,1.014f,.975f,.955f,.941f};
        // Pin the screen origin to the east so a continuous image faces Jiaozi Avenue.
        int seam=0;
        for(int i=1;i<n;i++)if(edge[i].x>edge[seam].x)seam=i;
        for(int k=0;k<n;k++){
            if(k%6==0)yield return 0;
            int i=(k+seam)%n;
            var a=edge[i];var z=edge[i+1];var dir=z-a;float w=dir.magnitude;
            var f=dir/w;var outward=-Right(f);
            var normal=-Right(z-edge[(i+n-1)%n]);var next=-Right(edge[(i+2)%n]-a);
            Vector3 L(Vector3 p,float y,float scale)=>centre+(p-centre)*scale+up*y;
            void Band(string c,float y,float top,float scale,float end)=>
                b.Face(c,L(a,y,scale),L(z,y,scale),L(z,top,end),L(a,top,end));
            for(int j=0;j<heights.Length-1;j++){
                float y=heights[j],top=heights[j+1];
                b.Curtain(skin,L(a,y,radius[j]),L(z,y,radius[j]),L(z,top,radius[j+1]),L(a,top,radius[j+1]),
                    distance/length,(distance+w)/length,(y-10)/208,(top-10)/208,normal,next);
            }
            distance+=w;
            Band("bcc2c4metal",217.39f,218,.946f,.945f);
            Band(bridgeWhite,217.15f,217.39f,.946f,.947f);
            b.Face("596272",L(a,218,.944f),L(z,218,.944f),centre+up*218,centre+up*218);
            // Ring lobby, granite plinth, glazed reveals, edge fins and projecting soffit.
            Band("42535c",0,.5f,1,1);
            Band("213039",.5f,8.66f,1,1);
            Band("a48d62metal",8.66f,10,1,1);
            Band("b3ada0",7.2f,7.2f,1,1.146f);
            Band("46535a",7.2f,7.65f,1.146f,1.146f);
            Band(bridgeAmber,7.47f,7.57f,1.15f,1.15f);
            Band("717d81",7.65f,7.65f,1.146f,1);
            float yaw=Yaw(f);
            trim.Box("c5bca9stone",a+up*4.36f+outward*.08f,P(.65f,8.7f,.49f),yaw);
            for(int t=0;t<3;t++){
                var p=Vector3.Lerp(a,z,(t+.5f)/3)+outward*.08f;
                trim.Box("88959bmetal",p+up*3.65f,P(.081f,7.28f,.043f),yaw);
                trim.Box("afae9emetal",p+up*4.51f,P(.09f,.092f,w*.34f),yaw);
                trim.Box("b29257metal",p+up*3.18f,P(.1f,.083f,w*.34f),yaw);
                if(t==1)trim.Box(bridgeWhite,p+up*7.15f+outward*.79f,P(.28f,.049f,.41f),yaw);
            }
            for(int row=0;row<2;row++){
                var p=a+dir*.5f+outward*.17f;
                if(Mathf.Abs(outward.z)>.85f&&outward.z*(north?-1:1)>0){
                    trim.Box("ddba73metal",p+f*(row==0?-.18f:.18f)+up*1.46f,P(.082f,1.72f,.061f),yaw);
                }
            }
        }
    }

    void JiaoziCourt(Batch b){
        // The curb bay and drive aisle remain outside the raised promenade.
        if(b==null)walkOnly.Add(new Hull(XZ(-3233,10024),0,48,19));
        else{
            b.Strip("a2a4a3slate",XZ(-3284,10024),XZ(-3190,10024),113,.026f);
            b.Strip("dfded4",XZ(-3293,10024),XZ(-3284,10024),6.4f,.024f);
            for(int j=-13;j<=13;j++){
                float z=10024+j*4.2f;
                b.Strip("606972",XZ(-3284,z),XZ(-3190,z),.083f,.031f);
            }
            for(int j=0;j<23;j++){
                float x=-3283+4.2f*j;
                b.Strip("606972",XZ(x,9967.5f),XZ(x,10080.5f),.083f,.032f);
            }
            b.Strip("a2a4a3slate",XZ(-3284,10024),XZ(-3141,10024),11.3f,.034f);
            for(int j=0;j<32;j++){
                float x=-3283+j*4.5f;
                b.Strip("506375",XZ(x,10018.38f),XZ(x,10029.62f),.094f,.042f);
            }
            for(int k=-1;k<=1;k+=2){
                float z=10024+5.26f*k;
                b.Strip("46535a",XZ(-3284,z),XZ(-3141,z),.41f,.044f);
                b.Strip(bridgeAmber,XZ(-3284,z),XZ(-3141,z),.055f,.049f);
            }
        }
        if(b!=null){
            // Cap the openings between paired OSM carriageways. The three
            // quads share vertices so no two layers of asphalt compete.
            void Cap(float left,float right,float south,float north,float height,string key){
                var a=P(left,height,south);var z=P(right,height,north);
                b.Face(key,a,P(left,height,north),z,P(right,height,south));
            }
            Cap(-3317.3f,-3298.78f,10003.38f,10042.54f,.035f,"414650");
            Cap(-3323,-3317.3f,10009.94f,10031.54f,.035f,"414650");
            // Flush pedestrian landings between the raised footway and crossing.
            Cap(-3327,-3317.3f,10006.12f,10009.94f,.036f,"a2a4a3slate");
            Cap(-3327,-3317.3f,10031.54f,10035.34f,.036f,"a2a4a3slate");
            Cap(-3320.38f,-3317.3f,10035.34f,10045,.036f,"a2a4a3slate");
            Cap(-3320.38f,-3317.3f,9997.5f,10006.12f,.036f,"a2a4a3slate");
            Cap(-3298.78f,-3294.08f,10000.6f,10012.31f,.036f,"a2a4a3slate");
            Cap(-3298.78f,-3294.08f,10030.9f,10044.8f,.036f,"a2a4a3slate");
            for(int k=-1;k<=1;k+=2){
                float z=k>0?10032.08f:10009.4f;
                b.Strip("c6a66c",XZ(-3322.34f,z),XZ(-3318.54f,z),.49f,.046f);
            }
            // Three pedestrian approaches to the T-junction. Stop bars only
            // on incoming carriageways. Clear the full painted area first.
            void Zebra(Vector3 centre,Vector3 toward,float width,float stop,bool divided){
                var right=Right(toward);
                int stripes=Mathf.FloorToInt(width/.92f);
                for(int i=0;i<stripes;i++){
                    var p=centre+right*((i-.5f*(stripes-1))*.92f);
                    b.RoadPaint("eeeee5",p-toward*1.92f,p+toward*1.92f,.46f,.052f);
                }
                if(divided){
                    // Opposite one-way carriageways, with the second stop line facing south.
                    for(int dir=-1;dir<=1;dir+=2){
                        var line=centre-toward*(3.08f*dir)+right*(5.73f*dir);
                        b.RoadPaint("eeeee5",line-right*stop*.5f,line+right*stop*.5f,.38f,.052f);
                    }
                    return;
                }
                var at=centre-toward*3.08f+right*(width*.25f);
                b.RoadPaint("eeeee5",at-right*stop*.5f,at+right*stop*.5f,.38f,.052f);
            }
            foreach(var crossing in financeZebras)
                Zebra(crossing.centre,crossing.axis,crossing.span,crossing.stop,crossing.centre.x< -3400);
            Cap(-3491.75f,-3474.25f,10000,10006.46f,.035f,"414650");
            Cap(-3495.2f,-3491.75f,10000,10006.46f,.036f,"a2a4a3slate");
            Cap(-3474.25f,-3470.6f,10000,10006.46f,.036f,"a2a4a3slate");
        }
        FinancePlaza(b);
        for(int k=-1;k<=1;k+=2)for(int j=0;j<8;j++){
            var p=XZ(-3215+j*9.17f,10024+7.65f*k);
            if(b==null){
                lowFurniture.Add(new Hull(p,0,3.83f,1.46f));
                walkOnly.Add(new Hull(p,0,3.83f,1.46f));
                RegisterLamp(p+P(3.6f,3.77f,-1.8f*k),1);
                Solid(p+P(3.6f,0,-1.8f*k),.22f,.22f);
            }else{
                b.Box("59646a",p+P(0,.24f,0),P(7.66f,.48f,2.92f));
                b.Box("dfded4",p+P(0,.49f,0),P(7.7f,.088f,2.96f));
                b.Box("728459",p+P(0,.55f,0),P(7.32f,.08f,2.59f));
                b.Box(bridgeAmber,p+P(0,.19f,-1.48f*k),P(7.21f,.063f,.06f));
                var lamp=p+P(3.6f,0,-1.8f*k);
                b.Box("28313a",lamp+P(0,2,0),P(.154f,4,.154f));
                b.Box(bridgeWhite,lamp+P(0,4.49f,0),P(.116f,1.02f,.116f));
                b.Box("28313a",lamp+P(0,5.05f,0),P(.195f,.14f,.195f));
            }
            if(b!=null)Hedge(b,b.Trim(p),p+P(0,.56f,0),Vector3.right,7.15f,1.05f,.44f);
            Tree(b,p+P(0,.53f,0),1.06f+.07f*Mathf.Sin(j));
        }
    }
    void FinancePlaza(Batch b){
        for(int side=-1;side<=1;side+=2){
            var seat=financeSeats[(side+1)/2]=new Hull(P(-3144,.04f,10024+3.25f*side),-90,1.31f,.35f);
            if(b==null){
                lowFurniture.Add(seat);walkOnly.Add(seat);
                RegisterLamp(seat.p+P(-.88f,2.71f,0),2);
            }else{
                for(int j=0;j<7;j++)b.Box("865337wood",seat.p+P(.24f-j*.086f,.403f,0),P(.078f,.049f,2.62f));
                for(int j=0;j<4;j++)b.Box("97623ewood",seat.p+P(.3f+j*.021f,.546f+j*.094f,0),P(.046f,.077f,2.62f));
                for(int j=-1;j<=1;j+=2){
                    b.Box("354044",seat.p+P(0,.19f,j),P(.4f,.38f,.13f));
                    b.Box("354044",seat.p+P(.4f,.46f,j),P(.088f,.92f,.084f));
                }
            }
            for(int j=0;j<3;j++){
                var bed=XZ(-3139,10024+side*(3.05f+6.25f*j));
                if(b==null){
                    lowFurniture.Add(new Hull(bed,0,1.44f,2.99f));
                    walkOnly.Add(new Hull(bed,0,1.44f,2.99f));
                    RegisterLamp(bed+P(-.34f,1.22f,.31f),5);
                }else{
                    b.Box("636d71",bed+P(0,.16f,0),P(2.88f,.32f,5.98f));
                    b.Box(bridgeAmber,bed+P(-1.45f,.23f,0),P(.04f,.04f,5.94f));
                    Hedge(b,b.Trim(bed),bed+P(0,.33f,0),Vector3.forward,5.9f,1.33f,.67f);
                }
                Tree(b,bed+P(0,.33f,0),1.16f);
            }
            var monolith=XZ(-3279,10024+side*6.85f);
            if(b==null){
                Solid(monolith,.95f,5.1f);
                RegisterLamp(monolith+P(-1.57f,3,0),5);
            }else{
                b.Box("2c383f",monolith+P(0,1.12f,0),P(.88f,2.24f,5.1f));
                b.Box("c9a877metal",monolith+P(0,2.26f,0),P(.97f,.053f,5.18f));
                Inscription(b,"天府双塔",monolith+P(-.46f,1.45f,.74f),.71f,Vector3.back,bridgeWhite);
                Inscription(b,"TIANFU",monolith+P(-.46f,.71f,.73f),.45f,Vector3.back,bridgeWhite);
                Inscription(b,side==1?"北塔":"南塔",monolith+P(-.46f,1.15f,-1.51f),.71f,Vector3.back,bridgeAmber);
            }
            for(int i=0;i<4;i++){
                var x=XZ(-3279,10024+side*(15+i*11));
                if(b==null){
                    lowFurniture.Add(new Hull(x,0,1.92f,4.5f));walkOnly.Add(new Hull(x,0,1.92f,4.5f));
                    RegisterLamp(x+P(0,1.6f,1.8f),2);
                }else{
                    b.Box("636d71",x+P(0,.19f,0),P(3.86f,.38f,9));
                    b.Box(bridgeAmber,x+P(0,.25f,0),P(3.88f,.063f,9.03f));
                    var trim=b.Trim(x);
                    Hedge(b,trim,x+P(0,.37f,0),Vector3.forward,8.81f,1.85f,.42f);
                    for(int k=-1;k<=1;k+=2)Planting(trim,x+P(-1.28f,.74f,k*2f),Vector3.forward,19,.84f);
                }
                Tree(b,x+P(0,.41f,0),1.07f);
            }
        }
    }
    // Six mapped petals. The height of no. 4 is used as an estimate for
    // the five offices without floor counts. Reuse one curtain-wall atlas.
    const string petalSkin="3d6475petal";
    readonly List<Vector3[]> petalOutlines=new();
    IEnumerable<int> FinanceWing(Batch b,Vector3[] ring,bool ccw){
        if(ccw)System.Array.Reverse(ring);
        float length=0;
        Vector3 core=Vector3.zero,up=Vector3.up;
        int n=ring.Length-1;
        for(int i=0;i<n;i++){
            var v=ring[i+1]-ring[i];
            if(b==null)Solid(ring[i]+v*.5f,.55f,v.magnitude+.28f,Yaw(v));
            length+=v.magnitude;core+=ring[i];
        }
        if(b==null){petalOutlines.Add(ring);yield break;}
        core/=n;
        const float top=64.9f;
        float start=0;
        for(int i=0;i<n;i++){
            if(i%7==0)yield return 0;
            var a=ring[i];var z=ring[i+1];var dir=z-a;
            var mid=(a+z)*.5f;
            var normal=-Right(dir);
            var l=Vector3.Lerp(a,core,.058f);var r=Vector3.Lerp(z,core,.058f);
            float bottom=6.2f;
            float w=dir.magnitude;
            var trim=b.Trim(mid);
            b.Face("213039",a,z,z+up*bottom,a+up*bottom);
            trim.Box("dfded4",a+up*3.13f,P(.48f,6.23f,.57f),Yaw(dir));
            for(int j=0;j<3;j++){
                var u=Vector3.Lerp(a,l,j*.5f);var v=Vector3.Lerp(z,r,j*.5f);
                float y=j==0?bottom:j==1?43:top;
                if(j>0){
                    var q=Vector3.Lerp(a,l,(j-1)*.5f);var t=Vector3.Lerp(z,r,(j-1)*.5f);
                    float h=j==1?bottom:43;
                    b.Curtain(petalSkin,q+up*h,t+up*h,v+up*y,u+up*y,
                        start/length,(start+w)/length,(h-bottom)/(top-bottom),(y-bottom)/(top-bottom),normal,normal);
                }
                var off=normal*.05f;
                b.Face(j==0?bridgeAmber:"c3ccd1metal",u+up*(y-.21f)+off,v+up*(y-.21f)+off,v+up*y+off,u+up*y+off);
            }
            b.Face("6f7d83",l+up*top,r+up*top,core+up*top,core+up*top);
            start+=w;
        }
    }
}
