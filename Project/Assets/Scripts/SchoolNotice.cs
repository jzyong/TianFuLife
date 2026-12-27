using UnityEngine;

public partial class Chengdu {
    // Both approaches use the same local coordinates. The triangle and
    // pictograms are mesh faces, so no texture or camera-facing billboard.
    void SchoolNotice(Batch b,int side){
        var f=schoolRoad.Dir*side;var r=Right(f);
        var basePoint=SchoolCrossing-f*16.55f+r*4.4f;
        if(b==null){Solid(basePoint,.21f,.21f);return;}
        var up=Vector3.up;
        var centre=basePoint+up*3.05f;
        var trim=b.Trim(basePoint);
        float yaw=Yaw(f);
        b.Box("777b7fmetal",basePoint+up*1.66f,P(.085f,3.3f,.085f),yaw);
        trim.Box("5d6262",basePoint+up*.21f,P(.235f,.17f,.235f),yaw);
        for(int k=0;k<3;k++)trim.Box("f4b333",basePoint+up*(.54f+k*.235f),P(.097f,.104f,.097f),yaw);
        Vector3 V(float x,float y,float depth)=>centre+r*x+up*y-f*depth;
        void Triangle(string id,float scale,float depth,bool back=false){
            var a=V(-.565f*scale,-.332f*scale,depth);
            var c=V(.565f*scale,-.332f*scale,depth);
            var top=V(0,.64f*scale,depth);
            if(back)b.Face(id,a,c,top,top);else b.Face(id,a,top,c,c);
        }
        Triangle("9a9d97",1,.052f,true);
        Triangle("ffcf36",1,.061f);
        Triangle("161d24",.94f,.073f);
        Triangle("ffcf36",.807f,.085f);
        const string ink="161d24";
        void Stroke(float x,float y,float u,float v,float w){
            var a=V(x,y,.096f);var z=V(u,v,.096f);
            var s=Vector3.Cross((z-a).normalized,f)*w;
            b.Face(ink,a-s,z-s,z+s,a+s);
        }
        void Child(float x,float ground,float scale){
            var h=V(x-.027f*scale,ground+.414f*scale,.096f);
            for(int i=0;i<12;i++){
                Vector3 Radial(int j)=>h+.051f*scale*(r*Mathf.Sin(j*Mathf.PI/6)+up*Mathf.Cos(j*Mathf.PI/6));
                b.Face(ink,h,Radial(i),Radial(i+1),h);
            }
            void Limb(float a,float c,float d,float e,float w)=>
                Stroke(x+a*scale,ground+c*scale,x+d*scale,ground+e*scale,w*scale);
            Limb(0,.355f,.044f,.173f,.046f);
            Limb(.022f,.319f,-.058f,.226f,.018f);
            Limb(-.054f,.232f,-.13f,.261f,.016f);
            Limb(.02f,.315f,.144f,.247f,.019f);
            Limb(.046f,.188f,-.045f,.108f,.027f);
            Limb(-.044f,.122f,-.106f,.004f,.021f);
            Limb(.034f,.181f,.102f,.056f,.026f);
            Limb(.082f,.06f,.203f,.013f,.021f);
        }
        Child(-.086f,-.212f,1);Child(.146f,-.212f,.66f);
        // Advance crossing diamond, using the same surface paint as lane lines.
        var mid=SchoolCrossing-f*19.4f+r*2;
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
            b.RoadPaint("dfded4",mid+f*(1.41f*i),mid+r*(j*.64f),.152f,.024f);
    }
}
