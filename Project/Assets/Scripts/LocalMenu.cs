using UnityEngine;
using UnityEngine.InputSystem;

public partial class Chengdu {
    static readonly string[] Choices={"继续游玩","返回自己的车","前往熊猫乐园","队友地图与集合","环道竞速","公路冲刺","步道赛跑","合作寻宝","切换天气","分屏画质","结束本地同游"};
    int exitAsked=-1;
    float exitUntil;
    Texture2D atlas;
    static int Wrap(int n,int length)=>(n%length+length)%length;
    void LocalInput(){
        Seat reconnected=null;
        // Reuse the original device if Unity reconnected it. Start claims a
        // vacant slot only if the replacement is not bound to another seat.
        foreach(var g in Gamepad.all)if(g.startButton.wasPressedThisFrame){
            if(seats.Exists(q=>q.pad==g))continue;
            var vacant=seats.Find(q=>!q.Online);
            if(vacant!=null){vacant.pad=g;reconnected=vacant;}
        }
        if(Input.GetKeyDown(KeyCode.F2)){EndLocal();return;}
        foreach(var p in players){
            var c=p.seat.Read(this);p.cmd=default;
            if(p.seat==reconnected)continue;
            if(!p.seat.Online){if(group.Contains(p))Withdraw(p);if(p.ride>=0)LeaveRide(p);ReleaseDog(p);continue;}
            if(p.chart){
                if(c.map||c.back||c.menu){p.chart=false;continue;}
                p.target=Wrap(p.target+c.side+c.step,players.Count);
                if(c.ok){
                    var dest=players[p.target];
                    if(dest==p||dest.Racing||dest.At.y<0)p.Note("请选择地面活动中的队友");
                    else GoTo(p,dest.At,p.driving);
                }
                continue;
            }
            if(pendingInvite&&!group.Contains(p)&&!p.declined&&!p.menu){
                if(c.swap||c.back){Reply(p,c.swap);continue;}
            }
            if(group.Contains(p)){
                if(c.back||c.menu){Withdraw(p);continue;}
                if(pendingInvite){
                    if(p==inviter&&c.swap&&group.Count>=2)BeginActivity();
                    continue;
                }
                if(c.reset&&p.Racing&&p.place==0)ResetGrid(p);
                if(RaceHold(p))continue;
            }else{
                if(c.menu||c.back){p.menu=!p.menu;p.option=0;continue;}
                if(c.map){p.chart=true;p.menu=false;continue;}
                if(p.menu){
                    p.option=Wrap(p.option+c.step,p.Id==0?Choices.Length:8);
                    if(p.option==4)p.laps=Mathf.Clamp(p.laps+c.side,1,9);
                    if(c.ok){
                        switch(p.option){
                            case 0:p.menu=false;break;
                            case 1:EnterVehicle(p);break;
                            case 2:GoTo(p,Pad(p.Id-1.5f,0,-4.1f),false);break;
                            case 3:p.chart=true;p.menu=false;break;
                            case 8:s.sky=(s.sky+1)%SkyCount;LightPreset();break;
                            case 9:
                                int next=adaptive?0:quality+1;adaptive=next>3;
                                if(players.Count>=3){
                                    splitLoad=0;busyFrames=samples=0;sampleTime=0;
                                    Quality(adaptive?0:next);
                                }else if(!adaptive)Quality(next);
                                break;
                            case 10:
                                if(exitAsked==p.Id&&exitUntil>Time.unscaledTime){EndLocal();return;}
                                exitAsked=p.Id;exitUntil=Time.unscaledTime+3;break;
                            default:Invite(p,p.option-3);break;
                        }
                    }
                    continue;
                }
                if(c.action){Interact(p);continue;}
                if(c.extra||c.swap)DogAction(p,c.extra);
                if(c.sky&&p.Id==0){s.sky=(s.sky+1)%SkyCount;LightPreset();}
            }
            p.orbit+=c.look.x*Time.deltaTime*135;
            p.pitch=Mathf.Clamp(p.pitch-c.look.y*Time.deltaTime*90,3,62);
            p.cmd=c;
        }
    }
    bool LocalHud(float w){
        if(lobby){
            RectFill(0,0,w,720,new Color(.014f,.044f,.076f,.9f));
            float x=w*.5f-412;
            TextAt(x,92,"天府人间     /     本地同游",34,Color.white,760);
            TextAt(x,151,"手柄按 START 加入    ·    键鼠按空格加入    ·    左右切换角色",18,Mint,820);
            for(int i=0;i<4;i++){
                float y=209+i*76;
                RectFill(x,y,824,65,ColorOf(i<seats.Count?"183346":"112233"));
                RectFill(x,y,5,65,ColorOf(TeamColors[i]));
                TextAt(x+24,y+14,"P"+(i+1),23,ColorOf(TeamColors[i]));
                if(i>=seats.Count){TextAt(x+113,y+16,"等待加入",18,Pale);continue;}
                var q=seats[i];
                TextAt(x+113,y+16,q.keyboard?"键盘与鼠标":q.pad.displayName,18,Color.white,428);
                TextAt(x+584,y+16,q.kid?"<   小孩   >":"<   大人   >",18,Gold);
                if(i==0)TextAt(x+745,y+16,"领队",16,Mint);
            }
            TextAt(x,550,"领队按 A / 回车出发    ·    B / Esc 离开    ·    一人也能先逛公园",19,Color.white,842);
            TextAt(x,594,"普通单人模式下，室外停稳后按 F3 或手柄方向键上开启无人机",16,Pale,846);
            return true;
        }
        if(flying){
            RectFill(28,28,330,80,Ink);RectFill(28,28,4,80,Mint);
            TextAt(48,37,returningFlight?"自动返航":"航拍   /   "+SkyName,18,Mint);
            TextAt(48,68,$"高度 {air.y:0} m     距起点 {(air-launch).magnitude:0} m     {droneFov:0}°",16,Color.white);
            RectFill(w*.5f-11,360,22,1,Pale);RectFill(w*.5f,349,1,22,Pale);
            RectFill(0,671,w,49,Ink);
            TextAt(0,681,"WASD / 左摇杆 移动     右键 / 右摇杆 环顾     Q E / LB RB 升降     滚轮 / 扳机 变焦     F3 / B 返航",16,Color.white,w,TextAnchor.MiddleCenter);
            return true;
        }
        if(!InLocal){
            if(!openingVisible&&menu==0&&photoAngle<0&&!walking&&!tripTesting&&!enduranceActive){
                RectFill(w*.5f-148,10,296,33,Ink);
                TextAt(w*.5f-148,13,"F2 / START   本地同游     F3   航拍",14,Pale,296,TextAnchor.MiddleCenter);
            }
            return false;
        }
        if(Event.current.type!=EventType.Repaint)return true;
        RectFill(0,0,w,720,Color.black);
        foreach(var p in players){
            var r=p.rect;float width=r.width*w-2,height=r.height*720-2;
            GUI.BeginGroup(new Rect(r.x*w+1,r.y*720+1,width,height));
            if(p.feed)GUI.DrawTexture(new Rect(0,0,width,height),p.feed,ScaleMode.StretchToFill,false);
            SeatHud(p,width,height);
            GUI.EndGroup();
        }
        return true;
    }
    void SeatHud(LocalPlayer p,float w,float h){
        var color=ColorOf(TeamColors[p.Id]);
        string state=p.driving?$"{Mathf.Abs(p.car.speed)*3.6f:0} km/h":p.ride>=0?Rides[p.ride]:p.seat.kid?"小孩":"大人";
        RectFill(9,9,155,34,Ink);RectFill(9,9,4,34,color);
        TextAt(21,11,$"P{p.Id+1}    {state}",16,color,139);
        bool kb=p.seat.keyboard;
        string hint=kb?"Esc 菜单   M 地图   E 互动   F 飞盘   T 遛狗":"START 菜单   X 互动   RB 飞盘   Y 遛狗";
        if(p.driving)hint=kb?"Esc 菜单    WASD 驾驶    空格 制动    E 下车":"START 菜单    RT / LT 油门与倒车    A 制动    X 下车";
        if(p.ride>=0)hint=kb?"E 离开设施":"X 离开设施";
        if(!p.seat.Online){
            RectFill(0,0,w,h,Ink);TextAt(0,h*.5f-17,"手柄已断开   ·   重新连接或按 START 接替",18,Gold,w,TextAnchor.MiddleCenter);return;
        }
        if(p.driving&&!p.menu&&!p.chart&&!p.Racing&&!pendingInvite){
            RectFill(w-142,9,132,34,Ink);
            TextAt(w-136,12,(adaptive?"自动 · ":"")+Levels[quality],14,Pale,118,TextAnchor.MiddleCenter);
        }
        if(p.chart){TeamMap(p,w,h);hint=kb?"左右选择队友   回车集合   Esc 返回":"方向键选择队友    A 集合    B 返回";}
        else if(p.menu){
            float x=(w-308)*.5f;
            int n=p.Id==0?Choices.Length:8;
            float y=(h-32-26*n)*.5f;
            RectFill(x-10,y-8,328,26*n+16,Ink);
            for(int i=0;i<n;i++){
                bool active=p.option==i;
                string row=Choices[i];
                if(i==4)row+="       < "+p.laps+" 圈 >";
                if(i==8)row+="     "+SkyName;
                if(i==9)row+="     "+(adaptive?"自动 · ":"")+Levels[quality];
                if(i==10&&exitUntil>Time.unscaledTime&&exitAsked==p.Id)row="再次确认结束全部玩家的同游";
                if(active)RectFill(x,y+i*26,308,25,color);
                TextAt(x+12,y+i*26-1,row,15,active?Ink:Color.white,290);
            }
            hint=kb?"方向键选择   回车确定   Esc 返回":"方向键选择    A 确定    B 返回";
        }else if(pendingInvite&&(!p.declined||group.Contains(p))){
            var joined=group.Contains(p);string key=kb?"T":"Y";
            hint=joined?(p==inviter?key+" 开始   ":"等待领队   ")+(kb?"Esc 退出":"B 退出"):key+" 参加    "+(kb?"Esc":"B")+" 拒绝";
            RectFill(0,51,w,35,Ink);
            TextAt(0,54,$"P{inviter.Id+1} 邀请   /   {Outings[eventKind]}    {group.Count} 人    {inviteTime:0}s",16,Gold,w,TextAnchor.MiddleCenter);
        }else if(Competing(p)){
            hint=(p.Racing?(kb?"R":"方向键下")+" 返回检查点      ":"")+(kb?"Esc":"B")+" 退出活动";
            string progress=eventKind==4?$"已找到 {found.Count} / {marks.Count}":p.place>0?$"第 {p.place} 名    {p.finish:F2} s":
                $"第 {Rank(p)} 名    {p.check} / {courseLength*lapGoal}    {eventTime:F1}s";
            if(eventTime<0)progress="准备    "+Mathf.CeilToInt(-eventTime);
            if(eventKind==1&&p.place==0&&eventTime>=0)
                progress=$"第 {Rank(p)} 名   圈 {p.check/courseLength+1}/{lapGoal}   门 {p.check%courseLength}/{courseLength}";
            if(resultsTime>0&&eventKind!=4){
                float y=h*.5f-22*group.Count;
                RectFill(w*.5f-144,y,288,36+30*group.Count,Ink);
                TextAt(w*.5f-127,y+2,"完赛成绩",16,Gold,240);
                int row=0;
                for(int rank=1;rank<=finished;rank++)foreach(var other in group)if(other.place==rank)
                    TextAt(w*.5f-127,y+32+30*row++,$"{rank}      P{other.Id+1}           {other.finish:F2} 秒",16,ColorOf(TeamColors[other.Id]),248);
            }
            if(eventKind==4&&resultsTime>0)progress="合作成功";
            RectFill(w-278,9,270,34,Ink);
            TextAt(w-273,12,Outings[eventKind]+"   "+progress,14,Gold,262,TextAnchor.MiddleCenter);
            if(eventKind!=4&&p.place==0&&eventTime>=0){
                var delta=marks[p.check%courseLength]-p.At;
                float angle=Mathf.DeltaAngle(p.orbit,Yaw(delta));
                string dir=Mathf.Abs(angle)>115?"后方":angle>20?"向右":angle< -20?"向左":"前方";
                RectFill(w*.5f-74,49,148,30,Ink);TextAt(0,49,dir+"    "+DistanceText(delta.magnitude),16,Gold,w,TextAnchor.MiddleCenter);
            }
        }else if(!p.driving&&p.ride<0){
            string use=GardenHint(p);
            if(use!=""){RectFill(12,h-71,256,31,Ink);TextAt(22,h-68,use,14,Gold,244);}
        }
        RectFill(0,h-32,w,32,Ink);
        TextAt(0,h-30,p.until>Time.unscaledTime?p.notice:hint,14,p.until>Time.unscaledTime?Gold:Color.white,w,TextAnchor.MiddleCenter);
    }
    void TeamMap(LocalPlayer p,float w,float h){
        const int n=768;
        Vector2 PointOnMap(Vector3 pos)=>new Vector2((pos.x+5600)/7950,(pos.z+11550)/24550);
        if(!atlas){
            atlas=new Texture2D(n,n,TextureFormat.RGBA32,false);
            var pixels=new Color32[n*n];
            foreach(var road in streets)Stroke(pixels,n,n,PointOnMap(road.a)*n,PointOnMap(road.b)*n,1,ColorOf("426176"));
            atlas.SetPixels32(pixels);atlas.Apply(false);
        }
        RectFill(0,0,w,h,Ink);
        float width=w*.56f;
        GUI.DrawTexture(new Rect(12,12,width,h-54),atlas);
        foreach(var other in players){
            var pt=PointOnMap(other.At);
            float x=12+pt.x*width,y=12+(1-pt.y)*(h-54);
            Color mark=ColorOf(TeamColors[other.Id]);
            if(!other.Racing){RectFill(x-4,y-4,9,9,mark);TextAt(x+6,y-12,"P"+(other.Id+1),14,mark,40);}
            TextAt(width+29,30+other.Id*44,(p.target==other.Id?">  ":"    ")+"P"+(other.Id+1)+"   "+
                (other.Racing?"赛车中":other==p?"自己":DistanceText((p.At-other.At).magnitude)),15,mark,w-width-30);
        }
    }
}
