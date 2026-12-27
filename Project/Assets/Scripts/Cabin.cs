using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public partial class Chengdu {
    // Solve from rest pose in vehicle space. Sides follow the exported FBX arm positions.
    sealed class Grip {
        readonly Transform upper,lower,frame;
        readonly Vector3 shoulder,arm,forearm;
        readonly Quaternion upperRest,lowerRest;
        public readonly int side;
        public Grip(Transform body,Transform a,Transform b,Vector3 origin,bool child){
            frame=body;upper=a;lower=b;
            shoulder=body.InverseTransformPoint(a.position);
            side=shoulder.x>origin.x?1:-1;
            var elbow=body.InverseTransformPoint(b.position);
            arm=elbow-shoulder;
            forearm=origin+(child?P(.111f*side,.143f,.31f)*.735f:P(.152f*side,.387f,.423f))-elbow;
            upperRest=Quaternion.Inverse(body.rotation)*a.rotation;
            lowerRest=Quaternion.Inverse(body.rotation)*b.rotation;
        }
        public float Place(Vector3 goal){
            var dir=(goal-shoulder).normalized;
            float d=Mathf.Clamp((goal-shoulder).magnitude,.04f,arm.magnitude+forearm.magnitude);
            float along=(arm.sqrMagnitude-forearm.sqrMagnitude+d*d)/(2*d);
            var bend=Vector3.ProjectOnPlane(P(side*.44f,-1,-.22f),dir).normalized;
            var joint=dir*along+bend*Mathf.Sqrt(Mathf.Max(0,arm.sqrMagnitude-along*along));
            upper.rotation=frame.rotation*Quaternion.FromToRotation(arm,joint)*upperRest;
            lower.rotation=frame.rotation*Quaternion.FromToRotation(forearm,dir*d-joint)*lowerRest;
            var palm=frame.InverseTransformPoint(lower.position)+Quaternion.Inverse(frame.rotation)*lower.rotation*Quaternion.Inverse(lowerRest)*forearm;
            return Vector3.Distance(palm,goal);
        }
    }
    Grip[] hands,resting;
    Transform driverHead,rpmNeedle,speedNeedle;
    Quaternion headRest;
    Renderer[] tail;
    readonly Light[] lamps=new Light[2];
    MaterialPropertyBlock brakeLight;
    float gripError;
    // Live centre screen uses the same route as the pilot. All distances are vehicle relative.
    Transform[] displayDigits,guide;
    static readonly int[] digits={63,6,91,79,102,109,125,7,127,111};
    int displayed=-1;
    Transform gearMark;
    void ScreenSetup(){
        displayed=-1;
        var panel=Root("Trip",body);panel.localPosition=P(-.015f,1.066f,.666f);
        panel.localRotation=Quaternion.Euler(21,8,0);
        panel.localScale=P(.97f,.89f,1);
        Part(panel,"102433",Vector3.zero,P(.303f,.153f,.004f));
        displayDigits=new Transform[21];
        for(int i=0;i<3;i++){
            for(int j=0;j<7;j++){
                bool horizontal=j==0||j==3||j==6;
                float x=horizontal?0:j<3?.013f:-.013f;
                float y=j==6?0:j==0?.031f:j==3?-.031f:j==1||j==5?.0155f:-.0155f;
                displayDigits[i*7+j]=Part(panel,"e2f8ff!",P(-.087f+(i-1)*.036f+x,y+.005f,-.005f),
                    horizontal?P(.025f,.004f,.001f):P(.004f,.028f,.001f));
            }
        }
        Part(panel,"497484",P(-.087f,-.048f,-.005f),P(.105f,.004f,.001f));
        for(int i=0;i<9;i++)Part(panel,"8299a2",P(-.133f+i*.0115f,-.049f,-.006f),P(.008f,.007f,.001f));
        gearMark=Part(panel,"23bdab!",Vector3.zero,P(.01f,.009f,.001f));
        Part(panel,"587184",P(-.023f,0,-.005f),P(.0015f,.13f,.001f));
        for(int i=0;i<5;i++){
            Part(panel,"335264",P(.001f+i*.032f,0,-.004f),P(.002f,.129f,.001f));
            Part(panel,"335264",P(.065f,i*.026f-.052f,-.004f),P(.149f,.002f,.001f));
        }
        guide=new Transform[10];
        for(int i=0;i<guide.Length;i++)guide[i]=Part(panel,"23bdab!",Vector3.zero,Vector3.one*.001f);
        for(int i=-1;i<=1;i+=2){
            var arrow=Part(panel,"fbb854!",P(.065f+i*.004f,-.028f,-.012f),P(.004f,.018f,.001f));
            arrow.localRotation=Quaternion.Euler(0,0,i*29);
        }
    }
    void TripDisplay(){
        int km=Mathf.RoundToInt(Mathf.Abs(s.speed)*3.6f);
        gearMark.localPosition=P(-.133f+(s.chassis.gear-1)*.0115f,-.049f,-.008f);
        if(km!=displayed){
            displayed=km;
            for(int i=2;i>=0;i--,km/=10){
                int mask=digits[km%10];
                for(int j=0;j<7;j++)displayDigits[7*i+j].gameObject.SetActive((mask&(1<<j))!=0);
            }
        }
        var prev=P(.065f,-.028f,-.008f);bool clipped=false;
        for(int k=0;k<guide.Length;k++){
            var segment=guide[k];
            if(k>=s.route.Count||clipped){segment.gameObject.SetActive(false);continue;}
            var v=Q(-s.yaw)*(s.route[k]-Flat(s.p));
            var end=P(.065f+v.x*.0011f,-.028f+v.z*.0011f,-.008f);
            var to=P(Mathf.Clamp(end.x,-.008f,.139f),Mathf.Clamp(end.y,-.063f,.064f),end.z);
            clipped=to!=end;
            segment.gameObject.SetActive(true);segment.localPosition=(prev+to)*.5f;
            segment.localRotation=Quaternion.Euler(0,0,-Mathf.Atan2(to.x-prev.x,to.y-prev.y)*Mathf.Rad2Deg);
            segment.localScale=P(.004f,(to-prev).magnitude,.001f);
            prev=to;
        }
    }
    void Interior(){
        ScreenSetup();
        adult=new Portrait(lin,.8f);boy=new Portrait(xiao,2.62f);
        bool child=mode!=0;
        var driver=child?xiao:lin;
        var bones=driver.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(r=>r.bones).Where(t=>t).Distinct().ToArray();
        Transform Bone(string id)=>bones.First(t=>t.name==id);
        driverHead=Bone("Head");
        headRest=Quaternion.Inverse(body.rotation)*driverHead.rotation;
        hands=new[]{".R",".L"}.Select(k=>new Grip(body,Bone("Arm"+k),Bone("Forearm"+k),driver.localPosition,child)).ToArray();
        var rider=child?lin:xiao;
        var passengerSkins=rider.GetComponentsInChildren<SkinnedMeshRenderer>();
        var passenger=passengerSkins.SelectMany(t=>t.bones).Where(t=>t).Distinct().ToArray();
        resting=new[]{".R",".L"}.Select(k=>new Grip(body,passenger.First(t=>t.name=="Arm"+k),
            passenger.First(t=>t.name=="Forearm"+k),rider.localPosition,!child)).ToArray();
        foreach(var renderer in passengerSkins){
            var mesh=renderer.sharedMesh;
            for(int i=0;i<mesh.blendShapeCount;i++)
                if(mesh.GetBlendShapeName(i).EndsWith("RestHand"))renderer.SetBlendShapeWeight(i,100);
        }
        void Fill(Vector3 loc,float power){
            var fill=Root("Cabin bounce",body);fill.localPosition=loc;
            var l=fill.gameObject.AddComponent<Light>();l.type=LightType.Point;
            fill.gameObject.AddComponent<HDAdditionalLightData>();l.range=.83f;l.intensity=power;
            l.color=new Color(1,.91f,.81f);
        }
        Fill(lin.localPosition+P(.165f,.773f,.44f),183);
        Fill(lin.localPosition+P(-.27f,.684f,.295f),66);
        Fill(xiao.localPosition+P(-.19f,.60f,.385f),108);
        Transform Needle(float x){
            var t=Root("Needle",body);t.localPosition=P(x,1.069f,.679f-.3f*(x+.252f)*(x+.252f));
            Part(t,"ff263c!",P(0,.019f,0),P(.0026f,.047f,.002f));
            Part(t,"b0b6ba",Vector3.zero,Vector3.one*.01f,0,false,PrimitiveType.Sphere);
            return t;
        }
        rpmNeedle=Needle(-.312f);speedNeedle=Needle(-.505f);
        tail=body.Find("RiverSUV/TailLED").GetComponentsInChildren<Renderer>(true);
        brakeLight=new MaterialPropertyBlock();
    }
    // HDRP spot intensity is candela. Grazing incidence and inverse square
    // falloff make a horizontal beam ineffective on the pavement.
    void FitBeams(Transform mount,Light[] pair,float nose,float height){
        for(int i=0;i<2;i++){
            var lens=Root("Low beam",mount);
            lens.localPosition=P(i==0?-.674f:.674f,height,nose);
            lens.localRotation=Quaternion.Euler(3,i==0?-3:3,0);
            var l=pair[i]=lens.gameObject.AddComponent<Light>();
            l.type=LightType.Spot;
            lens.gameObject.AddComponent<HDAdditionalLightData>();
            l.range=54;l.spotAngle=31;l.innerSpotAngle=17;
            l.color=new Color(1,.958f,.87f);
        }
    }
    void AimBeams(Light[] pair,bool enabled,bool indoors){
        foreach(var l in pair)if(l){
            l.enabled=enabled;
            l.intensity=indoors?18000:s.sky==3?1650000:45000;
        }
    }
    void UpdateInterior(){
        TripDisplay();

        if(!inspecting){adult.Animate(s.clock,mode==0,s.steer);boy.Animate(s.clock,mode!=0,s.steer);}
        float angle=-s.steer*48;
        var rot=Quaternion.AngleAxis(angle,P(0,-.32f,.95f));
        steering.rotation=body.rotation*rot*rest[rest.Length-1];
        gripError=0;
        foreach(var grip in hands){
            var target=mode==0?steering.localPosition+rot*P(grip.side*.171f,.032f,.0108f):
                P(-.39f+grip.side*.123f,1,.424f);
            gripError=Mathf.Max(gripError,grip.Place(target));
        }
        foreach(var arm in resting){
            var lap=mode==0?xiao.localPosition+P(arm.side*.108f,.110f,.272f)*.735f:
                            lin.localPosition+P(arm.side*.106f,.112f,.275f);
            arm.Place(lap);
        }
        driverHead.rotation=body.rotation*Q(13*s.steer)*headRest;
        float speed=Mathf.Abs(s.speed);
        speedNeedle.localRotation=Quaternion.Euler(21,0,138-speed*3.6f*1.38f);
        rpmNeedle.localRotation=Quaternion.Euler(21,8,138-s.chassis.rpm*.0394f);
        brakeLight.SetVector("_EmissiveColor",ColorOf("ff263c").linear*(brake||s.chassis.braking||s.parked?6800:1000));
        foreach(var strip in tail)strip.SetPropertyBlock(brakeLight);
        IndicatorLights();
    }
}
