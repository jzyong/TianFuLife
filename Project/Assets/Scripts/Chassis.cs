using UnityEngine;

public partial class Chengdu {
    // Front-wheel drive with the R20 rolling radius. Gear ratios, differential, tyre stiffness,
    // drag, mass distribution and damping are tuning values, not measured data.
    sealed class Chassis {
        public const float Axles=2.779f,Radius=.36425f;
        public const float TopSpeed=210f/3.6f;
        const float Mass=1720+75,Gravity=9.81f,Final=3.47f,FrontLoad=.586f,Mu=1f,DriveGrip=.91f;
        static readonly float[] Gears={4.69f,3.31f,3.01f,2.45f,1.92f,1.45f,1f,.75f,.62f};
        public int gear=1;
        public float rpm=790,steering,sideSpeed,yawRate,pitch,roll,acceleration,lateral;
        public bool braking;
        float shiftTime,gas,omegaRoll,omegaPitch,pressure,verticalRate,frontRate,bankRate;
        public float heave,roadPitch,roadBank;
        public bool limiting;
        // Profile of the two rubber cushions spanning the exit lanes and the B1 drains.
        public static float Contact(Vector3 p){
            if(Mathf.Abs(p.z)>4.78f)return 0;
            float d=Mathf.Abs(p.x+70.1f);
            if(d<.54f)return .025f*(1+Mathf.Cos(Mathf.PI*d/.54f));
            if(p.x> -61&&p.x< -23)return .0026f*(1+Mathf.Cos(2*Mathf.PI*p.x));
            return 0;
        }
        public void Road(DriveState s,float dt){
            var q=Q(s.yaw);
            // Integrate a symmetric tyre footprint over the raised strip.
            if(Mathf.Abs(s.p.z)>7&&heave==0&&verticalRate==0&&roadPitch==0&&roadBank==0&&frontRate==0&&bankRate==0)return;
            var patch=q*XZ(0,.088f);
            float Height(float x,float z){
                var pivot=s.p+q*XZ(x,z);
                return .25f*(Contact(pivot-patch)+2*Contact(pivot)+Contact(pivot+patch));
            }
            float fl=Height(-.801f,1.389f),fr=Height(.801f,1.389f);
            float rl=Height(-.805f,-1.39f),rr=Height(.805f,-1.39f);
            Spring(ref heave,ref verticalRate,(fl+fr+rl+rr)*.25f,dt);
            Spring(ref roadPitch,ref frontRate,Mathf.Rad2Deg*(rl+rr-fl-fr)*.5f/Axles,dt);
            Spring(ref roadBank,ref bankRate,Mathf.Rad2Deg*(fr+rr-fl-rl)*.5f/1.605f,dt);
        }
        static float Torque(float rev){
            if(rev<1500)return Mathf.Lerp(200,350,(rev-750)/750);
            if(rev<4000)return 350;
            if(rev<5000)return Mathf.Lerp(350,338,(rev-4000)*.001f);
            return Mathf.Min(1690200/rev,Mathf.Lerp(338,212,(rev-5000)/1450));
        }
        static float Resist(float v)=>.0145f*Gravity+.5f*1.21f*.84f*v*v/Mass;
        float Engine(float dt,float speed,float pedal,bool reverse){
            float shaft=speed*9.549297f/Radius*Final;
            shiftTime=Mathf.Max(0,shiftTime-dt);
            if(reverse||speed<.45f){gear=1;shiftTime=0;}
            else if(shiftTime==0){
                float rev=shaft*Gears[gear-1];
                int old=gear;
                if(rev>Mathf.Lerp(1930,5500,pedal)&&gear<9)gear++;
                else if(gear>1&&rev<Mathf.Lerp(1050,2350,pedal)&&shaft*Gears[gear-2]<4900)gear--;
                if(old!=gear)shiftTime=.28f;
            }
            float ratio=reverse?3.82f:Gears[gear-1];
            float target=Mathf.Clamp(Mathf.Max(790+pedal*1150,shaft*ratio),790,6300);
            rpm=Mathf.Lerp(rpm,target,1-Mathf.Exp(-dt*16));
            // Torque cut and recovery during each shift.
            float transfer=1-.61f*Mathf.SmoothStep(0,1,Mathf.Min((.28f-shiftTime)/.052f,shiftTime/.163f));
            return pedal*Torque(rpm)*ratio*Final*.885f*transfer/(Radius*Mass);
        }
        float brakeDemand,frontForce,rearForce;
        public void Manual(DriveState state,float dt,float throttle,float turn,bool brake,float grade,float limit,float grip=1){
            float old=state.speed,v=Mathf.Abs(old);
            float loss=state.damage.loss;
            turn*=1-.46f*loss;
            braking=brake||old*throttle<-.01f;
            float pedal=braking?0:Mathf.Abs(throttle);
            gas=Mathf.MoveTowards(gas,pedal,dt*(pedal<gas?10:4.7f));
            float drive=Engine(dt,v,gas,old<-.01f||old<=.01f&&throttle<0);
            // Front-drive load transfer under acceleration, with a combined tyre force limit.
            float mu=Mu*grip;
            float traction=DriveGrip*mu*Gravity*FrontLoad/(1+DriveGrip*mu*.56f/Axles);
            // Reserve front-axle force when turning under power. Using only last
            // frame's lateral force can lock the front tyres in a straight line.
            float request=Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,22,v))*Mathf.Abs(state.steer);
            float demand=Mathf.Max(Mathf.Clamp01(Mathf.Abs(lateral)/(mu*Gravity)),braking?0:.74f*request);
            traction*=Mathf.Sqrt(1-demand*demand);
            limiting=drive>traction+.05f&&!braking;
            if(braking)brakeDemand=brake?9.62f:7.35f;
            pressure=Mathf.MoveTowards(pressure,braking?1:0,dt*(braking?10:14));
            // Retain hydraulic force during release, including a quick pedal reversal.
            braking=pressure>0;
            drive=Mathf.Min(drive,traction)*(1-loss);
            // The converter progressively decouples at parking speeds. In gear,
            // the closed throttle drag depends on shaft speed and ratio.
            float overrun=(.14f+.49f*Mathf.InverseLerp(860,3400,rpm)+.065f*Gears[gear-1])
                *Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,3.5f,v));
            float resistance=Resist(v)+overrun*(1-gas);
            float tyreDemand=0;
            if(braking){
                // Reserve cornering force when braking. Brake effort builds over 100 ms.
                float requested=pressure*brakeDemand;
                float bound=.986f*mu*Gravity*Mathf.Sqrt(1-.48f*demand*demand);
                float tyre=tyreDemand=Mathf.Min(bound,requested);
                limiting=requested>bound+.01f&&v>1;
                state.speed=Mathf.MoveTowards(old,0,dt*(tyre+Resist(v)+grade*Mathf.Sign(old)));
            }
            else{
                tyreDemand=pedal>0?drive:overrun;
                float force=Mathf.Sign(throttle)*drive-grade;
                if(pedal==0)force=-grade;
                state.speed=Mathf.MoveTowards(old+dt*force,0,resistance*dt);
                if(pedal==0&&v<.12f)state.speed=0;
                if(v<.12f&&state.speed*throttle<0)state.speed=0;
                state.speed=Mathf.Clamp(state.speed,-5,limit);
            }
            float speed=state.speed;
            float unwind=Mathf.Lerp(4.9f,7.1f,Mathf.InverseLerp(2,25,v));
            state.steer=Mathf.MoveTowards(state.steer,turn,dt*(state.steer*(turn-state.steer)<0?unwind:Mathf.Lerp(3.85f,5.65f,Mathf.InverseLerp(10,26,v))));
            float dynamicSpeed=Mathf.Max(0,v-2);
            // Maintain parking lock, with higher road-wheel authority at speed.
            // The axle friction limits below still bound actual lateral force.
            float fast=Mathf.SmoothStep(0,1,Mathf.InverseLerp(11,30,v));
            float lockAngle=.614f/(1+Mathf.Lerp(.0335f,.0115f,fast)*dynamicSpeed*dynamicSpeed);
            steering=state.steer*lockAngle;
            float desired=speed*Mathf.Tan(steering)/Axles;
            float oldYaw=yawRate;
            float longA=(speed-old)/dt;
            float tyreA=longA+grade+(v>.05f?Mathf.Sign(old)*Resist(v):0);
            float capacity=Mathf.Sqrt(Mathf.Max(0,mu*mu*Gravity*Gravity-tyreA*tyreA));
            if(speed<=4.5f){
                frontForce=rearForce=0;
                yawRate=desired;
                sideSpeed=yawRate*Axles*.5f;
            }else{
                // Dynamic single-track model, using short steps for stiffness near parking speed.
                float a=Axles*(1-FrontLoad),b=Axles-a;
                float fz=Mathf.Clamp(FrontLoad-longA*.56f/(Gravity*Axles),.28f,.83f);
                // Resolve each axle separately. Drive torque uses the front tyres.
                // Under braking the bias follows load transfer, with a small
                // stability margin at the rear. Each axle has its own friction circle.
                float bias=braking?Mathf.Clamp(fz+.014f,.61f,.81f):1;
                float Available(float fraction,float used){
                    float cap=fraction*mu*Gravity;
                    return Mathf.Sqrt(Mathf.Max(0,cap*cap-used*used));
                }
                float frontBudget=Available(fz,tyreDemand*bias);
                float rearBudget=Available(1-fz,tyreDemand*(1-bias));
                // Lift-off rotation and brake-induced slip with speed-sensitive steering assist.
                float slip=Mathf.InverseLerp(.05f,.23f,Mathf.Abs(sideSpeed)/speed);
                float corner=Mathf.Abs(state.steer)*Mathf.InverseLerp(8,22,v);
                rearBudget*=1-corner*(braking?.28f:pedal<.1f?.12f:0);
                steering-=Mathf.Clamp(-sideSpeed/speed,-.16f,.16f)*slip*.32f;
                // Lateral force builds over a short rolling distance on each axle.
                float response=1-Mathf.Exp(-speed*dt*.25f/.265f);
                for(int i=0;i<4;i++){
                    float front=steering-Mathf.Atan2(sideSpeed+a*yawRate,speed);
                    float rear=-Mathf.Atan2(sideSpeed-b*yawRate,speed);
                    float SoftLimit(float force,float bound)=>bound*force/Mathf.Sqrt(.000001f+bound*bound+force*force);
                    float af=SoftLimit(front*57,frontBudget);
                    float ar=SoftLimit(rear*63,rearBudget);
                    af=frontForce=Mathf.Clamp(Mathf.Lerp(frontForce,af,response),-frontBudget,frontBudget);
                    ar=rearForce=Mathf.Clamp(Mathf.Lerp(rearForce,ar,response),-rearBudget,rearBudget);
                    float dy=(a*af-b*ar)/1.83f;
                    sideSpeed+=dt*.25f*(af+ar-speed*yawRate);
                    yawRate+=dt*.25f*dy;
                }
                yawRate=Mathf.Lerp(yawRate,Mathf.Clamp(desired,-mu*Gravity/speed,mu*Gravity/speed),
                                   (1-Mathf.Abs(turn)*.7f)*slip*(1-Mathf.Exp(-dt*4)));
                float blend=Mathf.InverseLerp(4.5f,7.5f,speed);
                sideSpeed=Mathf.Lerp(desired*Axles*.5f,sideSpeed,blend);
                yawRate=Mathf.Lerp(desired,yawRate,blend);
            }
            state.yaw+=.5f*(oldYaw+yawRate)*dt*Mathf.Rad2Deg;
            Suspension(dt,longA,Mathf.Clamp(speed*yawRate,-capacity,capacity));
        }
        public void Shock(float forward,float across){
            omegaPitch=Mathf.Clamp(omegaPitch-forward*1.8f,-28,28);
            omegaRoll=Mathf.Clamp(omegaRoll+across*2.5f,-25,25);
            frontForce=rearForce=0;
        }
        public void Pilot(DriveState state,float dt,float before){
            pressure=frontForce=rearForce=0;limiting=false;
            float acc=(state.speed-before)/dt;
            braking=acc*Mathf.Sign(before)<-.6f;
            steering=state.steer*.49f;
            sideSpeed=yawRate=0;
            Engine(dt,Mathf.Abs(state.speed),Mathf.Clamp01(.18f+acc*.15f),state.speed<0);
            Suspension(dt,acc,state.speed*state.speed*Mathf.Tan(steering)/Axles);
        }
        static void Spring(ref float angle,ref float rate,float target,float dt){
            rate+=dt*(175*(target-angle)-19*rate);
            angle+=dt*rate;
        }
        void Suspension(float dt,float ax,float ay){
            acceleration=ax;lateral=ay;
            Spring(ref pitch,ref omegaPitch,Mathf.Clamp(-ax*.18f,-1,1.38f),dt);
            Spring(ref roll,ref omegaRoll,Mathf.Clamp(ay*.31f,-2.35f,2.35f),dt);
        }
        public float Knuckle(float x){
            float t=Mathf.Tan(steering);
            return Mathf.Rad2Deg*Mathf.Atan(t/(1-x*t/Axles));
        }
    }
    Vector3[] wheelCentres;
}
