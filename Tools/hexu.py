"""Local footprint inference for the Jinhan Rd block. Run from the project root."""
from pathlib import Path
import osmium
from shapely import Polygon,box,LineString,unary_union
from shapely.affinity import rotate,translate

assets=Path("Project/Assets/Resources")
way=1256790330
def parcel():
    osm=osmium.FileProcessor('.cache/sichuan.osm.pbf').with_locations('sparse_mem_array')
    for o in osm.with_filter(osmium.filter.IdFilter([way])):
        if o.is_way():
            return Polygon([((n.lon-104.0961)*96000,(n.lat-30.4946298)*110865) for n in o.nodes])
    raise RuntimeError('missing parcel')

# Number of storeys from plan reporting. Positions are NOT surveyed.
plan=[(109,567,25,7),(165,552,25,18),(208,511,25,32),(270,491,25,2),(333,489,25,-10),
      (329,447,17,1),(264,448,8,1),(202,450,6,1),(135,452,16,1),(118,504,16,83)]
def wings(n):
    if n==25:
        for yaw in (0,120,240):
            yield 0,7.2,14.4,13.6,yaw
        yield 0,0,10,10,0
    else:
        yield 0,0,30,14.5,0

def verify():
    boundary=parcel()
    roads=[]
    for row in (assets/'Roads.txt').read_text().splitlines():
        a,b,w,*_=row.split('|')
        line=LineString([tuple(map(float,p.split(','))) for p in (a,b)])
        if boundary.distance(line)<18:roads.append(line.buffer(float(w)/2+3.15))
    land=boundary.difference(unary_union(roads))
    shapes=[];rows=[]
    for x,z,n,rot in plan:
        parts=[]
        for dx,dz,w,d,offset in wings(n):
            yaw=rot+offset
            # Unity rotates +Z toward +X. The extra margin includes facade relief.
            p=box(dx-w/2-1,dz-d/2-1,dx+w/2+1,dz+d/2+1)
            poly=translate(rotate(p,-yaw,origin=(0,0)),x,z)
            parts.append(poly)
            a,b=poly.centroid.coords[0]
            rows.append(f'{x},{z}|{n}|{a:.3f},{b:.3f}|{w}|{d}|{yaw}')
        footprint=unary_union(parts)
        assert land.contains(footprint),(x,z,'outside',footprint.difference(land).area)
        assert all(footprint.distance(t)>6 for t in shapes),(x,z,'spacing')
        shapes.append(footprint)
    assert len(shapes)==10 and len(rows)==25
    print('OSM',way,'area',round(land.area),'m², clear of roads, min gap',round(min(p.distance(t) for i,p in enumerate(shapes) for t in shapes[:i]),2))
    (assets/'Hexu.txt').write_text('\n'.join(rows)+'\n')
if __name__=='__main__':verify()
