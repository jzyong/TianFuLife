using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    const string CityOffice="356079office";
    Material officePainter;
    const string CityRetail="486973display";
    RenderTexture officeSheet,shopSheet;
    int officeState=-1;
    void OfficeLight(bool dusk){
        int state=dusk?1:0;
        if(officeSheet&&officeSheet.IsCreated()&&shopSheet.IsCreated()&&state==officeState)return;
        if(!officeSheet){
            officePainter=new Material(Resources.Load<Shader>("JiaoziOffice"));
            officeSheet=new RenderTexture(1024,1024,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                name="交子大道 · 写字楼",useMipMap=true,autoGenerateMips=true,
                wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4
            };
            shopSheet=new RenderTexture(1024,512,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                name="交子大道 · 橱窗",useMipMap=true,autoGenerateMips=true,
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4
            };
        }
        var previous=RenderTexture.active;
        officePainter.SetFloat("_Dusk",state);
        officePainter.SetFloat("_Store",0);
        Graphics.Blit(null,officeSheet,officePainter);
        officePainter.SetFloat("_Store",1);
        Graphics.Blit(null,shopSheet,officePainter);
        RenderTexture.active=previous;
        var skin=Mat(CityOffice);
        skin.SetTexture("_BaseColorMap",officeSheet);
        skin.SetColor("_BaseColor",Color.white);
        skin.SetFloat("_Smoothness",.83f);
        skin.SetFloat("_Metallic",.36f);
        skin.SetFloat("_AlbedoAffectEmissive",1);
        skin.SetColor("_EmissiveColor",dusk?Color.white*1020:Color.black);
        var shop=Mat(CityRetail);
        shop.SetTexture("_BaseColorMap",shopSheet);
        shop.SetColor("_BaseColor",Color.white);
        shop.SetFloat("_Smoothness",.71f);shop.SetFloat("_Metallic",.27f);
        shop.SetFloat("_AlbedoAffectEmissive",1);
        shop.SetColor("_EmissiveColor",dusk?Color.white*1470:Color.black);
        officeState=state;
    }

    // This glazed plinth is shared by commercial blocks. Keep the shop backs
    // on the traced boundary. Door recesses, transoms and hardware are trim.
    static void RetailFront(Batch b,Vector3 a,Vector3 z,float h,bool entrance){
        float span=Vector3.Distance(a,z);var f=(z-a)/span;var n=-Right(f);
        float yaw=Yaw(f);
        Vector3 V(float x,float y,float outwards)=>a+f*x+Vector3.up*y+n*outwards;
        int bays=Mathf.Max(1,Mathf.RoundToInt(span/2.14f));
        float w=span/bays;
        b.Face("213039",a,z,V(span,h,0),V(0,h,0));
        b.Box("414a50",V(span*.5f,.19f,.035f),P(.16f,.38f,span),yaw);
        b.Box("354854metal",V(span*.5f,h-.28f,.053f),P(.18f,.56f,span),yaw);
        var trim=b.Trim((a+z)*.5f);
        int seed=Mathf.Abs(Mathf.RoundToInt(a.x+a.z));
        for(int i=0;i<bays;i++){
            float x=w*(i+.5f);
            var center=V(x,h*.5f-.09f,.064f);
            int choice=(seed+i/3*3)%8;
            var du=f*(w*.494f);var dv=Vector3.up*((h-.95f)*.5f);
            float u=choice%4+(i%3)*.32f+.02f,v=choice/4;
            b.Curtain(CityRetail,center-du-dv,center+du-dv,center+du+dv,center-du+dv,
                u*.25f,(u+.32f)*.25f,(v+.02f)*.5f,(v+.98f)*.5f,n,n);
            trim.Box("5a676dmetal",V(i*w,h*.5f,.14f),P(.18f,h,.078f),yaw);
            trim.Box("5a676dmetal",V(x,2.88f,.12f),P(.14f,.072f,w),yaw);
            if(entrance&&Mathf.Abs(x-span*.5f)<3.8f){
                trim.Box("cab99bmetal",V(x,1.46f,.18f),P(.088f,2.84f,.054f),yaw);
                for(int j=-1;j<=1;j+=2)trim.Box("d4bd8bmetal",V(x+j*.126f,1.27f,.26f),P(.075f,.97f,.048f),yaw);
            }else if(i%3==0){
                trim.Box("a68e70metal",V(x,h*.5f,.14f),P(.22f,h,.21f),yaw);
            }
        }
        if(span<8)return;
        if(!entrance){
            if(seed%3!=0){
                string shade=seed%3==1?"475652":"835141";
                var low=V(.4f,3.26f,1.69f);
                var high=V(.4f,4.16f,.09f);
                var width=f*(span-.8f);
                b.Face(shade,low,low+width,high+width,high);
                b.Face(shade,high,high+width,low+width,low);
                b.Box(shade,V(span*.5f,3.17f,1.69f),P(.09f,.24f,span-.8f),yaw);
                b.Box(seaPearl,V(span*.5f,3.05f,1.69f),P(.1f,.037f,span-.8f),yaw);
                for(int i=1;i<bays;i+=2)RailTube(trim,V(i*w,3.26f,1.69f),V(i*w,2.83f,.11f),.034f,"4e5051");
            }
            return;
        }
        float length=Mathf.Min(16,span*.82f);
        b.Box("42535c",V(span*.5f,4.45f,1.66f),P(3.65f,.32f,length),yaw);
        b.Box(seaGold,V(span*.5f,4.38f,3.5f),P(.055f,.072f,length),yaw);
        for(int side=-1;side<=1;side+=2){
            float x=span*.5f+side*(length*.5f-.18f);
            b.Box("b79368metal",V(x,2.16f,.27f),P(.4f,4.32f,.37f),yaw);
            b.Box(bridgeAmber,V(x,2.16f,.48f),P(.06f,4.32f,.069f),yaw);
            b.Box(seaPearl,V(span*.5f+side*length*.22f,4.2f,2.93f),P(.18f,.076f,length*.38f),yaw);
        }
        for(int j=-4;j<=4;j++)trim.Box("b79368metal",V(span*.5f+j*length*.1f,4.23f,1.74f),P(3.38f,.138f,.053f),yaw);
    }

    static void OfficePanels(Batch b,Vector3 a,Vector3 z,Vector3 topZ,Vector3 topA,int bays,int start,int floors,int seed){
        var normal=Vector3.Cross(z-a,topA-a).normalized;
        b.Curtain(CityOffice,a,z,topZ,topA,seed/24f,(seed+bays)/24f,start/16f,(start+floors)/16f,normal,normal);
    }
    // Oriented in XZ so the cross product of the edge and world up faces out.
    // Every pair of consecutive vertices in the survey is a long side.
    IEnumerable<int> CrystalTower(Batch b,Vector3[] ring){
        const int levels=26;
        const float floor=3.63f,h=levels*floor;
        var up=Vector3.up;var mid=Vector3.zero;
        for(int j=0;j<8;j++)mid+=ring[j]/8;
        if(b==null){
            RecordBlock(mid,47,39,h,-2);
            for(int i=0;i<8;i++){
                var edge=ring[i+1]-ring[i];
                Solid((ring[i]+ring[i+1])*.5f,.52f,edge.magnitude+.22f,Yaw(edge));
            }
            Solid(mid,41,33,-2);
            RegisterLamp(mid+P(0,4,22),6);
            for(int i=-2;i<=2;i++)if(i!=0)BusinessGarden(null,XZ(-3600+12*i,9946),i);
            yield break;
        }
        b.Box("a2a4a3slate",P(-3600,0,9940),P(60,.068f,23));
        for(int i=-2;i<=2;i++)if(i!=0){
            BusinessGarden(b,XZ(-3600+12*i,9946),i);
            yield return 0;
        }
        var shell=b.Section(mid);
        var trim=b.Trim(mid);
        // Cut each glass corner into an angled facet near the crown. Keep the
        // ground boundary fixed so that the collision and the door still meet.
        Vector3 Corner(int i,int level){
            int index=i%8;var p=ring[index];
            float cut=level==26?(index%4<2?8.5f:10.25f):level==2?1.55f:0;
            return p+(ring[index^1]-p).normalized*cut+up*(level*floor);
        }
        for(int i=0;i<8;i++){
            int a=i+1,z=i;
            float span=Vector3.Distance(ring[a],ring[z]);
            var f=(ring[z]-ring[a]).normalized;var n=-Right(f);
            RetailFront(b,ring[a],ring[z],floor*2,i==6);
            for(int level=2;level<=26;){
                int next=level==2?6:level==6?19:26;
                var p=Corner(a,level);var q=Corner(z,level);var t=Corner(z,next);var u=Corner(a,next);
                int bays=Mathf.Max(3,Mathf.RoundToInt((Vector3.Distance(p,q)+Vector3.Distance(t,u))/3.18f));
                OfficePanels(shell,p,q,t,u,bays,level,next-level,i*5);
                if(i%2==1){
                    RailTube(shell,p,u,.13f,"91a5afmetal");
                    RailTube(shell,q,t,.13f,"91a5afmetal");
                    RailTube(shell,p+n*.105f,u+n*.105f,.078f,bridgeBlue);
                    RailTube(shell,q+n*.105f,t+n*.105f,.078f,bridgeBlue);
                }else{
                    for(int rib=2;rib<bays;rib+=3){
                        float ratio=rib/(float)bays;
                        RailTube(trim,Vector3.Lerp(p,q,ratio)+n*.05f,Vector3.Lerp(u,t,ratio)+n*.05f,.054f,"79858bmetal");
                    }
                }
                if(next==26)break;
                level=next;
            }
            var x=Corner(a,26);var y=Corner(z,26);
            shell.Face("596272",y,x,mid+up*h,mid+up*h);
            RailTube(shell,x,y,.18f,"97a8afmetal");
            RailTube(shell,x+up*.13f,y+up*.13f,.089f,bridgeWhite);
            if(span>12)yield return 0;
        }
        shell.Box("475d69",mid+up*(h+1.18f),P(21,2.36f,14),-2);
        for(int j=-1;j<=1;j++)shell.Box("91a5afmetal",mid+P(j*5,h+2.62f,0),P(3.36f,.54f,8),-2);
    }
    // Other nearby office blocks retain their existing collision and height.
    static void BusinessBlock(Batch b,Vector3 mid,float width,float depth,float height,float yaw){
        var rot=Q(yaw);
        var shell=b.Section(mid);
        int floors=Mathf.Max(4,Mathf.RoundToInt((height-6)/3.73f));
        var up=Vector3.up;
        for(int k=0;k<4;k++){
            var n=rot*Q(90*k)*Vector3.forward;
            var f=Right(n);
            float span=k%2==0?width:depth;
            var at=mid+n*(k%2==0?depth:width)*.5f;
            var a=at-f*span*.5f;var z=at+f*span*.5f;
            shell.Face("213039",a,z,z+up*6,a+up*6);
            OfficePanels(shell,a+up*6,z+up*6,z+up*height,a+up*height,Mathf.CeilToInt(span/1.74f),0,floors,k*7);
            for(int i=0;i<3;i++){
                float h=i==0?6:i==1?height-.18f:height*.68f;
                shell.Box("96a3a8metal",at+up*h,P(span,.34f,.39f),Yaw(n));
            }
            int piers=Mathf.CeilToInt(span/7);
            for(int j=0;j<=piers;j++)
                shell.Box("a7a5a0",a+f*(j*span/piers)+up*3,P(.43f,6,.47f),Yaw(n));
        }
        shell.Box("596272",mid+up*height,P(width,.17f,depth),yaw);
        shell.Box("788086",mid+up*(height+1.17f),P(width*.6f,2.32f,depth*.58f),yaw);
    }
}
