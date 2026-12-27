"""Estimate cameras from the supplied clip and an extra angle of Lin. No source pixels exported."""
from pathlib import Path
import json,sys
from scipy.optimize import least_squares
from scipy.spatial.transform import Rotation
import cv2
import mediapipe as mp
import numpy as np
root=Path(__file__).resolve().parents[2]/'Private'
observations=json.loads((root/'Xiao-poses.json').read_text())

def refine_angle(track,mesh):
    """Constrain the reference camera with the posed, subdivided control points.

    The image overlay uses the midpoint and span of both canthi. Optimize
    rotation in that same frame, preserving the focal length, geometry
    and expression. A robust loss limits drift when an eye is hidden.
    """
    time=track['time']
    neutral=np.asarray(mesh['Basis'])
    pts=neutral.copy()
    lids=max(track['blink'],.24*track['down'])
    for name,weight in [('Smile',track['smile']),('PartLips',track['part']),('Blink',lids)]:
        pts+=weight*(np.asarray(mesh[name])-neutral)
    target=np.asarray(observations[str(float(time))])*[1,-1]
    matrix=np.asarray(track['matrix'])
    def center(q):return q[[33,263]].mean(axis=0)
    def span(q):return np.linalg.norm(q[33]-q[263])
    distance=np.linalg.norm(matrix[:3,3]-center(pts))
    pivot=np.array([0,.058,.483])
    anchors=[33,133,362,263,1,2,4,168,6,98,327,205,425,127,356,93,323,234,454,
             10,67,297,105,334,50,280,117,346,152,148,377,61,291,13,14]
    def view(a):
        rot=matrix[:3,:3]@Rotation.from_rotvec(a).as_matrix()
        loc=pivot+rot[:,2]*distance
        cam=(pts-loc)@rot
        projected=cam[:,:2]/(-cam[:,2:])*[1,-1]
        aligned=(projected-center(projected))*span(target)/span(projected)+center(target)
        return aligned,rot,loc
    def residual(a):
        predicted,_,_=view(a)
        return np.r_[(predicted-target)[anchors].ravel(),a*np.array([25.,21.,27.])]
    fit=least_squares(residual,np.zeros(3),loss='soft_l1',f_scale=2.8,bounds=(-.34,.34))
    if not fit.success:raise ValueError(f'Camera did not converge at {time}')
    _,rot,loc=view(fit.x)
    matrix[:3,:3]=rot
    matrix[:3,3]=loc
    track['matrix']=matrix.tolist()

with mp.solutions.face_mesh.FaceMesh(static_image_mode=True,max_num_faces=3,refine_landmarks=True,min_detection_confidence=.35) as fm:
    im=cv2.imread(str(root/'05.jpg'))
    H,W=im.shape[:2]
    faces=fm.process(cv2.cvtColor(im,cv2.COLOR_BGR2RGB)).multi_face_landmarks
    primary=max([np.array([(v.x*W,v.y*H) for v in f.landmark])[:468] for f in faces],
                key=lambda p:np.linalg.norm(p[33]-p[263]))
    # In photo 05 the foreshortened eye was detected at the inner instead
    # of the outer corner. Use the two visible canthi from the original.
    assert (W,H)==(1276,1702)
data=[]
for time in (0,111,140,321,331,336,15.05,214.55,390.25):
    name='Xiao' if time else 'Lin'
    lev,front=(.491,.058) if time else (.673,.067)
    cap=json.loads((root/(name+'-capture.json')).read_text())
    p=primary if not time else np.array(observations[str(float(time))])*[1,-1]
    x,y,z=np.array(cap['points']).T
    xyz=np.column_stack((-x,z,y))*.001
    eye=p[[33,263]].mean(axis=0)
    span=np.linalg.norm(p[263]-p[33])
    ids=[33,133,362,263,1,2,4,168,6,205,425,127,356,93,323,234,454,10,67,297,105,334,50,280,117,346]
    f=span*(12.6 if time else 15)
    K=np.array([[f,0,eye[0]],[0,f,eye[1]],[0,0,1.]])
    ok,r,t=cv2.solvePnP(xyz[ids],p[ids],K,None)
    R=cv2.Rodrigues(r)[0];loc=-R.T@t[:,0]
    if time in (0,111,15.05,214.55,390.25):
        # Refine the two oblique views using the original ear-to-brow line.
        angle=np.arctan2(-loc[0],loc[1])
        turn=cv2.Rodrigues(np.array([0.,0.,np.deg2rad({0:36,111:54,15.05:-49,214.55:51,390.25:-55}[time])-angle]))[0]
        loc=turn@loc
        R=R@turn.T
    assert ok and loc[1]>.32
    cam=np.eye(4)
    cam[:3,:3]=R.T@np.diag([1.,-1.,-1.])
    cam[:3,3]=loc+[0,front,lev-.008]
    # Reproduce mouth opening and narrowing of the eyelids from the source in eye-span units.
    mouth=np.linalg.norm(p[13]-p[14])/span*82
    smile=float(np.clip((mouth-.4)/9.5,0,1.)) if time else .26
    # The clip shows lowered eyes and slightly parted lips, with no
    # cheek lift, at 01:51 and 02:20. Do not use the laughing pose there.
    part=float(np.clip((mouth-.18)/7.1,0,1)) if time in (111,140,15.05,214.55,390.25) else 0.
    down={111:.88,140:.74,331:.46,336:.07,214.55:.54,390.25:.67}.get(time,0.)
    if time in (111,140,321,15.05,214.55,390.25):smile=0.
    lid=np.mean([np.linalg.norm(p[a]-p[b]) for a,b in ((159,145),(386,374))])*82/span
    blink=float(np.clip((9.55-lid)/9.55,0,.55)) if time else .1
    # Correct foreshortening in the three oblique frames. In the final
    # turn both irises lie mostly under the upper lid. The raw aperture
    # overestimates lip separation when the far corner is occluded.
    if time==15.05:part=.55
    if time==214.55:part=.39;down=.74
    if time==390.25:part=.43;blink=.61;down=.89
    if not time:p[[33,263]]=[[703,1040],[799,1050]]
    data.append(dict(name=name,time=time,matrix=cam.tolist(),lens=float(np.linalg.norm(loc)*36/(.321 if time else .351)),
                     smile=smile,blink=blink,part=part,down=down,eyes=p[[33,263]].tolist(),width=272 if time else W))
    print(time,loc.round(3),round(smile,2),round(blink,2))
if len(sys.argv)==3 and sys.argv[1]=='--mesh':
    mesh=json.loads(Path(sys.argv[2]).read_text())
    for track in data:
        if track['time'] in (111,140,15.05,214.55,390.25):
            refine_angle(track,mesh)
path=root/'Angles27.json'
path.write_text(json.dumps(data))
path.chmod(0o600)
