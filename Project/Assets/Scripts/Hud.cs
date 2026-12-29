using UnityEngine;
using System.Collections.Generic;
public partial class Chengdu {
    Font uiFont;GUIStyle label;
    static readonly string[] Modes={"城市驾驶","儿童模拟  ·  城市","儿童模拟  ·  乐园"};
    static readonly string[] Levels={"流畅","均衡","高画质","极致"};
    static readonly string[] Views={"跟车","驾驶位","后排","乘客镜头","驾驶员镜头"};
    static readonly Color Ink=new Color(.035f,.069f,.107f,.91f),Mint=ColorOf("79f6d3"),Pale=ColorOf("b8c9d9"),Gold=ColorOf("ffce75");
    void RectFill(float x,float y,float w,float h,Color c){
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void TextAt(float x,float y,string text,int size,Color c,float width=460,TextAnchor anchor=TextAnchor.MiddleLeft){
        label.fontSize=size;label.normal.textColor=c;label.alignment=anchor;
        GUI.Label(new Rect(x,y,width,size+12),text,label);
    }
    bool Btn(float x,float y,float w,string txt,bool on=false){
        Rect r=new Rect(x,y,w,46);
        bool hover=r.Contains(Event.current.mousePosition);
        RectFill(x,y,w,46,on?Mint:hover?ColorOf("355466"):ColorOf("233445"));
        TextAt(x+16,y+7,txt,17,on?Ink:Color.white,w-25);
        return GUI.Button(r,"",GUIStyle.none);
    }
    const int MapWidth=328,MapHeight=292;
    readonly Color32[] mapPixels=new Color32[MapWidth*MapHeight];
    Texture2D miniMap;
    // Local raster coordinates avoid IMGUI rotation and clipping errors on HiDPI displays.
    void MapStroke(Vector2 a,Vector2 b,float width,Color32 color){
        Stroke(mapPixels,MapWidth,MapHeight,a,b,width,color);
    }
    static void Stroke(Color32[] pixels,int cols,int rows,Vector2 a,Vector2 b,float width,Color32 color){
        var delta=b-a;
        int steps=Mathf.Max(1,Mathf.CeilToInt(Mathf.Max(Mathf.Abs(delta.x),Mathf.Abs(delta.y))));
        int radius=Mathf.Max(1,Mathf.RoundToInt(width/2));
        for(int k=0;k<=steps;k++){
            var p=a+delta*(k/(float)steps);
            int u=Mathf.RoundToInt(p.x),v=Mathf.RoundToInt(p.y);
            if(u< -radius||v< -radius||u>=cols+radius||v>=rows+radius)continue;
            for(int y=Mathf.Max(0,v-radius);y<=Mathf.Min(rows-1,v+radius);y++)
            for(int x=Mathf.Max(0,u-radius);x<=Mathf.Min(cols-1,u+radius);x++)
                if((x-u)*(x-u)+(y-v)*(y-v)<=radius*radius)pixels[y*cols+x]=color;
        }
    }
    Vector3 lastMapPosition,lastMapNode;
    int lastMapCount;
    float lastMapYaw;
    double nextMapFrame;
    void Mini(float x,float y){
        var delta=(lastMapPosition-MapEye).sqrMagnitude;
        int count=s.route.Count;
        var node=count>0?s.route[0]:Vector3.zero;
        var angle=Mathf.Abs(Mathf.DeltaAngle(lastMapYaw,MapYaw));
        double now=Time.unscaledTimeAsDouble;
        if(!miniMap||lastMapCount!=count||node!=lastMapNode||delta>4||angle>6||
           now>=nextMapFrame&&(delta>.04f||angle>.6f)){
            RedrawMap();
            lastMapCount=count;lastMapNode=node;lastMapYaw=MapYaw;lastMapPosition=MapEye;
            nextMapFrame=now+.04;
        }
        RectFill(x,y,176,158,Ink);
        GUI.DrawTexture(new Rect(x+6,y+6,164,146),miniMap);
        TextAt(x+14,y+7,"N",13,Pale);
    }
    void RedrawMap(){
        if(!miniMap)miniMap=new Texture2D(MapWidth,MapHeight,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        System.Array.Clear(mapPixels,0,mapPixels.Length);
        var center=new Vector2(MapWidth/2,MapHeight/2);
        Vector2 Local(Vector3 p)=>center+new Vector2(p.x-MapEye.x,p.z-MapEye.z)*1.12f;
        Color32 stroke=ColorOf("597485");
        if(park){
            var a=XZ(10000,65);var b=XZ(10065,65);var c=XZ(10065,-65);var d=XZ(10000,-65);
            MapStroke(Local(a),Local(b),9,stroke);MapStroke(Local(b),Local(c),9,stroke);
            MapStroke(Local(c),Local(d),9,stroke);MapStroke(Local(d),Local(a),9,stroke);
        }else{
            if(MapEye.z>6300||MapEye.z< -8000){
                Color32 water=ColorOf("175878");
                foreach(var t in mapWater){
                    if(Mathf.Max(t.a.z,Mathf.Max(t.b.z,t.c.z))<MapEye.z-132||
                       Mathf.Min(t.a.z,Mathf.Min(t.b.z,t.c.z))>MapEye.z+132)continue;
                    MapFill(mapPixels,MapWidth,MapHeight,Local(t.a),Local(t.b),Local(t.c),water);
                }
            }
            var id=Index(MapEye);
            for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
                if(!tiles.TryGetValue(id+new Vector2Int(i,j),out var tile))continue;
                foreach(var street in tile.roads){
                    if((street.a-MapEye).sqrMagnitude<85000)MapStroke(Local(street.a),Local(street.b),street.w*.84f,stroke);
                }
            }
            RiverWays(true);
            if(MapEye.magnitude<180)MapStroke(Local(GateNode),Local(XZ(38,0)),10,ColorOf("95aeb8"));
        }
        var prev=s.p;
        foreach(var v in s.route){
            if((prev-s.p).sqrMagnitude>50000)break;
            MapStroke(Local(prev),Local(v),5,Mint);prev=v;
        }
        if(!park&&!train){
            if(walking){
                if(Returning)ReturnLine(true);
                MapBeacon(Local(s.p),Gold);
                if(buddy!=null)MapBeacon(Local(partner),Color.white);
            }
            if(s.pin.HasValue)MapBeacon(Local(s.pin.Value),PinInk);
        }
        float rad=MapYaw*Mathf.Deg2Rad;
        var dir=new Vector2(Mathf.Sin(rad),Mathf.Cos(rad));
        for(int i=0;i<22;i++)MapStroke(center+dir*(15-i),center+dir*(14-i),1+i*.81f,Gold);
        miniMap.SetPixels32(mapPixels);miniMap.Apply(false);
    }
    const string GameTitle="天府人间", Tagline="天府之国，烟火人间。";
    bool openingVisible;
    double openingStart=-1;

    void DrawOpening(float w,float elapsed){
        float fadeIn=Mathf.SmoothStep(0,1,elapsed/.65f);
        float fadeOut=1-Mathf.SmoothStep(0,1,(elapsed-2.25f)/.75f);
        float alpha=fadeIn*fadeOut;
        float y=278+10*(1-fadeIn);
        Color warm=new Color(1,.97f,.89f,alpha);
        Color amber=new Color(1,.83f,.55f,alpha);
        RectFill(0,0,w,720,new Color(.02f,.04f,.07f,.65f*fadeOut));
        RectFill(w/2-166,y+14,58,1,amber);
        RectFill(w/2+108,y+14,58,1,amber);
        TextAt(0,y,"L I F E   I N   T I A N F U",16,amber,w,TextAnchor.MiddleCenter);
        TextAt(0,y+36,GameTitle,76,warm,w,TextAnchor.MiddleCenter);
        warm.a=fadeOut*Mathf.SmoothStep(0,1,(elapsed-.32f)/.6f);
        TextAt(0,y+146,Tagline,24,warm,w,TextAnchor.MiddleCenter);
        TextAt(0,y+202,"F2 / START   本地同游     ·     F3   单人航拍",16,amber,w,TextAnchor.MiddleCenter);
    }

    void OnGUI(){
        if(Event.current.type==EventType.Layout)return;
        if(body==null||inspecting||hideHud&&menu==0&&!lobby&&!InLocal&&!flying)return;
        if(label==null){
            uiFont=Resources.Load<Font>("DriveSans");
            label=new GUIStyle(GUI.skin.label){font=uiFont,clipping=TextClipping.Clip};
        }
        float scale=Screen.height/720f,w=Screen.width/scale;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if(LocalHud(w))return;
        if(openingVisible){
            if(Event.current.type!=EventType.Repaint)return;
            // Start on the first rendered frame, after the world has loaded.
            double now=Time.realtimeSinceStartupAsDouble;
            if(openingStart<0)openingStart=now;
            float elapsed=(float)(now-openingStart);
            if(elapsed<3){DrawOpening(w,elapsed);return;}
            openingVisible=false;
        }
        if(photoAngle>=0){
            float x0=(w-614)/2;
            RectFill(x0,646,614,46,Ink);
            RectFill(x0,646,4,46,Mint);
            TextAt(x0+17,656,"SUV   /   0"+(photoAngle+1)+"   "+carAngles[photoAngle].label,16,Mint);
            TextAt(x0+180,657,"左右键切换   右键旋转   滚轮变焦   K 光照   P 隐藏   O 返回",15,Color.white);
            return;
        }
        if(menu==OrchardMenu){OrchardPanel(w);return;}
        if(menu==5){
            RectFill(0,0,w,720,new Color(0,.015f,.035f,.63f));
            RoutePanel(w);return;
        }
        if(tray){CoffeePanel(w);return;}
        if(StationRiding){StationRidePanel(w);return;}
        if(InsideMetro&&!spotting&&menu!=6){
            MetroPanel(w);
            if(menu==4){
                RectFill(w*.5f-127,28,254,43,Ink);
                TextAt(w*.5f-127,35,"已暂停    Esc 继续",16,Gold,254,TextAnchor.MiddleCenter);
            }
            return;
        }
        if(spotting&&walking&&menu==0){SightHud(w);return;}
        if(Returning&&menu==0)GuideBack(w);
        else if(s.pin.HasValue&&menu==0&&!park&&!train)PinGuide(w);
        if(walking&&menu!=6){
            FreshHint(w);
            RectFill(24,24,266,76,Ink);RectFill(24,24,4,76,Mint);
            TextAt(41,32,(walkKid?"小朋友":"女主角")+"   /   "+(ridingLift!=null?"电梯":rooftop!=null?"空中花园":footBelow?"地下车库":park?"自由乐园":"成都街头"),16,Mint);
            var to=Flat(s.p-foot);
            float angle=Mathf.DeltaAngle(lookYaw,Yaw(to));
            TextAt(41,57,"SUV    "+(rooftop!=null||ridingLift!=null?"楼下":Mathf.Abs(angle)>130?"后方":angle>30?"右侧":angle< -30?"左侧":"前方")+"   "+(s.p-foot).magnitude.ToString("0.0")+" m",19,Color.white);
            if(!park&&menu==0){
                if(Event.current.type==EventType.Repaint)Mini(24,506);
                RectFill(24,470,176,35,Ink);
                TextAt(36,473,"探索地图    M",16,Mint,158);
                if(GUI.Button(new Rect(24,470,176,194),"",GUIStyle.none)){ShowRoute();return;}
            }
            if(rooftop==null&&ridingLift==null){
                var canvas=GUI.matrix;
                GUI.matrix=canvas*Matrix4x4.Translate(new Vector3(190,0,0));
                GardenCompass();GUI.matrix=canvas;
            }
            if(!LiftHUD()){
            if(!footBelow&&NearWanan(foot)){StationGuide();CrossingGuide();}
            else if(!footBelow&&!park&&!CourtHint())ShopHint();
            if(!footBelow&&islandOutline!=null&&Flat(foot-islandTile).sqrMagnitude<370*370&&(OnIsland(foot)||IslandBay()&&Flat(foot-islandTile).sqrMagnitude<165*165)){
                RectFill(24,106,292,38,Ink);
                TextAt(41,110,"芙蓉岛公园   /   "+(foot.y>5?"屋顶观景台":foot.y>.17f?(foot.x< -1340?"花园坡道":foot.z>7160&&foot.x< -1302?"北桥":"东桥"):OnIsland(foot)?"林间步道":"岸边入口"),16,Gold);
             }else if(!footBelow&&(InHall(foot)||!tourDone&&Flat(foot-ExpoGate).sqrMagnitude<132*132)){
                HallHud();
            }else if(!footBelow&&AtCoffee(foot)){
                RectFill(24,106,352,38,Ink);
                TextAt(41,110,"交子之环   /   E 到吧台调制两杯饮品",16,Gold);
            }else if(!footBelow&&AtMallBench(foot)){
                RectFill(24,106,352,38,Ink);
                TextAt(41,110,seatProgress>0?"悠方广场   /   E 起身   C 视角":NearbyBench()>=0?"悠方广场   /   E 一起坐下":"悠方广场   /   走到长椅前",16,Gold);
            }else if(!footBelow&&ReadingDeck(foot)){
                RectFill(24,106,352,38,Ink);
                TextAt(41,110,seatProgress>0?"银杏书亭   /   E 起身   C 视角":NearbyBench()>=0?"银杏书亭   /   E 一起坐下":"银杏书亭   /   入内到长椅前",16,Gold);
            }else if(!footBelow&&visibleFans>0&&foot.x< -3280&&foot.x> -5005&&
                      Mathf.Abs(foot.z-(10021+(foot.x+3300)*.031f))<23){
                RectFill(24,106,352,38,Ink);
                TextAt(41,110,golden?"交子大道    /    U  切换银杏青叶":"交子大道    /    U  切换银杏金叶",16,Gold);
            }else if(!footBelow&&Flat(foot-ScreenCentre).sqrMagnitude<125*125){
                var p=CentreUV(foot);
                RectFill(24,106,370,38,Ink);
                string hint=AtSeaScreen()?"环球中心    /    "+tideNames[tideTheme]+"    E  切换海景":
                    Mathf.Abs(p.z)>33?"环球中心    /    沿广场走到大屏正前方":
                    p.x<249?"环球中心    /    后退至广场中央看海景":"环球中心    /    走近广场大屏";
                TextAt(41,110,hint,16,Gold);
            }else if(!footBelow&&Flat(foot-twinAxis).sqrMagnitude<145*145){
                RectFill(24,106,352,38,Ink);
                string hint=seatProgress>0?"双塔观景座   /   E 起身   C 视角":NearbyBench()>=0?"双塔观景座   /   E 一起坐下":
                    foot.x< -3220?"天府双塔   /   穿过两塔到林荫道尽头":"天府双塔   /   回望双塔   K 切换天色";
                TextAt(41,110,hint,16,Gold);
            }else if(!footBelow&&foot.y<.18f&&foot.z>7455&&foot.z<7830&&foot.x< -1500&&foot.x> -1810){
                RectFill(24,106,366,38,Ink);
                var offset=Flat(watersideSeats[0].p-foot);
                for(int i=1;i<watersideSeats.Length;i++){
                    var d=Flat(watersideSeats[i].p-foot);
                    if(d.sqrMagnitude<offset.sqrMagnitude)offset=d;
                }
                bool stage=(stageMark-foot).sqrMagnitude<offset.sqrMagnitude;
                if(stage)offset=Flat(stageMark-foot);
                float bearing=Mathf.DeltaAngle(lookYaw,Yaw(offset));
                string hint=AtTheatre()?(storyTime<0?"渔火水岸   /   E 看故事《小鱼问路》":"渔火水岸   /   E 收起故事"):
                    seatProgress>0?"府滨北路   /   E 起身   C 视角":NearbyBench()>=0?"府滨北路   /   E 一起坐下":
                    "府滨北路   /   "+(stage?"鱼灯舞台":"观景亭")+"   "+(Mathf.Abs(bearing)>130?"后方":bearing>30?"右侧":bearing< -30?"左侧":"前方")+"   "+DistanceText(offset.magnitude);
                if(storyTime>=0&&menu==0)TaleCaption(w);
                TextAt(41,110,hint,16,Gold);
            }else if(!footBelow&&foot.y<.18f&&Flat(foot-reedOrigin).sqrMagnitude<66*66){
                RectFill(24,106,364,38,Ink);
                string hint=seatProgress>0?"江滩公园   /   E 起身   C 视角":NearbyBench()>=0?"江滩公园   /   E 一起坐下":
                    "江滩公园   /   沿江观景座   "+Flat(foot-reedOrigin).magnitude.ToString("0")+" m";
                TextAt(41,110,hint,16,Gold);
            }else if(CreekActive){
                RectFill(24,106,292,38,Ink);
                TextAt(41,110,foot.y>.17f?"江滩公园   /   水上木桥":
                    foot.x< -1760?"世纪城路   /   江滩公园入口":"江滩公园   /   双桥步道",16,Gold);
            }else if(!footBelow&&Flat(foot-Places[10]).sqrMagnitude<440*440){
                Vector3 offset=Flat(Places[10]-foot);
                float bearing=Mathf.DeltaAngle(lookYaw,Yaw(offset));
                RectFill(24,106,292,38,Ink);
                string label=foot.y>.2f?"五岔子大桥   /   锦江": "五岔子大桥   "+(Mathf.Abs(bearing)>130?"后方":bearing>30?"右侧":bearing< -30?"左侧":"前方")+"   "+offset.magnitude.ToString("0")+" m";
                TextAt(41,110,label,16,Gold);
                if(foot.y<.18f&&Flat(foot-reedOrigin).sqrMagnitude<185*185){
                    var v=Flat(reedOrigin-foot);
                    float parkAngle=Mathf.DeltaAngle(lookYaw,Yaw(v));
                    RectFill(24,146,292,38,Ink);
                    TextAt(41,150,"江滩公园   "+(Mathf.Abs(parkAngle)>130?"后方":parkAngle>30?"右侧":parkAngle< -30?"左侧":"前方")+"   "+v.magnitude.ToString("0")+" m",16,Gold);
                }
            }
            if(!footBelow&&(foot-BookOrigin).sqrMagnitude<220*220){
                var entrance=BookPoint(6,0,-22);
                var offset=Flat(entrance-foot);
                float bearing=Mathf.DeltaAngle(lookYaw,Yaw(offset));
                RectFill(24,106,266,38,Ink);
                float z=RoomSpace(foot).z;
                string area=z< -11?"艺术展厅":z< -8?"下行台阶":z>11?"阶梯座席":RoomSpace(foot).x>9.5f?"静思廊":RoomSpace(foot).x<4.6f?"临湖阅读区":"书架区";
                TextAt(41,110,seated?"阶梯座席    E 起身   C 视角":AtForum()?"阶梯座席   /   E 一起坐下":InLibrary(foot)?"中信书店   /   "+area:offset.magnitude<5?"中信书店   /   入口广场":"中信书店   "+(Mathf.Abs(bearing)>130?"后方":bearing>30?"右侧":bearing< -30?"左侧":"前方")+"   "+offset.magnitude.ToString("0")+" m",16,Gold);
            }
            }
            RectFill(0,678,w,42,Ink);
            if(ridingLift!=null)TextAt(24,683,"自动进出电梯      鼠标 / ← →   环顾      T   换人      K   天气      P   隐藏界面      R   复位      Esc   暂停",15,Color.white,w-30);
            else if(touring)TextAt(24,683,"到站自动下车      鼠标 / ← →   环顾      滚轮   远近      C   视角      T   换人      K   天气      P   隐藏界面      Esc   暂停",15,Color.white,w-30);
            else TextAt(24,683,"WASD 行走    Shift 快走    鼠标 / ← → 转向    Tab 光标    Q 换肩    C 视角    滚轮 远近    T 换人    B 同行    E 互动    按住 V 远眺    R 复位    K 天气    Esc 暂停",15,Color.white,w-30);
            TextAt(w-328,650,"© OpenStreetMap contributors  ·  ODbL",11,Color.white,309,TextAnchor.MiddleRight);
            if(menu!=0||Time.unscaledTime<noteEnd){
                RectFill(w/2-184,88,368,44,Ink);
                TextAt(w/2-184,95,menu!=0?"已暂停    Esc   继续":note,17,Gold,368,TextAnchor.MiddleCenter);
            }
            return;
        }

        RectFill(24,24,300,72,Ink);RectFill(24,24,4,72,Mint);
        TextAt(42,30,Modes[mode]+"  /  "+Levels[quality]+"  /  "+SkyName,14,Mint);
        TextAt(42,54,train?RailLabel():road,21,Color.white,275);
        string status=s.parked?"泊车完成":s.pilot?"AI  /  "+StopName(s.destination):
                      s.route.Count>0?"手动  /  "+StopName(s.destination):Views[s.view];
        if(RearVisible){
            // Keep the vanishing point and overhead destination signs unobstructed.
            float centre=w-190;
            RearDisplay(centre);
            RectFill(centre-166,190,332,34,Ink);
            RectFill(centre-166,190,4,34,Mint);
            TextAt(centre-152,193,Fleet[s.car],15,Color.white,56);
            TextAt(centre-97,193,status,15,Gold,249,TextAnchor.MiddleRight);
        }else{
            RectFill(w-238,24,214,72,Ink);
            TextAt(w-220,30,Fleet[s.car],17,Color.white);
            TextAt(w-220,57,status,14,Gold);
        }
        if(!train){
            if(Event.current.type==EventType.Repaint)Mini(24,506);
            LimitDisplay(w);
            if(!park){
                RectFill(24,470,176,35,Ink);
                TextAt(35,473,s.route.Count>0?"剩余  "+DistanceText(Remaining()):"探索地图   ·   M",16,Mint,158);
                if(menu==0&&GUI.Button(new Rect(24,470,176,194),"",GUIStyle.none)){ShowRoute();return;}
            }
        }
        if(s.car>=9&&s.car<=11){
            var vec=body.InverseTransformPoint(job.incident.position);
            var angle=Yaw(vec);
            TextAt(w/2-82,156,Mathf.Abs(angle)>100?"后方":angle>18?"右前方":angle< -18?"左前方":"正前方",18,Gold,164,TextAnchor.MiddleCenter);
        }
        if(s.car==0&&s.damage.loss>.01f){
            RectFill(w-238,420,214,42,Ink);
            TextAt(w-223,426,s.damage.loss>=.95f?"正在抢修":$"车损 {s.damage.loss:P0}   R  完全修复",15,Gold,205);
        }
        if(s.car==0&&s.chassis.limiting)TextAt(w-210,523,s.chassis.braking?"制动力调节":"牵引力调节",15,Gold,185,TextAnchor.MiddleRight);
        RectFill(w-238,553,214,111,Ink);
        TextAt(w-220,551,Mathf.RoundToInt(Mathf.Abs(s.speed)*3.6f).ToString("000"),50,Color.white);
        if(s.car==0)IndicatorHud(w-86);
        TextAt(w-110,579,"km/h",14,Pale);
        TextAt(w-55,571,s.parked?"P":s.speed<0?"R":"D",22,Mint);
        RectFill(w-218,620,174,3,ColorOf("536578"));RectFill(w-218,620,174*Mathf.Clamp01(Mathf.Abs(s.speed)/(train?72:s.car==0?Chassis.TopSpeed:39)),3,Mint);
        TextAt(w-220,628,s.car==0?"SUV   /   "+(s.speed<0?"R":"D"+s.chassis.gear)+"   "+Mathf.RoundToInt(s.chassis.rpm)+" rpm":Status(),14,Pale);
        RectFill(0,683,w,37,Ink);
        TextAt(24,687,"W S  加减速     A D  转向     空格  制动     C  镜头     B  后视    E  上下车    O  看车    K  天气    Tab  托管     M  地图     V  车库     F  模式     G  画质     H  出生点    R  修复复位     Esc  菜单",14,Color.white,w-32);
        TextAt(w-328,657,"© OpenStreetMap contributors  ·  ODbL",11,Color.white,309,TextAnchor.MiddleRight);
        string tip=Time.unscaledTime<noteEnd?note:Hint();
        if(tip!=""){
            float y=w>=930?608:250;
            RectFill(w/2-217,y,434,40,Ink);TextAt(w/2-217,y+5,tip,16,Gold,434,TextAnchor.MiddleCenter);
        }
        if(menu==0)return;
        RectFill(0,0,w,720,new Color(0,.015f,.035f,.54f));

        float x=w/2-330;
        RectFill(x,90,660,532,Ink);RectFill(x,90,660,3,Mint);
        TextAt(x+26,111,menu==1?"选择车辆":menu==2?"目的地":menu==6?"快速出发  /  出生点":GameTitle,28,Color.white);
        if(menu==3)TextAt(x+26,154,Tagline,16,Gold);
        if(Btn(x+510,110,122,"返回   Esc"))menu=0;
        if(menu==1){
            for(int i=0;i<Fleet.Length;i++){
                if(Btn(x+26+i%3*205,181+i/3*60,194,Fleet[i],s.car==i)){SelectCar(i);break;}
            }
            TextAt(x+26,548,"切换车辆会在对应起点重置驾驶。地铁按 L 切换 1 号线与 6 号线。",15,Pale,610);
        }else if(menu==6){
            for(int i=0;i<Labels.Length;i++)if(Btn(x+26+i%3*205,190+i/3*60,194,Labels[i])){StartAt(i);return;}
            TextAt(x+26,499,"选择后将结束当前行程，驾驶 SUV 从所选地点的停车位出发。",16,Gold,610);
            TextAt(x+26,536,"抵达后按 E 两人一起下车，按 T 交换控制。",16,Pale,610);
        }else if(menu==2){
            for(int i=0;i<Labels.Length;i++)if(Btn(x+26+i%3*205,190+i/3*60,194,Labels[i],i==s.destination)){MarkPoint(Places[i],i);ShowRoute();return;}
            if(Btn(x+436,430,194,"自由巡游"))Navigate(-1);
            TextAt(x+26,499,"选择地标后在地图上开始导航或自动驾驶。",16,Pale,610);
        }else if(menu==3){
            for(int i=0;i<3;i++)if(Btn(x+26+i*205,190,194,Modes[i],mode==i))Switch(i);
            for(int i=0;i<4;i++)if(Btn(x+26+i*153,259,143,Levels[i],quality==i))Quality(i);
            TextAt(x+26,352,"本草荟地库、小区内部与特种作业为模拟场景。",16,Pale,600);
            TextAt(x+26,437,"SUV    ,  左转灯       .  右转灯       /  双闪       J  近光灯",16,Mint,600);
        TextAt(x+26,390,"道路与轨道数据  © OpenStreetMap contributors  /  ODbL",15,Pale,600);
            if(Btn(x+231,510,194,"快速出发   H"))menu=6;
            if(Btn(x+26,510,194,"退出游戏"))Application.Quit();
        }
    }
}
