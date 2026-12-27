"""Editable Cycles groom derived from the same local guide paths as the game cards."""
import bpy as b
import numpy as np

def plant(paths,kid,rig):
    rng=np.random.default_rng(152 if kid else 521)
    rngs={}
    for path,width in paths:rngs.setdefault(len(path),[]).append((path,width))
    lengths=[];points=[];widths=[]
    for n,rows in rngs.items():
        c=np.asarray([p for p,w in rows],float)
        spread=np.asarray([w for p,w in rows])[:,None,None]
        copies=9 if n<16 else 19
        u=np.linspace(0,1,n)[None,:,None]
        fade=np.sin(u*np.pi)
        tangent=np.gradient(c,axis=1)
        tangent/=np.maximum(1e-5,np.linalg.norm(tangent,axis=2,keepdims=True))
        for layer in range(copies):
            offset=rng.normal(0,.78,(len(rows),1,3))
            wave=rng.normal(0,1.,(len(rows),1,3))*np.sin(6*u+rng.uniform(0,6.28,(len(rows),1,1)))
            v=offset*(spread*1.8+.33)+wave*fade*(.47 if layer>0 else 1.75)
            v-=tangent*(v*tangent).sum(axis=2,keepdims=True)
            v+=rng.normal(0,.065,c.shape)*fade
            co=(c+v)*.001
            lengths.extend([n]*len(rows))
            points.append(co.reshape(-1,3))
            diameter=rng.uniform(.000033,.000064,(len(rows),1,1))
            # Narrow the fine wisps and fringe where they meet the forehead.
            taper=np.where(spread<.18,.16+.41*np.sin(u*np.pi),.94-.91*u**2.7)
            taper=np.where(spread<.088,taper*(.28+.52*np.sin(u*np.pi)),taper)
            if kid:taper*=np.clip(spread/.021,.18,1.)
            widths.append((diameter*taper).ravel())
    data=b.data.hair_curves.new('Crown · guides and fibres')
    data.add_curves(lengths)
    data.position_data.foreach_set('vector',np.concatenate(points).astype('f').ravel())
    radius=data.attributes.get('radius') or data.attributes.new('radius','FLOAT','POINT')
    radius.data.foreach_set('value',np.concatenate(widths).astype('f'))
    obj=b.data.objects.new('Groom · Xiao' if kid else 'Groom · Lin',data)
    b.context.collection.objects.link(obj)
    if rig:
        b.context.view_layer.update()
        obj.parent=rig;obj.parent_type='BONE';obj.parent_bone='Head'
        obj.matrix_parent_inverse=(rig.matrix_world@rig.pose.bones['Head'].matrix).inverted()
        obj.location.z=-rig.data.bones['Head'].length
        b.context.view_layer.update()
        # Keep rest-space positions exact with Blender's implicit bone-tail offset.
        from mathutils import Matrix
        obj.matrix_world=Matrix.Identity(4)
        b.context.view_layer.update()
        assert obj.matrix_world.translation.length<.00001
    m=b.data.materials.new('Natural black' if kid else 'Chestnut black')
    m.use_nodes=True;m.diffuse_color=(.018,.012,.009,1)
    t=m.node_tree;hair=t.nodes.new('ShaderNodeBsdfHairPrincipled')
    hair.parametrization='MELANIN'
    hair.inputs['Melanin'].default_value=.695 if kid else .57
    hair.inputs['Melanin Redness'].default_value=.025 if kid else .19
    hair.inputs['Roughness'].default_value=.435 if kid else .382
    hair.inputs['Random Color'].default_value=.153
    hair.inputs['Random Roughness'].default_value=.21
    t.links.new(hair.outputs[0],t.nodes.get('Material Output').inputs['Surface'])
    # Per-fibre pigment. The sparse outer hairs catch more skylight than
    # the enclosed mass. Root and tip shading stay attached in animation.
    info=t.nodes.new('ShaderNodeHairInfo')
    pigment=t.nodes.new('ShaderNodeMapRange')
    pigment.inputs[3].default_value=.57 if kid else .51
    pigment.inputs[4].default_value=.861 if kid else .858
    t.links.new(info.outputs['Random'],pigment.inputs[0])
    t.links.new(pigment.outputs[0],hair.inputs['Melanin'])
    # Fine clipped tips are less opaque than the tied lengths.
    weight=t.nodes.new('ShaderNodeMapRange')
    weight.inputs[1].default_value=.46
    weight.inputs[2].default_value=1.
    weight.inputs[3].default_value=1.
    weight.inputs[4].default_value=.45 if kid else .63
    t.links.new(info.outputs['Intercept'],weight.inputs[0])
    fade=t.nodes.new('ShaderNodeMixShader')
    clear=t.nodes.new('ShaderNodeBsdfTransparent')
    t.links.new(weight.outputs[0],fade.inputs[0])
    t.links.new(clear.outputs[0],fade.inputs[1])
    t.links.new(hair.outputs[0],fade.inputs[2])
    t.links.new(fade.outputs[0],t.nodes.get('Material Output').inputs['Surface'])
    data.materials.append(m)
    print('GROOM',len(lengths),'fibres',len(data.points),'points',flush=True)
    return obj
