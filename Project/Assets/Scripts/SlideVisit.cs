using UnityEngine;

public partial class Chengdu {
    bool riding;
    float rideTime,runX,runSpeed,atEnd;
    Vector3 childStart,adultStart;
    float childAngle,adultAngle,waitSide;
    static bool AtStairs(Vector3 p,float back,float width){
        var v=p-playOrigin;
        return v.x< -2.77f&&v.x> -back&&Mathf.Abs(v.z)<width;
    }
    bool CourtHint(){
        if(foot.z<6||foot.z>71||foot.x< -75||foot.x> -7)return false;
        bool onSeat=seated||seatProgress>0;
        int seat=onSeat?seatSite:NearbyBench();
        string hint;
        if(riding)hint="熊猫滑梯    T 换人    C 视角";
        else if(seat>=0)hint=(seat<6?"凉亭木凳":"树下长椅")+(onSeat?"    E 起身    C 视角":"    E 一起坐下");
        else if(AtStairs(foot,4.68f,1.36f))hint="熊猫滑梯    E 一起玩";
        else{
            bool beyond=foot.z>28;
            var to=Flat((beyond?Pad(-3.6f,0,0):teaCourt)-foot);
            var angle=Mathf.DeltaAngle(lookYaw,Yaw(to));
            hint=(beyond?"滑梯入口":"本草荟凉亭")+"    "+(Mathf.Abs(angle)>130?"后方":angle>30?"右侧":angle< -30?"左侧":"前方")+"   "+to.magnitude.ToString("0")+" m";
        }
        RectFill(24,106,297,38,Ink);TextAt(41,110,hint,16,Gold);return true;
    }
    bool StartSlide(){
        if(park||footBelow||seated||seatProgress>0||!AtStairs(foot,4.68f,1.36f))return false;
        if(!AtStairs(partner,6.2f,2.84f)){
            Tell("请和同伴一起走到滑梯台阶前");return true;
        }
        adultStart=walkKid?partner:foot;childStart=walkKid?foot:partner;
        waitSide=adultStart.z>=childStart.z?1:-1;
        adultAngle=walkKid?companionYaw:walkYaw;childAngle=walkKid?walkYaw:companionYaw;
        riding=true;rideTime=0;runX=bedStart;runSpeed=1.06f;atEnd=-1;
        inputStep=footVelocity=Vector3.zero;stride=stairOffset=companionStride=0;
        cameraArm=-1;footZoom=4.56f;lookPitch=eyes?9:12;shoulder=0;
        RideLook();
        return true;
    }
    void RideLook(){
        cameraArm=-1;
        lookYaw=eyes?(walkKid?90:Yaw(partner-foot)):walkKid?177:-90-waitSide*26;
        lookPitch=eyes?(walkKid?10:-4):walkKid?12:10;
    }
    // Time only selects the approach, steps and transitions. The descent
    // integrates gravity and tangential friction along the rendered spline.
    const float climbAt=2.4f,topAt=5.92f,sitAt=6.65f,launchAt=7.32f;
    void RideTick(float dt){
        rideTime+=dt;
        float time=rideTime;
        float Blend(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,time));
        Vector3 WalkTo(int i,Vector3 a,Vector3 b,float t,float yaw,float endYaw,out float heading){
            var p=Vector3.Lerp(a,b,t);
            float dir=(b-a).sqrMagnitude<.0001f?endYaw:Yaw(b-a);
            heading=Mathf.LerpAngle(Mathf.LerpAngle(yaw,dir,Mathf.Clamp01(t*6)),endYaw,Mathf.Clamp01((t-.8f)*5));
            float dist=Flat(b-a).magnitude;
            float weight=Mathf.Clamp01(Mathf.Min(t,1-t)*6)*Mathf.Min(1,dist*2);
            walkers[i].Pose(p,heading,dist*t/(i==0?.59f:.431f),weight,s.clock);
            return p;
        }
        float adultYaw,childYaw=90;
        // Separate across the path first. Holding both X positions avoids
        // swapping lanes when the follower arrived directly behind the leader.
        var wait=Pad(3.97f,matY,2.16f*waitSide);
        var via=P(adultStart.x,matY,wait.z);
        float face=waitSide>0?-125:-55;
        Vector3 adult;
        if(time<2.23f)adult=WalkTo(0,adultStart,via,Blend(0,2.23f),adultAngle,90,out adultYaw);
        else if(time<6.95f)adult=WalkTo(0,via,wait,Mathf.InverseLerp(2.23f,6.95f,time),90,face,out adultYaw);
        else{
            adult=wait;
            adultYaw=Yaw(Pad(atEnd<0?runX:4.05f,0,0)-wait);
            walkers[0].Pose(wait,adultYaw,0,0,s.clock);
        }
        Vector3 child;
        if(time<climbAt){
            var line=P(childStart.x,matY,playOrigin.z);
            if(time<1.28f)child=WalkTo(1,childStart,line,Blend(0,1.28f),childAngle,90,out childYaw);
            else child=WalkTo(1,line,Pad(-2.625f,matY,0),Blend(1.28f,climbAt),90,90,out childYaw);
        }else if(time<topAt){
            child=walkers[1].Climb((time-climbAt)/.44f,s.clock);
        }else if(time<sitAt){
            child=WalkTo(1,Pad(-.465f,deckTop,0),Pad(.14f,deckTop,0),Blend(topAt,sitAt),90,90,out childYaw);
        }else{
            if(time>launchAt&&atEnd<0){
                float grade=BedGrade(runX);
                float norm=Mathf.Sqrt(1+grade*grade);
                runSpeed+=9.81f*(grade-.117f)/norm*dt;
                runX+=runSpeed*dt/norm;
                if(runX>=3.43f){runX=3.43f;atEnd=time;}
            }
            float down=Blend(sitAt,launchAt);
            if(atEnd<0){
                child=Pad(Mathf.Lerp(.14f,runX,down),BedLevel(runX),0);
                walkers[1].Glide(child,down,BedGrade(runX),s.clock);
            }else{
                float rise=Blend(atEnd,atEnd+.67f);
                child=Vector3.Lerp(Pad(runX,BedLevel(runX),0),Pad(4.04f,matY,0),rise);
                if(rise<1)walkers[1].Glide(child,1-rise,0,s.clock);
                else child=WalkTo(1,child,Pad(4.04f,matY,1.16f*waitSide),Blend(atEnd+.67f,atEnd+1.69f),90,waitSide>0?0:180,out childYaw);
            }
        }
        foot=walkKid?child:adult;partner=walkKid?adult:child;
        walkYaw=walkKid?childYaw:adultYaw;companionYaw=walkKid?adultYaw:childYaw;
        if(atEnd>=0&&time>=atEnd+1.69f){
            if(gardenGuide==1)gardenGuide=2;
            riding=false;inputStep=footVelocity=Vector3.zero;
            trail.Clear();trail.Add((foot,false));cameraArm=-1;
        }
    }
    sealed partial class Walker {
        public Vector3 Climb(float step,float clock){
            // Each shoe stays on its own tread until the other one plants.
            // Solve two bone lengths in the sagittal plane for each leg.
            int j=Mathf.FloorToInt(step);
            float t=step-j;
            float Level(float n)=>matY+.16f*Mathf.Clamp(n,0,7);
            var p=Pad(-2.625f+.27f*(step-.46f*Mathf.Sin(step*Mathf.PI*.125f)),Level(step),0);
            var hip=p+Vector3.up*.567f;
            root.SetPositionAndRotation(hip,Q(90));
            void Bend(int i,float a)=>joints[i].localRotation=Quaternion.AngleAxis(a,axes[i])*rest[i];
            for(int k=0;k<2;k++){
                bool swing=(j&1)==k;
                float r=swing?Mathf.SmoothStep(0,1,t):0;
                float start=swing?Mathf.Max(0,j-1):j;
                float x=-2.625f+.27f*Mathf.Lerp(start,j+1,r);
                float y=Mathf.Lerp(Level(start),Level(j+1),r)+.059f+(swing?.135f*Mathf.Sin(t*Mathf.PI):0);
                float dx=x-hip.x,dy=hip.y-y;
                float d=Mathf.Sqrt(dx*dx+dy*dy);
                const float a=.29634f,b=.28678f;
                float Ac(float v)=>Mathf.Acos(Mathf.Clamp(v,-1,1))*Mathf.Rad2Deg;
                float upper=-Mathf.Atan2(dx,dy)*Mathf.Rad2Deg-Ac((a*a+d*d-b*b)/(2*a*d))+1.706f;
                float lower=Ac((d*d-a*a-b*b)/(2*a*b))-3.469f;
                Bend(k*4,upper);Bend(k*4+1,lower);Bend(k+8,-upper-lower);
                Bend(k*4+2,-17+(swing?1:-1)*14*Mathf.Cos(t*Mathf.PI));Bend(k*4+3,-23);
            }
            Bend(10,10);portrait.Animate(clock,false,0);return p;
        }
        public void Glide(Vector3 p,float sit,float slope,float clock){
            float height=.093f+(.87f*size-.093f)*Mathf.Cos(sit*Mathf.PI*.5f);
            root.SetPositionAndRotation(p+Vector3.up*height,Q(90));
            void Bend(int i,float a)=>joints[i].localRotation=Quaternion.AngleAxis(a*sit,axes[i])*rest[i];
            for(int k=0;k<=4;k+=4){
                Bend(k,-94+Mathf.Atan(slope)*Mathf.Rad2Deg);
                Bend(k+1,6);Bend(8+k/4,-8);
                Bend(k+2,-32);Bend(k+3,-23);
            }
            Bend(10,6);portrait.Animate(clock,false,0);
        }
    }
}
