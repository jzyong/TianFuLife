"""Blender authoring in metres. X right, Y forward, Z up. Run from repository root."""
import bpy as b, bmesh, math, json, os
from pathlib import Path
from mathutils import Vector
from math import sin, cos, pi
import sys
from types import SimpleNamespace
ROOT=Path.cwd()
sys.path.insert(0,str(Path(__file__).resolve().parent))
out=ROOT/'ArtSource'
res=ROOT/'Project/Assets/Resources/Models'
V=Vector
def reset():
    global mats, pieces
    b.ops.wm.read_factory_settings(use_empty=True)
    mats={};pieces=[]
def mat(c):
    if c in mats:return mats[c]
    m=b.data.materials.new('m'+c);m.use_nodes=True
    m.diffuse_color=tuple(((int(c[i:i+2],16)/255+.055)/1.055)**2.4 for i in (0,2,4))+(1,)
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=m.diffuse_color
    p.inputs['Roughness'].default_value=.26 if 'metal' in c or c==white else .53
    if 'metal' in c:p.inputs['Metallic'].default_value=.8
    mats[c]=m;return m
def finish(o,c,bevel=0,sub=0,smooth=True):
    o.name=group
    pieces.append((o,group))
    o.data.materials.append(mat(c))
    if smooth:
        for f in o.data.polygons:f.use_smooth=True
    if bevel:
        m=o.modifiers.new('Rounded edges','BEVEL');m.width=bevel;m.segments=3;m.harden_normals=True
        o.modifiers.new('Surface','WEIGHTED_NORMAL')
    if sub:
        m=o.modifiers.new('Soft','SUBSURF');m.levels=m.render_levels=sub
    return o
def mesh(v,f,c,bevel=0,sub=0,smooth=True):
    m=b.data.meshes.new(group);m.from_pydata(v,[],f);m.update()
    o=b.data.objects.new(group,m);b.context.collection.objects.link(o)
    return finish(o,c,bevel,sub,smooth)
def box(p,d,c,r=.008,rot=(0,0,0)):
    b.ops.mesh.primitive_cube_add(size=1,location=p)
    o=b.context.object
    for v in o.data.vertices:v.co=V([v.co[i]*d[i] for i in range(3)])
    o.rotation_euler=rot
    return finish(o,c,r,0,False)
def ell(p,d,c,rot=(0,0,0),n=24):
    b.ops.mesh.primitive_uv_sphere_add(segments=n,ring_count=max(8,n//2),location=p)
    o=b.context.object
    for v in o.data.vertices:v.co=V([v.co[i]*d[i] for i in range(3)])
    o.rotation_euler=rot
    return finish(o,c)
def rod(a,z,r,c,r2=None,n=16):
    vec=V(z)-V(a)
    b.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if r2==None else r2,depth=vec.length,location=(V(z)+V(a))*.5)
    o=b.context.object;o.rotation_euler=vec.to_track_quat('Z','Y').to_euler()
    return finish(o,c,min(.003,r*.2))
def line(ps,r,c):
    cv=b.data.curves.new('path','CURVE');cv.dimensions='3D';cv.bevel_depth=r;cv.bevel_resolution=2;cv.resolution_u=4
    s=cv.splines.new('BEZIER');s.bezier_points.add(len(ps)-1)
    for k,p in zip(s.bezier_points,ps):
        k.co=p;k.handle_left_type=k.handle_right_type='AUTO'
    o=b.data.objects.new(group,cv);b.context.collection.objects.link(o);pieces.append((o,group));cv.materials.append(mat(c));return o
def tor(p,major,r,c,rot):
    b.ops.mesh.primitive_torus_add(major_radius=major,minor_radius=r,major_segments=64,minor_segments=12,location=p,rotation=rot)
    return finish(b.context.object,c)
def rings(rows,c,sub=1):
    n=32;v=[]
    for x,y,z,w,d in rows:
        v.extend((x+w*cos(k*2*pi/n),y+d*sin(k*2*pi/n),z) for k in range(n))
    return loft(v,n,c,sub)
def loft(v,n,c,sub=1):
    f=[(i+i2,i+(i2+1)%n,i+n+(i2+1)%n,i+n+i2) for i in range(0,len(v)-n,n) for i2 in range(n)]
    f.extend([list(range(n))[::-1],list(range(len(v)-n,len(v)))])
    return mesh(v,f,c,sub=sub)
def select(o):
    b.ops.object.select_all(action='DESELECT');o.select_set(True);b.context.view_layer.objects.active=o
def export(name,prepare=None):
    b.context.view_layer.update()
    dg=b.context.evaluated_depsgraph_get()
    groups={}
    for o,g in pieces:
        x=o.evaluated_get(dg);m=b.data.meshes.new_from_object(x)
        m.transform(o.matrix_world)
        # Metric planar UVs on hard-surface trim. Primitive cube UVs would stretch
        # a single grain across an entire backrest and around the rim.
        surface=m.materials[0].name if m.materials and m.materials[0] else ''
        if 'fleece' in surface or (name=='SUV' and g in ('Cabin','Steering') and ('leather' in surface or 'wood' in surface)):
            while m.uv_layers:m.uv_layers.remove(m.uv_layers[0])
            uv=m.uv_layers.new(name='UVMap')
            for face in m.polygons:
                axis=max(range(3),key=lambda i:abs(face.normal[i]))
                for k in face.loop_indices:
                    x,y,z=m.vertices[m.loops[k].vertex_index].co
                    a,d=[(y,z),(x,z),(x,y)][axis]
                    uv.data[k].uv=(a*6,d*6)
        u=b.data.objects.new('part',m)
        b.context.collection.objects.link(u)
        groups.setdefault(g,[]).append(u)
    for o,g in pieces:b.data.objects.remove(o,do_unlink=True)
    for extra in list(b.data.objects):
        if extra.hide_render: b.data.objects.remove(extra,do_unlink=True)
    objects={}
    for g,items in groups.items():
        select(items[0])
        for u in items:u.select_set(True)
        if len(items)>1:b.ops.object.join()
        o=items[0];o.name=g;objects[g]=o
        if o.data.uv_layers:
            o.data.uv_layers.active_index=0
            o.data.uv_layers[0].active_render=True
        if g.startswith('Wheel') or g=='Steering':
            b.ops.object.origin_set(type='ORIGIN_GEOMETRY',center='BOUNDS')
        if prepare:prepare(g,o)
    for nm,p in [('Aim',(0,1,0)),('UpRef',(0,0,1)),('Zero',(0,0,0))]:
        q=b.data.objects.new(nm,None);q.location=p;q.empty_display_size=.02;b.context.collection.objects.link(q)
    b.context.scene.render.engine='CYCLES'
    b.context.preferences.filepaths.save_version=0
    b.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')))
    b.ops.export_scene.fbx(filepath=str(res/(name+'.fbx')),add_leaf_bones=False,axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='STRIP',use_mesh_modifiers=False)
    print('CREATED',name,sum(len(o.data.polygons) for o in objects.values()))
white='eff3f4';dark='18212a';steel='acb6bcmetal';black='10141a'

if __name__=='__main__':
    from capture_cast import main
    main()
