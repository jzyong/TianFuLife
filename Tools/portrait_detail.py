"""Offline shading, cloth print baking and studio lighting for the new captures."""
import bpy as b
from math import pi,sin,cos
from mathutils import Vector as V
def knit(m):
    t=m.node_tree;p=t.nodes.get('Principled BSDF')
    p.inputs['Roughness'].default_value=.71
    p.inputs['Sheen Weight'].default_value=.23
    c=t.nodes.new('ShaderNodeTexCoord')
    n=t.nodes.new('ShaderNodeTexNoise');n.inputs['Scale'].default_value=710
    n.inputs['Detail'].default_value=2
    bump=t.nodes.new('ShaderNodeBump');bump.inputs['Distance'].default_value=.00011
    bump.inputs['Strength'].default_value=.24
    t.links.new(c.outputs['Object'],n.inputs[0]);t.links.new(n.outputs[0],bump.inputs['Height'])
    cross=t.nodes.new('ShaderNodeMixRGB');cross.blend_type='MULTIPLY';cross.inputs[0].default_value=.74
    for i,axis in enumerate(['X','Z']):
        weave=t.nodes.new('ShaderNodeTexWave')
        weave.bands_direction=axis;weave.inputs['Scale'].default_value=436 if not i else 568
        weave.inputs['Distortion'].default_value=.47
        t.links.new(c.outputs['Object'],weave.inputs[0]);t.links.new(weave.outputs[0],cross.inputs[i+1])
    w=t.nodes.new('ShaderNodeBump');w.inputs['Distance'].default_value=.00013;w.inputs['Strength'].default_value=.26
    t.links.new(cross.outputs[0],w.inputs['Height']);t.links.new(bump.outputs[0],w.inputs['Normal'])
    t.links.new(w.outputs[0],p.inputs['Normal'])

def jersey(a,shirt):
    # Bake the supplied print in the shirt's own UV space. Only the small fabric
    # rectangle is sampled. The camera image never becomes a game dependency.
    m=a.mat(shirt);knit(m)
    tree=m.node_tree;p=tree.nodes.get('Principled BSDF')
    img=b.data.images.load(str(a.ROOT/'Private/21.jpg'))
    tex=tree.nodes.new('ShaderNodeTexImage');tex.image=img
    uv=tree.nodes.new('ShaderNodeTexCoord')
    sep=tree.nodes.new('ShaderNodeSeparateXYZ');tree.links.new(uv.outputs['UV'],sep.inputs[0])
    def op(mode,u,v):
        n=tree.nodes.new('ShaderNodeMath');n.operation=mode
        for i,val in enumerate([u,v]):
            if isinstance(val,(float,int)):n.inputs[i].default_value=val
            else:tree.links.new(val,n.inputs[i])
        return n.outputs[0]
    vec=tree.nodes.new('ShaderNodeCombineXYZ')
    for i,(k,t) in enumerate([(.346,.382),(.242,.092)]):
        tree.links.new(op('ADD',op('MULTIPLY',sep.outputs[i],k),t),vec.inputs[i])
    tree.links.new(vec.outputs[0],tex.inputs[0])
    rim=[op('ABSOLUTE',op('SUBTRACT',v,.5),0.) for v in sep.outputs[:2]]
    w=op('MULTIPLY',op('SUBTRACT',.489,op('MAXIMUM',*rim)),17.)
    mix=tree.nodes.new('ShaderNodeMixRGB');mix.inputs[1].default_value=m.diffuse_color
    tree.links.new(w,mix.inputs[0]);tree.links.new(tex.outputs[0],mix.inputs[2])
    emit=tree.nodes.new('ShaderNodeEmission');out=tree.nodes.get('Material Output')
    tree.links.new(mix.outputs[0],emit.inputs[0]);tree.links.new(emit.outputs[0],out.inputs[0])
    b.ops.mesh.primitive_plane_add(size=1,location=(0,0,3))
    plane=b.context.object;plane.data.materials.append(m)
    atlas=b.data.images.new('JerseyPrint',1024,1024)
    dst=tree.nodes.new('ShaderNodeTexImage');dst.image=atlas;tree.nodes.active=dst
    b.ops.object.bake(type='EMIT',margin=1)
    atlas.filepath_raw=str(a.res/'JerseyPrint.png');atlas.file_format='PNG';atlas.save();atlas.pack()
    b.data.objects.remove(plane,do_unlink=True);b.data.images.remove(img)
    for n in [tex,vec,sep,uv,emit,mix]+[n for n in tree.nodes if n.type=='MATH']:tree.nodes.remove(n)
    dst.extension='EXTEND'
    tree.links.new(dst.outputs[0],p.inputs['Base Color']);tree.links.new(p.outputs[0],out.inputs[0])

