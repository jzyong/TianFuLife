using UnityEngine;

public partial class Chengdu {
    // Local design informed by the project's description of a shared courtyard
    // and broad balconies. Bay spacing, finishes and orientations are inferred.
    void GardenResidence(Batch b,Vector3 site,float width,int levels,float angle,string block,Transform parent){
        const float depth=17;
        float height=levels*3.25f;
        var home=new HomeTower(site,block,angle+(site.z>0?180:0),levels);
        homes.Add(home);
        BuildLandings(b,home,width,parent);
        var trim=b.Trim(site);
        var seed=new System.Random(Mathf.RoundToInt(site.x*251+site.z*439));
        void Mass(string mat,float x,float y,float z,float w,float h,float d)=>
            b.Box(mat,site+Q(angle)*P(x,y,z),P(w,h,d),angle);
        // Leave the lift shaft hollow all the way through each slab.
        void Shell(string material,float low,float top,float w,float d,bool lobby=false){
            float edge=lobby?3.72f:1.62f;
            float half=w*.5f;
            void Slab(float x,float z,float sx,float sz)=>
                b.Box(material,home.World(x,(low+top)*.5f,z),P(sx,top-low,sz),home.yaw);
            for(int k=-1;k<=1;k+=2)Slab(k*(half+edge)*.5f,0,half-edge,d);
            Slab(0,-(d*.5f+.45f)*.5f,edge*2,d*.5f-.45f);
            if(!lobby&&d>6)Slab(0,(d*.5f+2.63f)*.5f,edge*2,d*.5f-2.63f);
        }
        Shell("76695f",0,3.52f,width+.91f,depth+.91f,true);
        Shell("cbbba3",3.52f,3.8f,width+1.97f,depth+1.97f);
        Shell("b4a493",3.8f,height,width,depth);
        Shell("e2d6c2",height,height+.42f,width+1.46f,depth+1.46f);
        Shell("786e64",height+.42f,height+.7f,width+.22f,depth+.22f);
        Shell("b4a493",height+.7f,height+3.54f,width*.43f,5.32f);
        Mass("63564c",0,height+3.64f,0,width*.46f,.2f,6.6f);
        for(int side=0;side<4;side++){
            float yaw=angle+90*side;
            var q=Q(yaw);var normal=q*Vector3.forward;var across=q*Vector3.right;
            bool front=side%2==0;
            float span=front?width:depth,offset=(front?depth:width)*.5f;
            void Panel(Batch target,string colour,float x,float y,float z,float w,float h){
                var c=site+normal*(offset+z)+across*x+Vector3.up*y;
                var r=across*w*.5f;var u=Vector3.up*h*.5f;
                target.Face(colour,c-r-u,c+r-u,c+r+u,c-r+u);
            }
            void Relief(string id,float x,float y,float z,float w,float h,float d)=>
                b.Box(id,site+q*P(x,y,offset+z),P(w,h,d),yaw);
            bool lobbySide=side==(site.z>0?2:0);
            int bays=front?7:5;
            float step=(span-.96f)/bays;
            for(int j=0;j<=bays;j++){
                float x=step*(j-bays*.5f);
                bool corner=j==0||j==bays;
                Relief(corner?"e2d6c2":"cbbba3",x,(height+3.76f)*.5f,.17f,corner?.92f:.27f,height-3.76f,.45f);
                if(!lobbySide||Mathf.Abs(x)>3.72f)Relief("b4a493",x,1.76f,.54f,.45f,3.53f,.49f);
                if(j==bays)continue;
                x+=step*.5f;
                bool balcony=front&&(j==1||j==5||j==3);
                bool services=!front&&j==2;
                bool entry=front&&j==3;
                if(!lobbySide||Mathf.Abs(x)>5.7f){
                    Panel(b,"243542pane",x,1.77f,.47f,step-.48f,2.95f);
                    for(int k=-1;k<=1;k++)
                        Panel(trim,"93836d",x+k*step*.237f,1.74f,.49f,.071f,2.94f);
                    Panel(trim,"93836d",x,2.55f,.49f,step-.5f,.07f);
                    if(entry){
                        for(int k=-1;k<=1;k+=2){
                            Panel(trim,"f4daa9",x+k*.13f,1.17f,.53f,.054f,.77f);
                            Relief("ffedbc!",x+k*step*.44f,1.95f,.81f,.09f,1.1f,.09f);
                        }
                    }
                }
                else if(!entry){
                    float left=3.62f,rightEdge=step*1.5f-.16f;
                    float mx=Mathf.Sign(x)*.5f*(rightEdge+left);
                    Panel(b,"243542pane",mx,1.74f,.47f,rightEdge-left,2.95f);
                    Panel(trim,"93836d",mx,1.74f,.49f,.065f,2.95f);
                }
                if(balcony){
                    for(int sign=-1;sign<=1;sign+=2){
                        float jamb=x+step*.48f*sign;
                        Relief("76695f",jamb,(height+3.8f)*.5f,.59f,.146f,height-3.8f,1.11f);
                        Panel(trim,"cbbba3",jamb,(height+3.8f)*.5f,1.15f,.081f,height-3.8f);
                    }
                }
                if(services)Relief("76695f",x,(height+4)*.5f,.14f,step-.25f,height-4,.4f);
                for(int floor=1;floor<levels;floor++){
                    float y=3.83f+(floor-1)*3.25f;
                    if(services){
                        Panel(b,"3c4547",x,y+1.49f,.39f,step-.66f,1.67f);
                        for(int l=0;l<6;l++)Panel(trim,"93836d",x,y+.8f+l*.27f,.431f,step-.66f,.071f);
                        continue;
                    }
                    int v=seed.Next(12);
                    float h=balcony?2.64f:1.86f;
                    float w=step*(balcony?.91f:front?.76f:.68f);
                    float centre=y+(balcony?1.36f:1.52f);
                    string pane=v<3?"243542pane":v<7?"415663pane":v<10?"546876pane":"687682pane";
                    Panel(b,v==1?room:v==4?office:v==8||v==10?shade:pane,x,centre,.076f,w,h);
                    Panel(b,"343e43",x,centre,.105f,.078f,h);
                    Panel(trim,"343e43",x,centre+h*.26f,.12f,w,.075f);
                    if(v%3==0)Panel(trim,v==0?"b6a490":"859099",x-w*.331f,centre,.096f,w*.29f,h-.08f);
                    if(!balcony){
                        Relief("e2d6c2",x,centre-h*.5f-.051f,.155f,w+.26f,.122f,.42f);
                        Panel(trim,"76695f",x,centre+h*.5f+.038f,.086f,w+.22f,.086f);
                        continue;
                    }
                    Relief("e2d6c2",x,y-.03f,.57f,step+.11f,.21f,1.23f);
                    Relief("76695f",x,y+.121f,.6f,step,.092f,1.09f);
                    if(floor<=10||v%3==0){
                        Panel(b,"6290a1shopglass",x,y+.61f,1.07f,w,.88f);
                        Panel(b,"343e43",x,y+.185f,1.08f,w,.066f);
                        for(int sign=-1;sign<=1;sign+=2)
                            Panel(trim,"93836d",x+sign*w*.465f,centre,.145f,.064f,h);
                        Domestic(trim,site+q*P(x,y,offset),yaw,w,v,floor);
                    }else Relief("354951pane",x,y+.61f,1.07f,w,.84f,.105f);
                    // Alternate open and enclosed loggias independently of the light pattern.
                    if((floor*7+j*11+side+v)%5<2){
                        Panel(b,"6290a1shopglass",x,y+2.08f,1.053f,w,1.96f);
                        Panel(b,"343e43",x,y+2.84f,1.097f,w,.078f);
                        for(int bar=-1;bar<=1;bar++)
                            Panel(trim,"343e43",x+bar*w*.25f,y+2.089f,1.095f,.054f,1.98f);
                    }
                    Relief("343e43",x,y+1.096f,1.08f,w+.1f,.08f,.116f);
                    for(int k=-2;k<=2;k++)Panel(trim,"93836d",x+w*k*.246f,y+.61f,1.138f,.043f,.95f);
                    if(floor>10&&v<3&&v%3!=0){
                        Relief("876a55",x-w*.19f,y+1.09f,.88f,1.14f,.26f,.37f);
                        Relief("516936",x-w*.19f,y+1.32f,.88f,1.17f,.25f,.38f);
                    }
                }
            }
            for(int floor=5;floor<levels;floor+=7)
                Relief("cbbba3",0,3.56f+(floor-1)*3.25f,.205f,span+.36f,.18f,.53f);
            Relief("76695f",0,height-.3f,.22f,span+.34f,.38f,.56f);
        }
    }

