"""Triangulate mapped building shells. Store indices into Districts, not new coordinates."""
from pathlib import Path
import shapely as geo
from shapely.geometry import Polygon,LineString
db=Path('Project/Assets/Resources')
def point(x):return tuple(map(float,x.split(',')))
roads=[]
for line in (db/'Roads.txt').read_text().splitlines():
    a,b,w,*_=line.split('|')
    roads.append(LineString((point(a),point(b))).buffer(float(w)/2+.45,quad_segs=3))
tree=geo.STRtree(roads)
out=[];named=0
for row,line in enumerate((db/'Districts.txt').read_text().splitlines()):
    kind,name,levels,raw=line.split('|')
    if kind!='B':continue
    xy=list(map(point,raw.split(';')))
    poly=Polygon(xy)
    if not poly.is_valid or poly.area<28 or xy[0]!=xy[-1]:continue
    x,z=poly.centroid.coords[0]
    if not name and x*x+z*z>2300**2:continue
    if max(poly.bounds[2]-poly.bounds[0],poly.bounds[3]-poly.bounds[1])>245:continue
    if len(tree.query(poly,predicate='intersects')):continue
    if poly.intersects(geo.box(-3253,8339,-2927,8501)):continue
    ids={pt:i for i,pt in enumerate(xy[:-1])}
    triangles=[]
    for t in geo.constrained_delaunay_triangles(poly).geoms:
        # Clockwise on the x,z plane yields upward normals in Unity.
        pts=list(t.exterior.coords)[:3]
        if t.exterior.is_ccw:pts.reverse()
        triangles.extend(ids[pt] for pt in pts)
    if not triangles:continue
    out.append(f'{row}|{int(poly.exterior.is_ccw)}|'+','.join(map(str,triangles)))
    named+=bool(name)
(db/'Footprints.txt').write_text('\n'.join(out)+'\n')
print(len(out),'mapped shells;',named,'named')
