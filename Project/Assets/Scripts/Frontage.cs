using UnityEngine;
public partial class Chengdu {
    // Seed variation with the building centre so streaming a tile twice preserves the facade.
    void Frontage(Batch b, Vector3 site,float w,float d,float h,float yaw){
        var rng=new System.Random(Mathf.RoundToInt(site.x*79+site.z*107));
        bool hero=site.sqrMagnitude<110*110;
        var warm=rng.Next(0,2)==1;
        for(int side=0;side<4;side++){
            float angle=yaw+side*90;
            var q=Q(angle);
            float span=side%2==0?w:d,depth=(side%2==0?d:w)*.5f;
            void Box(string id,float x,float y,float z,float width,float height,float length){
                var c=site+q*P(x,y,depth+z);
                if(length<.16f){
                    // Flat panes sit just forward of the wall. Avoid drawing
                    // five hidden faces of each window and thin mullion.
                    var r=q*Vector3.right*(width*.5f);var u=Vector3.up*(height*.5f);
                    c+=q*Vector3.forward*(length*.5f);
                    b.Face(id,c-r-u,c+r-u,c+r+u,c-r+u);
                }else b.Box(id,c,P(width,height,length),angle);
            }
            int bays=Mathf.Clamp(Mathf.FloorToInt(span/3.2f),2,16);
            float step=span/bays;
            for(int i=0;i<bays;i++){
                float x=-span/2+(i+.5f)*step;
                bool corner=i==0||i==bays-1;
                Box(corner?"706154":"978672",x-step*.48f,h*.5f,.34f,corner?.46f:.22f,h,.33f);
                if(hero||side%2==0||span>10){
                    for(float y=5.25f;y<h-.96f;y+=3.25f){
                        int variation=rng.Next(9);
                        string pane=variation<2?"33414a":variation<6?"567080":variation==6?"756c5e":variation==7?"869297":"46616f";
                        float z=hero?.32f:.21f;
                        Box(pane,x,y,z,step*.78f,1.81f,.12f);
                        Box("343e43",x+.24f,y,z+.07f,.072f,1.84f,.046f);
                        Box(warm?"cfbba3":"b1b5b4",x,y-.96f,z+.06f,step*.88f,.13f,.38f);
                        if(hero){
                            Box("374451",x,y+.46f,z+.074f,step*.77f,.056f,.052f);
                            if(variation<4)Box(variation<2?"9c907e":"84979e",x-step*.24f,y,z+.068f,step*.244f,1.76f,.03f);
                            if(variation==5){
                                Box("917361",x-.34f,y-.67f,1.18f,1.21f,.31f,.34f);
                                Box("486338",x-.34f,y-.39f,1.18f,1.23f,.37f,.37f);
                            }
                        }
                    }
                }
                if(h>6){
                    Box("253d47",x,1.51f,.796f,step*.9f,2.76f,.1f);
                    Box("374451",x,2.31f,.88f,step*.9f,.073f,.08f);
                    if(i%3==1){
                        Box("33414a",x,1.15f,.908f,step*.67f,2.22f,.07f);
                        for(int j=-1;j<=1;j+=2){
                            Box("dbccae",x+j*.097f,1.08f,.995f,.026f,.54f,.064f);
                            Box("93836d",x+j*step*.327f,1.13f,.96f,.055f,2.26f,.07f);
                        }
                        Box("9a9d97",x,.094f,1.11f,step*.74f,.188f,.63f);
                    }
                    Box("93836d",x,1.56f,.88f,.091f,2.91f,.074f);
                    Box("978672",x-step*.47f,1.57f,.79f,.24f,3.1f,.51f);
                    if(i%3!=0)Box(warm?"765642":"355354",x,2.77f,1.08f,step*.91f,.34f,1.33f);
                    Box("eed29a",x,2.59f,1.46f,step*.76f,.028f,.07f);
                }
            }
            if(hero){
                Box("48535c",0,3.62f,.89f,span,.21f,.33f);
                for(int j=0;j<bays;j+=3){
                    float x=-span/2+(j+.5f)*step;
                    Box("706154",x,h+.82f,.22f,step,.25f,.87f);
                    for(int k=-1;k<=1;k+=2)Box("93836d",x+k*step*.39f,h+.27f,.34f,.13f,1.04f,.23f);
                }
            }
            Box("776558",0,h-.71f,.4f,span+.56f,.37f,.84f);
            Box("d9ccba",0,h+.46f,.16f,span+.5f,.63f,.36f);
        }
    }
    void Planting(Batch b,Vector3 p,Vector3 along,int count,float scale){
        var seed=new System.Random(Mathf.RoundToInt(p.x*42+p.z*357));
        float R()=>(float)seed.NextDouble();
        var r=Right(along);
        for(int i=0;i<count;i++){
            var stem=p+along*i*.126f+r*(R()-.5f)*.86f;
            for(int leaf=0;leaf<9;leaf++){
                var f=Q(leaf*137+R()*16)*Vector3.forward;
                var mid=stem+(f*.135f+Vector3.up*(.22f+.16f*R()))*scale;
                var tip=mid+f*.211f*scale+Vector3.up*(R()-.44f)*.23f;
                var axis=Right(f)*scale*.045f;
                string tone=leaf%3==0?"738843":leaf%3==1?"495f34":"94a751";
                b.Face(tone,stem,mid+axis,tip,mid-axis);b.Face(tone,stem,mid-axis,tip,mid+axis);
                if(leaf==1&&i%2==0){
                    var center=mid+Vector3.up*.14f;
                    for(int a=0;a<5;a++){
                        var v=Q(a*72)*f*.065f;
                        b.Face(i%4==0?"f0c5c4":"c99094",center,center+v+axis,center+v*1.6f+Vector3.up*.053f,center+v-axis);
                    }
                }
            }
        }
    }
    // Inferred landscape on the two sides of the entrance, outside the lanes.
    void Garden(Batch b){
        var detail=b.Trim(XZ(-80,0));
        var rng=new System.Random(812);
        float R()=>(float)rng.NextDouble();
        for(int a=-1;a<=1;a+=2){
            for(int j=0;j<8;j++){
                float z=a*(6.22f+1.15f*j);
                detail.Box("c9b898",P(-82,.539f,z),P(1.74f,.052f,1.13f));
                detail.Box("706154",P(-82.886f,.29f,z),P(.041f,.47f,1.125f));
            }
            for(int j=0;j<18;j++){
                var p=P(-82.42f+R()*.56f,.56f,a*(6.42f+.429f*j));
                for(int k=0;k<17;k++){
                    var f=Q(k*137.5f)*Vector3.forward;
                    var r=Right(f)*.017f;
                    var mid=p+Vector3.up*(.19f+.21f*R())+f*.092f;
                    var tip=mid+f*(.092f+.16f*R())+Vector3.up*(.12f+.15f*R());
                    string tone=k%3==0?"b3ac64":k%3==1?"78894a":"9ba450";
                    detail.Face(tone,p,mid-r,tip,mid+r);detail.Face(tone,p,mid+r,tip,mid-r);
                    if(k%5==0){
                        var end=tip+Vector3.up*.204f+f*.065f;
                        detail.Face("bf8983",tip,tip-r+Vector3.up*.085f,end,tip+r+Vector3.up*.096f);
                        detail.Face("bf8983",tip,tip+r+Vector3.up*.096f,end,tip-r+Vector3.up*.085f);
                    }
                }
            }
            // Metal fascia returns, shadow reveals, lights below the soffit.
            for(int i=0;i<9;i++){
                float z=a*(.39f+i*.81f);
                b.Box("695845",P(-79.158f,4.592f,z),P(.07f,.23f,.789f));
                b.Box("e5bf7dmetal",P(-79.205f,4.682f,z),P(.035f,.021f,.789f));
                if(i%2==0)b.Box("ffedbc!",P(-78.28f,3.96f,z),P(.14f,.023f,.14f));
            }
            for(int j=0;j<5;j++){
                float z=a*(18.62f+6.47f*j);
                Tree(b,XZ(-78.5f,z),.82f+R()*.26f);
                Planting(detail,P(-81,.13f,z),Vector3.forward*a,43,.88f);
            }
        }
    }
    void Court(Batch b){
        for(int a=-1;a<=1;a+=2){
            Planting(b,P(-82,.546f,6.48f*a),Vector3.forward*a,63,1.14f);
            Planting(b,P(-80,.98f,15.4f*a),Vector3.forward*a,147,1.44f);
            Planting(b,P(-63,.14f,6.29f*a),Vector3.right,421,1.23f);
            b.Box("8b7761",P(-76,4.23f,a*3.51f),P(6,.31f,7.06f));
            for(int j=-14;j<=14;j++)
                b.Box("604c40",P(-76+j*.189f,4.04f,a*3.49f),P(.084f,.12f,6.98f));
            for(int j=0;j<10;j++){
                float z=a*(6.6f+j*.84f);
                b.Box("776558",P(-80.952f,1.38f,z),P(.01f,2.12f,.013f));
            }
            for(int j=0;j<9;j++){
                float x=-63+j*6;
                b.Box("27333e",P(x,.42f,5.54f*a),P(.185f,.84f,.185f));
                b.Box("ffedbc!",P(x,.72f,5.54f*a),P(.193f,.121f,.193f));
            }
        }
        for(int a=-1;a<=1;a+=2){
            var q=Junction-Approach*54+Right(Approach)*a*7.66f;
            Planting(b.Section(q),q,Approach,221,1.28f);
        }
    }
}
