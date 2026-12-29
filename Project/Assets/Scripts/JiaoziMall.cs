using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    // The footprint turns back at the east end. The south forecourt stays
    // open to the ring. Facet depths and entrance bays are design estimates.
    IEnumerable<int> FoldedMall(Batch b,Vector3[] r){
        const float h=33,plinth=6.4f;
        var up=Vector3.up;
        var center=(r[1]+r[8])*.5f;
        var east=(r[8]+r[10])*.5f;
        if(b==null){
            RecordBlock(center,262,70,h,-.56f);
            RecordBlock(east,66,38,h,-.56f);
            Solid(center,261,69,-.56f);Solid(east,65,37,-.56f);
        }else{
            var shell=b.Section(center);
            for(int j=0;j<=12;j++){
                if(j==9||j==10)continue;
                shell.Face("596272",r[j]+up*h,r[j==8?11:j+1]+up*h,center+up*h,center+up*h);
            }
            shell.Face("596272",r[8]+up*h,r[9]+up*h,r[10]+up*h,r[11]+up*h);
            for(int k=-2;k<=2;k++){
                var p=center+P(k*47,h,0);
                shell.Box("adada6",p+up*.48f,P(31,.94f,21));
                shell.Box("335365pane",p+up*1.02f,P(30,.15f,20));
                for(int i=-6;i<=6;i++)shell.Box("bac1bfmetal",p+P(i*2.41f,1.2f,0),P(.17f,.3f,20.4f));
                shell.Box("8b9394",p+P(0,1,21),P(18,2,6));
            }
        }
        for(int edge=0;edge<13;edge++){
            var start=r[edge];var end=r[edge+1];var f=(end-start).normalized;var n=-Right(f);
            if(b==null){
                Solid((start+end)*.5f,.54f,Vector3.Distance(start,end)+.28f,Yaw(f));
                continue;
            }
            bool front=edge==12||edge==0||edge==1||edge==11;
            int count=Mathf.Max(1,Mathf.RoundToInt(Vector3.Distance(start,end)/(front?20:32)));
            for(int j=0;j<count;j++){
                var a=Vector3.Lerp(start,end,j/(float)count);
                var z=Vector3.Lerp(start,end,(j+1f)/count);
                var mid=(a+z)*.5f;
                var shell=b.Section(mid);
                bool atrium=edge==12&&(j==1||j==5||j==9);
                if(front)RetailFront(b,a,z,plinth,atrium);
                var A=a+up*plinth;var B=z+up*plinth;
                var C=z+up*h;var D=a+up*h;
                if(!front){
                    shell.Face("aba69b",a,z,C,D);
                    OfficePanels(shell,A+n*.08f,B+n*.08f,C+n*.08f,D+n*.08f,15,0,6,j+edge);
                }else if(atrium){
                    OfficePanels(shell,A,B,C,D,12,0,5,j*3);
                    for(int k=0;k<=12;k++){
                        var v=Vector3.Lerp(A,B,k/12f);
                        RailTube(shell,v+n*.17f,v+n*.17f+up*(h-plinth),.15f,"ab956fmetal");
                    }
                    for(int k=0;k<=5;k++){
                        var offset=n*.21f+up*((h-plinth)*k/5);
                        RailTube(shell,A+offset,B+offset,.21f,"a89a80metal");
                    }
                    if(j==5)MallSign(shell,mid+up*13.2f+n*.68f,-f);
                }else{
                    int key=j+edge*3;
                    var peak=Vector3.Lerp(A,B,key%2==0?.33f:.61f)+up*(10+5*Mathf.Sin(key*1.7f))+n*(3.1f+1.46f*Mathf.Cos(key));
                    var trim=b.Trim(mid);
                    void Panel(Vector3 u,Vector3 v,string mat,bool lit){
                        shell.Face(mat,u,v,peak,peak);
                        var normal=Vector3.Cross(v-u,peak-u).normalized;
                        var offset=normal*.024f;
                        for(int i=1;i<10;i++){
                            float t=i*.1f;
                            var x=Vector3.Lerp(u,peak,t);var y=Vector3.Lerp(v,peak,t);
                            var dy=(peak-x).normalized*.044f;
                            trim.Face("7d756bmetal",x+offset,y+offset,y+offset+dy,x+offset+dy);
                        }
                        RailTube(shell,u+n*.05f,peak+n*.05f,lit?.077f:.045f,lit?seaGold:"877969metal");
                    }
                    Panel(A,B,"b09d80metal",true);
                    Panel(B,C,"dfd8c9metal",false);
                    Panel(C,D,"f0e8d8metal",true);
                    Panel(D,A,"c8b9a0metal",key%3==2);
                }
                RailTube(shell,C,D,.22f,"c9c5b9metal");
                if(front)RailTube(shell,A,B,.121f,seaPearl);
                yield return 0;
            }
        }
        foreach(int k in MallSquare(b))yield return k;
    }

    static void MallSign(Batch shell,Vector3 p,Vector3 east){
        void Stroke(float a,float y,float x,float z){
            RailTube(shell,p+east*a+Vector3.up*y,p+east*x+Vector3.up*z,.27f,bridgeWhite);
        }
        void U(float x){
            Stroke(x,2,x,-1.15f);Stroke(x,-1.15f,x+.72f,-2);
            Stroke(x+.72f,-2,x+2.25f,-2);Stroke(x+2.25f,-2,x+3,-1.15f);
            Stroke(x+3,-1.15f,x+3,2);
        }
        U(-7.92f);U(.62f);
        Stroke(-3.58f,-2,-3.58f,2);Stroke(-3.58f,2,-.59f,2);Stroke(-3.58f,.04f,-1.32f,.04f);
        Stroke(4.92f,-2,4.92f,2);Stroke(4.92f,2,7.92f,-2);Stroke(7.92f,-2,7.92f,2);
    }
}
