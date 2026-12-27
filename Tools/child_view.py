"""Generate local Blender UV coordinates only for the intended face in photo 29."""
import json
from pathlib import Path
import cv2,mediapipe as mp
root=Path(__file__).resolve().parents[1]/'Private'
photo=cv2.imread(str(root/'29.jpg'))
h,w=photo.shape[:2]
assert (w,h)==(958,1278)
x,y,r,b=122,377,664,1045
with mp.solutions.face_mesh.FaceMesh(static_image_mode=True,max_num_faces=1,min_detection_confidence=.45) as fm:
    result=fm.process(cv2.cvtColor(photo[y:b,x:r],cv2.COLOR_BGR2RGB))
    face,=result.multi_face_landmarks
    uv=[[(x+(r-x)*p.x)/w,1-(y+(b-y)*p.y)/h] for p in face.landmark]
    assert len(uv)==468
    (root/'Xiao-uv29.json').write_text(json.dumps(uv))
