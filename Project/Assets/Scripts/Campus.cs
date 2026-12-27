using UnityEngine;

public partial class Chengdu {
    // The parcel is mapped. Wing positions, levels, colours and the field are inferred.
    // Instantiate the parcel once in the streaming tile containing its centre.
    string[][] school;
    void SchoolBlock(Batch b){
        var ring=schoolLot??SchoolFence();
        if(b==null){
            schoolLot=ring;
            var along=(ring[2]-ring[1]).normalized;
            schoolWalk=ring[1]+along*SchoolSign+Right(along)*3.03f;
        }
        for(int j=1;j<ring.Length;j++)SchoolEdge(b,ring[j-1],ring[j],j);
        int gross=0;
        for(int i=1;i<school.Length;i++){
            var row=school[i];var p=Point(row[1]);int w=int.Parse(row[2]),d=int.Parse(row[3]),floors=int.Parse(row[4]);
            gross+=w*d*floors;
            if(b==null){
                Solid(p,w+.94f,d+1.3f);
                mapBlocks.Add(new Hull(p,0,w*.5f,d*.5f));
                continue;
            }
            bool hall=i==5,books=i==4;float pitch=hall?5.1f:3.9f;
            float h=floors*pitch;
            void Block(string id,float x,float y,float z,float width,float height,float depth)=>b.Box(id,p+P(x,y,z),P(width,height,depth));
            Block("d2c6ae",0,h*.5f,0,w,h,d);
            Block("9a9d97",0,h+.21f,0,w+.68f,.42f,d+.84f);
            Block("53616a",0,h+.45f,0,w-1,.12f,d-1);
            Block("cab99d",w*.29f,h+1,0,6,1.9f,5);
            Block("e3dfd3",w*.29f,h+2,0,6.34f,.18f,5.36f);
            for(int j=0;j<(hall?6:3);j++){
                float x=-w*.38f+j*2.55f;
                Block("8f9698",x,h+.85f,-2,1.8f,1,1.4f);
                Block("45515b",x,h+1.36f,-2,1.42f,.05f,.95f);
            }
            if(books||hall){
                for(int j=0;j<6;j++){
                    Block("567080",-4+j*2,h+.65f,1,1.89f,.38f,5);
                    Block("e8dfce",-4.96f+j*2,h+.76f,1,.11f,.25f,5.3f);
                }
            }
            for(int side=-1;side<=1;side+=2){
                SchoolReturn(b,p,side,w,d,floors,pitch,hall,books);
                int bays=Mathf.RoundToInt(w/4f);float step=(w-2f)/bays;
                float z=side*d*.5f;
                Block("b56443",side*(w/2f-.94f),h*.5f,0,2,h+.6f,d+.51f);
                for(int j=0;j<floors;j++){
                    float y=pitch*(j+.5f);
                    Block("e8dfce",0,y+pitch*.46f,z,w+.56f,.34f,1.81f);
                    for(int k=0;k<bays;k++){
                        float x=step*(k+.5f-bays*.5f);
                        string pane=books||hall?"3e5663pane":(j*7+k)%5==0?"635d53pane":"263d49pane";
                        Block(pane,x,y,z+side*.06f,step-.41f,pitch-.94f,.12f);
                        Block("d8d9d5",x,y,z+side*.15f,.062f,pitch-.94f,.08f);
                        Block("45515b",x,y+.61f,z+side*.16f,step-.41f,.082f,.06f);
                        Block(books?"ab6949":"eee4d6",x-step*.5f,y,z+side*.28f,.22f,pitch,.61f);
                        if(hall)Block("b56443",x+.58f,y,z+side*.33f,.14f,pitch,.68f);
                        if(!books&&!hall){
                            Block("e1dacb",x,y-.91f,z+side*.62f,step,.15f,.09f);
                            Block((j+k)%3==0?"d58d58":"467775",x,y-1.37f,z+side*.51f,step-.25f,.73f,.14f);
                        }
                    }
                }
            }
        }
        if(b==null)Debug.Log("AUDIT campus "+(gross==21112&&ring.Length==9)+" gross "+gross);
        for(int side=-1;side<=1;side+=2){
            var path=XZ(-313+side*3.4f,25);
            for(int j=0;j<12;j++)Tree(b,path+Vector3.forward*j*7.1f,.68f+.08f*Mathf.Sin(j));
        }
        for(int i=0;i<15;i++)Tree(b,XZ(-374+i*7.1f,136),.64f+.13f*Mathf.Cos(i));
        SchoolGarden(b);
        if(b==null)return;
        var field=XZ(-346,71);
        b.Strip("41745fepdm",field-Vector3.forward*18,field+Vector3.forward*18,40,.024f);
        for(int side=-1;side<=1;side+=2){
            var end=field+Vector3.forward*(18*side)+Vector3.up*.024f;
            for(int j=0;j<36;j++){
                float a=j*Mathf.PI/36;
                var d1=XZ(Mathf.Cos(a),side*Mathf.Sin(a));
                var d2=XZ(Mathf.Cos(a+Mathf.PI/36),side*Mathf.Sin(a+Mathf.PI/36));
                var u=end+d1*20;var v=end+d2*20;
                if(side<0)b.Face("41745fepdm",end,u,v,end);else b.Face("41745fepdm",end,v,u,end);
                b.Strip("ad5a49epdm",end+d1*22.7f,end+d2*22.7f,5.4f,.001f);
                for(float r=20;r<25.5f;r+=1.35f)b.Strip("eee6d6",end+d1*r,end+d2*r,.09f,.006f);
            }
            b.Strip("ad5a49epdm",field+XZ(22.7f*side,-18),field+XZ(22.7f*side,18),5.4f,.025f);
            for(float r=20;r<25.5f;r+=1.35f)b.Strip("eee6d6",field+XZ(r*side,-18),field+XZ(r*side,18),.09f,.03f);
            b.Strip("eee6d6",field+XZ(15*side,-28),field+XZ(15*side,28),.13f,.035f);
            b.Strip("eee6d6",field+XZ(-15,28*side),field+XZ(15,28*side),.13f,.035f);
        }
        for(int j=0;j<48;j++){
            float a=j*Mathf.PI/24;
            b.Strip("eee6d6",field+Q(a*Mathf.Rad2Deg)*Vector3.forward*5,
                field+Q((j+1)*7.5f)*Vector3.forward*5,.12f,.036f);
        }
        for(int side=-1;side<=1;side+=2){
            var end=field+XZ(0,side*28);
            var box=end-XZ(0,side*7);
            b.Strip("eee6d6",box-XZ(8,0),box+XZ(8,0),.13f,.035f);
            for(int k=-1;k<=1;k+=2){
                b.Strip("eee6d6",end+XZ(8*k,0),box+XZ(8*k,0),.13f,.035f);
                b.Box("eee6d6",end+P(2.65f*k,1.06f,0),P(.11f,2.12f,.11f));
            }
            b.Box("eee6d6",end+Vector3.up*2.12f,P(5.4f,.11f,.11f));
        }
        b.Strip("eee6d6",field-XZ(15,0),field+XZ(15,0),.13f,.035f);
    }
    // Deep returns on the previously blank end walls. Hall fins span both
    // levels, while classroom screens break at each stair landing.
    void SchoolReturn(Batch b,Vector3 p,int side,int width,int depth,int floors,float pitch,bool hall,bool books){
        float h=pitch*floors;
        var at=p+Vector3.right*(side*width*.5f);
        var front=b.Front(at);var trim=b.Trim(at);
        void Bay(Batch batch,string id,float z,float y,float outwards,float w,float height,float thickness)=>
            batch.Box(id,at+P(side*outwards,y,z),P(thickness,height,w));
        Bay(b,"5d6262",0,.42f,.1f,depth+.69f,.84f,.38f);
        Bay(b,"e6e0d3",0,h+.35f,.26f,depth+.92f,.61f,.94f);
        float span=depth*(hall?.77f:books?.79f:.66f),offset=hall?0:side*1.36f;
        int count=hall?13:books?7:5;
        float step=span/count;
        for(int i=0;i<floors;i++){
            float y=pitch*(i+.5f);
            Bay(front,"344448",offset,y,.105f,span+.12f,pitch-.21f,.08f);
            for(int j=0;j<count;j++){
                float z=offset-span*.5f+(j+.5f)*step;
                Bay(front,(i+j*3)%7==1?"555e62pane":"263d49pane",z,y+.13f,.18f,step-.08f,pitch-.72f,.08f);
                Bay(trim,"738289",z,y+pitch*.23f,.253f,step,.067f,.089f);
            }
            if(!hall)Bay(b,"e6e0d3",offset,y-pitch*.46f,.36f,span+.68f,.29f,.96f);
        }
        for(int j=0;j<=count;j++){
            float z=offset-span*.5f+j*step;
            Bay(b,j==0||j==count?"e6e0d3":hall?"bb6942":"e4d6be",z,h*.5f,.4f,.205f,h,.73f);
            Bay(trim,"f1e4d2",z,h*.5f,.784f,.208f,h,.045f);
        }
        if(!hall){
            float z=-side*depth*.385f;
            for(int i=1;i<=floors;i++){
                for(int j=0;j<4;j++)Bay(front,"293e49pane",z+(j-1.5f)*.66f,i*pitch-1.88f,.09f,.39f,2.08f,.12f);
                Bay(front,"e6e0d3",z,i*pitch-2.99f,.2f,3.07f,.18f,.42f);
            }
        }
    }

