using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    static readonly Vector3 MallBench=P(-3930,.04f,10042);
    static bool AtMallBench(Vector3 p)=>p.y<.17f&&(p-MallBench).sqrMagnitude<144;
    IEnumerable<int> MallSquare(Batch b){
        // Strips stay below walking height and leave a clear line of travel
        // from the NW stair landing along the north side of the avenue.
        if(b!=null){
            b.Box("a2a4a3slate",P(-3963,0,10049),P(268,.068f,52));
            b.Box("a2a4a3slate",P(-3791,0,10057),P(76,.068f,12));
            b.Box("a2a4a3slate",P(-3750,0,10060),P(6,.068f,12));
            for(int i=0;i<3;i++){
                b.Box("737574",P(-3963,.037f,10033+i*15),P(268,.01f,.35f));
                b.Box("d4c8b3",P(-3963,.037f,10033.32f+i*15),P(268,.01f,.18f));
            }
            for(int i=0;i<44;i++){
                var p=P(-4092+i*6,.044f,10048);
                b.Trim(p).Box("707677",p,P(i%4==0?.2f:.041f,.006f,50));
            }
            for(int i=0;i<2;i++)
                b.Box("8b877e",P(-3791,.037f,10052+i*10),P(76,.01f,.43f));
        }else{
            for(int i=-1;i<=1;i++)for(int side=-1;side<=1;side+=2)
                RegisterLamp(P(-3945+i*82+side*5,3.85f,10070+i),2);
        }
        for(int j=0;j<2;j++)for(int i=0;i<17;i++){
            var p=XZ(-4086+16*i,10030+j*28);
            if(Mathf.Abs(p.x+3945)<16||Mathf.Abs(p.x+3863)<10||Mathf.Abs(p.x+4028)<10)continue;
            BusinessGarden(b,p,i+j*5);
            yield return 0;
        }
        for(int j=0;j<5;j++){
            var p=XZ(-3822+j*14,10047);
            BusinessGarden(b,p,j+1);
            yield return 0;
        }
        foreach(int x in new[]{-4067,-3990,-3907}){
            for(int side=-1;side<=1;side+=2)CoffeeTerrace(b,XZ(x+side*3.64f,10064),x==-3990);
            yield return 0;
        }
        if(b==null){
            var seat=financeSeats[3]=new Hull(MallBench,0,1.31f,.35f);
            lowFurniture.Add(seat);walkOnly.Add(seat);
        }else{
            for(int j=0;j<7;j++)b.Box("865337wood",MallBench+P(0,.403f,.24f-j*.086f),P(2.62f,.049f,.078f));
            for(int j=0;j<4;j++)b.Box("97623ewood",MallBench+P(0,.546f+j*.094f,-.3f-j*.021f),P(2.62f,.077f,.046f));
            for(int j=-1;j<=1;j+=2){
                b.Box("354044",MallBench+P(j,.19f,0),P(.13f,.38f,.4f));
                b.Box("354044",MallBench+P(j,.46f,-.4f),P(.084f,.92f,.088f));
            }
        }
    }
    // Outdoor furniture inferred for the pedestrian strip. Keep the open
    // corridor at z=10052 and the entrances unobstructed.
    void CoffeeTerrace(Batch b,Vector3 p,bool red){
        if(b==null){
            var table=new Hull(p,0,1.32f,.72f);
            lowFurniture.Add(table);walkOnly.Add(table);
            Solid(p,.21f,.21f);return;
        }
        var shell=b.Section(p);var detail=b.Trim(p);
        var up=Vector3.up;
        const string frame="423c32metal",fabric="eee1cd";
        RailTube(shell,p,p+up*3.16f,.055f,frame);
        for(int i=0;i<10;i++){
            Vector3 Rim(int j)=>p+RingRay(j*(Mathf.PI/5))*2.19f+up*2.53f;
            var a=Rim(i);var z=Rim(i+1);var peak=p+up*3.08f;
            string colour=red?"a05638":fabric;
            shell.Face(colour,a,peak,z,z);
            shell.Face(colour,z,peak,a,a);
            shell.Face(colour,z,a,a-up*.16f,z-up*.16f);
            RailTube(detail,a-up*.02f,peak-up*.02f,.018f,frame);
        }
        shell.Box("97623ewood",p+up*.81f,P(1.18f,.092f,1.18f));
        shell.Box(frame,p+up*.15f,P(.63f,.22f,.63f));
        for(int s=-1;s<=1;s+=2){
            var c=p+P(s*.96f,0,0);
            shell.Box("865337wood",c+up*.49f,P(.52f,.087f,.56f));
            shell.Box("865337wood",c+P(s*.26f,.82f,0),P(.06f,.31f,.56f));
            for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2)
                RailTube(detail,c+P(.24f*j,0,.25f*k),c+P(.2f*j,j==s?.83f:.48f,.21f*k),.027f,frame);
            detail.Box(fabric,p+P(.31f*s,.94f,.15f*s),P(.082f,.154f,.082f));
        }
    }
    void BusinessGarden(Batch b,Vector3 p,int k){
        var mast=p+P(4.16f,0,0);
        Tree(b,p+P(-1.76f,.38f,0),1.12f+.24f*Mathf.Sin(k*2.23f));
        if(b==null){
            var rail=new Hull(p,0,4.7f,1.24f);
            lowFurniture.Add(rail);walkOnly.Add(rail);
            Solid(mast,.19f,.19f);
            RegisterLamp(mast+P(0,3.52f,0),6);
            return;
        }
        var detail=b.Trim(p);
        b.Box("605e58",p+P(0,.21f,0),P(9.4f,.42f,2.48f));
        b.Box("c8c2b6",p+P(0,.44f,0),P(9.57f,.1f,2.59f));
        b.Box("53493a",p+P(0,.49f,0),P(8.75f,.07f,2.04f));
        Hedge(b,detail,p+P(-.24f,.52f,0),Vector3.right,7.34f,.87f,.51f);
        FlowerDrift(detail,p+P(-.24f,.81f,-.72f),Vector3.right,6.9f);
        b.Box("2a343a",mast+P(0,1.96f,0),P(.19f,3.92f,.19f));
        b.Box(seaPearl,mast+P(0,3.55f,0),P(.23f,.65f,.23f));
        b.Box("2a343a",mast+P(0,3.96f,0),P(.32f,.12f,.32f));
        detail.Box(seaGold,p+P(0,.35f,-1.25f),P(9.32f,.044f,.04f));
    }
}
