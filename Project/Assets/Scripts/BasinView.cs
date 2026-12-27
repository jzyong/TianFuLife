using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.IO;

public partial class Chengdu {
    // Only the optical background sees beyond the normal streamed neighbourhood.
    // No colliders, point lights, reflection probes or additional shadow passes.
    const int BasinLayer=13,FarBlockLayer=14;
    Material reliefMaterial,blockMaterial,plainMaterial;
    Mesh relief;
    float basinDatum;
    int innerCount,outerCount;
    readonly Dictionary<Vector2Int,List<Backdrop>> districts=new();
    readonly struct Backdrop {
        public readonly Vector3 point;
        public readonly float width,depth,height,angle;
        public readonly bool outside;
        public Backdrop(Vector3 p,float w,float d,float h,float a,bool outer){
            point=p;width=w;depth=d;height=h;angle=a;outside=outer;
        }
    }
    void RecordBlock(Vector3 p,float w,float d,float h,float yaw,bool outer=false,bool map=true){
        if(h< (outer?17:8)||w<4||d<4)return;
        if(!outer&&map)mapBlocks.Add(new Hull(p,yaw,w*.5f,d*.5f));
        var cell=Index(p*.25f);
        if(!districts.TryGetValue(cell,out var batch))districts.Add(cell,batch=new());
        batch.Add(new Backdrop(p,w,d,h,yaw,outer));
        if(outer)outerCount++;else innerCount++;
    }
    void HorizonMesh(Mesh mesh,Material material,int layer,string label){
        var root=Root(label,city).gameObject;root.layer=layer;
        root.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=root.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
    }
    void BuildBasin(){
        var shader=Resources.Load<Shader>("ChengduBasin");
        reliefMaterial=new Material(shader);blockMaterial=new Material(shader);
        reliefMaterial.renderQueue=2954;blockMaterial.renderQueue=2956;
        blockMaterial.EnableKeyword("DISTRICT");
        // Land cover classes are data, in metre projection with +Z north.
        var cover=new Texture2D(2560,4096,TextureFormat.RG16,true,true){
            wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4,name="WorldCover 2021"
        };
        cover.SetPixelData(Resources.Load<TextAsset>("Plain").bytes,0);cover.Apply(true,true);
        plainMaterial=new Material(shader){renderQueue=2955};
        plainMaterial.EnableKeyword("PLAIN");plainMaterial.SetTexture("_Cover",cover);
        var plain=new Mesh{name="Chengdu plain"};
        plain.SetVertices(new[]{P(-14400,.018f,-20480),P(-14400,.018f,20480),P(11200,.018f,20480),P(11200,.018f,-20480)});
        plain.SetTriangles(new[]{0,1,2,0,2,3},0);
        HorizonMesh(plain,plainMaterial,BasinLayer,"远郊地表");
        using var reader=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Basin").bytes));
        if(reader.ReadUInt32()!=0x314e4954)throw new InvalidDataException("TIN header");
        int count=reader.ReadInt32(),faces=reader.ReadInt32();basinDatum=reader.ReadSingle();
        var points=new Vector3[count];var triangles=new int[3*faces];
        for(int i=0;i<count;i++)
            points[i]=P(reader.ReadSingle(),reader.ReadSingle()-basinDatum,reader.ReadSingle());
        for(int i=0;i<triangles.Length;i++)triangles[i]=reader.ReadInt32();
        relief=new Mesh{indexFormat=IndexFormat.UInt32,name="Chengdu basin relief"};
        relief.SetVertices(points);relief.SetTriangles(triangles,0);relief.RecalculateNormals();
        HorizonMesh(relief,reliefMaterial,BasinLayer,"川西与龙泉山");
        foreach(var r in Rows("Outskirts"))
            RecordBlock(Point(r[1]),Parse(r[2]),Parse(r[3]),Parse(r[4]),Parse(r[5]),true);
        var v=new List<Vector3>();var uv=new List<Vector2>();var centers=new List<Vector4>();var t=new List<int>();
        foreach(var entry in districts){
            v.Clear();uv.Clear();centers.Clear();t.Clear();
            foreach(var b in entry.Value){
                var rotation=Q(b.angle);
                var x=rotation*Vector3.right*(b.width*.488f);
                var z=rotation*Vector3.forward*(b.depth*.488f);
                var up=Vector3.up*(b.height*.993f);
                var center=new Vector4(b.point.x,b.point.z,b.height,b.outside?1:0);
                int i=v.Count;
                for(int k=0;k<4;k++){
                    var corner=x*(k<2?-1:1)+z*(k==1||k==2?1:-1);
                    v.Add(b.point+corner);v.Add(b.point+corner+up);
                    var s=new Vector2(k<2?0:b.width,k==1||k==2?b.depth:0);
                    uv.Add(s);uv.Add(s);centers.Add(center);centers.Add(center);
                    int a=i+2*k,d=i+2*((k+1)%4);
                    t.Add(a);t.Add(d);t.Add(a+1);t.Add(a+1);t.Add(d);t.Add(d+1);
                }
                t.Add(i+1);t.Add(i+3);t.Add(i+5);t.Add(i+1);t.Add(i+5);t.Add(i+7);
            }
            var mesh=new Mesh{name="Remote district"};
            mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetUVs(1,centers);mesh.SetTriangles(t,0);
            mesh.UploadMeshData(true);
            HorizonMesh(mesh,blockMaterial,FarBlockLayer,"远景 "+entry.Key);
        }
        Debug.Log($"RIDGE mesh {count} faces {faces} datum {basinDatum:F0} inner {innerCount} outer {outerCount} groups {districts.Count}");
        districts.Clear();
    }
    void BasinWeather(){
        plainMaterial.SetFloat("_SkyIndex",s.sky);
        plainMaterial.SetVector("_SunDir",-sunLight.transform.forward);
        reliefMaterial.SetFloat("_SkyIndex",s.sky);
        blockMaterial.SetFloat("_SkyIndex",s.sky);
        reliefMaterial.SetVector("_SunDir",-sunLight.transform.forward);
        blockMaterial.SetVector("_SunDir",-sunLight.transform.forward);
    }
}

