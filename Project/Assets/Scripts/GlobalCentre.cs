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
        // Local coordinates follow the mapped podium. Only the upper shell
        // flares outward. Keep the east crest higher than the glazed dome.
        float Crest(float u,float v){
            float z=Mathf.Abs(2*v-1);
            float wave=Mathf.Sin(z*1.97f);
            float main=height-.1f-33*wave*wave+8*Mathf.Pow(z,6);
            float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.67f,1,u));
            return main+edge*(22.1f-4*wave*wave);
        }
        Vector3 Wing(Vector3 p){
            float t=Mathf.SmoothStep(0,1,(p.x-50)/177);
            return centreFrame*XZ(0,Mathf.Sign(p.z)*36*t*Mathf.SmoothStep(0,1,(Mathf.Abs(p.z)-119)/158));
        }
        Vector3 Roof(float u,float v){
            var a=Vector3.Lerp(Edge(3,1-v),Edge(1,v),u);
            var b=Vector3.Lerp(Edge(0,u),Edge(2,1-u),v);
            var c=Vector3.Lerp(Vector3.Lerp(coords[0],coords[10],u),Vector3.Lerp(coords[28],coords[21],u),v);
            var s=a+b-c;
            return CentrePoint(s.x,Crest(u,v),s.z)+Wing(s);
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
            if(!sky){
                if(i%2==0){
                    var up=Vector3.up*.136f;
                    roof.Face(silver,a+up,b+up,Vector3.Lerp(b,c,.025f)+up,Vector3.Lerp(a,d,.025f)+up);
                }
                continue;
            }
            Vector3 rise=Vector3.up*.19f;
            roof.Face(silver,a+rise,b+rise,Vector3.Lerp(b,c,.052f)+rise,Vector3.Lerp(a,d,.052f)+rise);
            roof.Face(silver,a+rise,Vector3.Lerp(a,b,.063f)+rise,Vector3.Lerp(d,c,.063f)+rise,d+rise);
        }
        Debug.Log($"TIDE east {patch[nx,nz/2].y:F1} dome {patch[nx/2,nz/2].y:F1}");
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

                var da=Wing(Edge(side,t));var db=Wing(Edge(side,t1));
                float arch=side%2==1?Mathf.Exp(-Mathf.Pow((t-.5f)*5,2)):0;
                Vector3 At(float u,float y,float projection){
                    var p=Vector3.Lerp(a,b,u);
                    float fraction=y/p.y;
                    // Inclined curtain wall, shallow bow under the projecting eave.
                    var flare=Vector3.Lerp(da,db,u);
                    float lean=Mathf.InverseLerp(29,p.y-11,y);
                    return Flat(p)-flare*(1-lean)+Vector3.up*y+
                        outward*(projection-1.6f*fraction+1.12f*Mathf.Sin(fraction*Mathf.PI)*arch);
                }
                void Panel(string id,float bottom,float top,float offset,float left=0,float right=1){
                    wall.Face(id,At(left,bottom,offset),At(left,top,offset),At(right,top,offset),At(right,bottom,offset));
                }
                // Mitre both ends so adjacent eave bands share their corner.
                var edgeA=outward+(i==0?Q(90)*outward:Vector3.zero);
                var edgeB=outward+(i==count-1?Q(-90)*outward:Vector3.zero);
                void Band(string id,float h,float h1,float depth,float depth1){
                    wall.Face(id,a+Vector3.up*h+edgeA*depth,a+Vector3.up*h1+edgeA*depth1,
                        b+Vector3.up*h1+edgeB*depth1,b+Vector3.up*h+edgeB*depth);
                }
                // Stacked pale fascia and recessed shadow gaps return around
                // each end. End walls meet at a common extended eave corner.
                for(int k=0;k<5;k++){
                    float y=-2.46f*k;
                    Band(enamel,y-1.72f,y,3.5f-k*.38f,3.82f-k*.38f);
                    Band(k==1||k==4?bridgeBlue:steel,y-2.46f,y-1.72f,3.12f-k*.38f,3.5f-k*.38f);
                }
                Band(enamel,0,0,0,3.82f);
                Band(shade,-12.3f,-12.3f,1.6f,-2.6f);
                if(i==0){
                    for(int k=0;k<18;k++){
                        float y=(a.y-11)*k/18,y1=(a.y-11)*(k+1)/18;
                        var p=At(0,y,.19f);var q=At(0,y1,.19f);
                        var edge=Q(90)*outward;
                        var d0=(edge-outward)*(.19f-1.6f*y/a.y);
                        var d1=(edge-outward)*(.19f-1.6f*y1/a.y);
                        wall.Face(steel,p+d0-edge*.52f,q+d1-edge*.52f,q-outward*.52f,p-outward*.52f);
                    }
                }
                float cap=Mathf.Max(a.y,b.y)-9.2f;
                if(side==1){
                    EastCurtain(wall,i,cap,At);
                    continue;
                }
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
                    var p=Flat(a)-da+face*.15f;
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
        PlazaGround(b,data);
        SeaEntrance(b,data);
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
                float z=side*(53+j*4);
                Box("bdc9c9",239,6.7f,z,.142f,13.4f,.142f);Obstacle(239,z,.67f,.67f);
                Box("586066",239,.34f,z,.67f,.68f,.67f);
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
