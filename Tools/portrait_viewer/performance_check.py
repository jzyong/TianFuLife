"""Check the subdivided animated mouth against the moving teeth in world space."""
from pathlib import Path
import bpy as b
import numpy as np
from mathutils.bvhtree import BVHTree
import json
root=Path.cwd()
path=root/'ArtSource/PortraitMasters/XiaoPerformance.blend'
b.ops.wm.open_mainfile(filepath=str(path))
scene=b.context.scene
assert scene.frame_start==1 and scene.frame_end==67
face=scene.objects['Face']
head=scene.objects['Head']
assert face.modifiers['Fine surface'].levels==face.modifiers['Fine surface'].render_levels==1
graph=b.context.evaluated_depsgraph_get()
def coordinates(obj):
    a=np.empty((len(obj.data.vertices),3),dtype='f')
    obj.data.vertices.foreach_get('co',a.ravel())
    m=np.asarray(obj.matrix_world)
    return (a@m[:3,:3].T+m[:3,3])*1000
def triangles(obj):
    tri=obj.data.loop_triangles
    a=np.empty((len(tri),3),dtype='i')
    tri.foreach_get('vertices',a.ravel())
    return a
def surface(coords,indices):
    used,order=np.unique(indices,return_inverse=True)
    return BVHTree.FromPolygons(coords[used].tolist(),order.reshape(-1,3).tolist(),all_triangles=True),used
checks=[]
for frame in range(scene.frame_start,scene.frame_end+1):
    scene.frame_set(frame)
    oro=face.evaluated_get(graph)
    skull=head.evaluated_get(graph)
    if frame==1:
        enamel=[i for i,m in enumerate(skull.data.materials)
                if m.name[1:7] in ('c1a890','baa08b','a48975','947362')]
        assert len(enamel)==4
        dental=np.array([t.vertices[:] for t in skull.data.loop_triangles if t.material_index in enamel])
        assert len(dental)>800
        facets=triangles(oro)
        assert len(facets)>200000
    # All triangles in the dental AABB plus 8 mm. This conservative
    # selection keeps any face crossing the box, including long edges.
    assert len(oro.data.loop_triangles)==len(facets)
    v=coordinates(skull)
    skin=coordinates(oro)
    teeth,used=surface(v,dental)
    bounds=v[used]
    inside=(skin[facets].min(axis=1)<=bounds.max(0)+8).all(axis=1)
    inside&=(skin[facets].max(axis=1)>=bounds.min(0)-8).all(axis=1)
    assert inside.sum()>100
    lips,_=surface(skin,facets[inside])
    hits=len(teeth.overlap(lips))
    nearest=min(lips.find_nearest(p)[3] for p in bounds)
    checks.append(dict(frame=frame,intersections=hits,nearestToothVertexMM=round(nearest,4)))
    assert hits==0 and np.isfinite(nearest),(frame,hits,nearest)
out=root/'Reports/Portrait26/qa/animated-mouth.json'
out.write_text(json.dumps(dict(subdividedTriangles=len(facets),toothTriangles=len(dental),checks=checks),indent=2)+'\n')
print('Checked',len(checks),'animated poses. Minimum tooth vertex distance',min(x['nearestToothVertexMM'] for x in checks))