public partial class Chengdu {
    bool spotting;
    float glassPower=8;
    float SightFov=>2*Mathf.Rad2Deg*Mathf.Atan(Mathf.Tan(34*Mathf.Deg2Rad)/glassPower);
    void Spot(bool held,float wheel){
        bool live=held&&walking&&!riding&&!touring&&ridingLift==null&&!footBelow&&!park;
        if(spotting!=live)cameraArm=-1;
        spotting=live;
        if(live)glassPower=Mathf.Clamp(glassPower*Mathf.Pow(1.18f,wheel),2,16);
    }
    void SightHud(float width){
        float center=width*.5f;
        float yaw=Mathf.Repeat(lookYaw,360);
        int heading=Mathf.RoundToInt(yaw)%360;
        string compass=(Mathf.RoundToInt(yaw/45)%8) switch {
            0=>"北",1=>"东北",2=>"东",3=>"东南",4=>"南",5=>"西南",6=>"西",_=>"西北"
        };
        RectFill(center-184,21,368,62,Ink);
        RectFill(center-1,64,2,16,Gold);
        int stride=glassPower<5?5:glassPower<12?2:1;
        float scale=360/Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
        for(int i=-28;i<=28;i++){
            int bearing=heading+i;
            if(bearing%stride!=0)continue;
            float pos=scale*Mathf.Tan((bearing-yaw)*Mathf.Deg2Rad);
            if(Mathf.Abs(pos)<168)RectFill(center+pos,65,1,bearing%(stride*2)==0?11:6,Pale);
        }
        TextAt(center-168,30,compass+"    "+heading.ToString("000")+"°",18,Mint,105);
        TextAt(center-58,30,glassPower.ToString("0.0")+" ×",18,Color.white,116,TextAnchor.MiddleCenter);
        TextAt(center+68,30,SkyName,16,Gold,100,TextAnchor.MiddleRight);
        for(int k=-1;k<=1;k+=2){
            RectFill(center+(k<0?-17:6),360,11,1,Color.white);
            RectFill(center,360+(k<0?-17:6),1,11,Color.white);
        }
        RectFill(center-250,649,500,40,Ink);
        TextAt(center-250,655,"滚轮   变焦      鼠标   环视      K   天色      P   隐藏      松开 V   返回",15,Color.white,500,TextAnchor.MiddleCenter);
        TextAt(width-341,685,"© OpenStreetMap contributors  ·  ODbL",11,Color.white,320,TextAnchor.MiddleRight);
    }
}
