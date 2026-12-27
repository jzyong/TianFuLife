"""Build a compact game variant from the unmodified per-panel master."""
import os,bpy as b,numpy as np,json
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parents[1]
out=root/'game'
objects=[o for o in b.context.scene.objects if o.type=='MESH' and o.users_collection[0].name!='Studio']
b.context.view_layer.update()
def report(objects):
    coords=np.array([tuple(o.matrix_world@v.co) for o in objects for v in o.data.vertices])
    return {'min_mm':np.round(coords.min(axis=0)*1000,3).tolist(),'max_mm':np.round(coords.max(axis=0)*1000,3).tolist(),'size_mm':np.round(np.ptp(coords,axis=0)*1000,3).tolist(),'triangles':sum(len(o.data.loop_triangles) for o in objects),'meshes':len(objects)}
full=report(objects)
skin=report([o for o in objects if 'Mirror' not in o.name])
j={'full':full,'without_mirrors':skin,'pivot_mm':{o.name:[round(v*1000,3) for v in o.location] for o in objects if o.location.length>.01}}
j['wheelbase_mm']=round(1000*abs(b.data.objects['09 Wheels.FL'].location.x-b.data.objects['09 Wheels.RL'].location.x),3)
print('metrology',j,flush=True);(root/'measurements.json').write_text(json.dumps(j,indent=2))
kept=['Glass','Smoke','DRL','Stop','Dial','Alaska']
keys=sorted({m.name for o in objects for m in o.data.materials if m.name not in kept})
assert len(keys)<=25
def shader(m):return next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
rng=np.random.default_rng(28)
n=2048
base=np.ones((n,n,4),np.float32);mr=base.copy();norm=base.copy();norm[:,:,:2]=.5
for i,name in enumerate(keys):
    mat=b.data.materials[name];sh=shader(mat)
    x,y=i%5,i//5
    ys,xs=slice(n*y//5,n*(y+1)//5),slice(n*x//5,n*(x+1)//5)
    block=base[ys,xs,:3];block[:]=sh.inputs['Base Color'].default_value[:3]
    mr[ys,xs,1]=mat.roughness;mr[ys,xs,2]=mat.metallic
    amount={'Rubber':.046,'Leather':.081,'TPO':.046,'Disc':.019,'Titanium':.009,'Alloy':.006}.get(name,0)
    if amount:
        noise=rng.normal(size=block.shape[:2]).astype('f')
        block*=1+amount*noise[:,:,None]*.48
        mr[ys,xs,1]+=amount*.55*noise
        dy,dx=np.gradient(noise);norm[ys,xs,0]+=dx*amount;norm[ys,xs,1]+=dy*amount
        norm[ys,xs,2]=.5+.5*np.sqrt(np.maximum(0,1-4*(dx**2+dy**2)*amount**2))
mat=b.data.materials.new('Trim');mat.use_nodes=True
nt=mat.node_tree;p=shader(mat)
def texture(id,data,linear,y):
    img=b.data.images.new('SUV_'+id,width=n,height=n,alpha=False)
    if linear:img.colorspace_settings.name='Non-Color'
    img.pixels.foreach_set(np.clip(data,0,1).ravel());img.update()
    img.filepath_raw=str(out/(img.name+'.png'));img.file_format='PNG';img.save()
    tex=nt.nodes.new('ShaderNodeTexImage');tex.image=img;tex.location=(-820,y)
    return tex.outputs[0]
nt.links.new(texture('Color',base,False,360),p.inputs['Base Color'])
sep=nt.nodes.new('ShaderNodeSeparateColor');sep.location=(-440,10)
nt.links.new(texture('MR',mr,True,30),sep.inputs[0]);nt.links.new(sep.outputs[1],p.inputs['Roughness']);nt.links.new(sep.outputs[2],p.inputs['Metallic'])
nm=nt.nodes.new('ShaderNodeNormalMap');nm.location=(-360,-360)
nt.links.new(texture('Normal',norm,True,-340),nm.inputs['Color']);nt.links.new(nm.outputs[0],p.inputs['Normal'])
for key in kept:
    node=shader(b.data.materials[key])
    for edge in list(node.inputs['Normal'].links):b.data.materials[key].node_tree.links.remove(edge)
b.ops.object.select_all(action='DESELECT')
groups={}
for o in objects:
    tag=o.name.split('.')[-1] if o.name.startswith('09 ') or o.name.endswith('.Steering') else 'Cabin' if o.name.startswith('10 ') else 'Body'
    groups.setdefault(tag,[]).append(o)
    me=o.data;uv=me.uv_layers.active.data
    indices=np.empty(len(me.polygons),np.int32);counts=indices.copy()
    me.polygons.foreach_get('material_index',indices);me.polygons.foreach_get('loop_total',counts)
    lookup=np.array([keys.index(m.name) if m.name in keys else -1 for m in me.materials])
    ids=np.repeat(lookup[indices],counts)
    coords=np.empty(len(uv)*2,np.float32);uv.foreach_get('uv',coords);coords=coords.reshape(-1,2)
    ix=ids>=0
    coords[ix]=(coords[ix]*.82+.09+np.stack((ids[ix]%5,ids[ix]//5),axis=1))/5
    uv.foreach_set('uv',coords.ravel())
    slots=[i for i,k in enumerate(lookup) if k!=-1]
    if slots:
        me.materials[slots[0]]=mat
        indices[lookup[indices]>=0]=slots[0]
        me.polygons.foreach_set('material_index',indices)
    me.update()
    o.select_set(True);b.context.view_layer.objects.active=o;b.ops.object.material_slot_remove_unused();o.select_set(False)
for tag,obs in groups.items():
    b.ops.object.select_all(action='DESELECT')
    for o in obs:o.select_set(True)
    b.context.view_layer.objects.active=obs[0]
    if len(obs)>1:b.ops.object.join()
    obs[0].name='SUV_'+tag
b.ops.object.select_all(action='DESELECT')
for obs in groups.values():obs[0].select_set(True)
b.ops.export_scene.gltf(filepath=str(out/'SUV_LOD0.glb'),use_selection=True,export_animations=False,export_format='GLB',export_yup=True,export_tangents=True,export_cameras=False,export_lights=False)
