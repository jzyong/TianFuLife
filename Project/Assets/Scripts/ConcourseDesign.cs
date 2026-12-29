using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public partial class Chengdu {
    // Standard-section envelope, finishes and fit-out inferred. One mesh per
    // structural bay group, pooled ceiling lights, no colliders on street rays.
    const float MetroEV=10.45f;
    IndirectLightingController stationBounce;
    readonly Light[] concourseLights=new Light[16];
    void MetroLighting(){
        // Attenuate the outdoor sky probe independently from the ceiling lights.
        float skyScale=Mathf.Pow(2,10.17f-dome.exposure.value);
        stationBounce.indirectDiffuseLightingMultiplier.Override(skyScale);
        stationBounce.reflectionLightingMultiplier.Override(skyScale*.56f);
        float z=MetroSpace(foot).z;
        int first=Mathf.Clamp(Mathf.RoundToInt(z/8)-4,-14,7);
        for(int i=0;i<concourseLights.Length;i++){
            var lamp=concourseLights[i];
            float at=(first+i/2)*8;
            lamp.transform.position=MetroWorld(i%2==0?-5:5,3.63f,at);
            lamp.intensity=20200*Mathf.Clamp01((29-Mathf.Abs(z-at))/6);
        }
    }
    System.Collections.Generic.IEnumerator<int> stationBuilder;
    void PrepareConcourse(bool complete){
        if(stationBuilder==null){
            if(stationInterior)return;
            stationBuilder=BuildConcourse();
        }
        do {
            if(stationBuilder.MoveNext())continue;
            stationBuilder.Dispose();stationBuilder=null;
            return;
        }while(complete);
    }
    void ApproachConcourse(){
        if(stationInterior&&stationBuilder==null)return;
        foreach(var portal in wanDoors){
            if((portal.p-foot).sqrMagnitude>22*22)continue;
            PrepareConcourse(false);return;
        }
    }
    System.Collections.Generic.IEnumerator<int> BuildConcourse(){
        stationInterior=Root("万安站 B1",city);
        stationInterior.gameObject.SetActive(false);
        var lighting=stationInterior.gameObject.AddComponent<UnityEngine.Rendering.Volume>();
        lighting.priority=15;lighting.isGlobal=true;
        stationBounce=lighting.profile.Add<IndirectLightingController>();
        for(int i=0;i<concourseLights.Length;i++){
            var obj=Root("站厅照明",stationInterior).gameObject;
            var l=concourseLights[i]=obj.AddComponent<Light>();l.type=LightType.Point;
            obj.AddComponent<HDAdditionalLightData>();l.shadows=LightShadows.None;
            l.color=new Color(1,.967f,.898f);l.range=13;
        }
        void Solid(float x,float z,float w,float d)=>metroWalls.Add(new Hull(MetroWorld(x,0,z),MetroYaw,w*.5f,d*.5f));
        const string white="dddcd3",steel="b5b9bametal",dark="182935",line="955328",stone="babbb7showfloor",tactile="d9ac48";
        var east=metroRotation*Vector3.right;
        var north=metroRotation*Vector3.forward;
        var b=new Batch();
        void Box(string id,float x,float y,float z,float w,float h,float d)=>b.Box(id,MetroWorld(x,y,z),P(w,h,d),MetroYaw);
        void Flush(string key){b.Bake(this,key,stationInterior);b=new Batch();}
        for(int section=-4;section<=4;section++){
            float z=section*26,length=Mathf.Abs(section)==4?25.5f:26;
            if(section!=0)z+=Mathf.Sign(section)*(length-26)*.5f;
            Box(stone,0,-.11f,z,21.1f,.22f,length);
            Box(dark,0,4.43f,z,21.1f,.21f,length);
            if(section!=0&&Mathf.Abs(section)==4)Box(white,0,2.18f,Mathf.Sign(section)*116.42f,21.1f,4.36f,.16f);
            for(int i=-10;i<=10;i++)Box("93999a",i,.002f,z,.011f,.004f,length);
            for(int i=-13;i<13;i++)Box("93999a",0,.0021f,section*26+i,21.1f,.004f,.012f);
            for(int side=-1;side<=1;side+=2){
                Box(white,10.45f*side,2.13f,z,.2f,4.26f,length);
                Box(dark,10.34f*side,.18f,z,.05f,.36f,length);
                Box(line,10.34f*side,2.99f,z,.055f,.28f,length);
                Box(glowLine,10.34f*side,3.22f,z,.06f,.032f,length);
                Box("788383",9.57f*side,.006f,z,.48f,.012f,length);
                Box(white,side*5,4.01f,z,5.3f,.27f,length);
                for(int j=-1;j<=1;j++){
                    Box(steel,side*5+2.14f*j,3.86f,z,.246f,.05f,length);
                    Box(frost,side*5+2.14f*j,3.82f,z,.143f,.043f,length);
                }
                for(int i=-6;i<=6;i++){
                    Box("90989b",10.34f*side,1.66f,section*26+i*2,.033f,2.79f,.026f);
                    Box("acb1b2",side*5,3.868f,section*26+i*2,5.3f,.022f,.023f);
                }
                for(int j=0;j<10;j++)
                    Box(j%3==0?line:steel,side*(7.92f+j*.245f),4,z,.122f,.47f,length);
            }
            for(int j=-9;j<=9;j++)Box(j%4==0?line:steel,j*.246f,4,z,.119f,.53f,length);
            Flush("站厅结构 "+section);yield return 0;
        }
        // Continuous spine and four cross-passages in the unpaid zone.
        for(int i=-1;i<=1;i++)Box(tactile,5+.1f*i,.012f,1,.061f,.018f,216);
        foreach(float z in new[]{-107f,-87f,109f}){
            float width=z>0?10:14;
            for(int i=-1;i<=1;i++)Box(tactile,0,.012f,z+i*.1f,width,.019f,.061f);
            for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++)Box(tactile,5+.091f*i,.024f,z+.091f*j,.054f,.016f,.054f);
        }
        Solid(-4.65f,0,11.3f,148);
        for(int i=-9;i<=9;i++){
            float z=i*8;
            for(int side=-1;side<=1;side+=2){
                float x=side*1.72f;
                Solid(x,z,.97f,1.09f);
                Box(white,x,2,z,.94f,4,1.06f);
                Box("758188",x,.012f,z,1.32f,.022f,1.46f);
                Box(dark,x,.026f,z,1.12f,.028f,1.24f);
                Box(steel,x,.21f,z,.98f,.42f,1.1f);
                Box(line,x,2.78f,z,.966f,.39f,1.084f);
                Box(glowLine,x,2.541f,z,.958f,.048f,1.071f);
                for(int j=-1;j<=1;j+=2)Box(steel,x,1.5f,z+j*.445f,.949f,2.16f,.059f);
            }
            if(i%3==0){
                Inscription(b,"万安",MetroWorld(2.21f,1.76f,z),.35f,north,dark);
                Inscription(b,"WAN AN",MetroWorld(2.21f,1.42f,z),.16f,north,line);
            }
            for(int j=-1;j<=1;j++){
                float v=z+2*j;
                if(Mathf.Abs(v)>=74)continue;
                Box("789497shopglass",.97f,.65f,v,.044f,1.04f,1.97f);
                Box(steel,.97f,.655f,v-1,.07f,1.31f,.07f);
                Box(steel,.97f,1.2f,v,.081f,.065f,2);
            }
            if(i<9){
                Box("789497shopglass",.97f,.65f,z+4,.044f,1.04f,1.97f);
                Box(steel,.97f,.655f,z+3,.07f,1.31f,.07f);
                Box(steel,.97f,1.2f,z+4,.081f,.065f,2);
            }
            if(i%5==0){Flush("站厅隔断 "+i);yield return 0;}
        }
        // Ticket kiosks, backlit landscape frieze and service counter.
        for(int k=-2;k<=2;k++){
            float z=k*32;
            Solid(9.71f,z,1.28f,4.46f);
            Box(dark,9.59f,1.06f,z,1,2.12f,4.42f);
            Box(line,9.45f,2.32f,z,1.26f,.51f,4.52f);
            Inscription(b,"售票",MetroWorld(8.8f,2.32f,z+.57f),.35f,-north,frost);
            Inscription(b,"TICKETS",MetroWorld(8.8f,2.32f,z-.72f),.227f,-north,frost);
            for(int j=-1;j<=1;j++){
                float v=z+j*1.36f;
                Box(steel,9.1f,1,v,.25f,1.97f,1.29f);
                Box(dark,8.95f,1.41f,v,.07f,.91f,1.19f);
                Box("2a818e!",8.9f,1.4f,v,.06f,.53f,.66f);
                for(int u=-1;u<=1;u++)Box(frost,8.86f,1.4f+u*.1f,v,.02f,.025f,.46f);
                Box(dark,8.91f,.62f,v,.2f,.26f,.69f);
                Box(steel,8.8f,.49f,v,.31f,.08f,.82f);
            }
            if(k==2)break;
            Box(dark,10.26f,1.64f,z+16,.14f,2.36f,15.5f);
            Box("c7d5ca",10.17f,1.64f,z+16,.07f,2.21f,15.31f);
            for(int j=0;j<3;j++){
                Vector3 Ridge(int t)=>MetroWorld(10.1f-j*.036f,1.9f-.38f*j+.28f*Mathf.Sin(t*.29f+2*j)+.1f*Mathf.Cos(t*.68f),z+8.38f+t*.254f);
                for(int t=0;t<60;t++){
                    var a=Ridge(t);var c=Ridge(t+1);
                    b.Face(j==0?"90a7ab":j==1?"537784":"264353",c,a,a+Vector3.up*(MetroFloor+.55f-a.y),c+Vector3.up*(MetroFloor+.55f-c.y));
                    RailTube(b,a,c,.012f,"bd954dmetal");
                }
            }
            Inscription(b,"万安",MetroWorld(9.96f,2.14f,z+21),.63f,-north,dark);
            Flush("山水墙 "+k);yield return 0;
        }
        for(int side=-1;side<=1;side+=2){
            float gate=side*73;
            for(int k=0;k<8;k++){
                float x=-9.45f+k*1.08f;
                Box(steel,x,.49f,gate,.32f,.98f,1.82f);
                Box(dark,x,1.01f,gate,.34f,.13f,1.83f);
                Box("60e5aa!",x,.86f,gate+.92f*side,.17f,.09f,.03f);
                if(k<7)Box("718d9dshopglass",x+.54f,.61f,gate,.73f,.87f,.06f);
            }
            Box(dark,-.24f,1.39f,gate,2.44f,2.78f,1.86f);
            Box(steel,-.24f,.96f,gate,2.49f,.14f,2);
            Box("577688pane",-.24f,1.64f,gate,2.48f,1.12f,1.9f);
            Inscription(b,"服务中心",MetroWorld(-.24f,2.46f,gate+side*.943f),.32f,-east*side);
        }
        for(int i=-2;i<=2;i++){
            float z=i*32+12;
            Box(dark,5,2.95f,z,5.17f,.77f,.19f);
            for(int side=-1;side<=1;side+=2){
                Box(steel,5+side*1.92f,3.57f,z,.048f,.67f,.048f);
                Vector3 At(float x,float y)=>MetroWorld(5+side*x,y,z-side*.116f);
                Box(line,5-side*2.17f,2.95f,z,.69f,.71f,.206f);
                Inscription(b,"6",At(-2.17f,2.95f),.61f,east*side,frost);
                Inscription(b,"出口",At(-1.19f,3.04f),.33f,east*side);
                Inscription(b,"EXIT",At(-1.19f,2.74f),.176f,east*side);
                Inscription(b,side>0?"A D":"B1 B2",At(side>0?.56f:.03f,2.95f),.405f,east*side,frost);
                if(side<0)Inscription(b,"C1 C2",At(1.3f,2.95f),.405f,east*side,frost);
                RailTube(b,At(2.15f,2.76f),At(2.15f,3.14f),.032f,glowLine);
                for(int k=-1;k<=1;k+=2)RailTube(b,At(2.15f,3.14f),At(2.15f+k*.16f,2.98f),.031f,glowLine);
            }
        }
        Flush("闸机与指引");yield return 0;
        for(int i=0;i<metroLandings.Length;i++){
            var p=metroLandings[i];var outDir=Outward(p);var across=Right(outDir);
            var right=metroRotation*across;float yaw=MetroYaw+Yaw(outDir);
            Vector3 At(float x,float h,float z)=>metroBase+metroRotation*(p+across*x+Vector3.up*h+outDir*z);
            void Part(string id,float x,float h,float z,float w,float height,float d)=>b.Box(id,At(x,h,z),P(w,height,d),yaw);
            metroWalls.Add(new Hull(At(0,0,3.33f),yaw,2.68f,1.84f));
            Part(dark,0,1.79f,3.27f,5.41f,3.59f,.21f);
            for(int j=0;j<6;j++){
                Part("425562",0,1.06f+j*.157f,3.13f,4.85f,.146f,.074f);
                Part(steel,0,1.135f+j*.157f,3.122f,4.85f,.013f,.076f);
            }
            Part(frost,0,2.55f,3.13f,4.31f,.07f,.09f);
            for(int k=-1;k<=1;k+=2){
                Part(steel,k*2.59f,1.48f,1.41f,.24f,2.85f,.12f);
                Part(line,k*2.59f,.74f,1.33f,.25f,.19f,.06f);
            }
            Part(dark,0,3.08f,1.48f,5.46f,.91f,.36f);
            Part(line,-1.89f,3.08f,1.28f,1.51f,.84f,.08f);
            Inscription(b,wanDoors[i].code,At(-1.89f,3.08f,1.223f),.74f,right,frost);
            Inscription(b,"出口",At(-.24f,3.08f,1.28f),.54f,right);
            Inscription(b,"EXIT",At(1.38f,3.08f,1.28f),.43f,right);
            Part(tactile,0,.014f,1.19f,4.9f,.023f,.33f);
            for(int j=0;j<6;j++){
                Part("868e90",0,.075f+.158f*j,1.64f+.278f*j,5,.154f,.277f);
                Part(steel,0,.151f+.158f*j,1.514f+.278f*j,5,.016f,.038f);
            }
            for(int j=-1;j<=1;j++){
                if(j!=0){
                    Part(white,j*2.59f,1.37f,2.33f,.23f,2.74f,1.79f);
                    Part(frost,j*2.466f,2.46f,2.33f,.034f,.059f,1.78f);
                }
                RailTube(b,At(j*2.27f,1.01f,1.42f),At(j*2.27f,1.98f,3.21f),.042f,steel);
                Part(steel,j*2.27f,.5f,1.44f,.065f,1,.065f);
            }
        }
        Flush("六处出站楼梯");yield return 0;
        ConcourseLifts(b);Flush("站厅电梯");
    }
}
