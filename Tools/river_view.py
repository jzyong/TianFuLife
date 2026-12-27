"""Fit the latest portrait only. Save local model coordinates and UVs, never the image in Resources."""
import json
from pathlib import Path
import cv2
import mediapipe as mp
import numpy as np

root=Path(__file__).resolve().parents[1]/'Private'
photo=cv2.imread(str(root/'30.jpg'))
h,w=photo.shape[:2]
assert (w,h)==(904,1966)
x,y,r,b=121,538,802,1270
with mp.solutions.face_mesh.FaceMesh(static_image_mode=True,max_num_faces=1,min_detection_confidence=.45) as fm:
    face,=fm.process(cv2.cvtColor(photo[y:b,x:r],cv2.COLOR_BGR2RGB)).multi_face_landmarks
pts=np.array([(x+(r-x)*p.x,-y-(b-y)*p.y,-(r-x)*p.z) for p in face.landmark])
assert len(pts)==468
u=pts[263]-pts[33]
u/=np.linalg.norm(u)
n=np.cross(u,pts[10]-pts[152])
n/=np.linalg.norm(n)
v=np.cross(n,u)
aligned=(pts-pts[168])@np.column_stack((u,v,n))
aligned/=aligned[10,1]-aligned[152,1]
assert np.isfinite(aligned).all() and .46<aligned[263,0]-aligned[33,0]<.73
(root/'Lin-uv30.json').write_text(json.dumps((pts[:,:2]/[w,h]+[0,1]).tolist()))
(root/'Lin-river.json').write_text(json.dumps(aligned.tolist()))
