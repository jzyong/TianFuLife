using UnityEngine;
using System.Collections.Generic;
using System.Linq;
public partial class Chengdu{
    class Track {
        public string name;
        public List<Vector3> line=new List<Vector3>();
        public List<float> dist=new List<float>();
        public List<(string name,float d)> stops=new List<(string,float)>();
        public float length=>dist.Last();
        public bool loop;
        public void Add(Vector3 p){
            if(line.Count>0&&(line.Last()-p).sqrMagnitude<.001f)return;
            dist.Add(line.Count==0?0:length+Vector3.Distance(line.Last(),p));line.Add(p);
        }
        public Vector3 Sample(float d){
            if(loop)d=Mathf.Repeat(d,length);
            int i=dist.BinarySearch(d);if(i<0)i=~i;
            i=Mathf.Clamp(i,1,line.Count-1);
            return Vector3.LerpUnclamped(line[i-1],line[i],(d-dist[i-1])/(dist[i]-dist[i-1]));
        }
        public float Heading(float d)=>Yaw(Sample(d+3)-Sample(d-3));
    }
    List<Track> rails=new List<Track>();
    Track active=>rails[s.line];
    Transform[] wagons=new Transform[3];
    List<Transform> panels=new List<Transform>();
    Transform railsRoot;
    void ReadTracks(){
        foreach(var row in Rows("Rails")){
            var t=new Track{name=row[0]};
            foreach(var v in row[1].Split(';'))t.Add(Point(v)+Vector3.up*9);
            foreach(var v in row[2].Split(';')){var z=v.Split(',');t.stops.Add((z[0],Parse(z[1])));}
            rails.Add(t);
        }
        for(int k=0;k<3;k++){
            var t=new Track{name=new[]{"湖畔环线","工场环线","蒸汽环线"}[k],loop=true};
            for(int j=0;j<=160;j++){
                float a=j*Mathf.PI/80;t.Add(P(10020+(83+12*k)*Mathf.Sin(a),.4f,(85+12*k)*Mathf.Cos(a)));
            }
            t.stops.Add(("乐园站",0));t.stops.Add(("工场站",t.length*.5f));rails.Add(t);
        }
    }
    void ResetRail(){
        s.line=park?(s.car==16?5:s.car==14?4:3):s.car==15?(s.line==1?1:0):2;
        s.p=active.Sample(0);s.yaw=active.Heading(0);
    }
    void RailMesh(){
        var b=new Batch();var t=active;
        for(int j=1;j<t.line.Count;j++){
            Vector3 a=t.line[j-1],d=t.line[j],f=(d-a).normalized;
            float length=(d-a).magnitude;
            b.Strip("60666b",a-f,d+f,4,-.12f);
            foreach(int k in new[]{-1,1}){
                var o=Right(f)*.72f*k;b.Strip("b9b9b7metal",a+o-f*.8f,d+o+f*.8f,.11f,.02f);
            }
            if(!park)for(float m=0;m<length;m+=32)b.Box("959899",a+f*m-P(0,4.71f,0),P(1.6f,9,2.4f));
        }
        for(float d=-60;d<t.length+70;d+=2f)b.Box("484749",t.Sample(d)-P(0,.082f,0),P(2.7f,.095f,.21f),t.Heading(d));
        foreach(var stop in t.stops){
            var q=Q(t.Heading(stop.d));var p=t.Sample(stop.d);
            void Station(string c,Vector3 offset,Vector3 size)=>b.Box(c,p+q*offset,size,t.Heading(stop.d));
            Station("bab7b2",P(4,.38f,-16),P(4.6f,1,79));
            Station("f1b840",P(2,.91f,-16),P(.25f,.05f,79));
            Station("cfd3d6",P(4,5.3f,-16),P(6,.28f,78));
            if(t==rails[1]&&stop.name=="中和"){
                // Modular test platform. Placement follows chainage, elevation and design are illustrative.
                Station("495660",P(6.14f,2.36f,-16),P(.13f,3.03f,78));
                Station("f2eade",P(6.04f,2.51f,-16),P(.1f,2.73f,78));
                Station("ba7539",P(5.965f,2.96f,-16),P(.09f,.32f,78));
                Station("293039",P(2.01f,5.23f,-16),P(.13f,.44f,78));
                Station("f1b840",P(1.93f,5.12f,-16),P(.045f,.068f,78));
                for(int i=-54;i<23;i++){
                    Station("48535c",P(3.99f,.89f,i),P(4.32f,.024f,.025f));
                    Station("ced7d2",P(3.91f,5.03f,i),P(4.21f,.18f,.065f));
                    if(i%4==0)Station("d3d9da",P(5.91f,2.91f,i),P(.24f,4,.22f));
                    if(i%12!=0)continue;
                    Station("3d494f",P(3.795f,4.32f,i),P(2.45f,.57f,.16f));
                    Station("e8f6ef!",P(3.795f,4.33f,i+.092f),P(1.67f,.065f,.025f));
                    for(int j=-1;j<=1;j++){
                        Station("7a8f99",P(5.38f,1.35f,i+j*.61f),P(.58f,.096f,.585f));
                        Station("7a8f99",P(5.63f,1.613f,i+j*.61f),P(.095f,.59f,.585f));
                        Station("495660",P(5.38f,1.1f,i+j*.61f),P(.14f,.46f,.13f));
                    }
                }
                for(int j=0;j<4;j++){
                    float cut=-j*16.3f;
                    for(int k=-1;k<=1;k+=2){
                        float z=cut+k*4.55f;
                        Station("34414d",P(1.884f,1.49f,z),P(.097f,1.22f,6.96f));
                        Station("b2babf",P(1.884f,2.13f,z),P(.148f,.11f,6.97f));
                        Station("d07936",P(1.81f,1.86f,z),P(.058f,.082f,6.97f));
                        for(int i=-2;i<=2;i++)Station("93a7b5",P(1.81f,1.51f,z+i*1.39f),P(.052f,1.26f,.054f));
                    }
                }
            }
            for(int x=-50;x<22;x+=10){
                Station("68747d",P(5,3,x),P(.35f,4.6f,.35f));
                Station("167874",P(4.8f,3.4f,x),P(.23f,1.15f,3.6f));
                Station("fafbff!",P(3,5.12f,x),P(.15f,.09f,5));
            }
        }
        railsRoot=b.Bake(this,"Tracks",s.root).transform;
    }
    void ClearRail(){
        if(railsRoot){Destroy(railsRoot.GetComponent<MeshFilter>().sharedMesh);Destroy(railsRoot.gameObject);}
        for(int i=0;i<wagons.Length;i++)if(wagons[i])Destroy(wagons[i].gameObject);
    }
    void TrainModel(){
        RailMesh();panels.Clear();
        for(int i=-1;i<3;i++){
            var p=i==-1?body:wagons[i]=Root("Carriage",s.root);
            string c=new[]{"e7ebee","407262","814832","c2c7ce","222932"}[s.car-12];
            void Box(string color,float x,float y,float z,float w,float h,float d)=>Part(p,color,P(x,y,z),P(w,h,d));
            Box("242a31",0,.63f,0,2.64f,.42f,15.3f);
            foreach(int a in new[]{-1,1}){
                Box("17191c",0,.39f,5*a,2.42f,.65f,3);
                for(int j=-1;j<=1;j+=2)Part(p,"282b30",P(0,.39f,5*a+j),P(.82f,1.26f,.82f),0,false,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(0,0,90);
            }
            if(s.car==16&&i==-1){
                Part(p,c,P(0,1.86f,1),P(2.45f,5.9f,2.45f),0,false,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(90,0,0);
                Part(p,c,P(0,3.2f,5),P(.82f,1,.82f),0,false,PrimitiveType.Cylinder);
                Box("8c3232",0,2,-5,3,3.6f,4);Box("242932",0,4,-5,3.3f,.31f,4.5f);
            }else if(s.car==14&&i>=0){
                Box(c,0,2,0,2.94f,2.64f,14);
                for(int j=-6;j<=6;j++)Box("643e31",0,2,j,3,2.7f,.11f);
            }else{
                Box(c,0,1.42f,0,2.94f,1.28f,15.6f);Box("203443",0,2.59f,0,2.85f,1.2f,15.35f);
                Box(c,0,3.36f,0,2.92f,.43f,15.54f);
                Box(s.car==15?"dc9245":"266393",0,1.77f,0,2.98f,.23f,15.62f);
                for(int j=-7;j<=7;j+=2)Box(c,0,2.59f,j,2.94f,1.33f,.28f);
                for(int j=-1;j<=1;j+=2){
                    var door=Part(p,"738796",P(1.51f,2.08f,j*.43f),P(.1f,2.4f,.85f));panels.Add(door);
                    Box("faf2cd!",j,1.24f,7.81f,.39f,.2f,.08f);
                }
                if(s.car==12&&i==-1)Part(p,c,P(0,1.44f,7.29f),P(3,1.78f,5),0,false,PrimitiveType.Sphere);
            }
        }
        TickRail(0);
    }
    string RailLabel(){
        var stop=active.stops.FirstOrDefault(v=>v.d>=s.rail-8);
        if(stop.name==null)stop=active.stops[0];
        float d=stop.d-s.rail;if(d< -8)d+=active.length;
        return active.name+"   "+stop.name+"  "+Mathf.Max(0,Mathf.RoundToInt(d))+" m";
    }
    void TickRail(float dt){
        float limit=park?16:s.car==12?78:s.car==15?22:36;
        s.speed=Mathf.MoveTowards(s.speed,brake||s.doors?0:throttle>0?limit:throttle<0?-10:0,dt*(brake?2.2f:throttle==0?.06f:1.03f));
        s.rail+=dt*s.speed;
        if(active.loop)s.rail=Mathf.Repeat(s.rail,active.length);
        else if(s.rail<0||s.rail>active.length){s.speed=0;s.rail=Mathf.Clamp(s.rail,0,active.length);}
        s.p=active.Sample(s.rail);s.yaw=active.Heading(s.rail);
        for(int i=0;i<wagons.Length;i++){
            float d=s.rail-(i+1)*16.3f;
            wagons[i].SetPositionAndRotation(active.Sample(d),Q(active.Heading(d)));
        }
        foreach(var p in panels)p.localPosition=P(1.51f,2.08f,Mathf.Sign(p.localPosition.z)*(s.doors?1.26f:.43f));
    }
}
