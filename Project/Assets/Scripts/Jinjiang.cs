using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class Chengdu {
    // Both decks use the same sampled centreline for the mesh and walk surface.
    // Heights are relative to the flat city, not engineering survey elevations.
    struct Span {
        public Vector3 p,right;
        public float width,station;public bool island,roof;
        public Vector3 At(float x,float y)=>p+x*right+y*Vector3.up;
    }
    Span[] upperBridge,lowerBridge;
    float splitAt;
    readonly Grid bridgeZone=new Grid();
    readonly HashSet<Vector3> riverHomes=new();
    readonly Grid parkTrails=new();
    readonly Grid rampStops=new Grid();
    readonly Dictionary<Vector2Int,List<(Vector3 a,Vector3 b,Vector3 c)>> riverCells=new();
    static Vector2Int RiverKey(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/48),Mathf.FloorToInt(p.z/48));
    readonly List<(Vector3 a,Vector3 b,Vector3 c)> mapWater=new();
    void RiverTriangle(Vector3 a,Vector3 b,Vector3 c){
        mapWater.Add((a,b,c));
        var lo=RiverKey(Vector3.Min(a,Vector3.Min(b,c)));
        var hi=RiverKey(Vector3.Max(a,Vector3.Max(b,c)));
        for(int x=lo.x;x<=hi.x;x++)for(int z=lo.y;z<=hi.y;z++){
            var k=new Vector2Int(x,z);
            if(!riverCells.TryGetValue(k,out var list))riverCells[k]=list=new();
            list.Add((a,b,c));
        }
    }
    bool InRiver(Vector3 p)=>p.z>=6500&&WaterAt(p);
    bool WaterAt(Vector3 p){
        if(!riverCells.TryGetValue(RiverKey(p),out var list))return false;
        static float Cross(Vector3 a,Vector3 b,Vector3 v)=>(b.x-a.x)*(v.z-a.z)-(b.z-a.z)*(v.x-a.x);
        foreach(var t in list){
            float a=Cross(t.a,t.b,p),b=Cross(t.b,t.c,p),c=Cross(t.c,t.a,p);
            if(a<=0&&b<=0&&c<=0||a>=0&&b>=0&&c>=0)return true;
        }
        return false;
    }
    // Tileable tangent-space ripple field. Keep all three waters on one
    // instanced material. Integer frequencies guarantee matching boundaries.
    void RiverLight(){
        var track=new Material(Mat("414650")){name="aa5947track"};
        track.SetColor("_BaseColor",ColorOf("e77559"));track.SetFloat("_NormalScale",.24f);
        palette.Add(track.name,track);
        foreach(var wood in new[]{"c39771wood","e4bc94wood","d5ac84wood"}){
            var board=Mat(wood);
            board.SetFloat("_Smoothness",.38f);
            board.SetFloat("_NormalScale",.07f);
        }
        var water=Mat("427981");
        const int n=256;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true){
            name="Jinjiang capillary waves",wrapMode=TextureWrapMode.Repeat,
            filterMode=FilterMode.Trilinear,anisoLevel=4};
        var pixels=new Color32[n*n];
        float[] sin=new float[n];
        for(int i=0;i<n;i++)sin[i]=Mathf.Sin(i*Mathf.PI*2/n);
        for(int j=0;j<n;j++)for(int i=0;i<n;i++){
            int u=i+(int)(4*sin[(j*2+i)&255]+2*sin[(j*3-i*5)&255]);
            int v=j+(int)(4*sin[(i*2+j)&255]+2*sin[(i*6-j*2)&255]);
            float du=.22f*sin[(13*u-2*v)&255]+.16f*sin[(19*u+7*v)&255]+.11f*sin[(3*u+31*v)&255];
            float dv=.41f*sin[(3*u+18*v)&255]+.21f*sin[(6*u-37*v)&255]+.12f*sin[(13*u+51*v)&255];
            var a=new Vector3(du,dv,1).normalized;
            pixels[j*n+i]=new Color(.5f+.5f*a.x,.5f+.5f*a.y,.5f+.5f*a.z,1);
        }
        tex.SetPixels32(pixels);tex.Apply(true,true);
        water.SetTexture("_NormalMap",tex);
        water.SetTexture("_BaseColorMap",Texture2D.whiteTexture);
        water.SetTextureScale("_BaseColorMap",new Vector2(.28f,.61f));
        water.SetColor("_BaseColor",ColorOf("305a5e"));
        water.SetFloat("_NormalScale",.204f);
        water.SetFloat("_Metallic",.135f);
        water.SetFloat("_Smoothness",.924f);
    }
    void ReadRiver(HashSet<string> flooded){
        RiverLight();StrandLayout();
        Vector3[] top=null,low=null;
        foreach(var r in Rows("Jinjiang")){
            if(r[0]=="Main"){top=r[1].Split(';').Select(Point).ToArray();continue;}
            if(r[0]=="Lower"){low=r[1].Split(';').Select(Point).ToArray();continue;}
            if(r[0]=="X"){flooded.Add(r[1]);continue;}
            var a=Point(r[1]);var center=a;
            if(r[0]=="Home"){riverHomes.Add(a);continue;}
            if(r[0]=="Trail"){
                var end=Point(r[2]);center=(a+end)*.5f;
                parkTrails.Add(new Hull(center,Yaw(end-a),2.15f,Vector3.Distance(a,end)*.5f+.45f));
            }
            if(r[0]=="J"){
                var b=Point(r[2]);var c=Point(r[3]);RiverTriangle(a,b,c);center=(a+b+c)/3;
            }
            GetTile(center).blocks.Add(r);
        }
        upperBridge=Spans(top,false);
        var join=upperBridge.First(v=>(Flat(v.p)-low[0]).sqrMagnitude<.01f);
        splitAt=join.station;
        lowerBridge=Spans(low,true,join.p.y);
        foreach(var pier in piers){
            var start=Flat(pier.center.p);
            if(InRiver(start))RegisterLamp(start+Vector3.up*1.2f+3*pier.center.right,3);
            if(!InRiver(start))Solid(start,2.24f,1.92f,Yaw(Right(pier.center.right)));
        }
    }
    readonly List<(Span center,Span left,Span right,bool lower)> piers=new();
    Span[] Spans(Vector3[] path,bool low,float join=0){
        var chain=new List<Span>();
        float length=0;
        for(int i=1;i<path.Length;i++){
            var a=path[i-1];var b=path[i];
            float d=(b-a).magnitude;
            var u=(b-path[Mathf.Max(i-2,0)]).normalized*d;
            var v=(path[Mathf.Min(i+1,path.Length-1)]-a).normalized*d;
            int n=Mathf.CeilToInt(d/1.25f);
            for(int j=0;j<n;j++){
                float t=(float)j/n;
                var p=Vector3.Lerp(a,b,t*t*(3-2*t))+t*(1-t)*((1-t)*u-t*v);
                if(chain.Count>0)length+=Vector3.Distance(p,chain[^1].p);
                chain.Add(new Span{p=p,station=length});
            }
        }
        length+=Vector3.Distance(path[^1],chain[^1].p);
        chain.Add(new Span{p=path[^1],station=length});
        var spans=chain.ToArray();
        for(int i=0;i<spans.Length;i++){
            ref var seg=ref spans[i];
            float t=seg.station/length;
            var along=Flat(spans[Mathf.Min(i+1,spans.Length-1)].p-spans[Mathf.Max(0,i-1)].p);
            seg.right=Right(along);
            // Top crosses Zizhou Avenue before the river. Dip the lower path
            // under it at station 88. Both end ramps meet the pavement.
            float arch=Mathf.Pow(Mathf.Sin(t*Mathf.PI),2);
            seg.p.y=low?Mathf.Lerp(join,2.94f,Mathf.SmoothStep(0,1,t/.37f))+
                1.46f*Mathf.SmoothStep(0,1,(t-.38f)/.26f)-4.36f*Mathf.SmoothStep(0,1,(t-.64f)/.36f):
                .04f+12.4f*Mathf.Sin(t*Mathf.PI);
            seg.width=low?3+4.265f*Mathf.Exp(-Mathf.Pow((t-.32f)/.136f,2)):2.327f+2.613f*arch;
            if(i>0)AddSegment(spans[i-1],seg,low);
            if(i%10==0)RegisterLamp(seg.At((seg.width-.54f)*(i%20==0?1:-1),1.095f),low?2:1);
            var ground=Flat(seg.p);
            bridgeZone.Add(new Hull(ground,0,seg.width+3,seg.width+3));
            if(seg.p.y<1.85f)rampStops.Add(new Hull(ground,Yaw(along),seg.width,1));
        }
        foreach(float station in low?new[]{35f,91f,169f}:new[]{54f,162f,245f,291f,319f}){
            var s0=spans.First(s=>s.station>=station);
            if(roadSurface.Hits(new Hull(Flat(s0.p),0,2.4f,2.4f)))continue;
            float spread=Mathf.Min(14,s0.p.y*1.5f);
            piers.Add((s0,spans.First(s=>s.station>=station-spread),spans.First(s=>s.station>=station+spread),low));
        }
        return spans;
    }
    void RiverBank(Batch batch,Vector3 a,Vector3 b){
        var mid=(a+b)*.5f;var f=(b-a).normalized;var land=Right(f);
        if(batch==null)banks.Add(new Hull(mid,Yaw(f),.29f,(a-b).magnitude*.5f+.05f));
        float wave=Mathf.Sin(a.x*.83f+a.z*.527f);
        if(wave>.04f&&(a-b).sqrMagnitude>22)Tree(batch,mid+land*(3.6f+wave*2),.77f+.61f*wave);
        if(batch==null)return;
        if(InReach(mid)){ReedMargin(batch,a,b);return;}
        if(mid.x< -1700&&mid.x> -1785&&mid.z>7140&&mid.z<7310){ReedMargin(batch,a,b,true);return;}
        batch.Strip("6b8061",a-f*.3f,b+f*.3f,1.36f,.032f);
        batch.Strip("a6967b",a-land*.52f-f*.2f,b-land*.52f+f*.2f,.52f,.046f);
        if((mid-XZ(-1592,7384)).sqrMagnitude<310*310){
            var trim=batch.Trim(mid);
            for(float u=.35f;u<(b-a).magnitude;u+=1.7f){
                var p=a+f*u;
                Rushes(trim,p-land*.76f,f,land,5);
                trim.Box("838578",p+land*.17f+Vector3.up*.066f,P(.76f,.16f,1.65f),Yaw(f)+wave*7);
            }
        }
    }
    IEnumerable<int> Wuchazi(Batch batch,Span[] deck,bool lower){
        // Variable box girder with folded edges, continuous cap and reveal.
        for(int i=1;i<deck.Length;i++){
            var a=deck[i-1];var b=deck[i];
            if(i%16==0)yield return 0;
            float distance=a.station;
            var trim=batch.Trim(a.p);
            float da=GirderDepth(a.station,lower),db=GirderDepth(b.station,lower);
            void Course(Batch g,string c,float x1,float y1,float x2,float y2,float z1,float h1,float z2,float h2){
                g.Face(c,a.At(x1,y1),b.At(z1,h1),b.At(z2,h2),a.At(x2,y2));
            }
            if(lower){
                // Use the deck stations for board lengths. Follow both edges through the flared seating bay.
                int boards=Mathf.Max(1,Mathf.RoundToInt((b.station-distance)/.2f));
                var l=a.At(-a.width,0);var r=a.At(a.width,0);
                for(int k=1;k<=boards;k++){
                    float t=k/(float)boards;
                    var nextL=Vector3.Lerp(a.At(-a.width,0),b.At(-b.width,0),t);
                    var nextR=Vector3.Lerp(a.At(a.width,0),b.At(b.width,0),t);
                    int variation=(k*7+i*11)%9;
                    string tone=variation<2?"c39771wood":variation<5?"e4bc94wood":"d5ac84wood";
                    batch.BoardFace(tone,l,nextL,nextR,r,i*11+k);
                    var up=Vector3.up*.004f;
                    trim.Face("614635",l+up,Vector3.Lerp(l,nextL,.045f)+up,Vector3.Lerp(r,nextR,.045f)+up,r+up);
                    l=nextL;r=nextR;
                }
            }else Course(batch,"aa5947track",-a.width,0,a.width,0,-b.width,0,b.width,0);
            Course(batch,"87939d",a.width*.64f,-da,-a.width*.64f,-da,b.width*.64f,-db,-b.width*.64f,-db);
            for(int side=-1;side<=1;side+=2){
                float x=side*a.width,z=side*b.width;
                void Edge(Batch g,string c,float inset,float h,float end,float h2){
                    float ax=x-side*inset,bx=z-side*inset,az=x-side*end,bz=z-side*end;
                    if(side==1)Course(g,c,ax,h,az,h2,bx,h,bz,h2);
                    else Course(g,c,az,h2,ax,h,bz,h2,bx,h);
                }
                Edge(batch,"d7d8ce",.49f,.012f,0,.012f);
                Edge(batch,"f0eee5",0,.012f,.065f,-.29f);
                Edge(batch,"566476",.065f,-.29f,.15f,-.41f);
                Edge(batch,lower?bridgeAmber:bridgeWhite,-.016f,-.135f,-.016f,-.281f);
                Edge(batch,bridgeBlue,.086f,-.369f,.13f,-.432f);
                if(side==1)Course(batch,"c6ced2",x-.15f,-.41f,x*.64f,-da,z-.15f,-.41f,z*.64f,-db);
                else Course(batch,"c6ced2",x*.64f,-da,x+.15f,-.41f,z*.64f,-db,z+.15f,-.41f);
                if((!lower&&side<0&&Mathf.Abs(distance-splitAt)<5.8f)||(lower&&distance<4.8f))continue;
                if(!lower){
                    Edge(batch,"eddbac",.62f,.009f,.705f,.009f);
                    if(i%6==0)trim.Box(bridgeWhite,a.At(x-side*.318f,.031f),P(.088f,.035f,.2f),Yaw(b.p-a.p));
                }
                // A longitudinal reveal under the fascia and transverse stiffeners on the taper.
                Edge(batch,"4d6170",.07f,-.316f,.091f,-.356f);
                if(i%3==0){
                    var heel=a.At(x*.64f,-da);
                    var lip=a.At(x-side*.15f,-.41f);
                    var drop=Vector3.down*.077f;
                    trim.Face("87939d",heel,lip,lip+drop,heel+drop);
                    trim.Face("adb6bf",heel+drop,lip+drop,lip,heel);
                    var depth=Right(a.right)*.082f;
                    trim.Face("697b80",heel+drop,lip+drop,lip+drop+depth,heel+drop+depth);
                }
                Edge(batch,"eceee8",.23f,.012f,.23f,.22f);
                Edge(batch,"ccd5d4",.23f,.22f,.02f,.22f);
                Edge(batch,"8998a2",.02f,.22f,.02f,.012f);
                // Raise the handrail along the back of the top seating tier.
                bool raised=side>0&&lower&&Seats(distance);
                float lift=raised?TerraceCount*TerraceRise:0;
                if(raised){
                    Edge(batch,"697b80",.24f,.22f,.24f,lift);
                    Edge(batch,"b9c7ca",.38f,lift,0,lift);
                    Edge(batch,"a7b0b8",0,lift,0,.01f);
                }
                Edge(batch,"b6c6cd",.075f,lift+1.28f,-.059f,lift+1.28f);
                Edge(batch,"dce2e1",-.059f,lift+1.28f,-.059f,lift+1.18f);
                Edge(batch,lower?bridgeAmber:bridgeWhite,.082f,lift+1.159f,.082f,lift+1.191f);
                Edge(batch,lower?bridgeAmber:bridgeWhite,-.061f,lift+1.207f,-.061f,lift+1.164f);
                Edge(batch,"63727c",.075f,lift+1.18f,.075f,lift+1.28f);
                for(int k=1;k<=8;k++){
                    float cable=lift+.22f+k*.106f;
                    Edge(trim,"7a8989",.15f,cable,.15f,cable+.009f);
                    Edge(trim,"7a8989",.15f,cable+.009f,.15f,cable);
                }
                var basePt=a.At(x-side*.132f,lift+.21f);
                if(raised)trim.Box("adb6bf",basePt-Vector3.up*lift*.5f,P(.079f,lift+.04f,.071f),Yaw(b.p-a.p));
                if(i%4==0)trim.Box(lower?bridgeAmber:bridgeWhite,basePt+Vector3.up*.5f,P(.093f,.10f,.085f),Yaw(b.p-a.p));
                trim.Box("adb6bf",basePt+Vector3.up*.50f,P(.079f,1.02f,.071f),Yaw(b.p-a.p));
                if(i%6==0)trim.Box("455667",basePt+Vector3.up*.56f,P(.18f,1.16f,.125f),Yaw(b.p-a.p));
            }
            // Waterside amphitheatre, benches arc along the widened outer rim.
            if(lower&&Seats(distance)){
                for(int k=0;k<TerraceCount;k++){
                    float from=-2.5f+k*TerracePitch,to=from+TerracePitch,h=k*TerraceRise,top=h+TerraceRise;
                    void Band(string mat,float lo,float y,float hi,float up)=>
                        Course(batch,mat,a.width+lo,y,a.width+hi,up,b.width+lo,y,b.width+hi,up);
                    Band("976d50",from,top,to,top);
                    Band("b6b9b6",from,h,from,top-.048f);
                    Band(bridgeAmber,from,top-.048f,from,top-.026f);
                    Band("624734",from,top-.026f,from,top);
                    for(int part=1;part<=3;part++){
                        float line=from+part*TerracePitch/4;
                        Band("604232",line,top+.003f,line+.009f,top+.003f);
                    }
                    if(!Seats(deck[i].station)||!Seats(deck[i-2].station)){
                        var tip=Seats(deck[i].station)?a:b;
                        var left=tip.At(tip.width+from,0);var right=tip.At(tip.width+to,0);
                        var up=Vector3.up*top;
                        batch.Face("876952",left,right,right+up,left+up);
                        batch.Face("876952",right,left,left+up,right+up);
                    }
                }
                Course(batch,"8c745f",a.width-.38f,TerraceRise*4,a.width-.38f,0,b.width-.38f,TerraceRise*4,b.width-.38f,0);
            }
            if(lower&&i%2==0){
                var lip=a.p+a.right*(a.width-.48f);
                trim.Strip("645446",a.p-a.right*(a.width-.48f),lip,.016f,.009f);
            }
            if(!lower)Course(trim,"eddbac",-.045f,.012f,.045f,.012f,-.045f,.012f,.045f,.012f);
        }
        // Tapered V supports. Avoid any footing inside road clearances.
        foreach(var pier in piers){
            if(pier.lower!=lower)continue;
            var s0=pier.center;var foot=Flat(s0.p);
            foreach(var end in new[]{pier.left,pier.right}){
                for(int k=0;k<4;k++){
                    Vector3 Corner(Span s,int j,bool ground){
                        var side=s.right*(j==0||j==3?-1:1);
                        var dir=Right(s.right)*(j<2?-1:1);
                        return ground?foot+side*1.1f+dir*.94f:s.p+side*(s.width*.47f)+dir*1.41f-Vector3.up*.67f;
                    }
                    int next=(k+1)%4;
                    batch.Face("c9ced0",Corner(s0,k,true),Corner(end,k,false),Corner(end,next,false),Corner(s0,next,true));
                }
            }
        }
    }
}
