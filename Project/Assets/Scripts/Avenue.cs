using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    // The divided roads have separate directed axes. Plant only the space
    // between a pair of opposing main carriageways, never a service road.
    readonly Grid centralBeds=new Grid();
    readonly Dictionary<Street,List<Hull>> avenueBeds=new();
    string roadLetters;
    static bool Avenue(Street e)=>e.name.StartsWith("天府大道");
    static bool Trunk(Street e)=>Avenue(e)&&e.w>9;
    static (float height,float step,string flower) Planting(Street e)=>e.name switch {
        "天府大道北段"=>(13.88f,40,"ce5f77"),
        "天府大道中段"=>(13.88f,42,"d988b6"),
        "天府大道南段"=>(13.88f,44,"eda66a"),
        "天府大道南一段"=>(13.88f,46,"ce575e"),
        "天府大道南二段"=>(13.88f,46,"dc6888"),
        "天府大道桥"=>(11,38,"d16674"),
        _=>(8.6f,42,"e78976")
    };
    void PrepareAvenue(){
        roadLetters=Resources.Load<TextAsset>("RoadGlyphs").text;
        int count=0,beds=0;
        var main=streets.FindAll(Trunk);
        foreach(var e in streets){
            if(!Avenue(e))continue;
            count++;
            if(!Trunk(e)||e.Dir.z<=0||e.name=="天府大道桥")continue;
            var f=e.Dir;var left=-Right(f);
            float len=(e.b-e.a).magnitude;
            for(float u=e.cutIn+2;u<len-e.cutOut;u+=4){
                var p=e.a+f*u;float width=40;
                foreach(var opp in main){
                    if(Vector3.Dot(opp.Dir,f)>-.91f)continue;
                    var d=opp.b-opp.a;
                    var q=opp.a+d*Mathf.Clamp01(Vector3.Dot(p-opp.a,d)/d.sqrMagnitude);
                    float away=Vector3.Dot(q-p,left);
                    if(away<10||away>=width||Mathf.Abs(Vector3.Dot(q-p,f))>3)continue;
                    width=away;
                }
                if(width>=40)continue;
                float usable=width-e.w-1.35f;
                if(usable<.55f)continue;
                var center=p+left*(width*.5f);
                var h=new Hull(center,Yaw(f),usable*.5f,2);
                if(roadSurface.Hits(h)||centralBeds.Hits(new Hull(center,Yaw(f),.22f,.24f)))continue;
                centralBeds.Add(h);
                if(!avenueBeds.TryGetValue(e,out var list))avenueBeds[e]=list=new List<Hull>();
                list.Add(h);beds++;
            }
        }
        Debug.Log($"AVENUE roads {count} main {main.Count} median beds {beds}");
    }
    static void Tube(Batch b,Vector3 a,Vector3 z,float radius,string color,int sides=6){
        var dir=(z-a).normalized;
        var u=Vector3.Cross(dir,Mathf.Abs(dir.y)>.92f?Vector3.forward:Vector3.up).normalized*radius;
        var v=Vector3.Cross(dir,u);
        Vector3 Point(int i)=>u*Mathf.Cos(i*2*Mathf.PI/sides)+v*Mathf.Sin(i*2*Mathf.PI/sides);
        for(int k=0;k<sides;k++){
            var x=Point(k);var y=Point(k+1);
            b.Face(color,a+x,a+y,z+y,z+x);
        }
    }
    static void Magnolia(Batch b,Vector3 p,float height,bool main){
        var up=Vector3.up;var top=p+up*height;
        Tube(b,p,top-up*.8f,.114f,"68767bmetal",8);
        Tube(b,p,p+up*1.1f,.226f,"34434bmetal");
        Tube(b,p+up*.98f,p+up*1.085f,.24f,"bf9657metal");
        int arms=main?8:4;
        for(int i=0;i<=arms;i++){
            var radial=Q(i*360f/arms)*Vector3.forward;
            var basePoint=top-up*2.6f;
            var elbow=basePoint+radial*(main?1.45f:.99f)+up*.52f;
            var tip=elbow+radial*.52f+up*1.04f;
            if(i==arms)tip=top;
            else{
                Tube(b,basePoint,elbow,.061f,"485a62metal");
                Tube(b,elbow,tip,.05f,"485a62metal");
            }
            Tube(b,tip-up*.09f,tip+up*.1f,.155f,"bf9657metal");
            var waist=tip+up*.47f;
            for(int k=0;k<6;k++){
                Vector3 Petal(int j)=>Q(j*60)*Vector3.forward*.24f;
                var v=Petal(k);var w=Petal(k+1);
                b.Face("fff2ce!",tip+v*.34f,tip+w*.34f,waist+w,waist+v);
                b.Face("fff2ce!",waist+v,waist+w,waist+w*.19f+up*.33f,waist+v*.19f+up*.33f);
            }
        }
    }
    void AvenueSection(Batch b,Street edge,float length){
        var style=Planting(edge);var f=edge.Dir;var right=Right(f);
        if(b!=null&&avenueBeds.TryGetValue(edge,out var beds)){
            foreach(var h in beds){
                if(WaterAt(h.p))continue;
                var angle=Yaw(h.f);
                b.Box("85917f",h.p+Vector3.up*.085f,P(h.w*2,.17f,4),angle);
                b.Box("507544",h.p+Vector3.up*.198f,P(h.w*2-.13f,.17f,4),angle);
                var trim=b.Trim(h.p);
                for(int j=0;j<11;j++){
                    float wave=Mathf.Sin(h.p.z*.064f+j*.032f);
                    var stem=h.p+h.r*wave*h.w*.58f+h.f*(j*.36f-1.8f);
                    var span=Mathf.Min(h.w*.65f,1.1f);
                    trim.Box("375736",stem+Vector3.up*.32f,P(span,.18f,.42f),angle);
                    for(int k=-1;k<=1;k++){
                        var at=stem+h.r*(k*span*.31f)+Vector3.up*(.428f+.042f*Mathf.Cos(j*13+k));
                        trim.Box((j+k)%5==0?"ffdaa0":style.flower,at,P(span*.32f,.115f,.254f),angle+j*17);
                    }
                }
            }
        }
        for(float u=Mathf.Max(8,edge.cutIn+3);u<length-edge.cutOut-4;u+=style.step){
            var p=edge.a+f*u+right*(edge.w*.5f+1.46f);
            if(roadSurface.Hits(new Hull(p,0,.54f,.54f))||WaterPole(p)||StationCourt(p)||centralBeds.Hits(Foot(p)))continue;
            if(b==null){
                Solid(p,.43f,.43f);placedPoles++;
                RegisterLamp(p+Vector3.up*(style.height-.55f)-right*1.6f,0);
            }else Magnolia(b.Trim(p),p,style.height,Trunk(edge));
        }
    }
    void DirectionBoard(Batch b,Street edge,float len){
        if(edge.name.Length==0||len<edge.cutIn+edge.cutOut+30)return;
        for(int side=1;side>=(edge.one?1:-1);side-=2){
            var f=edge.Dir*side;var r=Right(f);
            var end=side==1?edge.b:edge.a;
            string cross=null;int turn=0;
            if(links.TryGetValue(end,out var exits)){
                foreach(var arm in branches[end]){
                    if(arm.name.Length==0||arm.name==edge.name)continue;
                    var to=arm.a==end?arm.b:arm.a;
                    if(!exits.Contains(to))continue;
                    float v=Vector3.Dot((to-end).normalized,r);
                    if(Mathf.Abs(v)<.42f)continue;
                    cross=arm.name;turn=v>0?1:-1;break;
                }
            }
            if(cross==null&&!Avenue(edge)&&len<155)continue;
            float approach=Mathf.Min(len*.47f,(side==1?edge.cutOut:edge.cutIn)+28);
            var pole=end-f*approach+r*(edge.w*.5f+edge.Shift*side+1.1f);
            if(WaterPole(pole)||roadSurface.Hits(new Hull(pole,0,.38f,.38f))||solids.Hits(Foot(pole))||StationCourt(pole))continue;
            var trim=b.Trim(pole);float yaw=Yaw(f);var up=Vector3.up;
            var center=pole+up*5.65f-r*2.31f;
            trim.Box("79858bmetal",pole+up*3.28f,P(.15f,6.56f,.15f),yaw);
            trim.Box("79858bmetal",center+up*.44f,P(5.02f,.115f,.116f),yaw);
            void Board(Vector3 at,float w,float h,string color)=>trim.Box(color,at,P(w,h,.065f),yaw);
            Board(center-f*.115f,4.65f,1.68f,"edf5ee");
            Board(center-f*.155f,4.55f,1.57f,"115489");
            void Line(string name,int direction,float offset){
                var mid=center+up*offset-f*.198f;
                float size=Mathf.Min(.53f,3.32f/name.Length);
                for(int j=0;j<name.Length;j++)
                    trim.RoadLetter(mid+r*(.31f+(j-(name.Length-1)*.5f)*size),r*size*.5f,size*.5f,roadLetters.IndexOf(name[j]));
                var c=mid-r*1.83f;
                Vector3 d=direction==0?up:r*direction,t=direction==0?r:up;
                trim.Face("ffffff",c-t*.041f-d*.24f,c-t*.041f+d*.04f,c+t*.041f+d*.04f,c+t*.041f-d*.24f);
                trim.Face("ffffff",c+t*.041f-d*.24f,c+t*.041f+d*.04f,c-t*.041f+d*.04f,c-t*.041f-d*.24f);
                trim.Face("ffffff",c-t*.16f,c+d*.25f,c+t*.16f,c+t*.16f);
                trim.Face("ffffff",c+t*.16f,c+d*.25f,c-t*.16f,c-t*.16f);
            }
            Line(edge.name,0,cross==null?0:.36f);
            if(cross!=null)Line(cross,turn,-.36f);
            if(edge.posted){
                var p=center+r*1.67f-up*1.24f;
                Board(p,1.12f,.72f,"115489");
                var number=edge.limit.ToString();
                for(int i=0;i<number.Length;i++)trim.RoadLetter(p+r*((i-(number.Length-1)*.5f)*.33f)-f*.04f,r*.17f,.24f,roadLetters.IndexOf(number[i]));
            }
        }
    }
}
