using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    static readonly Color PinInk=ColorOf("ff94b2");
    Vector3 MapEye=>walking?foot:s.p;
    float MapYaw=>walking?lookYaw:s.yaw;
    void MapBeacon(Vector2 v,Color ink){
        Vector2 p=new Vector2(164,146);
        var d=v-p;
        float ratio=Mathf.Max(Mathf.Abs(d.x)/146,Mathf.Abs(d.y)/128);
        if(ratio>1)v=p+d/ratio;
        MapStroke(v,v,21,Ink);MapStroke(v,v,15,ink);
        if(ratio>1)MapStroke(v,v+d.normalized*9,7,ink);
    }
    void PinGuide(float w){
        var to=Flat(s.pin.Value-MapEye);
        float angle=Mathf.DeltaAngle(MapYaw,Yaw(to));
        string direction=Mathf.Abs(angle)>135?"后方":angle>25?"右侧":angle< -25?"左侧":"前方";
        float x=walking?w-238:24,y=walking?24:104;
        RectFill(x,y,214,42,Ink);RectFill(x,y,3,42,PinInk);
        TextAt(x+12,y+7,to.magnitude<5?(IsGrocerPin?"已到小满生鲜":"已到标记附近"):(IsGrocerPin?"生鲜  ":"标记  ")+direction+"   直线 "+DistanceText(to.magnitude),15,PinInk,199);
    }

    const int ChartW=1120,ChartH=526;
    static readonly Vector2 MidChart=new Vector2(ChartW*.5f,ChartH*.5f);
    Texture2D chart;
    Color32[] chartData;
    Vector3 mapCentre,dragOrigin;
    Vector2 dragStart;
    bool dragging,moved,mapDirty;
    float pixelsPerMetre;
    string mapStatus="";
    Vector2 PixelAt(Vector3 p)=>MidChart+new Vector2(p.x-mapCentre.x,p.z-mapCentre.z)*pixelsPerMetre;
    Vector3 GroundAt(Vector2 xy)=>mapCentre+XZ(xy.x-MidChart.x,xy.y-MidChart.y)/pixelsPerMetre;
    void FocusMap(Vector3 point,float zoom){
        mapCentre=XZ(Mathf.Clamp(point.x,-5600,2350),Mathf.Clamp(point.z,-11550,13000));
        pixelsPerMetre=Mathf.Clamp(zoom,.018f,6);mapDirty=true;
    }
    void FitRoute(){
        var bounds=new Bounds(Flat(MapEye),walking?XZ(170,120):XZ(290,245));
        foreach(var q in s.route)bounds.Encapsulate(q);
        if(previewPath!=null)foreach(var q in previewPath)bounds.Encapsulate(q);
        if(walking)bounds.Encapsulate(Flat(s.p));
        if(LeafActive){
            foreach(var q in LeafPath)bounds.Encapsulate(q);
            if(gardenGuide==4&&OnMallLink)foreach(var q in mallLink)bounds.Encapsulate(q);
            if(gardenGuide>=3)bounds.Encapsulate(new Bounds(RingCentre,XZ(128,128)));
        }
        if(Returning){
            for(int i=0;i<=returnIndex;i++)bounds.Encapsulate(footsteps[i].p);
        }else if(s.pin.HasValue)bounds.Encapsulate(s.pin.Value);
        FocusMap(bounds.center,Mathf.Min((ChartW-144)/bounds.size.x,(ChartH-114)/bounds.size.z));
    }
    void ShowRoute(){
        if(train||park)return;
        menu=5;hideHud=false;dragging=false;mapStatus="";PreviewPoint();
        if(walking){inputStep=Vector3.zero;WalkCursor();}
        FitRoute();
    }
    void CloseChart(){
        menu=0;dragging=false;
        if(walking)WalkCursor();
    }
    void ZoomAt(Vector2 at,float factor){
        var anchor=GroundAt(at);FocusMap(mapCentre,pixelsPerMetre*factor);
        FocusMap(mapCentre+anchor-GroundAt(at),pixelsPerMetre);
    }
    List<Vector3> previewPath;
    void PreviewPoint(){
        previewPath=null;
        if(!s.pin.HasValue||walking)return;
        var target=s.landmark>0?ParkingTarget(s.landmark):MarkApproach;
        if(target.x< -5600||target.x>2350||target.z>13000||target.z< -11550)return;
        var end=SchoolPin?schoolStop:Nearest(target);
        if((end-target).sqrMagnitude>180*180&&s.landmark<0)return;
        if(s.route.Count>0&&s.destination==(s.landmark<0?MapStop:s.landmark)&&end==s.guidance.end)return;
        var from=ForwardNode(Flat(s.p));
        var route=Path(from,end);
        if(route.Count<2||(route[route.Count-1]-end).sqrMagnitude>1)return;
        foreach(var v in route)if(v.x< -5600||v.x>2350||v.z>13000||v.z< -11550)return;
        previewPath=route;
    }
    void MarkPoint(Vector3? point,int landmark=-1){
        s.pin=point;s.landmark=landmark;mapStatus="";lastMapCount=-1;mapDirty=true;PreviewPoint();
    }
    void DriveToMark(bool automatic=true){
        if(walking||!s.pin.HasValue)return;
        if(s.landmark>=0){Navigate(s.landmark,s.landmark==0?null:previewPath,automatic);return;}
        Vector3 target=MarkApproach,p=Flat(s.p);
        if(target.x< -5600||target.x>2350||target.z>13000||target.z< -11550){mapStatus="已超出探索范围，请重新标记";return;}
        var end=SchoolPin?schoolStop:Nearest(target);
        if(end.x< -5600||end.x>2350||end.z>13000||end.z< -11550||(end-target).sqrMagnitude>180*180){mapStatus="离路网太远，请靠近道路标记";return;}
        var route=previewPath??Path(ForwardNode(p),end);
        if(route.Count==0||(route[route.Count-1]-end).sqrMagnitude>1){mapStatus="此处路网未连通，请另选位置";return;}
        foreach(var v in route)if(v.x< -5600||v.x>2350||v.z>13000||v.z< -11550){
            mapStatus="路线超出探索范围，请另选位置";return;
        }
        if(route.Count<2){mapStatus="就在附近，可手动驶近或步行";return;}
        Navigate(MapStop,route,automatic);
    }
    // Fill the same water triangles used for bank and lamp tests, once
    // per redraw. Raster coordinates increase northwards, GUI y goes down.
    void ChartFill(Vector2 a,Vector2 b,Vector2 c,Color32 tint){
        MapFill(chartData,ChartW,ChartH,a,b,c,tint);
    }
    static void MapFill(Color32[] pixels,int width,int height,Vector2 a,Vector2 b,Vector2 c,Color32 tint){
        if(a.y>b.y)(a,b)=(b,a);
        if(b.y>c.y)(c,b)=(b,c);
        if(a.y>b.y)(a,b)=(b,a);
        if(c.y<=0||a.y>=height||a.y==c.y||Mathf.Max(a.x,Mathf.Max(b.x,c.x))<0||Mathf.Min(a.x,Mathf.Min(b.x,c.x))>=width)return;
        int top=Mathf.Min(height,Mathf.CeilToInt(c.y));
        for(int y=Mathf.Max(0,Mathf.CeilToInt(a.y));y<top;y++){
            float left=a.x+(c.x-a.x)*(y-a.y)/(c.y-a.y);
            float right=y<b.y?a.x+(b.x-a.x)*(y-a.y)/(b.y-a.y):b.x+(c.x-b.x)*(y-b.y)/(c.y-b.y);
            int lo=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(left,right))),hi=Mathf.Min(width,Mathf.CeilToInt(Mathf.Max(left,right)));
            for(int x=lo;x<hi;x++)pixels[y*width+x]=tint;
        }
    }
    readonly List<Hull> mapBlocks=new();
    readonly List<(Rect r,string name)> roadText=new();
    readonly HashSet<string> printed=new();
    Vector3 schoolWalk;
    Vector3[] schoolLot;
    bool SchoolPin=>s.pin.HasValue&&(s.pin.Value-schoolWalk).sqrMagnitude<.01f;
    // Use chart pixels (north up) for both drawing and picking this local stop.
    bool SchoolLabel(out Rect rect){
        var loc=PixelAt(XZ(-263,74));
        rect=new Rect(loc.x-52,loc.y-16,104,32);
        if(schoolLot==null||pixelsPerMetre<.61f||rect.x<16||rect.xMax>ChartW-16||
            rect.y<50||rect.yMax>ChartH-50)return false;
        return (PixelAt(MapEye)-loc).sqrMagnitude>72*72&&
            (!s.pin.HasValue||(PixelAt(s.pin.Value)-loc).sqrMagnitude>69*69);
    }
    void DrawChart(){
        if(!chart)chart=new Texture2D(ChartW,ChartH,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        chartData??=new Color32[ChartW*ChartH];
        System.Array.Fill(chartData,(Color32)ColorOf("132938"));
        Color32 water=ColorOf("175878"),roadInk=ColorOf("466273"),main=ColorOf("688798");
        if(pixelsPerMetre>.12f){
            if(schoolLot!=null){
                var centre=PixelAt(XZ(-300,67));
                for(int i=1;i<schoolLot.Length;i++)
                    ChartFill(centre,PixelAt(schoolLot[i-1]),PixelAt(schoolLot[i]),ColorOf("1a4544"));
            }
            Color32 block=ColorOf("284251");
            foreach(var wing in eastHomes.Values){
                var p=PixelAt(wing.ring[0]);
                if(Mathf.Abs(p.x-MidChart.x)>MidChart.x+170*pixelsPerMetre||
                   Mathf.Abs(p.y-MidChart.y)>MidChart.y+170*pixelsPerMetre)continue;
                var tri=wing.roof;
                for(int k=0;k<tri.Length;k+=3)ChartFill(PixelAt(wing.ring[tri[k]]),
                    PixelAt(wing.ring[tri[k+1]]),PixelAt(wing.ring[tri[k+2]]),block);
            }
            foreach(var b in mapBlocks){
                var v=b.p-mapCentre;
                if(Mathf.Abs(v.x)>b.dx+MidChart.x/pixelsPerMetre||Mathf.Abs(v.z)>b.dz+MidChart.y/pixelsPerMetre)continue;
                var dx=b.r*b.w;var dz=b.f*b.l;
                var a=PixelAt(b.p+dx+dz);var c=PixelAt(b.p-dx-dz);
                ChartFill(a,PixelAt(b.p+dx-dz),c,block);
                ChartFill(a,c,PixelAt(b.p-dx+dz),block);
            }
        }
        foreach(var t in mapWater)ChartFill(PixelAt(t.a),PixelAt(t.b),PixelAt(t.c),water);
        roadText.Clear();printed.Clear();
        void Line(Vector2 a,Vector2 b,float width,Color32 ink){
            if(Mathf.Max(a.x,b.x)<-10||Mathf.Min(a.x,b.x)>ChartW+10||Mathf.Max(a.y,b.y)<-10||Mathf.Min(a.y,b.y)>ChartH+10)return;
            Stroke(chartData,ChartW,ChartH,a,b,width,ink);
        }
        bool hasSchool=SchoolLabel(out var label);
        if(pixelsPerMetre>.68f){
            void Building(Vector3 center,string name){
                var at=PixelAt(center);
                float width=name.Length*17+12;
                var box=new Rect(at.x-width*.5f,ChartH-at.y-12,width,25);
                if(box.x<15||box.xMax>ChartW-15||box.y<50||box.yMax>ChartH-52)return;
                if((at-PixelAt(MapEye)).sqrMagnitude<36*36)return;
                roadText.Add((box,name));printed.Add(name);
            }
            Building(XZ(-3958,10110),"悠方购物中心");
            Building(XZ(-3600,9909),"东方希望中心");
        }
        foreach(var e in streets){
            var a=PixelAt(e.a);var b=PixelAt(e.b);
            bool major=e.w>=10||e.SixLane;
            if(pixelsPerMetre<.07f&&!major&&e.w<8)continue;
            Line(a,b,Mathf.Clamp(e.w*pixelsPerMetre,major?3:1,16),major?main:roadInk);
            if(roadText.Count>=10||pixelsPerMetre<.22f||string.IsNullOrEmpty(e.name)||printed.Contains(e.name)||(a-b).sqrMagnitude<72*72)continue;
            var mid=(a+b)*.5f;
            if(hasSchool&&(mid-label.center).sqrMagnitude<119*119)continue;
            bool nearStop=false;
            foreach(var point in Places)if((PixelAt(point)-mid).sqrMagnitude<135*135){nearStop=true;break;}
            if(nearStop&&pixelsPerMetre>.09f)continue;
            float size=e.name.Length*19+14;
            var box=new Rect(mid.x-size/2,ChartH-mid.y-12,size,25);
            if(box.x<14||box.xMax>ChartW-14||box.y<50||box.yMax>ChartH-52||(mid-PixelAt(MapEye)).sqrMagnitude<90*90)continue;
            bool clash=false;
            foreach(var q in roadText)if((q.r.center-box.center).sqrMagnitude<150*150){clash=true;break;}
            if(!clash){roadText.Add((box,e.name));printed.Add(e.name);}
        }
        if(pixelsPerMetre>.28f)RiverWays(false);
        Line(PixelAt(GateNode),PixelAt(XZ(38,0)),5,main);
        var prev=PixelAt(s.p);
        foreach(var v in s.route){
            var end=PixelAt(v);Line(prev,end,6,Mint);prev=end;
        }
        void Dot(Vector2 p,Color color,float d){
            Line(p,p,d+7,Ink);Line(p,p,d,color);Line(p,p,d*.38f,Ink);
        }
        if(s.route.Count>0)Dot(prev,Gold,21);
        if(previewPath!=null&&s.pin.HasValue&&!walking){
            var cursor=PixelAt(s.p);
            foreach(var v in previewPath){
                var next=PixelAt(v);Line(cursor,next,3,Gold);cursor=next;
            }
            Dot(cursor,Gold,16);
        }
        for(int i=0;i<Places.Length;i++)Dot(PixelAt(Places[i]),Gold,14);
        if(Returning)ReturnLine(false);
        if(walking)Dot(PixelAt(s.p),Gold,22);
        var eye=PixelAt(MapEye);var look=Q(MapYaw)*Vector3.forward;
        Line(eye,eye+new Vector2(look.x,look.z)*21,8,Mint);
        Dot(eye,Mint,19);
        if(s.pin.HasValue)Dot(PixelAt(s.pin.Value),PinInk,25);
        chart.SetPixels32(chartData);chart.Apply(false);mapDirty=false;
    }
    void ChartInput(Rect panel,Event e){
        var m=e.mousePosition;
        var at=new Vector2((m.x-panel.x)*ChartW/panel.width,(panel.yMax-m.y)*ChartH/panel.height);
        if(e.type==EventType.MouseUp&&dragging&&e.button==0){
            dragging=false;
            if(!moved&&panel.Contains(m)){
                int id=-1;float best=17*17;
                for(int i=0;i<Places.Length;i++){
                    float d=(PixelAt(Places[i])-at).sqrMagnitude;
                    if(d<best){id=i;best=d;}
                }
                bool schoolHit=id<0&&SchoolLabel(out var label)&&label.Contains(at);
                MarkPoint(id>=0?Places[id]:schoolHit?schoolWalk:GroundAt(at),id);
                if(schoolHit)FitRoute();
            }
            e.Use();return;
        }
        if(e.type==EventType.MouseDrag&&dragging&&e.button==0){
            var diff=dragStart-at;
            if(diff.sqrMagnitude>25)moved=true;
            if(moved)FocusMap(dragOrigin+XZ(diff.x,diff.y)/pixelsPerMetre,pixelsPerMetre);
            e.Use();return;
        }
        if(!panel.Contains(m))return;
        if(e.type==EventType.ScrollWheel){
            ZoomAt(at,Mathf.Pow(1.18f,Mathf.Clamp(-e.delta.y,-4,4)));e.Use();
        }else if(e.type==EventType.MouseDown&&e.button==0){
            dragStart=at;dragOrigin=mapCentre;dragging=true;moved=false;e.Use();
        }else if(e.type==EventType.MouseDown&&e.button==1){MarkPoint(null);e.Use();}
    }
    void RoutePanel(float w){
        float width=Mathf.Min(w-40,1060),x=(w-width)/2;
        float h=(width-36)*ChartH/ChartW,top=(720-h-170)/2;
        Rect pane=new Rect(x+18,top+68,width-36,h);
        RectFill(x,top,width,h+170,Ink);RectFill(x,top,width,3,Mint);
        TextAt(x+20,top+14,walking?"步行探索":s.pilot?StopName(s.destination):"城市地图",23,Color.white,205);
        string title=Returning?"原路回车   "+DistanceText(BackDistance):previewPath!=null?"路线预览":
            LeafActive?(gardenGuide==CoffeeOut?"西南咖啡厅   ":gardenGuide==3?"交子之环   ":gardenGuide==1?"银杏书亭   ":"返回车位   ")+DistanceText(LeafDistance(out _,out _)):
            s.route.Count>0?"路线剩余   "+DistanceText(Remaining()):walking?"距车   "+DistanceText((foot-s.p).magnitude):"自由探索";
        TextAt(x+232,top+18,title,17,Gold,200);
        if(Btn(x+width-407,top+12,124,"当前位置"))FocusMap(MapEye,walking?3.8f:1.85f);
        if(Btn(x+width-276,top+12,119,"查看全程"))FitRoute();
        if(Btn(x+width-150,top+12,132,"返回   Esc")){CloseChart();return;}
        ChartInput(pane,Event.current);
        if(mapDirty)DrawChart();
        GUI.DrawTexture(pane,chart);
        float kx=pane.width/ChartW,ky=pane.height/ChartH;
        foreach(var (box,name) in roadText){
            var pos=box.center;
            float left=pane.x+pos.x*kx-box.width/2,y=pane.y+pos.y*ky-12;
            if(s.pin.HasValue&&(new Vector2(pos.x,ChartH-pos.y)-PixelAt(s.pin.Value)).sqrMagnitude<92*92)continue;
            if(left<pane.x||left+box.width>pane.xMax)continue;
            RectFill(left,y,box.width,25,Ink);TextAt(left,y-1,name,14,Pale,box.width,TextAnchor.MiddleCenter);
        }
        for(int i=0;i<Places.Length;i++){
            var loc=PixelAt(Places[i]);
            if(s.landmark==i||loc.x<4||loc.x>ChartW-4||loc.y<30||loc.y>ChartH-40)continue;
            float span=16*Labels[i].Length+16;
            float cx=pane.x+loc.x*kx,cy=pane.yMax-loc.y*ky;
            float left=cx+span+15<pane.xMax?cx+14:cx-span-14;
            if(pixelsPerMetre<.09f&&i!=s.destination)continue;
            if(s.pin.HasValue&&Mathf.Abs(PixelAt(s.pin.Value).y-loc.y)<32&&Mathf.Abs(PixelAt(s.pin.Value).x-loc.x)<span+30)continue;
            RectFill(left,cy-13,span,26,Ink);TextAt(left,cy-14,Labels[i],15,Gold,span,TextAnchor.MiddleCenter);
        }
        if(SchoolLabel(out var label)){
            float left=pane.x+label.x*kx,topEdge=pane.yMax-label.yMax*ky;
            RectFill(left,topEdge,label.width*kx,label.height*ky,Ink);
            TextAt(left,topEdge+(label.height*ky-26)/2,"天府六小",14,SchoolPin?PinInk:Mint,label.width*kx,TextAnchor.MiddleCenter);
        }
        TextAt(pane.x+14,pane.y+6,"N  ↑",15,Color.white);
        float metre=Mathf.Pow(10,Mathf.Floor(Mathf.Log10(142/(kx*pixelsPerMetre))));
        if(metre*kx*pixelsPerMetre<48)metre*=3;
        RectFill(pane.x+15,pane.yMax-12,metre*kx*pixelsPerMetre,2,Pale);
        TextAt(pane.x+15,pane.yMax-39,DistanceText(metre),13,Pale);
        TextAt(pane.xMax-288,pane.yMax-29,"© OpenStreetMap contributors   ·   ODbL",11,Pale,275,TextAnchor.MiddleRight);
        float y0=pane.yMax+7;
        string status=mapStatus!=""?mapStatus:s.pin.HasValue?(s.landmark<0?(IsGrocerPin?"小满生鲜":SchoolPin?"天府六小街边":"地图标记"):Labels[s.landmark])+"   ·   直线 "+DistanceText(Flat(s.pin.Value-MapEye).magnitude):"点击标记地点   ·   拖动平移   ·   滚轮缩放";
        bool compact=pane.width<940;
        if(compact&&!s.pin.HasValue&&mapStatus=="")status="点击标记地点   ·   拖动平移";
        TextAt(pane.x,y0,status,16,s.pin.HasValue?PinInk:Pale,Mathf.Min(376,pane.width-548));
        TextAt(pane.x,y0+33,compact?"滚轮缩放    右键清除标记":previewPath!=null?"绿色  当前路线    金色  预览    右键  清除标记":"绿色  当前位置     金色  地标与车位     右键  清除标记",14,Pale,396);
        float right=pane.xMax;
        if(Btn(right-542,y0+6,121,"小满生鲜"))MarkGrocer();
        if(Btn(right-409,y0+6,55," - "))ZoomAt(MidChart,.5f);
        if(Btn(right-348,y0+6,55,"+"))ZoomAt(MidChart,2);
        if(walking){
            if(Btn(right-284,y0+6,132,Returning?"结束回程":"原路回车"))ToggleReturn();
            if(Btn(right-144,y0+6,144,Returning?"跟随足迹":s.pin.HasValue?"保留并返回":"继续步行",true))CloseChart();
        }else{
            if(s.pin.HasValue){
                if(Btn(right-284,y0+6,132,"开始导航"))DriveToMark(false);
                if(Btn(right-144,y0+6,144,"自动驾驶",true))DriveToMark();
            }else{
                if(Btn(right-284,y0+6,132,"快速出发 H"))menu=6;
                if(Btn(right-144,y0+6,144,"地标列表",true))menu=2;
            }
        }
    }
}
