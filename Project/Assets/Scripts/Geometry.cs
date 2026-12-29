using System;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public partial class Chengdu {
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static Vector3 XZ(float x,float z)=>P(x,0,z);
    static Vector3 Flat(Vector3 a)=>XZ(a.x,a.z);
    static Vector3 Right(Vector3 d)=>Vector3.Cross(Vector3.up,d).normalized;
    static Quaternion Q(float y)=>Quaternion.Euler(0,y,0);
    static float Yaw(Vector3 d)=>Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
    static float Parse(string s)=>float.Parse(s,CultureInfo.InvariantCulture);
    static Vector3 Point(string s){var v=s.Split(',');return XZ(Parse(v[0]),Parse(v[1]));}
    static Color ColorOf(string c){ColorUtility.TryParseHtmlString("#"+c.Substring(0,6),out var value);return value;}
    readonly Dictionary<string,Material> palette=new Dictionary<string,Material>();
    Material Mat(string id){
        if(palette.TryGetValue(id,out var m))return m;
        if(id=="fffffforchard"){
            // Dedicated palette entry, with the HDRP normal and mask variants enabled.
            m=new Material(Resources.Load<Material>("Surfaces/Pores")){name=id};
            m.SetColor("_BaseColor",Color.white);
            m.SetTexture("_BaseColorMap",Resources.Load<Texture2D>("Surfaces/XiaomanFruit"));
            m.SetTexture("_NormalMap",Resources.Load<Texture2D>("Surfaces/XiaomanNormal"));
            m.SetTexture("_MaskMap",Resources.Load<Texture2D>("Surfaces/XiaomanMask"));
            m.SetFloat("_NormalScale",.72f);
            palette.Add(id,m);return m;
        }
        if(id.EndsWith("stripe")){
            m=new Material(Resources.Load<Shader>("LaneCover")){name=id};
            m.SetColor("_Ink",ColorOf(id));
            m.SetTexture("_Grain",Resources.Load<Texture2D>("Surfaces/LanePigment"));
            palette.Add(id,m);return m;
        }
        if(id=="ffffffroots"){
            var hair=Resources.Load<Material>("Surfaces/PortraitHair");
            if(hair){
                m=new Material(hair){name=id};
                palette.Add(id,m);return m;
            }
        }
        if(id.EndsWith("spray")){
            m=new Material(Resources.Load<Material>("Surfaces/Spray")){name=id};
            if(id.StartsWith("ginkgo")){
                m.SetTexture("_BaseColorMap",Resources.Load<Texture2D>("Surfaces/Ginkgo"));
                m.SetColor("_BaseColor",FanTint(id));
            }else m.SetColor("_BaseColor",id=="b96547spray"?new Color(1.24f,.52f,.36f):id=="63855aspray"?new Color(.64f,.74f,.69f):
                id=="89a267spray"?new Color(.83f,.89f,.78f):new Color(1,1,.91f));
            palette.Add(id,m);return m;
        }
        bool face=id.Contains("Lin")||id.Contains("Xiao");
        bool dermis=id.EndsWith("dermis");
        string surface=id.EndsWith("epdm")?"Concrete":id=="bark"?"CamphorBark":id.EndsWith("shopglass")?"Window":id.EndsWith("fleece")||id.EndsWith("jersey")?"Pores":(face||dermis)?"Pores":id.Contains("wood")?"Walnut":id.Contains("leather")?"Leather":id switch {
            "414650" or "4c5159"=>"Road",
            "707579" or "636d71" or "5d6262" or "15807a" or "9a9d97" or "c5bca9stone" or "a2a4a3slate" or "eeeee5" or "dfded4" or "edb548"=>"Concrete",
            "427981"=>"Concrete",
            "728459"=>"Grass","eff3f4"=>"Pearl","527684" or "213039" or "2e414d"=>"Window",_=>null
        };
        if(surface!=null){
            m=new Material(Resources.Load<Material>("Surfaces/"+surface)){name=id};
            if(surface=="Window"){
                m.SetColor("_BaseColor",new Color(.038f,.065f,.084f,id=="527684"?.53f:id=="213039"?.962f:.924f));
                if(id.EndsWith("shopglass"))m.SetColor("_BaseColor",new Color(.53f,.65f,.71f,.16f));
                m.SetFloat("_Smoothness",.95f);
                if(id=="447e84shopglass"){
                    m.SetFloat("_Smoothness",.52f);
                    m.SetColor("_BaseColor",new Color(.036f,.089f,.073f,.13f));
                }
            }
            if(dermis){
                m.SetTexture("_BaseColorMap",Texture2D.whiteTexture);
                m.SetColor("_BaseColor",ColorOf(id)*new Color(1,.914f,.842f));
                m.SetFloat("_SmoothnessRemapMax",.83f);
                m.SetFloat("_NormalScale",.085f);
            }
            if(face){
                bool kid=id.Contains("Xiao");
                m.SetFloat("_SmoothnessRemapMax",kid?.84f:.92f);
                var pores=Resources.Load<Texture2D>("Surfaces/"+(kid?"Xiao":"Lin")+"PortraitNormal");
                if(pores)m.SetTexture("_NormalMap",pores);
                m.SetFloat("_NormalScale",pores ? .78f:(kid?.107f:.153f));
                var mask=Resources.Load<Texture2D>("Surfaces/"+(kid?"Xiao":"Lin")+"SkinResponse");
                if(mask)m.SetTexture("_MaskMap",mask);
                m.SetTexture("_BaseColorMap",Resources.Load<Texture2D>("Models/"+(id.Contains("Lin")?"Lin":"Xiao")+"Face"));
                m.SetColor("_BaseColor",kid?new Color(.995f,.912f,.819f):new Color(1f,.916f,.861f));
            }
            if(id.EndsWith("fleece")||id.EndsWith("jersey")){
                bool printed=id.EndsWith("jersey");
                m.SetColor("_BaseColor",printed?Color.white:ColorOf(id));
                if(printed){
                    var art=Resources.Load<Texture2D>("Models/JerseyPrint");
                    art.wrapMode=TextureWrapMode.Clamp;
                    art.filterMode=FilterMode.Trilinear;
                    m.SetTexture("_BaseColorMap",art);
                }
                m.SetFloat("_SmoothnessRemapMin",.12f);
                m.SetFloat("_SmoothnessRemapMax",.34f);
                var weave=Resources.Load<Texture2D>("Surfaces/CottonNormal");
                if(weave)m.SetTexture("_NormalMap",weave);
                m.SetFloat("_NormalScale",printed?.24f:.32f);
            }
            if(surface=="Leather"||surface=="Walnut")m.SetColor("_BaseColor",ColorOf(id));
            if(surface=="Concrete")m.SetColor("_BaseColor",id=="15807a"?ColorOf("459599"):id=="636d71"?ColorOf("9da8b0"):ColorOf("c4c5c2"));
            if(id.EndsWith("epdm")){
                m.SetColor("_BaseColor",ColorOf(id));
                m.SetTexture("_BaseColorMap",Resources.Load<Texture2D>("Surfaces/RubberGrain"));
                m.SetFloat("_NormalScale",.38f);m.SetFloat("_Smoothness",.13f);
            }
            if(id=="a2a4a3slate"){
                m.SetColor("_BaseColor",Color.white);m.SetFloat("_NormalScale",.165f);m.SetFloat("_Smoothness",.34f);
                m.SetTexture("_BaseColorMap",Resources.Load<Texture2D>("Surfaces/Footway"));
            }
            if(id is "eeeee5" or "dfded4" or "edb548"){
                m.SetColor("_BaseColor",ColorOf(id));m.SetFloat("_NormalScale",.26f);m.SetFloat("_Smoothness",.316f);
                m.SetTexture("_BaseColorMap",Resources.Load<Texture2D>("Surfaces/LanePigment"));
            }
            if(id=="c5bca9stone"){
                m.SetColor("_BaseColor",Color.white);m.SetFloat("_Smoothness",.38f);m.SetFloat("_NormalScale",.052f);
                m.SetTexture("_BaseColorMap",Resources.Load<Texture2D>("Surfaces/ReadingFloor"));
            }
            if(id=="427981"){
                m.SetColor("_BaseColor",ColorOf("488995"));m.SetFloat("_Smoothness",.81f);
                m.SetFloat("_NormalScale",.29f);m.SetTextureScale("_BaseColorMap",new Vector2(.54f,2.4f));
            }
            if(surface=="Grass")m.SetColor("_BaseColor",ColorOf("81a65f"));
            if(surface=="Road")m.SetColor("_BaseColor",ColorOf("adb2ba"));
            palette.Add(id,m);return m;
        }
        bool glow=id.EndsWith("!");
        m=new Material(Resources.Load<Material>(glow?"Unlit":"Lit")){name=id};
        Color c=ColorOf(id);bool metal=id.Contains("metal");
        if(glow){m.SetColor("_UnlitColor",c);m.SetColor("_EmissiveColor",c.linear*4100);}
        else{
            m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",id.EndsWith("pane")?.85f:metal?.81f:id.Contains("leather")?.43f:id=="eff3f4"?.82f:.34f);
            m.SetFloat("_Metallic",metal?.72f:0);
            if(id.EndsWith("mirror")){m.SetFloat("_Smoothness",.996f);m.SetFloat("_Metallic",1);}
            if(id.EndsWith("showfloor")){
                m.SetFloat("_Smoothness",.67f);
                m.SetFloat("_Metallic",.19f);
            }
            if(id is "1b1d23" or "292b30")m.SetFloat("_Smoothness",.28f);
            if(id is "ced3d7metal" or "dce3e8metal" or "959ea5metal"){
                m.SetFloat("_Metallic",.94f);
                m.SetFloat("_Smoothness",id=="dce3e8metal"?.90f:.79f);
            }
            if(id=="777b7fmetal")m.SetFloat("_Smoothness",.53f);
            if(id=="315953deep"){
                m.SetTexture("_BaseColorMap",Resources.Load<Texture2D>("Surfaces/LakeCaustic"));
                m.SetColor("_BaseColor",new Color(.73f,.615f,.526f));m.SetFloat("_Smoothness",.1f);
                m.SetTextureScale("_BaseColorMap",new Vector2(1.06f,2.1f));
            }
            if(id=="ffffffroad"){
                m.SetTexture("_BaseColorMap",Resources.Load<Texture2D>("RoadGlyphs"));
                m.SetFloat("_Smoothness",.18f);
            }
            if(id=="101721"||id=="243340metal")m.SetFloat("_Smoothness",.9f);
            if(id.EndsWith("strand"))m.SetFloat("_Smoothness",.235f);
            if(id=="ffffffear"){
                m.SetTexture("_BaseColorMap",Resources.Load<Texture2D>("Models/PortraitEar"));
                m.SetFloat("_Smoothness",.34f);
                m.SetColor("_BaseColor",new Color(1,.916f,.858f));
            }
            if(id=="392622iris"){
                m.SetTexture("_BaseColorMap",IrisMap());
                m.SetColor("_BaseColor",Color.white);
                m.SetFloat("_Smoothness",.83f);
            }
            if(id is "be8774tear" or "be8075" or "9b5e55")m.SetFloat("_Smoothness",.86f);
            if(id is "d99d81" or "d49b82" or "b77761"){
                m.SetColor("_BaseColor",c*new Color(.958f,.912f,.863f));
                m.SetFloat("_Smoothness",.32f);
            }
            if(id is "62443b" or "533832" or "312323")m.SetFloat("_Smoothness",.13f);
            if(id is "210f1a" or "ce1a36" or "7a0b21" or "b9132a" or "181f29"){
                m.SetFloat("_Smoothness",.92f);
                m.SetFloat("_Metallic",.18f);
            }
            if(id is "221c20" or "282128" or "403137" or "18181f" or "241d1b" or "4b3028" or "583e36" or "644636"){
                m.SetFloat("_Smoothness",id=="403137"?.28f:.19f);
                m.SetColor("_BaseColor",c*new Color(.84f,.718f,.59f));
            }
            if(id is "33414a" or "567080" or "756c5e" or "869297" or "46616f" or "253d47"){
                m.SetFloat("_Smoothness",.84f);m.SetFloat("_Metallic",.39f);
            }
            if(id is "100d10" or "432923" or "211717" or "69412d" or "33201b" or "c1b9b2")m.SetFloat("_Smoothness",.64f);
        }
        palette.Add(id,m);return m;
    }
    Transform Root(string name,Transform parent=null){
        var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
    }
    Transform Part(Transform parent,string color,Vector3 loc,Vector3 size,float angle=0,bool solid=false,PrimitiveType type=PrimitiveType.Cube){
        var o=GameObject.CreatePrimitive(type);
        var t=o.transform;t.SetParent(parent,false);t.localPosition=loc;t.localScale=size;t.localRotation=Q(angle);
        if(!solid){var col=o.GetComponent<Collider>();col.enabled=false;Destroy(col);}
        o.GetComponent<Renderer>().sharedMaterial=Mat(color);o.name=color;return t;
    }
    Transform Model(Transform parent,string key,Vector3 pos){
        var asset=Resources.Load<GameObject>("Models/"+key);
        var t=Instantiate(asset,parent,false).transform;t.name=key;
        var a=t.GetComponentsInChildren<Transform>();
        Vector3 zero=a.First(x=>x.name=="Zero").position;
        Vector3 f=a.First(x=>x.name=="Aim").position-zero, up=a.First(x=>x.name=="UpRef").position-zero;
        t.rotation=parent.rotation*Quaternion.Inverse(Quaternion.LookRotation(f,up))*t.rotation;
        t.localScale/=f.magnitude;t.localPosition=pos;
        foreach(var r in t.GetComponentsInChildren<Renderer>()){
            var materials=r.sharedMaterials;
            for(int i=0;i<materials.Length;i++){
                string id=materials[i]?materials[i].name:"";
                if(!id.StartsWith("m")||id.Length<7)id="m333943";
                id=id.Substring(1);
                if(id=="f6faff"||id=="ff263c"||id=="e2f8ff")id+="!";
                materials[i]=Mat(id);
            }
            r.sharedMaterials=materials;
        }
        if(key is "Lin" or "Xiao" or "LinWalk" or "XiaoWalk")ConfigurePortraitLOD(t);
        return t;
    }
    // Batch the road markings and architectural details by material and spatial cell.
    sealed class Batch {
        public readonly List<Matrix4x4> trees=new List<Matrix4x4>();
        readonly Dictionary<string,List<int>> faces=new Dictionary<string,List<int>>();
        readonly List<Vector3> verts=new List<Vector3>();
        readonly List<Vector3> normals=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Vector4> tangents=new List<Vector4>();
        // Only the streaming builder is reused. Bake uploads independent buffers.
        readonly Stack<List<int>> freeIndices=new Stack<List<int>>();
        // Reuse only direct children of the single streaming builder. Do not
        // retain abnormally large bridges or recursively pin a neighbourhood.
        Stack<Batch> scratch;
        Batch TakeGroup()=>scratch!=null&&scratch.Count>0?scratch.Pop():new Batch();
        void ReturnGroups(Dictionary<Vector2Int,Batch> groups){
            if(groups==null)return;
            foreach(var child in groups.Values){
                if(scratch.Count>=18)break;
                if(child.verts.Capacity>16384||child.sections!=null||child.fronts!=null||child.trims!=null)continue;
                child.ClearBuffers();
                scratch.Push(child);
            }
            groups.Clear();
        }
        public void Rewind(){
            scratch??=new Stack<Batch>(18);
            ReturnGroups(trims);ReturnGroups(fronts);ReturnGroups(sections);
            ClearBuffers();
        }
        void ClearBuffers(){
            verts.Clear();normals.Clear();tangents.Clear();uv.Clear();trees.Clear();
            foreach(var indices in faces.Values){indices.Clear();freeIndices.Push(indices);}
            faces.Clear();
        }
        void Surface(Vector3 p,int axis,float size){
            var tex=axis==1?new Vector2(p.x,p.z):axis==2?new Vector2(p.x,p.y):new Vector2(p.z,p.y);
            if(size==17&&axis==1){
                float weight=Mathf.Clamp01((720-Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z)))/72f);
                tex.x+=weight*(Mathf.Sin(p.z*.09f+p.x*.076f)*3.3f+Mathf.Cos(p.z*.043f)*7);
                tex.y+=weight*(Mathf.Cos(p.x*.085f-p.z*.06f)*3.7f+Mathf.Sin(p.x*.032f)*9);
            }
            if(size==0){
                var local=RoomSpace(p);uv.Add(new Vector2(local.x/12,.5f+local.z/40));
            }else uv.Add(tex/size);
            tangents.Add(axis==0?new Vector4(0,0,1,-1):new Vector4(1,0,0,axis==1?-1:1));
        }
        public void Face(string c,Vector3 a,Vector3 b,Vector3 d,Vector3 e){
            if(!faces.TryGetValue(c,out var f))faces.Add(c,f=freeIndices.Count>0?freeIndices.Pop():new List<int>());
            int i=verts.Count;verts.Add(a);verts.Add(b);verts.Add(d);verts.Add(e);
            var n=Vector3.Cross(b-a,d-a).normalized;for(int j=0;j<4;j++)normals.Add(n);
            int axis=Mathf.Abs(n.y)>.62f?1:Mathf.Abs(n.z)>.66f?2:0;
            float size=c=="c5bca9stone"?0:c=="728459"?17:c=="414650"?9:5;
            Surface(a,axis,size);Surface(b,axis,size);Surface(d,axis,size);Surface(e,axis,size);
            f.Add(i);f.Add(i+1);f.Add(i+2);f.Add(i+2);f.Add(i+3);f.Add(i);
        }
        public void Ribbon(string id,Vector3 a,Vector3 b,Vector3 d,Vector3 e,int panel,float low,float high){
            int start=verts.Count;
            Face(id,a,b,d,e);
            // Give each quadrant its own strip, with a wrapped border
            // for bilinear filtering at the four joins.
            const int span=RingCount/4;
            int strip=panel/span;
            float u=.004f+.992f*(panel%span)/span,v=u+.992f/span;
            low=(strip+low)*.25f;high=(strip+high)*.25f;
            uv[start]=new Vector2(u,low);uv[start+1]=new Vector2(v,low);
            uv[start+2]=new Vector2(v,high);uv[start+3]=new Vector2(u,high);
            var t=(b-a).normalized;
            float hand=Vector3.Dot(Vector3.Cross(normals[start],t),e-a)<0?-1:1;
            for(int j=0;j<4;j++)tangents[start+j]=new Vector4(t.x,t.y,t.z,hand);
        }
        public void BoardFace(string id,Vector3 l,Vector3 nextL,Vector3 nextR,Vector3 r,int index){
            int start=verts.Count;
            Face(id,l,nextL,nextR,r);
            float run=Vector3.Distance(l,r)*.33f;
            float cut=Vector3.Distance((l+r)*.5f,(nextL+nextR)*.5f)*.68f;
            var origin=new Vector2(Mathf.Repeat(index*.618034f,1),Mathf.Repeat(index*.414214f,1));
            uv[start]=origin;uv[start+1]=origin+Vector2.up*cut;
            uv[start+2]=origin+new Vector2(run,cut);uv[start+3]=origin+Vector2.right*run;
            var axis=(r-l).normalized;
            float sign=Vector3.Dot(Vector3.Cross(normals[start],axis),nextL-l)>0?1:-1;
            for(int j=0;j<4;j++)tangents[start+j]=new Vector4(axis.x,axis.y,axis.z,sign);
        }
        // Only used on small closed organic meshes. Match the duplicated
        // vertices at ring seams without welding material boundaries.
        public void SmoothShell(){
            var sums=new Dictionary<Vector3Int,Vector3>();
            foreach(var indices in faces.Values){
                sums.Clear();
                for(int j=0;j<indices.Count;j+=6){
                    int start=indices[j];
                    for(int i=start;i<start+4;i++){
                        var key=Vector3Int.RoundToInt(verts[i]*10000);
                        sums.TryGetValue(key,out var total);sums[key]=total+normals[i];
                    }
                }
                foreach(int i in indices){
                    var n=sums[Vector3Int.RoundToInt(verts[i]*10000)];
                    if(n.sqrMagnitude>.001f)normals[i]=n.normalized;
                }
            }
        }
        public void RoadLetter(Vector3 p,Vector3 x,float h,int slot){
            if(slot<0)return;
            var y=Vector3.up*h;int i=verts.Count;
            Face("ffffffroad",p-x-y,p-x+y,p+x+y,p+x-y);
            for(int j=0;j<4;j++){
                uv[i+j]=new Vector2((slot%32+(j>=2?.984f:.016f))/32,
                    1-(slot/32+(j==1||j==2?.016f:.984f))/32);
                var d=x.normalized;tangents[i+j]=new Vector4(d.x,0,d.z,-1);
            }
        }
        public void Pane(Vector3 centre,Vector3 halfSpan,float height,int pattern){
            int i=verts.Count;
            var dy=Vector3.up*(height*.5f);
            Face(bayGlass,centre-halfSpan-dy,centre+halfSpan-dy,centre+halfSpan+dy,centre-halfSpan+dy);
            var tile=new Vector2(pattern%8,pattern/8);
            var along=halfSpan.normalized;
            for(int j=0;j<4;j++){
                uv[i+j]=(tile+new Vector2(j==1||j==2?.965f:.035f,j>=2?.965f:.035f))/8;
                tangents[i+j]=new Vector4(along.x,0,along.z,1);
            }
        }
        // Use continuous distance around a curved curtain wall.
        public void Curtain(string key,Vector3 a,Vector3 b,Vector3 d,Vector3 e,float u,float v,float bottom,float top,Vector3 n,Vector3 next){
            int k=verts.Count;
            Face(key,a,b,d,e);
            for(int j=0;j<4;j++){
                bool end=j==1||j==2;
                uv[k+j]=new Vector2(end?v:u,j<2?bottom:top);
                var normal=normals[k+j]=Vector3.Slerp(end?next:n,normals[k+j],.22f);
                var t=Vector3.Cross(normal,Vector3.up).normalized;
                tangents[k+j]=new Vector4(t.x,t.y,t.z,1);
            }
        }
        // Around the trunk, U=0 and 1 share a radial normal.
        public void Bark(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float u0,float u1,
                         Vector3 n0,Vector3 n1,Vector3 n2,Vector3 n3,float v0,float v1){
            int k=verts.Count;
            Face("bark",a,b,c,d);
            for(int i=0;i<4;i++){
                var n=i==0?n0:i==1?n1:i==2?n2:n3;
                var tangent=i==0||i==3?d-a:c-b;
                uv[k+i]=new Vector2(i<2?u0:u1,i==0||i==3?v0:v1);
                normals[k+i]=Vector3.Slerp(n,normals[k+i],.12f);
                tangent=Vector3.ProjectOnPlane(tangent,normals[k+i]).normalized;
                tangents[k+i]=new Vector4(tangent.x,tangent.y,tangent.z,-1);
            }
        }
        public void Spray(string c,Vector3 center,Vector3 across,Vector3 along,Vector3 outward){
            int start=verts.Count;
            Face(c,center-across-along,center+across-along,center+across+along,center-across+along);
            uv[start]=Vector2.zero;uv[start+1]=Vector2.right;uv[start+2]=Vector2.one;uv[start+3]=Vector2.up;
            for(int i=start;i<start+4;i++){
                var n=(outward*.55f+Vector3.up*.75f+(verts[i]-center)*.22f).normalized;
                var t=Vector3.ProjectOnPlane(across,n).normalized;
                normals[i]=n;tangents[i]=new Vector4(t.x,t.y,t.z,1);
            }
        }
        public void Strip(string c,Vector3 a,Vector3 b,float width,float h){
            var r=Right(b-a)*width*.5f;a.y+=h;b.y+=h;
            Face(c,a-r,b-r,b+r,a+r);
        }
        // Decal coverage extends past the nominal stripe. UV0 stores signed
        // transverse and longitudinal metres. These meshes have no normal
        // texture, so the tangent channel can hold a constant per-stroke record.
        public void RoadPaint(string ink,Vector3 a,Vector3 b,float width,float height,float phase=-1,float rate=1){
            float length=(b-a).magnitude;
            if(length<.001f)return;
            var forward=(b-a)/length;
            const float extra=.32f;
            float span=width*.5f+extra;
            var r=Right(forward)*span;
            a+=Vector3.up*height-forward*extra;b+=Vector3.up*height+forward*extra;
            int i=verts.Count;
            string material=ink switch {
                "edb548"=>"edb548stripe","dfded4"=>"dfded4stripe",_=>"eeeee5stripe"
            };
            Face(material,a-r,b-r,b+r,a+r);
            uv[i]=new Vector2(-span,-extra*rate);uv[i+1]=new Vector2(-span,(length+extra)*rate);
            uv[i+2]=new Vector2(span,(length+extra)*rate);uv[i+3]=new Vector2(span,-extra*rate);
            var spec=new Vector4(width*.5f,length*rate,phase,phase>=0?1:-1);
            for(int j=i;j<i+4;j++)tangents[j]=spec;
        }
        public void RampBand(string c,float z,float h){
            Vector3 a=P(-22,-4+h,z),b=P(-62,h,z),dy=Vector3.up*.078f;
            Face(c,a,b,b+dy,a+dy);Face(c,a+dy,b+dy,b,a);
        }
        public void Box(string c,Vector3 mid,Vector3 size,float yaw=0,bool sidesOnly=false){
            var x=Q(yaw)*Vector3.right*(size.x*.5f);var z=Q(yaw)*Vector3.forward*(size.z*.5f);var y=Vector3.up*(size.y*.5f);
            var a=mid-x-z;var b=mid-x+z;var d=mid+x+z;var e=mid+x-z;
            if(!sidesOnly){Face(c,a+y,b+y,d+y,e+y);Face(c,a-y,e-y,d-y,b-y);}
            Face(c,a-y,b-y,b+y,a+y);Face(c,b-y,d-y,d+y,b+y);Face(c,d-y,e-y,e+y,d+y);Face(c,e-y,a-y,a+y,e+y);
        }
        // Facade relief is kept separate from silhouettes and roads so neither
        // the mirror nor distant tiles process the thousands of trim triangles.
        // Keep the uninterrupted silhouette and cast the large balcony
        // shadows with the shell. Window recesses and ledges are independently
        // culled by neighbourhood, and never enter cascaded shadow passes.
        // Retain the full silhouette and shadows, but let the cameras and the
        // directional light reject independent sections of dense city blocks.
        Dictionary<Vector2Int,Batch> sections;
        public Batch Section(Vector3 p){
            sections??=new();
            var cell=new Vector2Int(Mathf.FloorToInt(p.x/136),Mathf.FloorToInt(p.z/136));
            if(!sections.TryGetValue(cell,out var group))sections[cell]=group=TakeGroup();
            return group;
        }
        Dictionary<Vector2Int,Batch> fronts;
        public Batch Front(Vector3 p){
            fronts??=new();
            var key=new Vector2Int(Mathf.FloorToInt(p.x/110),Mathf.FloorToInt(p.z/110));
            if(!fronts.TryGetValue(key,out var b))fronts[key]=b=TakeGroup();
            return b;
        }
        Dictionary<Vector2Int,Batch> trims;
        public Batch Trim(Vector3 p){
            if(trims==null)trims=new Dictionary<Vector2Int,Batch>();
            var cell=new Vector2Int(Mathf.FloorToInt(p.x/95),Mathf.FloorToInt(p.z/95));
            if(!trims.TryGetValue(cell,out var b))trims[cell]=b=TakeGroup();
            return b;
        }
        public GameObject Bake(Chengdu sim,string key,Transform parent){
            var o=sim.Root(key,parent).gameObject;
            foreach(var step in Upload(sim,key,o)){}
            return o;
        }
        // Static buildings drain this immediately. A streamed cell can yield
        // between separate mesh uploads without publishing an incomplete LOD.
        public IEnumerable<int> Upload(Chengdu sim,string key,GameObject o){
            if(sections!=null)foreach(var pair in sections){
                pair.Value.Bake(sim,"Block "+pair.Key,o.transform);
                yield return 0;
            }
            if(fronts!=null)foreach(var pair in fronts){
                var skin=pair.Value.Bake(sim,"SM_Wanan_Windows "+pair.Key,o.transform);
                skin.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                yield return 0;
            }
            if(trims!=null)foreach(var pair in trims){
                var section=pair.Value.Bake(sim,"Facade "+pair.Key,o.transform);
                section.layer=DetailLayer;
                section.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                yield return 0;
            }
            var m=new Mesh{name=key,indexFormat=verts.Count<65535?IndexFormat.UInt16:IndexFormat.UInt32};m.SetVertices(verts);m.SetNormals(normals);m.SetUVs(0,uv);m.SetTangents(tangents);
            m.subMeshCount=faces.Count;int i=0;
            var ms=new List<Material>();
            foreach(var item in faces){m.SetTriangles(item.Value,i++,false);ms.Add(sim.Mat(item.Key));}
            m.RecalculateBounds();m.UploadMeshData(key!="Saloon"&&System.Array.IndexOf(serviceNames,key)<0);o.AddComponent<MeshFilter>().sharedMesh=m;
            var renderer=o.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=ms.ToArray();
        }
    }
}
