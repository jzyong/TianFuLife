"""Extract Furong Island's two access bridges, island boundary and pedestrian network.
Same local metre frame, OSM source and licence as jinjiang.py.
"""
from pathlib import Path
import osmium as osm
import shapely as sh

ways = {
    477879255: "Island",
    1073550505: "North",
    1073550506: "East",
    1245193107: "Loop",
    1245193108: "Spine",
    1245193109: "Link",
    1245193110: "Link",
    1245193111: "Link",
    1245193113: "Link",
    1245193127: "Link",
    1245193318: "Link",
    1245193319: "Link",
    1245193320: "Link",
    1245193321: "Link",
    1245193322: "Link",
    1245193323: "Link",
    1245193324: "Link",
    1245193130: "BankPath",
    1245193135: "BankPath",
    1348900640: "BankPath",
    1348900641: "BankPath",
}
lines={}
for w in osm.FileProcessor(".cache/sichuan.osm.pbf").with_locations("sparse_mem_array").with_filter(osm.filter.IdFilter(list(ways))):
    if not w.is_way():continue
    points=[(round((n.location.lon-104.0961)*96000,2),round((n.location.lat-30.4946298)*110865,2)) for n in w.nodes]
    lines[w.id]=sh.LineString(points)
assert lines.keys()==ways.keys()
assert lines[477879255].is_ring
rows=[]
for ident,role in ways.items():
    line=lines[ident]
    assert line.is_valid and line.length>1
    print(ident,role,round(line.length,2),len(line.coords))
    rows.append(f"{role}|{ident}|"+';'.join("%.2f,%.2f"%p for p in line.coords))
Path('Project/Assets/Resources/Furong.txt').write_text('\n'.join(rows)+'\n')
