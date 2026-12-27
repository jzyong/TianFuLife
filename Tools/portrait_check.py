"""Local frontal landmark regression for rendered portraits. No matching or identity prediction."""
from pathlib import Path
import json,cv2,numpy as np,mediapipe as mp
def align(xy):
    center=(xy[33]+xy[263])/2
    x=xy[263]-xy[33]
    return (xy-center)@np.array([[x[0],-x[1]],[x[1],x[0]]])/np.dot(x,x)
groups={'lids':[133,362,159,145,386,374],'brow':[70,105,107,336,334,300],'nose':[168,1,4,98,327],'lips':[61,291,0,17,13,14],'outline':[234,454,172,397,152,148,377]}
with mp.solutions.face_mesh.FaceMesh(static_image_mode=True,max_num_faces=3,min_detection_confidence=.35) as fm:
    for who,source in [('Lin',11),('Xiao',21)]:
        uv=np.array(json.loads(Path(f'Private/{who}-uv{source}.json').read_text()))
        h,w=cv2.imread(f'Private/{source:02}.jpg').shape[:2]
        target=align(uv*[w,-h])
        for version in ['v7','']:
            shot=cv2.imread(str(Path('Reports')/version/(who+'0.png')))
            h,w=shot.shape[:2]
            result=fm.process(cv2.cvtColor(shot,cv2.COLOR_BGR2RGB))
            if not result.multi_face_landmarks:
                print(who,version,'unavailable');continue
            pts=max([np.array([(p.x*w,p.y*h) for p in f.landmark]) for f in result.multi_face_landmarks],key=lambda v:np.ptp(v[:,1]))
            error=np.linalg.norm(align(pts)-target,axis=1)*100
            print(who,version or 'current','mean',round(error[sum(groups.values(),[])].mean(),2),*(f'{k} {error[g].mean():.2f}' for k,g in groups.items()))
