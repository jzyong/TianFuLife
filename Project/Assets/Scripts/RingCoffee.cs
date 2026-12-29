using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    // Local x runs along the storefront, positive z points toward the SW stair.
    // The reported 45 m² sets the 9 by 5 m envelope, not a measured shop plan.
    static Vector3 CoffeePoint(float x,float y,float z){
        var axis=RingGateAxis(2);
        return RingCentre+axis*(74+x)+Right(axis)*(z-14)+Vector3.up*y;
    }
    const float CoffeeYaw=135;
    const string darkRoast="372c27",coffeeBronze="af7549metal",oat="e7d6b5",juniper="215149";
    IEnumerable<int> RingCoffee(Batch b){
        Vector3 V(float x,float y,float z)=>CoffeePoint(x,y,z);
        var p=V(0,0,-2.5f);
        if(b==null){
            Solid(p,9,5,CoffeeYaw);RecordBlock(p,9,5,4.2f,CoffeeYaw);
            Solid(V(0,0,.29f),5.8f,.58f,CoffeeYaw);
            for(int k=-1;k<=1;k+=2)RegisterLamp(V(k*2.04f,2.44f,.24f),6);
            RegisterLamp(V(0,2.71f,-2.75f),2);
        }else{
            var shell=b.Section(p);
            var trim=b.Trim(p);
            void Block(string col,float x,float y,float z,float w,float h,float d)=>
                shell.Box(col,V(x,y,z),P(w,h,d),CoffeeYaw);
            Block("a2a4a3slate",.6f,.004f,1.02f,13.8f,.052f,14.5f);
            Block(darkRoast,0,.15f,-2.5f,9,.3f,5);
            Block("8b5136wood",0,1.71f,-4.91f,9,3.32f,.18f);
            Block("bd9464wood",0,3.15f,-2.5f,9.04f,.2f,5.05f);
            Block("2d473f",0,1.68f,-4.75f,5.85f,2.68f,.17f);
            Block("74462dwood",0,.69f,-4.18f,6.08f,1.07f,1.18f);
            Block(oat,0,1.23f,-4.18f,6.23f,.08f,1.21f);
            for(int sign=-1;sign<=1;sign+=2){
                Block("4b3932",sign*3.71f,.69f,-2.5f,1.42f,1.09f,4.78f);
                Block(oat,sign*3.71f,1.25f,-2.5f,1.44f,.09f,4.79f);
                Block("34564c",sign*3.71f,.7f,-.085f,1.5f,1.1f,.18f);
                var glass="6290a1shopglass";
                TwoFaces(shell,glass,V(sign*4.46f,.29f,0),V(sign*4.46f,.29f,-4.85f),V(sign*4.46f,3.1f,-4.85f),V(sign*4.46f,3.1f,0));
                TwoFaces(shell,glass,V(sign*2.98f,1.26f,0),V(sign*4.46f,1.26f,0),V(sign*4.46f,3.1f,0),V(sign*2.98f,3.1f,0));
                for(int i=0;i<=5;i++)Block(darkRoast,sign*4.45f,1.65f,-.05f-i*.969f,.105f,2.9f,.103f);
                for(int i=0;i<10;i++)Block(coffeeBronze,sign*(3.09f+i*.14f),.69f,.025f,.048f,1.07f,.073f);
                Block(darkRoast,sign*2.94f,1.65f,-.05f,.17f,3,.18f);
                Block(bridgeAmber,sign*2.94f,1.67f,.05f,.037f,2.73f,.038f);
            }
            // Public face. Recessed toe kick, timber battens and a travertine bar.
            Block(darkRoast,0,.49f,.14f,5.8f,.94f,.66f);
            Block(juniper,0,.54f,.45f,5.82f,.72f,.092f);
            Block("d1bc9astone",0,.978f,.11f,5.83f,.112f,.96f);
            Block(seaAmber,0,.87f,.51f,5.81f,.047f,.054f);
            for(int i=-32;i<=32;i++)
                trim.Box("916247wood",V(i*.088f,.539f,.525f),P(.047f,.66f,.051f),CoffeeYaw);
            for(int i=-11;i<=11;i++)Block("74462dwood",i*.39f,3.001f,-2.32f,.054f,.138f,4.72f);
            for(int k=-2;k<=2;k++){
                float y=2.31f+.23f*(k%2);
                float x=k*1.18f;
                RailTube(trim,V(x,y,-.67f),V(x,3.12f,-.67f),.012f,darkRoast);
                RailTube(shell,V(x,y+.07f,-.67f),V(x,y+.18f,-.67f),.175f,coffeeBronze);
                RailTube(shell,V(x,y-.02f,-.67f),V(x,y+.09f,-.67f),.132f,bridgeWhite);
                Block(bridgeWhite,x,y,-.67f,.163f,.046f,.173f);
            }
            for(int k=0;k<3;k++){
                float h=1.44f+.497f*k;
                Block("bb9062wood",0,h,-4.46f,5.78f,.06f,.4f);
                Block(seaAmber,0,h-.046f,-4.34f,5.6f,.041f,.051f);
                for(int i=-10;i<=10;i++){
                    if(i%7==k)continue;
                    float x=i*.261f,height=.19f+.08f*Mathf.Sin(i*.57f+k);
                    string tint=(i+k)%4==1?"bc663a":i%3==0?"83a4a2":oat;
                    trim.Box(tint,V(x,h+.028f+.5f*height,-4.45f),P(.17f,height,.152f),CoffeeYaw);
                    trim.Box(darkRoast,V(x,h+.042f+height,-4.45f),P(.18f,.03f,.162f),CoffeeYaw);
                }
            }
            yield return 0;
            // Two independent taps above the serving tray.
            Block("243340metal",0,1.25f,.124f,.508f,.409f,.13f);
            Block("215149",0,1.45f,.245f,.561f,.102f,.32f);
            Block(coffeeBronze,0,1.466f,.41f,.578f,.028f,.028f);
            Block(bridgeAmber,0,1.383f,.253f,.466f,.012f,.053f);
            for(int j=0;j<2;j++){
                float x=CupX(j);
                RailTube(trim,V(x,1.353f,.32f),V(x,1.414f,.32f),.027f,"ced3d7metal");
                Block("b58c50metal",x,1.513f,.252f,.076f,.03f,.11f);
                for(int i=0;i<4;i++){
                    float u=(j==0?-1:1)*(.8f+i*.19f);
                    RailTube(trim,V(u,1.04f,0),V(u,1.232f+.083f*(i%3),0),.078f,oat);
                    RailTube(trim,V(u,1.117f,0),V(u,1.184f,0),.08f,juniper);
                }
            }
            // Rounded, projecting cornice with an amber reveal under a coral fascia.
            void Lip(float w,float d,float radius,float bottom,float top,string col){
                Vector3 At(int index,float y){
                    int quarter=index/9%4;
                    float a=quarter*Mathf.PI*.5f+index%9*Mathf.PI/16;
                    return V((quarter==0||quarter==3?w-radius:radius-w)+radius*Mathf.Cos(a),y,
                        -1.74f+(quarter<2?d-radius:radius-d)+radius*Mathf.Sin(a));
                }
                var topMid=V(0,top,-1.74f);var underside=V(0,bottom,-1.74f);
                for(int i=0;i<36;i++){
                    var a=At(i,top);var c=At(i+1,top);var x=At(i,bottom);var z=At(i+1,bottom);
                    shell.Face(col,x,z,c,a);
                    shell.Face(col,a,c,topMid,topMid);
                    shell.Face(col,z,x,underside,underside);
                }
            }
            Lip(5.39f,3.88f,1.55f,3.135f,3.31f,"ba8558wood");
            Lip(5.43f,3.924f,1.59f,3.31f,3.38f,bridgeAmber);
            Lip(5.48f,3.97f,1.61f,3.38f,4.09f,"9b3728Ring");
            Lip(5.52f,4,1.64f,4.09f,4.21f,"e3d9ca");
            Block("484541",0,4.29f,-3.23f,5.27f,.18f,1.47f);
            for(int i=0;i<3;i++)Block("8f918c",i*1.6f-1.6f,4.6f,-3.23f,1.22f,.56f,.96f);
            CoffeeLetters(shell);
        }
        yield return 0;
        for(int i=0;i<3;i++){
            var at=V(-4.74f+i*4.38f,0,-7.34f);
            Tree(b,at,1.16f+.16f*i);
        }
        for(int sign=-1;sign<=1;sign+=2){
            var edge=V(sign*5.89f,0,-2.08f);
            if(b==null){
                var rim=new Hull(edge,CoffeeYaw,.63f,3.5f);walkOnly.Add(rim);lowFurniture.Add(rim);
            }else{
                b.Box("ad9f88",edge+Vector3.up*.22f,P(1.26f,.44f,7),CoffeeYaw);
                var detail=b.Trim(edge);
                Hedge(b,detail,edge+Vector3.up*.42f,Right(RingGateAxis(2)),6.8f,.57f,.56f);
                FlowerDrift(detail,edge+Vector3.up*.91f,Right(RingGateAxis(2)),6.59f);
            }
        }
    }
    static void CoffeeLetters(Batch b){
        // A custom C A F E wordmark. The steam rises from a cup beside it.
        Vector3 V(float x,float y)=>CoffeePoint(x,3.725f+y,2.267f);
        void Line(float a,float y,float u,float h)=>RailTube(b,V(a,y),V(u,h),.031f,bridgeWhite);
        Line(-.49f,.21f,-.8f,.21f);Line(-.8f,.21f,-.8f,-.21f);Line(-.8f,-.21f,-.49f,-.21f);
        Line(-.26f,-.21f,-.08f,.21f);Line(-.08f,.21f,.10f,-.21f);Line(-.18f,-.058f,.022f,-.058f);
        for(int i=0;i<=1;i++){
            float a=.35f+i*.55f;
            Line(a,.21f,a,-.21f);Line(a,.21f,a+.31f,.21f);Line(a,0,a+.245f,0);
            if(i==1)Line(a,-.21f,a+.31f,-.21f);
        }
        Line(-1.53f,.046f,-1.08f,.046f);Line(-1.53f,.046f,-1.46f,-.19f);
        Line(-1.46f,-.19f,-1.18f,-.19f);Line(-1.18f,-.19f,-1.08f,.046f);
        Line(-1.41f,.14f,-1.39f,.245f);Line(-1.25f,.14f,-1.23f,.245f);
    }
}
