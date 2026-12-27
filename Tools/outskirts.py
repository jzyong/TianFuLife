"""Distant district shells beyond the drivable boundary, from the same
Geofabrik Sichuan extract as urban.py. Derived data under ODbL 1.0."""
from pathlib import Path
import osmium, numpy as np, shapely as sh
from math import atan2, degrees, sqrt
from random import Random
from collections import Counter
out=Path('Project/Assets/Resources/Outskirts.txt')
def xy(loc):return ((loc.lon-104.0961)*96000,(loc.lat-30.4946298)*110865)
inner=sh.box(-5600,-11550,2350,13000)
outer=inner.buffer(8300)
housing={'residential','commercial','retail','industrial','university'}
records=[];lots=[];block=[];counts=Counter()
def emit(tag,x,z,w,d,h,yaw,key):
    counts[tag]+=1
    records.append(f'{tag}|{x:.1f},{z:.1f}|{w:.1f}|{d:.1f}|{h:.1f}|{yaw:.2f}|{key}')
def floors(tags,area):
    try:return min(350,max(3,float(tags.get('height','').strip('m '))))
    except ValueError:pass
    try:return min(305,max(3,float(tags.get('building:levels',''))*3.25))
    except ValueError:return min(74,max(9,sqrt(area)*1.1))
for a in osmium.FileProcessor('.cache/sichuan.osm.pbf').with_locations('sparse_mem_array').with_filter(osmium.filter.KeyFilter('landuse','building','natural','amenity')):
    if not a.is_way() or not a.is_closed() or len(a.nodes)<4 or not a.nodes[0].location.valid():continue
    center=xy(a.nodes[0].location)
    if center[0]<-15000 or center[0]>11500 or abs(center[1])>22000:continue
    is_building=a.tags.get('building')
    if is_building and inner.contains(sh.Point(center)):continue
    kind=a.tags.get('landuse') or a.tags.get('amenity')
    if not is_building and kind not in housing and a.tags.get('natural')!='water':continue
    poly=sh.Polygon([xy(n.location) for n in a.nodes if n.location.valid()]).buffer(0)
    if poly.area<65 or not outer.intersects(poly):continue
    if is_building:
        block.append(poly)
        box=poly.minimum_rotated_rectangle
        (x,y),(u,v),(s,t)=list(box.exterior.coords)[:3]
        w,d=np.hypot(u-x,v-y),np.hypot(s-u,t-v)
        if min(w,d)<6 or max(w,d)>240:continue
        h=floors(a.tags,poly.area)
        if h>=10:emit('B',*box.centroid.coords[0],w*.95,d*.95,h,degrees(atan2(y-v,u-x)),a.id)
    elif a.tags.get('natural')=='water':block.append(poly)
    elif 2700<poly.area<1800000 and not inner.contains(poly):lots.append((a.id,kind,poly))
print('mapped',counts,len(lots),flush=True)
tree=sh.STRtree(block)
reserved=set()
for key,kind,poly in lots:
    rng=Random(key)
    left,low,right,top=poly.bounds
    base=rng.choice([40,53,71,85,95]) if kind=='residential' else rng.choice([44,75,102]) if kind=='commercial' else rng.choice([14,20,28])
    yaw=rng.choice([0,9,20,-8,-23])
    for x in np.arange(left+24,right,64):
        for z in np.arange(low+20,top,58):
            pos=sh.Point(x,z)
            if not outer.contains(pos) or inner.distance(pos)<80 or not poly.contains(pos):continue
            cell=(round(x/48),round(z/43))
            if cell in reserved or len(tree.query(sh.box(x-25,z-22,x+25,z+22),predicate='intersects')):continue
            reserved.add(cell)
            emit('I',x,z,rng.uniform(23,39),rng.uniform(17,27),base*rng.uniform(.86,1.06),yaw,key)
out.write_text('\n'.join(records)+'\n')
print('all',counts)
