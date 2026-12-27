using UnityEngine;

public partial class Chengdu {
    float Remaining(){
        float metres=0;var previous=Flat(s.p);
        foreach(var node in s.route){metres+=Vector3.Distance(previous,node);previous=node;}
        return metres;
    }
    static string DistanceText(float d)=>d>=1000?(d*.001f).ToString("0.00")+" km":Mathf.CeilToInt(d)+" m";
    Texture2D limitDisc;
    void StartAt(int id){
        if(walking)EndPair();
        if(park)Switch(0);
        if(s.parking){Destroy(s.parking.GetComponent<MeshFilter>().sharedMesh);Destroy(s.parking);s.parking=null;}
        SelectCar(0);menu=0;throttle=turn=0;brake=false;
        if(id!=0){
            // Generate exactly the curb bay that the normal navigation arrival
            // would use. Do not place the car on the raw landmark coordinate.
            Navigate(id);
            if(!s.parking){SelectCar(0);Tell("目的地没有可用车位，已回到地库");return;}
            s.p=s.bay+Vector3.up*.04f;s.yaw=Yaw(s.bay-s.aisle);
            s.basement=s.pilot=s.backing=false;s.parked=true;s.destination=id;s.route.Clear();
            foreach(var a in job.agents)if(a.cachedPosition.y>=0&&(a.cachedPosition-s.p).sqrMagnitude<225)a.t.position=a.cachedPosition=P(0,-90,0);
        }
        s.view=0;orbit=elevation=0;zoom=1;RefreshRoad(true);Sync();LightPreset();
        Stream(s.p,true);Tell(Labels[id]+"   ·   E 下车同行");
    }
    void LimitDisplay(float w){
        if(!limitDisc){
            limitDisc=new Texture2D(96,96,TextureFormat.RGBA32,false);
            for(int i=0;i<96;i++)for(int j=0;j<96;j++){
                float r=Vector2.Distance(new Vector2(i,j),new Vector2(47.5f,47.5f));
                limitDisc.SetPixel(i,j,r>47?Color.clear:r<38?Color.white:ColorOf("df3e3e"));
            }
            limitDisc.Apply();
        }
        bool warn=speeding;
        RectFill(w-238,468,214,54,warn?ColorOf("a6292b"):Ink);
        GUI.DrawTexture(new Rect(w-230,472,46,46),limitDisc);
        TextAt(w-230,480,speedLimit.ToString(),18,Ink,46,TextAnchor.MiddleCenter);
        TextAt(w-174,479,warn?"超速  +"+(Mathf.RoundToInt(Mathf.Abs(s.speed)*3.6f)-speedLimit)+" km/h":
            currentRoad!=null&&currentRoad.posted?"道路限速":"模拟限速",17,warn?Color.white:Pale,146);
    }
}
