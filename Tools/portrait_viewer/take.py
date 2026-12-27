"""Blender: extract the generated landmarks or bake the measured expression take."""
import bpy as b, json, sys
from pathlib import Path
from mathutils import Matrix,Quaternion
root=Path.cwd()
temp=root/'.cache/portraits28'
temp.mkdir(parents=True,exist_ok=True)
assets=root/'ArtSource/PortraitMasters'
b.ops.wm.open_mainfile(filepath=str(assets/'Xiao.blend'))
sc=b.context.scene
keys=sc.objects['Face'].data.shape_keys.key_blocks
rig=next(o for o in sc.objects if o.type=='ARMATURE')
head=rig.pose.bones['Head']
if '--measure' in sys.argv:
    table={k.name:[list(v.co) for v in k.data[:468]] for k in keys}
    table['pivot']=list(head.head)
    (temp/'take-mesh.json').write_text(json.dumps(table))
else:
    track=json.loads((root/'Tools/portrait_viewer/take.json').read_text())
    sc.frame_start=1;sc.frame_end=len(track['keys'])
    sc.render.fps=track['fps'];sc.render.fps_base=1.
    head.rotation_mode='QUATERNION'
    rest=head.bone.matrix_local.to_quaternion()
    for frame,(x,y,z,w,smile,blink,gaze,down,part) in enumerate(track['keys'],1):
        head.rotation_quaternion=rest.inverted()@Quaternion((w,x,y,z))@rest
        head.keyframe_insert(data_path='rotation_quaternion',frame=frame)
        values=dict(Smile=smile,Blink=blink,LookLeft=max(0,-gaze),LookRight=max(0,gaze),LookDown=down,PartLips=part)
        for obj in ['Face','Cornea']:
            for k in sc.objects[obj].data.shape_keys.key_blocks:
                if k.name in values:
                    k.value=values[k.name];k.keyframe_insert(data_path='value',frame=frame)
    sc.frame_set(1)
    sc.camera=sc.objects['Portrait']
    sc.camera.data.lens=89
    b.context.preferences.filepaths.save_version=0
    path=assets/'XiaoPerformance.blend'
    b.ops.wm.save_as_mainfile(filepath=str(path))
    b.ops.wm.open_mainfile(filepath=str(path))
    sc=b.context.scene
    assert sc.frame_end==len(track['keys'])
    for i,row in enumerate(track['keys'],1):
        sc.frame_set(i)
        for obj,control,column in [('Face','Smile',4),('Face','PartLips',8),('Cornea','LookDown',7),('Cornea','Blink',5)]:
            k=sc.objects[obj].data.shape_keys.key_blocks[control]
            assert abs(k.value-row[column])<.0001,(i,obj,control,k.value,row[column])
        rig=next(o for o in sc.objects if o.type=='ARMATURE')
        q=rig.pose.bones['Head'].matrix.to_quaternion()@rest.inverted()
        assert abs(q.dot(Quaternion([row[3],*row[:3]])))>.9999
    print('Verified',sc.frame_end,'frames of head and expression animation.')
