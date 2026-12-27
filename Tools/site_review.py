"""Validate the rendered roof topology and make a local, offline source-coverage viewer."""
from pathlib import Path
import json
from shapely.geometry import Polygon,box
from shapely.affinity import rotate,translate
from shapely import union_all
base=Path(__file__).resolve().parents[1]
db=base/'Project/Assets/Resources'
def table(name):
    return [row.split('|') for row in (db/(name+'.txt')).read_text().splitlines() if row.strip()]
def pt(x):
    return list(map(float,x.split(',')))
def coords(seq):
    return [[round(x,2),round(z,2)] for x,z in seq]
def rect(x,z,w,l,yaw):
    return translate(rotate(box(-w/2,-l/2,w/2,l/2),-yaw),x,z)
blocks=table('Districts')
mapped=[];parcels=[];estimates=[]
for i,ccw,indices in table('Footprints'):
    kind,name,levels,raw=blocks[int(i)]
    ring=list(map(pt,raw.split(';')))
    outline=Polygon(ring)
    assert kind=='B' and outline.exterior.is_ccw==bool(int(ccw))
    indices=list(map(int,indices.split(',')))
    patches=[Polygon([ring[idx] for idx in indices[k:k+3]]) for k in range(0,len(indices),3)]
    assert all(t.area>0 and not t.exterior.is_ccw for t in patches),i
    assert outline.symmetric_difference(union_all(patches)).area<.001,i
    assert abs(sum(t.area for t in patches)-outline.area)<.001,i
    mapped.append([name,levels,ring])
for kind,name,_,raw in blocks:
    if kind=='E' and name.startswith('三利麓山城'):
        ring=list(map(pt,raw.split(';')))
        parcels.append([name,'',ring])
        if name.endswith('本草荟'):lot=Polygon(ring)
towers=[]
for side in (1,-1):
    for j in range(3 if side==1 else 4):
        x,z=(-47+j*51,41+j*9) if side==1 else (-60+j*49,-54-j*5)
        poly=rect(x,z,30 if j<2 else 27,17,side*6)
        assert lot.contains(poly) and not any(poly.intersects(old) for old in towers)
        towers.append(poly)
        label=(['F1','F2','G1'] if side>0 else ['F3','F4','F5','G2'])[j]
        estimates.append([label,31 if j==1 else 32,coords(poly.exterior.coords)])
for text,p in [('B1',rect(10,0,64,40,0)),('坡道',rect(-42,0,40,10,0)),('门廊',rect(-76,0,6.26,14.6,0)),('万安站 B2',rect(112,220,6.18,15.8,-10.5))]:
    estimates.append([text,'',coords(p.exterior.coords)])
campus=table('Campus')
boundary=list(map(pt,campus[0][1].split(';')))
parcels.append(['天府六小','',boundary])
for n,loc,w,d,f in campus[1:]:
    footprint=rect(*pt(loc),float(w),float(d),0)
    assert Polygon(boundary).contains(footprint)
    estimates.append([n,int(f),coords(footprint.exterior.coords)])
roads=[]
for a,b,w,one,n,*_ in table('Roads'):
    start,end=pt(a),pt(b)
    if n or min(max(abs(x),abs(z)) for x,z in [start,end])<700:
        if n=='定安路' and one=='1' and abs((start[0]+end[0])/2-300)<810:
            dx,dz=end[0]-start[0],end[1]-start[1]
            factor=.66/(dx*dx+dz*dz)**.5
            for p in (start,end):
                p[0]=round(p[0]+dz*factor,2)
                p[1]=round(p[1]-dx*factor,2)
            w=9.75
        roads.append([*start,*end,round(float(w),2),n])
# Display the same triangles and centrelines that the game loads.
lake=[[pt(v) for v in raw] for kind,*raw in table('Lakeside') if kind=='L']
paths=[[kind,num,[pt(v) for v in raw.split(';')]] for kind,num,raw in table('BookWalk')]
assert len(lake)==877 and sum(k=='D' for k,*_ in paths)==1
assert any(n=='中信书店' for n,*_ in mapped)
data=dict(mapped=mapped,roads=roads,parcels=parcels,estimates=estimates,lake=lake,paths=paths)
template=Path(__file__).with_name('site_review.html').read_text()
encoded=json.dumps(data,ensure_ascii=False,separators=(',',':')).replace('<',r'\u003c')
(base/'Reports/streets.html').write_text(template.replace('/*DATA*/',encoded))
print('Validated',len(mapped),'roofs;',sum(bool(n) for n,l,r in mapped),'named;',sum(bool(l) for n,l,r in mapped),'level tags;',len(towers),'inferred tower footprints inside the lot.')
