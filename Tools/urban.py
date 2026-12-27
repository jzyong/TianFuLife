"""Derive local water, street furniture exclusions and plausible infill from the same PBF."""
from pathlib import Path
import math, json, random
import osmium
import shapely as sh
from shapely import Polygon,LineString,Point,STRtree,box
from shapely.affinity import rotate,translate
from collections import Counter
out=Path('Project/Assets/Resources')
def local(p):return (round((p.lon-104.0961)*96000,2),round((p.lat-30.4946298)*110865,2))
def coord(p):return tuple(map(float,p.split(',')))
def pair(p):return '%.2f,%.2f'%p
roads=[];solid=[];patch=[];ponds=[]
for row in (out/'Roads.txt').read_text().splitlines():
 a,b,w,*_=row.split('|')
 roads.append(LineString([coord(a),coord(b)]).buffer(float(w)/2+2.35,quad_segs=3))
for row in (out/'Rails.txt').read_text().splitlines():
 solid.append(LineString(list(map(coord,row.split('|')[1].split(';')))).buffer(6))
for row in (out/'Districts.txt').read_text().splitlines():
 k,n,_,c=row.split('|');p=Polygon(list(map(coord,c.split(';')))).buffer(0)
 if k=='B':solid.append(p)
 if k=='W' and not p.is_empty:ponds.append(p)
for o in osmium.FileProcessor('.cache/sichuan.osm.pbf').with_locations('sparse_mem_array').with_filter(osmium.filter.KeyFilter('landuse','amenity')):
 if not o.is_way() or not o.is_closed() or len(o.nodes)<4 or not o.nodes[0].location.valid():continue
 x,z=local(o.nodes[0].location)
 if not (-6000<x<2750 and -11950<z<13400):continue
 kind=o.tags.get('landuse') or o.tags.get('amenity')
 if kind not in ['residential','commercial','retail','school','university','industrial']:continue
 p=Polygon([local(n.location) for n in o.nodes if n.location.valid()]).buffer(0)
 if p.area<1400 or p.area>1400000:continue
 patch.append((o.id,kind,p))
print('landuse',Counter(x[1] for x in patch),flush=True)
# Keep anchor buildings, the extrapolated basement and local training site unobstructed.
solid.extend([box(-115,-113,115,113),box(-3260,8310,-2900,8510),*ponds])
idx=STRtree(solid+roads)
rand=random.Random(10)
made=[];used=[];counts=Counter()
for oid,kind,p in sorted(patch,key=lambda k:k[2].area):
 if oid==1010394964:continue
 a,b=list(p.minimum_rotated_rectangle.exterior.coords)[:2]
 angle=math.atan2(b[1]-a[1],b[0]-a[0]);angle=(angle+math.pi/4)%(math.pi/2)-math.pi/4
 ux,uz=math.cos(angle),math.sin(angle)
 cx,cz=p.centroid.coords[0];radius=int(math.sqrt(p.area)*1.2/38)+1
 w,d={'school':(43,16),'industrial':(53,32),'residential':(31,16)}.get(kind,(28,26))
 floors={'school':5,'residential':rand.randint(12,30),'industrial':3,'university':6}.get(kind,rand.randint(10,26))
 if oid in (1010394965,1010394966,1010394967,1010398402):floors=18
 for i in range(-radius,radius+1):
  for j in range(-radius,radius+1):
   u=i*(w+23);v=j*(d+31)
   x=cx+u*ux-v*uz;z=cz+u*uz+v*ux
   if not p.contains(Point(x,z)):continue
   shape=Polygon([(x+u*ux-v*uz,z+u*uz+v*ux) for u,v in [(-w/2,-d/2),(w/2,-d/2),(w/2,d/2),(-w/2,d/2)]])
   if not p.contains(shape) or len(idx.query(shape,predicate='intersects')):continue
   if any(math.dist((x,z),q)<39 for q in used[-180:]):continue
   used.append((x,z));counts[kind]+=1
   made.append('I|%s|%s|%s|%s|%d|%.2f|%s'%(pair((x,z)),kind,w,d,max(2,floors+rand.choice([-2,0,0,1])),-math.degrees(angle),oid))
print('infill',len(made),counts,flush=True)
for poly in ponds:
 simple=poly.simplify(1)
 if simple.area<80:continue
 for t in sh.constrained_delaunay_triangles(simple).geoms:
  a,b,c=t.exterior.coords[:3]
  if (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])>0:b,c=c,b
  made.append('W|%s|%s|%s'%(pair(a),pair(b),pair(c)))
(out/'Urban.txt').write_text('\n'.join(made)+'\n')
print('total',len(made))
