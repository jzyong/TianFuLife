using UnityEngine;
using System.Linq;

public partial class Chengdu {
    // OSM way 1052591117. Its long lakeside edge is the local Z axis.
    // Architect's published plan 12 x 40 m. Eaves/sections below are inferred.
    static readonly Vector3 BookSouth=XZ(-1952.53f,-10882.30f), BookNorth=XZ(-1926.72f,-10849.89f);
    static readonly Vector3 BookOrigin=(BookSouth+BookNorth)*.5f;
    static readonly Vector3 BookAxis=(BookNorth-BookSouth).normalized;
    static Vector3 BookPoint(float x,float y,float z)=>BookOrigin+BookAxis*z+Right(BookAxis)*x+Vector3.up*y;
    static float Eave(float x,float z){
        float u=z/20f,t=x/12;
        float high=Mathf.Max(0,u),low=Mathf.Max(0,-u);
        return 3+13*high*high*(1-.64f*t)+4.5f*low*low*(1-.47f*t)+.39f*t*(1-t);
    }
    static Vector3 Sheet(float x,float z,float dy=0)=>BookPoint(x,Eave(x,z)+dy,z);
    void BookGarden(Batch b){
        // Estimated groves set back from the plaza, wetland and mapped paths.
        var random=new System.Random(13228253);
        float R()=>(float)random.NextDouble();
        for(int j=0;j<13;j++){
            float x=24+R()*64,z=-36+R()*138;
            for(int k=0;k<9;k++){
                var p=BookPoint(x+10*Mathf.Cos(k*2.4f)*R(),0,z+13*Mathf.Sin(k*2.4f)*R());
                float scale=.65f+R()*.85f;
                if(p.z< -10958||p.x> -1775||p.z> -10741)continue;
                Tree(b,p,scale);
            }
        }
        // A planted edge facing the landward elevation, clear of the entrance.
        for(int i=0;i<16;i++){
            var p=BookPoint(16+2.4f*Mathf.Sin(i*2.8f),0,3+i*3.85f);
            if(walkways.Hits(Foot(p)))continue;
            Tree(b,p,.73f+.25f*R());
        }
    }
    void Bookstore(Batch b){
        BookGarden(b);
        float yaw=Yaw(BookAxis);
        ReadingRoom(b);
        if(b==null)return;
        var detail=b.Trim(BookOrigin);
        void Box(string c,float x,float y,float z,float w,float h,float d)=>
            b.Box(c,BookPoint(x,y,z),P(w,h,d),yaw);
        void Rail(Batch batch,string c,Vector3 p,Vector3 q,Vector3 width,float h){
            var dy=Vector3.up*h;
            batch.Face(c,p-width,q-width,q+width,p+width);
            batch.Face(c,p+width,q+width,q+width-dy,p+width-dy);
            batch.Face(c,q-width,p-width,p-width-dy,q-width-dy);
            batch.Face(c,p+width-dy,q+width-dy,q-width-dy,p-width-dy);
        }
        // Zinc skin, thin dark fascia, and timber soffit on the underside.
        for(int j=0;j<80;j++){
            float z=-20+j*.5f,n=z+.5f;
            for(int k=0;k<12;k++){
                float x=k;
                b.Face("697b81metal",Sheet(x,z),Sheet(x,n),Sheet(x+1,n),Sheet(x+1,z));
                b.Face("b1875d",Sheet(x,z,-.26f),Sheet(x+1,z,-.26f),Sheet(x+1,n,-.26f),Sheet(x,n,-.26f));
                if(k==0||k==11){
                    float side=k==0?0:12;
                    Rail(b,"3c4749",Sheet(side,z,.02f),Sheet(side,n,.02f),Right(BookAxis)*.105f,.31f);
                }
                if(j==0||j==79){
                    float end=j==0?-20:20;
                    Rail(b,"495458",Sheet(x,end,.01f),Sheet(x+1,end,.01f),-BookAxis*.105f,.3f);
                }
            }
            for(int i=1;i<24;i++){
                float x=i*.5f;
                Rail(detail,"96a4a6metal",Sheet(x,z,.038f),Sheet(x,n,.038f),Right(BookAxis)*.013f,.044f);

            }
            // Dry side has a staggered, folded metal rainscreen.
            var left=BookPoint(12,0,z);var right=BookPoint(12,0,n);
            b.Face("566166",right,left,Sheet(12,z),Sheet(12,n));
            float height=Mathf.Min(Eave(12,z),Eave(12,n));
            for(int i=0;i*.38f+.44f<height;i++){
                float y=i*.38f,t=z+.25f;
                detail.Face((i+j)%3==0?"606e72metal":"718084metal",BookPoint(12.022f,y+.19f,z),
                    BookPoint(12.027f,y+.38f,t),BookPoint(12.022f,y+.19f,n),BookPoint(12.073f,y,t));
            }
        }
        for(int a=-1;a<=1;a+=2){
            int z=20*a;
            for(int j=0;j<12;j++){
                int x=a>0?j:12-j;
                bool door=a<0&&x>=5&&x<=8;
                float bottom=door?3.21f:0;
                b.Face("b1cad5shopglass",BookPoint(x,bottom,z),BookPoint(x+a,bottom,z),Sheet(x+a,z,-.23f),Sheet(x,z,-.23f));
                float h=Eave(x,z)-.23f;
                if(door&&x<8)continue;
                Box("434443",x,h*.5f,z,.064f,h,.14f);
                if(j%2==0)Box("c29662",x,h*.5f,z-a*.26f,.077f,h,.18f);
            }
        }
        Box("454b4a",6,3.25f,-20.06f,12,.14f,.18f);
        Box("363e43",6,3.23f,-21.46f,7,.12f,2.95f);
        Box("9a9d97",6,0,-21.65f,13,.078f,3.4f);
    }

