using System.Linq;
using UnityEngine;

public partial class Chengdu {
    static readonly Vector3 ExpoGate=XZ(-2082,7084);
    Vector3 ExpoApproach(out bool aroundCar){
        var local=Q(-s.yaw)*(foot-s.p);
        // When the driver's door opens away from the plaza, point along
        // the parked car first. A direct bearing would lead into its doors.
        aroundCar=s.destination==12&&local.x<0&&local.x> -4&&local.z> -2.8f&&local.z<3.65f
            &&(Q(-s.yaw)*(ExpoGate-s.p)).x>0;
        return aroundCar?s.p+Q(s.yaw)*XZ(-1.58f,5.4f):ExpoGate;
    }
    // Nine radial spans with eight lower, glazed links. Both ends follow the
    // mapped arc, including the smaller inner radius on the forecourt side.
    void ExhibitionWing(Batch b,string[] row){
        var a=row[3].Split(';').Select(Point).ToArray();
        var apron=row[4].Split(';').Select(Parse).ToArray();
        int part=int.Parse(row[2]),count=a.Length/2-1;
        bool link=part%2==1;
        var up=Vector3.up;
        float Height(int i)=>link?12:16.5f+5.5f*Mathf.Sin(Mathf.PI*i/count);
        Vector3 Roof(int i,float v)=>Vector3.Lerp(a[i*2],a[i*2+1],v)+up*(Height(i)+2.6f*Mathf.Sin(v*Mathf.PI));
        void End(Vector3 l,Vector3 r,int index,bool inner){
            var mid=(l+r)*.5f;float len=(r-l).magnitude;
            var f=(r-l).normalized;var n=-Right(f);float yaw=Yaw(f);
            float h=Height(index),h2=Height(index+1);
            bool opening=part==8&&inner&&(index==4||index==5);
            var doorEdge=index==4?r-f*2.25f:l+f*2.25f;
            if(b==null){
                if(opening){
                    var outer=index==4?l:r;
                    Solid((doorEdge+outer)*.5f,.54f,len-2.1f,yaw);
                    walkOnly.Add(new Hull(mid,yaw,.31f,len*.5f+.2f));
                }else Solid(mid,.52f,len+.32f,yaw);
            }
            bool portal=inner&&!link&&index>=3&&index<7;
            if(inner&&!link&&(index==1||index==8)){
                Tree(b,mid+n*12,.9f);
                Tree(b,mid+n*22,1.13f);
                Tree(b,mid+n*32,1.08f);
            }
            if(inner&&portal){
                var bollard=mid+n*8.2f;
                if(b==null)Solid(bollard,.28f,.28f);
                else{
                    var details=b.Trim(mid);
                    details.Box("596169",bollard+up*.43f,P(.22f,.86f,.22f),yaw);
                    details.Box("d5b277",bollard+up*.72f,P(.23f,.084f,.23f),yaw);
                }
            }
            if(b==null)return;
            var trim=b.Trim(mid);
            void Box(Batch batch,string c,float side,float y,float depth,float w,float height,float span){
                batch.Box(c,mid+n*depth+f*side+up*y,P(w,height,span),yaw);
            }
            float left=inner?h:h2,right=inner?h2:h;
            if(opening){
                var u=index==4?l:doorEdge;var v=index==4?doorEdge:r;
                b.Face("305162",l+up*3.99f,r+up*3.99f,r+up*right,l+up*left);
                b.Box("30475c", (u+v)*.5f+up*2,P(.37f,4,(v-u).magnitude),yaw);
                b.Box("dfded4",doorEdge+up*2,P(.67f,4,.18f),yaw);
                b.Box("ffebc4!",doorEdge+up*2+n*.36f,P(.05f,3.8f,.064f),yaw);
                Box(b,"ffebc4!",0,3.94f,.28f,.45f,.12f,len);
            }else{
                b.Face(link?"4e717d":inner?"305162":"929b9e",l,r,r+up*right,l+up*left);
                Box(b,"c5bca9stone",0,.33f,.06f,.18f,.66f,len);
            }
            Box(b,"435766",0,4.3f,.12f,.3f,.62f,len+.15f);
            Box(b,"dfded4",0,11.46f,.22f,.5f,.59f,len+.09f);
            Box(b,"45636d",0,8,.06f,.15f,5.7f,len);
            if(!link){
                for(int j=0;j<3;j++){
                    float offset=len*((j+.5f)/3-.5f);
                    if((j+index)%3==1||portal)Box(b,(j+index)%2==0?office:room,offset,8,.156f,.05f,5.66f,len/3-.12f);
                    Box(trim,"b1babb",offset-len/6,opening?7.77f:5.78f,.19f,.31f,opening?7.5f:11.5f,.105f);
                }
                if(!opening||index!=5)Box(b,"dfded4",-len*.5f,left*.5f,.27f,.59f,left,.46f);
                for(int j=1;j<5;j++)Box(trim,"809395",0,4.88f+1.34f*j,.233f,.16f,.085f,len);
                if(inner){
                    Box(b,"d6d6cd",0,4.88f,portal?3.11f:1.55f,portal?6.4f:3.26f,.42f,len+.18f);
                    Box(trim,"f6efce!",0,4.635f,portal?5.9f:2.88f,.118f,.07f,len-.2f);
                    if(index==4){
                        // Seven segment marker on the inner entrance, +f points viewer left.
                        string bars=new[]{"bc","abdeg","abcdg","bcfg","acdfg","acdefg","abc","abcdefg","abcdfg"}[part/2];
                        Box(b,"903e34",len*.5f,13.4f,1.02f,.45f,6.3f,4.76f);
                        Box(b,"d3bd87",len*.5f,10.39f,1.28f,.08f,.17f,4.71f);
                        void Bar(char id,float x,float y,bool horizontal){
                            if(bars.IndexOf(id)>=0)Box(b,"f6efce!",len*.5f+x,13.4f+y,1.32f,.12f,horizontal?.23f:1.82f,horizontal?1.93f:.23f);
                        }
                        Bar('a',0,2,true);Bar('b',-1,1,false);Bar('c',-1,-1,false);
                        Bar('d',0,-2,true);Bar('e',1,-1,false);Bar('f',1,1,false);Bar('g',0,0,true);
                    }
                    if(portal&&!opening){
                        Box(b,"344653",0,1.9f,.22f,.25f,3.8f,len-.3f);
                        Box(trim,"abb5b2",0,1.9f,.43f,.15f,3.8f,.15f);
                        for(int k=-1;k<=1;k+=2)Box(trim,"dfded4",k*.27f,1.44f,.51f,.13f,.81f,.08f);
                    }
                }
            }
            var m=l+up*left;var z=r+up*right;
            var over=n*(inner?3.5f:1.3f);
            TwoFaces(b,"c1c8c8",m,z,z+over,m+over);
            b.Face("dfded4",m+over-up*.98f,z+over-up*.98f,z+over,m+over);
        }
        if(part==8){
            if(b==null)HallLayout(a);
            else HallEnvelope(b,a);
        }
        for(int i=0;i<count;i++){
            int k=i*2;End(a[k],a[k+2],i,true);End(a[k+3],a[k+1],i,false);
            if(b==null)continue;
            Vector3 Back(int j)=>(a[j*2]-a[j*2+1]).normalized;
            var l=a[k];var r=a[k+2];var dl=Back(i);var dr=Back(i+1);
            var rimL=l+dl*apron[i];var rimR=r+dr*apron[i+1];
            var dy=up*.034f;
            b.Face("9a9d97",l+dy,rimL+dy,rimR+dy,r+dy);
            b.Strip("c5bca9stone",l,rimL,.32f,.047f);
            b.Strip("596169",rimL,rimR,.41f,.05f);
            for(int j=1;j*5<Mathf.Min(apron[i],apron[i+1]);j++){
                float v=j*5;
                b.Strip("667478",l+dl*v,r+dr*v,.14f,.055f);
            }
            for(int j=0;j<10;j++){
                float v=.1f*j,w=.1f*(j+1);
                var x=Roof(i,v);var y=Roof(i+1,v);var q=Roof(i+1,w);var p=Roof(i,w);
                b.Face(link?"4e6977":j==3||j==7?"62808d":"b2bfc4",x,y,q,p);
                b.Strip("e6e3d9",x,p,.28f,.1f);
                if(link)continue;
                if(i==0){
                    TwoFaces(b,"8798a1",x,p,p-up*(part==0?p.y:4.5f),x-up*(part==0?x.y:4.5f));
                }
                if(i==count-1)TwoFaces(b,"8798a1",y,q,q-up*(part==16?q.y:4.5f),y-up*(part==16?y.y:4.5f));
            }
        }
        if(b==null&&(part==0||part==16)){
            int k=part==0?0:2*count;
            var v=a[k+1]-a[k];
            Solid(a[k]+v*.5f,.6f,v.magnitude+.32f,Yaw(v));
        }
    }
}
