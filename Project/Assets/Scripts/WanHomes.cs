using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    readonly List<Hull> wanWalls=new();
    // Reserve a kerb margin and shorten only the outer tongue of paving.
    // Test the runtime lane envelopes, including shifted and widened roads.
    float ApproachLength(Vector3 centre,float yaw){
        var forward=Q(yaw)*Vector3.forward;
        for(int i=21;i>=1;i--){
            float length=i*.2f;
            var middle=centre+forward*(12.76f+length*.5f);
            if(!roadSurface.Hits(new Hull(middle,yaw,2.55f,length*.5f+.32f)))return length;
        }
        return 0;
    }
    // Each building fits inside its offline 16 m envelope. Glazing sits
    // behind the front edge of the slab. Only the awning extends above the path.
    IEnumerable<int> WanBuilding(Batch b,string[] row){
        Vector3 p=Point(row[1]);
        float w=Parse(row[3]),d=Parse(row[4]),yaw=Parse(row[6]);
        int floors=int.Parse(row[5]);
        bool north=row[2]=="North",south=row[2]=="South",west=row[2]=="West";
        float pitch=north?3.1f:south?3.05f:3.15f;
        float entry=north?4.46f:3.86f,h=entry+(floors-1)*pitch;
        var q=Q(yaw);
        var shell=new Hull(p,yaw,w*.5f,d*.5f);
        if(b==null){
            wanWalls.Add(shell);solids.Add(shell);RecordBlock(p,w,d,h,yaw);
        }
        var trim=b?.Trim(p);
        int seed=Mathf.Abs(Mathf.RoundToInt(p.x*471+p.z*39));
        string stone=north?"dad2c2":south?"d6bfa1":west?"ded8ca":"c7bdae";
        string contrast=north?"786c62":south?"845e48":west?"887869":"625d57";
        string rim=north?"eee6da":south?"ecd8bc":"e8e4dc";
        const string frame="30393b",plinth="60554d";
        Vector3 At(float x,float y,float z)=>p+q*P(x,y,z);
        void Mass(string key,float x,float y,float z,float width,float height,float depth)=>
            b.Box(key,At(x,y,z),P(width,height,depth),yaw);

        // Street-level planting leaves a central walkway to both closed lobbies.
        for(int side=-1;side<=1;side+=2){
            for(int k=-1;k<=1;k+=2){
                var garden=At(k*w*.307f,0,side*10.37f);
                float length=w*.29f;
                var bed=new Hull(garden,yaw,length*.5f,.74f);
                if(roadSurface.Hits(bed)||StationCourt(garden))continue;
                if(b==null)solids.Add(bed);
                else{
                    b.Box("807666",garden+Vector3.up*.19f,P(length,.38f,1.48f),yaw);
                    b.Box("c4b9a9",garden+Vector3.up*.386f,P(length+.09f,.075f,1.55f),yaw);
                    Hedge(b,trim,garden+Vector3.up*.424f,q*Vector3.right,length-.2f,.7f,.76f);
                }
                Tree(b,garden+q*XZ(k*length*.26f,0),.87f+.09f*(seed%3));
            }
        }
        if(b==null)yield break;
        var front=b.Front(p);
        // Tree and obstacle registration above belongs to the streaming tile.
        b=b.Section(p);
        Mass(stone,0,h*.5f,0,w,h,d-2.54f);
        Mass(plinth,0,entry*.5f,0,w+.02f,entry,d-.06f);
        Mass(contrast,0,h+.06f,0,w+.42f,.38f,d+.48f);
        Mass(rim,0,h+.32f,0,w+.72f,.16f,d+.78f);
        Mass("79828a",0,h+.41f,0,w-.36f,.06f,d-.38f);
        // Lift overrun, service rooms, louvered screening and parapet.
        int cores=w>36?2:1;
        for(int k=0;k<cores;k++){
            float x=cores==1?0:(k==0?-1:1)*w*.204f;
            float top=north?2.65f:west?4.5f:south?2.1f:3.7f;
            Mass(contrast,x,h+.41f+top/2,1,6.25f,top,6.6f);
            Mass(stone,x,h+top+.38f,1,6.82f,.29f,7.26f);
            Mass("9a9d97",x-1.15f,h+top+.84f,1.34f,2.32f,.73f,3);
            for(int sign=-1;sign<=1;sign+=2)
                front.Pane(At(x,h+top*.57f+.22f,1+3.32f*sign),q*Vector3.right*(2.74f*sign),top*.73f,56);
        }
        yield return 0;
        for(int side=0;side<4;side++){
            float a=yaw+90*side;
            var rot=Q(a);
            bool broad=side%2==0;
            float span=broad?w:d-2.54f;
            float baseZ=broad?d*.5f-1.27f:w*.5f;
            var across=rot*Vector3.right;
            Vector3 Pt(float x,float y,float z)=>p+rot*P(x,y,baseZ+z);
            void Box(string key,float x,float y,float z,float sx,float sy,float sz,bool detail=false)=>
                (detail?trim:b).Box(key,Pt(x,y,z),P(sx,sy,sz),a);
            void Panel(string key,float x,float y,float z,float sx,float sy,bool detail=false){
                var m=Pt(x,y,z);var dx=across*(sx/2);var dy=Vector3.up*(sy/2);
                (detail?trim:front).Face(key,m-dx-dy,m+dx-dy,m+dx+dy,m-dx+dy);
            }
            // A ledge projects only a few centimetres. Its front strip
            // stays visible at all distances. The top, underside and end
            // caps use the close-detail range. The back is inside the wall.
            void Lip(string key,float x,float y,float z,float sx,float sy,float sz){
                var mid=Pt(x,y,z);var dx=across*(sx*.5f);
                var dz=rot*Vector3.forward*(sz*.5f);var dy=Vector3.up*(sy*.5f);
                var l=mid+dz-dx;var r=mid+dz+dx;
                var a=l-2*dz;var c=r-2*dz;
                front.Face(key,l-dy,r-dy,r+dy,l+dy);
                trim.Face(key,a+dy,l+dy,r+dy,c+dy);
                trim.Face(key,a-dy,c-dy,r-dy,l-dy);
                trim.Face(key,a-dy,l-dy,l+dy,a+dy);
                trim.Face(key,r-dy,c-dy,c+dy,r+dy);
            }
            void Glass(float x,float y,float z,float sx,float sy,int id)=>
                front.Pane(Pt(x,y,z),across*(sx*.5f),sy,id);
            float wall=broad?1.27f:0;
            Box(contrast,0,h+.67f,wall-.095f,span,.57f,.22f);
            Box(rim,0,h+.985f,wall-.095f,span+.18f,.092f,.4f);
            if(north){
                for(int j=0;j<7;j++)Box(contrast,0,h+1.1f+j*.16f,wall-.32f,span-.86f,.085f,.16f);
                for(float col=1;col<span;col+=2.56f)Box(frame,col-span/2,h+1.53f,wall-.43f,.07f,1.2f,.086f);
            }
            // Recessed entrance screen with brass door pulls and a stone portal.
            Box(rim,0,entry-.16f,wall,span+.4f,.24f,.82f);
            Box("423e3b",0,.26f,wall,span,.52f,.11f);
            if(broad){
                Box("a2a4a3slate",0,.017f,3.67f,span+.14f,.05f,5.07f);
                float approach=ApproachLength(p,a);
                if(approach>0)Box("a2a4a3slate",0,.018f,6.03f+approach*.5f,4.7f,.058f,approach);
                for(int k=-1;k<=1;k+=2){
                    Box(contrast,k*3.44f,1.76f,1.54f,.87f,3.52f,.62f);
                    Box(brassTrim,k*3.44f,1.84f,1.866f,.106f,2.32f,.043f,true);
                    Box(shade,k*3.44f,1.84f,1.902f,.054f,2.18f,.042f,true);
                    Box(frame,k*1.62f,1.52f,1.346f,.09f,3.04f,.12f);
                    Box(brassTrim,k*.14f,1.27f,1.45f,.048f,.87f,.086f,true);
                    float wing=span*.5f-4.4f;
                    int count=Mathf.Max(2,Mathf.RoundToInt(wing/3.62f));
                    for(int j=0;j<count;j++){
                        float x=k*(4.12f+(j+.5f)*wing/count);
                        Glass(x,1.84f,1.281f,wing/count-.49f,2.35f,(seed+side*3+j*7)%56);
                        Box("998576",x,.62f,1.34f,wing/count-.32f,.16f,.26f,true);
                    }
                }
                Glass(0,1.54f,1.31f,6.04f,3.08f,60);
                Box(frame,0,1.53f,1.346f,.05f,3.05f,.079f);
                Box(frame,0,3.26f,2.31f,8.38f,.29f,3.5f);
                Box(brassTrim,0,3.27f,4.074f,8.39f,.092f,.045f);
                for(int j=0;j<6;j++)Box("815b40wood",0,3.087f,1.66f+j*.395f,6.66f,.06f,.34f,true);
                Box(room,0,3.06f,3.63f,5.87f,.046f,.068f);
                Box("9a9d97",0,.063f,1.83f,6.02f,.066f,1.08f);
            }else{
                for(int k=-1;k<=1;k+=2)Glass(k*3.45f,1.87f,.025f,3.2f,2.08f,58);
            }
            int bays=broad?(span>34?10:8):4;
            float step=span/bays;
            for(int k=0;k<bays;k++){
                float x=step*(k+.5f)-span*.5f;
                int edge=Mathf.Min(k,bays-1-k);
                bool core=broad&&edge==bays/2-1;
                bool gallery=broad&&(north?edge<3:edge==1||edge==2);
                float mid=entry+(h-entry)*.5f;
                if(!broad&&edge==1){
                    Box(contrast,x,mid,.08f,step-.02f,h-entry,.16f);
                    if(k==1)Box(stone,x+step*.38f,mid,.19f,.38f,h-entry,.21f);
                }
                if(core){
                    Box(contrast,x,mid,.39f,step-.009f,h-entry,.78f);
                    Box(rim,x+Mathf.Sign(x)*step*.4f,mid,.82f,.24f,h-entry,.22f);
                }else if(broad&&(!gallery||edge==0)){
                    Box(stone,x,mid,.38f,step,h-entry,.76f);
                }
                if(gallery&&(edge==1&&!north||edge==0||edge==2))
                    Box(rim,x+Mathf.Sign(x)*step*(edge==2?-.47f:.47f),mid,.61f,.2f,h-entry,1.21f);
                for(int j=1;j<floors;j++){
                    float y=entry+(j-1)*pitch;
                    int key=(seed+side*117+k*307+j*67+j*k*17)%10009;
                    if(gallery){
                        float plane=edge==0?.8f:.059f;
                        if(!north)Glass(x,y+pitch*.5f,plane,step-.126f,pitch-.28f,key%56);
                        Box(rim,x,y+.025f,.71f,step,.196f,1.35f);
                        Panel(frame,x,y+.153f,1.371f,step,.078f);
                        if(north){
                            Glass(x,y+pitch*.51f,1.251f,step-.14f,pitch-.36f,(key+2)%56);
                            Panel("829199",x,y+.295f,1.28f,step,.2f);
                            front.Box(brassTrim,Pt(x-step*.488f,y+pitch*.5f,1.254f),P(.088f,pitch,.102f),a);
                        }else{
                            Panel("485963pane",x,y+.64f,1.243f,step-.091f,.86f);
                            Box(frame,x,y+1.12f,1.26f,step,.066f,.114f);
                            for(int n=0;n<4;n++)
                                Panel(frame,x-step*(n*.25f-.25f),y+.63f,1.27f,.041f,1,true);
                            if(key%5==0)Domestic(trim,Pt(x,y,0),a,step,key%11,j);
                        }
                    }else{
                        bool vents=core&&side==0||!broad&&edge==1;
                        float z=core?.795f:broad?.774f:vents?.173f:.021f;
                        float ww=step*(core?.55f:vents?.39f:north?.95f:.765f);
                        float height=core?2.2f:north?2.59f:1.87f;
                        float xx=x+(core?-.077f*step*Mathf.Sign(x):0);
                        Glass(xx,y+pitch*.54f,z,ww,height,vents?56:key%56);
                        if(!vents){
                            Lip(contrast,xx,y+pitch*.54f-height*.5f-.06f,z+.048f,ww+.19f,.12f,.29f);
                            Panel(frame,xx-ww*.16f,y+pitch*.54f,z+.047f,.064f,height,true);
                        }
                    }
                }
            }
            yield return 0;
        }
    }
}
