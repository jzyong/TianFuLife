"""Derive Jinjiang west-bank envelopes from our ODbL Districts and Roads extracts."""
from pathlib import Path
from math import cos, sin, radians
import shapely as geo
from shapely.geometry import Polygon, LineString
from shapely.geometry.polygon import orient

db=Path(__file__).resolve().parents[1]/'Project/Assets/Resources'
def point(s):
    return tuple(map(float,s.split(',')))
def xy(p):
    return '%.2f,%.2f'%tuple(p)
roads=[]
for row in (db/'Roads.txt').read_text().splitlines():
    a,b,w,*_=row.split('|')
    roads.append(LineString([point(a),point(b)]).buffer(float(w)/2+.55))
tree=geo.STRtree(roads)
rows=[]
towers=[]
for row in (db/'Districts.txt').read_text().splitlines():
    kind,name,levels,raw=row.split('|')
    if kind!='B':continue
    ring=list(map(point,raw.split(';')))
    x,z=ring[0]
    if name=='成都世纪城新国际会展中心':
        hall=Polygon(ring)
        hallkey=raw.split(';')[0]
    annex=(x,z) in [(-1704.98,7197.63),(-1744.40,6933.51)]
    if not annex and not (-2000<x<-1780 and 6845<z<7510):continue
    # One mapped unit has 48 in the name field and no levels tag.
    if not levels and name=='48' and -1814<x<-1812: levels='48'
    if not annex and levels not in ('45','47','48'):continue
    original=Polygon(ring)
    p=orient(original.simplify(.88),sign=-1)
    assert p.is_valid and abs(p.area/original.area-1)<.055 and not tree.query(p,predicate='intersects').size
    verts=list(p.exterior.coords)[:-1]
    ids={v:i for i,v in enumerate(verts)}
    roof=[]
    for t in geo.constrained_delaunay_triangles(p).geoms:
        roof.extend(ids[v] for v in list(orient(t,sign=-1).exterior.coords)[:3])
    assert len(roof)==3*(len(verts)-2)
    if not annex:towers.append(p)
    rows.append('|'.join(['Pavilion' if annex else 'Peak',raw.split(';')[0],'2' if annex else levels,';'.join(map(xy,verts)),','.join(map(str,roof)),xy(geo.maximum_inscribed_circle(p).coords[0])]))
assert len(towers)==10, len(towers)

# Radial sections across the traced crescent, trimmed at the service road.
# Each connector shares both its end sections with the neighbouring halls.
def section(deg):
    a=radians(deg)
    ray=LineString([(-2264,7084),(-2264+420*cos(a),7084+420*sin(a))])
    line=max(geo.get_parts(ray.intersection(hall)),key=lambda g:g.length)
    assert 138<line.length<201, (deg,line.length)
    return [point(xy(line.interpolate(d).coords[0])) for d in (1,-2.4)]
parts=[]
cuts=[-89]+[a+j for a in range(-70,71,20) for j in (-1.15,1.15)]+[90]
for i,(lo,hi) in enumerate(zip(cuts,cuts[1:])):
    n=2 if i%2 else 10
    sections=[section(lo+(hi-lo)*j/n) for j in range(n+1)]
    p=Polygon([l for l,r in sections]+[r for l,r in reversed(sections)])
    assert p.is_valid and not tree.query(p,predicate='intersects').size, (lo,hi)
    parts.append(p)
    # A common radius on both ends of each adjacent wedge keeps paving seams closed.
    def apron(l):
        spot=geo.Point(l)
        return '%.2f'%min(76,spot.distance(roads[tree.nearest(spot)])-4)
    rows.append('|'.join(['Expo',hallkey,str(i),';'.join(xy(p) for pair in sections for p in pair),
                          ';'.join(apron(l) for l,r in sections)]))
area=geo.union_all(parts)
assert area.geom_type=='Polygon' and area.intersection(hall).area/hall.area>.94
assert not any(area.intersects(t) for t in towers)
(db/'Skyline.txt').write_text('\n'.join(rows)+'\n')
print(len(towers),'residential outlines,',len(parts),'exhibition sections, overlap %.2f%%'%(100*area.intersection(hall).area/hall.area))