    void SchoolGarden(Batch b){
        for(int i=0;i<3;i++){
            float z=25+i*29.6f;
            for(int j=0;j<6;j++){
                var p=XZ(-301+j*9.6f,z-2.72f);
                // Leave the hall corner, stair landings and cross-path clear.
                if(i==0&&j==5||i==2&&j>=4)continue;
                Tree(b,p,.73f+.11f*Mathf.Cos(3*i+j));
                if(b==null)continue;
                b.Box("e6e0d3",p+P(0,.22f,0),P(7.8f,.44f,1.96f));
                Hedge(b,b.Trim(p),p+P(0,.38f,0),Vector3.right,7.4f,.86f,.56f);
            }
            if(b==null)continue;
            var a=XZ(-316,z);var end=XZ(-242,z);
            b.Strip("a2a4a3slate",a,end,3.37f,.043f);
            for(int side=-1;side<=1;side+=2){
                var v=XZ(0,1.75f*side);
                b.Strip("636d71",a+v,end+v,.18f,.045f);
            }
        }
        for(int j=0;j<8;j++)Tree(b,XZ(-374,49+j*9),.73f+.12f*Mathf.Sin(j));
        for(int j=0;j<4;j++)Tree(b,XZ(-329,4+j*7),.69f+.09f*Mathf.Sin(j));
        for(int j=0;j<7;j++)Tree(b,XZ(-235+j*5.56f,33+j*7.28f),.84f+.14f*Mathf.Sin(j));
        if(b==null)return;
        b.Strip("a2a4a3slate",XZ(-313,18),XZ(-313,118),5.1f,.035f);
        b.Strip("a2a4a3slate",XZ(-341,9),XZ(-322,25),5.4f,.039f);
        b.Strip("a2a4a3slate",XZ(-322,25),XZ(-314,25),5.4f,.04f);
        // Covered pedestrian link between teaching wings and library.
        foreach(var gap in new[]{(48,62),(78,91),(107,117)}){
            float length=gap.Item2-gap.Item1;
            var roof=XZ(-295,gap.Item1+length*.5f);
            b.Box("e6e0d3",roof+P(0,3.61f,0),P(4.96f,.32f,length));
            b.Box("5d6262",roof+P(0,3.82f,0),P(4.74f,.125f,length));
            for(int side=-1;side<=1;side+=2){
                var e=roof+P(2*side,0,0);
                b.Box("935635wood",e+P(0,3.28f,0),P(.34f,.4f,length));
                for(int j=0;j<3;j++){
                    var p=e+P(0,0,(j-1)*(length*.5f-1.42f));
                    b.Box("e6e0d3",p+P(0,1.58f,0),P(.31f,3.16f,.36f));
                    b.Box("5d6262",p+P(0,.38f,0),P(.4f,.76f,.45f));
                }
            }
        }
    }
}
