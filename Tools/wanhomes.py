"""Offline reconstruction of five Wan'an land-use parcels.
Select from the game's inferred Urban anchors. Recheck footprint and road
clearance against the source parcels before publishing. See BAYS.md.
"""
import osmium
import shapely as sh
from shapely.affinity import rotate
from pathlib import Path

data=Path('Project/Assets/Resources')
# Round metres for matching only. The output keeps original sub-metre positions.
spec={
    1010394965: ('West',[(x,32) for x in (-391,-304,-216,-145,-200)]),
    1010394967: ('South',None),
    1010394966: ('Spring',[(-242,26),(-206,32),(-155,31),(-125,18)]),
    1010398402: ('Spring',[(-655,18),(-594,27),(-578,31),(-563,32),(-548,26),(-524,19),(-487,21)]),
    1568002879: ('North',[(x,z,h) for z,items in [
        (219,[(-159,10),(-105,10),(-51,10),(3,10)]),
        (266,[(-159,16),(-51,16)]),(313,[(-213,16),(-105,17),(3,16)]),
        (360,[(-159,17),(-51,17)]),(407,[(-213,17),(-105,17)])] for x,h in items])
}
sites={}
for way in osmium.FileProcessor('.cache/sichuan.osm.pbf').with_locations('sparse_mem_array').with_filter(osmium.filter.IdFilter(list(spec))):
    if way.is_way():
        sites[way.id]=sh.Polygon([((n.lon-104.0961)*96000,(n.lat-30.4946298)*110865) for n in way.nodes])
def xy(pair):return tuple(map(float,pair.split(',')))
roads=[]
for line in (data/'Roads.txt').read_text().splitlines():
    a,b,width,*_=line.split('|')
    roads.append(sh.LineString([xy(a),xy(b)]).buffer(float(width)/2+3))
index=sh.STRtree(roads)
used=[]
rows=[]
for line in (data/'Urban.txt').read_text().splitlines():
    r=line.split('|')
    if r[0]!='I' or int(r[-1]) not in spec:continue
    kind,plan=spec[int(r[-1])]
    x,z=xy(r[1])
    h=11 if plan is None else next((item[-1] for item in plan if round(x)==item[0] and (len(item)==2 or abs(z-item[1])<1)),0)
    if h==0:continue
    width={'West':41 if round(x)!=-200 else 26,'South':39,'Spring':35,'North':36 if x>0 else 40}[kind]
    yaw=float(r[6])
    outline=rotate(sh.box(x-width/2,z-8,x+width/2,z+8),-yaw)
    assert sites[int(r[-1])].contains(outline) and not len(index.query(outline,predicate='intersects')),line
    assert all(other.distance(outline)>4 for other in used)
    used.append(outline)
    rows.append(f'WanHome|{r[1]}|{kind}|{width}|16|{h}|{r[6]}|{r[-1]}')
assert len(rows)==38
(data/'WanHomes.txt').write_text('\n'.join(rows)+'\n')
print('38 footprints inside parcels, clear of roads and separated')

# Connect each forecourt to the rest of its parcel. The graph is an
# inference, not surveyed pedestrian data. Reserve space for planter boxes.
from heapq import heappop, heappush
from math import dist
from shapely.ops import nearest_points
walks=[]
for way,site in sites.items():
    obstacles=[]
    anchors=[]
    nodes=[]
    for row in rows:
        _,pair,_,width,_,_,yaw,key=row.split('|')
        if int(key)!=way:continue
        x,z=xy(pair)
        w=float(width)/2
        def world(geom):return rotate(geom,-float(yaw),origin=(x,z))
        obstacles.append(world(sh.box(x-w,z-11.25,x+w,z+11.25)))
        for side in [-1,1]:
            for u in [0,-w-3.2,w+3.2]:
                p=world(sh.Point(x+u,z+side*15))
                if not u:anchors.append(p)
                nodes.append(p)
    free=site.buffer(-.1).difference(sh.union_all(obstacles).buffer(1.65))
    nodes=[p for p in nodes if free.contains(p)]
    # A path to the closest street on the parcel perimeter.
    street=sh.union_all([roads[i] for i in index.query(site.buffer(45))])
    entry=min((p for p in nodes if p in anchors),key=street.distance)
    exitline=sh.LineString(nearest_points(entry,street)).intersection(site)
    if not free.buffer(.2).covers(exitline):exitline=sh.LineString(nearest_points(entry,site.boundary))
    paths=[exitline]
    links=[[] for _ in nodes]
    sh.prepare(free)
    for i,p in enumerate(nodes):
        for j,q in enumerate(nodes[:i]):
            edge=sh.LineString([p,q])
            if not free.covers(edge):continue
            # Prefer connections parallel to the plot axes.
            a,b=rotate(edge,float(yaw)).coords
            cost=dist(a,b)+.65*min(abs(a[0]-b[0]),abs(a[1]-b[1]))
            links[i].append((cost,j));links[j].append((cost,i))
    want={nodes.index(p) for p in anchors if p in nodes}
    connected={nodes.index(entry)}
    while want-connected:
        queue=[(0,i,[i]) for i in sorted(connected)]
        visited=set()
        while queue:
            cost,i,chain=heappop(queue)
            if i in visited:continue
            visited.add(i)
            if i in want-connected:
                connected.update(chain)
                paths.append(sh.LineString([nodes[j] for j in chain]))
                break
            for length,j in links[i]:
                if j not in visited:heappush(queue,(cost+length,j,chain+[j]))
        else:raise ValueError((way,want-connected))
    pavement=sh.union_all([line.buffer(1.65,quad_segs=3) for line in paths]).intersection(site).simplify(.08)
    assert pavement.geom_type=='Polygon'
    # Seven outer forecourts already reach the parcel edge or lie within
    # 2 metres of it. Use the edge itself as their exit.
    assert all(pavement.distance(p)<2 or site.boundary.distance(p)<2 or not site.contains(p) for p in anchors)
    inner=pavement.buffer(-.18,join_style=2)
    for kind,part in [('Edge',pavement.difference(inner)),('Walk',inner)]:
        for tri in sh.constrained_delaunay_triangles(part).geoms:
            pts=sh.orient_polygons(tri,exterior_cw=True).exterior.coords[:3]
            walks.append(kind+'|'+';'.join(f'{x:.3f},{z:.3f}' for x,z in pts))
    print(way,len(want),len(anchors),round(pavement.area))
(data/'WanWalks.txt').write_text('\n'.join(walks)+'\n')
