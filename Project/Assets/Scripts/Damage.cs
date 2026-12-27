using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    // Local damage follows the vehicle, not the LOD renderer. Imported meshes and
    // pooled saloons remain shared until the first impact that damages that car.
    sealed class Damage {
        public float loss,hitAgain,repair,roll,spin,lift,vertical,rest,spinYaw;
        public bool overturned,glassBroken,partLost;
        public bool rolling=>Mathf.Abs(spin)>.001f||lift>0;
        public readonly Dictionary<MeshFilter,Mesh> originals=new();
        public Vector3 dent;
        public float crush;
        public void Release(){
            foreach(var entry in originals){
                if(!entry.Key)continue;
                var edited=entry.Key.sharedMesh;
                entry.Key.sharedMesh=entry.Value;
                if(edited!=entry.Value)Object.Destroy(edited);
            }
            originals.Clear();
        }
        public void Bend(Transform root,bool player,Vector3 local,float depth){
            if(!root)return;
            foreach(var mesh in root.GetComponentsInChildren<MeshFilter>(true)){
                var source=mesh.sharedMesh;
                if(!source||!source.isReadable)continue;
                bool window=source.name.StartsWith("Glass_");
                if(player&&!window&&!source.name.StartsWith("Body_"))continue;
                if(!player&&!mesh.gameObject.activeInHierarchy)continue;
                if(!originals.ContainsKey(mesh)){
                    originals.Add(mesh,source);
                    mesh.sharedMesh=Object.Instantiate(source);
                }
                var target=mesh.sharedMesh;
                var matrix=root.worldToLocalMatrix*mesh.transform.localToWorldMatrix;
                var inverse=matrix.inverse;
                var verts=target.vertices;
                Vector3 axis=Flat(local).normalized;
                float radius=.62f+depth*1.8f;
                for(int k=0;k<verts.Length;k++){
                    var v=matrix.MultiplyPoint3x4(verts[k]);
                    var offset=v-local;
                    float weight=1-offset.sqrMagnitude/(radius*radius);
                    if(weight<=0)continue;
                    float buckle=Mathf.Sin(v.x*27+v.z*13+v.y*9);
                    v+=(-axis+Vector3.up*(.24f+.18f*buckle))*depth*weight*weight;
                    verts[k]=inverse.MultiplyPoint3x4(v);
                }
                target.vertices=verts;
                if(window&&glassBroken||partLost&&!window){
                    // Cut out the damaged pane or torn fascia, including across LOD changes.
                    var centre=window?new Vector3(local.x*.86f,1.18f,local.z*.60f):local;
                    float r=window?.53f:.34f;
                    for(int j=0;j<target.subMeshCount;j++){
                        var tri=target.GetTriangles(j);int count=0;
                        for(int t=0;t<tri.Length;t+=3){
                            var middle=(verts[tri[t]]+verts[tri[t+1]]+verts[tri[t+2]])/3;
                            var q=matrix.MultiplyPoint3x4(middle);
                            if((q-centre).sqrMagnitude<r*r)continue;
                            tri[count++]=tri[t];tri[count++]=tri[t+1];tri[count++]=tri[t+2];
                        }
                        if(count!=tri.Length)target.SetTriangles(tri,0,count,j,false);
                    }
                }
                target.RecalculateBounds();
            }
        }
        public void StartRoll(float side){
            if(rolling||overturned||Mathf.Abs(side)<11.5f)return;
            spin=Mathf.Clamp(-side*19,-560,560);
            vertical=Mathf.Clamp(Mathf.Abs(side)*.14f,1.6f,4.5f);
        }
        // Integrate angular and vertical velocities independently. Corners dissipate
        // energy at successive ground contacts, leaving the vehicle upright or on its roof.
        public bool Advance(float dt){
            lift+=vertical*dt-4.905f*dt*dt;vertical-=9.81f*dt;
            float old=roll;roll+=spin*dt;
            if(lift<=0){
                lift=0;
                if(vertical< -1)vertical*=-.25f;else vertical=0;
                if(Mathf.FloorToInt((old+45)/90)!=Mathf.FloorToInt((roll+45)/90))spin*=.78f;
                spin=Mathf.MoveTowards(spin,0,dt*135);
                if(Mathf.Abs(spin)<65){
                    float target=Mathf.Round(roll/180)*180;
                    roll=Mathf.MoveTowards(roll,target,dt*145);
                    if(roll==target&&vertical==0){
                        spin=0;overturned=Mathf.Abs(Mathf.DeltaAngle(roll,0))>90;
                        roll=overturned?180:0;return true;
                    }
                    spin=Mathf.Sign(target-roll)*.01f;
                }
            }
            return false;
        }
        public float Height(float halfHeight,float halfWidth){
            float angle=roll*Mathf.Deg2Rad;
            return lift+halfHeight*(Mathf.Abs(Mathf.Cos(angle))-Mathf.Cos(angle))+halfWidth*Mathf.Abs(Mathf.Sin(angle));
        }
    }
    void RestoreBody(){
        s.damage.Release();s.damage=new Damage();
    }
    void ResetTrafficDamage(Agent a){
        a.damage.Release();a.damage=new Damage();
    }
    void Debris(Vector3 point,Vector3 normal,bool pane){
        if((point-s.p).sqrMagnitude>80*80)return;
        for(int i=0;i<(pane?6:1);i++){
            var chip=GameObject.CreatePrimitive(PrimitiveType.Cube);chip.name=pane?"Glass chip":"Trim";
            chip.transform.SetParent(s.root,false);chip.transform.position=point;
            chip.transform.localScale=pane?P(.07f+.012f*i,.015f,.045f):P(.46f,.09f,.17f);
            chip.GetComponent<Collider>().enabled=false;
            chip.GetComponent<Renderer>().sharedMaterial=Mat(pane?"98c9d7":"35383b");
            var rb=chip.AddComponent<Rigidbody>();
            rb.linearVelocity=normal*(1+i*.28f)+Right(normal)*(i*.7f-1.6f)+Vector3.up*(1+i*.38f);
            rb.angularVelocity=P(5,i-3,7);Destroy(chip,pane?.85f:.62f);
        }
    }
    void Strike(Damage d,Transform car,Vector3 center,float yaw,Vector3 normal,float deltaV,float length,float width,bool player){
        if(deltaV<2||s.clock<d.hitAgain)return;
        d.hitAgain=s.clock+.23f;
        var outward=Q(-yaw)*-normal;
        var local=outward/Mathf.Max(.001f,Mathf.Max(Mathf.Abs(outward.z)/length,Mathf.Abs(outward.x)/width));
        local.y=.74f;
        var point=center+Q(yaw)*local;
        d.loss=Mathf.Min(1,d.loss+Mathf.Pow(Mathf.InverseLerp(3,25,deltaV),1.45f));
        if(!d.glassBroken&&deltaV>9){
            d.glassBroken=true;Debris(point+Vector3.up*.46f,normal,true);CrashSound(2,.65f,point);
        }
        if(!d.partLost&&deltaV>14){d.partLost=true;Debris(point,normal,false);}
        d.dent=local;d.crush=Mathf.Max(d.crush,Mathf.Lerp(.045f,.55f,Mathf.InverseLerp(2,25,deltaV)));
        d.Bend(car,player,local,d.crush);
        if(!garage&&!park)d.StartRoll(outward.x*deltaV);
    }
    bool TickWreck(float dt){
        var d=s.damage;
        if(d.rolling){
            s.speed=Mathf.MoveTowards(s.speed,0,dt*7);
            s.chassis.sideSpeed=Mathf.MoveTowards(s.chassis.sideSpeed,0,dt*7);
            var end=s.p+Q(s.yaw)*P(s.chassis.sideSpeed,0,s.speed)*dt;
            if(end.x< -5600||end.x>2350||end.z< -11550||end.z>13000||
                Blocked(end,s.yaw,s.yaw,false,out _,out _,out _))s.speed=s.chassis.sideSpeed=0;
            else s.p=end;
            if(d.Advance(dt)){
                s.speed=s.chassis.sideSpeed=s.chassis.yawRate=0;
                CrashSound(1,.65f,s.p);s.pilotAcceleration=0;
                if(s.pilot&&!d.overturned&&s.destination>=0)Replan(true);
            }
            return true;
        }
        if(d.overturned){
            d.rest+=dt;
            if(s.pilot&&d.rest>2){
                d.rest=0;
                if(Relocate(true)){d.overturned=false;d.roll=0;}
            }else if(!s.pilot&&d.rest<dt*1.5f)Tell("车辆侧翻  ·  R 修复并复位");
            return true;
        }
        if(d.loss<.95f)return false;
        s.speed=Mathf.MoveTowards(s.speed,0,dt*8);
        if(Mathf.Abs(s.speed)>.01f)return false;
        d.repair+=dt;
        if(d.repair>2.8f){d.loss=.38f;d.repair=0;Tell("已抢修  ·  动力受限，按 R 完全修复");}
        return true;
    }
}
