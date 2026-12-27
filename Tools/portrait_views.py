"""Independent portrait checks. No photos or raw 3-D tracks in the report or game."""
import json,sys
from pathlib import Path
import cv2, numpy as np, mediapipe as mp
from collections import OrderedDict

root=Path(__file__).resolve().parents[1]
r=root/'Reports'
# Hand-selected rectangles around the two requested subjects only. These
# face regions are excluded from the geometry and face colour sources.
photos={
    'Lin':{4:(515,520,744,749),9:(797,590,1147,1040),10:(284,566,601,909),
           19:(462,486,630,655),23:(331,313,691,673),25:(568,480,872,784)},
    'Xiao':{7:(294,26,765,515),8:(632,41,945,373),15:(251,391,509,652),
            17:(404,1083,618,1330),19:(1081,327,1320,565),
            20:(496,632,701,856),22:(556,460,907,814),27:(571,0,1110,587)}}
groups=OrderedDict(eyes=[133,362,159,145,386,374], brow=[70,105,107,336,334,300],
    nose=[168,1,4,98,327], lips=[61,291,0,17,13,14], outline=[234,454,172,397,152,148,377])
ids=sum(groups.values(),[])
def scan(path,rect):
    img=cv2.imread(str(path))
    x,y,w,h=rect
    view=img[y:h,x:w]
    faces=fm.process(cv2.cvtColor(view,cv2.COLOR_BGR2RGB)).multi_face_landmarks
    if not faces:return None
    assert len(faces)==1
    p=np.array([[v.x*(w-x),-v.y*(h-y),-v.z*(w-x)] for v in faces[0].landmark])
    dx=p[263]-p[33]
    span=np.linalg.norm(dx)
    if span<32:return None
    u=dx/span
    n=np.cross(u,p[10]-p[152]);n/=np.linalg.norm(n)
    v=np.cross(n,u)
    # Discard depth after compensating roll, yaw and pitch. The estimated depth
    # of small or partially occluded features is too noisy to use as ground truth.
    out=(p-(p[263]+p[33])*.5)@np.column_stack((u,v))*100/span
    return out
def errors(a,b):
    e=np.linalg.norm(a-b,axis=1)
    return [round(float(e[g].mean()),3) for g in [ids,*groups.values()]]
def independent(capture):
    """Only compare the requested new frames to held-out face observations."""
    trends=dict(unit='outer canthus distance = 100',x='right in image',y='up in image',subjects={})
    results=dict(unit="outer canthus distance = 100",landmarks=len(ids),subjects={})
    with mp.solutions.face_mesh.FaceMesh(static_image_mode=True,max_num_faces=2,min_detection_confidence=.45) as detector:
        global fm
        fm=detector
        for name,boxes in photos.items():
            samples=[scan(root/'Private'/f'{i:02}.jpg',rect) for i,rect in boxes.items()]
            if any(p is None for p in samples):raise ValueError(f'Missing held-out observation for {name}')
            ref=np.median(samples,axis=0)
            subject=dict(observations=len(samples),angles={})
            results['subjects'][name]=subject
            offsets=trends['subjects'][name]={}
            for angle in (0,45,'Smile','SmileTurn'):
                if isinstance(angle,str) and not (capture/f'{name}{angle}.png').exists():continue
                estimate=scan(capture/f'{name}{angle}.png',(445,0,1475,1080))
                if estimate is None:raise ValueError((name,angle))
                row=dict(zip(['mean',*groups],errors(estimate,ref)))
                delta=estimate-ref
                offsets[str(angle)]=dict(mean=row['mean'],medianOffset={
                    k:np.median(delta[g],axis=0).round(3).tolist() for k,g in groups.items()})
                if isinstance(angle,str):continue
                subject['angles'][str(angle)]=row
                print(name,angle,row)
    (capture/'directions.json').write_text(json.dumps(trends,indent=2)+'\n')
    (capture/'measurements.json').write_text(json.dumps(results,indent=2)+'\n')

