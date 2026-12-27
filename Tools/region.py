import osmium as o
import json
src='.cache/sichuan.osm.pbf'
reg=o.osm.Box(103.93,30.365,104.20,30.645)
names='本草 三利 麓山城 万安 新川 广州路 西博城 兴隆湖 环球中心 成都南站 万东北一路 定安路 天府公园 成都东站 双流机场 科学城'.split()
ways=[]
for obj in o.FileProcessor(src).with_locations('sparse_mem_array').with_filter(o.filter.KeyFilter('highway','railway','building','name','natural')):
 if obj.is_relation():continue
 if obj.is_node():
  if not reg.contains(obj.location):continue
  xy=(obj.location.lon,obj.location.lat)
 else:
  if len(obj.nodes)<2 or not obj.nodes[0].location.valid() or not reg.contains(obj.nodes[0].location):continue
  xy=(obj.nodes[0].lon,obj.nodes[0].lat)
  ways.append([obj.id,dict(obj.tags),[(n.lon,n.lat) for n in obj.nodes if n.location.valid()]])
 name=obj.tags.get('name','')
 if name in names or any(t in name for t in names[:3]):print(name,xy,obj.id,flush=True)
print(len(ways))
json.dump(ways,open('.cache/region.json','w'),ensure_ascii=False)
