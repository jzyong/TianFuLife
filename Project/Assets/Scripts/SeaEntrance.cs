using System.Linq;
using UnityEngine;

public partial class Chengdu {
    const string seaTrim="cbd5d7metal",seaLower="293d4apane",seaGold="dca444metalTide",seaRed="c24131Tide",seaAmber="e0aa54metalTide",seaPearl="e2dfd3Tide";
    // The wings are divided diagonally between cool returns and pale glass.
    // Split the actual quads along the diagonal rather than stepping by floor.
    void EastCurtain(Batch b,int col,float cap,System.Func<float,float,float,Vector3> at){
        float Split(float u)=>Mathf.Clamp(30+(280-Mathf.Abs(CentreUV(at(u,0,0)).z))*.476f,30,110);
        float start=Split(0),end=Split(1);
        void Pane(string color,float y,float top,float depth,float l=0,float r=1){
            b.Face(color,at(l,y,depth),at(l,top,depth),at(r,top,depth),at(r,y,depth));
        }
        for(int f=0;f<28;f++){
            float y=f*4.2f;
            if(y>=cap)break;
            float top=Mathf.Min(y+4.2f,cap);
            uint seed=(uint)(col*709+f*4519+1129);
            seed=unchecked((seed^(seed>>8))*0x45d9f3bu);
            int k=(int)((seed^(seed>>16))%67);
            float l=Mathf.Clamp(start,y,top),r=Mathf.Clamp(end,y,top);
            if(l>y||r>y){
                string glass=f<2?seaLower:f<7?"476776pane":k<7?"658295pane":k<28?"597a90pane":"54758apane";
                var a=at(0,y,.02f);var d=at(1,y,.02f);
                // Always emit the taller side first, so the face has a valid normal.
                if(l>y)b.Face(glass,a,at(0,l,.02f),at(1,r,.02f),d);
                else b.Face(glass,a,at(1,r,.02f),d,d);
            }
            if(l<top||r<top){
                var a=at(0,top,.02f);var d=at(1,top,.02f);
                if(l<top)b.Face(k<9?"31485cpane":"38576apane",at(0,l,.02f),a,d,at(1,r,.02f));
                else b.Face("38576apane",a,d,at(1,r,.02f),at(1,r,.02f));
            }
            Pane("243a47",y,Mathf.Min(y+.22f,top),.082f);
            Pane("8598a2",y,Mathf.Min(y+.078f,top),.117f);
            Pane("344b56",y,top,.091f,0,.025f);
            if(f==2||f==4||f==6){
                Pane("d4dbdb",y,y+1.61f,.66f);
                b.Face(seaLower,at(0,y,.66f),at(1,y,.66f),at(1,y,.025f),at(0,y,.025f));
                Pane(bridgeBlue,y+1.44f,y+1.6f,.688f);
            }
            if(f==1&&Mathf.Abs(col-72)>24){
                Pane(k<18?room:office,y+1,y+1.95f,.137f,.06f,.94f);
            }
            if(f>6&&top-y>2.8f){
                Pane("617985",y,top,.077f,.491f,.508f);
                if(k<13)Pane(k<5?room:office,y+.86f,y+2.69f,.103f,.08f,.438f);
            }
        }
    }

