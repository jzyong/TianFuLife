using UnityEngine;
using System.Collections.Generic;
public partial class Chengdu {
    readonly Dictionary<string,GameObject> saloons=new Dictionary<string,GameObject>();
    void Saloon(Transform parent,Vector3 pos,float yaw,string paint){
        if(!saloons.TryGetValue(paint,out var model)){
            var b=new Batch();
            // Cross-sections from tail to bonnet. Each section has paired beltline and sill radii.
            var stations=new (float z,float width,float height,float topWidth)[]{
                (-2.18f,.69f,.82f,.63f),(-2.08f,.86f,.95f,.78f),(-1.68f,.904f,1.012f,.844f),
                (-.81f,.918f,1.453f,.674f),(-.51f,.919f,1.499f,.684f),(.38f,.913f,1.475f,.676f),
                (1.19f,.896f,.975f,.81f),(1.84f,.872f,.895f,.79f),(2.12f,.75f,.79f,.68f)
            };
            Vector3[] Cross(int i){
                var row=stations[i];float w=row.width,h=row.height,z=row.z,t=row.topWidth;
                float belt=Mathf.Min(.952f,h-.026f);
                return new[]{P(-w*.91f,.252f,z),P(-w,.45f,z),P(-w,belt-.087f,z),P(-w*.942f,belt,z),
                    P(-t,h,z),P(0,h+.041f,z),P(t,h,z),P(w*.942f,belt,z),P(w,belt-.087f,z),
                    P(w,.45f,z),P(w*.91f,.252f,z)};
            }
            for(int i=0;i<stations.Length-1;i++){
                var l=Cross(i);var h=Cross(i+1);
                for(int j=0;j<10;j++){
                    bool glass=i>=2&&i<=5&&(j==3||j==6||(i==2||i==5)&&(j==4||j==5));
                    b.Face(glass?"253946":paint,l[j],h[j],h[j+1],l[j+1]);
                }
                if(i==0||i==7){
                    var pts=i==0?l:h;
                    for(int k=0;k<5;k++){
                        if(i==0)b.Face(paint,pts[k],pts[k+1],pts[9-k],pts[10-k]);
                        else b.Face(paint,pts[10-k],pts[9-k],pts[k+1],pts[k]);
                    }
                }
            }
            void Box(string c,float x,float y,float z,float w,float h,float d)=>b.Box(c,P(x,y,z),P(w,h,d));
            Box("181a22",0,.234f,0,1.68f,.159f,3.92f);
            for(int side=-1;side<=1;side+=2){
                Box("181a22",.795f*side,1.19f,-.139f,.046f,.557f,.105f);
                Box("b8c2c7",.871f*side,.942f,-.24f,.038f,.024f,2.72f);
                Box(paint,.937f*side,1.029f,.786f,.194f,.099f,.153f);
                Box("181a22",.954f*side,1.024f,.701f,.154f,.078f,.025f);
                Box("d1dfed",.557f*side,.742f,2.094f,.379f,.091f,.125f);
                Box("b92126",.497f*side,.751f,-2.143f,.481f,.122f,.166f);
                Box("641d28",.497f*side,.672f,-2.143f,.459f,.052f,.164f);
                Box("181a22",0,.382f,side*2.127f,1.524f,.134f,.144f);
                Box("245499",0,.545f,side*2.203f,.431f,.136f,.025f);
                for(int sign=-1;sign<=1;sign+=2){
                    var center=P(side*.854f,.333f,sign*1.337f);
                    var axis=Vector3.right*side;
                    Vector3 Rad(float angle)=>P(0,Mathf.Sin(angle),Mathf.Cos(angle)*side);
                    for(int i=0;i<20;i++){
                        var a=Rad(i*Mathf.PI/10);var q=Rad((i+1)*Mathf.PI/10);
                        Vector3 O(float x)=>center+axis*x;
                        b.Face("171a1f",O(-.117f)+a*.333f,O(.115f)+a*.333f,O(.115f)+q*.333f,O(-.117f)+q*.333f);
                        b.Face("171a1f",O(.115f),O(.115f)+q*.333f,O(.115f)+a*.333f,O(.115f));
                        b.Face("818894",O(.119f)+a*.199f,O(.119f)+q*.199f,O(.119f)+q*.218f,O(.119f)+a*.218f);
                        if(i%2==0)b.Face("9faab0",O(.12f),O(.12f)+q*.202f,O(.12f)+a*.202f,O(.12f));
                    }
                    Box("acb6bcmetal",side*.923f,.806f,sign*.59f-.31f,.026f,.037f,.184f);
                }
            }
            Box("181a22",0,.584f,2.146f,.743f,.294f,.088f);
            for(int k=0;k<3;k++)Box("88919a",0,.623f+k*.031f,2.197f,.725f,.012f,.008f);
            model=b.Bake(this,"Saloon",null);model.SetActive(false);saloons.Add(paint,model);
        }
        var o=Instantiate(model,parent,false);o.transform.localPosition=pos;o.transform.localRotation=Q(yaw);
        if(pos.y< -3)o.layer=GarageCarLayer;
        o.SetActive(true);
    }
}
