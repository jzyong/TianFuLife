using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public partial class Chengdu {
    // Keep one ring for rendering, map fill and contact. In particular, never
    // put the bounding box of an L-shaped wing across its courtyard.
    sealed class EastHouse {
        public Vector3[] ring;
        public int[] roof;
        public int floors,zone,id;
        public float height=>floors*3.06f+.59f;
    }
    readonly Dictionary<string,EastHouse> eastHomes=new();
    readonly Grid eastWalls=new();
    const string recess="2c3943pane",mullion="414b50",plinth="746457",clay="875044",coping="d9d5c6";
    void ReadFubin(HashSet<string> replaced){
        foreach(var row in Rows("Fubin")){
            if(row[0]=="Fubin"){
                quayLine=row[1].Split(';').Select(Point).ToArray();
                MakeQuay();
                GetTile(quayLine[3]).blocks.Add(row);continue;
            }
            if(row[0]=="East"){
                var house=new EastHouse{ring=row[3].Split(';').Select(Point).ToArray(),floors=int.Parse(row[2]),
                    zone=int.Parse(row[4]),roof=row[5].Split(',').Select(int.Parse).ToArray(),id=int.Parse(row[6])};
                eastHomes.Add(row[1],house);replaced.Add(row[1]);
            }
            GetTile(Point(row[1])).blocks.Add(row);
        }
    }
    IEnumerable<int> EastWing(Batch b,EastHouse house){
        var ring=house.ring;float h=house.height;
        Vector3 up=Vector3.up;
        int seed=house.id%127;
        bool garden=house.zone==1;
        string skin=garden?(seed%3==0?"d9c6a4":"dfded4"):"d5d0c4";
        string accent=garden?(seed%4==0?"a28b70":clay):"6b7476";
        if(b==null){
            var bounds=new Bounds(ring[0],Vector3.zero);
            foreach(var p in ring)bounds.Encapsulate(p);
            // The background LOD only sees a small silhouette. Keep its box
            // off the local map, which paints the detailed triangles instead.
            RecordBlock(bounds.center,bounds.size.x*.69f,bounds.size.z*.69f,h,0,map:false);
            for(int i=1;i<ring.Length;i++){
                var d=ring[i]-ring[i-1];
                var wall=new Hull(ring[i]-d*.5f,Yaw(d),.27f,d.magnitude*.5f+.14f);
                solids.Add(wall);eastWalls.Add(wall);
            }
            yield break;
        }
        var triangles=house.roof;
        for(int j=0;j<triangles.Length;j+=3){
            var r=ring[triangles[j+2]]+up*h;
            b.Face("707579",ring[triangles[j]]+up*h,ring[triangles[j+1]]+up*h,r,r);
        }
        if(garden&&ring.Length==5){
            // A continuous hip, with ridge parallel to the long facade.
            int k=(ring[1]-ring[0]).sqrMagnitude>(ring[2]-ring[1]).sqrMagnitude?0:1;
            var a=ring[k]+up*h;var c=ring[(k+1)%4]+up*h;
            var d=ring[(k+2)%4]+up*h;var e=ring[(k+3)%4]+up*h;
            var rise=up*(1.62f+.18f*(seed%4));
            var l=Vector3.Lerp((a+e)*.5f,(c+d)*.5f,.22f)+rise;
            var r=Vector3.Lerp((a+e)*.5f,(c+d)*.5f,.78f)+rise;
            string roof=seed%3==0?"634944":"4a5051";
            b.Face(roof,a,c,r,l);b.Face(roof,c,d,r,r);
            b.Face(roof,d,e,l,r);b.Face(roof,e,a,l,l);
            RailTube(b,l,r,.103f,mullion);
            b.Box("a2a4a3slate",l-up*.36f,P(1.15f,1.98f,1.25f),Yaw(r-l));
            b.Box(mullion,l+up*.67f,P(1.41f,.16f,1.51f),Yaw(r-l));
        }
        for(int j=1;j<ring.Length;j++){
            var delta=ring[j]-ring[j-1];var dir=delta.normalized;
            var n=-Right(dir);float yaw=Yaw(dir),width=delta.magnitude;
            var mid=ring[j]-delta*.5f;
            var near=b.Trim(mid);var secondary=b.Front(mid);
            Vector3 V(float x,float y,float z)=>mid+dir*x+up*y+n*z;
            void Panel(Batch layer,string c,float x,float y,float z,float w,float height){
                var p=V(x,y,z);var f=dir*(w*.5f);var u=up*(height*.5f);
                layer.Face(c,p-f-u,p+f-u,p+f+u,p-f+u);
            }
            void Block(Batch layer,string c,float x,float y,float z,float w,float sy,float depth)=>
                layer.Box(c,V(x,y,z),P(depth,sy,w),yaw);
            Panel(b,skin,0,h*.5f,0,width,h);
            Panel(b,plinth,0,.32f,.018f,width,.64f);
            Block(b,coping,0,h-.18f,.12f,width+.18f,.39f,.46f);
            Block(b,mullion,0,h-.44f,.06f,width+.15f,.105f,.23f);
            if(!garden)Block(b,"9a9d97",0,h+.31f,.04f,width,.64f,.24f);
            if(width<2.7f)continue;
            int bays=Mathf.Max(1,Mathf.RoundToInt(width/3.57f));
            float pitch=width/bays;
            for(int u=0;u<bays;u++){
                float x=pitch*(u+.5f)-width*.5f;
                bool stair=bays>=4&&u%6==2;
                bool balcony=bays>=4&&!stair&&(u==0||u==bays-1||u%6==3);
                if(stair||balcony){
                    Panel(b,accent,x,h*.5f,.031f,pitch*.94f,h-.87f);
                    Block(secondary,coping,x-pitch*.45f,h*.5f,.12f,.13f,h-.88f,.26f);
                }
                for(int row=0;row<house.floors;row++){
                    uint hash=unchecked((uint)(seed+u*97+row*31+j*521)*2654435761u);
                    hash^=hash>>16;
                    float y=1.87f+row*3.06f;
                    bool door=row==0&&(stair||bays==3&&u==1);
                    float w=pitch*(door?.62f:stair?.31f:balcony?.79f:.57f);
                    float height=door?2.53f:stair?2.2f:balcony?2.15f:1.64f;
                    if(door)y=1.27f;
                    string glass=hash%9<3?(hash%5==0?shade:room):hash%5==1?"53686fpane":recess;
                    Panel(b,glass,x,y,.058f,w,height);
                    Panel(secondary,mullion,x,y,.098f,.072f,height);
                    Panel(secondary,mullion,x,y+height*.28f,.097f,w,.07f);
                    if(door){
                        Block(b,plinth,x,y+1.49f,.292f,w+.52f,.24f,.78f);
                        Block(near,shade,x,y+1.36f,.25f,w*.53f,.07f,.16f);
                        Block(near,"9a9d97",x,.056f,.23f,w+.39f,.11f,.47f);
                        continue;
                    }
                    if(balcony){
                        float edge=y-height*.5f;
                        Block(b,coping,x,edge,.328f,pitch*.93f,.18f,.87f);
                        Panel(b,"43545cpane",x,edge+.55f,.734f,pitch*.87f,.82f);
                        Block(secondary,mullion,x,edge+1.015f,.75f,pitch*.91f,.072f,.09f);
                        for(int k=-2;k<=2;k++)Panel(near,mullion,x+k*pitch*.214f,edge+.56f,.761f,.045f,.92f);
                        for(int k=-1;k<=1;k+=2)Block(secondary,accent,x+k*pitch*.438f,edge+.52f,.376f,.093f,1.02f,.72f);
                        if(hash%5==0){
                            Block(near,clay,x-.45f,edge+1.05f,.62f,.88f,.214f,.22f);
                            near.Spray("89a267spray",V(x-.46f,edge+1.22f,.61f),dir*.51f,up*.29f,n);
                        }
                    }else{
                        Block(secondary,coping,x,y-height*.5f,.135f,w+.24f,.134f,.32f);
                        if(!stair&&hash%3==0){
                            Block(near,"9a9d97",x+w*.24f,y-1.2f,.205f,.84f,.42f,.36f);
                            for(int l=-1;l<=1;l++)Panel(near,mullion,x+w*.24f,y-1.2f+l*.083f,.393f,.69f,.038f);
                        }
                    }
                }
                if((u&7)==7)yield return 0;
            }
        }
    }
}
