"""Verify the disk delivery, without re-saving Blender files or recording source landmarks."""
from pathlib import Path
import json,hashlib
import bpy as b
import numpy as np
from collections import Counter, defaultdict
root=Path.cwd()
out=root/'Reports/Portrait26/qa'
masters=root/'ArtSource/PortraitMasters'
res=root/'Project/Assets/Resources/Models'
report={}
def open_asset(path):
    b.ops.wm.open_mainfile(filepath=str(path))
    sc=b.context.scene
    textures=[image for image in b.data.images if image.users and image.source=='FILE' and image.name!='Render Result']
    assert textures and all(image.packed_file for image in textures),path
    assert not any('Private' in image.filepath or image.filepath.endswith('.jpg') for image in textures)
    return sc,{image.name:tuple(image.size) for image in textures}
def root_band(mesh,name):
    # Both playable LODs must address their own half of PortraitRoots.
    slots={i for i,m in enumerate(mesh.materials) if 'ffffffroots' in m.name}
    vs=np.array([mesh.uv_layers[0].uv[l].vector.y for f in mesh.polygons
                 if f.material_index in slots for l in f.loop_indices])
    assert vs.size and np.isfinite(vs).all()
    base=.5 if name=='Xiao' else 0.
    assert base<vs.min()<base+.02 and base+.47<vs.max()<base+.5
    return [round(float(vs.min()),4),round(float(vs.max()),4)]