    void SeaEntrance(Batch b,string[][] data){
        Vector3 V(float x,float y,float z)=>CentrePoint(x,y,z);
        void Box(string id,float x,float y,float z,float w,float h,float d)=>
            b.Box(id,V(x,y,z),P(w,h,d),centreYaw);
        void Block(float x,float z,float w,float d)=>Solid(V(x,0,z),w,d,centreYaw);
        // Shallow convex sunshades in front of the recessed east atrium.
        // The lowest ring is a continuous soffit, the upper rings taper to glass.
        const int fins=14;
        for(int i=0;i<fins;i++){
            float t=i/13f,h=18.75f+4.4f*i;
            float width=94*Mathf.Pow(1-.97f*t, .46f);
            float Nose(float u)=>Mathf.Lerp(215.9f,231-13*t,1-u*u);
            for(int j=-32;j<32;j++){
                float u=j/32f,v=(j+1)/32f;
                Vector3 A(float r,float y,float x)=>V(Nose(r)+x,h+y,width*r);
                void Rim(string c,float lo,float hi,float d,float e)=>
                    b.Face(c,A(u,lo,d),A(u,hi,e),A(v,hi,e),A(v,lo,d));
                Rim("9babb4",0,1.42f,-.64f,0);
                Rim("e0e6e5",1.42f,1.85f,0,.04f);
                Rim(bridgeBlue,1.83f,1.98f,.055f,.08f);
                Rim("283946",1.98f,2.09f,.08f,-.33f);
                float inside=i==0?210:Mathf.Min(212,Nose(u)-2);
                b.Face("354550",A(u,0,-.64f),V(inside,h,width*u),V(inside,h,width*v),A(v,0,-.64f));
                b.Face("75868b",V(inside,h+2,width*u),A(u,2.09f,-.33f),A(v,2.09f,-.33f),V(inside,h+2,width*v));
                if(j==-32||j==31){
                    float r=j==-32?u:v;
                    var rear=V(inside,h,width*r);var front=A(r,0,-.64f);
                    var high=A(r,2.09f,-.33f);var back=rear+Vector3.up*2;
                    if(j==-32)b.Face("80939a",rear,back,high,front);
                    else b.Face("80939a",rear,front,high,back);
                }
                if(i>0){
                    Rim("172e40pane",-2.32f,.1f,-1.19f,-1.19f);
                    var p=A(u,-2.29f,-1.11f);
                    b.Box("4a626e",p+Vector3.up*1.15f,P(.17f,2.3f,.093f),centreYaw);
                }
            }
        }
        // Glazed concourse with transoms, sliding door leaves, finger rails
        // and lighting in the underside of the projecting marquee.
        for(int j=-6;j<=6;j++){
            float z=j*12;
            float x=224-6*Mathf.Pow(z/72,2);
            if(Mathf.Abs(j)>=3){
                Tube(b,"bdcacc",V(x,0,z),V(x,18.78f,z),.56f,12);
                Block(x,z,1.14f,1.14f);
                for(int sign=-1;sign<=1;sign+=2)
                    Tube(b,seaTrim,V(x,10,z),V(x+.48f,18.8f,z+sign*5),.24f,8);
            }
            if(j==6)break;
            float mid=z+6;
            float entry=215+.00038f*mid*mid;
            Box(seaLower,entry-.48f,9.37f,mid,.93f,18.74f,12.02f);
            Block(entry-.48f,mid,1.05f,12);
            var trim=b.Trim(V(entry,0,mid));
            for(int k=0;k<8;k++){
                float c=z+k*1.5f;
                Box("93a3a9",entry+.08f,9.35f,c,.17f,18.7f,.085f);
                trim.Box("1b2b32pane",V(entry+.126f,1.66f,c+.75f),P(.1f,3.3f,1.39f),centreYaw);
                if(k%4==0||k%4==3)continue;
                Tube(trim,seaTrim,V(entry+.24f,.68f,c+(k%4==1?1.34f:.16f)),
                     V(entry+.24f,1.81f,c+(k%4==1?1.34f:.16f)),.03f,6);
            }
            for(int k=1;k<6;k++)Box("97acb4",entry+.15f,k*3.31f,mid,.34f,.106f,12);
            Box("dadcd5",entry+.52f,3.69f,mid,1.22f,.54f,11.94f);
            Box(bridgeWhite,entry+1.14f,3.82f,mid,.044f,.06f,11.86f);
            for(int k=0;k<3;k++){
                Box("6b8087",entry+2.03f,18.56f,z+k*4,5.83f,.38f,.23f);
                Box(bridgeWhite,entry+2.03f,18.356f,z+k*4,4.7f,.052f,.124f);
            }
        }
        Box("182734",223,12.25f,0,7.58f,12.76f,92);
        Box("405060",223,5.97f,0,7.85f,.73f,92.6f);
        Box(bridgeWhite,226.95f,6.23f,0,.09f,.07f,92);
        // The screen sits on a continuous head beam and four recessed piers.
        foreach(int z in new[]{-42,-18,18,42}){
            Tube(b,"a4b0b4",V(221,0,z),V(221,6.05f,z),.43f,12);
            Tube(b,"54616c",V(221,0,z),V(221,.48f,z),.52f,12);
            Block(221,z,1.05f,1.05f);
            for(int k=-1;k<=1;k+=2)
                Tube(b,seaTrim,V(221,3.35f,z),V(224.3f,5.86f,z+k*1.88f),.18f,8);
        }
        for(int z=-40;z<=40;z+=8){
            Box("52616b",223,5.73f,z,6.2f,.1f,.33f);
            Box(bridgeWhite,223,5.66f,z,4.6f,.06f,.156f);
            RegisterLamp(V(223,5.5f,z),5);
        }
        SeaMural(b);
        SeaPaving(b);
        foreach(var row in data.Where(r=>r[0]=="Title"||r[0]=="Retail"||r[0]=="Latin")){
            bool main=row[0]=="Title",shop=row[0]=="Retail";
            var tri=row[1].Split(';').Select(Point).ToArray();
            Vector3 Glyph(int k,float depth){
                float z=tri[k].x*(shop?1.11f:.552f);
                float y=shop?20+(tri[k].z-17.6f)*.81f:main?91+(tri[k].z-57)*.52f:84+(tri[k].z-46)*.51f;
                float x=shop?231.85f-.00171f*z*z:213.42f+.00033f*z*z;
                return V(x+depth,y,z);
            }
            b.Face(main?seaGold:shop?(tri[0].x<6?seaRed:seaAmber):seaPearl,Glyph(0,.31f),Glyph(1,.31f),Glyph(2,.31f),Glyph(2,.31f));
            var shift=Vector3.up*.18f;
            b.Face("142735",Glyph(0,0)-shift,Glyph(1,0)-shift,Glyph(2,0)-shift,Glyph(2,0)-shift);
        }
        foreach(int side in new[]{-1,1}){
            SeaPortal(b,side*128,219.9f);
            SeaPortal(b,side*230,226.9f);
        }
    }

