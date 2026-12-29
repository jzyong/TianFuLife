using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    // A controller serves both directions of a road. The crossing group
    // starts 24 s later, leaving a two-second all-red clearance interval.
    sealed class CitySignal {
        public Vector3 line,forward;
        public float width;
        public int offset,last=-1;
        public Renderer[] lenses;
        public int Phase(float clock){
            float t=(clock+offset)%48;
            return t<19?2:t<22?1:0;
        }
    }
    readonly Dictionary<Vector2Int,List<CitySignal>> signalTiles=new();
    readonly Dictionary<Vector2Int,List<CitySignal>> signalLookahead=new();
    readonly List<CitySignal> visibleSignals=new();
    const float SignalRange=300;
    void ReadSignals(){
        foreach(var row in Rows("TrafficSignals")){
            var a=Point(row[2]);var p=Point(row[3]);
            var street=branches[p].Find(e=>e.a==a||e.b==a);
            var f=(p-a).normalized;
            var light=new CitySignal{
                forward=f,width=street.one?street.w:street.w*.5f,
                line=p-f*Parse(row[4])+Right(f)*(street.one?street.Shift:street.w*.25f),
                offset=(int)(long.Parse(row[1])%48)+(row[5]=="1"?24:0)
            };
            var id=Index(light.line);
            if(!signalTiles.TryGetValue(id,out var lights))signalTiles[id]=lights=new();
            lights.Add(light);
            GetTile(light.line);
            // Include the full approach, even when the stop line is across a cell seam.
            var lo=Index(Vector3.Min(light.line,light.line-f*SignalRange)-XZ(16,16));
            var hi=Index(Vector3.Max(light.line,light.line-f*SignalRange)+XZ(16,16));
            for(int x=lo.x;x<=hi.x;x++)for(int z=lo.y;z<=hi.y;z++){
                var key=new Vector2Int(x,z);
                if(!signalLookahead.TryGetValue(key,out var list))signalLookahead[key]=list=new();
                list.Add(light);
            }
        }
    }
    static float SignalSpeed(float max,float stop,int phase,float speed){
        if(phase==2||stop< -1||stop>SignalRange)return max;
        // Continue through yellow only if braking would carry us past the line.
        if(phase==1&&stop<Mathf.Max(5,speed*speed/9.6f+speed*.35f))return max;
        return Mathf.Min(max,Mathf.Sqrt(5.4f*Mathf.Max(0,stop-.1f)));
    }
    float CityApproach(Vector3 p,Vector3 heading,float max,float speed){
        if(!signalLookahead.TryGetValue(Index(p),out var lights))return max;
        foreach(var light in lights){
            var f=light.forward;
            if(Vector3.Dot(f,heading)<.94f)continue;
            var delta=light.line-p;
            float distance=Vector3.Dot(delta,f)-2.62f;
            if(distance< -1||distance>SignalRange||Mathf.Abs(Vector3.Dot(delta,Right(f)))>light.width*.5f+.25f)continue;
            max=SignalSpeed(max,distance,light.Phase(s.clock),speed);
        }
        return max;
    }
    void SignalGeometry(Vector2Int id,Batch b){
        if(!signalTiles.TryGetValue(id,out var lights))return;
        foreach(var light in lights){
            var f=light.forward;var r=Right(f);var up=Vector3.up;
            float yaw=Yaw(f),reach=light.width*.5f+.83f;
            var line=light.line;
            b.RoadPaint("eeeee5",line-r*(reach-.88f),line+r*(reach-.88f),.42f,.086f);
            // A short cantilever puts the head in view from the stop line
            // while keeping its foundation on the approach side of the kerb.
            var mast=line+r*reach+f*.5f;
            b.Box("48535c",mast+up*3.1f,P(.21f,6.2f,.21f),yaw);
            b.Box("747b79",mast+up*.35f,P(.34f,.7f,.34f),yaw);
            b.Box("414a50",mast+f*2.75f+up*6,P(.2f,.22f,5.7f),yaw);
            b.Box("414a50",mast+f*5.5f-r*(reach*.5f+.55f)+up*6,P(reach+1.4f,.18f,.18f),yaw);
            var head=line+up*5.42f+f*6;
            for(int i=-1;i<=1;i+=2)b.Box("626a6d",head+r*(i*.69f)+up*.45f,P(.1f,.34f,.1f),yaw);
            b.Box("f4efde",head,P(2.18f,.86f,.22f),yaw);
            b.Box("1b2328",head-f*.04f,P(2.10f,.78f,.25f),yaw);
            b.Box("252d33",head+up*.36f-f*.28f,P(2.1f,.06f,.31f),yaw);
        }
    }
    // Bake small, owned meshes so ReleaseCell can dispose them with the road.
    void LoadLenses(Vector2Int id,Transform parent){
        if(!signalTiles.TryGetValue(id,out var lights))return;
        foreach(var light in lights){
            var f=light.forward;var r=Right(f);
            light.lenses=new Renderer[3];light.last=-1;
            for(int i=0;i<3;i++){
                var lens=new Batch();
                var c=light.line+Vector3.up*5.42f+f*5.82f+r*((i-1)*.65f);
                Vector3 Rim(int n)=>c+.246f*(Mathf.Cos(n*Mathf.PI/8)*r+Mathf.Sin(n*Mathf.PI/8)*Vector3.up);
                for(int n=0;n<16;n+=2)lens.Face("252d33",c,Rim(n+2),Rim(n+1),Rim(n));
                light.lenses[i]=lens.Bake(this,"Signal",parent).GetComponent<Renderer>();
            }
            visibleSignals.Add(light);
            SetLenses(light);
        }
    }
    void UnloadLenses(Vector2Int id){
        if(!signalTiles.TryGetValue(id,out var lights))return;
        foreach(var light in lights){visibleSignals.Remove(light);light.lenses=null;}
    }
    void SetLenses(CitySignal light){
        int phase=light.Phase(s.clock);
        if(phase==light.last)return;
        if(light.last>=0)light.lenses[light.last].sharedMaterial=Mat("252d33");
        light.lenses[phase].sharedMaterial=Mat(phase==0?"ff2821!":phase==1?"ff9a13!":"22ff83!");
        light.last=phase;
    }
}
