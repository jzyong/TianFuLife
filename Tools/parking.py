"""Nearby public parking features, derived from OpenStreetMap. All bays are simulated."""
import osmium as o, math
from pathlib import Path
source='.cache/sichuan.osm.pbf'
targets=[(71,320),(196,2580),(-3317,10007),(-3134,8513),(-2002,-6548),(-2202,-7464),(-2141,-9646),(-2472,-11165)]
features=[]
for obj in o.FileProcessor(source).with_locations('sparse_mem_array').with_filter(o.filter.TagFilter(('amenity','parking'),('amenity','parking_entrance'))):
 if obj.is_relation() or obj.tags.get('access') in ('private','no'):continue
 if obj.is_node():p=obj.location
 elif obj.nodes:p=obj.nodes[0].location
 else:continue
 if not p.valid():continue
 x,z=(p.lon-104.0961)*96000,(p.lat-30.4946298)*110865
 if -5600<x<2350 and -11550<z<13000:features.append((x,z,obj.id))
with open('Project/Assets/Resources/Parking.txt','w') as f:
 for x,z,i in features:print('%.2f,%.2f|%s'%(x,z,i),file=f)
print('Sites',len(features))
for p in targets:
 print(p,round(min(math.dist(p,q[:2]) for q in features)))
