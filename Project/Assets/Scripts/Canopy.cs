using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public partial class Chengdu {
    // Instanced crown meshes. Store transforms only, so streamed cells do not duplicate the foliage.
    class Grove {
        public Mesh mesh;
        public Material[] mats;
        public readonly List<Matrix4x4> instances=new List<Matrix4x4>(500);
        public void Flush(Camera view,bool shadows,bool shadowOnly=false){
            if(instances.Count==0)return;
            for(int k=0;k<mats.Length;k++){
                var settings=new RenderParams(mats[k]){
                    camera=view,shadowCastingMode=shadowOnly?ShadowCastingMode.ShadowsOnly:shadows?ShadowCastingMode.On:ShadowCastingMode.Off,receiveShadows=true,
                    lightProbeUsage=LightProbeUsage.Off
                };
                Graphics.RenderMeshInstanced(settings,mesh,k,instances);
            }
            instances.Clear();
        }
    }
    readonly List<Matrix4x4> playTrees=new List<Matrix4x4>();
    readonly List<Matrix4x4> courtyard=new List<Matrix4x4>();
    readonly Grove[] groves=new Grove[12];
    // Reuse the sparse crown for the shadow map. Its instance list is kept
    // separate from the main pass so no duplicate colour geometry is drawn.
    readonly Grove[] canopyCasters=new Grove[4];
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
    // Parallel transport a ring along a centreline. Shared rings at each bend
    // keep the bark grain continuous as a fork curls away from the trunk.
    static void Branch(Batch b,int sides,Vector3[] spine,float[] radii){
        Vector3 prev=Vector3.zero,prevAxis=Vector3.zero,prevRight=Vector3.zero;
        float v=0;
        for(int j=0;j<spine.Length;j++){
            var axis=(spine[Mathf.Min(j+1,spine.Length-1)]-spine[Mathf.Max(0,j-1)]).normalized;
            var right=Vector3.ProjectOnPlane(j==0?(Mathf.Abs(axis.x)<.9f?Vector3.right:Vector3.forward):prevRight,axis).normalized;
            var side=Vector3.Cross(right,axis);
            if(j>0){
                float last=v;
                v+=(spine[j]-prev).magnitude*.75f;
                var prevSide=Vector3.Cross(prevRight,prevAxis);
                var n0=prevRight;var n1=right;
                for(int i=1;i<=sides;i++){
                    float rad=i==sides?0:2*Mathf.PI*i/sides;
                    float c=Mathf.Cos(rad),s=Mathf.Sin(rad);
                    var n2=right*c+side*s;var n3=prevRight*c+prevSide*s;
                    b.Bark(prev+n0*radii[j-1],spine[j]+n1*radii[j],spine[j]+n2*radii[j],prev+n3*radii[j-1],
                        (i-1f)/sides,(float)i/sides,n0,n1,n2,n3,last,v);
                    n0=n3;n1=n2;
                }
            }
            prev=spine[j];prevRight=right;prevAxis=axis;
        }
    }
    // Every resolution samples the same skeleton and canopy centres. Only
    // secondary twigs, stem tessellation and sprays change with distance.
    Grove Sapling(int variant,bool shadow=false){
        int type=variant/3,tier=variant%3;
        bool fan=type>=2,tall=type==1;
        var b=new Batch();var seed=new System.Random(188+321*type);
        float R()=> (float)seed.NextDouble();
        var up=Vector3.up;
        var fork=P(.06f,fan?2.91f:2.55f,.09f);
        int facets=tier==2?20:tier==1?7:4;
        Vector3 Trunk(int k,int ring){
            float a=2*Mathf.PI*(k%facets)/facets;
            float h=ring==0?0:ring==1?.39f+.075f*Mathf.Sin(a*3):ring==2?1.47f:fork.y;
            float radius=ring==0?.256f+.11f*Mathf.Max(0,Mathf.Sin(5*a)):ring==1?.223f:ring==2?.197f:.167f;
            radius+=.009f*Mathf.Cos(7*a+.31f*ring);
            return fork*(h/fork.y)+P(radius*Mathf.Cos(a),0,radius*Mathf.Sin(a));
        }
        Vector3 Radial(int i)=>Q(90-360f*(i%facets)/facets)*Vector3.forward;
        for(int i=0;i<facets;i++)for(int ring=0;ring<3;ring++){
            var n=Radial(i);var m=Radial(i+1);
            var a=Trunk(i,ring);var d=Trunk(i,ring+1);
            b.Bark(a,d,Trunk(i+1,ring+1),Trunk(i+1,ring),i/(float)facets,(i+1f)/facets,n,n,m,m,a.y*.75f,d.y*.75f);
        }
        float height=fan?(type==2?10.12f:9.35f):tall?8.8f:7.19f;
        var shaft=new Vector3[8];var radius=new float[8];
        for(int j=0;j<8;j++){
            float t=j/7f;
            shaft[j]=fork+P(.28f*Mathf.Sin(t*5),t*(height-fork.y),-.17f*Mathf.Sin(8*t));
            radius[j]=Mathf.Lerp(.167f,.013f,Mathf.Pow(t,fan?.92f:.64f));
        }
        if(tier==0)Branch(b,facets,new[]{shaft[0],shaft[3],shaft[7]},new[]{radius[0],radius[3],radius[7]});
        else Branch(b,facets,shaft,radius);
        int stems=fan?12:9;
        for(int j=0;j<stems;j++){
            float u=(j+.1f)/stems;
            // Camphor crowns divide early, ginkgo keeps a dominant leader.
            float level=fan||tall?u*6.7f:.08f+5.7f*u*u;
            int l=(int)level;
            var root=Vector3.Lerp(shaft[l],shaft[l+1],level-l);
            var outDir=Q(137.5f*j+R()*43)*Vector3.forward;
            var across=Right(outDir);
            float spread=(fan?3.38f-.92f*u:tall?2.02f:3.29f)*Mathf.Sqrt(1-u*u)*(.82f+.34f*R());
            float rise=fan?1.96f+R()*1.64f:tall?1.67f+R()*1.58f:2.05f+R()*1.42f;
            rise=Mathf.Min(rise,height+.32f-root.y);
            var shoulder=root+outDir*(spread*.22f)+up*(rise*(.28f+R()*.23f));
            var bend=root+outDir*spread*.59f+up*(rise*(.43f+R()*.21f))+across*(R()-.5f)*.73f;
            var end=root+outDir*spread+up*rise+across*(R()-.5f)*1.04f;
            float r=(fan?.087f:.108f)*(1-.67f*u);
            if(tier==0)Branch(b,3,new[]{root,bend,end},new[]{r,r*.52f,.011f});
            else Branch(b,tier==2?8:4,new[]{root,shoulder,bend,end},new[]{r,r*.76f,r*.52f,.011f});
            for(int k=0;k<4;k++){
                float t=.14f+.26f*k;
                var start=t<.5f?Vector3.Lerp(shoulder,bend,2*t):Vector3.Lerp(bend,end,2*t-1);
                float sign=k%2==0?1:-1;
                var dir=Q(sign*(32+R()*56))*outDir;
                var finish=start+dir*(.58f+.65f*R())+up*(.39f+.88f*R());
                var joint=Vector3.Lerp(start,finish,.52f)+across*sign*.16f-up*.11f;
                if(tier==2)Branch(b,5,new[]{start,joint,finish},new[]{r*.49f,r*.29f,.009f});
                else if(tier==1)Branch(b,3,new[]{start,finish},new[]{r*.49f,.009f});
                for(int m=0;m<5;m++){
                    var radial=Q(137.51f*m+R()*63)*dir;
                    var basePt=m<2?Vector3.Lerp(start,joint,.49f+.45f*m):Vector3.Lerp(joint,finish,.33f*(m-1));
                    var tip=basePt+radial*(.36f+R()*.57f)+up*(R()*.98f-.24f);
                    float roll=R()*130,extent=.66f+.35f*R();
                    // Preserve the random sequence and tips at every resolution.
                    if(tier==0&&m!=1&&m!=4||tier==1&&m==2)continue;
                    if(tier==2)Branch(b,3,new[]{basePt,tip},new[]{.014f,.003f});
                    float relative=(tip.y-3)/(height-2);
                    int shade=relative<.34f?0:relative<.72f?1:2;
                    string key=fan?fanKeys[shade]:shade==0?"63855aspray":shade==1?"89a267spray":"a9b971spray";
                    int count=tier==2?3:2;
                    for(int h=0;h<count;h++){
                        var axis=Q(h*134+24*m)*radial;
                        float lift=.16f+.77f*Mathf.Sin(roll+5*h)+.31f*relative;
                        if(tip.y<3.9f)lift=Mathf.Max(.32f,lift);
                        var stem=(axis+up*lift).normalized;
                        var rim=Quaternion.AngleAxis((roll+h*49)%130-65,stem)*Right(stem);
                        float size=extent*(tier==0?1.35f:tier==1?1.055f:.91f);
                        var centre=tip+stem*(size*.63f);
                        var normal=(centre-up*(height*.69f)).normalized;
                        if(shadow){
                            // A silhouette around the dense part of a leaf cluster.
                            // Avoid sampling hundreds of overlapping alpha masks per cascade.
                            var acrossLeaf=rim*(size*.49f);
                            var endLeaf=stem*(size*.73f);
                            var baseLeaf=centre-endLeaf*.85f;
                            var sideLeaf=centre+endLeaf*.18f;
                            b.Face("bark",baseLeaf,sideLeaf-acrossLeaf,centre+endLeaf,sideLeaf+acrossLeaf);
                            b.Face("bark",baseLeaf,sideLeaf+acrossLeaf,centre+endLeaf,sideLeaf-acrossLeaf);
                        }else b.Spray(key,centre,rim*size*.95f,stem*size,normal);
                    }
                }
            }
        }
        var o=b.Bake(this,(shadow?"SM_Shadow_":"SM_Env_")+(fan?"Ginkgo_":"Camphor_")+variant,city);o.SetActive(false);
        var g=new Grove{mesh=o.GetComponent<MeshFilter>().sharedMesh,mats=o.GetComponent<Renderer>().sharedMaterials};
        foreach(var m in g.mats)m.enableInstancing=true;
        return g;
    }
    int preparedGrove;
    void DrawTrees(){
        if(!city)return;
        // Prepare one LOD per frame while still in B1, before the first outdoor view.
        bool hidden=!InLocal&&!flying&&!walking&&garage&&s.p.x> -18&&(!inspecting||cam.transform.position.y<0);
        while(preparedGrove<groves.Length){
            groves[preparedGrove]=Sapling(preparedGrove);
            if(preparedGrove%3==0){
                canopyCasters[preparedGrove/3]=Sapling(preparedGrove,true);
            }
            preparedGrove++;
            if(hidden)break;
        }
        if(preparedGrove==groves.Length){
            for(int i=0;i<litter.Length;i++)if(litter[i]==null){
                litter[i]=MakeFans(i);
                if(hidden)return;
            }
        }
        if(hidden)return;
        visibleFans=driftCount=patchCount=0;
        float detail=quality==0?17:quality==1?27:quality==2?35:57;
        float mid=92+25*quality;
        bool sparseShadow=quality<3;
        if(SplitBudget){detail=9-2*splitLoad;mid=42-12*splitLoad;}
        float shadowLimit=sunShadows.maxShadowDistance.value+17;
        float shadowLimit2=shadowLimit*shadowLimit;
        void Pass(Camera view,bool mirror,bool contactOnly=false){
            Vector3 eye=view.transform.position, forward=view.transform.forward;
            bool needShadows=!mirror&&!contactOnly;
            float range=Mathf.Min(view.farClipPlane+6,(eye.z< -9400?480:270)+quality*75);
            if(SplitBudget)range=Mathf.Min(range,175);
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
                    int lod=tier+Species(P(m.m03,m.m13,m.m23))*3;
                    if(lod>=6&&!mirror)Rustle(P(m.m03,m.m13,m.m23),d2);
                    var g=groves[lod];
                    g.instances.Add(m);
                    if(g.instances.Count==480)g.Flush(view,!mirror&&tier!=0&&!sparseShadow);
                    if(needShadows&&sparseShadow&&tier!=0&&d2<=shadowLimit2){
                        var caster=canopyCasters[lod/3];
                        caster.instances.Add(m);
                        if(caster.instances.Count==480)caster.Flush(view,true,true);
                    }
                }
            }
            if(park||InLocal&&eye.x>9000)Add(playTrees);else{
                Add(courtyard);
                if((eye-centreOrigin).sqrMagnitude<(range+602)*(range+602))Add(plazaTrees);
            }
            if(!park)foreach(var id in resident){
                var tile=tiles[id];
                if(tile.trees.Count>0&&tile.canopy.SqrDistance(eye)<=range*range)Add(tile.trees);
            }
            if(!mirror&&!park)DrawBeds(view,eye,forward,cone);
            for(int i=0;i<groves.Length;i++)groves[i].Flush(view,!mirror&&i%3!=0&&!sparseShadow);
            if(!mirror&&sparseShadow)foreach(var caster in canopyCasters)caster.Flush(view,true,true);
        }
        if(InLocal){
            foreach(var p in players){
                Pass(p.view,false,p.close&&quality==0);
                foreach(var g in litter)g.Flush(p.view,false);
            }
            return;
        }
        Pass(cam,false);
        foreach(var g in litter)g.Flush(cam,false);
        if(rear&&rear.enabled)Pass(rear,true);
    }
}
