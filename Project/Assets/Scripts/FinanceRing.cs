using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    // Mean of the four mapped junctions of Yizhou and Jiaozi. Local east is +X.
    static readonly Vector3 RingCentre=XZ(-3697.803f,10010.665f);
    const int RingCount=256;
    const float RingArc=2*Mathf.PI/RingCount;
    static Vector3 RingRay(float a)=>XZ(Mathf.Cos(a),Mathf.Sin(a));
    static float RingLevel(float a)=>6.18f+.46f*Mathf.Cos(4*a);
    static bool NearRing(Vector3 p)=>Mathf.Abs(p.x-RingCentre.x)<70&&Mathf.Abs(p.z-RingCentre.z)<70;
    // NE, NW, SW, SE. Openings are a whole number of panels, shared with the handrails.
    static int RingGate(Vector3 d)=>d.z>0?(d.x>0?0:1):(d.x>0?3:2);
    static Vector3 RingGateAxis(int k)=>RingRay((2*k+1)*Mathf.PI*.25f);
    static float GateWidth(int k)=>55*Mathf.Sin((k==2?5:2)*RingArc);
    static float GateRun(int k)=>k==1?16:k==2?20:30;
    static float GateGrade(int k,float run){
        float u=Mathf.Clamp01(1-run/GateRun(k));
        if(k==1||k==2)u=Mathf.Ceil(u*32)/32;
        return .04f+5.68f*u;
    }
    static bool SoutheastWalk(Vector3 p)=>Mathf.Abs(p.x-(RingCentre.x+68.8f))<3.4f&&p.z>9994&&p.z<10004;
    static bool RingClearance(Vector3 p){
        if(SoutheastWalk(p))return true;
        if(!NearRing(p))return false;
        var d=Flat(p-RingCentre);int k=RingGate(d);var f=RingGateAxis(k);
        return d.sqrMagnitude>39*39&&d.sqrMagnitude<61*61||
            k!=2&&Flat(p-spirals[k].centre).sqrMagnitude<36||
            Mathf.Abs(Vector3.Dot(d,Right(f)))<GateWidth(k)+3&&Vector3.Dot(d,f)>50;
    }
    // Return true when the bridge owns this step, including a step blocked by its rail.
    // At ground level, leave street, pier and vehicle collisions to the regular solver.
    static bool RingStep(Vector3 from,ref Vector3 target,bool restore=false){
        if(!NearRing(target))return false;
        var d=Flat(target-RingCentre);int k=RingGate(d);var f=RingGateAxis(k);
        float run=Vector3.Dot(f,d)-55,side=Mathf.Abs(Vector3.Dot(Right(f),d));
        bool opening=side<GateWidth(k)-.31f;
        float level;
        if(CoilSurface(k,target,out float spiral,out float offset,out bool exit)&&offset<CoilHalf-.30f)
            level=spiral;
        else if(opening&&run>=-.52f&&run<GateRun(k))
            level=GateGrade(k,run);
        else if(d.sqrMagnitude>=45.44f*45.44f&&d.sqrMagnitude<54.56f*54.56f)
            level=RingLevel(Mathf.Atan2(d.z,d.x));
        else level=0;
        if(level>0&&Mathf.Abs(from.y-level)<(restore?.015f:.225f)){target.y=level;return true;}
        // Reject an out-of-bounds save, even though an attempted move there would
        // keep the current position and count as handled by the rail.
        if(restore)return false;
        if(from.y<=.17f)return false;
        if((exit||opening&&run>=GateRun(k))&&from.y<.26f)return false;
        target=from;return true;
    }
    static bool RingCamera(Vector3 p){
        var d=Flat(p-RingCentre);float radius=d.magnitude;
        int k=RingGate(d);var f=RingGateAxis(k);
        float run=Vector3.Dot(f,d)-55,side=Mathf.Abs(Vector3.Dot(Right(f),d));
        if(CoilSurface(k,p,out float stair,out float edge,out _)&&edge<CoilHalf+.18f&&
           p.y>stair-.5f&&p.y<stair+(edge>CoilHalf-.19f?1.32f:.13f))return true;
        if(run>-.46f&&run<GateRun(k)&&side<GateWidth(k)+.17f)
            return p.y<GateGrade(k,run)+(side>GateWidth(k)-.18f?1.23f:.14f);
        if(radius<44.84f||radius>55.16f)return false;
        float a=Mathf.Atan2(d.z,d.x),h=p.y-RingLevel(a);
        if(h> -1.3f&&h<(radius<45.25f||radius>54.75f?1.35f:.16f))return true;
        return Mathf.Abs(d.z)>7&&radius>49&&h>Hood(a)-.38f&&h<Hood(a)+.6f;
    }
    static float Hood(float a)=>3.84f+.68f*Mathf.Cos(2*a+.66f)+.24f*Mathf.Sin(4*a);
    IEnumerable<int> RingStructure(Batch b){
        foreach(int step in RingCoffee(b))yield return step;
        for(int k=0;k<4;k++){
            var f=RingGateAxis(k);var r=Right(f);float yaw=Yaw(f);
            float half=GateWidth(k),run=GateRun(k);
            var toe=RingCentre+f*49;
            if(k!=2)foreach(int part in BuildSpiral(b,k))yield return part;
            RingApron(b,k);
            foreach(int part in CornerPaths(b,k))yield return part;
            if(k==3)RingGarden(b);
            if(b==null){
                Solid(toe,3.6f,2.5f,yaw);
                Solid(RingCentre+f*(55+(run-1)*.5f),2*half,run-1,yaw);
                walkOnly.Add(new Hull(RingCentre+f*(55+run*.5f),yaw,half,run*.5f));
                RegisterLamp(toe+Vector3.up*3.85f,2);
                continue;
            }
            // Tapered V supports sit well outside all four through lanes.
            b.Box("b7aaa0",toe+Vector3.up*.19f,P(3.6f,.38f,2.5f),yaw);
            for(int sgn=-1;sgn<=1;sgn+=2){
                var bottom=toe+r*(sgn*.62f);
                var upper=toe+r*(sgn*10.6f)+Vector3.up*4.93f;
                Vector3 Pier(int j,bool top){
                    float a=j*Mathf.PI/6;
                    return (top?upper:bottom)+f*(Mathf.Cos(a)*(top?1.76f:1.03f))
                        +(r*.43f-Vector3.up*(sgn*.9f))*Mathf.Sin(a)*(top?.52f:.79f);
                }
                for(int j=0;j<12;j++)TwoFaces(b,"e3d9ca",Pier(j,false),Pier(j+1,false),Pier(j+1,true),Pier(j,true));
                RailTube(b,bottom+Vector3.up*.4f,upper+Vector3.up*.28f,.065f,bridgeAmber);
            }
            RingAccess(b,k);
            yield return 0;
        }
        for(int i=0;i<RingCount;i++){
            float a=i*RingArc,z=(i+1)*RingArc;
            var u=RingRay(a);var v=RingRay(z);
            if(b==null){
                if(i%12==6)RegisterLamp(RingCentre+u*52+Vector3.up*(RingLevel(a)+2.75f),6);
                continue;
            }
            float h=RingLevel(a),g=RingLevel(z);
            Vector3 A(float radius,float up)=>RingCentre+u*radius+Vector3.up*(h+up);
            Vector3 B(float radius,float up)=>RingCentre+v*radius+Vector3.up*(g+up);
            void Skin(string mat,float x,float y,float w,float t){
                b.Face(mat,A(x,y),B(x,y),B(w,t),A(w,t));
            }
            var detail=b.Trim(A(50,0));
            // Continuous folded girder, pale weathering lip over coral enamel.
            Skin("a2a4a3slate",45,0,46,0);b.Ribbon(silkDeck,A(46,0),B(46,0),B(49,0),A(49,0),i,.016f,.734f);
            Skin("a2a4a3slate",49,0,54,0);Skin("c5bca9stone",54,0,55,0);
            Skin("e3d9ca",45,-.2f,45,0);Skin("ed8661",45.45f,-.74f,45,-.2f);
            b.Ribbon(silkBand,A(47,-1.12f),B(47,-1.12f),B(45.45f,-.74f),A(45.45f,-.74f),i,.8f,.98f);
            Skin("e3d9ca",53,-1.12f,47,-1.12f);
            b.Ribbon(silkBand,A(54.55f,-.74f),B(54.55f,-.74f),B(53,-1.12f),A(53,-1.12f),i,.98f,.8f);
            Skin("ed8661",55,-.2f,54.55f,-.74f);Skin("e3d9ca",55,0,55,-.2f);
            Skin(bridgeAmber,55.01f,-.14f,55.01f,-.19f);
            Skin(bridgeAmber,44.99f,-.19f,44.99f,-.14f);
            Skin("b69768metal",48.95f,.012f,49.06f,.012f);
            Skin("b69768metal",53.36f,.012f,53.43f,.012f);
            detail.Face("737372",A(45,.01f),A(45,.01f)+Right(u)*-.017f,A(55,.01f)+Right(u)*-.017f,A(55,.01f));
            int gate=i/64;
            bool gap=Mathf.Abs((i%64)+.5f-32)<(gate==2?5:2);
            if(gate!=2&&Mathf.Abs(i%64+.5f-32-8*CoilSide(gate))<1)gap=true;
            for(int edge=0;edge<2;edge++){
                if(edge==1&&gap)continue;
                float x=edge==0?45.1f:54.9f;
                RailTube(b,A(x,1.21f),B(x,1.21f),.05f,"b69768metal");
                detail.Box("63504cmetal",A(x,.60f),P(.058f,1.2f,.078f),Yaw(u));
                TwoFaces(detail,"6290a1shopglass",A(x,.11f),B(x,.11f),B(x,1.15f),A(x,1.15f));
                detail.Box("e3d9ca",(A(x,.067f)+B(x,.067f))*.5f,P(x*RingArc,.13f,.18f),Yaw(u+v));
            }
            // Open sightlines along the Jiaozi axis. Vary the cant and span of the wind canopy.
            if(Mathf.Abs(Mathf.Sin((a+z)*.5f))>.15f){
                float c=Hood(a),e=Hood(z),l=49.2f+1.13f*Mathf.Cos(2*a),m=49.2f+1.13f*Mathf.Cos(2*z);
                void Roof(string id,float x,float y,float w,float t){
                    b.Face(id,A(x==0?l:x,c+y),B(x==0?m:x,e+y),B(w==0?m:w,e+t),A(w==0?l:w,c+t));
                }
                Roof("ede4d7",0,.13f,55,.42f);Roof("ede4d7",55,.42f,55.1f,.23f);
                Roof("ed8661",55.1f,.23f,54.7f,-.14f);Roof("bf4632Ring",54.7f,-.14f,53.8f,-.28f);
                // Close the exposed sections where the canopy opens to the towers.
                void EndCap(Vector3 at,float width,float y){
                    Vector3 Pt(float r,float offset)=>RingCentre+at*r+Vector3.up*(y+offset);
                    TwoFaces(b,"e3d9ca",Pt(width,.13f),Pt(55,.42f),Pt(53.8f,-.28f),Pt(width,-.035f));
                    TwoFaces(b,"ed8661",Pt(55,.42f),Pt(55.1f,.23f),Pt(54.7f,-.14f),Pt(53.8f,-.28f));
                }
                if(Mathf.Abs(Mathf.Sin(a-RingArc*.5f))<=.15f)EndCap(u,l,h+c);
                if(Mathf.Abs(Mathf.Sin(z+RingArc*.5f))<=.15f)EndCap(v,m,g+e);
                Roof("e3d9ca",53.8f,-.28f,0,-.035f);Roof("ede4d7",0,-.035f,0,.13f);
                Roof(bridgeAmber,53.75f,-.29f,53.61f,-.283f);
                Roof(bridgeAmber,50.75f,-.165f,50.66f,-.16f);
                if(i%4==0&&!gap){
                    RailTube(b,A(54.8f,0),A(53.92f,c),.105f,"e3d9ca");
                    RailTube(b,A(54.55f,c*.4f),A(50.65f,c),.085f,"e3d9ca");
                }
                detail.Face("b69768metal",A(l,c-.05f),A(53.8f,c-.30f),A(53.8f,c-.30f)-Right(u)*.05f,A(l,c-.05f)-Right(u)*.05f);
            }
            if(i%8==7)yield return 0;
        }
    }
    void RingGarden(Batch b){
        // An offset double row leaves a clear 4.5 m walk and a turning apron.
        for(int j=0;j<10;j++){
            int side=j%2==0?-1:1;
            var p=RingCentre+XZ(68.8f+side*(4.7f+.58f*Mathf.Sin(j)),-16.8f-4*j);
            Tree(b,p,.82f+.15f*Mathf.Sin(j*3.8f));
            var bed=RingCentre+XZ(68.8f+side*3.08f,-16.8f-4*j);
            var post=bed+Vector3.forward*2.74f;
            if(b==null){
                Solid(post,.19f,.19f);
                if(side<0)RegisterLamp(post+Vector3.up*2.34f,6);
                continue;
            }
            var detail=b.Trim(p);
            Hedge(b,detail,bed,Vector3.forward,5.12f,.58f,.53f);
            FlowerDrift(detail,bed+Vector3.up*.45f,Vector3.forward,4.87f,j%3==0);
            float h=side<0?2.87f:.77f;
            b.Box("414a50",post+Vector3.up*(h*.5f),P(.14f,h,.14f));
            b.Box(bridgeWhite,post+Vector3.up*h,P(.145f,.24f,.145f));
            b.Box("b69768metal",post+Vector3.up*(h+.15f),P(.164f,.08f,.164f));
        }
    }
    // Fan out the arrival plazas into the four parks. The walk remains flush with the turf.
    void RingApron(Batch b,int k){
        var f=RingGateAxis(k);var right=Right(f);float yaw=Yaw(f);
        float half=GateWidth(k),len=GateRun(k),end=55+len;
        Vector3 V(float x,float y,float z)=>RingCentre+right*x+Vector3.up*y+f*z;
        if(b!=null){
            b.Box("a2a4a3slate",V(0,.012f,57+len*.5f),P(half*2+10,.05f,len+16),yaw);
            b.Box("c5bca9stone",V(0,.014f,end+4.8f),P(half*2+6,.052f,9.55f),yaw);
            for(int j=0;j<6;j++)b.Box("707579",V(0,.043f,end+.55f+j*1.6f),P(half*2+6,.006f,.051f),yaw);
            if(k==3){
                // Path to the south sidewalk. Stop at its back edge.
                b.Box("a2a4a3slate",RingCentre+P(68.8f,.012f,-36.6f),P(4.5f,.05f,54.2f));
                b.Box("a2a4a3slate",RingCentre+P(65.2f,.012f,-62.3f),P(8,.05f,4.65f));
                b.Box("b69768metal",RingCentre+P(67.4f,.04f,-36.6f),P(.093f,.008f,54.2f));
            }
        }
        for(int sgn=-1;sgn<=1;sgn+=2){
            // Leave an exit in the southeastern plaza toward the reading room.
            if(k==3&&sgn==-1)continue;
            for(int j=0;j<3;j++){
                var bed=V(sgn*(half+2.5f),.03f,54+(j+.5f)*len/3);
                float span=len/3-.85f;
                if(b==null){
                    lowFurniture.Add(new Hull(bed,yaw,1,span*.5f));
                    walkOnly.Add(new Hull(bed,yaw,1,span*.5f));
                    continue;
                }
                var trim=b.Trim(bed);
                b.Box("707579",bed+Vector3.up*.20f,P(2,.4f,span),yaw);
                b.Box("dfded4",bed+Vector3.up*.4f,P(2.07f,.11f,span+.09f),yaw);
                b.Box(bridgeAmber,bed+Vector3.up*.29f,P(2.015f,.062f,span+.015f),yaw);
                Hedge(b,trim,bed+Vector3.up*.44f,f,span-.1f,.88f,.61f);
                FlowerDrift(trim,bed+Vector3.up*.86f,f,span-.37f,k%2==1);
            }
        }
    }
    static void RingAccess(Batch b,int k){
        var f=RingGateAxis(k);var r=Right(f);float half=GateWidth(k),run=GateRun(k);
        float yaw=Yaw(f);bool steps=k==1||k==2;
        Vector3 V(float x,float y,float z)=>RingCentre+f*(55+z)+Vector3.up*y+r*x;
        // Rectangular landing joins the curved cut-out without leaving a chord gap.
        b.Box("e3d9ca",V(0,5.53f,-.28f),P(2*half,.38f,.56f),yaw);
        for(int i=0;i<32;i++){
            float a=i*run/32,z=(i+1)*run/32;
            float h=GateGrade(k,a),g=GateGrade(k,z),rear=steps?h:g;
            TwoFaces(b,"a2a4a3slate",V(-half,h,a),V(half,h,a),V(half,rear,z),V(-half,rear,z));
            if(steps){
                b.Face("e3d9ca",V(-half,g,z),V(half,g,z),V(half,h,z),V(-half,h,z));
                b.Box(i%4==0?bridgeAmber:"b69768metal",V(0,h+.005f,z-.04f),P(half*2,.012f,.06f),yaw);
            }
            for(int edge=-1;edge<=1;edge+=2){
                float x=half*edge;
                TwoFaces(b,"bf4632",V(x,h,a),V(x,rear,z),V(x,0,z),V(x,0,a));
                if(i%2==0)b.Box("63504cmetal",V(x,h+.51f,a),P(.065f,1.04f,.065f),yaw);
                RailTube(b,V(x,h+1.05f,a),V(x,g+1.05f,z),.042f,"b69768metal");
                TwoFaces(b,"6290a1shopglass",V(x,h,a),V(x,g,z),V(x,g+.99f,z),V(x,h+.99f,a));
                float outX=x+edge*.014f;
                TwoFaces(b,bridgeAmber,V(outX,h-.11f,a),V(outX,g-.11f,z),V(outX,g-.16f,z),V(outX,h-.16f,a));
                for(int j=0;j<3;j++){
                    float start=a+(z-a)*j/3,finish=start+.054f;
                    float top=steps?h:Mathf.Lerp(h,g,(j+.5f)/3);
                    if(top>.19f)TwoFaces(b,"ed8661",V(outX,.04f,start),V(outX,.04f,finish),
                        V(outX,top-.19f,finish),V(outX,top-.19f,start));
                }
            }
        }
    }
}
