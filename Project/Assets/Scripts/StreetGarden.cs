using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    // Footway height samples follow the constructed pavement, independent of
    // tile eviction. Road vehicles still run against the road and trunk hulls.
    readonly Grid paving=new Grid();
    readonly List<(Vector3 a,Vector3 b,Vector3 c,Vector3 d)> bendSlabs=new();
    bool OnBendSlab(Vector3 p){
        bool local=p.x>=-510&&p.x<=-45&&p.z>=-280&&p.z<=190;
        if(!local&&(p.z<6540||p.z>7740||p.x< -2210||p.x> -1720))return false;
        foreach(var q in bendSlabs){
            if((Flat(p)-q.a).sqrMagnitude>36)continue;
            float a=CrossXZ(q.b-q.a,p-q.a),b=CrossXZ(q.c-q.b,p-q.b);
            float c=CrossXZ(q.d-q.c,p-q.c),d=CrossXZ(q.a-q.d,p-q.d);
            if(a>=-.001f&&b>=-.001f&&c>=-.001f&&d>=-.001f||a<=.001f&&b<=.001f&&c<=.001f&&d<=.001f)return true;
        }
        return false;
    }
    readonly List<Hull> plantedBeds=new();
    readonly Grove[] bedding=new Grove[2];
    float WalkingHeight(Vector3 point,bool down){
        if(InsideMetro&&down)return MetroFloor;
        if(rooftop!=null)return rooftop.roof;
        if(down||park)return FloorY(point,down);
        var landing=Landing(point);
        if(landing!=null&&landing.Local(point).z<12.84f)return .073f;
        if((point-playOrigin).sqrMagnitude<6.4f*6.4f)return matY;
        if(Mathf.Abs(point.x+25)<4.99f&&Mathf.Abs(point.z-32)<4.5f)return .074f;
        if(point.x> -74&&point.x<72&&Mathf.Abs(Mathf.Abs(point.z)-20)<1.57f)return .056f;
        if(InLibrary(point))return LibraryLevel(RoomSpace(point).z);
        if(NearWanan(point)){
            float lip=ApronHeight(point);if(lip>0)return lip;
            float y=StationGrade(point);
            if(y>.05f)return y;
        }
        if(point.x< -90&&point.x> -120){
            float y=RetailGround(point);
            if(y>.05f)return y;
        }
        if(ReadingDeck(point))return .133f;
        if(point.x> -3297.1f&&point.x< -3291.82f&&point.z>10010.55f&&point.z<10017.14f)return .068f;
        bool paved=paving.Hits(new Hull(point,0,.012f,.012f))||OnBendSlab(point);
        return paved ? .133f-WalkDrop(point)-SchoolDrop(point) : .04f;
    }
    bool FitsBed(Vector3 p,Vector3 f){
        var right=Right(f);
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
            var corner=p+right*(.62f*i)+f*(.77f*j);
            if(!paving.Hits(new Hull(corner,0,.008f,.008f)))return false;
        }
        return true;
    }
    // Split a cover into two halves around the living trunk on other
    // sidewalks too. Bars stop at the edges of the central 80 cm opening.
    static void TreeCover(Batch b,Vector3 p,Vector3 f){
        var right=Right(f);float yaw=Yaw(f);
        b.Box("433c33",p+Vector3.up*.139f,P(1.25f,.009f,1.44f),yaw);
        for(int side=-1;side<=1;side+=2){
            var lip=p+Vector3.up*.15f;
            b.Box("374047",lip+right*(.515f*side),P(.229f,.014f,1.44f),yaw);
            b.Box("374047",lip+f*(.56f*side),P(.8f,.014f,.32f),yaw);
            for(int k=-5;k<=5;k++){
                bool middle=Mathf.Abs(k)<4;
                if(!middle&&side<0)continue;
                b.Box("626a6d",p+f*k*.127f+right*(middle?.51f*side:0)+Vector3.up*.16f,
                    P(middle?.21f:1.2f,.015f,.052f),yaw);
            }
        }
    }
    Grove BedMesh(bool close){
        var b=new Batch();
        var up=Vector3.up;
        b.Box("453c31",up*.008f,P(1.14f,.016f,1.38f));
        for(int i=-1;i<=1;i+=2){
            b.Box("9a9d97",P(.593f*i,.028f,0),P(.078f,.066f,1.54f));
            b.Box("9a9d97",P(0,.028f,.73f*i),P(1.103f,.066f,.08f));
        }
        var rand=new System.Random(247);
        float R()=> (float)rand.NextDouble();
        // Ophiopogon tufts around the open root collar, including upright
        // younger blades and longer ribbon leaves bending under their weight.
        for(int m=0;m<26;m++){
            float a=(m+.3f)*360/26;
            var d=Q(a)*Vector3.forward;
            var root=P(d.x*(.46f+.044f*R()),.016f,d.z*(.53f+.074f*R()));
            for(int k=0;k<13;k++){
                var dir=Q(k*137.508f+R()*38)*Vector3.forward;
                float length=.095f+R()*.192f, rise=.13f+R()*.163f;
                float width=.008f+.008f*R();
                int tint=(m*31+k*7)%9;
                if(!close&&k%3!=0)continue;
                var edge=Right(dir)*(close?width:.026f);
                var basePt=root+dir*.015f;
                var bend=root+dir*(length*.32f)+up*(rise*.86f);
                var tip=root+dir*length+up*(rise-length*.54f);
                string id=tint<3?"354f28":tint<7?"547530":"809541";
                void Leaf(Vector3 start,Vector3 finish,Vector3 l,Vector3 r){
                    b.Face(id,start-l,start+l,finish+r,finish-r);
                    b.Face(id,start+l,start-l,finish-r,finish+r);
                }
                if(close){
                    Leaf(basePt,bend,edge*.59f,edge);
                    Leaf(bend,tip,edge,edge*.04f);
                }else Leaf(basePt,bend+dir*.062f,edge,edge*.16f);
            }
        }
        if(close)for(int j=0;j<42;j++){
            var f=Q(R()*360)*Vector3.forward;var r=Right(f);
            var mid=f*(.26f+.25f*R())+up*(.019f+.005f*R());
            var x=r*(.009f+.016f*R());var z=f*(.022f+.038f*R());
            b.Face(j%3==0?"98703a":"795735",mid-z-x*.12f,mid-x,mid+z+x*.12f,mid+x);
        }
        var o=b.Bake(this,close?"麦冬 · 近景":"麦冬 · 中景",city);o.SetActive(false);
        var g=new Grove{mesh=o.GetComponent<MeshFilter>().sharedMesh,mats=o.GetComponent<Renderer>().sharedMaterials};
        foreach(var mat in g.mats)mat.enableInstancing=true;
        return g;
    }
    void DrawBeds(Camera view,Vector3 eye,Vector3 forward,float cone){
        float radius=56+quality*23,detail=quality==0?7:quality==1?13:22;
        foreach(var bed in plantedBeds){
            var offset=bed.p-eye;float d2=offset.sqrMagnitude;
            if(d2>radius*radius)continue;
            float depth=Vector3.Dot(offset,forward)+2;
            if(depth<0||depth*depth<cone*d2)continue;
            int k=d2<detail*detail?1:0;
            var group=bedding[k]??=BedMesh(k==1);
            group.instances.Add(Matrix4x4.TRS(bed.p,Quaternion.LookRotation(bed.f),Vector3.one));
            if(group.instances.Count==480)group.Flush(view,false);
        }
        foreach(var g in bedding)g?.Flush(view,false);
    }
}