    void HerbalCourt(Batch b){
        var trim=b.Trim(XZ(0,0));
        var rng=new System.Random(7612);
        float R()=>(float)rng.NextDouble();
        // Shrub islands between lobby spurs on the building side of the path.
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<10;j++){
                float x=-67+14*j;
                if(Mathf.Abs(x-38)<6||x< -60&&side<0)continue;
                bool spur=false;
                for(int k=0;k<(side>0?3:4);k++)
                    if(Mathf.Abs(x-(side>0?-47+k*51:-60+k*49))<8)spur=true;
                if(spur||side>0&&Mathf.Abs(x-teaCourt.x)<7)continue;
                var p=XZ(x,side*24.6f);
                Hedge(b,trim,p,Vector3.right,9.56f,1.29f,1.05f);
                Planting(trim,p+P(-4.72f,.01f,-side*1.27f),Vector3.right,73,1.37f);
            }
            for(int j=0;j<24;j++){
                float x=-69+j*6;
                trim.Strip("747b79",XZ(x,20*side-1.55f),XZ(x,20*side+1.55f),.022f,.061f);
            }
            for(int d=-1;d<=1;d+=2){
                float z=20*side+d*1.48f;
                b.Strip("93836d",XZ(-73,z),XZ(72,z),.137f,.062f);
            }
        }
        // Low beds leave the ramp, main paths, lobby spurs and cross-walk free.
        for(int k=-1;k<=1;k+=2){
            for(int j=0;j<12;j++){
                float x=-66+j*11.3f;
                if(Mathf.Abs(x-38)<7)continue;
                Vector3 centre=XZ(x,k*15.85f);
                float span=7.6f+R()*2.1f;
                Hedge(b,trim,centre,Vector3.right,span,.92f,.63f+R()*.34f);
                b.Box("93836d",centre+P(0,.087f,k*1.36f),P(span,.174f,.136f));
                Planting(trim,centre+P(-span*.47f,.03f,k*1.07f),Vector3.right,(int)(span*7.2f),1.06f);
                for(int g=0;g<22;g++){
                    var root=centre+P((R()-.5f)*span,0,k*(.59f+.56f*R()));
                    float h=.39f+.62f*R();
                    for(int n=0;n<3;n++){
                        var stem=root+P(.13f*R(),0,.13f*R());
                        var top=stem+P(R()*.2f-.1f,h*R()*.4f+h*.69f,.13f*k);
                        var axis=Q(73*g+120*n)*Vector3.right;
                        var tip=top+Vector3.up*.17f;
                        trim.Spray("89a267spray",(stem+top)*.5f,axis*.29f,(top-stem)*.6f,Vector3.up);
                        var edge=axis*.036f;string col=j%3==1?"e5c785":"b48baf";
                        trim.Face(col,top,top+edge+Vector3.up*.08f,tip,top-edge+Vector3.up*.08f);
                        trim.Face(col,top,top-edge+Vector3.up*.08f,tip,top+edge+Vector3.up*.08f);
                    }
                }
            }
            for(int m=0;m<5;m++){
                float z=k*(17.8f+m*4.22f);
                Hedge(b,trim,XZ(-81.84f,z),Vector3.forward,4.28f,.95f,.73f+R()*.41f);
                Planting(trim,P(-83.03f,.06f,z-2.08f),Vector3.forward,32,1.42f);
            }
            // Granite returns, panel joints and copper reveals at the two name walls.
            for(int i=0;i<6;i++){
                float z=k*(6.78f+i*1.435f);
                trim.Box("333943",P(-80.957f,1.37f,z),P(.007f,2.39f,.016f));
                trim.Box("c4ad86",P(-80.968f,2.33f,z),P(.042f,.014f,1.422f));
            }
            for(int i=0;i<16;i++){
                float z=k*(6.96f+i*.46f);
                var p=P(-82.05f,.55f,z);
                for(int d=0;d<5;d++){
                    Vector3 direction=Q(72*d+13*i)*Vector3.forward;
                    trim.Spray(i%4==0?"b96547spray":"89a267spray",p+direction*.27f+Vector3.up*.29f,
                        Right(direction)*.35f,direction*.22f+Vector3.up*.35f,direction);
                }
            }
        }
    }
}
