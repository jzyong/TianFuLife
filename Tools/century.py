"""Bake the two park crossings, bankside trail and short access spurs."""
import json
from pathlib import Path
import shapely as geo

root = Path(__file__).resolve().parents[1]
data = root / 'Project/Assets/Resources'
source = (665762668, 665762669, 665762667, 665762670, 834537635, 665762655, 665762663, 233575246)
ways = {}
for key, tags, points in json.loads((root/'.cache/region.json').read_text()):
    if key in source and tags.get('highway')=='footway':
        assert (tags.get('bridge')=='yes') == (key in source[:2])
        ways[key] = [(round((x-104.0961)*96000,2),round((y-30.4946298)*110865,2)) for x,y in points]
w = geo.union_all([geo.Polygon([tuple(map(float,x.split(','))) for x in line.split('|')[1:]]) for line in
                   (data/'Jinjiang.txt').read_text().splitlines() if line.startswith('J|')])
a,b,west,east,north,bank,entry,turn = (ways[k] for k in source)
assert a[0]==west[-1] and a[-1]==north[0] and b[0]==west[0] and b[-1]==east[0]
assert north[-1]==east[-1]==turn[0] and west[2] in bank
rows=[]
def write(name,key,line):
    run=geo.LineString(line)
    assert run.is_simple and run.intersects(w)==(name=='Deck')
    print(name,key,len(line),round(run.length,2),'m',round(run.distance(w),2),'m from water')
    rows.append(f'{name}|{key}|'+ ';'.join('%.2f,%.2f'%v for v in line))
write('Deck',source[0],a)
write('Deck',source[1],b)
write('Path',source[2],west)
write('Path',source[3],east)
write('Path',source[4],north)
write('Path',source[5],bank[6:37])
# No mapped link between these ends. Follow the park ground to the crossing.
write('Link',0,[entry[-1],(-1694,7244),(-1705,7242.3),turn[0]])
write('Link',0,[west[2],(-1767.8,7214.86),(-1776.06,7214.7)])
(data/'Century.txt').write_text('\n'.join(rows)+'\n')
