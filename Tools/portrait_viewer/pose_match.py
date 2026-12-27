"""Recover a head-relative portrait camera locally; never texture the backdrop."""
from pathlib import Path
import cv2,json,numpy as np
root=Path(__file__).resolve().parents[2]
for name,level,front in [('Lin',673,67),('Xiao',491,58)]:
    track=json.loads((root/'Private'/f'{name}-capture.json').read_text())
    h,w=cv2.imread(str(root/'Private'/('%02d.jpg'%track['photo']))).shape[:2]
    uv=np.array(track['uv'])*[w,-h]+[0,h]
    eye=uv[[33,263]].mean(axis=0)
    x,y,z=np.array(track['points']).T
    points=np.column_stack((-x,z,y))*.001
    ids=[33,133,362,263,61,291,1,2,4,168,6,152,205,425,127,356,93,323,172,397,234,454,10,67,297]
    focal=float(np.linalg.norm(uv[263]-uv[33])*(10.6 if name=='Lin' else 7.75))
    cam=np.array([[focal,0,eye[0]],[0,focal,eye[1]],[0,0,1.]])
    ok,r,t=cv2.solvePnP(points[ids],uv[ids],cam,None)
    assert ok
    R=cv2.Rodrigues(r)[0]
    loc=-R.T@t.flatten()
    assert loc[1]>.28
    # Preserve camera direction and roll. Recenter in a portrait frame.
    C=np.eye(4)
    C[:3,:3]=R.T@np.diag([1.,-1.,-1.])
    C[:3,3]=loc+[0,front*.001,level*.001-.022]
    f=np.linalg.norm(loc)*36/(.388 if name=='Lin' else .355)
    print(name,loc.round(3),round(f,1))
    (root/'Private'/f'{name}-view26.json').write_text(json.dumps(dict(matrix=C.tolist(),lens=f)))
