using UnityEngine;

public partial class Chengdu {
    AudioSource impacts,scrapeSource;
    AudioClip[] strikes=new AudioClip[4];
    double nextImpact,nextGlass;
    double lastRub=double.NegativeInfinity;
    // Generate short, non-musical transients once. A seeded generator keeps
    // timbre independent from the simulation's traffic random sequence.
    void CollisionAudio(){
        var rng=new System.Random(785);
        const int rate=44100;
        for(int k=0;k<4;k++){
            int count=(int)(rate*new[]{.28f,.74f,.64f,.20f}[k]);
            var samples=new float[count];float low=0,slow=0,peak=.01f;
            for(int i=0;i<count;i++){
                float t=i/(float)rate;
                float noise=(float)rng.NextDouble()*2-1;
                low+=.2f*(noise-low);slow+=.037f*(noise-slow);
                float value;
                if(k==3){
                    // Keep the contact rasp short, band-limited and tapered at both ends.
                    float envelope=Mathf.Clamp01(t/.014f)*Mathf.Clamp01((.20f-t)/.086f);
                    value=(low-slow)*(.5f+.115f*Mathf.Sin(t*152))*envelope;
                }
                else if(k==2){
                    float burst=Mathf.Repeat(t*17+t*t*41,1);
                    value=(noise-low)*Mathf.Exp(-6*t-8*burst)+.09f*Mathf.Sin(t*20827)*Mathf.Exp(-12*t);
                }else{
                    float time=t*(k==0?2.5f:1);
                    value=(slow*3+.33f*Mathf.Sin(time*(477-146*time)))*Mathf.Exp(-10*time)
                        +low*Mathf.Exp(-18*Mathf.Abs(time-.075f))+.6f*noise*Mathf.Exp(-84*time);
                }
                samples[i]=value*Mathf.Clamp01(i/16f)*Mathf.Clamp01((count-i)/128f);
                peak=Mathf.Max(peak,Mathf.Abs(samples[i]));
            }
            for(int i=0;i<count;i++)samples[i]*=.96f/peak;
            strikes[k]=AudioClip.Create(new[]{"Bump","Crumple","Shatter","Scrape"}[k],count,1,rate,false);
            strikes[k].SetData(samples,0);
        }
        impacts=gameObject.AddComponent<AudioSource>();
        scrapeSource=gameObject.AddComponent<AudioSource>();scrapeSource.clip=strikes[3];
        scrapeSource.volume=0;scrapeSource.loop=false;
    }
    // A collision may happen just before a pause, clock reset or mode switch.
    // A finite clip dies on its own even when simulation time stops.
    void Scrape(float slip,float impulse){
        if(!scrapeSource||menu!=0||walking||s.parked||train||photoAngle>=0||flying||lobby||InLocal)return;
        if(slip<1.65f||impulse<.035f)return;
        // Trigger on entry only. Renew the latch even while the clip is playing.
        // Solver chatter or a long slide along a wall must not restart the sample.
        double now=Time.unscaledTimeAsDouble;
        bool sustained=now-lastRub<.32;
        lastRub=now;
        if(sustained||scrapeSource.isPlaying)return;
        float amount=Mathf.InverseLerp(1.65f,15,slip);
        float load=Mathf.InverseLerp(.035f,1.5f,impulse);
        scrapeSource.pitch=.93f+.24f*amount;
        scrapeSource.volume=(.022f+.082f*amount)*(.34f+.66f*load);
        scrapeSource.Play();
    }
    void StopContacts(){
        if(scrapeSource){scrapeSource.Stop();scrapeSource.volume=0;}
        if(impacts)impacts.Stop();
        nextImpact=nextGlass=0;
        lastRub=double.NegativeInfinity;
    }
    float ImpactGain(float force,Vector3 point){
        if(InsideMetro||StationRiding)return 0;
        var listener=walking?foot:s.p;
        return force*Mathf.Clamp01(1-(point-listener).magnitude/48);
    }
    void CrashSound(int kind,float force,Vector3 point){
        if(!impacts||impacts.mute||menu!=0||lobby||flying||photoAngle>=0)return;
        float volume=ImpactGain(force,point);
        if(volume<=.012f)return;
        // Traffic chains may produce dozens of contacts in a single audio buffer.
        // Glass has a separate cooldown so the initial impact remains audible.
        double now=Time.realtimeSinceStartupAsDouble;
        if(kind==2){
            if(now<nextGlass)return;
            nextGlass=now+.35;
        }else{
            if(now<nextImpact)return;
            nextImpact=now+.135;
        }
        impacts.PlayOneShot(strikes[kind],volume*.64f);
    }
    static float TrafficMass(int kind)=>kind switch {5=>11500,3=>7900,4=>4800,2=>3100,_=>1600};
    void TrafficStrike(Agent a,Vector3 normal,float impulse){
        if((s.p-a.cachedPosition).sqrMagnitude>85*85)return;
        var d=a.damage;
        if(s.clock<d.hitAgain)return;
        d.spinYaw=Mathf.Clamp(Vector3.Dot(Right(a.cachedForward),normal)*impulse*6,-120,120);
        Strike(d,a.t,a.cachedPosition,Yaw(a.cachedForward),normal,impulse,HalfLength(a.kind),HalfWidth(a.kind),false);
    }
    void ChainHit(Agent a,Hull h){
        foreach(var b in job.agents){
            if(a==b||b.cachedPosition.y<0||!h.Hits(b.hull))continue;
            var n=ContactAxis(h,b.hull);
            float approach=-Vector3.Dot(a.kick+a.actual*a.cachedForward-b.kick-b.actual*b.cachedForward,n);
            if(approach<1)return;
            float fraction=TrafficMass(a.kind)/(TrafficMass(a.kind)+TrafficMass(b.kind));
            float pushed=approach*1.1f*fraction;
            b.kick=Vector3.ClampMagnitude(b.kick-n*pushed,23);
            TrafficStrike(b,-n,pushed);TrafficStrike(a,n,approach*1.1f-pushed);
            CrashSound(approach>8?1:0,Mathf.Clamp01(approach*.065f),h.p);
            return;
        }
    }
    bool CrashTraffic(Agent a,float dt){
        var d=a.damage;
        if(d.rolling||d.overturned||d.loss>=.95f){
            a.actual=0;
            if(d.rolling){
                var next=a.cachedPosition+a.kick*dt;
                var hull=TrafficHull(a,next,Yaw(a.cachedForward));
                if(!StreetHit(hull,a)){a.cachedPosition=next;a.hull=hull;}
                else {ChainHit(a,hull);a.kick=Vector3.zero;}
                a.kick=Vector3.MoveTowards(a.kick,Vector3.zero,8*dt);
                if(d.Advance(dt))CrashSound(1,.45f,a.cachedPosition);
                a.t.SetPositionAndRotation(a.cachedPosition+Vector3.up*d.Height(.75f,HalfWidth(a.kind)),
                    Q(Yaw(a.cachedForward))*Quaternion.AngleAxis(d.roll,Vector3.forward));
            }else{
                d.rest+=dt;
                if(d.rest>14||(d.rest>5&&(a.cachedPosition-s.p).sqrMagnitude>55*55)){
                    ResetTrafficDamage(a);a.t.position=a.cachedPosition=P(0,-90,0);a.kick=Vector3.zero;
                }
            }
            return true;
        }
        if(Mathf.Abs(d.spinYaw)>1){
            float yaw=Yaw(a.cachedForward)+d.spinYaw*dt;
            var h=TrafficHull(a,a.cachedPosition,yaw);
            if(!StreetHit(h,a)){a.t.rotation=Q(yaw);a.hull=h;a.cachedForward=h.f;}
            d.spinYaw=Mathf.MoveTowards(d.spinYaw,0,dt*95);
        }
        return false;
    }
}
