"""Build a new pair of metric face surfaces from the original camera observations."""
from pathlib import Path
import sys,json
import mediapipe as mp
import cv2
import numpy as np
from scipy.optimize import least_squares
from scipy.spatial.transform import Rotation
root=Path(__file__).resolve().parents[1]/'Private'
def video(file):
    src=cv2.VideoCapture(str(file))
    # Sequential read avoids inaccurate keyframe seeks in variable timestamp clips.
    targets=iter([5.,15.05,31.,110.82,111.,111.2,140.,152.,214.55,321.,331.,336.,390.25])
    t=next(targets)
    frames={}
    def mesh(refine,confidence):
        return mp.solutions.face_mesh.FaceMesh(static_image_mode=True,max_num_faces=1,
            refine_landmarks=refine,min_detection_confidence=confidence)
    with mesh(False,.42) as detector, mesh(True,.48) as oblique:
        while src.grab():
            if src.get(0)<1000*t:continue
            ok,frame=src.retrieve()
            if not ok:break
            active=oblique if t in (15.05,214.55,390.25) else detector
            face=active.process(cv2.cvtColor(frame,cv2.COLOR_BGR2RGB)).multi_face_landmarks
            if face:
                h,w=frame.shape[:2]
                frames[str(t)]=[[p.x*w,-p.y*h] for p in face[0].landmark[:468]]
            t=next(targets,None)
            if t is None:break
    src.release()
    required={str(t) for t in (15.05,111.,140.,214.55,321.,331.,336.,390.25)}
    if missing:=required-frames.keys():
        raise ValueError(f'Missing facial observations at {sorted(missing)} seconds')
    (root/'Xiao-poses.json').write_text(json.dumps(frames))


def topology():
    edges=set(mp.solutions.face_mesh.FACEMESH_TESSELATION)
    out=set()
    for i,j in edges:
        if i<j:
            for k in range(i+1,468):
                if (j,k) in edges and (k,i) in edges:out.add(tuple(sorted([i,j,k])))
    return sorted(out-{(49,64,129),(279,294,358)})

def build(name,ids,span):
    kid=name=='Xiao'
    src={};aligned=[];samples={}
    with mp.solutions.face_mesh.FaceMesh(static_image_mode=True,max_num_faces=4,refine_landmarks=True,min_detection_confidence=.35) as fm:
        for i in ids:
            frame=cv2.imread(str(root/f'{i:02}.jpg'))
            h,w=frame.shape[:2]
            faces=fm.process(cv2.cvtColor(frame,cv2.COLOR_BGR2RGB)).multi_face_landmarks
            P=max([np.array([(v.x*w,-v.y*h,-v.z*w) for v in f.landmark])[:468] for f in faces],key=lambda p:np.linalg.norm(p[33]-p[263]))
            x=P[263]-P[33];x/=np.linalg.norm(x)
            z=np.cross(x,P[10]-P[152]);z/=np.linalg.norm(z)
            y=np.cross(z,x)
            Q=(P-(P[33]+P[263])/2)@np.stack([x,y,z],axis=1)
            Q*=span/(Q[263,0]-Q[33,0])
            aligned.append(Q)
            samples[i]=P[:,:2]
            src[i]=(P[:,:2]/[w,h]+[0,1]).tolist()
    if kid:
        for k,p in json.loads((root/'Xiao-poses.json').read_text()).items():
            if float(k) in [111.,140.,321.]:samples[k]=np.array(p)
    # A reflection map from the observed anatomy, preserving bilateral asymmetry.
    from scipy.optimize import linear_sum_assignment
    median=np.median(aligned,axis=0)
    F=np.array(topology())
    mirror=linear_sum_assignment(np.linalg.norm(median[:,None]-median[None]*[-1,1,1],axis=2))[1]
    sym=lambda q:q*.64+q[mirror]*[-1,1,1]*.36
    X=sym(.66*aligned[0]+.34*median)
    # Bundle adjustment of the camera rotations followed by small regularized
    # depth and silhouette steps. Reject occluded and moving regions per observation.
    stable=[10,151,9,168,6,197,195,4,1,33,133,263,362,234,454,127,356,93,323,172,397,152,205,425,117,346,50,280]
    for iteration in range(3):
        A=[];D=[];W=[]
        for i,P in samples.items():
            p=(P-P[168])*span/np.linalg.norm(P[33]-P[263])
            ref=X-X[168]
            def project(a):
                r=ref@Rotation.from_rotvec(a[:3]).as_matrix().T
                return r[:,:2]*a[3]/(1-r[:,2:]/a[6])+a[4:6]
            def score(a):
                return np.r_[(project(a)-p)[stable].flatten(),(a[6]-850)/150]
            a=least_squares(score,[0,0,0,1,0,0,850],loss='soft_l1',f_scale=2,bounds=([-1.5,-1.6,-1.6,.7,-25,-25,370],[1.5,1.6,1.6,2.5,25,25,2500])).x
            delta=(p-project(a))/a[3]
            w=np.minimum(1,4/(.01+np.linalg.norm(delta,axis=1)))
            if i!=ids[0]:w[X[:,1]<-35]*=.03 if i in [3,28,29] else .3
            if isinstance(i,str):w*=.45
            if abs(a[1])>.36:w[X[:,0]*np.sign(a[1])>10]*=.14
            if i==ids[0]:w*=2
            if iteration==2:print(name,i,'yaw %.1f  median residual %.2f mm'%(np.rad2deg(a[1]),np.median(np.linalg.norm(delta,axis=1))))
            A.append(Rotation.from_rotvec(a[:3]).as_matrix()[:2]);W.append(w);D.append(delta)
        lhs=np.einsum('si,sjk,sjl->ikl',W,A,A)+np.diag([1.,1.,.32])
        rhs=np.einsum('si,sij,sjk->ik',W,D,A)
        d=np.linalg.solve(lhs,rhs[...,None])[...,0]
        G=np.exp(-np.linalg.norm(X[:,None]-X[None],axis=2)**2/140)
        X+=sym((G@d)/G.sum(axis=1)[:,None])*.83
    X-=(X[33]+X[263])/2
    # Retain the measured eye and lip contours. Reconstruct the unseen cranial vault separately.
    print('topology',len(F),'symmetry',sum(mirror[mirror]!=np.arange(len(X))))
    for j in [10,109,67,103,54,21,162,127,234,93,132,58,172,152,33,133,159,145,6,1,98,2,61,13,14,17,4,168,205]:
        print(j,X[j].round(1))
    (root/f'{name}-capture.json').write_text(json.dumps(dict(points=X.round(5).tolist(),faces=F.tolist(),uv=src[ids[0]],photo=ids[0],mirror=mirror.tolist())))
if __name__=='__main__':
    if len(sys.argv)>1:video(sys.argv[1])
    build('Lin',[30,11,3,5,6],90)
    build('Xiao',[26,21,28,29,14],82)
    from portrait_reflectance import prepare
    prepare(root)
