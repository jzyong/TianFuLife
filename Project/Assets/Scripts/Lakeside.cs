using UnityEngine;
public partial class Chengdu {
    // OSM exterior rings run counterclockwise in XZ, with land to the right.
    // Road buffers are removed from the shoreline in the offline build.
    // Alternating clumps of sedge and flowering stems. Kept in near-field batches.
    void Rushes(Batch trim,Vector3 p,Vector3 f,Vector3 land,int density){
        for(int k=0;k<density;k++){
            float seed=k*2.39996f+p.x*.17f;
            var root=p+f*(.83f*Mathf.Sin(seed))+land*(.43f*Mathf.Cos(seed*3.06f));
            float h=.38f+.24f*Mathf.Sin(k*13.7f+p.z);
            for(int j=0;j<5;j++){
                float angle=seed+j*1.27f;
                var side=f*Mathf.Sin(angle)+land*Mathf.Cos(angle);
                var d=Right(side)*.021f;
                var elbow=root+Vector3.up*h*.66f+side*.069f;
                var tip=root+Vector3.up*(h*(.85f+.21f*Mathf.Cos(angle)))+side*.27f;
                string c=j<2?"61763b":j==3?"9d9b60":"758553";
                trim.Face(c,root-d,root+d,elbow+d,elbow-d);
                trim.Face(c,root+d,root-d,elbow-d,elbow+d);
                trim.Face(c,elbow-d,elbow+d,tip,tip);trim.Face(c,elbow+d,elbow-d,tip,tip);
            }
            if(k%3==0){
                var stalk=root+Vector3.up*(h+.23f)+f*.08f;
                trim.Face("9d9b60",root-f*.008f,root+f*.008f,stalk+f*.007f,stalk-f*.007f);
                var pom=stalk+f*.048f+Vector3.up*.146f;
                trim.Face("c8b285",stalk-f*.022f,stalk+f*.022f,pom,pom);
                trim.Face("c8b285",stalk+f*.022f,stalk-f*.022f,pom,pom);
            }
        }
    }
    void Shore(Batch batch,Vector3 a,Vector3 b){
        Vector3 f=(b-a).normalized,land=Right(f),p=(a+b)*.5f;
        float length=(b-a).magnitude,yaw=Yaw(f);
        if(length<.04f)return;
        bool path=p.x> -2240&&p.x< -2010&&p.z> -9870&&p.z< -9700;
        if(batch==null)banks.Add(new Hull(p,yaw,.23f,length*.5f+.06f));
        var shop=Q(-Yaw(BookAxis))*(p-BookOrigin);
        if(Mathf.Abs(shop.x)<6&&Mathf.Abs(shop.z)<25||walkways.Hits(Foot(p)))return;
        float u=Mathf.Sin(p.x*1.76f+p.z*.25f);
        if(length>5&&u>.2f)Tree(batch,p+land*(path?8:5),1+.31f*u);
        bool bay=(BookOrigin-p).sqrMagnitude<220*220;
        if((path||bay)&&length>4){
            var q=p+land*(path?10.2f:6.9f);
            if((q-BookOrigin).sqrMagnitude>34*34){
                Tree(batch,q+f*3.1f,.9f+.29f*u);
                Tree(batch,q+land*4-f*3.61f,1.15f-.26f*u);
            }
        }
        if(batch==null)return;
        if(path||bay){
            var near=batch.Trim(p);
            for(float k=.7f;k<length;k+=1.57f){
                var edge=a+f*k;
                Rushes(near,edge+land*(.92f+.14f*u),f,land,11);
                if(u>-.52f)Rushes(near,edge-land*.42f,f,land,8);
            }
        }
        var dy=Vector3.up;
        batch.Strip("667b57",a-.14f*f,b+.14f*f,1.02f,.026f);
        if(path){
            var d=land*3.8f;
            batch.Strip("9a9d97",a+d-f*.32f,b+d+f*.32f,3.48f,.029f);
            batch.Strip("c5b59b",a+d+land*1.53f,b+d+land*1.53f,.081f,.039f);
            batch.Box("79543c",p+dy*1.01f,P(.108f,.083f,length+.08f),yaw);
            for(int j=1;j<=3;j++)batch.Box("414d50",p+dy*(j*.26f),P(.028f,.021f,length),yaw);
            int n=Mathf.CeilToInt(length/2.5f);
            for(int j=0;j<n;j++)batch.Box("33414a",Vector3.Lerp(a,b,(float)j/n)+dy*.5f,P(.085f,1,.085f),yaw);
        }
        if(u<-.52f)return;
        // Crossed blades on the water side break up the uniform bank at walking height.
        var trim=batch.Trim(p);
        for(int i=0;i<length*1.6f;i++){
            Vector3 q=a+f*(i*.615f)-land*(.55f+.33f*Mathf.Sin(i*4+p.z));
            for(int j=-1;j<=1;j++){
                var tip=q+dy*(.41f+.26f*Mathf.Cos(i*15+j))+.18f*j*f-.22f*land;
                var v=(f+land*j)*.047f;
                string c=j==1?"9d9b60":"758553";
                trim.Face(c,q-v,q+v,tip,tip);trim.Face(c,q+v,q-v,tip,tip);
            }
        }
    }
}
