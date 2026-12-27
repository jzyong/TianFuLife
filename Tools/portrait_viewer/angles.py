"""Re-render the unmodified masters in the reference cameras using only their facial controls."""
from pathlib import Path
from mathutils import Matrix
import bpy as b,json,os
root=Path.cwd()
if os.environ.get('PORTRAIT_METAL'):
    pref=b.context.preferences.addons['cycles'].preferences
    pref.compute_device_type='METAL';pref.refresh_devices()
    for d in pref.devices:d.use=d.type=='METAL'
for name in ('Lin','Xiao'):
    b.ops.wm.open_mainfile(filepath=str(root/'ArtSource/PortraitMasters'/(name+'.blend')))
    sc=b.context.scene;sc.camera=sc.objects['Portrait']
    sc.render.resolution_percentage=52;sc.cycles.samples=12
    sc.render.use_persistent_data=False
    if os.environ.get('PORTRAIT_METAL'):sc.cycles.device='GPU'
    sc.objects['Edge'].data.energy=11 if name=='Xiao' else 53
    sc.objects['Silk'].data.size=1.95
    sc.objects['Bounce'].data.energy=29
    sc.view_settings.exposure=-1 if name=='Xiao' else -.66
    for track in json.loads((root/'Private/Angles27.json').read_text()):
        if track['name']!=name:continue
        time=track['time']
        if os.getenv('PORTRAIT_TIMES') and str(time) not in os.environ['PORTRAIT_TIMES'].split(','):continue
        sc.camera.matrix_world=Matrix(track['matrix'])
        sc.camera.data.lens=track['lens']
        for key in ('Face','Cornea'):
            keys=sc.objects[key].data.shape_keys.key_blocks
            keys['Smile'].value=track['smile']
            lids=max(track['blink'],.24*track['down'])
            keys['Blink'].value=lids
            if 'PartLips' in keys:keys['PartLips'].value=track['part']
            if key=='Cornea':
                keys['LookDown'].value=track['down']*(1-lids)
                gaze={0:-1.,111:.35,140:-.14,321:0.,331:-.22,336:-.13,15.05:-.39,214.55:.37,390.25:-.17}[time]
                keys['LookLeft'].value=max(0,-gaze)
                keys['LookRight'].value=max(0,gaze)
        sc.render.filepath=str(root/'Reports/Portrait26/studio'/f'{name}View{time}.png')
        b.ops.render.render(write_still=True)

# At 03:17.23 the opposite eye is occluded. Keep this profile camera
# independent of the intercanthal fit used by the other eight shots.
# Estimated from the visible ear, near eye, nose and jaw in the crop
# (85,135)-(225,285), expressed in the Xiao master coordinate system.
if not os.getenv('PORTRAIT_TIMES') or '197.23' in os.environ['PORTRAIT_TIMES'].split(','):
    assert name=='Xiao'
    sc.camera.matrix_world=Matrix([
        [-0.404327203, -0.1525825483, 0.9017971384, 0.7632771113],
        [0.9144756936, -0.0502710094, 0.4015059544, 0.3531490521],
        [-0.0159285493, 0.9870113432, 0.1598589683, 0.6154061449],
        [0.0, 0.0, 0.0, 1.0]])
    sc.camera.data.lens=137.28431
    sc.render.resolution_x=1120
    sc.render.resolution_y=1200
    sc.render.resolution_percentage=100
    sc.cycles.samples=24
    sc.objects['Edge'].data.energy=6
    sc.objects['Bounce'].data.energy=19
    sc.objects['Silk'].data.size=2.2
    for key in ('Face','Cornea'):
        keys=sc.objects[key].data.shape_keys.key_blocks
        for k in list(keys)[1:]:
            k.value={'Blink':.07,'PartLips':1.,'LookLeft':.55}.get(k.name,0.)
    sc.render.filepath=str(root/'Reports/Portrait26/studio/XiaoView197.23.png')
    b.ops.render.render(write_still=True)