    // Forecourt joints and fan inlays stay inside the pedestrian apron.
    void SeaPaving(Batch b){
        Vector3 V(float x,float y,float z)=>CentrePoint(x,y,z);
        string[] granite={"9c9c96showfloor","94948fshowfloor","a5a5a0showfloor","8b9090showfloor"};
        for(int i=0;i<32;i++)for(int j=-40;j<40;j++){
            float x=217+i*2,z=j+.5f;
            var p=V(x,.021f,z);
            string surface=i%8==0||j%16==0?"686e70showfloor":granite[(i*13+j*11+i*j*17+32007)%4];
            var q=b.Trim(p);
            q.Face(surface,V(x-.981f,.021f,z-.481f),V(x-.981f,.021f,z+.481f),
                V(x+.981f,.021f,z+.481f),V(x+.981f,.021f,z-.481f));
        }
        for(int i=0;i<3;i++){
            float radius=54+i*9;
            for(int k=-32;k<32;k++){
                Vector3 A(int step,float inset){
                    float a=step*.017f;
                    return V(204+(radius+inset)*Mathf.Cos(a),.032f,(radius+inset)*Mathf.Sin(a));
                }
                var tile=b.Trim(A(k,0));
                tile.Face("484f52",A(k,-.18f),A(k+1,-.18f),A(k+1,.18f),A(k,.18f));
                tile.Face(k%4==0?bridgeAmber:"baa16cmetal",A(k,-.054f)+Vector3.up*.007f,
                    A(k+1,-.054f)+Vector3.up*.007f,A(k+1,.054f)+Vector3.up*.007f,A(k,.054f)+Vector3.up*.007f);
            }
        }
        // Splayed flower-head lights leave the central approach open.
        foreach(int sign in new[]{-1,1})foreach(float x in new[]{237f,264f}){
            float z=sign*39;
            var p=V(x,0,z);
            Solid(p,.82f,.82f,centreYaw);
            Tube(b,"56636a",p,p+Vector3.up*.81f,.4f,10);
            Tube(b,seaTrim,p,p+Vector3.up*9.75f,.139f,10);
            for(int k=0;k<7;k++){
                Vector3 d=Q(k*360/7f)*Vector3.forward;
                var a=p+Vector3.up*8.3f;
                var top=a+d*1.56f+Vector3.up*1.89f;
                Tube(b,seaTrim,a,a+d*.41f+Vector3.up*1.26f,.059f,6);
                Tube(b,seaTrim,a+d*.41f+Vector3.up*1.26f,top,.063f,6);
                Tube(b,"bec9c9",top-d*.28f,top+d*.36f+Vector3.up*.14f,.13f,8);
                Tube(b,bridgeWhite,top-Vector3.up*.093f,top+d*.3f-Vector3.up*.028f,.117f,8);
            }
            RegisterLamp(p+Vector3.up*9.45f,0);
        }
    }

