"""Offline footprint checks. Mirrors ReadCity and ApproachLength in the player."""
from math import hypot
from pathlib import Path
import shapely as sh
from shapely.affinity import rotate

data=Path(__file__).resolve().parents[1]/'Project/Assets/Resources'

def xy(s):
    return tuple(map(float,s.split(',')))

def rows(name):
    for line in (data/(name+'.txt')).read_text().splitlines():
        yield line.split('|')

def road_envelopes():
    streets=[]
    for a,b,width,one,name,*_ in rows('Roads'):
        x,z=xy(a)
        u,v=xy(b)
        if max(x,u)<-950 or min(x,u)>530 or max(z,v)<-650 or min(z,v)>650:
            continue
        shifted=name=='定安路' and one=='1' and abs((u+x)*.5-300)<810
        shift=.66 if shifted else 0
        radius=9.75/2 if shifted else max(float(width)/2,2.52)
        length=hypot(u-x,v-z)
        if not length:
            continue
        dx,dz=(u-x)/length,(v-z)/length
        extended=sh.LineString([(x-dx*1.6+dz*shift,z-dz*1.6-dx*shift),
                                (u+dx*1.6+dz*shift,v+dz*1.6-dx*shift)])
        streets.append(extended.buffer(radius,cap_style='flat'))
    result=sh.union_all(streets)
    sh.prepare(result)
    return result

def check():
    roads=road_envelopes()
    paving=sh.union_all([sh.Polygon([xy(a) for a in pts.split(';')]) for _,pts in rows('WanWalks')])
    assert len(paving.geoms)==5 and roads.disjoint(paving)
    buildings,exits,before=[],[],[]
    print('Paved area m²',round(paving.area,2),'parts',len(paving.geoms))
    for _,pair,key,width,depth,_,angle,_ in rows('WanHomes'):
        x,z=xy(pair)
        w,d=float(width),float(depth)
        def slab(half,a,b):
            return rotate(sh.box(x-half,z+a,x+half,z+b),-float(angle),origin=(x,z))
        buildings.append(slab(w/2,-d/2,d/2))
        for side in (-1,1):
            apron=slab(w/2+.07,side*7.865,side*12.935)
            before.append(slab(2.35,side*12.76,side*16.96))
            length=next((i/5 for i in range(21,0,-1)
                         if roads.disjoint(slab(2.55,side*12.44,side*(13.08+i/5)))),0)
            if length<4.19:
                print('Trimmed',key,pair,'side',side,'length m',length)
            if length:
                apron=apron.union(slab(2.35,side*12.76,side*(12.76+length)))
            assert roads.disjoint(apron),pair
            exits.append(apron)
    connected=sum(g.intersects(paving) for g in exits)
    assert connected==69 and len(exits)==76 and paving.disjoint(sh.union_all(buildings))
    gap=min(g.distance(q) for i,g in enumerate(buildings) for q in buildings[:i])
    clearance=min(g.distance(roads) for g in buildings)
    assert gap>4 and clearance>3
    print('Forecourts connected',connected,'out of',len(exits))
    print('Minimum road envelope clearance m',round(clearance,3))
    print('Minimum inter-building clearance m',round(gap,3))
    print('Porch overlap m² before',round(sh.union_all(before).intersection(roads).area,2),
          'after',round(sh.union_all(exits).intersection(roads).area,2))

if __name__=='__main__':
    check()
