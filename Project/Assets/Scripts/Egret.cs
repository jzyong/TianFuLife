using UnityEngine;

public partial class Chengdu {
    // A wading bird on the river side of the revetment. Local +Z is the bill.
    Transform egret,egretNeck,egretFeet;
    readonly Transform[] wings=new Transform[2];
    float flushedAt;
    bool inFlight,alert;
    const float CircleTime=10.8f;
    static Vector3 Roost=>ReedPoint(0,-1.56f);
    static Vector3 BirdFlight(float u){
        float theta=u*2*Mathf.PI;
        return Roost+reedAxis*(12*Mathf.Sin(theta))-reedLand*(8*(1-Mathf.Cos(theta)))+
            Vector3.up*(3.25f*Mathf.Sin(theta*.5f));
    }
    void MakeEgret(){
        const string ivory="f8f8f1",silver="d4dcdf",dark="252d33",gold="eeb84c";
        egret=Root("江滩 / 白鹭",city);
        // Elliptic cross sections along a spine, with variable radius and taper.
        void Shell(Batch part,string color,params Vector4[] rings){
            Vector3 Ring(Vector4 s,int j){
                float v=j*Mathf.PI/8;
                return P(s.z*Mathf.Cos(v),s.x+s.w*Mathf.Sin(v),s.y);
            }
            for(int i=1;i<rings.Length;i++)for(int j=0;j<16;j++){
                var a=rings[i-1];var z=rings[i];
                part.Face(color,Ring(a,j),Ring(a,j+1),Ring(z,j+1),Ring(z,j));
            }
        }
        var body=new Batch();
        Shell(body,ivory,new(.322f,-.293f,.011f,.002f),new(.321f,-.19f,.053f,.03f),
            new(.318f,-.095f,.078f,.064f),new(.311f,.008f,.085f,.086f),
            new(.316f,.08f,.076f,.08f),new(.336f,.142f,.049f,.054f),new(.353f,.169f,.008f,.006f));
        body.SmoothShell();
        body.Bake(this,"羽衣",egret);
        var neck=new Batch();
        Vector3 Neck(float u)=>P(0,u*.276f,.039f*Mathf.Sin(u*Mathf.PI*2+.65f)+u*.071f);
        // Shared rings perpendicular to the spline keep the throat closed
        // as the radius narrows. Cross(+X, tangent) completes the frame.
        Vector3 Throat(int row,int col){
            float t=row/24f,angle=col*Mathf.PI/8;
            var normal=Vector3.Cross(Vector3.right,Neck(t+.001f)-Neck(t-.001f)).normalized;
            float radius=.022f+.022f*(1-t)*(1-t);
            return Neck(t)+radius*(Vector3.right*Mathf.Cos(angle)+normal*Mathf.Sin(angle));
        }
        for(int i=0;i<24;i++)for(int j=0;j<16;j++)
            neck.Face(ivory,Throat(i,j),Throat(i+1,j),Throat(i+1,j+1),Throat(i,j+1));
        var v=Neck(1);
        Shell(neck,ivory,new(.262f,v.z-.069f,.009f,.011f),new(.275f,v.z-.035f,.036f,.043f),
            new(.28f,v.z,.039f,.044f),new(.277f,v.z+.042f,.029f,.024f),new(.272f,v.z+.062f,.014f,.013f));
        Shell(neck,dark,new(.27f,v.z+.036f,.017f,.013f),new(.268f,v.z+.077f,.01f,.008f),new(.257f,v.z+.19f,.001f,.001f));
        var feet=new Batch();
        for(int k=-1;k<=1;k+=2){
            var eye=v+P(k*.037f,.007f,.018f);
            RailTube(neck,eye,eye+P(k*.005f,0,0),.008f,gold);
            neck.Box(dark,eye+P(k*.005f,0,0),P(.006f,.009f,.009f));
            var hip=P(k*.031f,0,0);var knee=hip+P(0,-.124f,-.036f+k*.015f);var ankle=hip+P(0,-.258f,.004f+k*.033f);
            RailTube(feet,hip,knee,.009f,dark);RailTube(feet,knee,ankle,.006f,dark);
            for(int j=-1;j<=1;j++)RailTube(feet,ankle,ankle+P(j*.024f,-.014f,.054f),.004f,gold);
            var fan=new Batch();
            for(int i=0;i<18;i++){
                float t=i/17f;
                float l=.16f+.46f*t;
                float z=.053f-.18f*t*t;
                var a=P(k*.009f,-.02f,-.104f+t*.114f);
                var b=P(k*l,.089f*Mathf.Sin(t*Mathf.PI)-.035f,z);
                var c=b+P(-k*(.08f+.13f*t),-.022f,-.17f+.108f*t);
                var d=a+P(k*.012f,-.037f,-.083f);
                fan.Face(ivory,a,b,c,d);fan.Face(silver,d,c,b,a);
            }
            fan.SmoothShell();
            int index=(k+1)/2;
            wings[index]=fan.Bake(this,"飞羽",egret).transform;
            wings[index].localPosition=P(k*.046f,.361f,.059f);
        }
        neck.SmoothShell();
        egretNeck=neck.Bake(this,"颈",egret).transform;egretNeck.localPosition=P(0,.333f,.097f);
        egretFeet=feet.Bake(this,"足",egret).transform;egretFeet.localPosition=P(0,.267f,0);
    }
    void RiverBird(Vector3 eye){
        bool active=!park&&(eye-reedOrigin).sqrMagnitude<96*96;
        if(egret&&egret.gameObject.activeSelf!=active)egret.gameObject.SetActive(active);
        if(!active)return;
        if(!egret)MakeEgret();
        float dist=walking?Mathf.Min((foot-Roost).sqrMagnitude,(partner-Roost).sqrMagnitude):float.MaxValue;
        if(inFlight&&(s.clock<flushedAt||s.clock-flushedAt>=CircleTime))inFlight=false;
        if(dist>100)alert=false;
        if(!inFlight&&!alert&&dist<6*6){
            inFlight=alert=true;flushedAt=s.clock;
        }
        float t=inFlight?(s.clock-flushedAt)/CircleTime:0;
        float a=t*2*Mathf.PI;
        float open=Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*20);
        float beat=Mathf.Sin(a*34)*(.68f+.32f*Mathf.Abs(Mathf.Cos(a*3)));
        egret.SetPositionAndRotation(BirdFlight(t),Q(Yaw(reedAxis*Mathf.Cos(a)*12-reedLand*Mathf.Sin(a)*8))*
            Quaternion.Euler(0,0,open*12));
        egretNeck.localRotation=Quaternion.Euler(Mathf.Lerp(8+16*Mathf.Sin(s.clock*1.23f),36,open),12*Mathf.Sin(s.clock)* (1-open),0);
        egretFeet.localRotation=Quaternion.Euler(83*open,0,0);
        for(int i=0;i<2;i++){
            var wing=wings[i];
            float side=i*2-1;
            wing.localRotation=Quaternion.Slerp(Quaternion.Euler(-67,side*84,0),
                Quaternion.Euler(0,0,side*(6+beat*51)),open);
            wing.localScale=P(.46f+.54f*open,.39f+.61f*open,.64f+.36f*open);
        }
    }
}
