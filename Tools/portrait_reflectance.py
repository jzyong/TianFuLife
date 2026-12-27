"""Estimate low-frequency lighting from local views and bake skin pigment in Blender.

The primary photograph supplies the mobile features. Other angles provide cheek,
temple and forehead colours only. Source images never leave the bake scene.
"""
from pathlib import Path
import json
import numpy as np

VIEWS={'Lin':(30,3,11),'Xiao':(26,14,28)}

def smooth(x):
    t=np.clip(x,0,1)
    return t*t*(3-2*t)

def prepare(root):
    import cv2,mediapipe as mp
    with mp.solutions.face_mesh.FaceMesh(static_image_mode=True,max_num_faces=4,
            refine_landmarks=True,min_detection_confidence=.35) as fm:
        for name,photos in VIEWS.items():
            kid=name=='Xiao'
            cap=json.loads((root/(name+'-capture.json')).read_text())
            xyz=np.asarray(cap['points'])
            tri=np.asarray(cap['faces'])
            x,y,z=xyz.T
            # Exclude mucosa, eyebrows, nostrils and the silhouette from
            # the light estimate. Fit only stable, largely diffuse skin.
            eyes=(abs(x)>10)&(abs(y-8)<19)
            mouth=(abs(x)<29)&(y<(-47 if kid else -53))&(y>-85)
            clean=~(eyes|mouth|((abs(x)<18)&(abs(y+35)<16)))&(z>-20)
            base=np.column_stack([np.ones(len(x)),x/58,y/73])
            views=[]
            for index in photos:
                im=cv2.imread(str(root/f'{index:02}.jpg'))
                h,w=im.shape[:2]
                raw=fm.process(cv2.cvtColor(im,cv2.COLOR_BGR2RGB)).multi_face_landmarks
                pts=max([np.array([(v.x*w,-v.y*h,-v.z*w) for v in face.landmark[:468]]) for face in raw],
                        key=lambda p:np.linalg.norm(p[33]-p[263]))
                uv=pts[:,:2]/[w,h]+[0,1]
                if index==photos[0]:assert np.max(np.abs(np.array(cap['uv'])-uv))<.001
                # Use the signed projected area to reject the hidden cheek.
                a,b,c=tri.T
                p=pts[b]-pts[a];q=pts[c]-pts[a]
                cross=np.cross(p,q)
                orientation=np.sign(np.cross(xyz[b]-xyz[a],xyz[c]-xyz[a])[:,2])
                normal=np.zeros_like(pts)
                for j in (a,b,c):np.add.at(normal,j,cross*orientation[:,None])
                normal/=np.maximum(np.linalg.norm(normal,axis=1,keepdims=True),1e-8)
                patch=np.array([(dx,dy) for dx in range(-2,3) for dy in range(-2,3)])
                ix,iy=(np.rint(pts[:,:2]*[1,-1]).astype(int)[:,None,:]+patch).transpose(2,0,1)
                sample=np.median(im[iy.clip(0,h-1),ix.clip(0,w-1),::-1],axis=1)/255
                rgb=np.maximum(.005,((sample+.055)/1.055)**2.4)
                lum=rgb@np.array([.213,.715,.072])
                visible=smooth((normal[:,2]-.12)/.52)
                eligible=clean*visible*(lum>.048)*(lum<.88)
                A=np.column_stack((base,normal[:,:2],normal[:,2]-1))
                weights=eligible.copy()
                for _ in range(6):
                    M=A.T*weights
                    coeff=np.linalg.solve(M@A+np.diag([0,4,6,9,8,11]),M@np.log(lum))
                    residual=np.log(lum)-A@coeff
                    weights=eligible/np.sqrt(1+(residual/.16)**2)
                # Retain local shape cues but remove the broad cast from
                # the window in 28 and the side light in 30.
                corr=np.exp(-.72*np.clip(A@coeff-coeff[0],-.50,.57))
                center=np.median(rgb[eligible>.5]*corr[eligible>.5,None],axis=0)
                if not views:
                    target=center
                balance=np.clip(target/center,.48,1.96)
                weight=visible*smooth((.89-np.abs(residual))/.55)
                values=np.column_stack([uv,corr,weight])
                assert np.isfinite(values).all()
                views.append(dict(photo=index,balance=balance.tolist(),field=values.round(8).tolist()))
                print(name,index,'skin samples',sum(eligible>.5),'gain',np.round(balance,2),'field',np.round(np.percentile(corr,[10,90]),2))
            path=root/(name+'-pigment.json')
            path.write_text(json.dumps(views,separators=(',',':')))
            path.chmod(0o600)