def studio(name,out,objects,arm):
    """Editable full-size masters, packed materials and calibrated lookdev cameras."""
    path=out/'PortraitMasters';path.mkdir(exist_ok=True)
    scene=b.context.scene
    s=.735 if name=='Xiao' else 1
    for key in ('FarHead','FarFace','FarGarment'):
        b.data.objects.remove(objects.pop(key),do_unlink=True)
    for obj in list(scene.objects):
        if obj.type=='EMPTY':obj.hide_set(True)
    for key in ('Face','Jacket' if name=='Lin' else 'Jersey','Spine','Thigh.L','Thigh.R','Arm.L','Arm.R','Forearm.L','Forearm.R','Shoe.L','Shoe.R'):
        obj=objects[key]
        m=obj.modifiers.new('Fine surface','SUBSURF')
        m.levels=1;m.render_levels=1
        m.uv_smooth='PRESERVE_BOUNDARIES'
        if key=='Face':m.use_custom_normals=True
    setcol=b.data.collections.new("Studio");scene.collection.children.link(setcol)
    def point(o,xyz,tgt):
        o.location=xyz;o.rotation_euler=(V(tgt)-V(xyz)).to_track_quat('-Z','Y').to_euler()
        setcol.objects.link(o);o.hide_set(True)
    def lamp(label,xyz,color,watts,size):
        l=b.data.lights.new(label,'AREA');l.energy=watts;l.color=color;l.shape='DISK';l.size=size
        point(b.data.objects.new(label,l),xyz,(0,0,.55*s))
    lamp('Silk',(1.26,.88,1.68),(1,.93,.86),63,1.35)
    lamp('Bounce',(-1.15,.86,.84),(.85,.9,1),25,1.52)
    lamp('Edge',(-.48,-.68,1.2),(1,.86,.71),29,.86)
    lamp('Floor',(.65,.83,-.48),(1,.91,.83),15,1.16)
    scene.world=b.data.worlds.new('Slate');scene.world.color=(.048,.063,.09)
    # Cyclorama with a quarter-circle transition.
    v=[];f=[]
    for i,(y,z) in enumerate([(3,-.872*s),(-.57,-.872*s)]+[(-.57-.52*sin(t),-.872*s+.52*(1-cos(t))) for t in [k*pi/32 for k in range(1,17)]]+[(-1.09,5)]):
        v.extend([(-5,y,z),(5,y,z)])
        if i:f.append((2*i-2,2*i,2*i+1,2*i-1))
    me=b.data.meshes.new('Cove');me.from_pydata(v,[],f)
    for poly in me.polygons:poly.use_smooth=True
    bg=b.data.objects.new('Cove',me);setcol.objects.link(bg)
    m=b.data.materials.new('Mineral blue');m.diffuse_color=(.08,.114,.156,1)
    m.use_nodes=True;m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.053,.083,.123,1)
    me.materials.append(m);bg.hide_set(True)
    # Keep the side portrait in the same cyclorama as the front views.
    wall=bg.copy();wall.data=bg.data.copy();setcol.objects.link(wall)
    wall.rotation_euler.z=pi/2;wall.location.z=-.005;wall.hide_set(True);wall.visible_shadow=False;wall.visible_diffuse=False
    scene.view_settings.exposure=-.62
    for label,offset,h,lens in [('Full',(.53,3.6,.16),-.015,65),('Profile',(-1,0,0),.64,72),('ThreeQuarter',(.707107,.707107,0),.64,72),('Portrait',(0,1,0),.64,72)]:
        data=b.data.cameras.new(label);data.lens=lens;data.clip_start=.01
        cam=b.data.objects.new(label,data)
        focal=V((0,0,h*s));point(cam,focal+V(offset)*(s if label=='Full' else (.9 if s<1 else 1)),focal)
        scene.camera=cam
    # A small independent smile in the review scene. Basis remains neutral.
    for key in ('Face','Cornea'):
        ks=objects[key].data.shape_keys.key_blocks
        ks['Smile'].value=.017 if name=='Xiao' else .41
        ks['Blink'].value=(.208 if name=='Xiao' else .076)*ks['Smile'].value
    scene.render.resolution_x=1200;scene.render.resolution_y=1500;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG';scene.cycles.samples=48
    scene.cycles.use_denoising=True;scene.cycles.max_bounces=5
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    for screen in b.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                sp=area.spaces.active;sp.overlay.show_overlays=False
                sp.region_3d.view_location=V((0,0,.33*s));sp.region_3d.view_distance=1.7*s
                sp.region_3d.view_rotation=scene.camera.rotation_euler.to_quaternion()
                sp.shading.color_type='TEXTURE'
    target=path/(name+'.blend')
    if target.exists():
        raise FileExistsError('Preserving editable master. Choose a fresh PORTRAIT_STAGE.')
    b.ops.wm.save_as_mainfile(filepath=str(target))

