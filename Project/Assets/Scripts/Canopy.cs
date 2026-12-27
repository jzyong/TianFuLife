using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public partial class Chengdu {
    // Instanced crown meshes. Store transforms only, so streamed cells do not duplicate the foliage.
    class Grove {
        public Mesh mesh;
        public Material[] mats;
        public readonly List<Matrix4x4> instances=new List<Matrix4x4>(500);
        public void Flush(Camera view,bool shadows){
            if(instances.Count==0)return;
            for(int k=0;k<mats.Length;k++){
                var settings=new RenderParams(mats[k]){
                    camera=view,shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off,receiveShadows=true,
                    lightProbeUsage=LightProbeUsage.Off
                };
                Graphics.RenderMeshInstanced(settings,mesh,k,instances);
            }
            instances.Clear();
        }
    }
    readonly List<Matrix4x4> playTrees=new List<Matrix4x4>();
    readonly List<Matrix4x4> courtyard=new List<Matrix4x4>();
    readonly Grove[] groves=new Grove[6];
    bool Tree(Batch b,Vector3 p,float scale){
        if(centralBeds.Hits(Foot(p))||p.z< -8900&&WaterAt(p))return false;
        if(p.z>6500&&(plazaLanes.Hits(Foot(p))||InRiver(p)||parkTrails.Hits(Foot(p))||bridgeZone.Hits(Foot(p))))return false;
        if((p-GateNode).sqrMagnitude<14*14||p.x< -61&&p.x> -102&&Mathf.Abs(p.z)<6.4f)return false;
        if(StationCourt(p)||RetailEdge(p)&&p.x<MarketEdge(p.z)-8.7f)return false;
        if(roadSurface.Hits(new Hull(p,0,.31f,.31f)))return false;
        if((p-BookOrigin).sqrMagnitude<340*340&&(walkways.Hits(Foot(p))||
            new Hull(BookPoint(6,0,0),Yaw(BookAxis),11,26).Hits(Foot(p))))return false;
        if(b!=tileBuilder)Solid(p,.47f*scale,.47f*scale);
        if(b==null)return true;
        var yaw=108*Mathf.Sin(p.x)+73*p.z;
        b.trees.Add(Matrix4x4.TRS(p,Q(yaw),P(1,1+.119f*Mathf.Sin(yaw),1)*scale));
        return true;
    }
    // Keep the branch layout fixed across each species' three mesh resolutions.
    Grove Sapling(int variant){
        bool upright=variant>=3;
        int tier=variant%3;
        var b=new Batch();var seed=new System.Random(upright?509:188);
        float R()=> (float)seed.NextDouble();
        void Limb(Vector3 a,Vector3 z,float wide,float taper){
            var v=(z-a).normalized;var x=Vector3.Cross(v,Vector3.forward).normalized;var y=Vector3.Cross(v,x);
            int sides=wide>.11f?8:tier==0?3:tier==1?4:6;
            Vector3 D(int i)=>(x*Mathf.Cos(i*2*Mathf.PI/sides)+y*Mathf.Sin(i*2*Mathf.PI/sides))*wide;
            for(int k=0;k<sides;k++){
                var p=D(k);var q=D(k+1);
                b.Face("604f43",a+p,a+q,z+q*taper,z+p*taper);
            }
        }
        var fork=P(.06f,2.52f,.09f);
        var top=P(-.11f,upright?7.68f:5.62f,.09f);
        if(tier==0)Limb(Vector3.zero,fork,.204f,.77f);
        else{
            // Fluted bark, buttress roots and an irregular cut line at the foot.
            int facets=tier==2?22:12;
            Vector3 Trunk(int k,int ring){
                float a=2*Mathf.PI*k/facets;
                float h=ring==0?0:ring==1?.34f+.09f*Mathf.Sin(a*3):ring==2?1.32f:fork.y;
                float foot=ring==0?.255f+.13f*Mathf.Max(0,Mathf.Sin(5*a)):ring==1?.22f:ring==2?.195f:.163f;
                float radius=foot+.014f*Mathf.Cos(7*a+.29f*ring);
                return fork*(h/fork.y)+P(radius*Mathf.Cos(a),0,radius*Mathf.Sin(a));
            }
            Vector3 Radial(int i)=>Q(90-360f*i/facets)*Vector3.forward;
            for(int j=0;j<facets;j++)for(int ring=0;ring<3;ring++)
                b.Bark(Trunk(j,ring),Trunk(j,ring+1),Trunk(j+1,ring+1),Trunk(j+1,ring),
                    j/(float)facets,(j+1f)/facets,Radial(j),Radial(j+1));
        }
        Limb(fork,top,.161f,.16f);
        int branches=upright?20:22;
        for(int j=0;j<branches;j++){
            float u=(j+.38f)/branches;
            var f=Q(j*137.51f+R()*32)*Vector3.forward;
            // Broad, asymmetric camphor scaffolds and narrower ascending
            // crowns. Never consume a different random sequence for an LOD.
            float lobe=1+.119f*Mathf.Sin(f.x*5+f.z*3);
            float spread=(upright?1.94f*(1-.58f*u):3.52f*Mathf.Sqrt(1-u*u))*lobe*(.71f+.41f*R());
            Vector3 root=Vector3.Lerp(fork,top,.77f*u);
            Vector3 elbow=root+f*spread*.57f+Vector3.up*(.71f+.53f*R());
            Vector3 end=f*spread+Vector3.up*(3.72f+u*(upright?5.22f:3.17f)+1.21f*R());
            end+=Right(f)*(.33f*Mathf.Sin(81*u));
            if(tier==0)Limb(root,end,.072f,.26f);
            else{Limb(root,elbow,.082f,.62f);Limb(elbow,end,.051f,.21f);}
            string shade=u<.36f?"63855aspray":u<.73f?"89a267spray":"a9b971spray";
            for(int m=0;m<8;m++){
                var dir=Q(j*81+m*137.51f+R()*30)*Vector3.forward;
                var branch=Vector3.Lerp(elbow,end,.46f+.071f*m);
                var tip=branch+dir*(.36f+R()*.72f)+Vector3.up*(R()*1.03f-.02f);
                // The lowest sprays arch over the verge. Upper twigs fan
                // outwards rather than all ending in vertical spikes.
                float lift=R()*.93f-.25f;
                float extent=.78f+.31f*R();
                if(tier==0&&m%2==0)continue;
                if(tier==2)Limb(branch,tip,.017f,.25f);
                var normal=(dir+Vector3.up*lift).normalized;
                float size=(tier==0?.99f:tier==1?.81f:.711f)*extent;
                int count=tier==2?3:2;
                for(int k=0;k<count;k++){
                    var axis=Q(k*113+j*17)*normal;
                    float slope=upright?.89f:.13f+.71f*u;
                    var stem=(axis+Vector3.up*(slope+.54f*Mathf.Sin(j*3+m*7+k*2))).normalized;
                    if(tip.y<3.76f&&stem.y<.3f)stem=(Flat(stem)+Vector3.up*.44f).normalized;
                    var centre=tip+stem*size*.74f;
                    var right=Vector3.Cross(stem,Vector3.up).normalized;
                    right=Quaternion.AngleAxis((j*29+m*77+k*43)%123-61,stem)*right;
                    b.Spray(shade,centre,right*size*.91f,stem*size,(centre-P(0,5,0)).normalized);
                }
            }
        }
        var o=b.Bake(this,"SM_Env_Camphor_"+variant,city);o.SetActive(false);
        var g=new Grove{mesh=o.GetComponent<MeshFilter>().sharedMesh,mats=o.GetComponent<Renderer>().sharedMaterials};
        foreach(var m in g.mats)m.enableInstancing=true;
        return g;
    }
    int preparedGrove;
    void DrawTrees(){
        if(!city)return;
        // Prepare one LOD per frame while still in B1, before the first outdoor view.
        bool hidden=!walking&&garage&&s.p.x> -18&&(!inspecting||cam.transform.position.y<0);
        while(preparedGrove<groves.Length){
            groves[preparedGrove]=Sapling(preparedGrove);
            preparedGrove++;
            if(hidden)break;
        }
        if(hidden)return;
        float detail=quality==0?17:quality==1?27:quality==2?35:57;
        float mid=92+25*quality;
        void Pass(Camera view,bool mirror){
            Vector3 eye=view.transform.position, forward=view.transform.forward;
            float range=Mathf.Min(view.farClipPlane+6,(eye.z< -9400?480:270)+quality*75);
            // Include crown radius and a band around the viewer for nearby shadows.
            float tangent=Mathf.Tan(.5f*view.fieldOfView*Mathf.Deg2Rad);
            float cone=1/(1+tangent*tangent*(1+view.aspect*view.aspect));
            void Add(List<Matrix4x4> group){
                foreach(var m in group){
                    var offset=P(m.m03,m.m13+4,m.m23)-eye;
                    float d2=offset.sqrMagnitude;
                    if(d2>range*range)continue;
                    float depth=Vector3.Dot(offset,forward)+10;
                    if(d2>24*24&&(depth<0||depth*depth<cone*d2))continue;
                    if(mirror&&depth<0)continue;
                    int tier=mirror?(d2<28*28?1:0):d2<detail*detail?2:d2<mid*mid?1:0;
                    int lod=tier+(Mathf.Sin(m.m03*.27f+m.m23*.11f)>.55f?3:0);
                    var g=groves[lod];
                    g.instances.Add(m);
                    if(g.instances.Count==480)g.Flush(view,!mirror&&tier!=0);
                }
            }
            if(park)Add(playTrees);else{
                Add(courtyard);
                if((eye-centreOrigin).sqrMagnitude<(range+602)*(range+602))Add(plazaTrees);
            }
            if(!park)foreach(var id in resident){
                var tile=tiles[id];
                if(tile.trees.Count>0&&tile.canopy.SqrDistance(eye)<=range*range)Add(tile.trees);
            }
            if(!mirror&&!park)DrawBeds(view,eye,forward,cone);
            for(int i=0;i<groves.Length;i++)groves[i].Flush(view,!mirror&&i%3!=0);
        }
        Pass(cam,false);
        if(rear&&rear.enabled)Pass(rear,true);
    }
}