    readonly Grid banks=new Grid(),decks=new Grid(),walkways=new Grid();
    Vector3[] bridgeRoute,plazaRoute;
    void ReadBookWalk(){
        foreach(var row in Rows("BookWalk")){
            var raw=row[2].Split(';');var path=raw.Select(Point).ToArray();
            if(row[0]=="A"){GetTile(path[0]).blocks.Add(new[]{"Plaza",row[2]});continue;}
            bool deck=row[0]=="D";
            if(deck)bridgeRoute=path;
            if(row[1]=="1322825317")plazaRoute=path;
            for(int k=1;k<path.Length;k++){
                var a=path[k-1];var z=path[k];var p=(a+z)*.5f;
                float length=(z-a).magnitude;
                walkways.Add(new Hull(p,Yaw(z-a),2.66f,length*.5f+1));
                if(deck)decks.Add(new Hull(p,Yaw(z-a),1.43f,length*.5f+.51f));
                GetTile(p).blocks.Add(new[]{deck?"Deck":"Path",raw[k-1],raw[k]});
            }
        }
    }
    void LakePath(Batch b,Vector3 a,Vector3 z,bool deck){
        float length=(z-a).magnitude,yaw=Yaw(z-a);
        var f=(z-a).normalized;var r=Right(f);
        if(b==null){
            if(deck){
                Solid((a+z)*.5f+r*1.79f,.13f,length,yaw);
                Solid((a+z)*.5f-r*1.79f,.13f,length,yaw);
            }
            return;
        }
        var trim=b.Trim((a+z)*.5f);
        if(!deck){
            b.Strip("9a9d97",a-f*.56f,z+f*.56f,3.57f,.029f);
            b.Strip("b89168",a+r*1.38f,z+r*1.38f,.078f,.033f);
            for(float d=2;d<length;d+=2.3f){
                var q=a+f*d+r*2.46f;
                if((q-BookOrigin).sqrMagnitude>155*155||roadSurface.Hits(Foot(q)))continue;
                Rushes(trim,q,f,r,13);
            }
            for(float d=1;d<length;d+=1.3f){
                var q=a+f*d;
                trim.Strip("6e7274",q-r*1.76f,q+r*1.76f,.019f,.034f);
            }
            return;
        }
        b.Strip("98775a",a-f*.9f,z+f*.9f,3.7f,.04f);
        for(float d=.1f;d<length;d+=.18f){
            var q=a+f*d;
            trim.Strip("654e40",q-r*1.8f,q+r*1.8f,.016f,.044f);
        }
        for(int sign=-1;sign<=1;sign+=2){
            var mid=(a+z)*.5f+r*(sign*1.79f);
            b.Box("674530",mid+Vector3.up*1.09f,P(.133f,.083f,length+.94f),yaw);
            for(int k=1;k<=5;k++)trim.Box("4b5455",mid+Vector3.up*(k*.182f),P(.018f,.018f,length+.84f),yaw);
            int count=Mathf.CeilToInt(length/1.6f);
            for(int k=0;k<=count;k++)
                b.Box("414d50",Vector3.Lerp(a,z,(float)k/count)+r*(1.79f*sign)+Vector3.up*.55f,P(.076f,1.1f,.076f),yaw);
        }
    }
}
