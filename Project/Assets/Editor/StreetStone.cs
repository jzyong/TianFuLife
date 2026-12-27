using UnityEngine;
public static class StreetStone {
    // A five metre field of staggered granite slabs, and mineral flecking
    // for the paint. The two maps are made at build time, never in traffic.
    public static void Prepare(){
        var rand=new System.Random(9283);
        float Noise()=>(float)rand.NextDouble()-.5f;
        ReadingSurfaces.Bake("Footway",1024,1024,(u,v)=>{
            int row=Mathf.FloorToInt(v*10);
            float x=u*5+(row%2)*.5f,y=v*10;
            float dx=Mathf.Abs(x-Mathf.Round(x));
            float dy=Mathf.Abs(y-Mathf.Round(y))*.5f;
            float joint=Mathf.Min(dx,dy);
            int slab=Mathf.FloorToInt(x)%5;
            float g=.62f+.036f*Mathf.Sin(slab*15+row*7)+Noise()*.166f+
                .069f*(Mathf.PerlinNoise(u*32,v*32)-.5f);
            if(Noise()>.39f)g*=.69f;
            g*=Mathf.Lerp(.57f,1,Mathf.InverseLerp(.001f,.009f,joint));
            return new Color(g,g*1.014f,g*1.019f);
        },true);
        ReadingSurfaces.Bake("LanePigment",512,512,(u,v)=>{
            float g=.91f+Noise()*.123f;
            float chip=Mathf.PerlinNoise(u*64,v*64)+Noise()*.23f;
            if(chip>.72f)g-=Mathf.Min(.64f,(chip-.72f)*3);
            return new Color(g,g,g);
        },true);
        ReadingSurfaces.Bake("RubberGrain",1024,1024,(u,v)=>{
            float grit=Noise();
            float grain=Mathf.PerlinNoise(u*365,v*365);
            float g=Mathf.Clamp01(.86f+grit*.184f+.44f*(grain-.48f));
            if(grit<-.397f)g*=.6f;
            return new Color(g,g,g*.988f);
        },true);
    }
}
