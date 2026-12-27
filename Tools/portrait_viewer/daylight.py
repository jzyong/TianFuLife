"""Render a second look at the portrait masters under a three-dimensional window."""
import bpy as b,os,math,random
from mathutils import Vector as V
from pathlib import Path
root=Path.cwd()
draft=os.getenv('DRAFT')
out=root/'.cache/daylight' if draft else root/'Reports/Portrait26/lighting'
out.mkdir(exist_ok=True,parents=True)
def point(obj,at):
    obj.rotation_euler=(V(at)-obj.location).to_track_quat('-Z','Y').to_euler()
def lamp(name,loc,w,h,color,energy):
    data=b.data.lights.new(name,'AREA')
    data.shape='RECTANGLE';data.size=w;data.size_y=h;data.energy=energy;data.color=color
    obj=b.data.objects.new(name,data)
    sc.collection.objects.link(obj);obj.location=loc;point(obj,aim)
def material(name,rgb,power):
    m=b.data.materials.new(name);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=(*rgb,1)
    p.inputs['Emission Color'].default_value=(*rgb,1)
    p.inputs['Emission Strength'].default_value=power
    return m
def block(loc,size,mat):
    b.ops.mesh.primitive_cube_add(size=1,location=loc)
    obj=b.context.object;obj.scale=size;obj.data.materials.append(mat)
if os.getenv('PORTRAIT_METAL'):
    prefs=b.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type='METAL';prefs.refresh_devices()
    for d in prefs.devices:d.use=d.type=='METAL'
for n in ('Lin','Xiao'):
    b.ops.wm.open_mainfile(filepath=str(root/'ArtSource/PortraitMasters'/(n+'.blend')))
    sc=b.context.scene
    rng=random.Random(271)
    kid=n=='Xiao'
    for obj in list(sc.objects):
        if obj.type=='LIGHT' or obj.name.startswith('Cove'):b.data.objects.remove(obj,do_unlink=True)
    for obj in ('Face','Cornea'):
        keys=sc.objects[obj].data.shape_keys.key_blocks
        keys['Smile'].value=.051 if kid else .39
        keys['Blink'].value=.051 if kid else .109
        if 'PressLips' in keys:keys['PressLips'].value=.71
        if obj=='Cornea':
            keys['LookLeft' if kid else 'LookRight'].value=.31 if kid else .42
    h=.491 if kid else .673
    aim=(0,.05,h)
    sc.world.color=(.093,.12,.16)
    lamp('Window',(.91,.84,h+.74),.95,1.76,(1.,.956,.895),49)
    lamp('Lintel',(.81,.65,h+1.56),.97,.29,(.94,.97,1),11)
    lamp('Plaster',(-.88,1.,h+.19),1.25,1.9,(.8,.896,1.),16)
    lamp('Afternoon',(-.62,-.73,h+.71),.48,.95,(1,.75,.49),45)
    lamp('Wood',(.02,.49,h-.43),.94,.42,(1,.745,.51),2.2)
    sky=material('Sky',(.86,.95,1),3.1)
    plaster=material('Wall',(.449,.371,.27),.27)
    oak=material('Oak',(.097,.054,.024),.12)
    slat=material('Pale wood',(.47,.37,.26),.27)
    block((0,-3.1,h),(6,.1,6),sky)
    block((.4,-1.6,h),(1,.12,4),plaster)
    for x in (-.087,-.61,.79):block((x,-1.54,h),(.055,.184,4),oak)
    for x in (.09,.37,.58):block((x,-1.52,h),(.036,.13,4),slat)
    block((0,-1.46,h-.36),(3,.35,.082),oak)
    # Foliage on the other side of the glazing. Stems, petioles and
    # folded leaves are geometry so defocus follows distance naturally.
    def geometry(label,vertices,faces,mat):
        mesh=b.data.meshes.new(label)
        mesh.from_pydata(vertices,[],faces)
        obj=b.data.objects.new(label,mesh)
        mesh.materials.append(mat)
        sc.collection.objects.link(obj)
    def limb(a,c,r):
        vec=c-a
        rotate=vec.to_track_quat('Z','Y')
        v=[p+rotate@V((r*math.cos(k*math.pi/4),r*math.sin(k*math.pi/4),0))
           for p in (a,c) for k in range(8)]
        geometry('Stem',v,[(j,(j+1)%8,(j+1)%8+8,j+8) for j in range(8)],oak)
    leaves=[material('Olive',c,e) for c,e in [((.136,.158,.048),.7),
               ((.22,.258,.109),1.1),((.11,.16,.09),.52),((.25,.29,.096),1.93)]]
    for ix in range(3):
        start=V((-.85,-2.64,h+.97))
        mid=V((-.59,-2.44,h+.56-ix*.28))
        tip=V((-.06,-2.03,h+.44-ix*.355))
        limb(start,mid,.019)
        limb(mid,tip,.0095)
        for j in range(11):
            p=mid.lerp(tip,(j+.5)/11)
            angle=rng.uniform(.29,1.8)*(-1 if j%2 else 1)
            axis=V((math.cos(angle),rng.uniform(-.58,.52),math.sin(angle))).normalized()
            cross=axis.cross(V((0,1,0))).normalized()
            a=p+axis*.042
            limb(p,a,.0035)
            vertices=[]
            length=rng.uniform(.083,.178)
            for i in range(9):
                t=i/8
                center=a+t*length*axis+V((0,.02*math.sin(t*math.pi),-.059*t*t))
                width=.312*length*math.sin(t*math.pi)
                vertices.extend((center-cross*width,center+V((0,.21*width,0)),center+cross*width))
            geometry('Lanceolate',vertices,[(k,k+1,k+4,k+3) for k in range(24) if k%3!=2],rng.choice(leaves))
    sc.camera=sc.objects['Portrait'];cam=sc.camera
    cam.location=(-.179 if kid else .25,1.035,h+.051 if kid else h+.068)
    point(cam,(0,.031,h-.014))
    cam.data.lens=103 if kid else 93
    cam.data.dof.use_dof=True;cam.data.dof.focus_distance=(cam.location-V(aim)).length-.012
    cam.data.dof.aperture_fstop=4.8;cam.data.dof.aperture_blades=9
    sc.render.resolution_x=1260;sc.render.resolution_y=1440
    sc.render.resolution_percentage=42 if draft else 100
    sc.cycles.samples=8 if draft else 28;sc.cycles.use_denoising=True
    if os.getenv('PORTRAIT_METAL'):sc.cycles.device='GPU'
    sc.view_settings.look='AgX - Medium High Contrast';sc.view_settings.exposure=-.74
    sc.render.filepath=str(out/(n+'Window.png'))
    b.ops.render.render(write_still=True)
