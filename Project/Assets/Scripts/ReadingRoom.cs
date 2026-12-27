using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    // Local +Z runs along the glass from the entrance to the tall north end.
    // Dimensions of the shell follow MUDA. Riser counts and fit-out are estimates.
    const float ReadingFloor=-.92f;
    static Vector3 RoomSpace(Vector3 p){
        var v=p-BookOrigin;
        return P(Vector3.Dot(v,Right(BookAxis)),v.y,Vector3.Dot(v,BookAxis));
    }
    static bool InLibrary(Vector3 p){
        if((p-BookOrigin).sqrMagnitude>27*27)return false;
        var a=RoomSpace(p);
        return a.x>0&&a.x<12&&Mathf.Abs(a.z)<20;
    }
    static float LibraryLevel(float z){
        if(z< -16.8f)return .048f;
        if(z< -16.4f)return .208f;
        if(z< -11)return .368f;
        int step=Mathf.Min(8,Mathf.FloorToInt((z+11)/.42f)+1);
        return .368f-step*.161f;
    }
    // Each cut retains only the inner polygon for the next plane. This also
    // handles a triangle covering the excavation without a single vertex in it.
    static void BaySurface(Batch b,string key,Vector3 a,Vector3 c,Vector3 d,Vector3 e){
        static bool Apart(float a,float b,float c,float d,float k)=>
            a>k+28&&b>k+28&&c>k+28&&d>k+28||a<k-28&&b<k-28&&c<k-28&&d<k-28;
        if(Apart(a.x,c.x,d.x,e.x,BookOrigin.x)||Apart(a.z,c.z,d.z,e.z,BookOrigin.z)){
            b.Face(key,a,c,d,e);return;
        }
        var inside=new List<Vector3>(8){a,c,d};
        if(d!=e)inside.Add(e);
        var next=new List<Vector3>(8);var outside=new List<Vector3>(8);
        void Cut(Vector3 axis,float limit){
            int count=inside.Count;if(count<3)return;
            next.Clear();outside.Clear();
            var u=inside[count-1];float du=Vector3.Dot(u-BookOrigin,axis)-limit;
            foreach(var v in inside){
                float dv=Vector3.Dot(v-BookOrigin,axis)-limit;
                if((du>0)!=(dv>0)){
                    var cross=Vector3.Lerp(u,v,du/(du-dv));
                    next.Add(cross);outside.Add(cross);
                }
                (dv>0?outside:next).Add(v);
                du=dv;u=v;
            }
            for(int i=2;i<outside.Count;i++)b.Face(key,outside[0],outside[i-1],outside[i],outside[i]);
            (inside,next)=(next,inside);
        }
        Cut(BookAxis,19.98f);Cut(-BookAxis,11.08f);
        Cut(Right(BookAxis),11.97f);Cut(-Right(BookAxis),1.55f);
    }
    readonly List<(Hull box,float top)> libraryFixtures=new();
    bool LibraryCamera(Vector3 p,Hull h){
        var a=RoomSpace(p);
        if(InLibrary(p)&&(p.y>Eave(a.x,a.z)-.56f||p.y<LibraryLevel(a.z)+.12f))return true;
        if(a.z< -19.93f&&a.z> -23&&Mathf.Abs(a.x-6)<3.6f&&p.y>3.01f)return true;
        foreach(var part in libraryFixtures)if(part.top+.13f>p.y&&part.box.Hits(h))return true;
        return false;
    }
    void ReadingRoom(Batch b){
        float yaw=Yaw(BookAxis);
        var detail=b?.Trim(BookOrigin);
        void Box(string m,float x,float y,float z,float w,float h,float l)=>
            b?.Box(m,BookPoint(x,y,z),P(w,h,l),yaw);
        void Trim(string m,float x,float y,float z,float w,float h,float l,float angle=0)=>
            detail?.Box(m,BookPoint(x,y,z),P(w,h,l),yaw+angle);
        void Block(float x,float z,float w,float l,float top=18){
            if(b!=null)return;
            var h=new Hull(BookPoint(x,0,z),yaw,w*.5f,l*.5f);
            solids.Add(h);libraryFixtures.Add((h,top));
        }
        if(b==null){
            walkOnly.Add(new Hull(BookPoint(6,0,0),yaw,6,20));
            for(int k=-3;k<4;k++){
                float z=k*5;
                RegisterLamp(BookPoint(3,LibraryLevel(z)+2.38f,z),5);
                RegisterLamp(BookPoint(8,LibraryLevel(z)+2.36f,z),5);
            }
        }
        Block(.08f,0,.2f,40);Block(11.94f,0,.2f,40);Block(6,19.94f,12,.18f);
        Block(2.23f,-20,4.46f,.21f);Block(9.77f,-20,4.46f,.21f);
        // Clear glazed entrance. Both sliding leaves are parked behind the fixed panels.
        foreach(int side in new[]{-1,1}){
            Box("334146",6+side*1.6f,1.61f,-20.13f,.075f,3.15f,.12f);
            Box("bf9964metal",6+side*1.64f,1.29f,-20.23f,.046f,1.07f,.06f);
            Box("dee7eeshopglass",6+side*2.38f,1.62f,-20.09f,1.52f,3.12f,.035f);
        }
        // Contiguous slab, two ascending risers and eight descending risers.
        void Slab(float lo,float hi){
            float y=LibraryLevel((lo+hi)*.5f);
            Box("c5bca9stone",6,y-.129f,(lo+hi)*.5f,12,.25f,hi-lo);
            if(lo> -20){
                Box("ad855dwood",6,y-.029f,lo+.035f,11.94f,.06f,.07f);
                Trim("ffe4ae!",6,y-.063f,lo+.011f,11.83f,.012f,.018f);
            }
            if(hi-lo>1){
                for(float z=lo+1.19f;z<hi;z+=1.2f)Trim("948779",6,y-.003f,z,11.94f,.004f,.012f);
                for(float x=1.2f;x<11.9f;x+=1.2f)Trim("948779",x,y-.003f,(lo+hi)*.5f,.012f,.004f,hi-lo);
            }
        }
        Slab(-20,-16.8f);Slab(-16.8f,-16.4f);Slab(-16.4f,-11);
        for(int i=0;i<7;i++)Slab(-11+.42f*i,-11+.42f*(i+1));
        Slab(-8.06f,20);
        Box("605244",11.93f,-.48f,4.5f,.13f,1.05f,31);
        Box("605244",6,-.48f,19.96f,12,1.05f,.12f);
        // Reception, staggered exhibit walls and framed landscape relief.
        Block(9.24f,-18.3f,3.52f,1.06f,1.12f);
        Box("b58a5fwood",9.24f,.555f,-18.3f,3.5f,1,1);
        Box("eee6d3",9.24f,1.074f,-18.3f,3.63f,.057f,1.09f);
        for(int j=0;j<68;j++)Trim("825941",7.55f+.05f*j,.551f,-18.814f,.018f,.91f,.038f);
        Trim("202828",8.28f,1.282f,-18.32f,.48f,.33f,.065f,-13);
        void Exhibit(float x,float z,float w){
            Block(x,z,w,.27f,2.9f);
            Box("e2ded2",x,1.624f,z,w,2.51f,.23f);
            Box("584839",x,1.681f,z-.134f,2.27f,1.35f,.049f);
            Box("f5e8cf",x,1.681f,z-.166f,2.2f,1.28f,.027f);
            for(int k=0;k<72;k++){
                float h=.32f+.13f*Mathf.Sin(k*.13f+z)+.06f*Mathf.Cos(k*.29f);
                Trim("819e99",x-1.026f+k*.029f,1.13f+h/2,z-.188f,.031f,h,.022f);
                Trim("3e605d",x-1.026f+k*.029f,1.13f+h*.29f,z-.202f,.031f,h*.58f,.019f);
            }
            Trim("ae5034",x+.77f,1.98f,z-.191f,.13f,.13f,.025f);
        }
        Exhibit(7.25f,-14.74f,5.31f);Exhibit(2.15f,-11.9f,3.5f);
        // Reading islands flanked by a narrow land-side passage.
        string[] spines={"b95c41","374d57","f0dab2","76887a","c69b62","e1d9cd","72909c","7e3d30"};
        var seed=new System.Random(105259);
        float Pick()=>(float)seed.NextDouble();
        void Shelf(float x,float z,int bays,int rows,bool doubleSide){
            float height=.21f+.343f*rows;
            Block(x,z,doubleSide?.82f:.47f,bays,height+ReadingFloor);
            if(b==null)return;
            Box("825739wood",x,ReadingFloor+height/2,z,.065f,height,bays);
            float w=doubleSide?.84f:.46f,mid=doubleSide?x:x-.187f;
            for(int j=0;j<=bays;j++)Box("b59266",mid,ReadingFloor+height/2,z-bays*.5f+j,w,height,.045f);
            for(int i=0;i<=rows;i++){
                float y=ReadingFloor+.14f+.343f*i;
                Box("d3ac77",mid,y,z,w,.041f,bays);
                Trim("ffefc9!",mid-w/2-.002f,y-.026f,z,.016f,.013f,bays-.08f);
                if(i==rows)break;
                for(int j=0;j<bays;j++){
                    float start=z-bays*.5f+j;
                    for(int side=-1;side<=(doubleSide?1:-1);side+=2){
                        float loc=.048f;
                        int color=seed.Next(spines.Length);
                        while(loc<.881f){
                            float width=.032f+.039f*Pick(),h=.205f+.097f*Pick();
                            if(Pick()<.45f)color=seed.Next(spines.Length);
                            Trim(spines[color],x+side*(.208f+.023f*Pick()),y+.021f+h/2,start+loc+width/2,.283f,h,width-.003f);
                            if(Pick()<.42f)Trim("ebd5ad",x+side*.373f,y+.052f,start+loc+width/2,.009f,.016f,width-.008f);
                            loc+=width;
                        }
                    }
                }
            }
        }
        for(int n=0;n<3;n++)Shelf(8.93f,-4.25f+n*6.22f,4,7,true);
        for(int n=0;n<2;n++)Shelf(5.57f,-3.2f+n*7.2f,4,3,true);
        // Oak steps and fixed cushions under the high northern end.
        for(int k=0;k<4;k++){
            float y=.358f*(k+1),z=12.53f+k*.74f;
            Box("bd9469",6,ReadingFloor+y*.5f,z,7.3f,y,.74f);
            for(int j=0;j<8;j++)Trim("98714d",6,ReadingFloor+y-.025f-j*.044f,z-.372f,7.31f,.009f,.008f);
            for(int i=0;i<5;i++)Trim(i%2==0?"527272":"9c5842",3.17f+i*1.42f,ReadingFloor+y+.034f,z,.72f,.066f,.48f);
        }
        for(int k=0;k<4;k++)Block(6,12.53f+k*.74f,7.3f,.74f,ReadingFloor+.358f*(k+1)+.07f);
        // Quiet corridor: timber ribs and recessed apertures on the dry side.
        for(int k=0;k<40;k++){
            float z=-19.5f+k,h=Eave(12,z)-.31f,baseY=LibraryLevel(z)-.19f;
            Box("b68961",11.854f,(baseY+h)/2,z,.16f,h-baseY,1.01f);
            for(int j=0;j<7;j++)Trim("70503a",11.735f,(baseY+h)/2,z-.43f+j*.142f,.083f,h-baseY,.043f);
            if(k%3==0&&k>12){
                float edge=k%2==0?.71f:.43f;
                Box("463b33",11.679f,.55f,z,.16f,edge+.12f,edge+.12f);
                Box("ffedcc!",11.59f,.55f,z,.026f,edge,edge);
            }
        }
        if(b!=null){
            LakeWindow(b,detail);
            ReadingDetails(detail);
        }
        for(int i=0;i<6;i++){
            float z=-5.6f+i*2.97f;
            Block(1.39f,z,1.91f,1.19f,-.095f);
            Box("c0986ewood",1.02f,-.186f,z,1.12f,.066f,1.01f);
            Box("353937",1.02f,-.564f,z,.084f,.719f,.084f);
            Box("353937",1.02f,-.888f,z,.58f,.062f,.58f);
            Box("916c50wood",1.996f,-.476f,z,.49f,.091f,.524f);
            Box("ae835b",2.229f,-.311f,z,.068f,.44f,.525f);
            Trim("526664",1.985f,-.409f,z,.437f,.056f,.493f);
            for(int side=-1;side<=1;side+=2)for(int tip=-1;tip<=1;tip+=2)
                Trim("5c4737",2+.192f*side,-.718f,z+.201f*tip,.044f,.424f,.044f);
            Trim("92513a",1.13f,-.13f,z,.31f,.043f,.239f,-13);
            Trim("f6ebd4",1.13f,-.102f,z,.31f,.014f,.233f,-13);
        }
    }

    void ReadingDetails(Batch detail){
        float yaw=Yaw(BookAxis);
        void Lathe(string m,Vector3 center,float bottom,float top,float r0,float r1){
            Vector3 Rad(int i)=>XZ(Mathf.Cos(i*Mathf.PI/10),Mathf.Sin(i*Mathf.PI/10));
            var a=center+Vector3.up*bottom;var b=center+Vector3.up*top;
            for(int k=0;k<20;k++){
                var u=Rad(k);var v=Rad(k+1);
                detail.Face(m,a+r0*u,b+r1*u,b+r1*v,a+r0*v);
            }
        }
        void Page(Vector3 p,float size,float a,float bend,bool printed){
            var forward=Q(a)*Vector3.forward*size*.64f;
            foreach(float side in new[]{-1f,1f}){
                var tangent=Q(a)*Vector3.right*size*side;
                var lift=Vector3.up*bend;
                for(int i=0;i<6;i++){
                    float r=i/6f,t=(i+1)/6f;
                    Vector3 At(float u)=>p+tangent*u+lift*Mathf.Sqrt(u);
                    var l=At(r);var h=At(t);
                    var color=i==0?"ddd0b4":"f7efdf";
                    detail.Face(color,l-forward,l+forward,h+forward,h-forward);
                    detail.Face(color,l+forward,l-forward,h-forward,h+forward);
                    if(!printed||i<1||i>4)continue;
                    for(int j=-5;j<=5;j++){
                        var shift=forward*(j*.148f)+Vector3.up*.002f;
                        var d=forward*.034f;
                        detail.Face("827b70",l+shift,l+shift+d,h+shift+d,h+shift);
                        detail.Face("827b70",l+shift+d,l+shift,h+shift,h+shift+d);
                    }
                }
            }
        }
        for(int k=0;k<6;k++){
            float z=-5.6f+k*2.97f;
            var cup=BookPoint(.874f,0,z+.304f);
            Lathe("d6e4de",cup,-.151f,-.138f,.063f,.096f);
            Lathe("e6eee6",cup,-.138f,-.134f,.096f,0);
            Lathe(k%2==1?"658b88":"e6eee6",cup,-.134f,-.024f,.042f,.057f);
            Lathe("f2eee6",cup,-.024f,-.022f,.057f,.05f);
            Lathe("5e3722",cup,-.025f,-.023f,.051f,0);
            for(int i=0;i<11;i++){
                float a=Mathf.PI*i/10;
                var handle=cup+Right(BookAxis)*(.055f+.03f*Mathf.Sin(a))+Vector3.up*(-.076f+.035f*Mathf.Cos(a));
                detail.Box("e6eee6",handle,P(.013f,.016f,.011f),yaw);
            }
            Page(BookPoint(1.13f,-.093f,z),.154f,yaw-13,.014f,true);
        }
        // Original installation of suspended folded leaves under the tall eave.
        for(int k=0;k<38;k++){
            float x=5.9f+3.45f*Mathf.Sin(k*2.41f),z=11.4f+k*.189f;
            float y=2.51f+.061f*k+.31f*Mathf.Cos(k*1.234f);
            var anchor=BookPoint(x,y,z);
            float length=Eave(x,z)-.37f-y;
            if(length<.44f)continue;
            detail.Box("a99578metal",anchor+Vector3.up*length*.5f,P(.004f,length,.004f),yaw);
            Page(anchor,.20f+.052f*Mathf.Sin(k*6.877f),yaw+57*k,.132f+.046f*Mathf.Sin(k*4.7f),false);
        }
    }
}
