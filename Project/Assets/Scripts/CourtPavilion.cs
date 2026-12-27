using UnityEngine;

public partial class Chengdu {
    // Amenity reported by residents. The open timber frame and its position are inferred.
    static readonly Vector3 teaCourt=XZ(-25,32);
    void CourtPavilion(Batch b){
        var trim=b.Trim(teaCourt);
        var up=Vector3.up;
        Vector3 At(float x,float y,float z)=>teaCourt+P(x,y,z);
        void Beam(string c,float x,float y,float z,float w,float h,float d)=>
            b.Box(c,At(x,y,z),P(w,h,d));
        Beam("9a9d97",0,.027f,0,10,.094f,9);
        Beam("9a9d97",0,.021f,-8.19f,3.8f,.084f,7.5f);
        for(int i=-4;i<=4;i++){
            trim.Strip("747b79",At(i,.077f,-4.5f),At(i,.077f,4.5f),.018f,0);
            trim.Strip("747b79",At(-5,.077f,i),At(5,.077f,i),.018f,0);
        }
        for(int i=0;i<9;i++)
            trim.Strip("93836d",At(-1.91f,.068f,-4.52f-i*.73f),At(1.91f,.068f,-4.52f-i*.73f),.032f,0);
        for(int s=-1;s<=1;s+=2){
            Beam("93836d",s*1.88f,.062f,-8.19f,.12f,.036f,7.5f);
            Beam("695845",0,3.27f,2.52f*s,8.12f,.31f,.254f);
            Beam("604c40",3.06f*s,3.39f,0,.24f,.21f,7.21f);
            Beam("a58e68",0,3.14f,2.67f*s,6.47f,.052f,.052f);
            for(int j=-1;j<=1;j+=2){
                float x=s*3.06f,z=j*2.52f;
                Solid(At(x,0,z),.54f,.54f);
                Beam("76695f",x,.265f,z,.55f,.39f,.55f);
                Beam("cbbba3",x,.49f,z,.46f,.11f,.46f);
                Beam("604c40",x,1.91f,z,.297f,2.76f,.297f);
                for(int k=0;k<3;k++)
                    Beam("857362",x,2.84f+.122f*k,z,.51f+k*.33f,.124f,.51f+k*.28f);
                Beam("ffedbc!",x,2.74f,z,.31f,.041f,.31f);
                Beam("76695f",s*2.72f,.243f,j*1.71f,.51f,.38f,.23f);
                Beam("695845",s*2.99f,1.59f,j*1.64f,.085f,2.94f,.095f);
            }
            // Wood slats, raised backrest and a lattice reveal on the short faces.
            lowFurniture.Add(new Hull(At(2.77f*s,0,0),0,.37f,2.32f));
            for(int k=0;k<6;k++){
                Beam("857362",(2.47f+.094f*k)*s,.481f,0,.085f,.105f,4.65f);
                Beam("857362",2.94f*s,.62f+.094f*k,0,.086f,.082f,4.65f);
            }
            for(int k=-9;k<=9;k++){
                float z=k*.168f,h=1.14f+.45f*Mathf.Cos(k*.65f);
                trim.Box("695845",At(3.02f*s,3.12f-h*.5f,z),P(.086f,h,.054f));
            }
            for(int m=0;m<2;m++){
                var p=At(s*7.23f,0,m*5.8f-2.67f);
                Tree(b,p,1.1f+.127f*s+.072f*m);
                Hedge(b,trim,p,Vector3.forward,5.9f,1.43f,.79f+.21f*m);
                Planting(trim,p+P(-s*1.57f,.04f,-2.83f),Vector3.forward,42,1.1f);
            }
        }
        // Four pitched surfaces share the same corner curve. Closed soffit and rolled tile seams.
        for(int side=0;side<4;side++){
            var q=Q(side*90);
            bool broad=side%2==0;
            float w=broad?4.62f:4.04f,d=broad?4.04f:4.62f;
            Vector3 Roof(float t,float v){
                float ridge=broad?1.14f:0;
                return teaCourt+q*P(t*Mathf.Lerp(w,ridge,v),3.32f+.29f*Mathf.Pow(t,6)*(1-v)+1.63f*v*v+.29f*v,Mathf.Lerp(d,broad?0:1.14f,v));
            }
            int n=broad?32:28;
            for(int j=0;j<n;j++){
                float t=2f*j/n-1,dt=2f/n;
                var a=Roof(t,0);var z=Roof(t+dt,0);
                b.Face("695845",a-up*.21f,z-up*.21f,z,a);
                b.Face("c4ad86",a+q*Vector3.forward*.008f-up*.05f,z+q*Vector3.forward*.008f-up*.05f,z+q*Vector3.forward*.008f,a+q*Vector3.forward*.008f);
                for(int k=0;k<7;k++){
                    float v=k/7f,u=(k+1)/7f;
                    var l=Roof(t,v);var r=Roof(t+dt,v);
                    var p=Roof(t,u);var h=Roof(t+dt,u);
                    b.Face(j%3==0?"48535c":"374047",l,r,h,p);
                    b.Face("857362",r-up*.21f,l-up*.21f,p-up*.21f,h-up*.21f);
                    var lip=up*(j==0?.095f:.035f);
                    var off=q*Vector3.right*(j==0?.082f:.035f);
                    trim.Face("626a6d",l-off,l+lip,p+lip,p-off);
                    trim.Face("48535c",l+lip,l+off,p+off,p+lip);
                }
            }
        }
        Beam("48535c",0,5.28f,0,2.56f,.205f,.28f);
        // A suspended lantern under the ridge.
        Beam("604c40",0,4.34f,0,.065f,1.22f,.065f);
        Beam("ffedbc!",0,3.55f,0,.52f,.44f,.52f);
        for(int s=-1;s<=1;s+=2){
            Beam("604c40",0,3.55f+.257f*s,0,.63f,.072f,.63f);
            for(int n=-2;n<=2;n++){
                Beam("695845",n*.123f,3.55f,s*.271f,.023f,.48f,.023f);
                Beam("695845",s*.271f,3.55f,n*.123f,.023f,.48f,.023f);
            }
        }
    }
}
