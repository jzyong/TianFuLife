col=B.data.collections.new('Studio');sc.collection.children.link(col)
def item(data,name,pos,aim):
    o=B.data.objects.new(name,data);col.objects.link(o);o.location=pos;o.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
    return o
for label,pos,aim,f in [('Front',(-6.96,-7.44,2.07),(1.187,0,.825),72),('Side',(1.39,7,1.674),(1.39,0,.842),65),('Back',(8.57,6.2,1.88),(1.57,0,.84),64),('Head',(-8,0,1.12),(-.45,0,.84),86),('Rear',(9.5,0,1.11),(3,0,.87),68),('Cockpit',(1.533,.01,1.244),(.43,0,.94),15.5),('Wheel',(-.9,2.95,.59),(0,.88,.423),52),('Lamps',(-2.92,1.92,1.27),(-.69,.48,.716),68),('High',(-5.09,5.72,5.13),(1.16,0,.812),52)]:
    cam=B.data.cameras.new(label);cam.lens=f;cam.clip_start=.015
    if label=='Side':cam.type='ORTHO';cam.ortho_scale=5.37
    item(cam,label,pos,aim)
sc.camera=B.data.objects['Front']
sc.render.engine='CYCLES';sc.cycles.samples=96;sc.cycles.use_denoising=True;sc.cycles.max_bounces=6
sc.cycles.sample_clamp_indirect=5
sc.render.resolution_x=3840;sc.render.resolution_y=2160;sc.render.resolution_percentage=100
sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
world=B.data.worlds.new('Northlight');world.use_nodes=True;sc.world=world
bg=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND')
bg.inputs[0].default_value=(.23,.29,.4,1);bg.inputs[1].default_value=.38
def softbox(name,pos,aim,w,h,power,tint=(1,1,1)):
    d=B.data.lights.new(name,'AREA');d.shape='RECTANGLE';d.size=w;d.size_y=h;d.energy=power;d.color=tint
    return item(d,name,pos,aim)
softbox('Main silk',(-1.2,2.8,6),(1,0,.6),5,2.6,450,(1,.973,.92)).visible_glossy=False
softbox('Rake',(3,-4,3.2),(1,0,.9),5.5,.64,410,(.8,.89,1))
softbox('Reveal',(-3.9,-3.2,3.7),(0,0,1),4,.73,290)
softbox('Long',(4.3,4.1,2.8),(1,0,1),5,.6,280,(.79,.9,1))
softbox('Ceiling',(1,0,6),(1,0,0),3,6,315)
softbox('Rear silk',(6.8,-.3,3.1),(3,0,1),3,1.7,245)
softbox('Cyclorama',(3,4,3.8),(7,7,0),6,4,1080,(.62,.74,1)).visible_glossy=False
softbox('Fill',(-5,1,1.8),(-.6,0,.6),4,1.2,165)
floor=material('Slate','323944',.15,.325,.02,grain=220)
B.ops.mesh.primitive_plane_add(size=1400,location=(0,0,-.0001));o=B.context.object;o.name='Slate'
sc.collection.objects.unlink(o);col.objects.link(o);o.data.materials.append(floor)
run('sweep.py')
for o in col.objects:o.hide_set(True)
B.ops.object.select_all(action='DESELECT');B.context.view_layer.objects.active=None
for screen in B.data.screens:
    for ar in screen.areas:
        if ar.type=='VIEW_3D':
            sp=ar.spaces.active;sp.overlay.show_overlays=False;sp.shading.color_type='MATERIAL';sp.shading.show_cavity=True
            sp.region_3d.view_location=(1.385,0,.84);sp.region_3d.view_distance=6.45;sp.region_3d.view_rotation=sc.camera.rotation_euler.to_quaternion()
sc.view_settings.exposure=-.15
sc.render.filepath='//views/Front.png'
B.ops.wm.save_as_mainfile(filepath=str(root/'SUV.blend'),compress=True)
if os.getenv('VIEWS'):run('render.py')
