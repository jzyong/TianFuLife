using UnityEngine;

public partial class Chengdu {
    // The transparent sides have no solid lid. Mesh coordinates are in tray
    // space, with the front of each cup facing local -Z.
    readonly Transform[] foam=new Transform[2];
    readonly Mesh[] barMeshes=new Mesh[3];
    Transform barSet;
    Transform BarMesh(Batch b,string id,int slot){
        var obj=b.Bake(this,id,barSet);
        barMeshes[slot]=obj.GetComponent<MeshFilter>().sharedMesh;
        return obj.transform;
    }
    void BuildTray(){
        barSet=Root("交子 · 两杯饮品",city);
        barSet.position=CoffeePoint(0,1.037f,.32f);barSet.rotation=Q(CoffeeYaw);
        var b=new Batch();
        b.Box("71432dwood",Vector3.zero,P(.559f,.014f,.296f));
        for(int s=-1;s<=1;s+=2){
            b.Box("a1653e",P(0,.011f,s*.143f),P(.559f,.024f,.01f));
            b.Box("a1653e",P(s*.274f,.011f,0),P(.01f,.024f,.286f));
            b.Box("b99856metal",P(0,.023f,s*.143f),P(.558f,.002f,.004f));
        }
        const int n=64;
        for(int i=0;i<2;i++){
            float x=CupX(i);
            Vector3 Wall(int j,float h,float r)=>P(x+r*Mathf.Cos(j*Mathf.PI*2/n),h,r*Mathf.Sin(j*Mathf.PI*2/n));
            for(int j=0;j<n;j++){
                void Band(string id,float h,float r,float top,float radius){
                    b.Face(id,Wall(j,h,r),Wall(j,top,radius),Wall(j+1,top,radius),Wall(j+1,h,r));
                }
                Band("97623ewood",.008f,.085f,.012f,.085f);
                Band("b99856metal",.012f,.085f,.013f,.08f);
                Band(darkRoast,.013f,.08f,.013f,.06f);
                Band("a99375metal",.013f,.057f,.018f,.063f);
                Band("6290a1shopglass",.018f,.063f,.201f,.066f);
                Band("dbe6e4metal",.201f,.066f,.204f,.065f);
                Band("ede2c2",.204f,.065f,.204f,.061f);
                Band("a6a4a0metal",.204f,.061f,.201f,.061f);
                if(j==39||j==54)Band("cdd4d3metal",.04f,.064f,.187f,.0661f);
            }
            for(int k=0;k<=8;k++){
                float y=.022f+.021f*k;
                b.Box("efdbbd",P(x+.041f,y,-.052f),P(k%2==0?.014f:.008f,.0014f,.001f),-38);
            }
            float t=.019f+.179f*DrinkTarget(i);
            for(int j=44;j<52;j++)
                b.Face("7ef9c6",Wall(j,t-.0017f,.0667f),Wall(j,t+.0017f,.0667f),
                    Wall(j+1,t+.0017f,.0667f),Wall(j+1,t-.0017f,.0667f));
            drinks[i]=Part(barSet,i==0?"944c25":"f7970b",P(x,.019f,0),P(.119f,.001f,.119f),0,false,PrimitiveType.Cylinder);
            foam[i]=FinishDrink(i);
        }
        BarMesh(b,"交子 · 杯沿与托盘",0);
        jet=Part(barSet,"e1ad68",Vector3.zero,Vector3.one,0,false,PrimitiveType.Cylinder);
    }
    Transform FinishDrink(int i){
        var b=new Batch();
        void Band(string mat,float x,float z,float y,float low,float high,float start,float arc){
            Vector3 Edge(int k,float r)=>P(x+Mathf.Cos(start+arc*k/48)*r,y,z+Mathf.Sin(start+arc*k/48)*r);
            for(int k=0;k<48;k++)b.Face(mat,Edge(k,low),Edge(k+1,low),Edge(k+1,high),Edge(k,high));
        }
        float turn=2*Mathf.PI;
        if(i==0){
            Band("c88b4d",0,0,.001f,0,.06f,0,turn);
            Band("efe0ba",0,0,.0014f,.054f,.059f,0,turn);
            for(int leaf=0;leaf<4;leaf++){
                float r=.033f-leaf*.006f;
                Vector3 Edge(int k){
                    float a=k*turn/64;
                    float w=Mathf.Sin(a);
                    float z=13*Mathf.Cos(a)-5*Mathf.Cos(2*a)-2*Mathf.Cos(3*a)-Mathf.Cos(4*a);
                    return P(r*w*w*w,.002f+.0004f*leaf,z*r/16+.008f-.003f*leaf);
                }
                var center=P(0,Edge(0).y,.008f-.003f*leaf);
                for(int k=0;k<64;k++)b.Face(leaf%2==0?"fff0d3":"d7a475",center,Edge(k),Edge(k+1),center);
            }
        }else{
            Band("f8a128",0,0,.001f,0,.06f,0,turn);
            Band("ffdf8c",.009f,.006f,.002f,0,.039f,0,turn);
            Band("e57116",.009f,.006f,.003f,.035f,.039f,0,turn);
            for(int j=0;j<8;j++)
                Band("ffad28",.009f,.006f,.0031f,.004f,.032f,j*turn/8,.71f);
            for(int side=-1;side<=1;side++){
                var root=P(-.023f,.004f,-.006f);
                var end=root+P(-.016f,.008f,.023f*side);
                var mid=(root+end)*.5f;
                TwoFaces(b,"49712a",root,mid+P(.009f,0,.005f*side),end,mid-P(.008f,0,.006f*side));
            }
        }
        return BarMesh(b,i==0?"奶泡":"橙片与薄荷",i+1);
    }
}
