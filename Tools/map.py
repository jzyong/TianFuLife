"""Local metre projection, derived from OpenStreetMap via Geofabrik. ODbL 1.0."""
import json,math
from collections import defaultdict
from pathlib import Path
from shapely.geometry import LineString,Point
from shapely.ops import substring
source=json.load(open('.cache/region.json'))
st=json.load(open('.cache/stations.json'))
out=Path('Project/Assets/Resources')
def xy(p):return (round((p[0]-104.0961)*96000,2),round((p[1]-30.4946298)*110865,2))
def pair(p):return '%.2f,%.2f'%tuple(p)
def points(p):return ';'.join(map(pair,p))
ways={i:[xy(p) for p in ll] for i,t,ll in source}
roads=[];bounds=ways[1010394964]
print('Estate',bounds)
for i,t,ll in source:
 typ=t.get('highway','')
 if typ.replace('_link','') not in 'motorway trunk primary secondary tertiary residential unclassified living_street'.split():continue
 if t.get('access')=='private' or t.get('area')=='yes':continue
 one=t.get('oneway') in ('yes','1','-1') or typ=='motorway'
 w=8 if typ in ('residential','unclassified','living_street') else 11 if typ=='tertiary' else 16 if typ=='secondary' else 21
 if one:w=max(5.6,w*.55)
 if 'link' in typ:w=6
 arr=ways[i];arr=arr[::-1] if t.get('oneway')=='-1' else arr
 for u,v in zip(arr,arr[1:]):
  if math.dist(u,v)<.1 or not (-5600<u[0]<2350 and -11550<u[1]<13000):continue
  roads.append((u,v,w,one,t.get('name',''),i))
with (out/'Roads.txt').open('w') as f:
 for a,z,w,one,n,i in roads:print(pair(a),pair(z),w,int(one),n,i,sep='|',file=f)
print('Road segments',len(roads),'km',sum(math.dist(r[0],r[1]) for r in roads)/1000)
with (out/'Districts.txt').open('w') as f:
 for i,t,ll in source:
  x,y=ways[i][0]
  if not (-5600<x<2350 and -11550<y<13000):continue
  if i in (1010394964,1010394965,1010394966,1010394967,1010398402) or ('building' in t and len(ll)>3 and ll[0]==ll[-1]) or (t.get('natural')=='water' and ll[0]==ll[-1] and len(ll)>8):
   print('B' if 'building' in t else 'W' if t.get('natural') else 'E',t.get('name',''),t.get('building:levels',''),points(ways[i]),sep='|',file=f)
rail=[
 ('1号线',[-825477803,692977013],'火车南站 高新 金融城 孵化园 锦城广场 世纪城 天府三街 天府五街 华府大道 四河 华阳 海昌路 广福 红石公园 麓湖 武汉路 天府公园 西博城 广州路 兴隆湖 科学城'),
 ('6号线',[-886420702],'金融城东 中和 张家寺 陆肖 观东 新通大道 新川路 龙灯山 蒲草塘 万安 麓山大道 沈阳路 青岛路 昌公堰 杭州路 天府商务区 西博城'),
 ('成贵客专',[-170512502,42454397,666838804,42454465,829767381,42454461,666838801,503095743,503095742,42454462,42454457,42454448,-666902186,-666902192,-674886342,674886343,674886341,674886345,841114378],'成都东站 成都南 双流机场')]
with (out/'Rails.txt').open('w') as f:
 for n,ids,ns in rail:
  path=LineString([p for i in ids for p in ways[abs(i)][::1 if i>0 else -1]])
  stops=[]
  for k in ns.split():
   if k not in st:print('MISSING',k);continue
   node=min((Point(xy(p)) for p in st[k]),key=path.distance)
   if path.distance(node)>100:print('OFFSET',k,path.distance(node))
   stops.append((k,path.project(node)))
  assert all(i[1]<j[1] for i,j in zip(stops,stops[1:])),stops
  p=substring(path,stops[0][1],stops[-1][1]);print(n,round(p.length),len(stops))
  print(n,points(p.coords),';'.join('%s,%.1f'%(k,t-stops[0][1]) for k,t in stops),sep='|',file=f)
