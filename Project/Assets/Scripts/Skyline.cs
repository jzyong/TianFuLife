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
        int lobby=park?-1:RiverLobby(a);
        var edges=new Vector3[count];
        for(int i=0;i<count;i++){
            var v=a[(i+1)%count]-a[i];
            if(b==null){
                Solid(a[i]+v*.5f,.54f,v.magnitude+.28f,Yaw(v));
                if(!park&&i!=lobby&&v.magnitude>4.6f)
                    Solid(a[i]+v*.5f-Right(v)*.57f,.85f,v.magnitude-.65f,Yaw(v));
                continue;
            }
            var normal=-Right(v.normalized);
            var prev=-Right((a[i]-a[(i+count-1)%count]).normalized);
            var bisect=(normal+prev).normalized;
            edges[i]=bisect/Mathf.Max(.66f,Vector3.Dot(normal,bisect));
        }
        if(b==null){if(!park)residenceCenters.Add(core);yield break;}
        var roof=row[4].Split(',').Select(int.Parse).ToArray();
        for(int i=0;i<roof.Length;i+=3){
            var end=a[roof[i+2]]+up*h;
            b.Face("929b9e",a[roof[i]]+up*h,a[roof[i+1]]+up*h,end,end);
        }
        if(!park){
            b.Box("868b8a",core+up*(h+1.68f),P(8,3.4f,9));
            b.Box("dfded4",core+up*(h+3.5f),P(8.65f,.36f,9.6f));
            b.Box("45545c",core+up*(h+3.97f),P(5,.69f,6));
            foreach(int tick in PeakFront(b,a,edges,core,levels,story,lobby))yield return tick;
            yield break;
        }
        for(int i=0;i<count;i++){
            if(i%5==0)yield return 0;
            int k=(i+1)%count;
            Vector3 start=a[i],end=a[k],f=(end-start).normalized,n=-Right(f);
            float length=(end-start).magnitude;
            var mid=(start+end)*.5f;var detail=b.Trim(mid);
            float yaw=Yaw(f);
            int bays=Mathf.Max(1,Mathf.RoundToInt(length/2.35f));
            void Band(string c,float lo,float hi,float d,float e){
                var l=start+edges[i]*d;var r=end+edges[k]*d;
                b.Face(c,l+up*lo,r+up*lo,end+edges[k]*e+up*hi,start+edges[i]*e+up*hi);
            }
            Band("575653",0,.42f,.1f,.1f);
            Band("213039",.42f,story,0,0);
            for(int t=0;t<bays;t++){
                var p=Vector3.Lerp(start,end,(float)t/bays);
                detail.Box("967554",p+up*story*.5f+n*.06f,P(.36f,story,.21f),yaw);
                detail.Box("94785c",p+f*(length/(2*bays))+up*2.96f+n*.08f,P(.22f,.1f,length/bays),yaw);
            }
            if(length>2){
                for(int j=1;j<bays;j++){
                    var p=Vector3.Lerp(start,end,(float)j/bays);
                    b.Box("856746",p+up*(story+h)*.5f+n*.035f,P(.14f,h-story,.15f),yaw);
                }
            }
            for(int j=1;j<levels;j++){
                float y=story*j;
                const float reach=1.23f,lip=.38f;
                Band("907253",y,y+lip,reach,reach);
                Band("596169",y,y,.0f,reach);
                Band("899992",y+lip,y+lip,reach,0);
                Band("3c5861",y+lip,y+story,0,0);
                for(int t=0;t<bays;t++){
                    int seed=Mathf.Abs(Mathf.RoundToInt(mid.x*21+mid.z*17)+t*131+j*53+j*t*7);
                    if(seed%11>3)continue;
                    var l=Vector3.Lerp(start,end,(t+.045f)/bays)+n*.045f;
                    var r=l+f*(length*.91f/bays);
                    float low=y+lip;
                    b.Face(seed%4==1?shade:seed%3==1?office:room,l+up*low,r+up*low,r+up*(y+story-.14f),l+up*(y+story-.14f));
                }
            }
            Band("967554",h-.04f,h+.45f,.95f,.95f);
            Band("56656b",h-.04f,h-.04f,0,.95f);
            Band("aeb6b5",h+.45f,h,.95f,0);
        }
    }
}
