using UnityEngine;

public partial class Chengdu {
    // Local station and dry-side offset on the Jiangtan reach. The footway
    // is inferred. The habitat itself follows the original shoreline vertices.
    static readonly Vector3 reedOrigin=XZ(-1696.82f,7396.75f);
    static readonly Vector3 reedAxis=XZ(.804f,-.595f).normalized;
    static readonly Vector3 reedLand=Right(reedAxis);
    static Vector3 ReedPoint(float t,float d,float y=0)=>reedOrigin+reedAxis*t+reedLand*d+Vector3.up*y;
    static bool InReach(Vector3 p){
        var v=p-reedOrigin;
        return Mathf.Abs(Vector3.Dot(v,reedAxis))<64&&Mathf.Abs(Vector3.Dot(v,reedLand))<3;
    }
    static Vector3 Strand(float t){
        float u=Mathf.Clamp01((Mathf.Abs(t)-44)/15);
        return ReedPoint(t,2.65f+.22f*Mathf.Sin(t*.13f)+(t>0?7.1f:5.8f)*u*u,.04f);
    }
    // Draw the same polylines on both north-up maps, beneath return guidance.
    void RiverWays(bool small){
        var o=small?MapEye:mapCentre;
        float scale=small?1.12f:pixelsPerMetre;
        int w=small?MapWidth:ChartW,h=small?MapHeight:ChartH;
        var d=o-reedOrigin;
        var data=small?mapPixels:chartData;
        Vector2 At(Vector3 v)=>new Vector2(w*.5f+(v.x-o.x)*scale,h*.5f+(v.z-o.z)*scale);
        Color32 path=ColorOf("a1d7c4"),deck=ColorOf("dcc4a1");
        void Line(Vector3 a,Vector3 b,Color32 c)=>Stroke(data,w,h,At(a),At(b),small?3:4,c);
        if(Mathf.Abs(o.x-RingCentre.x)*scale<w*.5f+95*scale&&Mathf.Abs(o.z-RingCentre.z)*scale<h*.5f+95*scale&&scale>.12f){
            Line(RingCentre+RingGateAxis(2)*75,RingCentre+RingGateAxis(2)*78,path);
            Line(RingCentre+RingGateAxis(2)*78,CoffeePoint(4,0,4),path);
            Line(CoffeePoint(4,0,4),CoffeePoint(0,0,1.85f),path);
            for(int i=0;i<64;i++)Line(RingCentre+RingRay(i*4*RingArc)*50,RingCentre+RingRay((i+1)*4*RingArc)*50,deck);
            if(scale>.8f)for(int k=0;k<4;k++){
                if(k==2)continue;
                var stair=spirals[k];
                Line(stair.Landing(0,50),stair.Tread(0),deck);
                for(int j=0;j<SpiralSteps;j+=3)Line(stair.Tread(j),stair.Tread(j+3),deck);
            }
            for(int i=0;i<4;i++)Line(RingCentre+RingGateAxis(i)*50,RingCentre+RingGateAxis(i)*(55+GateRun(i)),deck);
        }
        if(Mathf.Abs(o.x+3850)*scale<w*.5f+164*scale&&Mathf.Abs(o.z-10055)*scale<h*.5f+32*scale){
            Line(RingCentre+RingGateAxis(1)*71,XZ(-3760,10056),path);
            Line(XZ(-3760,10056),XZ(-3945,10052),path);
            Line(XZ(-3945,10052),XZ(-3945,10071),path);
            Line(XZ(-3930,10052),MallBench,deck);
        }
        if(LeafActive){
            var steps=LeafPath;
            Color32 gold=ColorOf("f2bc70");
            bool bridge=DeckLeg(out var coil,out int next,out _,out _,out int gate,out float arc);
            var leafPin=steps[^1];
            if(bridge&&coil.top>0){
                var point=foot;
                for(int j=next;j>=0;j--){
                    var t=coil.Tread(j);Line(point,t,gold);point=t;
                }
                var end=coil.Landing(0,50);
                Line(point,end,gold);
                if(gardenGuide==3)leafPin=end;
            }
            bool mall=gardenGuide==4&&OnMallLink;
            if(!bridge)for(int j=1;j<steps.Length;j++)Line(steps[j-1],steps[j],gold);
            else if(gardenGuide!=3){
                var tail=gate==2?coffeePath:ringBack;
                for(int j=gate==2?tail.Length-3:1;j<tail.Length;j++)Line(tail[j-1],tail[j],gold);
            }
            if(mall||bridge&&gardenGuide!=3){
                if(mall){
                    for(int j=1;j<mallLink.Length;j++)Line(mallLink[j-1],mallLink[j],gold);
                    arc=Mathf.PI;
                }
                int n=Mathf.CeilToInt(Mathf.Abs(arc)/.1f);
                float angle=(2*gate+1)*Mathf.PI*.25f;
                var last=RingCentre+RingRay(angle)*50;
                for(int j=1;j<=n;j++){
                    var point=RingCentre+RingRay(arc*j/n+angle)*50;
                    Line(last,point,gold);last=point;
                }
            }
            var pinPoint=At(leafPin);
            Stroke(data,w,h,pinPoint,pinPoint,small?11:17,Ink);
            Stroke(data,w,h,pinPoint,pinPoint,small?7:11,gold);
        }
        if(Mathf.Abs(d.x)>250+w*.5f/scale||Mathf.Abs(d.z)>480+h*.5f/scale)return;
        for(int j=-59;j<59;j+=2)Line(Strand(j),Strand(j+2),path);
        void Bridge(Span[] line){
            for(int j=1;j<line.Length;j++)Line(line[j-1].p,line[j].p,deck);
        }
        for(int j=7;j<460;j+=3)Line(NorthWalk(j),NorthWalk(j+3),path);
        for(int j=1;j<bridgeSquare.Length;j++)Line(bridgeSquare[j-1],bridgeSquare[j],path);
        for(int i=0;i<watersideSeats.Length;i++){
            var v=watersideSeats[i].p;
            Line(NorthWalk(ShelterAt(i)),v,path);
            var c=At(v);
            Stroke(data,w,h,c,c,small?12:18,Ink);Stroke(data,w,h,c,c,small?8:12,path);
        }
        Line(NorthWalk(theatreStation),stageMark,path);
        var theatre=At(stageMark);
        Stroke(data,w,h,theatre,theatre,small?13:19,Ink);
        Stroke(data,w,h,theatre,theatre,small?9:13,ColorOf("f0a75a"));
        for(int k=0;k<parkLink.Length;k++)for(int i=1;i<parkLink[k].Length;i++)
            Line(parkLink[k][i-1],parkLink[k][i],k<2?deck:path);
        Bridge(lowerBridge);Bridge(upperBridge);
        if(CreekActive){
            var route=gardenGuide==1?creekOut:creekHome;
            Color32 guide=ColorOf("f2bc70");
            for(int i=1;i<route.Length;i++)Line(route[i-1],route[i],guide);
            var target=At(route[^1]);
            Stroke(data,w,h,target,target,small?11:17,Ink);
            Stroke(data,w,h,target,target,small?7:11,guide);
        }
        var pin=At(reedOrigin+reedLand*4);
        Stroke(data,w,h,pin,pin,13,Ink);Stroke(data,w,h,pin,pin,9,path);
    }
    readonly Hull[] riverSeats=new Hull[2];
    void StrandLayout(){
        for(int t=-59;t<59;t++){
            var a=Strand(t);var b=Strand(t+1);
            parkTrails.Add(new Hull((a+b)*.5f,Yaw(b-a),1.6f,1));
        }
        parkTrails.Add(new Hull(ReedPoint(0,4),Yaw(reedAxis),1.9f,6.8f));
    }
    void StrandWalk(Batch b){
        float yaw=Yaw(reedAxis);
        if(b!=null){
            var trim=b.Trim(reedOrigin);
            Vector3 Rim(float t,float w)=>Strand(t)+Right(Strand(t+.1f)-Strand(t-.1f))*w;
            for(int i=-118;i<118;i++){
                float t=i*.5f;
                void Band(string c,float x,float z){
                    b.Face(c,Rim(t,x),Rim(t+.5f,x),Rim(t+.5f,z),Rim(t,z));
                }
                Band("9a9d97",-1.22f,1.22f);
                Band("636d71",-1.36f,-1.22f);Band("636d71",1.22f,1.36f);
                if(i%3==0)trim.Strip("707579",Rim(t,-1.21f),Rim(t,1.21f),.014f,.003f);
            }
            // Low planting islands between the canopy and the walking strip.
            // Leave the two turn-ins and both bench approaches open.
            for(int i=-214;i<=214;i++){
                float t=i*.21f;
                float mass=.46f+.33f*Mathf.Sin(t*.52f)+.19f*Mathf.Sin(t*1.21f);
                if(mass<.18f)continue;
                float phase=i*2.39996f;
                float centre=6.34f+.39f*Mathf.Cos(t*.37f);
                for(int j=0;j<4;j++){
                    float angle=phase+j*1.71f;
                    var tilt=reedLand*Mathf.Cos(angle)+reedAxis*Mathf.Sin(angle);
                    float h=.19f+mass*(.29f+.19f*Mathf.Sin(i*.71f));
                    var p=ReedPoint(t,centre+.72f*Mathf.Cos(angle),h*.54f);
                    var normal=(Vector3.up+tilt).normalized;
                    trim.Spray(j<2?"63855aspray":"89a267spray",p,Right(tilt)*.44f,normal*h,normal);
                    if(i%4==0&&j==1)trim.Spray("b96547spray",p+Vector3.up*h*.5f,Right(tilt)*.27f,normal*.25f,normal);
                }
            }
            b.Box("a2a4a3slate",ReedPoint(0,4.2f,.015f),P(2.6f,.064f,12),yaw);
        }
        for(int j=0;j<2;j++){
            var p=ReedPoint(j==0?-3:3,4.54f,.047f);
            var seat=riverSeats[j]=new Hull(p,Yaw(-reedLand),1.35f,.385f);
            if(b==null){lowFurniture.Add(seat);walkOnly.Add(seat);continue;}
            for(int i=0;i<7;i++)b.Box("97623ewood",p+seat.f*(.27f-i*.088f)+Vector3.up*.403f,P(.08f,.052f,2.65f),yaw);
            for(int i=0;i<4;i++)b.Box("865337wood",p-seat.f*(.27f+i*.027f)+Vector3.up*(.55f+i*.094f),P(.052f,.08f,2.65f),yaw);
            for(int i=-1;i<=1;i+=2){
                var leg=p+reedAxis*i;
                b.Box("636d71",leg+Vector3.up*.19f,P(.49f,.38f,.21f),yaw);
                b.Box("354044",leg-seat.f*.405f+Vector3.up*.45f,P(.087f,.9f,.066f),yaw);
            }
        }
        for(int i=-4;i<=4;i++){
            var p=Strand(i*11)+reedLand*(i==0?2.53f:1.68f);
            if(b==null){
                Solid(p,.22f,.22f,yaw);RegisterLamp(p+Vector3.up*.72f-reedLand*.21f,5);
            }else{
                b.Box("354044",p+Vector3.up*.29f,P(.16f,.61f,.16f),yaw);
                b.Box(bridgeAmber,p+Vector3.up*.641f,P(.135f,.103f,.135f),yaw);
                b.Box("354044",p+Vector3.up*.716f,P(.177f,.05f,.177f),yaw);
            }
        }
    }
    // Irregular sloping cobbles, darker wet skirt, clusters of reed blades
    // with drooping tips and terminal plumes. All geometry is tile-local.
    void ReedMargin(Batch b,Vector3 a,Vector3 z,bool creek=false){
        var mid=(a+z)*.5f;var f=(z-a).normalized;var land=Right(f);
        var trim=b.Trim(mid);var up=Vector3.up;
        var random=new System.Random(Mathf.RoundToInt(a.x*100));
        float R()=>(float)random.NextDouble();
        float len=Vector3.Distance(a,z);
        if(!creek)for(float t=3.3f;t<len-1.1f;t+=8.7f)
            FlowerDrift(trim,a+f*t+land*.39f+up*.05f,f,1.62f,true);
        b.Strip("728459",a-f*.04f,z+f*.04f,1.28f,.025f);
        void Rock(Vector3 p,float w,float h){
            float phase=R()*6;
            Vector3 Edge(int i){
                float v=i*Mathf.PI/4;
                return w*(f*Mathf.Cos(v)+land*(Mathf.Sin(v)*.74f))*(1+.17f*Mathf.Sin(phase+3*v));
            }
            float lift=R()*.22f;
            var cap=p+up*h;
            for(int i=0;i<8;i++){
                var x=Edge(i);var y=Edge(i+1);
                var j=p+x+up*h*.31f;var k=p+y+up*h*.31f;
                var l=cap+x*.63f+up*lift*x.x;var m=cap+y*.63f+up*lift*y.x;
                b.Face("5d6262",p+x-up*.06f,p+y-up*.06f,k,j);
                b.Face("707579",j,k,m,l);b.Face("9a9d97",l,m,cap,cap);
            }
        }
        for(float t=.08f;t<len;t+=creek?.46f:.32f){
            var p=a+f*t;
            if(creek&&bridgeZone.Hits(new Hull(p,0,.9f,.9f)))continue;
            float s=creek?p.z+p.x*.72f:Vector3.Dot(p-reedOrigin,reedAxis);
            float mass=.46f+.32f*Mathf.Cos(s*.59f+1.2f)+.21f*Mathf.Sin(s*1.68f);
            float gap=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,6,Mathf.Abs(s)));
            float depth=.17f+(.39f+mass*1.43f)*gap;
            Rock(p-land*(.03f+R()*.18f),.23f+.19f*R(),.12f+.22f*R());
            if(R()<.62f)Rock(p-land*(.45f+depth*R()),.13f+.2f*R(),.065f+.14f*R());
            if(gap*mass<.12f)continue;
            for(int j=0;j<3;j++){
                var root=p-land*(.18f+depth*R())+f*(R()-.5f)*.42f;
                float h=.27f+gap*mass*(.52f+.62f*R());
                for(int i=0;i<9;i++){
                    float v=i*2.4f+R();
                    var reach=(Mathf.Cos(v)*f+Mathf.Sin(v)*land);
                    var cross=Right(reach)*(.012f+R()*.013f);
                    var elbow=root+h*(up*(.4f+.3f*R())+reach*.15f);
                    var tip=elbow+h*(up*(.49f-R()*.55f)+reach*(.11f+.21f*R())+f*.08f);
                    string c=i<3?"558066":i<6?"758553":"9d9b60";
                    trim.Face(c,root-cross,root+cross,elbow+cross,elbow-cross);
                    trim.Face(c,root+cross,root-cross,elbow-cross,elbow+cross);
                    trim.Face(c,elbow-cross,elbow+cross,tip,tip);
                    trim.Face(c,elbow+cross,elbow-cross,tip,tip);
                }
                if(R()>.56f)continue;
                var stalk=root+h*(up*1.09f+f*.1f);
                RailTube(trim,root,stalk,.009f,"9d9b60");
                for(int i=0;i<6;i++){
                    var dir=(f*Mathf.Cos(i*2.4f)+land*Mathf.Sin(i*2.4f));
                    var basePt=stalk+up*(i*.025f);
                    var tip=basePt+up*.115f+dir*.051f+f*.04f;
                    var w=Right(dir)*.019f;
                    trim.Face("d5c297",basePt-w,basePt+w,tip,tip);
                    trim.Face("d5c297",basePt+w,basePt-w,tip,tip);
                }
            }
        }
    }
}