def load(root,name):
    path=root/(name+'-pigment.json')
    views=json.loads(path.read_text())
    assert tuple(v['photo'] for v in views)==VIEWS[name]
    return views,np.column_stack([v['field'] for v in views])

def pigment_nodes(tree,obj,root,views,samples,x,y,kid,layer):
    import bpy as b
    nodes=tree.nodes
    link=tree.links.new
    mesh=obj.data
    images=[]
    attrs=[]
    maps=[]
    def field(label,data,color=False):
        attrs.append(label)
        a=mesh.attributes.new(label,'FLOAT_COLOR' if color else 'FLOAT','POINT')
        a.data.foreach_set('color' if color else 'value',data.astype('f').ravel())
        node=nodes.new('ShaderNodeAttribute')
        node.attribute_name=label
        return node.outputs['Color' if color else 'Fac']
    # Exclude regions whose location changes between expressions.
    eyes=np.exp(-((abs(x)-(28 if kid else 31))/21)**4-((y-7)/21)**4)
    lips=np.exp(-(x/30)**4-((y+(56 if kid else 65))/18)**4)
    nose=np.exp(-(x/21)**4-((y+(30 if kid else 36))/17)**4)
    stable=(1-eyes)*(1-lips)*(1-nose)*smooth((63-abs(x))/14)*smooth((52-y)/17)
    exposure=np.array([1.307,1.291,1.22] if kid else [1.256,1.245,1.21])
    for i,v in enumerate(views):
        key=f'Source{i}'
        maps.append(key)
        uv=samples[:,4*i:4*i+2]
        layer(mesh,key,uv)
        tex=nodes.new('ShaderNodeTexImage')
        tex.image=b.data.images.load(str(root/('%02d.jpg'%v['photo'])),check_existing=False)
        images.append(tex.image)
        tex.interpolation='Cubic'
        tex.extension='CLIP'
        coord=nodes.new('ShaderNodeUVMap')
        coord.uv_map=key
        link(coord.outputs[0],tex.inputs[0])
        corr=samples[:,4*i+2].clip(.70,1.40)
        if not i:corr=1+(corr-1)*(.46+.54*stable)
        gain=corr[:,None]*exposure*v['balance']
        mod=nodes.new('ShaderNodeMixRGB')
        mod.blend_type='MULTIPLY'
        mod.inputs[0].default_value=1
        link(tex.outputs[0],mod.inputs[1])
        link(field(key+'Gain',np.column_stack([gain,np.ones(len(x))]),True),mod.inputs[2])
        if not i:
            color=mod.outputs[0]
            continue
        coverage=smooth(np.minimum(uv,1-uv).min(axis=1)/.018)
        weight=(.19+.22*(1-samples[:,3]))*samples[:,4*i+3]*stable*coverage
        merge=nodes.new('ShaderNodeMixRGB')
        link(field(key+'Weight',weight),merge.inputs[0])
        link(color,merge.inputs[1])
        link(mod.outputs[0],merge.inputs[2])
        color=merge.outputs[0]
    def cleanup():
        for name in maps:mesh.uv_layers.remove(mesh.uv_layers[name])
        for name in attrs:mesh.attributes.remove(mesh.attributes[name])
        for image in images:b.data.images.remove(image)
    return color,cleanup

if __name__=='__main__':
    prepare(Path(__file__).resolve().parents[1]/'Private')
