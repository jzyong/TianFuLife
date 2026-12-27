using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    // Ground footprints. Use four separating axes, including both bodies' side axes.
    readonly struct Hull {
        public readonly Vector3 p,f,r;
        public readonly float w,l,dx,dz;
        public Hull(Vector3 center,float yaw,float halfWidth,float halfLength){
            p=center;f=Q(yaw)*Vector3.forward;r=XZ(f.z,-f.x);w=halfWidth;l=halfLength;
            dx=Mathf.Abs(r.x)*w+Mathf.Abs(f.x)*l;
            dz=Mathf.Abs(r.z)*w+Mathf.Abs(f.z)*l;
        }
        public bool Hits(in Hull b){
            Vector3 v=b.p-p;
            if(Mathf.Abs(v.x)>=dx+b.dx||Mathf.Abs(v.z)>=dz+b.dz)return false;
            float c=Mathf.Abs(Vector3.Dot(f,b.f)),d=Mathf.Abs(Vector3.Dot(f,b.r));
            return Mathf.Abs(Vector3.Dot(v,r))<w+c*b.w+d*b.l&&Mathf.Abs(Vector3.Dot(v,f))<l+d*b.w+c*b.l
                &&Mathf.Abs(Vector3.Dot(v,b.r))<b.w+c*w+d*l&&Mathf.Abs(Vector3.Dot(v,b.f))<b.l+d*w+c*l;
        }
    }
    sealed class Grid {
        readonly Dictionary<Vector2Int,List<Hull>> cells=new Dictionary<Vector2Int,List<Hull>>();
        static int Key(float v)=>Mathf.FloorToInt(v/24);
        public void Add(Hull h){
            for(int x=Key(h.p.x-h.dx);x<=Key(h.p.x+h.dx);x++)
            for(int z=Key(h.p.z-h.dz);z<=Key(h.p.z+h.dz);z++){
                var k=new Vector2Int(x,z);
                if(!cells.TryGetValue(k,out var cell))cells[k]=cell=new List<Hull>();
                cell.Add(h);
            }
        }
        public bool Hits(in Hull h)=>First(h,out _);
        public bool First(in Hull h,out Hull obstacle,Street continuation=null){
            obstacle=default;
            for(int x=Key(h.p.x-h.dx);x<=Key(h.p.x+h.dx);x++)
            for(int z=Key(h.p.z-h.dz);z<=Key(h.p.z+h.dz);z++){
                if(cells.TryGetValue(new Vector2Int(x,z),out var cell))
                    foreach(var b in cell)if(h.Hits(b)){
                        if(continuation!=null){
                            var same=continuation.Surface;
                            if(b.p.Equals(same.p)&&b.f.Equals(same.f)&&b.w==same.w&&b.l==same.l)continue;
                        }
                        obstacle=b;return true;
                    }
            }
            return false;
        }
    }
    readonly Grid solids=new Grid(),roadSurface=new Grid();
    void Solid(Vector3 p,float w,float d,float yaw=0)=>solids.Add(new Hull(p,yaw,w*.5f,d*.5f));
    Hull CarAt(Vector3 p,float yaw)=>s.car==0?new Hull(p,yaw,1.015f,2.34f):new Hull(p,yaw,1.2f,3.06f);
    static Hull Sedan(Vector3 p,float yaw)=>new Hull(p,yaw,.96f,2.24f);
    bool StreetHit(in Hull h,Agent self=null,bool onFoot=false){
        if(h.p.z>6500&&((!onFoot&&rampStops.Hits(h))||(InRiver(h.p)&&!roadSurface.Hits(Foot(h.p)))))return true;
        if(banks.Hits(h)&&!(onFoot&&(decks.Hits(h)||InLibrary(h.p))))return true;
        if(!onFoot&&walkOnly.Hits(h))return true;
        if(solids.Hits(h)||s.parking&&h.Hits(s.occupied))return true;
        if(self!=null&&InLocal&&OccupiedLocal(h))return true;
        if(self!=null&&!InLocal){
            if(!garage&&!train&&h.Hits(CarAt(s.p,s.yaw)))return true;
            if(walking&&!footBelow&&foot.y<1.94f&&h.Hits(Foot(foot)))return true;
            if(walking&&!partnerBelow&&partner.y<1.94f&&h.Hits(Foot(partner)))return true;
        }
        foreach(var a in job.agents){
            if(a==self||a.cachedPosition.y<0)continue;
            var v=a.cachedPosition-h.p;
            if(v.sqrMagnitude<144&&h.Hits(a.hull))return true;
        }
        return false;
    }
    // Outward minimum-penetration axis at first overlap, from the same SAT
    // rectangles that guard the streamed environment and the moving fleet.
    static Vector3 ContactAxis(Hull h,Hull b){
        float depth=float.PositiveInfinity;
        Vector3 axis=default,d=h.p-b.p;
        void Test(Vector3 n){
            float half=Mathf.Abs(Vector3.Dot(h.f,n))*h.l+Mathf.Abs(Vector3.Dot(h.r,n))*h.w+
                       Mathf.Abs(Vector3.Dot(b.f,n))*b.l+Mathf.Abs(Vector3.Dot(b.r,n))*b.w;
            float gap=Vector3.Dot(d,n);
            float overlap=half-Mathf.Abs(gap);
            if(overlap<depth){depth=overlap;axis=n*Mathf.Sign(gap);}
        }
        Test(b.r);Test(b.f);Test(h.r);Test(h.f);
        return axis;
    }
    bool Overlap(Vector3 p,float yaw,bool below,out Vector3 normal,out Agent other){
        var h=CarAt(p,yaw);normal=default;other=null;
        if(!below&&StreetHit(h)){
            if(solids.First(h,out var box)||walkOnly.First(h,out box)||banks.First(h,out box)||rampStops.First(h,out box))
                normal=ContactAxis(h,box);
            else if(s.parking&&h.Hits(s.occupied))normal=ContactAxis(h,s.occupied);
            else foreach(var a in job.agents){
                if(a.cachedPosition.y<0||!h.Hits(a.hull))continue;
                other=a;normal=ContactAxis(h,a.hull);break;
            }
            return true;
        }
        if(!park&&p.x>-86&&p.x<48&&Mathf.Abs(p.z)<26){
            var hole=new Hull(XZ(-42,0),0,20,5);
            if(!below&&h.Hits(hole)&&!(p.x< -60&&Mathf.Abs(p.z)<4)){
                normal=ContactAxis(h,hole);return true;
            }
            var extents=P(h.w,.74f,h.l);
            if(Physics.CheckBox(p+Vector3.up*.81f,extents,Q(yaw))){
                var offset=Flat(p-s.p);
                if(offset.sqrMagnitude>1e-8f&&Physics.BoxCast(s.p+Vector3.up*.81f,extents,offset.normalized,
                    out var hit,Q(s.yaw),offset.magnitude+.02f))
                    normal=Flat(hit.normal).normalized;
                return true;
            }
        }
        return false;
    }
    // 14 cm swept corner bound, refined on impact. Only hits incur the extra queries.
    bool Blocked(Vector3 end,float yaw,float startYaw,bool below,out float safe,out Vector3 normal,out Agent other){
        safe=0;normal=default;other=null;
        float turn=Mathf.DeltaAngle(startYaw,yaw);
        int steps=Mathf.Max(1,Mathf.CeilToInt((Vector3.Distance(end,s.p)+Mathf.Abs(turn)*.059f)/.14f));
        for(int k=1;k<=steps;k++){
            float t=k/(float)steps;
            if(!Overlap(Vector3.Lerp(s.p,end,t),startYaw+t*turn,below,out normal,out other)){safe=t;continue;}
            for(int j=0;j<7;j++){
                float m=(safe+t)*.5f;
                if(Overlap(Vector3.Lerp(s.p,end,m),startYaw+m*turn,below,out var n,out var car)){
                    t=m;normal=n;other=car;
                }else safe=m;
            }
            if(normal.sqrMagnitude<.5f)normal=Flat(s.p-end).normalized;
            return true;
        }
        return false;
    }
    // Planar inelastic impulse. Preserve tangential travel and apply Coulomb
    // friction only up to the available normal impulse. All tuning is approximate.
    void ResolveImpact(Vector3 n,Agent other,float remainder){
        var forward=Q(s.yaw)*Vector3.forward;var right=Right(forward);
        var c=s.chassis;
        var velocity=forward*s.speed+right*c.sideSpeed;
        var moving=other!=null;
        var obstacle=moving?other.cachedForward*other.actual+other.kick:Vector3.zero;
        var relative=velocity-obstacle;
        float closing=Mathf.Max(0,-Vector3.Dot(relative,n));
        float bounce=closing<1.65f?0:moving?.14f:.094f;
        float ratio=moving?(s.car==0?1795f:3400f)/TrafficMass(other.kind):0;
        float impulse=closing*(1+bounce)/(1+ratio);
        var tangent=Right(n);
        float friction=Mathf.Clamp(Vector3.Dot(relative,tangent)/(1+ratio),-.21f*impulse,.21f*impulse);
        var change=n*impulse-tangent*friction;
        velocity+=change;
        float scrape=Mathf.Abs(Vector3.Dot(relative,tangent));
        if(scrape>1.5f)scrapeUntil=s.clock+.11f;
        if(closing>1.2f&&s.clock>=s.damage.hitAgain)CrashSound(closing<8?0:1,Mathf.Clamp01(.14f+closing*.044f),s.p);
        if(s.car==0)Strike(s.damage,body,s.p,s.yaw,n,impulse,2.3f,.94f,true);
        if(moving){
            other.kick=Vector3.ClampMagnitude(other.kick-change*ratio,24);
            TrafficStrike(other,-n,impulse*ratio);
        }
        float along=Vector3.Dot(velocity,forward);
        float across=Vector3.Dot(velocity,right);
        s.speed=Mathf.Abs(along)<.08f?0:along;
        c.sideSpeed=Mathf.Abs(across)<.05f?0:across;
        // The outer front or rear corner generates a short yaw impulse on a scrape.
        float torque=Vector3.Dot(n,right)*Vector3.Dot(-n,forward);
        if(moving){
            // Offset bumper contacts apply a moment even for parallel headings.
            var lever=Flat(other.cachedPosition-s.p)*.5f;
            torque+=Mathf.Clamp(Vector3.Dot(lever,forward)*Vector3.Dot(n,right)-
                Vector3.Dot(lever,right)*Vector3.Dot(n,forward),-1,1)*.48f;
        }
        c.yawRate=Mathf.Clamp(c.yawRate*.42f+torque*.28f*impulse,-.9f,.9f);
        if(closing>1.5f)c.Shock(Vector3.Dot(change,forward),Vector3.Dot(change,right));
        // Continue along the wall for the unused time, sweeping that leg too.
        // A second wall, kerb or another car must still block the residual slide.
        var slide=velocity-n*Mathf.Min(0,Vector3.Dot(velocity,n));
        var goal=s.p+slide*remainder;
        if(slide.sqrMagnitude>.0025f&&Lower(s.p,goal,garage)==garage){
            goal.y=FloorY(goal,garage);
            if(Blocked(goal,s.yaw,s.yaw,garage,out float interval,out _,out _))goal=Vector3.Lerp(s.p,goal,interval);
            s.p=goal;
        }
    }
    static bool Lower(Vector3 from,Vector3 to,bool wasBelow){
        if(to.x< -62)return false;
        return wasBelow||from.x< -62&&Mathf.Abs(to.z)<4.9f;
    }
    static float FloorY(Vector3 p,bool below)=>below?Mathf.Clamp((-62-p.x)*.1f,-4,0):.04f;
    bool Arriving(Vector3 p){
        if(!s.pilot||garage||(p-s.p).sqrMagnitude>55*55)return false;
        var start=Flat(s.p);
        for(int k=0;k<Mathf.Min(20,s.route.Count);k++){
            var line=s.route[k]-start;
            var d=p-start;
            if((d-line*Mathf.Clamp01(Vector3.Dot(d,line)/Mathf.Max(.0001f,line.sqrMagnitude))).sqrMagnitude<7.84f)return true;
            start=s.route[k];
            if((start-s.p).sqrMagnitude>70*70)break;
        }
        return false;
    }
}
