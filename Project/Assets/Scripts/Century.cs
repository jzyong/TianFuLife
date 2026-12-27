using UnityEngine;
using System.Linq;

public partial class Chengdu {
    Vector3[][] parkLink;
    readonly Span[][] creekBridges=new Span[2][];
    void CenturyConnection(Batch b){
        if(b==null)parkLink=Rows("Century").Select(r=>r[2].Split(';').Select(Point).ToArray()).ToArray();
        ParkMarker(b);
        for(int j=0;j<parkLink.Length;j++){
            if(j<2){
                if(b==null)creekBridges[j]=CreekDeck(parkLink[j]);
                else DrawCreekDeck(b,creekBridges[j]);
                continue;
            }
            var line=parkLink[j];
            for(int i=1;i<line.Length;i++){
                var a=line[i-1];var z=line[i];var f=(z-a).normalized;
                if(b==null){
                    parkTrails.Add(new Hull((a+z)*.5f,Yaw(f),2.28f,(a-z).magnitude*.5f+.46f));
                    continue;
                }
                // Break exact ties between adjacent sections at acute turns.
                float y=.034f+.00065f*((j*2+i%2)%9);
                b.Strip("9a9d97",a-f*.5f,z+f*.5f,3.64f,.028f);
                b.Strip("aa5947track",a-f*.43f,z+f*.43f,3.31f,y);
                for(int k=-1;k<=1;k+=2){
                    var d=Right(f)*k*1.46f;
                    b.Strip("dfded4",a+d-f*.12f,z+d+f*.12f,.064f,y+.008f);
                }
            }
        }
    }
    // Two faces of the same entrance marker. The side visible from
    // the street names the park, the exit face names the road.
    static readonly Vector3 entryStone=XZ(-1770.82f,7218.61f);
    void ParkMarker(Batch b){
        var outwards=XZ(-.956f,-.294f).normalized;
        float yaw=Yaw(outwards);
        var side=Right(outwards);
        Vector3 V(float x,float y,float z)=>entryStone+x*side+Vector3.up*y+z*outwards;
        if(b==null){
            Solid(entryStone,3.25f,.87f,yaw);
            RegisterLamp(V(0,2.54f,.59f),5);
            return;
        }
        var trim=b.Trim(entryStone);
        void Box(string c,float x,float y,float z,float w,float h,float d)=>b.Box(c,V(x,y,z),P(w,h,d),yaw);
        Box("777771",0,.185f,0,3.22f,.375f,.86f);
        Box("253839",0,1.41f,0,2.99f,2.12f,.44f);
        Box("4b555a",0,2.52f,0,3.15f,.115f,.65f);
        for(int k=-1;k<=1;k+=2){
            Box("926139wood",k*1.49f,1.4f,0,.13f,2.15f,.55f);
            Box(bridgeAmber,0,2.444f,k*.28f,2.84f,.024f,.059f);
            Box("97784e",0,1.36f,k*.226f,2.31f,.021f,.015f);
            Inscription(trim,k>0?"江滩公园":"世纪城路",V(0,1.815f,k*.234f),.564f,-k*side,"f4dfb3");
            Inscription(trim,k>0?"JIANGTAN PARK":"SHIJICHENG RD",V(0,1.084f,k*.234f),.233f,-k*side,"e8c788");
            for(int i=0;i<6;i++){
                var q=V(i*.39f-.975f,.685f,k*.229f);
                RailTube(trim,q-side*.165f,q+side*.165f,.019f,gilt);
            }
        }
    }
    // Samples retain every OSM corner. The low timber arc, girder depth,
    // handrails and lighting are estimates. Heights are shared by the walker.
    Span[] CreekDeck(Vector3[] line){
        float total=0;
        var chain=new System.Collections.Generic.List<Span>();
        for(int i=1;i<line.Length;i++)total+=Vector3.Distance(line[i-1],line[i]);
        float station=0;
        for(int i=1;i<line.Length;i++){
            var start=line[i-1];var end=line[i];var axis=(end-start).normalized;
            var from=i==1?axis:(axis+(start-line[i-2]).normalized).normalized;
            var to=i==line.Length-1?axis:(axis+(line[i+1]-end).normalized).normalized;
            float length=(end-start).magnitude;
            int n=Mathf.CeilToInt(length/1.28f);
            for(int k=i==1?0:1;k<=n;k++){
                float t=k/(float)n,d=station+length*t;
                var p=Vector3.Lerp(start,end,t);
                p.y=.065f+.88f*Mathf.Sin(Mathf.PI*d/total);
                var node=new Span{p=p,width=1.69f,right=Right(Vector3.Lerp(from,to,t)),island=true,station=d};
                if(chain.Count>0)AddSegment(chain[^1],node,false);
                chain.Add(node);
            }
            station+=length;
            bridgeZone.Add(new Hull((start+end)*.5f,Yaw(axis),2.33f,length*.5f+.4f));
        }
        return chain.ToArray();
    }
    void DrawCreekDeck(Batch b,Span[] line){
        var near=b.Trim(line[0].p);
        const string iron="414b50",timber="97623ewood";
        for(int i=0;i<line.Length;i++){
            var a=line[i];
            for(int k=-1;k<=1;k+=2){
                float side=k*1.62f;
                b.Box(iron,a.At(side,.56f),P(.087f,1.14f,.087f),Yaw(a.right));
                b.Box(iron,a.At(side,.085f),P(.17f,.17f,.17f),Yaw(a.right));
                if(i%5==2)b.Box(bridgeAmber,a.At(side-k*.05f,.19f),P(.04f,.085f,.16f),Yaw(a.right)-90);
                if(i==0)continue;
                var l=line[i-1];
                RailTube(b,l.At(side,1.15f),a.At(side,1.15f),.069f,timber);
                RailTube(b,l.At(side,1.07f),a.At(side,1.07f),.026f,bridgeAmber);
                RailTube(b,l.At(side,-.12f),a.At(side,-.12f),.144f,iron);
                for(int t=1;t<=6;t++)RailTube(near,l.At(side,.14f*t+.072f),a.At(side,.14f*t+.072f),.011f,iron);
                if(i%6==3)RailTube(b,a.At(side*.66f,-.12f),a.At(side*.66f,-1.57f),.116f,iron);
            }
            if(i==0)continue;
            var left=line[i-1];
            b.Face("473b36",left.At(-1.68f,-.02f),a.At(-1.68f,-.02f),a.At(1.68f,-.02f),left.At(1.68f,-.02f));
            ParkMarker(b);
        for(int j=0;j<7;j++){
                Vector3 V(float u,float x)=>Vector3.Lerp(left.At(x,0),a.At(x,0),u/7);
                b.Face((i+j)%3==1?"865337wood":timber,V(j,-1.68f),V(j+.96f,-1.68f),V(j+.96f,1.68f),V(j,1.68f));
            }
        }
    }
}
