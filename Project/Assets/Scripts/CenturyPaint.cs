using UnityEngine;
using System.Collections.Generic;

public partial class Chengdu {
    // The paired ways have different node spacing. Slice both inner stripes
    // at the same northings so they can never cross where carriageways pinch.
    const float paintSouth=6810,paintNorth=7330;
    readonly List<(Vector3 east,Vector3 west)> centurySeam=new();
    static bool PairedCentre(Street r)=>r.century&&Mathf.Max(r.a.z,r.b.z)>paintSouth&&Mathf.Min(r.a.z,r.b.z)<paintNorth;
    static Vector3 InsidePoint(Street r,bool start){
        float tangent=start?r.seamIn:r.seamOut;
        return (start?r.a:r.b)-(Right(r.Dir)+r.Dir*tangent)*(r.w*.5f-.2f);
    }
    void CenturyMarkings(){
        var paired=streets.FindAll(PairedCentre);
        // This uninterrupted section contains no cross streets. If new OSM
        // cuts arrive, keep ordinary stop-line clipping on both sides.
        var cuts=new SortedSet<float>{paintSouth,paintSouth+20,paintNorth-20,paintNorth};
        foreach(var r in paired){
            if(r.cutIn>0||r.cutOut>0||float.IsNaN(r.seamIn)||float.IsNaN(r.seamOut))return;
            float z=InsidePoint(r,true).z;
            if(z>paintSouth&&z<paintNorth)cuts.Add(z);
        }
        foreach(float z in cuts){
            bool local(float h)=>h>=paintSouth+20&&h<=paintNorth-20;
            Vector3 e=default,w=default;
            foreach(var r in paired){
                var p=InsidePoint(r,true);var q=InsidePoint(r,false);
                if(z<Mathf.Min(p.z,q.z)-.001f||z>Mathf.Max(p.z,q.z)+.001f)continue;
                var hit=Vector3.Lerp(p,q,Mathf.InverseLerp(p.z,q.z,z));
                if(r.Dir.z>0)e=hit;else w=hit;
            }
            if(e==default||w==default){centurySeam.Clear();return;}
            var mid=(e+w)*.5f;
            // Taper onto existing edge paint beyond the bend.
            float blend=local(z)?1:Mathf.Clamp01(Mathf.Min(z-paintSouth,paintNorth-z)/20);
            centurySeam.Add((Vector3.Lerp(e,mid+XZ(.168f,0),blend),Vector3.Lerp(w,mid-XZ(.168f,0),blend)));
        }
    }
    void MedianPaint(Batch batch,Street road){
        var a=InsidePoint(road,true);var b=InsidePoint(road,false);
        void Paint(Vector3 p,Vector3 q)=>batch.RoadPaint("edb548",p,q,.145f,.024f);
        foreach(var p in new[]{a,b}){
            if(p.z<paintSouth||p.z>paintNorth){
                var end=p.z<paintSouth?centurySeam[0]:centurySeam[^1];
                Paint(p,road.Dir.z>0?end.east:end.west);
            }
        }
        if(road.Dir.z<0)return;
        // The northbound tile owns both lines. Every interval starts at
        // the northing of an edge or an added taper joint.
        for(int i=1;i<centurySeam.Count;i++){
            var l=centurySeam[i-1];var r=centurySeam[i];
            float z=(l.east.z+r.east.z)*.5f;
            if(z<a.z||z>=b.z)continue;
            Paint(l.east,r.east);Paint(l.west,r.west);
            var side=XZ(1.47f,0);
            var up=Vector3.up*.021f;
            batch.Face("414650",l.west-side+up,r.west-side+up,r.east+side+up,l.east+side+up);
        }
    }
}
