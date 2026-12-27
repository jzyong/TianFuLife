using System.Linq;
using UnityEngine;

public partial class Chengdu {
    // Stored per world. Blink time only advances in the active simulation.
    sealed class TurnCircuit {
        public int direction; // -1 left, 1 right, 2 hazard
        float phase,deflection;
        public bool On(int side)=>phase<.34f&&(direction==side||direction==2);
        public void Toggle(int side){
            direction=direction==side?0:side;
            phase=deflection=0;
        }
        public void Advance(float dt,float steer,float deltaYaw){
            if(direction==0)return;
            phase=Mathf.Repeat(phase+dt,.68f);
            if(direction==2)return;
            deflection=Mathf.Max(0,deflection+deltaYaw*direction);
            // Wait for a completed turn, not just a brief correction on a straight.
            if(deflection>22&&Mathf.Abs(steer)<.095f)Toggle(direction);
        }
    }
    Transform[] calipers;
    readonly Renderer[][] blinkFront=new Renderer[2][],blinkRear=new Renderer[2][];
    MaterialPropertyBlock amber;
    void VehicleHardware(Transform[] parts){
        calipers=wheels.Select(w=>parts.First(p=>p.name=="Caliper"+w.name.Substring(5))).ToArray();
        for(int i=0;i<2;i++){
            string side=i==0?"L":"R";
            blinkFront[i]=parts.First(t=>t.name=="FrontTurn"+side).GetComponentsInChildren<Renderer>(true);
            blinkRear[i]=parts.First(t=>t.name=="RearTurn"+side).GetComponentsInChildren<Renderer>(true);
        }
        amber=new MaterialPropertyBlock();
        amber.SetVector("_EmissiveColor",new Vector4(10800,2550,18,1));
        amber.SetColor("_UnlitColor",new Color(1,.42f,.025f));
    }
    void IndicatorKeys(){
        int key=Input.GetKeyDown(KeyCode.Comma)?-1:Input.GetKeyDown(KeyCode.Period)?1:
            Input.GetKeyDown(KeyCode.Slash)?2:0;
        if(key==0)return;
        s.turns.Toggle(key);
        Tell(s.turns.direction==0?"转向灯已关闭":key==2?"危险警示灯":key<0?"左转向灯":"右转向灯");
    }
    void IndicatorLights(){
        for(int i=0;i<2;i++){
            bool lit=s.turns.On(i*2-1);
            foreach(var strip in blinkFront[i])strip.SetPropertyBlock(lit?amber:null);
            foreach(var strip in blinkRear[i])strip.SetPropertyBlock(lit?amber:brakeLight);
        }
    }
    void IndicatorHud(float x){
        for(int d=-1;d<=1;d+=2){
            bool active=s.turns.On(d);
            Color c=active?(s.turns.direction==2?Gold:Mint):ColorOf("5a6977");
            float cx=x+d*24;
            RectFill(cx-9,566,18,4,c);
            for(int j=0;j<6;j++)RectFill(cx+d*(9-j*2)-1,567-j,2,2+j*2,c);
        }
    }

    void AuditVehicle(){
        var model=body.Find("RiverSUV");
        var levels=model.GetComponent<LODGroup>().GetLODs();
        var axis=(wheels[0].position+wheels[1].position-wheels[2].position-wheels[3].position)*.5f;
        var unit=model.TransformVector(Vector3.forward);
        Debug.Log($"AUDIT metre {unit.magnitude} forward {Vector3.Dot(unit,body.forward)} wheelbase {axis.magnitude:F3}");
        bool valid=levels.Length==3&&Mathf.Abs(axis.magnitude-2.779f)<.001f&&Vector3.Dot(axis,body.forward)>2.778f;
        var sizes=new[]{436688,174909,94910};
        for(int i=0;i<levels.Length;i++){
            var parts=levels[i].renderers;
            var tri=parts.Sum(r=>(int)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3);
            if(i==0)foreach(var r in parts.Where(r=>r.transform.parent.name=="Cabin"||r.transform.parent.name=="Body"))
                Debug.Log($"AUDIT mesh {r.name} bounds {r.localBounds}");
            valid&=parts.Length==21&&tri==sizes[i]&&parts.All(r=>r.sharedMaterial&&r.sharedMaterial.shader.isSupported);
            Debug.Log($"AUDIT RiverSUV LOD{i} triangles {tri} renderers {parts.Length}");
        }
        valid&=blinkFront.All(set=>set.Length==3)&&blinkRear.All(set=>set.Length==3)&&tail.Length==3;
        Debug.Log($"AUDIT SUV ready {valid} hub {steering.localPosition}");
    }
    void AuditSUV(){
        bool ok=wheels.Length==4&&calipers.Length==4;
        float spin=s.spin,steering=s.chassis.steering;
        s.chassis.steering=.36f;Sync();
        var still=calipers.Select(t=>t.rotation).ToArray();
        var rotating=wheels.Select(t=>t.rotation).ToArray();
        s.spin+=97;Sync();
        for(int i=0;i<4;i++){
            ok&=(wheels[i].position-calipers[i].position).sqrMagnitude<1e-8f;
            ok&=Quaternion.Angle(still[i],calipers[i].rotation)<.1f;
            ok&=Mathf.Abs(Quaternion.Angle(rotating[i],wheels[i].rotation)-97)<.1f;
        }
        s.spin=spin;s.chassis.steering=steering;Sync();
        for(int i=0;i<4;i++){
            float change=Quaternion.Angle(still[i],calipers[i].rotation);
            ok&=i<2?change>10:change<.1f;
        }
        Debug.Log("AUDIT hardware "+ok);
        var t=new TurnCircuit();
        t.Toggle(-1);bool lights=t.On(-1)&&!t.On(1);
        t.Advance(.35f,-1,-35);lights&=!t.On(-1)&&t.direction==-1;
        t.Advance(.35f,-1,0);lights&=t.On(-1);
        t.Advance(.02f,0,0);lights&=t.direction==0;
        t.Toggle(1);lights&=t.On(1)&&!t.On(-1);
        t.Toggle(2);t.Advance(.68f,0,35);lights&=t.On(-1)&&t.On(1);
        t.Toggle(2);lights&=t.direction==0;
        Debug.Log("AUDIT lights "+lights);
    }
}
