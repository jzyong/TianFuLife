"""Assemble an independent, poseable portrait using the two finished masters."""
from pathlib import Path
import bpy as b
from math import radians
from mathutils import Vector as V, Matrix as M
import os
if os.environ.get('PORTRAIT_METAL'):
    devices=b.context.preferences.addons['cycles'].preferences
    devices.compute_device_type='METAL'
    devices.refresh_devices()
    for d in devices.devices:d.use=d.type=='METAL'
root=Path.cwd();assets=root/'ArtSource/PortraitMasters'
b.ops.wm.read_factory_settings(use_empty=True)
sc=b.context.scene
def rotate(axis,degrees):return M.Rotation(radians(degrees),4,axis)
def pose(rig,name,rotation):
    b.context.view_layer.update()
    bone=rig.pose.bones[name]
    m=bone.matrix.copy();p=m.translation.copy()
    bone.matrix=M.Translation(p)@rotation@M.Translation(-p)@m
    b.context.view_layer.update()
for i,name in enumerate(['Lin','Xiao']):
    coll=b.data.collections.new(name);sc.collection.children.link(coll)
    with b.data.libraries.load(str(assets/(name+'.blend')),link=False) as (src,dst):
        dst.objects=[k for k in src.objects if not k.startswith('Cove') and k not in ['Silk','Bounce','Edge','Floor','Portrait','Full','ThreeQuarter','Profile','Zero','Aim','UpRef']]
    for obj in dst.objects:
        coll.objects.link(obj)
        if obj.type=='ARMATURE':rig=obj
        elif obj.type=='MESH' and obj.data.shape_keys:
            ks=obj.data.shape_keys.key_blocks;ks['Smile'].value=.37 if i else .58
            if 'PressLips' in ks:ks['PressLips'].value=.62
            if 'Blink' in ks:ks['Blink'].value=(.208 if i else .11)*ks['Smile'].value
            if 'LookLeft' in ks:ks['LookLeft' if i else 'LookRight'].value=.11 if i else .29
        if obj.type=='MESH':obj.name=name+' · '+obj.name
    rig.name=name+' · Pose';rig.location=((-.113,.231,.736) if i else (.095,-.078,.675))
    rig.rotation_euler.z=radians(-17 if i else 25)
    pose(rig,'Head',rotate('Z',13 if i else -16)@rotate('Y',3 if i else -7)@rotate('X',3 if i else -3))
    for k,side in enumerate(['.L','.R']):
        pose(rig,'Arm'+side,rotate('X',[-7,11,12,-4][2*i+k])@rotate('Y',-3 if not k else 3))
        pose(rig,'Forearm'+side,rotate('X',13 if i else 10))
    rig.hide_set(True)
def point(o,location,target=(0,0,1.35)):
    sc.collection.objects.link(o);o.location=location
    o.rotation_euler=(V(target)-V(location)).to_track_quat('-Z','Y').to_euler()
    o.hide_set(True)
def light(name,loc,c,power,size):
    l=b.data.lights.new(name,'AREA');l.energy=power;l.shape='DISK';l.size=size;l.color=c
    point(b.data.objects.new(name,l),loc)
light('Window',(1.6,1.31,2.6),(1,.944,.88),111,2.12)
light('Sky',(-1.6,1.2,1.66),(.81,.89,1),53,1.79)
light('Sun',(-.78,-1,2.2),(1,.84,.65),56,1.22)
light('Catchlight',(-.16,1.42,1.73),(1,.95,.9),5,.21)
light('Return',(.3,1,.38),(1,.87,.71),8,1)
sc.world=b.data.worlds.new('Dusk');sc.world.color=(.075,.097,.15)
b.ops.mesh.primitive_plane_add(size=12,location=(0,-1.6,1),rotation=(radians(90),0,0))
wall=b.context.object;wall.name='Backdrop'
m=b.data.materials.new('Teal');m.use_nodes=True
m.node_tree.nodes.get('Principled BSDF').inputs[0].default_value=(.045,.085,.09,1)
wall.data.materials.append(m)
data=b.data.cameras.new('Pair');data.lens=105
sc.camera=b.data.objects.new('Portrait',data);point(sc.camera,(0,2.01,1.359),(0,0,1.240))
sc.render.engine='CYCLES';sc.cycles.samples=24;sc.cycles.use_denoising=True;sc.cycles.max_bounces=5
sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast';sc.view_settings.exposure=-.84
sc.render.resolution_x=1920;sc.render.resolution_y=1480
b.context.preferences.filepaths.save_version=0
for screen in b.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            sp=area.spaces.active;sp.overlay.show_overlays=False;sp.region_3d.view_perspective='CAMERA';sp.shading.color_type='TEXTURE'
for im in b.data.images:
    if im.users and im.source=='FILE':assert im.packed_file,im.name
if os.getenv('DRAFT'):
    sc.render.resolution_percentage=41;sc.cycles.samples=7;sc.render.filepath=str(root/'.cache/portraits26/pair.png')
else:
    sc.render.filepath='//../../Reports/Portrait26/studio/Pair.png'
    b.ops.wm.save_as_mainfile(filepath=str(assets/'Pair.blend'),relative_remap=False)
if os.environ.get("PORTRAIT_METAL"):sc.cycles.device="GPU"
b.ops.render.render(write_still=True)
