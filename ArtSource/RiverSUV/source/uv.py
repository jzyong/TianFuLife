import bpy as B, bmesh, os, numpy as np
from pathlib import Path
root=Path(__file__).resolve().parents[1]
B.context.preferences.filepaths.save_version=0
objects=[ob for ob in B.context.scene.objects if ob.type=='MESH' and ob.users_collection[0].name!='Studio']
for ob in objects:
    me=ob.data
    bm=bmesh.new();bm.from_mesh(me)
    # Keep open panel hems, isolate welded interfaces and collapse zero-length edges.
    for i in range(2):
        multi=[e for e in bm.edges if len(e.link_faces)>2]
        if multi:bmesh.ops.split_edges(bm,edges=multi)
        bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.calc_area()<1.05e-10],context='FACES')
        bmesh.ops.delete(bm,geom=[e for e in bm.edges if not e.link_faces],context='EDGES')
        bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS')
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(me);bm.free();me.update()
    B.ops.object.select_all(action='DESELECT');ob.select_set(True);B.context.view_layer.objects.active=ob
    B.ops.object.material_slot_remove_unused()
    me.uv_layers.new(name='Surface')
    B.ops.object.mode_set(mode='EDIT');B.ops.mesh.select_all(action='SELECT')
    B.ops.uv.smart_project(angle_limit=.92,island_margin=.0027,rotate_method='AXIS_ALIGNED')
    B.ops.object.mode_set(mode='OBJECT')
    # Reproject any microscopic chart collapsed in the smart projection.
    tex=me.uv_layers.active.data
    reserve=0
    for face in me.polygons:
        ids=list(face.loop_indices)
        p=[tex[i].uv.copy() for i in ids]
        if abs(sum(a.x*b.y-a.y*b.x for a,b in zip(p,p[1:]+p[:1])))<1e-11:
            if not reserve:
                for el in tex:el.uv.y*=.997
            pts=np.array([me.vertices[i].co[:] for i in face.vertices])
            pts=np.delete(pts,np.argmax(np.abs(face.normal[:])),axis=1)
            pts-=pts.min(axis=0)
            pts=pts/max(pts.max(),1e-9)*.0018+[.0005+.0025*reserve,.9975]
            for i,xy in zip(ids,pts):tex[i].uv=xy
            reserve+=1
    me.update()
    print(ob.name,len(me.loop_triangles),flush=True)
B.ops.object.select_all(action='DESELECT');B.context.view_layer.objects.active=None
B.ops.wm.save_as_mainfile(filepath=str(root/'SUV.blend'),compress=True)
