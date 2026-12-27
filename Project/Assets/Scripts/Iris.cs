using UnityEngine;

public partial class Chengdu {
    // Two mipmapped fields in iris-radius coordinates, Lin below Xiao.
    // The FBX stores the eye-space UVs and deforms them with the gaze rig.
    static Texture2D IrisMap(){
        var portrait=Resources.Load<Texture2D>("Models/PortraitIris");
        if(portrait){
            portrait.wrapMode=TextureWrapMode.Clamp;
            portrait.filterMode=FilterMode.Trilinear;
            return portrait;
        }
        const int width=512,height=512;
        var map=new Texture2D(width,height,TextureFormat.RGBA32,true,false){
            name="Dark hazel · iris",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
        };
        var pixels=new Color32[width*height];
        Color sclera=ColorOf("d6c9bf"),corner=ColorOf("945a54"),pupil=ColorOf("140f15"),
              limbus=ColorOf("281a1c"),brown=ColorOf("50332a"),amber=ColorOf("986340");
        float Ramp(float lo,float hi,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,v));
        for(int j=0;j<height;j++)for(int i=0;i<width;i++){
            float x=6*((i+.5f)/width-.5f),y=3*((j+.5f)%(height/2)/(height/2)-.5f);
            float r=Mathf.Sqrt(x*x+y*y),a=Mathf.Atan2(y,x);
            float stripe=.43f*Mathf.Sin(53*a+4*r)+.28f*Mathf.Sin(97*a-3*r)+.17f*Mathf.Cos(119*a+4*r);
            Color iris=Color.Lerp(brown,amber,Mathf.Clamp01((.42f+stripe)*(.72f-.32f*y)));
            iris=Color.Lerp(iris,pupil,1-Ramp(.46f,.56f,r+.026f*stripe));
            iris=Color.Lerp(iris,limbus,Ramp(.79f,.97f,r+.028f*stripe));
            Color white=Color.Lerp(sclera,corner,Ramp(1.15f,2.45f,Mathf.Abs(x))*.61f);
            var c=Color.Lerp(iris,white,Ramp(.978f,1.03f,r));
            c*=1-.42f*Ramp(.26f,.93f,y)-.18f*Ramp(.46f,.88f,-y);
            float disk=(x-.336f)*(x-.336f)+(y-.28f)*(y-.28f);
            float glint=(x+.232f)*(x+.232f)+(y+.19f)*(y+.19f);
            c=Color.Lerp(c,Color.white,.94f*(1-Ramp(.003f,.012f,disk))+.46f*(1-Ramp(0,.006f,glint)));
            c.a=1;
            pixels[j*width+i]=c;
        }
        map.SetPixels32(pixels);map.Apply(true,true);
        return map;
    }
}
