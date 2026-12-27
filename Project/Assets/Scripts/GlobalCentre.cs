using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class Chengdu {
    // OSM relation 9109042. Local +X faces the plaza and +Z follows the long side.
    static readonly Vector3 centreOrigin=XZ(-3431.1f,8511.95f);
    const float centreYaw=-1.615f;
    static readonly Quaternion centreFrame=Q(centreYaw);
    static Vector3 CentrePoint(float x,float h,float z)=>centreOrigin+centreFrame*P(x,h,z);
    static Vector3 CentreUV(Vector3 p)=>Quaternion.Inverse(centreFrame)*(p-centreOrigin);
    readonly List<Matrix4x4> plazaTrees=new();
    Vector3[] centreOutline;
    bool InsideCentre(Vector3 p){
        if(Mathf.Abs(p.x+3431)>260||Mathf.Abs(p.z-8512)>311)return false;
        bool inside=false;
        for(int j=1;j<centreOutline.Length;j++){
            var a=centreOutline[j-1];var b=centreOutline[j];
            if((a.z>p.z)!=(b.z>p.z)&&p.x<a.x+(b.x-a.x)*(p.z-a.z)/(b.z-a.z))inside=!inside;
        }
        return inside;
    }
    void GlobalCentre(){
        var data=Rows("GlobalCentre").ToArray();
        Vector3[] Ring(string key)=>data.First(r=>r[0]==key)[1].Split(';').Select(Point).ToArray();
        centreOutline=Ring("Outer");
        var inner=Ring("Inner").Select(CentreUV).ToArray();
        float height=Parse(data[0][1]),atrium=inner.Max(p=>p.z);
        // Oriented segments follow all edges, including the recessed entrance.
        // The unused building interior is closed to both walking and driving.
        for(int i=1;i<centreOutline.Length;i++){
            var a=centreOutline[i-1];var b=centreOutline[i];var f=(b-a).normalized;
            Solid((a+b)*.5f-Right(f)*2,4.22f,Vector3.Distance(a,b)+.45f,Yaw(f));
        }
        Solid(centreOrigin,409,511,centreYaw);
        var corners=new[]{0,10,21,28,35};
        // Interpolate along each measured side. Coons interpolation reproduces
        // all four irregular boundary curves without straightening the roof.
        var coords=centreOutline.Select(CentreUV).ToArray();
        Vector3 Edge(int side,float t){
            int start=corners[side],end=corners[side+1];
            float D(int k)=>side%2==0?coords[k].x:coords[k].z;
            float q=Mathf.Lerp(D(start),D(end),t);
            for(int i=start;i<end;i++){
                if(side<2?q<=D(i+1):q>=D(i+1))
                    return Vector3.Lerp(coords[i],coords[i+1],Mathf.InverseLerp(D(i),D(i+1),q));
            }
            return coords[end];
        }
        float Crest(float u,float v){
            float z=Mathf.Abs(2*v-1),x=Mathf.Abs(2*u-1);
            return height-7*x*x-40*Mathf.Pow(Mathf.Sin(z*2.43f),2)+12*Mathf.Pow(z,6)*x*x;
        }
        Vector3 Roof(float u,float v){
            var a=Vector3.Lerp(Edge(3,1-v),Edge(1,v),u);
            var b=Vector3.Lerp(Edge(0,u),Edge(2,1-u),v);
            var c=Vector3.Lerp(Vector3.Lerp(coords[0],coords[10],u),Vector3.Lerp(coords[28],coords[21],u),v);
            var s=a+b-c;
            return CentrePoint(s.x,Crest(u,v),s.z);
        }
        const string enamel="e4e8e4",silver="b6c4c6",shade="344850",steel="617984";
        var roof=new Batch();
        const int nx=48,nz=72;
        var patch=new Vector3[nx+1,nz+1];
        for(int i=0;i<=nx;i++)for(int j=0;j<=nz;j++)patch[i,j]=Roof((float)i/nx,(float)j/nz);
        for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){
            var a=patch[i,j];var b=patch[i,j+1];var c=patch[i+1,j+1];var d=patch[i+1,j];
            bool sky=Mathf.Abs(i+.5f-nx*.5f)<15&&Mathf.Abs(j+.5f-nz*.5f)<atrium/11;
            roof.Face(sky?((i+j)%3==0?"5d828fpane":"486c7dpane"):i%5==0?silver:enamel,a,b,c,d);
            if(!sky)continue;
            Vector3 rise=Vector3.up*.19f;
            roof.Face(silver,a+rise,b+rise,Vector3.Lerp(b,c,.052f)+rise,Vector3.Lerp(a,d,.052f)+rise);
            roof.Face(silver,a+rise,Vector3.Lerp(a,b,.063f)+rise,Vector3.Lerp(d,c,.063f)+rise,d+rise);
        }
        roof.Bake(this,"环球中心 · 波浪屋面",city);
        for(int side=0;side<4;side++){
            var wall=new Batch();
            int count=side%2==1?144:112;
            var outward=centreFrame*Q(180-90*side)*Vector3.forward;
            for(int i=0;i<count;i++){
                float t=(float)i/count,t1=(float)(i+1)/count;
                Vector3 Lip(float k)=>side==0?Roof(k,0):side==1?Roof(1,k):side==2?Roof(1-k,1):Roof(0,1-k);
                var a=Lip(t);var b=Lip(t1);
                var face=Right(Flat(b-a));
                float arch=side%2==1?Mathf.Exp(-Mathf.Pow((t-.5f)*5,2)):0;
                Vector3 At(float u,float y,float projection){
                    var p=Vector3.Lerp(a,b,u);
                    float fraction=y/p.y;
                    // Inclined curtain wall, shallow bow under the projecting eave.
                    return Flat(p)+Vector3.up*y+outward*(projection-3.6f*fraction+1.7f*Mathf.Sin(fraction*Mathf.PI)*arch);
                }
                void Panel(string id,float bottom,float top,float offset,float left=0,float right=1){
                    wall.Face(id,At(left,bottom,offset),At(left,top,offset),At(right,top,offset),At(right,bottom,offset));
                }
                void Band(string id,float h,float h1,float depth,float depth1){
                    wall.Face(id,a+Vector3.up*h+outward*depth,a+Vector3.up*h1+outward*depth1,
                        b+Vector3.up*h1+outward*depth1,b+Vector3.up*h+outward*depth);
                }
                Band(shade,-4,-2.8f,-4.3f,1.6f);
                Band(silver,-2.8f,-2.51f,1.6f,3.1f);
                Band(enamel,-2.51f,-.22f,3.1f,3.45f);
                Band(enamel,-.22f,0,3.45f,0);
                float cap=Mathf.Max(a.y,b.y)-2.98f;
                for(int floor=0;floor<26;floor++){
                    float y=floor*3.8f;
                    if(y>=cap)break;
                    float h=Mathf.Min(y+3.8f,cap);
                    int hue=(i*73+floor*193+i*floor*29)%19;
                    string pane=y<7.6f?"1e353epane":y<19?"315464pane":
                        y<38?(hue<3?"355b6apane":"3e6371pane"):hue<5?"416878pane":hue<13?"4d7483pane":"567e8cpane";
                    Panel(pane,y,h,.02f);
                    Panel(steel,y,Mathf.Min(h,y+.23f),.089f);
                    if(floor%2==1&&arch<.7f){
                        Panel(silver,y,Mathf.Min(h,y+.24f),.44f);
                        wall.Face(shade,At(0,y,.06f),At(0,y,.44f),At(1,y,.44f),At(1,y,.06f));
                    }
                    if(hue<2&&floor>2&&h-y>1.8f)Panel("263f4cpane",y+.33f,y+1.34f,.129f,.07f,.51f);
                    Panel(i%5==0?silver:steel,y,h,.157f,0,i%5==0?.069f:.036f);
                }
                if(i%4==0){
                    var p=Flat(a)+face*.15f;
                    wall.Box(silver,p+Vector3.up*8.45f,P(.64f,16.9f,.79f),Yaw(face));
                    wall.Box(shade,p+Vector3.up*.66f,P(.87f,1.32f,.98f),Yaw(face));
                }
            }
            wall.Bake(this,"环球中心 · 幕墙 "+side,city);
        }
        Forecourt(data);
    }
    void Forecourt(string[][] data){
        var b=new Batch();
        void Box(string id,float x,float y,float z,float w,float h,float d)=>
            b.Box(id,CentrePoint(x,y,z),P(w,h,d),centreYaw);
        void Obstacle(float x,float z,float w,float d)=>Solid(CentrePoint(x,0,z),w,d,centreYaw);
        // East plaza paving stays below the OSM access lanes. Traffic uses the
        // same directed graph and parking records as the rest of the district.
        Box("9a9d97",350,.003f,0,323,.012f,551);
        for(int j=-33;j<=33;j++)Box("707579",351,.012f,j*8,316,.004f,.15f);
        for(int j=0;j<33;j++)Box("707579",229+j*8,.012f,0,.16f,.004f,541);
        for(int j=-2;j<=2;j++){
            float span=134-11*j;
            Box("354b54",218,10+j*1.2f,0,14,.59f,span);
            Box("dbe2e4",225.2f,10+j*1.2f,0,1,.69f,span);
            Box("8e9eaa",226.2f-j*.5f,10.32f+j*1.2f,0,3,.14f,span);
        }
        for(int j=-5;j<=5;j++){
            Box("afbdc0",223,4,j*14,.92f,8,.92f);Obstacle(223,j*14,.97f,.97f);
            if(j==5)continue;
            float z=j*14+7;
            Box("162f3bpane",213,3.57f,z,2.2f,7.14f,13.91f);Obstacle(213,z,2.3f,14);
            for(int l=-3;l<=3;l++){
                Box("a8b8bc",214.24f,3.23f,z+1.85f*l,.18f,6.46f,.12f);
                Box("facd82!",214.37f,5.8f,z+1.85f*l,.094f,.085f,1.7f);
            }
            Box("e4e5de",214.24f,3.72f,z,.24f,.22f,13.85f);
        }
        PlazaGround(b,data);
        foreach(var row in data.Where(r=>r[0]=="Title"||r[0]=="Retail"||r[0]=="Latin")){
            bool main=row[0]=="Title";
            var tri=row[1].Split(';').Select(Point).ToArray();
            Vector3 Glyph(int k,float depth)=>CentrePoint(215.2f+depth,tri[k].z,tri[k].x);
            b.Face(main?"f0bd59":"ead39c",Glyph(0,.72f),Glyph(1,.72f),Glyph(2,.72f),Glyph(2,.72f));
            b.Face("433f36",Glyph(0,0)-Vector3.up*.34f,Glyph(1,0)-Vector3.up*.34f,Glyph(2,0)-Vector3.up*.34f,Glyph(2,0)-Vector3.up*.34f);
        }
        for(int side=-1;side<=1;side+=2){
            for(int row=0;row<2;row++)for(int i=0;i<11;i++){
                float x=245+row*28,z=side*(47+i*20);
                var p=CentrePoint(x,0,z);
                if(plazaLanes.Hits(new Hull(p,centreYaw,4,8))||roadSurface.Hits(new Hull(p,centreYaw,4,8))||solids.Hits(Foot(p)))continue;
                Box("757975",x,.19f,z,5.2f,.38f,13);
                Box("435439",x,.41f,z,4.8f,.13f,12.6f);
                Obstacle(x,z,5.2f,13);
                foreach(float offset in new[]{-3.5f,3.5f})Tree(b,CentrePoint(x,0,z+offset),1.32f+.14f*Mathf.Sin(z+offset));
                Hedge(b,b.Trim(p),p+Vector3.up*.4f,centreFrame*Vector3.forward,12,2.23f,.53f);
                Box("93765c",x+2.54f,.45f,z,.58f,.16f,6.8f);
            }
            for(int j=0;j<6;j++){
                float z=side*(18+j*4);
                Box("bdc9c9",247,6.7f,z,.142f,13.4f,.142f);Obstacle(247,z,.22f,.22f);
                Box("586066",247,.34f,z,.67f,.68f,.67f);
            }
        }
        plazaTrees.AddRange(b.trees);
        b.Bake(this,"锦城广场 · 东入口",city);
        Debug.Log($"AUDIT centre outline {centreOutline.Length-1} trees {plazaTrees.Count} entrance {centreOutline[15]}");
    }

    readonly Grid plazaLanes=new();
    Vector3[] gardenLoop;
    int plazaCars;
    void PlazaGround(Batch b,string[][] data){
        Vector3[] Points(string[] row)=>row[1].Split(';').Select(Point).ToArray();
        // Keep service aisles and walking paths separate from the AI through-road graph.
        foreach(var row in data){
            string key=row[0];
            if(key=="LotFace"||key=="MeadowFace"){
                var a=Points(row);var up=Vector3.up*.017f;
                b.Face(key=="LotFace"?"414650":"728459",a[0]+up,a[1]+up,a[2]+up,a[2]+up);
                continue;
            }
            if(key!="Loop"&&key!="Link"&&key!="Aisle"&&key!="Lot")continue;
            var path=Points(row);
            bool asphalt=key=="Aisle",border=key=="Lot";
            if(key=="Loop")gardenLoop=path;
            float half=asphalt?2.86f:border?.19f:1.81f;
            for(int j=1;j<path.Length;j++){
                var a=path[j-1];var z=path[j];var f=(z-a).normalized;
                plazaLanes.Add(new Hull((a+z)*.5f,Yaw(f),half+.56f,(z-a).magnitude*.5f+.28f));
                b.Strip(asphalt?"414650":border?"bbc0b8":"9a9d97",a-f*.33f,z+f*.33f,2*half,border?.042f:.026f);
                if(border)continue;
                var r=Right(f);
                for(int k=-1;k<=1;k+=2){
                    var shift=k*r*(half-.074f);
                    b.Strip(asphalt?"dfded4":"93836d",a+shift-f*.24f,z+shift+f*.24f,.14f,.038f);
                }
                if(key!="Loop")continue;
                var p=(a+z)*.5f;
                // Radial lighting and clipped hedges, with gaps at path forks.
                var outwards=Flat(p-CentrePoint(401,0,-224)).normalized;
                if(CentreUV(p).x<370&&CentreUV(p).z> -201)continue;
                var post=p+outwards*2.36f;
                Solid(post,.19f,.19f);
                b.Box("48535c",post+Vector3.up*.45f,P(.16f,.9f,.16f));
                b.Box("ffedbc!",post+Vector3.up*.81f,P(.18f,.12f,.18f));
                var bank=p+outwards*3.31f;
                Hedge(b,b.Trim(p),bank,f,Mathf.Min(9,(a-z).magnitude*.79f),.73f,.63f);
            }
        }
        // Mapped parking envelope, estimated bays, internal circulation and a clear axial crossing.
        string[] paint={"c4c9ce","e1ddda","33414a","576e84","743e40"};
        var rng=new System.Random(5041);
        for(int row=0;row<7;row++){
            float x=318+18*row;
            for(int side=-1;side<=1;side+=2){
                for(int j=-25;j<=25;j++){
                    if(Mathf.Abs(j)<4||Mathf.Abs(j)>21)continue;
                    float z=j*3;
                    var c=CentrePoint(x+side*3,.046f,z);
                    var f=centreFrame*Vector3.right*side;
                    var r=centreFrame*Vector3.forward;
                    b.Strip("dfded4",c-f*2.71f+r*1.5f,c+f*2.71f+r*1.5f,.105f,0);
                    if(j==-21||j==4)b.Strip("dfded4",c-f*2.71f-r*1.5f,c+f*2.71f-r*1.5f,.105f,0);
                    if(rng.NextDouble()>.074)continue;
                    if(roadSurface.Hits(new Hull(c,centreYaw,2.54f,1.2f)))continue;
                    // Reuse the existing traffic car and collision footprint.
                    float heading=centreYaw+90*side;
                    Saloon(city,c,heading,paint[rng.Next(paint.Length)]);
                    solids.Add(Sedan(c,heading));plazaCars++;
                }
                b.Strip("e7a430",CentrePoint(x,.047f,side*64.5f),CentrePoint(x,.047f,side*10.5f),.11f,0);
                var bed=CentrePoint(x,0,side*7.3f);
                b.Box("bbc0b8",bed+Vector3.up*.144f,P(11.5f,.288f,3.3f),centreYaw);
                Solid(bed,11.5f,3.3f,centreYaw);
                Hedge(b,b.Trim(bed),bed+Vector3.up*.24f,centreFrame*Vector3.right,11,1.38f,.55f);
                for(int a=-1;a<=1;a+=2)Tree(b,bed+centreFrame*Vector3.right*3.51f*a,1.03f+.13f*side);
            }
        }
        for(int i=0;i<147;i++){
            float x=311+rng.Next(157),z=-117-rng.Next(158);
            var p=CentrePoint(x,0,z);
            if(plazaLanes.Hits(new Hull(p,0,2,2))||solids.Hits(new Hull(p,0,3,3)))continue;
            if((p-CentrePoint(401,0,-224)).sqrMagnitude<40*40)continue;
            Tree(b,p,.91f+.43f*(float)rng.NextDouble());
        }
        // North planting returns stop before the service lanes.
        for(int j=0;j<4;j++){
            var bed=CentrePoint(323+39*j,0,214);
            b.Box("728459",bed+Vector3.up*.012f,P(31,.013f,107),centreYaw);
            for(int i=-6;i<=6;i++)
                Tree(b,bed+centreFrame*XZ(9*Mathf.Sin(i+j),i*7.8f),1.23f+.21f*Mathf.Sin(i*35+j));
        }
        Debug.Log($"AUDIT plaza aisles {data.Count(r=>r[0]=="Aisle")} parked {plazaCars} loop {gardenLoop.Length}");
    }
}
