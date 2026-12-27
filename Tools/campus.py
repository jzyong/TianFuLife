"""Indicative volumes in OSM parcel 1010394968. Coordinates use the Roads projection."""
import json
from pathlib import Path
from shapely.geometry import Polygon,box,LineString
from shapely import union_all
base=Path(__file__).resolve().parents[1]
db=base/'Project/Assets/Resources'
raw=next(ll for i,t,ll in json.loads((base/'.cache/region.json').read_text()) if i==1010394968)
points=[(round((x-104.0961)*96000,2),round((z-30.4946298)*110865,2)) for x,z in raw]
lot=Polygon(points)
# Street-level visual approximation only. The surveyed floor area is unknown per wing.
parts=[('教学楼 A',-272,40,58,16,5),('教学楼 B',-260,70,62,16,5),
       ('教学楼 C',-274,99,60,16,5),('图书馆',-312,124,77,14,4),
       ('篮球馆',-300,6,48,25,2)]
gross=sum(w*d*h for _,_,_,w,d,h in parts)
assert abs(gross-21123)<100
field=LineString([(-346,53),(-346,89)]).buffer(25.5)
assert lot.contains(field)
walls=[]
for n,x,z,w,d,h in parts:
    shell=box(x-w/2,z-d/2,x+w/2,z+d/2)
    assert lot.contains(shell.buffer(1.5)) and not field.intersects(shell),n
    walls.append(shell)
assert sum(x.area for x in walls)==union_all(walls).area
for row in (db/'Roads.txt').read_text().splitlines():
    a,b,w,*_=row.split('|')
    st=LineString([tuple(map(float,t.split(','))) for t in (a,b)])
    if st.distance(lot)<20:
        assert st.distance(union_all(walls+[field]))>float(w)/2+1
with (db/'Campus.txt').open('w') as f:
    print('1010394968|'+';'.join('%.2f,%.2f'%p for p in points),file=f)
    for n,x,z,w,d,h in parts:print(n,f'{x},{z}',w,d,h,sep='|',file=f)
print('Parcel',round(lot.area),'m², massing',gross,'m²')
