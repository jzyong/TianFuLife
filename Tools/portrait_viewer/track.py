"""Fit 3D rotations and facial weights to a short interval of the original clip.
Only rig channels are written. The clip and detected landmarks stay local.
"""
import numpy as np,cv2,mediapipe as mp,sys,json
from pathlib import Path
from scipy.ndimage import gaussian_filter1d
from scipy.spatial.transform import Rotation
from scipy.optimize import least_squares
root=Path(__file__).resolve().parents[2]
table=json.loads((root/'.cache/portraits28/take-mesh.json').read_text())
xyz=np.array(table['Basis'])*1000
deltas=np.stack([np.array(table[k])*1000-xyz for k in ['Smile','Blink','PartLips']])
anchor=xyz[[33,263]].mean(0)
xyz-=anchor
fixed=[33,133,362,263,1,2,4,168,6,205,425,127,356,93,323,234,454,10,67,297,105,334,50,280,117,346]
ref=np.array([[-1.,0,0],[0,0,-1],[0,-1,0]])
times=[];curves=[];observations=[]
src=cv2.VideoCapture(sys.argv[1])
start=329.4;stop=331.6
with mp.solutions.face_mesh.FaceMesh(static_image_mode=True,max_num_faces=1,refine_landmarks=True,min_detection_confidence=.35) as fm:
    while src.grab():
        t=src.get(cv2.CAP_PROP_POS_MSEC)/1000
        if t<start-.09:continue
        if t>stop+.09:break
        # A hand passes in front of the mouth and eyes during the turn.
        # Interpolate the pose from the two visible sides of this interval.
        if 330.045<=t<=330.25:continue
        ok,im=src.retrieve()
        if not ok:break
        h,w=im.shape[:2]
        faces=fm.process(cv2.cvtColor(im,cv2.COLOR_BGR2RGB)).multi_face_landmarks
        if not faces:continue
        p=np.array([[v.x*w,v.y*h] for v in faces[0].landmark])
        K=np.array([[535.,0,w/2],[0,535.,h/2],[0,0,1]])
        ok,r,loc=cv2.solvePnP(xyz[fixed],p[fixed],K,None)
        if not ok or loc[2,0]<180:continue
        R=cv2.Rodrigues(r)[0]
        ang=Rotation.from_matrix(ref.T@R).as_rotvec()
        if np.linalg.norm(ang)>1.19:continue
        def project(q):
            z=(q@R.T+loc.ravel())@K.T
            return z[:,:2]/z[:,2:]
        def features(x):
            return np.array([x[291,0]-x[61,0],x[14,1]-x[13,1],
                             x[145,1]-x[159,1],x[374,1]-x[386,1],
                             x[13,1]+x[14,1]-x[61,1]-x[291,1]])
        zero=features(project(xyz))
        A=np.array([features(project(xyz+d))-zero for d in deltas]).T
        weights=np.array([.83,2.23,1.24,1.24,.67])
        goal=features(p)-zero
        # Solve the measured gape and the corner spread separately. The
        # smile already opens the lips so only allow the remaining jaw
        # rotation, plus a small excursion for laughing with the jaw down.
        def controls(x):
            s,b,a=x
            return np.array([s,b,a*(1-.66*s)])
        def loss(x):
            y=controls(x)
            return np.r_[(A@y-goal)*weights,.42*y[2],.31*y[0]]
        solved=least_squares(loss,[.5,.35,.11],bounds=(0,1),loss='soft_l1',f_scale=1.35)
        assert solved.success
        values=controls(solved.x)
        observations.append((t,R,loc.ravel(),features(p)))
        # Normalise the projected pupil offsets by the visible lid width.
        gaze=[];height=[]
        for l,u,a,b,i in ((33,133,159,145,468),(362,263,386,374,473)):
            vec=p[u]-p[l];v=p[i]-(p[l]+p[u])*.5
            gaze.append(v@vec/(vec@vec))
            height.append((p[i,1]-(p[a,1]+p[b,1])/2)/np.linalg.norm(vec))
        times.append(t)
        curves.append([*ang,*values,np.mean(gaze),np.mean(height)])
src.release()
assert len(times)>55 and max(np.diff(times))<.29
assert all(b-a<.081 or (330.<a<330.045 and 330.25<b<330.31) for a,b in zip(times,times[1:]))
points=np.arange(round((stop-start)*30)+1)/30+start
data=gaussian_filter1d(np.array([np.interp(points,times,c) for c in np.array(curves).T]).T,1.35,axis=0)
# Remove small camera tilt. Preserve changes in head pitch and turn.
data[:,0]-=np.median(data[:,0])+.168
data[:,1]*=.84
data[:,2]*=.92
smile,blink,part,gaze,down=data[:,3:].T
down=np.clip((down+.059)*8.7,0,1)
gaze=np.clip(-gaze*5.8,-1,1)
# Smoothing is a convex combination so the lip budget survives it.
assert (smile*.66+part<=1.00001).all()
rows=np.column_stack([Rotation.from_rotvec(data[:,:3]).as_quat(),smile,blink,gaze*(1-blink),down*(1-blink),part])
assert np.isfinite(rows).all()
print('observations',len(times),'samples',len(rows),'min/max',np.round([data.min(0),data.max(0)],3))
for t,v in zip(points[::6],np.column_stack((np.rad2deg(data[:,:3]),rows[:,4:]))[::6]):print(round(t,2),v.round(2))
out=dict(fps=30,start=start,pivot=table['pivot'],keys=rows.round(6).tolist())
Path(__file__).with_name('take.json').write_text(json.dumps(out,separators=(',',':'))+'\n')

# Measure control points projected in each observed camera. The player
# intentionally recentres the overall head rotation, so this isolates the
# expression independently of that camera change. No source frames saved.
errors=[]
for t,rot,trans,target in observations:
    if abs(t-points[np.argmin(abs(points-t))])>.017:continue
    w=np.array([np.interp(t,points,row) for row in rows[:,[4,5,8]].T])
    q=xyz+np.einsum('i,ijk->jk',w,deltas)
    z=(q@rot.T+trans)@K.T
    errors.append(features(z[:,:2]/z[:,2:])-target)
assert len(errors)>55
metric=dict(observations=len(errors),samples=len(rows),unit='video pixels',excluded=[330.045,330.25],
    channels=['mouthWidth','lipOpening','leftAperture','rightAperture','cornerLiftSum'],
    meanAbsolute=np.abs(errors).mean(axis=0).round(3).tolist())
assert np.isfinite(metric['meanAbsolute']).all()
(root/'Reports/Portrait26/qa/performance.json').write_text(json.dumps(metric,indent=2)+'\n')
print(metric)
