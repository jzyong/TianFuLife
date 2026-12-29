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
                b.Box("728459",h.p+Vector3.up*.198f,P(h.w*2-.13f,.17f,4),angle);
                var trim=b.Trim(h.p);
                // Plant low drifts along both curbs of wider islands. Limit the
                // flower geometry to the near-detail batch, including the foliage.
                int rows=h.w>1.32f?2:1;
                for(int row=0;row<rows;row++){
                    float side=rows==1?0:row==0?-1:1;
                    float span=Mathf.Min(h.w*.73f,.67f);
                    float offset=side*Mathf.Max(0,h.w-span-.26f);
                    trim.Box("416035",h.p+h.r*offset+Vector3.up*.344f,P(span*1.82f,.15f,4),angle);
                    for(int j=0;j<12;j++){
                        float u=(j-5.5f)/3;
                        float drift=Mathf.Sin((h.p.z+u)*.68f+row)*span*.22f;
                        var stem=h.p+h.r*(offset+drift)+h.f*u;
                        for(int k=-1;k<=1;k++){
                            float phase=j*13.21f+row*11+k*2.31f+h.p.x;
                            var at=stem+h.r*(k*span*.43f)+Vector3.up*(.45f+.052f*Mathf.Cos(phase));
                            float radius=span*.31f;
                            var x=h.r*radius;var z=h.f*.193f;
                            var tip=at+Vector3.up*.119f;
                            for(int i=0;i<4;i++){
                                var v=i==0?z:i==1?x:i==2?-z:-x;
                                var w=i==0?x:i==1?-z:i==2?-x:z;
                                var tint=i==3?"628441":Mathf.Sin(phase)>.81f?"ffdaa0":style.flower;
                                trim.Face(tint,at+v,at+w,tip,tip);
                            }
                        }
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
            string cross=null,straight=null;int turn=0;
            if(links.TryGetValue(end,out var exits)){
                foreach(var arm in branches[end]){
                    if(arm==edge||arm.name.Length==0)continue;
                    var to=arm.a==end?arm.b:arm.a;
                    if(!exits.Contains(to))continue;
                    var heading=(to-end).normalized;
                    float v=Vector3.Dot(heading,r);
                    if(Vector3.Dot(heading,f)>.91f){straight=arm.name;continue;}
                    if(cross!=null||Mathf.Abs(v)<.42f||arm.name==edge.name)continue;
                    cross=arm.name;turn=v>0?1:-1;
                }
            }
            if(cross==null&&!Avenue(edge)&&len<155)continue;
            float approach=Mathf.Min(len*.47f,(side==1?edge.cutOut:edge.cutIn)+28);
            var pole=end-f*approach+r*(edge.w*.5f+edge.Shift*side+1.1f);
            // The 6.56 m advance-sign mast would otherwise emerge through the ring deck.
            if(RingClearance(pole)){
                if(approach+24>len-8)continue;
                pole-=f*24;
                if(RingClearance(pole))continue;
            }
            if(WaterPole(pole)||roadSurface.Hits(new Hull(pole,0,.38f,.38f))||solids.Hits(Foot(pole))||StationCourt(pole))continue;
            var trim=b.Trim(pole);float yaw=Yaw(f);var up=Vector3.up;
            // Keep advance signs visible below the ginkgo canopy.
            float reach=edge.name=="交子大道"?4.9f:2.31f;
            var center=pole+up*5.65f-r*reach;
            trim.Box("79858bmetal",pole+up*3.28f,P(.15f,6.56f,.15f),yaw);
            trim.Box("79858bmetal",center+up*.44f+r*((reach-2.31f)*.5f),P(2.71f+reach,.115f,.116f),yaw);
            void Board(Vector3 at,float w,float h,string color)=>trim.Box(color,at,P(w,h,.065f),yaw);
            Board(center-f*.115f,4.65f,1.68f,"edf5ee");
            Board(center-f*.155f,4.55f,1.57f,"115489");
            void Line(string name,int direction,float offset){
                var mid=center+up*offset-f*.198f;
                float size=Mathf.Min(.53f,3.32f/name.Length);
                for(int j=0;j<name.Length;j++)
                    trim.RoadLetter(mid+r*(.31f+(j-(name.Length-1)*.5f)*size),r*size*.5f,size*.5f,roadLetters.IndexOf(name[j]));
                if(direction==0&&straight==null)return;
                var c=mid-r*1.83f;
                Vector3 d=direction==0?up:r*direction,t=direction==0?r:up;
                trim.Face("ffffff",c-t*.041f-d*.24f,c-t*.041f+d*.04f,c+t*.041f+d*.04f,c+t*.041f-d*.24f);
                trim.Face("ffffff",c+t*.041f-d*.24f,c+t*.041f+d*.04f,c-t*.041f+d*.04f,c-t*.041f-d*.24f);
                trim.Face("ffffff",c-t*.16f,c+d*.25f,c+t*.16f,c+t*.16f);
                trim.Face("ffffff",c+t*.16f,c+d*.25f,c-t*.16f,c-t*.16f);
            }
            Line(straight??edge.name,0,cross==null?0:.36f);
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
