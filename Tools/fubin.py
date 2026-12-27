"""Bake the east-bank footprints and mapped pedestrian spine, in game metres."""
import json
import random
from pathlib import Path
import shapely as geo
from shapely.geometry.polygon import orient

root = Path(__file__).resolve().parents[1]
db = root / "Project/Assets/Resources"

def xy(v):
    return round((v[0]-104.0961)*96000,2),round((v[1]-30.4946298)*110865,2)

def point(p):
    return tuple(map(float,p.split(',')))

def key(p):
    return '%.2f,%.2f'%p

def path(seq):
    return ';'.join(map(key,seq))

def rows(name):
    for line in (db/(name+'.txt')).read_text().splitlines():
        yield line.split('|')

area = geo.box(-1850,7280,-1220,7900)
ways = {}
ids = {}
for i,t,coords in json.loads((root/'.cache/region.json').read_text()):
    if i in (484509731,1065034161,243150586):
        ways[i] = [xy(c) for c in coords]
    if 'building' in t and coords and area.contains(geo.Point(xy(coords[0]))):
        ids[key(xy(coords[0]))] = i
garden = geo.Polygon(ways[484509731])
fuhe = geo.Polygon(ways[1065034161])
lane = geo.LineString(ways[243150586])
roads = []
for a,b,w,*_ in rows('Roads'):
    line = geo.LineString([point(a),point(b)])
    if line.intersects(area):
        roads.append(geo.buffer(line,max(2.52,float(w)/2),cap_style='square'))
streets = geo.union_all(roads)
shore = geo.union_all([geo.LineString([point(r[1]),point(r[2])]) for r in rows('Jinjiang') if r[0]=='Bank'])
water = geo.union_all([geo.Polygon(list(map(point,r[1:]))) for r in rows('Jinjiang') if r[0]=='J'])
extra = {'-1398.36,7603.33','-1385.62,7560.42','-1448.44,7530.38','-1348.21,7460.49'}
buildings = []
output = []
cut = 0
for kind,name,count,shape in rows('Districts'):
    start=shape.split(';')[0]
    if kind!='B' or start not in ids:
        continue
    old=geo.Polygon(list(map(point,shape.split(';'))))
    zone=1 if garden.contains(old.centroid) else 2 if fuhe.contains(old.centroid) else 3 if start in extra else 0
    if not zone:continue
    # Preserve the indentations of the courts. Clip the wings that conflict
    # with the game's carriageways and provide clearance for window projections.
    poly=old
    if old.distance(streets)<.98:
        cut+=1
        poly=max(geo.get_parts(old.difference(streets.buffer(1.06,quad_segs=2))),key=lambda g:g.area)
    poly=orient(geo.set_precision(poly.simplify(.08),.01),sign=-1)
    assert poly.is_valid and not poly.interiors and poly.area>48
    ring=list(poly.exterior.coords)
    tris=[]
    for tri in geo.constrained_delaunay_triangles(poly).geoms:
        tris.extend(ring.index(p) for p in list(orient(tri,sign=-1).exterior.coords)[:3])
    levels=int(count) if count else (4 if zone==1 and old.area<220 else 6 if zone==1 else 6 if zone==2 else 7)
    output.append(f'East|{start}|{levels}|{path(ring)}|{zone}|'+','.join(map(str,tris))+'|'+str(ids[start]))
    buildings.append(poly)
walls=geo.union_all(buildings)
assert len(buildings)==92
output.append('Fubin|'+path(lane.coords))
# Mid-block planting footprints leave the north and south junctions free.
rng=random.Random(243150586)
grove=[]
for _ in range(4200):
    p=geo.Point(rng.uniform(-1770,-1465),rng.uniform(7475,7800))
    if not garden.contains(p) or min(walls.distance(p),streets.distance(p))<2.6 or lane.distance(p)<8:continue
    if all(p.distance(q)>7.6 for q in grove):
        grove.append(p)
        output.append('EastTree|'+key(p.coords[0])+'|%.2f'%rng.uniform(.78,1.42))
print(len(buildings),'blocks,',cut,'setbacks,',len(grove),'trees,',round(lane.length,2),'metres')
print('minimum clearance',round(lane.distance(walls),2),'to walls,',round(lane.distance(shore),2),'to bank')
for j in range(0,int(lane.length),40):
    p=lane.interpolate(j)
    print(j,'%.1f %.1f %.1f'%(p.distance(walls),p.distance(streets),p.distance(shore)))
# Independently check new promenade furniture against the actual triangulated
# river. Match the game path in metres, including the bend near the residences.
def ease(x):
    x = min(max(x,0),1)
    return x*x*(3-2*x)

def deck(t,across,along=0):
    a,b = lane.interpolate(t-2.5),lane.interpolate(t+2.5)
    base = lane.interpolate(t)
    dx,dy = (b.x-a.x)/a.distance(b),(b.y-a.y)/a.distance(b)
    across -= 2.62*ease((t-46)/22)*ease((240-t)/31)
    return (base.x+dx*along+dy*across,base.y+dy*along-dx*across)

lamps = [geo.Point(deck(t,-2.7)) for t in range(22,460,11) if abs(t-86)>9]
shelters = [geo.Polygon([deck(t,x,y) for x,y in [(-2.855,5.17),(-2.855,-5.17),(-21.305,-5.17),(-21.305,5.17)]]) for t in (39,168,352)]
stage = geo.Polygon([deck(86,x,y) for x,y in [(-9.79,6.2),(-9.79,-6.2),(-15.21,-6.2),(-15.21,6.2)]])
for group,fixtures in [('lamp',lamps),('shelter',shelters),('stage',[stage])]:
    gap = min(p.distance(water) for p in fixtures)
    print(group,len(fixtures),'min distance to water',round(gap,2))
    assert gap>.12, group

(db/'Fubin.txt').write_text('\n'.join(output)+'\n')
