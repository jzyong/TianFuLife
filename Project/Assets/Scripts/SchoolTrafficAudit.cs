using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class Chengdu {
    // Run the ordinary Traffic loop, including its collision checks. Remove
    // unrelated random spawns so a red light or a queue cannot mask a miss.
    IEnumerator CrossingTrafficRun(string dir){
        var pool=job.agents;
        var car=pool[0];var bus=pool[pool.Count-1];
        var backup=new List<Agent>(pool);
        var savedFoot=foot;var savedPartner=partner;
        var savedSpeed=car.speed;var busSpeed=bus.speed;
        var savedKind=bus.kind;
        job.agents=new List<Agent>(1);
        SetFleet(bus,5);
        foreach(bool local in new[]{true,false}){
            var edge=local?schoolRoad:streets.Find(LexueMouth);
            var axis=edge.Dir;var side=Right(axis);
            var cross=local?SchoolCrossing:LexueNode-LexueForward*11.05f;
            var site=local?"zhixue":"lexue";
            float maxStep=0,lip=0,walk=0;
            for(int k=-1;k<=1;k+=2){
                float prev=WalkingHeight(cross+side*(k*3.98f),false);
                for(int i=0;i<=155;i++){
                    float h=WalkingHeight(cross+side*(k*(4+.02f*i)),false);
                    if(i==1)lip=Mathf.Max(lip,h);
                    maxStep=Mathf.Max(maxStep,Mathf.Abs(h-prev));prev=h;
                    if(i==117)walk=Mathf.Max(walk,h);
                }
            }
            Debug.Log($"YIELD {site} step {maxStep*1000:F2} lip {lip:F3} path {walk:F3}");
            foreach(var vehicle in new[]{car,bus})for(int k=-1;k<=1;k+=2){
                var agent=vehicle;var f=axis*k;var right=Right(f);
                agent.prev=k>0?edge.a:edge.b;agent.next=k>0?edge.b:edge.a;
                float distance=local||k>0?32:10.8f;
                float speed=distance<15?3:10;
                var start=cross-f*distance+TrafficOffset(agent.prev,agent.next);
                job.agents.Clear();job.agents.Add(agent);
                agent.actual=agent.speed=speed;
                agent.cachedPosition=start;agent.cachedForward=f;
                agent.hull=TrafficHull(agent,start,Yaw(f));agent.t.SetPositionAndRotation(start,Q(Yaw(f)));
                agent.waiting=agent.retreat=agent.conflictWait=0;
                // Only the companion is on the far curb. The controlled walker
                // is outside the crossing and outside the approaching lane.
                foot=cross-right*6.6f+f*4;
                partner=cross-right*4.39f;
                float Gap()=>Vector3.Dot(cross-agent.cachedPosition,f)-HalfLength(agent.kind);
                float Braking(int frames){
                    float peak=0;
                    for(int j=0;j<frames;j++){
                        float before=agent.actual;
                        Traffic(.02f);s.clock+=.02f;
                        peak=Mathf.Max(peak,(before-agent.actual)*50);
                    }
                    return peak;
                }
                float decel=Braking(330),gap=Gap();
                bool stopped=agent.actual<.02f&&gap>=2.68f&&gap<=3.7f;
                foot=cross+right*.4f;partner=cross+right*5.8f;
                Braking(65);
                bool held=Mathf.Abs(gap-Gap())<.02f;
                foot=partner+f*1.2f;
                Braking(132);
                bool clear=Gap()<0&&agent.actual>1;
                Debug.Log($"YIELD {site} kind {agent.kind} dir {k} gap {gap:F2} stopped {stopped} held {held} clear {clear} brake {decel:F2}");
                agent.t.position=agent.cachedPosition=P(0,-90,0);
            }
        }
        job.agents=backup;car.speed=savedSpeed;bus.speed=busSpeed;if(savedKind>0)SetFleet(bus,savedKind);else{bus.fleet[bus.kind].SetActive(false);bus.kind=0;}
        foot=savedFoot;partner=savedPartner;yield return null;
    }
}
