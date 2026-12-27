using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class Chengdu {
    // Furong Island. OSM provides the plan, not widths or surveyed elevations.
    readonly List<(Vector3[] line,float width,int id)> islandPaths=new();
    Span[] northWalk,eastWalk;
    static readonly Vector3 galleryToe=XZ(-1355,7149), galleryAxis=XZ(-.47f,.883f).normalized;
    static readonly Vector3 islandTile=XZ(-1350,7170);
    static Vector3 Gallery(float x,float y,float z)=>galleryToe+Right(galleryAxis)*x+galleryAxis*z+Vector3.up*y;
    static float RoofGrade(float d)=>.072f+5.45f*Mathf.SmoothStep(0,1,Mathf.Clamp01(d/40));
    const float roofRun=46;
    Vector3[] islandOutline;
    bool OnIsland(Vector3 p){
        if(p.x< -1409||p.x> -1274||p.z<6764||p.z>7235)return false;
        return InOutline(p,islandOutline);
    }
    static bool InOutline(Vector3 p,Vector3[] ring){
        bool inside=false;
        for(int i=1;i<ring.Length;i++){
            var a=ring[i-1];var b=ring[i];
            if((a.z>p.z)!=(b.z>p.z)&&p.x<a.x+(b.x-a.x)*(p.z-a.z)/(b.z-a.z))inside=!inside;
        }
        return inside;
    }
    // Keep the original OSM lines on disk. Where the shared trail comes
    // close to the revetment, move both copies of a junction together.
    Vector3 Inland(Vector3 p){
        if(!OnIsland(p))return p;
        const float setback=2.9f;
        float best=setback*setback;
        Vector3 offset=default;
        for(int i=1;i<islandOutline.Length;i++){
            var a=islandOutline[i-1];var v=islandOutline[i]-a;
            var d=p-a;
            var delta=d-v*Mathf.Clamp01(Vector3.Dot(d,v)/Mathf.Max(v.sqrMagnitude,.0001f));
            if(delta.sqrMagnitude>=best)continue;
            best=delta.sqrMagnitude;offset=delta;
        }
        return p+offset.normalized*(setback-Mathf.Sqrt(best));
    }
    static Vector3 Mitre(Vector3[] line,int j){
        var t=Right(line[Mathf.Min(j+1,line.Length-1)]-line[j]);
        var u=Right(line[j]-line[Mathf.Max(j-1,0)]);
        var n=(t+u).normalized;
        return n/Mathf.Max(.68f,Vector3.Dot(n,t==Vector3.zero?u:t));
    }
    void ReadIsland(){
        foreach(var row in Rows("Furong")){
            if(row[0]=="Island"){islandOutline=row[2].Split(';').Select(Point).ToArray();continue;}
            var line=row[2].Split(';').Select(Point).ToArray();
            if(row[0]=="North"){northWalk=IslandSpan(line);continue;}
            if(row[0]=="East"){eastWalk=IslandSpan(line);continue;}
            if(row[0]=="Loop"||row[0]=="BankPath"){
                for(int j=0;j<line.Length;j++)line[j]=Inland(line[j]);
            }
            float width=row[0]=="Loop"?3.86f:row[0]=="BankPath"?3.48f:2.61f;
            islandPaths.Add((line,width,int.Parse(row[1])));
            for(int i=1;i<line.Length;i++){
                var d=line[i]-line[i-1];
                parkTrails.Add(new Hull(line[i]-d*.5f,Yaw(d),width*.5f+1.06f,d.magnitude*.5f+1));
            }
        }
        // A continuous pedestrian connection between the surveyed endpoints.
        islandPaths.Add((new[]{northWalk[0].p,XZ(-1337.37f,7148.01f),galleryToe},3.35f,0));
        islandPaths.Add((new[]{eastWalk[^1].p,XZ(-1241,7187),XZ(-1234,7194),XZ(-1244,7219),XZ(-1266.80f,7209.41f)},3.36f,0));
        islandPaths.Add((new[]{northWalk[^1].p,XZ(-1291,7233),XZ(-1266.8f,7209.41f),XZ(-1254.29f,7188.90f)},3.13f,0));
        islandPaths.Add((new[]{XZ(-1279,7302),XZ(-1284,7282),XZ(-1303,7249.79f),northWalk[^1].p},3.2f,0));
        foreach(var (line,width,id) in islandPaths){
            if(id!=0)continue;
            for(int i=1;i<line.Length;i++){
                var d=line[i]-line[i-1];
                parkTrails.Add(new Hull(line[i]-d*.5f,Yaw(d),width*.5f+.95f,d.magnitude*.5f+1));
            }
        }
        // The planted roof is accessible only from its low end.
        for(int i=0;i<=46;i++){
            var s0=RoofSpan(i);
            if(i>0)AddSegment(RoofSpan(i-1),s0,false);
            parkTrails.Add(new Hull(Flat(s0.p),Yaw(galleryAxis),GalleryWidth(i)+1.3f,.69f));
            if(i>1)Solid(Flat(s0.p),2*(GalleryWidth(i)-.54f),1.05f,Yaw(galleryAxis));
            if(i%6==2)RegisterLamp(s0.At(i%12==2?-2.6f:2.6f,.74f),3);
        }
        Debug.Log($"ISLE plans {islandPaths.Count} spans {northWalk[^1].station:F2} {eastWalk[^1].station:F2}");
    }
    static float GalleryWidth(float d)=>3.5f+8.9f*Mathf.Sin(Mathf.Pow(d/46,.8f)*2.42f);
    static Span RoofSpan(int i)=>new Span{p=Gallery(0,RoofGrade(i),i),right=Right(galleryAxis),station=i,
        width=2.53f+2.52f*Mathf.SmoothStep(0,1,(i-31)/13f),island=true,roof=true};
    Span[] IslandSpan(Vector3[] path){
        float length=0;
        for(int i=1;i<path.Length;i++)length+=Vector3.Distance(path[i],path[i-1]);
        var list=new List<Span>();float along=0;
        for(int i=1;i<path.Length;i++){
            var d=path[i]-path[i-1];
            int count=Mathf.CeilToInt(d.magnitude/1.25f);
            for(int k=i==1?0:1;k<=count;k++){
                float t=k/(float)count,dist=along+d.magnitude*t;
                float arch=Mathf.Sin(Mathf.PI*dist/length);
                float h=.076f+2.24f*arch*arch;
                var p=path[i-1]+t*d+Vector3.up*h;
                var v=new Span{p=p,right=Right(d),width=2.2f+.45f*arch*arch,station=dist,island=true};
                if(list.Count!=0)AddSegment(list[^1],v,false);
                list.Add(v);
                bridgeZone.Add(new Hull(Flat(p),Yaw(d),v.width+1.15f,1.5f));
                rampStops.Add(new Hull(Flat(p),Yaw(d),v.width,.72f));
                if(list.Count%6==2)RegisterLamp(v.At(list.Count%12==2?1.86f:-1.86f,1.05f),2);
            }
            along+=d.magnitude;
        }
        return list.ToArray();
    }
    static void TwoFaces(Batch b,string c,Vector3 a,Vector3 d,Vector3 e,Vector3 f){
        b.Face(c,a,d,e,f);b.Face(c,f,e,d,a);
    }
    static void IslandRail(Batch b,Span a,Span z,int index,bool roof){
        var g=b.Trim(a.p);
        float yaw=Yaw(z.p-a.p);
        for(int sign=-1;sign<=1;sign+=2){
            float w=sign*(a.width-.085f),v=sign*(z.width-.085f);
            void Ribbon(Batch mesh,string mat,float y,float upper){
                TwoFaces(mesh,mat,a.At(w,y),z.At(v,y),z.At(v,upper),a.At(w,upper));
            }
            Ribbon(b,roof?"8b6949":"bb3626",-.115f,.163f);
            Ribbon(b,roof?"634833":"942919",1.06f,1.15f);
            Ribbon(b,bridgeAmber,1.022f,1.063f);
            g.Box(roof?"685745":"ac3026",a.At(w,.57f),P(.079f,1.09f,.068f),yaw);
            if(!roof){
                for(int j=1;j<6;j++)
                    g.Box("b23828",Vector3.Lerp(a.At(w,.63f),z.At(v,.63f),j/6f),P(.031f,.93f,.028f),yaw);
            }else for(int j=0;j<5;j++)Ribbon(g,"aea899",.29f+j*.151f,.308f+j*.151f);
            if(index%6==2)g.Box(bridgeWhite,a.At(w,1.09f),P(.102f,.125f,.16f),yaw);
        }
    }
    static void Footbridge(Batch b,Span[] path){
        for(int i=1;i<path.Length;i++){
            var a=path[i-1];var z=path[i];
            b.Face("aa5947track",a.At(-a.width,0),z.At(-z.width,0),z.At(z.width,0),a.At(a.width,0));
            var trim=b.Trim(a.p);
            for(int edge=-1;edge<=1;edge+=2){
                float x=edge*(a.width-.29f),v=edge*(z.width-.29f);
                trim.Face("ecac71",a.At(x-.023f,.006f),z.At(v-.023f,.006f),z.At(v+.023f,.006f),a.At(x+.023f,.006f));
            }
            if(i%5==0)trim.Box("633632",a.p,P(2*a.width,.012f,.041f),Yaw(z.p-a.p));
            b.Face("803529",a.At(a.width,-.35f),z.At(z.width,-.35f),z.At(-z.width,-.35f),a.At(-a.width,-.35f));
            for(int side=-1;side<=1;side+=2){
                var x=a.width*side;var y=z.width*side;
                TwoFaces(b,"b93020",a.At(x,0),z.At(y,0),z.At(y,-.35f),a.At(x,-.35f));
                TwoFaces(b,bridgeAmber,a.At(x,-.27f),z.At(y,-.27f),z.At(y,-.21f),a.At(x,-.21f));
            }
            if(i%13==0&&a.p.y>.59f){
                b.Box("724541",a.p-Vector3.up*(a.p.y*.5f+.2f),P(2.76f,a.p.y,.52f),Yaw(z.p-a.p));
            }
            IslandRail(b,a,z,i,false);
        }
    }
    IEnumerable<int> Furong(Batch b){
        if(b!=null){Footbridge(b,northWalk);Footbridge(b,eastWalk);yield return 0;}
        int serial=0;
        foreach(var (line,width,id) in islandPaths){
            // Cell-local paths share a mitred edge. Separate overlapping junction surfaces.
            float y=.054f+.0014f*(serial++);
            if(b==null)continue;
            for(int i=1;i<line.Length;i++){
                var p=Flat(line[i-1])+Vector3.up*y;var q=Flat(line[i])+Vector3.up*y;
                var n=Mitre(line,i-1);var m=Mitre(line,i);
                void Pave(string material,float x,float z)=>b.Face(material,p+n*x,q+m*x,q+m*z,p+n*z);
                float w=width*.5f;
                Pave(width>3.8f?"c5bca9stone":"9a9d97",-w,w);
                Pave("917b5e",-w-.135f,-w);Pave("917b5e",w,w+.135f);
                float length=(q-p).magnitude;var f=(q-p).normalized;
                for(float t=4;t<length-1;t+=11.6f){
                    var at=p+f*t+Right(f)*(w+.42f);
                    if(WaterAt(at)||banks.Hits(Foot(at))||bridgeZone.Hits(Foot(at))||roadSurface.Hits(Foot(at)))continue;
                    b.Box("4b504c",at+Vector3.up*.252f,P(.169f,.54f,.169f),Yaw(f));
                    b.Box(bridgeWhite,at+Vector3.up*.472f,P(.18f,.092f,.18f),Yaw(f));
                }
            }
            yield return 0;
        }
        Crescent(b,middleArc,7106,.083f);
        Crescent(b,southArc,7013,.131f);
        if(b!=null){RoofGallery(b);yield return 0;}
        foreach(var step in IslandPlanting(b))yield return step;
    }
}