def grain(tree,albedo,coords,child):
    """Break up diffuse colour in millimetre-sized zones before the UV bake."""
    def tint(input,scale,lo,hi,weight):
        noise=tree.nodes.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value=scale
        noise.inputs['Detail'].default_value=3.5
        noise.inputs['Roughness'].default_value=.64
        tree.links.new(coords,noise.inputs[0])
        ramp=tree.nodes.new('ShaderNodeValToRGB')
        l,h=ramp.color_ramp.elements
        l.position=.28;h.position=.73;l.color=(*lo,1);h.color=(*hi,1)
        tree.links.new(noise.outputs[0],ramp.inputs[0])
        mix=tree.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY'
        mix.inputs[0].default_value=weight
        tree.links.new(input,mix.inputs[1]);tree.links.new(ramp.outputs[0],mix.inputs[2])
        return mix.outputs[0]
    albedo=tint(albedo,98,(.88,.71,.65),(1.07,1.09,1.11),.43 if child else .49)
    return tint(albedo,830,(.62,.51,.49),(1.17,1.15,1.13),.18 if child else .24)

def vault_color(tree,base,coord):
    n=tree.nodes;link=tree.links.new
    tint=n.new('ShaderNodeMixRGB')
    tint.inputs[1].default_value=(base[0]*.927,base[1]*.83,base[2]*.84,1)
    tint.inputs[2].default_value=(base[0]*1.073,base[1]*1.17,base[2]*1.16,1)
    field=n.new('ShaderNodeTexNoise')
    field.inputs['Scale'].default_value=63;field.inputs['Detail'].default_value=2.3
    link(coord,field.inputs[0]);link(field.outputs[0],tint.inputs[0])
    return tint.outputs[0]

def complexion(material,child,face=False):
    """Local specular response, pore cavities and softened secondary reflections."""
    tree=material.node_tree;n=tree.nodes;link=tree.links.new
    p=n.get('Principled BSDF')
    scatter=.397 if child else .321
    p.inputs['Subsurface Scale'].default_value=.00187
    p.inputs['Subsurface Radius'].default_value=(1,.48,.27)
    p.inputs['Specular IOR Level'].default_value=.329
    p.inputs['Coat Weight'].default_value=.037 if child else .043
    p.inputs['Coat Roughness'].default_value=.34
    # Grazing-angle return of fine vellus hair, reduced on the T-zone.
    p.inputs['Sheen Weight'].default_value=.036 if child else .028
    p.inputs['Sheen Roughness'].default_value=.61
    p.inputs['Sheen Tint'].default_value=(.78,.54,.37,1.)
    coord=n.new('ShaderNodeTexCoord').outputs['Object']
    def noise(scale):
        node=n.new('ShaderNodeTexNoise');node.inputs['Scale'].default_value=scale
        node.inputs['Detail'].default_value=2.3
        link(coord,node.inputs[0]);return node.outputs[0]
    def math(op,a,b):
        node=n.new('ShaderNodeMath');node.operation=op
        for i,value in enumerate((a,b)):
            if isinstance(value,(int,float)):node.inputs[i].default_value=value
            else:link(value,node.inputs[i])
        return node.outputs[0]
    # Missing attributes on continuous pieces (neck, hands) evaluate
    # to zero. Only the split boundary has a nonzero attenuation.
    seam=n.new('ShaderNodeAttribute')
    seam.attribute_name='SplitSkin'
    amount=math('MULTIPLY',scatter,math('SUBTRACT',1.,seam.outputs['Fac']))
    link(amount,p.inputs['Subsurface Weight'])
    variation=noise(563)
    rough=math('ADD',.452 if face else .506,math('MULTIPLY',variation,.13))
    if face:
        region=n.new('ShaderNodeAttribute');region.attribute_name='Sebum'
        rough=math('SUBTRACT',rough,region.outputs['Fac'])
    else:
        base=p.inputs['Base Color'].default_value[:]
        link(vault_color(tree,base,coord),p.inputs['Base Color'])
    link(rough,p.inputs['Roughness'])
    pore=n.new('ShaderNodeTexVoronoi');pore.inputs['Scale'].default_value=1950 if child else 1570
    link(coord,pore.inputs[0])
    fine=math('MINIMUM',pore.outputs['Distance'],.34)
    height=math('ADD',math('MULTIPLY',fine,.78),math('MULTIPLY',noise(2380),.51))
    b1=n.new('ShaderNodeBump');b1.inputs['Distance'].default_value=.000085
    b1.inputs['Strength'].default_value=.199 if child else .253
    link(height,b1.inputs['Height']);link(b1.outputs[0],p.inputs['Normal'])
    link(b1.outputs[0],p.inputs['Coat Normal'])