    // Rounded, nested office entrance frames return to the ground on both sides.
    void SeaPortal(Batch b,float z,float x){
        Vector3 V(float dx,float y,float dz)=>CentrePoint(x+dx,y,z+dz);
        var frame=V(0,0,0);
        Solid(frame+centreFrame*XZ(.6f,0),6.2f,25.6f,centreYaw);
        for(int k=0;k<4;k++){
            float depth=4-k*1.85f,rx=10.8f+k*.73f,ry=7.3f+k*.67f;
            Vector3 Curve(int n,float d,float r){
                float phi=Mathf.Clamp(n,0,24)*Mathf.PI/24;
                return V(d,n<0||n>24?0:8.2f+(ry+r)*Mathf.Sin(phi),(rx+r)*Mathf.Cos(phi));
            }
            for(int m=-1;m<=24;m++){
                var a=Curve(m,depth,0);var e=Curve(m+1,depth,0);
                var c=Curve(m+1,depth,-.88f);var d=Curve(m,depth,-.88f);
                b.Face("dce2de",d,c,e,a);
                b.Face("abb8b8",e,Curve(m+1,depth-1.76f,0),Curve(m,depth-1.76f,0),a);
                b.Face("53646c",d,Curve(m,depth-1.77f,-.88f),Curve(m+1,depth-1.77f,-.88f),c);
                b.Face("425868",Curve(m,depth-1.73f,0),Curve(m+1,depth-1.73f,0),
                    Curve(m+1,depth-1.79f,.67f),Curve(m,depth-1.79f,.67f));
                if(k==0){
                    Tube(b,bridgeWhite,d,c,.063f,5);
                    b.Face(seaLower,V(3.61f,4,0),Curve(m,3.61f,.02f),Curve(m+1,3.61f,.02f),Curve(m+1,3.61f,.02f));
                }
            }
        }
        // Brass globe medallion and paired sliding-door handles.
        var trim=b.Trim(frame);
        for(int i=0;i<36;i++){
            float a=i*(Mathf.PI/18),h=(i+1)*(Mathf.PI/18);
            Vector3 Rim(float angle,float r=1)=>V(4.12f,10.66f+1.89f*Mathf.Sin(angle),1.89f*r*Mathf.Cos(angle));
            b.Face("1f5143",V(4.06f,10.66f,0),Rim(h),Rim(a),Rim(a));
            Tube(b,seaGold,Rim(a),Rim(h),.093f,5);
            Tube(trim,seaGold,Rim(a,.47f),Rim(h,.47f),.044f,5);
        }
        for(int j=-1;j<=1;j++){
            float half=j==0?1.82f:1.58f;
            Tube(trim,seaGold,V(4.15f,10.66f+.85f*j,-half),V(4.15f,10.66f+.85f*j,half),.045f,5);
            for(int k=-1;k<=1;k+=2){
                float dz=j*6.48f+k*.18f;
                Tube(trim,seaTrim,V(4.05f,.66f,dz),V(4.05f,2.14f,dz),.042f,6);
            }
        }
        for(int j=-1;j<=1;j++){
            b.Box(bridgeAmber,V(3.94f,3.84f,j*6.48f),P(.14f,.093f,5.94f),centreYaw);
            b.Box("596671",V(3.98f,.15f,j*6.48f),P(.22f,.3f,6.46f),centreYaw);
        }
        RegisterLamp(V(5.88f,5.38f,0),5);
        for(int j=-3;j<=3;j++){
            float h=8.2f+6.5f*Mathf.Sqrt(1-j*j*.085f);
            b.Box(seaTrim,V(3.72f,(h+7.5f)*.5f,j*2.57f),P(.12f,h-7.5f,.105f),centreYaw);
        }
        b.Box("23343apane",V(3.68f,3.78f,0),P(.16f,7.56f,19.7f),centreYaw);
        for(int i=-6;i<=6;i++)
            b.Box(seaTrim,V(3.83f,3.8f,i*1.62f),P(.22f,7.6f,.122f),centreYaw);
        b.Box("b7c6c5",V(3.89f,3.57f,0),P(.33f,.28f,19.74f),centreYaw);
        b.Box("b7c6c5",V(3.89f,7.28f,0),P(.33f,.28f,19.74f),centreYaw);
    }
}
