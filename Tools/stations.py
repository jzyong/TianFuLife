import osmium as o,json
st={}
for n in o.FileProcessor('.cache/sichuan.osm.pbf',o.osm.NODE).with_filter(o.filter.KeyFilter('railway','station','public_transport')):
 if not 103.93<n.location.lon<104.2 or not 30.36<n.location.lat<30.65:continue
 name=n.tags.get('name')
 if name and n.tags.get('railway') in ('station','halt','stop'):st.setdefault(name,[]).append([n.location.lon,n.location.lat])
json.dump(st,open('.cache/stations.json','w'),ensure_ascii=False)
