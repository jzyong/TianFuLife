using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    // Use the actual adjacent edge at a bend, not an inset at every OSM node.
    // All distances are in metres from one carriageway's shifted centre.
    static bool JiaoziStreet(Street r)=>r.name is "交子大道" or "交子北一路" or "交子南一路";
    static bool WestCrossing(Vector3 p)=>p.x> -3496&&p.x< -3470&&p.z>9999&&p.z<10007;
    static bool InFinanceCrossing(Vector3 p)=>p.x> -3326&&p.x< -3292&&p.z>9998&&p.z<10044;
    static bool Landscaped(Street r)=>r.century||JiaoziStreet(r)||r.name=="志学巷"||r.name=="乐学巷"||r.name=="万东北一路"||r.name=="夔州大道"&&r.one&&((r.a-Interchange).sqrMagnitude<620||(r.b-Interchange).sqrMagnitude<620)||r.SixLane&&
        (r.name=="定安路"||r.name=="锦翰路"&&Mathf.Abs((r.a.z+r.b.z)*.5f)<900);
    readonly Dictionary<(string,Vector3),Street> vergeIncoming=new(),vergeOutgoing=new();
    void MapVerges(){
        foreach(var r in streets)if(Landscaped(r)){
            vergeIncoming[(r.name,r.b)]=r;vergeOutgoing[(r.name,r.a)]=r;
        }
    }
    static Vector3 Joint(Street r,Street adjacent){
        var right=Right(r.Dir);
        if(adjacent==null||Vector3.Dot(r.Dir,adjacent.Dir)<.55f)return right;
        return (right+Right(adjacent.Dir))/(1+Vector3.Dot(r.Dir,adjacent.Dir));
    }
    int restoredSlabs;
    // Full-width, single-carriageway bends. Intersections, driveways and
    // divided roads still use the conservative clearance test.
    static bool WanBend(Street r)=>r.name is "万东北一路" or "乐学巷";
    void Boulevard(Batch b,Street road,float length){
        var f=road.Dir;var right=Right(f);
        vergeIncoming.TryGetValue((road.name,road.a),out var before);
        vergeOutgoing.TryGetValue((road.name,road.b),out var after);
        var start=Joint(road,before);var end=Joint(road,after);
        int cells=Mathf.Max(1,Mathf.CeilToInt(length/1.6f));
        float step=length/cells,yaw=Yaw(f);
        bool lane=LexueMouth(road),academy=road==schoolRoad;
        float Dip(int j,int sign)=>lane?RampWeight(length-j*step):
            academy?SchoolDip(j*step,sign>0):0;
        for(int sign=1;sign>= (road.one?1:-1);sign-=2){
            float edge=road.w*.5f;
            Vector3 n=right*sign;
            Vector3 At(int i,float w){
                var axis=i==0?start:i==cells?end:right;
                return road.a+f*(i*step)+axis*(road.Shift+sign*(edge+w));
            }
            bool Free(int i){
                if(i<0||i>=cells)return false;
                var p=(At(i,1.53f)+At(i+1,1.53f))*.5f;
                if(JiaoziStreet(road)&&InFinanceCrossing(p))return false;
                if(p.x< -86&&p.x> -112&&Mathf.Abs(p.z)<6.8f)return false;
                if((p-Interchange).sqrMagnitude<16*16||InApron(p)||(p-Junction).sqrMagnitude<18*18)return false;
                var probe=new Hull(p,yaw,1.46f,step*.54f);
                if(!roadSurface.Hits(probe))return true;
                if(!(WanBend(road)||road.century)||cells<3)return false;
                var continuation=i==0&&!float.IsNaN(road.seamIn)?before:
                                 i==cells-1&&!float.IsNaN(road.seamOut)?after:null;
                if(continuation==null||roadSurface.First(probe,out _,continuation))return false;
                // Check both edges of the panel for a reversed or collapsed
                // mitre. At() uses the same offset intersection as RoadDeck.
                // Keep space for the 23 mm expansion joint on both ends.
                // At the shops the inner edge contracts to about 100 mm.
                const float minEdge=.06f;
                return Vector3.Dot(f,At(i+1,0)-At(i,0))>minEdge &&
                       Vector3.Dot(f,At(i+1,3.12f)-At(i,3.12f))>minEdge;
            }
            bool prev=false,ok=Free(0);
            for(int i=0;i<cells;i++){
                bool next=Free(i+1);
                if(ok){
                    var p=(At(i,0)+At(i+1,0))*.5f;
                    if(b==null){
                        // Keep the mitred slab endpoints at bends. Index the
                        // centre run between them for walking height queries.
                        var a=At(i,1.56f);var z=At(i+1,1.56f);
                        if((WanBend(road)||road.century)&&(i==0||i==cells-1)){
                            if(roadSurface.Hits(new Hull((At(i,1.53f)+At(i+1,1.53f))*.5f,yaw,1.46f,step*.54f)))restoredSlabs++;
                            // Near the mitre, rectangular centre probes alone
                            // leave a wedge on the outside of the turn.
                            bendSlabs.Add((At(i,0),At(i+1,0),At(i+1,3.12f),At(i,3.12f)));
                        }
                        paving.Add(new Hull((a+z)*.5f,yaw,1.56f,Vector3.Distance(a,z)*.5f));
                        prev=ok;ok=next;continue;
                    }
                    var trim=b.Trim(p);
                    float dip=Dip(i,sign);
                    float dipNext=Dip(i+1,sign);
                    Vector3 V(int j,float offset,float y){
                        float t=j==i?dip:dipNext;
                        if(t>0&&y>.01f){
                            y-=t*CurbDrop(offset);
                            if(offset<=.219f&&y>.154f-t*.093f-.001f)y-=t*.017f;
                        }
                        return At(j,offset)+Vector3.up*y;
                    }
                    void Band(Batch dest,string id,float x,float y,float x2,float y2){
                        var a=V(i,x,y);var c=V(i+1,x,y);var d=V(i+1,x2,y2);var e=V(i,x2,y2);
                        if(sign==1)dest.Face(id,a,c,d,e);else dest.Face(id,e,d,c,a);
                    }
                    Band(b,"747b79",0,.008f,0,.128f);
                    Band(b,"bbc0b8",0,.128f,.046f,.154f);
                    Band(b,"bbc0b8",.046f,.154f,.219f,.154f);
                    if(dip+dipNext>0){
                        // Break at the tactile edges too. A long diagonal across a
                        // twisted slab cuts through the raised guide ribs.
                        Band(b,"a2a4a3slate",.219f,.133f,.69f,.133f);
                        Band(b,"a2a4a3slate",.69f,.133f,1.02f,.133f);
                        Band(b,"a2a4a3slate",1.02f,.133f,1.63f,.133f);
                        Band(b,"a2a4a3slate",1.63f,.133f,3.12f,.133f);
                    }else Band(b,"a2a4a3slate",.219f,.133f,3.12f,.133f);
                    Band(b,"747b79",3.12f,.133f,3.12f,.001f);
                    Band(b,"c6a66c",.69f,.139f,1.02f,.139f);
                    for(int rib=0;rib<4;rib++)Band(trim,"e4c58b",.718f+.08f*rib,.145f,.752f+.08f*rib,.145f);
                    Band(trim,"747b79",1.63f,.137f,1.65f,.137f);
                    if(dip==0){
                        trim.Strip("747b79",At(i,.22f),At(i,3.1f),.018f,.139f);
                        trim.Strip("747b79",At(i,0),At(i,.21f),.023f,.156f);
                    }else if(dip>.99f&&dipNext>.99f&&(!academy||Mathf.Abs((i+.5f)*step-schoolStation)<step)){
                        Band(b,"cca462",.26f,.14f,.68f,.14f);
                        for(int k=0;k<13;k++)for(int j=0;j<3;j++){
                            float w=.34f+j*.12f;
                            trim.Box("e6c788",V(i,w,.145f)+f*(step*(k+.5f)/13),P(.055f,.009f,.055f),yaw);
                        }
                    }
                    // Shallow precast gutter panels. Follow the mitred kerb and
                    // stop before dropped crossings rather than cutting across them.
                    if(prev&&next&&dip+dipNext==0&&(WanBend(road)||JiaoziStreet(road)||road.century)){
                        Band(trim,"5d6262",-.233f,.022f,0,.022f);
                        Band(trim,"374047",-.254f,.023f,-.233f,.023f);
                        trim.Strip("374047",At(i,-.253f),At(i,0),.024f,.026f);
                        if(i%8==4)Band(trim,"374047",0,.035f,0,.088f);
                    }
                    if(i%8==4&&dip+dipNext==0){
                        var grate=p-n*.108f;
                        trim.Box("374047",grate+Vector3.up*.029f,P(.188f,.012f,.66f),yaw);
                        for(int k=-3;k<=3;k++)trim.Box("858580",grate+f*k*.084f+Vector3.up*.036f,P(.153f,.008f,.032f),yaw);
                    }
                    // Recessed, low planting only. Keep corners, crossing sightlines and B2 free.
                    if(prev&&next&&!SoutheastWalk(p+n*3.86f)&&!ReadingDeck(p+n*3.86f)&&(!road.century||!parkTrails.Hits(new Hull(p+n*3.86f,yaw,.7f,step*.55f)))&&(!academy||sign>0&&Mathf.Abs(Vector3.Dot(p-schoolStop,f))>9)&&
                       (p-Interchange).sqrMagnitude>33*33&&(p-Junction).sqrMagnitude>27*27&&
                       !RetailEdge(p+n*3.86f)&&!StationCourt(p+n*3.86f)&&(p-GateNode).sqrMagnitude>19*19&&
                       (p-XZ(-120.4f,70.26f)).sqrMagnitude>11*11&&
                       !roadSurface.Hits(new Hull(p+n*3.92f,yaw,.86f,step))){
                        Band(b,"747b79",3.1f,.132f,3.23f,.145f);
                        Hedge(b,trim,p+n*3.86f,f,step+.09f,.64f,.58f+.11f*Mathf.Sin(p.x*.28f+p.z*.41f));
                    }
                }
                prev=ok;ok=next;
            }
        }
    }

    // Short clustered inflorescences. Geometry lives on the existing near-detail layer.
    static void FlowerDrift(Batch trim,Vector3 p,Vector3 f,float length,bool marsh=false){
        var r=Right(f);var up=Vector3.up;
        float phase=p.x*.82f+p.z*1.6f;
        int count=Mathf.CeilToInt(length*5);
        for(int i=0;i<count;i++){
            float a=phase+i*2.4f;
            var root=p+f*(length*((i+.5f)/count-.5f))+r*(.15f*Mathf.Sin(a));
            var axis=up*(.32f+.09f*Mathf.Sin(a*.38f)+.046f*Mathf.Sin(a))+r*(.07f*Mathf.Cos(a));
            trim.Spray("63855aspray",root+axis*.38f,f*.245f,axis*.51f,r);
            trim.Spray("89a267spray",root+axis*.42f,r*.25f,axis*.5f,f);
            string petal=marsh?"deb94e":Mathf.Sin(a*.14f)>.15f?"aa91d7":"776198";
            for(int j=-1;j<=1;j++){
                var stem=axis+f*(j*.069f)+up*(.045f*Mathf.Cos(a+j));
                var tip=root+stem*1.27f;
                var w=(f*Mathf.Cos(a+j)+r*Mathf.Sin(a+j))*.031f;
                for(int k=0;k<2;k++){
                    trim.Face(petal,root+stem*.84f-w,root+stem*.84f+w,tip+w*.24f,tip-w*.24f);
                    w=Vector3.Cross(up,w);
                }
            }
        }
    }
    // Angular low-poly core preserves volume past the cutout detail range.
    void Hedge(Batch mass,Batch trim,Vector3 p,Vector3 f,float length,float radius,float height){
        var r=Right(f);float phase=p.x*7.1f+p.z*3.3f;
        var a=p-f*(length*.5f);var z=p+f*(length*.5f);
        var up=Vector3.up;
        Vector3 L(Vector3 c,float x,float y)=>c+r*(radius*x)+up*(height*y);
        for(int k=-1;k<=1;k+=2){
            Vector3 x=k>0?a:z,v=k>0?z:a;
            mass.Face("35492c",L(x,k*.74f,0),L(x,k,.51f),L(v,k,.51f),L(v,k*.74f,0));
            mass.Face("516936",L(x,k,.51f),L(x,k*.6f,.9f),L(v,k*.6f,.9f),L(v,k,.51f));
            mass.Face("63813d",L(x,k*.6f,.9f),L(x,0,1),L(v,0,1),L(v,k*.6f,.9f));
            mass.Face("35492c",L(v,-k*.78f,0),L(v,k*.78f,0),L(v,k*.64f,.87f),L(v,-k*.64f,.87f));
        }
        if(p.sqrMagnitude<380*380&&Mathf.Sin(p.x*.23f+p.z*.13f)>.12f)
            FlowerDrift(trim,p+up*(height*.76f),f,length*.85f);
        int count=Mathf.CeilToInt(length*3.2f);
        for(int j=0;j<count;j++){
            float t=phase+j*2.39996f;
            var along=Vector3.Lerp(a,z,(j+.5f)/count);
            var crown=along+up*height*(1.04f+.081f*Mathf.Cos(t));
            trim.Spray("89a267spray",crown,f*.45f,r*radius*.94f+up*(.14f*Mathf.Cos(t)),up);
            for(int side=-1;side<=1;side+=2){
                // Layer a low vertical skirt over the opaque core. The upper
                // shoots flare out, leaving the base bare at pedestrian height.
                var normal=r*side;
                var skirt=along+normal*(radius*(.981f+.048f*Mathf.Sin(6*t)))+up*(height*.5f);
                trim.Spray("63855aspray",skirt,f*(.46f+.055f*Mathf.Cos(t)),up*(height*.61f)+normal*.045f,normal);
                var axis=(r*side*(.82f+.43f*Mathf.Sin(t))+up).normalized;
                var mid=along+r*side*radius*(.87f+.113f*Mathf.Cos(t))+up*height*(.72f+.13f*Mathf.Sin(3*t));
                trim.Spray(Mathf.Sin(phase*.11f)>.63f?"b96547spray":"89a267spray",mid,f*.48f,axis*.42f,axis);
            }
        }
    }
}
