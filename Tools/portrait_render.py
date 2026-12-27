"""Headless Cycles and matching clay views of the saved, packed masters."""
import bpy as b,sys
from pathlib import Path
import os
if os.environ.get('PORTRAIT_METAL'):
    devices=b.context.preferences.addons['cycles'].preferences
    devices.compute_device_type='METAL'
    devices.refresh_devices()
    for d in devices.devices:d.use=d.type=='METAL'
source,output,scale,samples,*views=sys.argv[sys.argv.index('--')+1:]
path=Path(output).resolve();path.mkdir(exist_ok=True,parents=True)
for name in os.getenv('PORTRAIT_SUBJECTS','Lin,Xiao').split(','):
    b.ops.wm.open_mainfile(filepath=str(Path(source).resolve()/(name+'.blend')))
    sc=b.context.scene
    sc.render.resolution_percentage=int(scale);sc.cycles.samples=int(samples)
    sc.render.use_persistent_data=False
    assert all(i.packed_file for i in b.data.images if i.users and i.source=='FILE' and i.name!='Render Result')
    hair=next(o for o in sc.objects if o.type=='CURVES')
    assert hair.parent_bone=='Head' and hair.matrix_world.translation.length<.00001
    print('LOADED',name,[(i.name,i.size[:]) for i in b.data.images if i.packed_file],len(hair.data.curves),'fibres',flush=True)
    clay=b.data.materials.new('Clay');clay.use_nodes=True
    p=clay.node_tree.nodes.get('Principled BSDF')
    p.inputs[0].default_value=(.35,.347,.328,1);p.inputs['Roughness'].default_value=.61
    swaps=[o.material_slots[:] for o in sc.objects if o.type=='MESH' and o.name not in ('Cornea',) and not o.name.startswith('Cove')]
    slots=[(s,s.material) for group in swaps for s in group]
    for label in views:
        grey=label.startswith('Clay')
        hair.hide_render=grey
        for slot,m in slots:slot.material=clay if grey else m
        sc.camera=b.data.objects[label.removeprefix('Clay')]
        sc.render.filepath=str(path/(name+label+'.png'))
        if os.environ.get("PORTRAIT_METAL"):sc.cycles.device="GPU"
        b.ops.render.render(write_still=True)
