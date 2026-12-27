using UnityEngine;
public partial class Chengdu {
    static readonly Vector3 Interchange=XZ(102.2f,173);
    // Stop-line centres are on the shifted carriageways in Roads.txt.
    readonly struct Arm {
        public readonly Vector3 line,f;
        public readonly int index;
        public readonly float width;
        public Arm(int i,float x,float z,float yaw,float w){index=i;line=XZ(x,z);f=Q(yaw)*Vector3.forward;width=w;}
    }
    static readonly Arm[] approaches={
        new Arm(9,75.6f,167.89f,90.91f,9.75f),new Arm(12,127.6f,177.37f,-87.29f,9.75f),
        new Arm(15,113.94f,154.21f,-11.58f,11.55f),new Arm(18,90.66f,194.27f,169.47f,11.55f)
    };
    void TransferJunction(Batch b,Transform t){
        CrossingDeck(b,t);
        foreach(var a in approaches){
            var f=a.f;var r=Right(f);
            var mast=a.line+r*(a.width*.5f+1.134f);
            SignalHead(b,t,mast,f,a.index);
            float half=a.width*.5f;
            b.RoadPaint("eeeee5",a.line-r*half,a.line+r*half,.407f,.086f);
            // Both divided roads use the same three lanes as routing and paint.
            const int lanes=3;
            for(int i=0;i<lanes;i++){
                int lane=i==0?-1:i==lanes-1?1:0;
                var p=a.line+r*((i+.5f)*a.width/lanes-half)-f*9;
                b.RoadPaint("eeeee5",p-f*2.35f,p+f*1.82f,.216f,.073f);
                for(int edge=-1;edge<=1;edge+=2)
                    b.RoadPaint("eeeee5",p+f*1.91f,p+f*.54f+r*.62f*edge,.208f,.074f);
                if(lane==0)continue;
                var bend=p-f*.23f+r*(lane*.94f);
                b.RoadPaint("eeeee5",p-f*1.05f,bend,.19f,.074f);
                b.RoadPaint("eeeee5",bend-r*(lane*.52f),bend,.16f,.074f);
                b.RoadPaint("eeeee5",bend-f*.58f,bend,.16f,.074f);
            }
        }
    }
}
