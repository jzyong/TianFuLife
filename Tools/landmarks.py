"""Estimate seat character geometry locally. No source photographs are exported."""
import cv2,mediapipe as mp, numpy as np, json
from pathlib import Path
mesh=mp.solutions.face_mesh
topology=list(mesh.FACEMESH_TESSELATION)
edges={}
for i,j in topology:edges.setdefault(i,set()).add(j)
faces=set()
for i,j in topology:
 for k in edges[i]&edges[j]:
  faces.add(tuple(sorted([i,j,k])))
with mesh.FaceMesh(static_image_mode=True,max_num_faces=6,min_detection_confidence=.35) as fm:
 for role,ids in [('Lin',[1,2,3,5,6,11,12,16,17]),('Xiao',[13,14,18,21,26,28,29])]:
  scans=[]
  for i in ids:
   image=cv2.imread(f'Private/{i:02}.jpg')
   h,w=image.shape[:2]
   f=fm.process(cv2.cvtColor(image,cv2.COLOR_BGR2RGB)).multi_face_landmarks
   if not f:continue
   pts=max([np.array([(p.x*w,-p.y*h,-p.z*w) for p in face.landmark]) for face in f],key=lambda v:np.ptp(v[:,1]))
   ex=pts[263]-pts[33];ex/=np.linalg.norm(ex)
   ey=pts[10]-pts[152];ez=np.cross(ex,ey);ez/=np.linalg.norm(ez)
   ey=np.cross(ez,ex)
   if i in [3,5,11,21,26,28]:
    Path(f"Private/{role}-uv{i}.json").write_text(json.dumps((pts[:,:2]/[w,h]+[0,1]).tolist()))
   if (role=="Lin" and i==11) or (role=="Xiao" and i==21):
    Path("Private/"+role+"-uv.json").write_text(json.dumps((pts[:,:2]/[w,h]+[0,1]).tolist()))
   aligned=(pts-pts[168])@np.column_stack((ex,ey,ez))
   aligned/=aligned[10,1]-aligned[152,1]
   scans.append(aligned)
   print(role,i,pts[1],aligned[1])
  if not scans:raise ValueError(role)
  v=np.median(scans,axis=0)
  # Use the real triangular surface edges, including the lips and eye contours.
  t=[(i,j,k) if np.cross(v[j]-v[i],v[k]-v[i])[2]>0 else (j,i,k) for i,j,k in sorted(faces)]
  Path('Private/'+role+'.json').write_text(json.dumps(dict(points=v.tolist(),faces=t,count=len(scans))))
  print('used',len(scans),len(t),v[[10,152,234,454,1,33,263,13,14]])
