using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    // Radial paths and flower islands follow the elevated walk. These are
    // inferred public spaces. Keep the swept approach to each stair open.
    IEnumerable<int> CornerPaths(Batch b,int k){
        float center=(2*k+1)*Mathf.PI*.25f;
        var up=Vector3.up;
        const int count=17;
        float step=Mathf.PI/120;
        Vector3 At(float i,float distance,float h=0)=>RingCentre+RingRay(center+i*step)*distance+up*h;
        if(b!=null){
            var paving=b.Section(At(0,61));
            var trim=b.Trim(At(0,61));
            for(int i=-count;i<count;i++){
                float edge=Mathf.Abs(i+.5f);
                // Curve from the landing to the edge of each planted strip,
                // stopping well short of the divided arterial roads.
                float limit=Mathf.Max(0,(edge-12)*4.6f);
                void Arc(string mat,float r,float s,float h){
                    paving.Face(mat,At(i,r,h),At(i+1,r,h),At(i+1,s,h),At(i,s,h));
                }
                Arc("a2a4a3slate",48+limit*.56f,61,.022f);
                Arc("8a8982",61,61.16f,.022f);
                Arc("c5bca9stone",61.16f,65.3f,.022f);
                Arc("8a8982",65.3f,65.46f,.022f);
                Arc("a2a4a3slate",65.46f,71,.022f);
                if(edge<12)Arc("a2a4a3slate",71,79,.022f);
                if(i%2==0)
                    trim.Face("858581",At(i,49+limit*.56f,.026f),At(i+.024f,49+limit*.56f,.026f),
                        At(i+.024f,71,.026f),At(i,71,.026f));
            }
        }
        for(int sign=-1;sign<=1;sign+=2){
            for(int j=0;j<3;j++){
                if(k!=2&&sign==CoilSide(k)&&j<2)continue;
                int i=sign*(9+j*4);
                var f=RingRay(center+i*step);
                var tangent=Right(f);
                float yaw=Yaw(tangent);
                var middle=At(i,57.6f);
                if(roadSurface.Hits(new Hull(middle,yaw,2.48f,3.2f)))continue;
                // NW mall link and SE ramp are outside these inner crescents.
                Tree(b,middle+up*.36f,.89f+.19f*Mathf.Sin(i+k));
                var post=At(i+.5f,59.78f);
                if(b==null){
                    var bed=new Hull(middle,yaw,1.51f,3.03f);
                    walkOnly.Add(bed);lowFurniture.Add(bed);
                    if(j==1){Solid(post,.16f,.16f);RegisterLamp(post+up*1.22f,6);}
                    continue;
                }
                var detail=b.Trim(middle);
                for(int n=i-2;n<i+2;n++){
                    void Stripe(string c,float r,float h,float r2,float h2){
                        b.Face(c,At(n,r,h),At(n+1,r,h),At(n+1,r2,h2),At(n,r2,h2));
                    }
                    Stripe("7c7262",56.1f,0,56.1f,.33f);
                    Stripe("675e55",59.1f,.33f,59.1f,0);
                    Stripe(seaAmber,59.105f,.35f,59.105f,.28f);
                    Stripe("d9cdb9",56.06f,.33f,56.06f,.46f);
                    Stripe("d9cdb9",56.06f,.46f,59.14f,.46f);
                    Stripe("d9cdb9",59.14f,.46f,59.14f,.33f);
                    Stripe("534940",56.38f,.472f,58.82f,.472f);
                }
                for(int end=i-2;end<=i+2;end+=4)
                    TwoFaces(b,"a89b84",At(end,56.1f),At(end,56.1f,.46f),At(end,59.1f,.46f),At(end,59.1f));
                Hedge(b,detail,middle+up*.45f,tangent,5.96f,1.16f,.69f);
                FlowerDrift(detail,middle+f*.88f+up*.94f,tangent,5.68f,j==1);
                if(j==1){
                    b.Box("4e5251",post+up*.435f,P(.15f,.87f,.15f),yaw);
                    b.Box(seaPearl,post+up*.94f,P(.15f,.14f,.15f),yaw);
                    b.Box("4e5251",post+up*1.04f,P(.21f,.075f,.21f),yaw);
                }
                yield return 0;
            }
        }
    }
}
