using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    // The viewing walk follows the high ridge. The planted wings and curtain
    // walls taper into the lawn. Heights and section are an artistic reconstruction.
    static Vector3 Wing(int i,int side,float t,float dy=0){
        float d=(float)i/46;
        float slope=Mathf.SmoothStep(0,1,d*3)*(.73f+.63f*Mathf.Sin(d*7.7f+side*1.38f));
        float w=Mathf.Lerp(RoofSpan(i).width,GalleryWidth(i),t);
        return Gallery(side*w,Mathf.Max(.042f,RoofGrade(i)-t*t*slope)+dy,i);
    }
    bool AboveGallery(Vector3 p){
        if((p-galleryToe).sqrMagnitude>52*52)return false;
        var offset=Flat(p-galleryToe);
        float depth=Vector3.Dot(offset,galleryAxis);
        return depth>=0&&depth<=49&&Mathf.Abs(Vector3.Dot(offset,Right(galleryAxis)))<=GalleryWidth(Mathf.Min(46,depth))+.35f&&p.y>RoofGrade(depth)+.15f;
    }
    void RoofGallery(Batch b){
        var y=Vector3.up;
        for(int i=1;i<=roofRun;i++){
            var a=RoofSpan(i-1);var z=RoofSpan(i);
            var detail=b.Trim(a.p);
            b.Face("c5bca9stone",a.At(-a.width,0),z.At(-z.width,0),z.At(z.width,0),a.At(a.width,0));
            detail.Box("8e816d",a.p,P(a.width*2,.013f,.019f),Yaw(galleryAxis));
            for(int j=-1;j<=1;j+=2){
                float w=a.width*j,v=z.width*j;
                b.Face("ac8255",a.At(w-.081f,.01f),z.At(v-.081f,.01f),z.At(v+.081f,.01f),a.At(w+.081f,.01f));
                for(int k=0;k<5;k++){
                    float f=k/5f,t=f+.2f;
                    var l=Wing(i-1,j,f);var m=Wing(i,j,f);var n=Wing(i,j,t);var o=Wing(i-1,j,t);
                    if(j>0)b.Face("728459",l,m,n,o);else b.Face("728459",o,n,m,l);
                }
                if(i>4&&i%2==0)Planting(detail,Wing(i,j,.3f)-galleryAxis*.87f,galleryAxis,12,.7f+.25f*Mathf.Sin(i));
                var p=Wing(i-1,j,1);var q=Wing(i,j,1);
                void Lip(string mat,float inset,float high,float low){
                    var r=Right(galleryAxis)*(inset*j);
                    TwoFaces(b,mat,p+r+y*high,q+r+y*high,q+r+y*low,p+r+y*low);
                }
                Lip("e4e0d7",0,.144f,-.065f);Lip(bridgeWhite,-.04f,-.067f,-.104f);
                Lip("d9d4c9",-.026f,-.104f,-.4f);
                var shift=Right(galleryAxis)*(j*1.08f);
                var u=p-shift-y*.37f;var v0=q-shift-y*.37f;
                TwoFaces(b,"ba9168",p-y*.4f,q-y*.4f,v0,u);
                if(v0.y<.02f)continue;
                var lowA=Flat(u)-shift*.13f;var lowB=Flat(v0)-shift*.13f;
                TwoFaces(b,i%7<2?"213039":"527684",lowA,lowB,v0,u);
                float yaw=Yaw(q-p);
                TwoFaces(detail,"727b80",lowA,lowA+galleryAxis*.069f,u+galleryAxis*.069f,u);
                if(i%3==0){
                    detail.Box("b49a73",Flat(u)+y*u.y*.5f+shift*.11f,P(.13f,Mathf.Max(.02f,u.y),.067f),yaw);
                    detail.Box(bridgeAmber,u+shift*.58f,P(.28f,.046f,.12f),yaw);
                }
            }
            if(i>=2)IslandRail(b,a,z,i,true);
        }
        // Curved, faceted end curtain beneath the projecting roof.
        float outer=GalleryWidth(46);
        for(int i=-14;i<14;i++){
            Vector3 End(int k){
                float f=k/14f;
                return Gallery(outer*f,RoofGrade(46)-Mathf.Pow(Mathf.Abs(f),5)*.64f,46+2.75f*(1-f*f));
            }
            var a=End(i);var z=End(i+1);
            var p=Flat(a)-galleryAxis*.98f;var q=Flat(z)-galleryAxis*.98f;
            var u=a-y*.6f-galleryAxis*.83f;var v=z-y*.6f-galleryAxis*.83f;
            var t=Gallery(i*outer/14f,RoofGrade(46)-.018f,46);
            var r=Gallery((i+1)*outer/14f,RoofGrade(46)-.018f,46);
            b.Face("728459",t,a,z,r);
            TwoFaces(b,"e5e3db",a,z,z-y*.51f,a-y*.51f);
            TwoFaces(b,bridgeWhite,a-y*.51f,z-y*.51f,z-y*.574f,a-y*.574f);
            TwoFaces(b,"92683f",a-y*.574f,z-y*.574f,v,u);
            TwoFaces(b,i%4==0?"213039":"527684",p,q,v,u);
            TwoFaces(b,"7b8380",p,p+Right(galleryAxis)*.069f,u+Right(galleryAxis)*.069f,u);
            if(i%4==0)b.Box(bridgeAmber,u+galleryAxis*.54f,P(.24f,.064f,.22f),0);
        }
        var end=RoofSpan(46);float heading=Yaw(galleryAxis);
        for(int i=0;i<7;i++)
            b.Box(i==6?"624b3c":"9a9692",end.At(0,.14f+.159f*i),P(2*end.width,i==6?.092f:.025f,.085f),heading);
        for(int k=-4;k<=4;k++)
            b.Box("6b6153",end.At(k*1.24f,.57f),P(.067f,1.12f,.071f),heading);
    }
    Vector3[] middleArc,southArc;
    bool InsidePavilion(Vector3 p)=>p.z>6990&&p.z<7137&&
        ((middleArc!=null&&InOutline(p,middleArc))||(southArc!=null&&InOutline(p,southArc)));

    // Both clockwise crescents follow the mapped footprints. Mitre the soffit
    // and fascia at each corner so their joints stay closed along the bend.
    void Crescent(Batch b,Vector3[] ring,float crest,float falloff){
        if(ring==null)return;
        var up=Vector3.up;
        Vector3 Top(Vector3 p)=>p+up*(3.86f+1.02f*Mathf.Cos((p.z-crest)*falloff));
        Vector3 Eave(int i){
            int n=ring.Length-1;
            var a=Right(ring[i]-ring[(i+n-1)%n]);
            var d=Right(ring[(i+1)%n]-ring[i]);
            var normal=-(a+d).normalized;
            return normal*(.67f/Mathf.Max(.55f,-Vector3.Dot(d,normal)));
        }
        for(int i=1;i<ring.Length;i++){
            var a=ring[i-1];var z=ring[i];var v=z-a;
            float yaw=Yaw(v);
            if(b==null){
                Solid((a+z)*.5f,.42f,v.magnitude+.22f,yaw);
                parkTrails.Add(new Hull((a+z)*.5f,yaw,2.4f,v.magnitude*.5f+.46f));
                continue;
            }
            var u=Top(a);var r=Top(z);
            var n=-Right(v);
            var detail=b.Trim(a);
            TwoFaces(b,i%4==0?"213039":"527684",a,z,r,u);
            TwoFaces(b,"8e8a81",a+n*.05f,z+n*.05f,z+n*.05f+up*.36f,a+n*.05f+up*.36f);
            var over=Eave(i-1);var next=Eave(i);
            TwoFaces(b,"9b7754",u,r,r+next,u+over);
            TwoFaces(b,"e5dfcf",u+over,r+next,r+next+up*.36f,u+over+up*.36f);
            TwoFaces(b,bridgeAmber,u+over,r+next,r+next-up*.047f,u+over-up*.047f);
            TwoFaces(b,"728459",u+over+up*.36f,r+next+up*.36f,r+up*.36f,u+up*.36f);
            int count=Mathf.CeilToInt(v.magnitude/.54f);
            for(int j=0;j<count;j++){
                var p=a+v*(j/(float)count);
                float height=Mathf.Lerp(u.y,r.y,j/(float)count);
                detail.Box(j%6==0?"4e4844":"af8559",p+n*.16f+up*height*.5f,P(.23f,height,.083f),yaw+11);
            }
        }
        if(b==null)return;
        // Join inner and outer roof edges without filling the crescent courtyard.
        int left=0,right=ring.Length-2;
        while(left+1<right){
            var a=Top(ring[left])+up*.36f;var z=Top(ring[right])+up*.36f;
            bool advance=ring[left+1].z>ring[right-1].z;
            var third=Top(ring[advance?++left:--right])+up*.36f;
            // Winding must be decided before duplicating the last vertex.
            // Reversing a degenerate quad produces a zero normal for the roof.
            if(Vector3.Cross(z-a,third-a).y<0)(a,z)=(z,a);
            b.Face("728459",a,z,third,third);
        }
    }
    IEnumerable<int> IslandPlanting(Batch b){
        // Keep the access ramps clear. The island outline and all road and
        // water exclusions stay identical between the collision and visual pass.
        var random=new System.Random(477879255);
        float R()=>(float)random.NextDouble();
        if(b==null)Solid(Gallery(0,0,46.9f),2*GalleryWidth(46)-1.8f,2.15f,Yaw(galleryAxis));
        for(int i=0;i<970;i++){
            float x=-1407+R()*135,z=6954+R()*267;
            var p=XZ(x,z);
            float size=.61f+.56f*R();
            if(i%140==0)yield return 0;
            if(!OnIsland(p)||InsidePavilion(p)||x> -1291&&z<7060||x< -1384&&z>7170||WaterAt(p)||parkTrails.Hits(Foot(p))||
               bridgeZone.Hits(Foot(p))||banks.Hits(new Hull(p,0,1.6f,1.6f))||
               Flat(p-Gallery(0,0,49)).sqrMagnitude<13*13)continue;
            if(!Tree(b,p,size)||b==null||i%5!=0)continue;
            Planting(b.Trim(p),p+Vector3.left*.65f,Vector3.right,10,.88f);
        }
    }
}