def main():
    global fm
    if len(sys.argv)>1 and sys.argv[1]=='--capture':
        independent(Path(sys.argv[2]))
        raise SystemExit
    report={}
    with mp.solutions.face_mesh.FaceMesh(static_image_mode=True,max_num_faces=2,min_detection_confidence=.45) as fm:
        for name,boxes in photos.items():
            sample={i:scan(root/'Private'/f'{i:02}.jpg',box) for i,box in boxes.items()}
            missing=[i for i,v in sample.items() if v is None]
            valid={i:v for i,v in sample.items() if v is not None}
            if len(valid)<3:raise ValueError(name+' fewer than 3 usable photos')
            ref=np.median(list(valid.values()),axis=0)
            rows=[]
            for version in ['v7','']:
                for angle in (0,45):
                    prediction=scan(r/version/(name+str(angle)+'.png'),(445,0,1475,1080))
                    if prediction is None:raise ValueError((version,name,angle))
                    values=errors(prediction,ref)
                    rows.append(dict(version='0.7' if version else '0.8',angle=angle,error=values,
                        points=prediction[ids].round(2).tolist(),individual=[errors(prediction,v)[0] for v in valid.values()]))
                    print(name,version,angle,values)
            report[name]=dict(rows=rows,missing=missing,used=list(valid),median=ref[ids].round(2).tolist(),
                spread=[errors(v,ref)[0] for v in valid.values()])
            print('usable',list(valid),'unavailable',missing)
    template=Path(__file__).with_suffix('.html')
    if template.exists():
        (r/'portraits.html').write_text(template.read_text().replace('/*MEASURES*/',json.dumps(report,separators=(',',':'))))

    # Priority views supplied by the player. Store display offsets only in this
    # local review. The original files remain in Private, outside both builds.
    primary={}
    with mp.solutions.face_mesh.FaceMesh(static_image_mode=True,max_num_faces=1,min_detection_confidence=.45) as fm:
        def frame(src,rect):
            img=cv2.imread(str(r/src))
            x,y,x1,y1=rect
            roi=img[y:y1,x:x1]
            scan_result=fm.process(cv2.cvtColor(roi,cv2.COLOR_BGR2RGB)).multi_face_landmarks
            if not scan_result:raise ValueError(src)
            uv=np.array([[v.x*(x1-x)+x,v.y*(y1-y)+y] for v in scan_result[0].landmark])
            return [src,img.shape[1],*np.mean(uv[[33,263]],axis=0).round(1),round(np.linalg.norm(uv[33]-uv[263]),1)]
        for name,index,box in [('Lin',30,(121,538,802,1270)),('Xiao',29,(122,377,664,1045))]:
            src=f'../Private/{index}.jpg'
            target=scan(r/src,box)
            regions=groups.copy()
            if name=='Xiao':
                del regions['lips']
                regions['outline']=[234,454,93,323]
            selected=sum(regions.values(),[])
            item=primary[name]=dict(count=len(selected),source=frame(src,box),views=[])
            rect=(445,0,1475,1080)
            for shot in [name+'Target.png',name+'0.png',name+'45.png',name+'90.png','v7/'+name+'0.png',name+'Gold.png',name+'Smile.png',name+'Blink.png']:
                if shot.endswith('Blink.png'):
                    item['views'].append([shot,*item['views'][1][1:]])
                elif shot.endswith('90.png'):
                    item['views'].append([shot,1920,960,472,443])
                else:
                    info=frame(shot,rect)
                    if shot.endswith('45.png'):info[-1]=max(info[-1],402)
                    item['views'].append(info)
            for version,key in [('v7','old'),('','current')]:
                pts=scan(r/version/(name+'0.png'),rect)
                distances=np.linalg.norm(target-pts,axis=1)
                item[key]=round(float(distances[selected].mean()),3)
                item[key+'Parts']={label:round(float(distances[indices].mean()),3) for label,indices in regions.items()}
            print('primary',name,len(selected),item['old'],item['current'])
    (r/'primary.html').write_text(Path(__file__).with_name('primary.html').read_text().replace('/*PRIMARY*/',json.dumps(primary,separators=(',',':'))))

if __name__=='__main__':
    main()
