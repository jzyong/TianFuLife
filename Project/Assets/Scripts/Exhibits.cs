using UnityEngine;

public partial class Chengdu {
    // Original exhibition set. Coordinates run from the entrance towards the river.
    void HallDisplays(Batch b){
        var up=Vector3.up;
        void Block(string c,float x,float y,float z,float w,float h,float d)=>b.Box(c,Hall(x,y,z),P(w,h,d));
        void Ring(float x,float y,float z,float radius,string c,float tube){
            Vector3 On(float a)=>Hall(x+radius*Mathf.Cos(a),y,z+radius*Mathf.Sin(a));
            for(int i=0;i<48;i++)Tube(b,c,On(i*Mathf.PI/24),On((i+1)*Mathf.PI/24),tube,6);
        }
        // Suspended entrance fascia. Keep the view through the coach open.
        Block(enamel,21,7.25f,0,.54f,4.4f,14);
        Block(gilt,20.71f,5.23f,0,.08f,.16f,14);
        Inscription(b,"锦江漫游",Hall(20.68f,7.85f,0),2.08f,Vector3.back);
        Inscription(b,"CHENGDU",Hall(20.68f,6.13f,0),.81f,Vector3.back);
        Inscription(b,"观光车",Hall(21.31f,7.24f,0),2,Vector3.forward);
        for(int k=-1;k<=1;k+=2){
            Tube(b,gilt,Hall(21,9.42f,k*5.5f),Hall(21,20.5f,k*5.5f),.06f,6);
            Block(copper,9.25f,.053f,1.8f*k,18.5f,.013f,3.6f);
            Block("f1c07e",9.25f,.062f,3.45f*k,18.5f,.012f,.093f);
            for(int j=0;j<6;j++){
                float x=34+j*22,z=k*(26+j*2.85f);
                string skin=j%3==0?enamel:j%3==1?copper:frame;
                Block(frame,x,.22f,z,13,.43f,5.5f);
                Block(glowLine,x,.35f,z,13.04f,.063f,5.52f);
                Block(skin,x,3.4f,z+2*k,13,6,.55f);
                Block("d4b57e",x,6.48f,z,13.55f,.28f,5.72f);
                Block(glowLine,x,6.29f,z-k*2.64f,13.1f,.12f,.17f);
                for(int t=-1;t<=1;t+=2){
                    Block("d4b57e",x+t*6.2f,3.41f,z-2*k,.27f,6,.3f);
                    Block(frame,x+t*4.1f,.91f,z-k*1.23f,2,1.02f,1.48f);
                    Tube(b,gilt,Hall(x+t*4.1f,1.43f,z-k*1.23f),Hall(x+t*4.1f,2.67f,z-k*1.23f),.41f,8);
                }
                var right=Vector3.right*k;
                Inscription(b,new[]{"江","桥","城"}[j%3],Hall(x,4.15f,z+1.65f*k),2.7f,right);
                Inscription(b,new[]{"RIVER","BRIDGE","CITY"}[j%3],Hall(x,1.89f,z+1.65f*k),.72f,right);
            }
        }
        // Edge illumination, overhead rails and fabric wayfinding banners.
        for(int side=-1;side<=1;side+=2){
            for(int i=0;i<3;i++){
                float x=44+36*i,z=side*(18+3*i);
                string fabric=i==0?"b26527":i==1?"ad3828":"13726b";
                Block(fabric,x,10,z,.09f,6.54f,3.8f);
                Block(gilt,x,13.35f,z,.21f,.19f,4.28f);
                Block(glowLine,x,6.77f,z,.12f,.086f,3.83f);
                for(int j=-1;j<=1;j+=2){
                    Tube(b,frame,Hall(x,13.4f,z+1.69f*j),Hall(x,19.55f,z+1.69f*j),.032f,4);
                    Inscription(b,new[]{"江","桥","城"}[i],Hall(x+.075f*j,10.6f,z),2.69f,Vector3.forward*j);
                    Inscription(b,new[]{"RIVER","BRIDGE","CITY"}[i],Hall(x+.075f*j,8.23f,z),.69f,Vector3.forward*j);
                }
            }
        }
        // Laps pass three islands, lit underneath to lift the model off the floor.
        for(int j=0;j<3;j++){
            float x=51+j*35;
            Block(frame,x,.47f,0,32,.87f,21);
            Block("ffc876!",x,.32f,0,32.03f,.085f,21.03f);
            Block("216274pane",x,.93f,0,32.23f,.08f,21.25f);
            Block(frost,x,.88f,0,32.26f,.045f,21.26f);
            for(int n=0;n<50;n++){
                float dx=Mathf.Sin(n*55.42f)*14.4f;
                float dz=Mathf.Cos(n*17.4f)*9.47f;
                Block(n%8==0?frost:"64a5ab",x+dx,1.058f,dz,1+.9f*Mathf.Cos(n),.02f,.063f);
            }
            Ring(x,11.8f,0,11.2f,gilt,.2f);
            Ring(x,11.62f,0,11.21f,glowLine,.075f);
            for(int k=-1;k<=1;k+=2){
                Tube(b,frame,Hall(x,11.8f,k*11.2f),Hall(x,19.2f,k*11.2f),.058f,5);
                Block("3e929c",x,1.007f,k*6.7f,31.97f,.077f,5.45f);
            }
        }
        // Stylised model of the forked river crossing, two decks sharing the same spine.
        for(int k=-1;k<=1;k+=2){
            Vector3 Lane(float t)=>Hall(86+15*t,3.13f+k*(1-t*t)*.94f,3.74f*(1-t*t)*k);
            for(int i=-24;i<24;i++){
                float t=i/24f;
                var l=Lane(t);var r=Lane((i+1)/24f);
                b.Strip("e2ac76",l,r,1.73f,0);
                for(int m=-1;m<=1;m+=2){
                    var offset=Right(r-l)*m*.81f;
                    Tube(b,"d49a6b",l+offset,r+offset,.114f,6);
                    Tube(b,glowLine,l+offset+up*.64f,r+offset+up*.64f,.047f,5);
                    Tube(b,"fff1da",l+offset,l+offset+up*.64f,.034f,4);
                }
                if(i%8==0)Tube(b,"e8d4ba",Hall(86+14*t,1,0),l,.165f,6);
            }
        }
        // Faceted towers with inset crown and luminous floors.
        var rng=new System.Random(527);
        for(int i=0;i<22;i++){
            float x=108+i%8*3.6f,z=-5.6f+i/8*5.2f;
            float h=2.1f+(float)rng.NextDouble()*6.55f;
            Block(i%2==0?"456c7apane":"577d88pane",x,1+h/2,z,2.59f,h,2.2f);
            for(float y=1.34f;y<h+1;y+=.48f)
                Block(rng.Next(7)==0?glowLine:"93a9a7",x,y,z,2.63f,.073f,2.26f);
            Block(gilt,x,1.1f+h,z,1.9f,.32f,1.65f);
        }
        // Sculptural ginkgo canopy. A fan is split at its central notch, with radial veins.
        for(int i=0;i<8;i++){
            float x=42+i%4*5.8f,z=i<4?-4.3f:4.3f;
            Tube(b,gilt,Hall(x,1,z),Hall(x,4.48f,z),.196f,9);
            for(int k=0;k<12;k++){
                float t=k*2.4f+i*.54f;
                var f=XZ(Mathf.Sin(t),Mathf.Cos(t));
                float len=2.28f-.13f*k;
                var joint=Hall(x,3.5f+k*.12f,z);
                var leaf=joint+f*len+up*(1.09f+k*.24f);
                Tube(b,gilt,joint,leaf,.054f,5);
                Vector3 Tip(int m){
                    float u=m*.15f;
                    return leaf+Right(f)*(1.55f*Mathf.Sin(u))+(f*.74f+up)*(1.66f*Mathf.Cos(u)*(m==0?.82f:1));
                }
                for(int m=-6;m<6;m++){
                    var p=Tip(m);var q=Tip(m+1);
                    TwoFaces(b,m%3==0?"ec9929":k%2==0?"ffcd64":"e1a546",leaf,p,q,leaf);
                    if(m%3==0)Tube(b,gilt,leaf,p,.018f,4);
                }
            }
        }
    }
}
