"""Export mapped footpaths, lakeside boardwalk and plaza beside the CITIC bookshop."""
from pathlib import Path
import osmium
import shapely as sh
from shapely.geometry.polygon import orient

paths = [692982096,1322825317,1322825318,1322825319,1322825320,
         1322825323,1322825328,1322825332,1322825333]
ways = {}
for way in osmium.FileProcessor('.cache/sichuan.osm.pbf').with_locations('sparse_mem_array').with_filter(osmium.filter.IdFilter(paths)):
    if not way.is_way(): continue
    pts = [(round((p.lon-104.0961)*96000,2),round((p.lat-30.4946298)*110865,2)) for p in way.nodes]
    kind = 'A' if way.tags.get('area')=='yes' else 'D' if way.tags.get('bridge')=='yes' else 'P'
    ways[way.id] = kind,pts
def points(seq):
    return ';'.join('%.2f,%.2f'%pt for pt in seq)
assert ways[1322825317][1][-1] in ways[1322825318][1]
assert ways[1322825323][1][0] in ways[1322825318][1]
assert ways[1322825323][1][-1] in ways[1322825328][1]
rows = []
for key in paths:
    kind,pts = ways[key]
    if kind=='A':
        plaza=sh.Polygon(pts)
        assert plaza.is_valid
        for tri in sh.constrained_delaunay_triangles(plaza).geoms:
            rows.append(f'A|{key}|'+points(orient(tri,-1).exterior.coords[:3]))
    else:
        rows.append(f'{kind}|{key}|'+points(pts))
        print(key,kind,round(sh.LineString(pts).length,2))
Path('Project/Assets/Resources/BookWalk.txt').write_text('\n'.join(rows)+'\n')
