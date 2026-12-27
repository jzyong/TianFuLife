using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class Chengdu {
    // Districts outlines ordered clockwise. Compute one mitre per corner, shared by
    // both adjacent strips, so the balcony ribbons stay closed on the rounded bays.
    IEnumerable<int> PeakTower(Batch b,string[] row){
        var a=row[3].Split(';').Select(Point).ToArray();
        int count=a.Length,levels=int.Parse(row[2]);
        bool park=row[0]=="Pavilion";
        var core=Point(row[5]);var up=Vector3.up;
        float story=park?4.1f:3.1f,h=levels*story;
        var edges=new Vector3[count];
        for(int i=0;i<count;i++){
            var v=a[(i+1)%count]-a[i];
            if(b==null){
                Solid(a[i]+v*.5f,.54f,v.magnitude+.28f,Yaw(v));
                continue;
            }
            var normal=-Right(v.normalized);
            var prev=-Right((a[i]-a[(i+count-1)%count]).normalized);
            var bisect=(normal+prev).normalized;
            edges[i]=bisect/Mathf.Max(.66f,Vector3.Dot(normal,bisect));
        }
        if(b==null)yield break;
        var roof=row[4].Split(',').Select(int.Parse).ToArray();
        for(int i=0;i<roof.Length;i+=3){
            var end=a[roof[i+2]]+up*h;
            b.Face("929b9e",a[roof[i]]+up*h,a[roof[i+1]]+up*h,end,end);
        }
        if(!park){
            b.Box("868b8a",core+up*(h+1.68f),P(8,3.4f,9));
            b.Box("dfded4",core+up*(h+3.5f),P(8.65f,.36f,9.6f));
            b.Box("45545c",core+up*(h+3.97f),P(5,.69f,6));
        }
        for(int i=0;i<count;i++){
            if(i%5==0)yield return 0;
            int k=(i+1)%count;
            Vector3 start=a[i],end=a[k],f=(end-start).normalized,n=-Right(f);
            float length=(end-start).magnitude;
            var mid=(start+end)*.5f;var detail=b.Trim(mid);
            float yaw=Yaw(f);
            bool front=n.x>.28f || n.z>.76f;
            bool wall=!park&&!front&&length<4.9f;
            int bays=Mathf.Max(1,Mathf.RoundToInt(length/(park?2.35f:3.45f)));
            void Band(string c,float lo,float hi,float d,float e){
                var l=start+edges[i]*d;var r=end+edges[k]*d;
                b.Face(c,l+up*lo,r+up*lo,end+edges[k]*e+up*hi,start+edges[i]*e+up*hi);
            }
            if(!park){
                var step=up*.043f;
                b.Face("a2a4a3slate",start+step,end+step,end+edges[k]*3.6f+step,start+edges[i]*3.6f+step);
                detail.Strip("dfded4",start+edges[i]*3.5f,end+edges[k]*3.5f,.145f,.06f);
            }
            Band("575653",0,.42f,.1f,.1f);
            Band("213039",.42f,story,0,0);
            for(int t=0;t<bays;t++){
                var p=Vector3.Lerp(start,end,(float)t/bays);
                detail.Box(park?"967554":"c5bca9stone",p+up*story*.5f+n*.06f,P(.36f,story,park?.21f:.55f),yaw);
                detail.Box("94785c",p+f*(length/(2*bays))+up*2.96f+n*.08f,P(.22f,.1f,length/bays),yaw);
            }
            if(wall){
                Band("abaca6",story,h,0,0);
                Band("eeeee5",h-.5f,h+.44f,.36f,.36f);
                continue;
            }
            if(!park&&front){
                int pick=Mathf.Max(1,Mathf.RoundToInt(length/1.68f));
                for(int j=0;j<pick;j++){
                    var p=Vector3.Lerp(start,end,(float)j/pick);
                    detail.Box("243540",p+up*(story+h)*.5f+n*.1f,P(.09f,h-story,.062f),yaw);
                }
            }
            if(length>2){
                for(int j=1;j<bays;j++){
                    var p=Vector3.Lerp(start,end,(float)j/bays);
                    b.Box(park?"856746":"273745",p+up*(story+h)*.5f+n*.035f,P(.14f,h-story,.15f),yaw);
                }
            }
            for(int j=1;j<levels;j++){
                float y=story*j;
                float wave=Mathf.Sin(j*.39f+core.z*.08f);
                float reach=park?1.23f:.65f+.19f*wave;
                float lip=park?.38f:.45f+.18f*wave;
                Band(park?"907253":"dfded4",y,y+lip,reach,reach);
                Band("596169",y,y,.0f,reach);
                Band("899992",y+lip,y+lip,reach,0);
                Band(park?"3c5861":front?"38515d":"4b5d67",y+lip,y+story,0,0);
                if(front&&!park){
                    Band("617e88",y+lip,y+1.39f,reach-.07f,reach-.07f);
                    Band("344453",y+1.39f,y+1.49f,reach-.07f,reach-.07f);
                }
                for(int t=0;t<bays;t++){
                    int seed=Mathf.Abs(Mathf.RoundToInt(mid.x*21+mid.z*17)+t*131+j*53+j*t*7);
                    if(seed%11>3)continue;
                    var l=Vector3.Lerp(start,end,(t+.045f)/bays)+n*.045f;
                    var r=l+f*(length*.91f/bays);
                    float low=y+(front&&!park?1.49f:lip);
                    b.Face(seed%4==1?shade:seed%3==1?office:room,l+up*low,r+up*low,r+up*(y+story-.14f),l+up*(y+story-.14f));
                }
            }
            Band(park?"967554":"eeeee5",h-.04f,h+.45f,.95f,.95f);
            Band("56656b",h-.04f,h-.04f,0,.95f);
            Band("aeb6b5",h+.45f,h,.95f,0);
            if(!park)Band("516673",h+.45f,h+1.38f,.12f,.12f);
        }
    }
}