def root_clearance(head,face,name):
    """Sample the scalp-facing band in rest space, including quad centres."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    def coords(mesh):
        p=np.empty((len(mesh.vertices),3),'f')
        mesh.vertices.foreach_get('co',p.ravel())
        return p*1000.
    points=coords(head)
    names=[m.name for m in head.materials]
    scalp=[tuple(f.vertices) for f in head.polygons if names[f.material_index].endswith('dermis')]
    scalp.extend(tuple(i+len(points) for i in f.vertices) for f in face.polygons)
    tree=BVHTree.FromPolygons(np.vstack((points,coords(face))),scalp)
    roots=[f for f in head.polygons if names[f.material_index].endswith('roots')]
    quads=np.array([f.vertices[:] for f in roots])
    uv={i:head.uv_layers[0].uv[j].vector[:] for f in roots for i,j in zip(f.vertices,f.loop_indices)}
    tex=np.zeros((len(points),2))
    tex[list(uv)]=list(uv.values())
    ids=np.unique(quads)
    xyz=np.vstack((points[ids],points[quads].mean(axis=1)))
    u,v=np.vstack((tex[ids],tex[quads].mean(axis=1))).T
    local=v*2-(1 if name=='Xiao' else 0)
    origin=Vector((0,-5,491) if name=='Xiao' else (0,4,673))
    def sample(mask):
        gaps=[]
        for p in xyz[mask]:
            delta=Vector(p)-origin
            radius=tree.ray_cast(origin,delta.normalized(),164)[3]
            assert radius is not None and radius>46
            gaps.append(delta.length-radius)
        assert len(gaps)>50
        return dict(samples=len(gaps),inside=int((np.array(gaps)<0).sum()),
                    minimumMM=round(float(min(gaps)),4),medianMM=round(float(np.median(gaps)),4))
    angle=abs(u-.5)*360
    band=(local>=.1)&(local<.35)
    return {'forehead':sample(band&(angle<55)),'temples':sample(band&(angle>=55)&(angle<80))}

def check_ears(mesh):
    slots={i for i,m in enumerate(mesh.materials) if 'ffffffear' in m.name}
    faces=[p for p in mesh.polygons if p.material_index in slots]
    assert faces and min(p.area for p in faces)>0
    edges=Counter(e for p in faces for e in p.edge_keys)
    assert set(edges.values())=={2}
    adj=defaultdict(set)
    for i,j in edges:
        adj[i].add(j)
        adj[j].add(i)
    remaining=set(adj)
    pieces=[]
    while remaining:
        todo=[next(iter(remaining))]
        size=0
        while todo:
            i=todo.pop()
            if i in remaining:
                remaining.remove(i)
                size+=1
                todo.extend(adj[i]&remaining)
        pieces.append(size)
    assert len(pieces)==2 and pieces[0]==pieces[1],pieces
    return pieces
def dental_test(head,face):
    """Check the real mouth surfaces at sampled expressions in rest space."""
    from mathutils.bvhtree import BVHTree
    slots={i for i,m in enumerate(head.materials)
           if m.name[1:7] in ('c1a890','baa08b','a48975','947362')}
    assert len(slots)==4
    dental=[tuple(p.vertices) for p in head.polygons if p.material_index in slots]
    v=np.empty(len(head.vertices)*3,dtype='f')
    head.vertices.foreach_get('co',v)
    v=v.reshape(-1,3)*1000
    points=np.unique(np.asarray(dental).ravel())
    teeth=BVHTree.FromPolygons(v.tolist(),dental)
    poses=face.shape_keys.key_blocks
    neutral=positions(poses['Basis'])*1000
    smile=positions(poses['Smile'])*1000-neutral
    part=positions(poses['PartLips'])*1000-neutral
    # Use a conservative box around the teeth to include any triangle
    # whose swept bounds can cross the incisors or the canines.
    bounds=v[points]
    lo=bounds.min(axis=0)-12
    hi=bounds.max(axis=0)+12
    tris=np.asarray([tuple(f.vertices) for f in face.polygons])
    variants=np.stack((neutral,neutral+smile,neutral+part))
    near=(variants.min(axis=0)[tris].min(axis=1)<=hi).all(axis=1)
    near&=(variants.max(axis=0)[tris].max(axis=1)>=lo).all(axis=1)
    patch=tris[near].tolist()
    assert patch and len(points)>500
    checks=[]
    for s,p in [(0,0),(.2,0),(.5,0),(1,0),(.7,.3),(0,1),(.28,.72)]:
        x=neutral+s*smile+p*part
        lips=BVHTree.FromPolygons(x.tolist(),patch,all_triangles=True)
        hits=len(teeth.overlap(lips))
        assert not hits,(head.name,face.name,s,p,hits)
        nearest=min(lips.find_nearest(v[i])[3] for i in points)
        gap=float(x[13,2]-x[14,2])
        assert gap>0 and np.isfinite(nearest)
        checks.append(dict(smile=s,part=p,intersections=hits,
                           nearestToothVertexMM=round(nearest,3),lipOpeningMM=round(gap,3)))
    return checks

def signature(mesh):
    h=hashlib.sha256()
    def add(seq,attr,length,dtype='f'):
        buf=np.empty(length,dtype=dtype);seq.foreach_get(attr,buf)
        assert np.isfinite(buf).all()
        h.update(buf.tobytes())
    add(mesh.vertices,'co',3*len(mesh.vertices))
    add(mesh.loops,'vertex_index',len(mesh.loops),'i')
    add(mesh.uv_layers[0].uv,'vector',2*len(mesh.loops))
    if mesh.shape_keys:
        for k in mesh.shape_keys.key_blocks:
            h.update(k.name.encode());add(k.data,'co',len(k.data)*3)
    return h.hexdigest()
for name in ['Lin','Xiao']:
    sc,images=open_asset(masters/(name+'.blend'))
    assert images[name+'Face']==(2048,2048) and images['PortraitIris']==(1024,1024)
    assert images['PortraitRoots']==(2048,1024)
    assert images['PortraitEar']==(256,512)
    if name=='Xiao':assert images['JerseyPrint']==(1024,1024)
    rig,=[x for x in sc.objects if x.type=='ARMATURE']
    hair,=[x for x in sc.objects if x.type=='CURVES']
    assert hair.parent==rig and hair.parent_bone=='Head' and len(hair.data.curves)>40000
    assert all(sc.objects[k].data.lens==72 for k in ['Portrait','ThreeQuarter','Profile'])
    assert all(k in sc.objects for k in ['Full','Face','Cornea','Head'])
    assert sc.objects['Face'].modifiers['Fine surface'].render_levels>=1
    data=report[name]=dict(packed=images,bones=len(rig.data.bones),curves=len(hair.data.curves),points=len(hair.data.points))
    data['rootV']={'master':root_band(sc.objects['Head'].data,name)}
    data['rootGap']={}
    data['earVertices']=check_ears(sc.objects['Head'].data)
    data['splitSkin']={}
    for patch in ('Face','Head'):
        mesh=sc.objects[patch].data
        values=np.empty(len(mesh.vertices),dtype='f')
        mesh.attributes['SplitSkin'].data.foreach_get('value',values)
        assert np.isfinite(values).all() and values.min()==0 and values.max()==1
        assert np.count_nonzero((values>0)&(values<1))>0
        assert values.mean()<.1
        data['splitSkin'][patch]=dict(affected=int((values>0).sum()),
                                      meanAttenuation=round(float(values.mean()),5))
    dg=b.context.evaluated_depsgraph_get()
    # Count the evaluated meshes of the dressed, posed master, excluding
    # the studio, and list the curve groom separately.
    data['triangles']={}
    for obj in sc.objects:
        if obj.type!='MESH' or obj.name.startswith('Cove'):continue
        mesh=obj.evaluated_get(dg).data
        data['triangles'][obj.name]=len(mesh.loop_triangles)
    data['evaluatedTriangles']=sum(data['triangles'].values())
    assert data['triangles']['Face']>200000
    keys=['Head','Face','Cornea','Jersey' if name=='Xiao' else 'Jacket']
    sig={k:signature(sc.objects[k].data) for k in keys}
    data['matched']=sig
    for suffix in ('','Walk'):
        key=name+suffix
        sc,_=open_asset(root/'ArtSource'/(key+'.blend'))
        for k in keys:assert signature(sc.objects[k].data)==sig[k],(key,k)
        for k in ('Head','FarHead'):
            data['rootV'][key+k]=root_band(sc.objects[k].data,name)
            data['rootGap'][key+k]=root_clearance(sc.objects[k].data,
                    sc.objects['Face' if k=='Head' else 'FarFace'].data,name)
        assert all(sc.objects[k].hide_render for k in ['FarGarment','FarHead','FarFace'])
        eye=sc.objects['Cornea'].data.shape_keys.key_blocks
        def positions(block):
            array=np.empty(len(block.data)*3,dtype=np.float32)
            block.data.foreach_get('co',array)
            return array.reshape(-1,3)
        neutral=positions(eye['Basis'])
        # Eyelids and lashes follow each of the two 27 x 65 eye grids.
        stride=(len(neutral)-(162 if name=='Lin' else 0))//2
        for action,direction in [('LookLeft',-1),('LookRight',1)]:
            motion=positions(eye[action])-neutral
            for start in (0,stride):
                block=motion[start:start+27*65].reshape(27,65,3)
                assert np.abs(block[:,[0,-1]]).max()<1e-6
                assert .0028<np.linalg.norm(block[13,32])<.005
                assert direction*block[13,32,0]>.002
            data[key+action+'MM']=round(float(np.max(np.linalg.norm(motion,axis=1))*1000),3)
        mesh=sc.objects['Cornea'].data
        iris_uv=np.array([mesh.uv_layers[0].uv[l].vector.y for f in mesh.polygons
                          if f.material_index==0 for l in f.loop_indices])
        assert (iris_uv.min()>.5 if name=='Xiao' else iris_uv.max()<.5)
        assert all('Source' not in a.name for a in sc.objects['Face'].data.attributes)
        travel=positions(eye['LookDown'])-positions(eye['Basis'])
        assert (travel[:,2]<-.001).sum()>100 and travel[:,2].max()<1.e-6
        assert np.isfinite(travel).all()
        data[key+'DownMM']=round(float(-1000*travel[:,2].min()),3)
        for k in ['Face','FarFace']:
            mesh=sc.objects[k].data
            # Only the mouth, eyes and silhouette are boundary edges. Hold
            # the external border fixed for smile, including the chin.
            edges=Counter(e for f in mesh.polygons for e in f.edge_keys)
            boundary={v for e,c in edges.items() if c==1 for v in e}
            # Choose the largest connected loop, not a guessed facial box.
            adj={v:set() for v in boundary}
            for (i,j),c in edges.items():
                if c==1:adj[i].add(j);adj[j].add(i)
            loops=[]
            while boundary:
                todo=[boundary.pop()];seen=set()
                while todo:
                    i=todo.pop()
                    if i not in seen:seen.add(i);todo.extend(adj[i]-seen)
                boundary-=seen;loops.append(seen)
            border=max(loops,key=len)
            travel=max((mesh.shape_keys.key_blocks['Smile'].data[i].co-mesh.vertices[i].co).length for i in border)
            assert travel<1e-6,(name,k,travel)
            if name=='Xiao':
                poses=mesh.shape_keys.key_blocks
                delta=positions(poses['PartLips'])-positions(poses['Basis'])
                assert np.isfinite(delta).all() and np.abs(delta[list(border)]).max()<1e-6
                gap=(positions(poses['PartLips'])[13,2]-positions(poses['PartLips'])[14,2])*1000
                assert 5<gap<9, (k,gap)
                data[key+k+'PartLipsMM']=round(float(gap),3)
                skull=sc.objects['FarHead' if k=='FarFace' else 'Head'].data
                data[key+k+'Dental']=dental_test(skull,mesh)
            else:
                poses=mesh.shape_keys.key_blocks
                pressed=positions(poses['PressLips'])
                base=positions(poses['Basis'])
                delta=pressed-base
                assert np.isfinite(delta).all() and np.abs(delta[list(border)]).max()<1e-6
                assert -.005<delta[13,2]<-.002 and abs(delta[13,2]-delta[14,2])<.0002
                for mix in (pressed,pressed+.26*(positions(poses['Smile'])-base)):
                    gap=(mix[13,2]-mix[14,2])*1000
                    assert -.02<gap<.45,(name,k,gap)
                data[key+k+'PressMM']=round(float(-1000*delta[13,2]),3)
            data[k+'BorderMicrons']=round(travel*1e6,3)
        src=json.loads((out/(key+'.json')).read_text())
        imported=json.loads((out/(key+'-fbx.json')).read_text())
        assert src['pass'] and imported['pass']
        info=imported['imported']
        assert info['morph_names'].count('LookDown')==1
        assert info['morph_names'].count('PartLips')==(2 if name=='Xiao' else 0)
        assert info['morph_names'].count('PressLips')==(3 if name=='Lin' else 0)
        assert info['morph_names'].count('RestHand')==(0 if suffix else 2)
        assert not any(info[k] for k in ('missing_uv','missing_material','missing_images','empty_meshes'))
        assert info['skinned']==info['meshes'] and info['bones']==(12 if suffix else 10)
        data[key+'FBX']=hashlib.sha256((res/(key+'.fbx')).read_bytes()).hexdigest()
sc,images=open_asset(masters/'Pair.blend')
rigs=[o for o in sc.objects if o.type=='ARMATURE']
hair=[o for o in sc.objects if o.type=='CURVES']
assert len(hair)==len(rigs)==2 and set(x.parent for x in hair)==set(rigs)
assert {'LinFace','XiaoFace','JerseyPrint','PortraitIris','PortraitRoots','PortraitEar'}<=set(images)
report['Pair']=dict(packed=images,rigs=len(rigs),grooms=len(hair))
(out/'masters.json').write_text(json.dumps(report,indent=2)+'\n')
print('Verified masters, identical heads and garments across poses, stationary smile borders, armatures, hair and embedded textures.')
