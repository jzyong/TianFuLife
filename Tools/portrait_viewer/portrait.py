"""Reopen the saved master for the private photo-aligned image, without saving camera edits."""
from pathlib import Path
import bpy as b,json,os
from mathutils import Matrix
root=Path.cwd()
if os.environ.get('PORTRAIT_METAL'):
    prefs=b.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type='METAL';prefs.refresh_devices()
    for d in prefs.devices:d.use=d.type=='METAL'
for name in ('Lin','Xiao'):
    b.ops.wm.open_mainfile(filepath=str(root/'ArtSource/PortraitMasters'/(name+'.blend')))
    view=json.loads((root/'Private'/f'{name}-view26.json').read_text())
    sc=b.context.scene
    sc.camera=b.data.objects['Portrait']
    sc.camera.matrix_world=Matrix(view['matrix'])
    sc.camera.data.lens=view['lens']
    for key in ['Face','Cornea']:
        ks=b.data.objects[key].data.shape_keys.key_blocks
        ks['Smile'].value=.26 if name=='Lin' else 0
        ks['Blink'].value=.087 if name=='Lin' else 0
        if name=='Lin':ks['PressLips'].value=.91
        if key=='Cornea':
            ks['LookLeft' if view['matrix'][0][3]<0 else 'LookRight'].value=1. if name=='Lin' else .72
    # Broad sky on the face, a warm kicker on the hair in 30. The child's
    # indoor light comes from a larger, higher window in 26.
    sky=b.data.objects['Silk']
    sky.data.size=2.35 if name=='Lin' else 1.83
    sky.data.energy=52 if name=='Lin' else 63
    edge=b.data.objects['Edge'].data
    edge.color=(1.,.61,.27) if name=='Lin' else (.79,.89,1.)
    edge.energy=38 if name=='Lin' else 13
    edge.size=.68 if name=='Lin' else 1.2
    b.data.objects['Bounce'].data.energy=37 if name=='Lin' else 24
    sc.render.resolution_percentage=80;sc.cycles.samples=24
    sc.render.filepath=str(root/'Reports/Portrait26/studio'/(name+'Match.png'))
    if os.environ.get('PORTRAIT_METAL'):sc.cycles.device='GPU'
    b.ops.render.render(write_still=True)
    # Identical camera, rig and expression. Keep this separate so the
    # comparison page can switch lighting without moving the projection.
    b.data.objects['Floor'].data.energy=4.6 if name=='Lin' else 3.1
    sky.data.color=(.95,.98,1.)
    sky.data.energy=58 if name=='Lin' else 77
    sky.data.size=2.07 if name=='Lin' else 1.64
    b.data.objects['Bounce'].data.energy=27 if name=='Lin' else 23
    sc.view_settings.look='AgX - Medium Low Contrast' if name=='Lin' else 'AgX - Base Contrast'
    sc.view_settings.exposure=-.52 if name=='Lin' else -.45
    alt=root/'Reports/Portrait26/lighting'
    alt.mkdir(exist_ok=True)
    sc.render.filepath=str(alt/(name+'Match.png'))
    b.ops.render.render(write_still=True)
