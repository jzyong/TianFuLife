"""Seed an editable fruit library once. Market builds only read this .blend."""
from math import cos, sin, pi
from pathlib import Path
import bpy
from mathutils import Euler, Vector

library = Path("ArtSource/XiaomanFruit.blend").resolve()
maps = Path("Project/Assets/Resources/Surfaces").resolve()
names = ("Apple", "Pear", "Mandarin")
profiles = (
    [(.12,-.74),(.33,-.83),(.57,-.79),(.75,-.65),(.88,-.43),(.978,-.13),
     (1,.18),(.948,.46),(.82,.685),(.64,.817),(.48,.85),(.29,.814),(.16,.735),(.06,.61)],
    [(.15,-1),(.44,-.97),(.69,-.83),(.87,-.61),(.95,-.36),(.93,-.12),(.85,.14),
     (.69,.4),(.54,.63),(.45,.91),(.36,1.09),(.25,1.17),(.12,1.18),(.06,1.14)],
    [(.1,-.72),(.29,-.765),(.55,-.715),(.735,-.61),(.89,-.46),(.98,-.25),
     (1,.01),(.955,.28),(.834,.516),(.68,.64),(.49,.72),(.32,.744),(.16,.706),(.06,.67)]
)


def master(kind, detail, material):
    # Unit radii. Ring UVs follow the shoulders into the recessed stem socket.
    vertices, faces, tex = [], [], []
    def add(indices, coords):
        faces.append(indices)
        tex.extend(coords)
    def loop(n, start, u0, u1, v0, v1):
        for j in range(n):
            a=start+j
            b=start+(j+1)%n
            left=u0+(u1-u0)*j/n
            right=u0+(u1-u0)*(j+1)/n
            add((a,b,b+n,a+n),[(left,v0),(right,v0),(right,v1),(left,v1)])
    def cap(start, n, v, flip=False):
        indices=list(range(start,start+n))
        if flip: indices.reverse()
        add(indices,[(.24+.009*cos(i*2*pi/n),v+.005*sin(i*2*pi/n)) for i in indices])
    profile=profiles[kind]
    n=20 if detail else 10
    steps=range(len(profile)) if detail else (0,2,4,6,8,10,12,13)
    last=None
    for ring,i in enumerate(steps):
        rad,z=profile[i]
        for j in range(n):
            angle=2*pi*j/n
            lobe=cos(5*angle+.24*z)
            r=rad*(1+(.021 if kind==0 else .012)*lobe*(.25+abs(z)))
            vertices.append((cos(angle)*r+.034*z*z,sin(angle)*r,z+.028*lobe*abs(z)*rad))
        v=(320*kind+12+296*i/(len(profile)-1))/1024
        if not ring:cap(0,n,v,True)
        else:loop(n,(ring-1)*n,0,1,last,v)
        last=v
    cap(len(vertices)-n,n,last)
    if detail:
        start=len(vertices)
        for ring,(dx,dz,r) in enumerate(((0,-.065,.065),(.018,.14,.042),(.106,.39,.049))):
            for j in range(6):
                a=2*pi*j/6
                vertices.append((.025+dx+r*cos(a),r*sin(a),profile[-1][1]+dz))
            if ring:loop(6,start+(ring-1)*6,.10,.36,.95,.98)
        cap(start,6,.96,True)
        cap(start+12,6,.96)
    name=names[kind]+('Crown' if detail else 'Base')
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    mesh.materials.append(material)
    for f in mesh.polygons:f.use_smooth=True
    uv=mesh.uv_layers.new(name='UVMap')
    for t,point in zip(uv.data,tex):t.uv=point
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    obj.location=(kind*2.5,0 if detail else 3,1.1)


def seed():
    if library.exists():raise FileExistsError('Keep the edited fruit masters. Move them before re-seeding.')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m=bpy.data.materials.new('mfffffforchard')
    m.use_nodes=True
    tree=m.node_tree
    shader=tree.nodes.get('Principled BSDF')
    for name,y in (('Fruit',360),('Normal',0),('Mask',-320)):
        t=tree.nodes.new('ShaderNodeTexImage')
        t.image=bpy.data.images.load(str(maps/('Xiaoman'+name+'.png')))
        t.location=(-980,y)
        if name!='Fruit':t.image.colorspace_settings.name='Non-Color'
        if name=='Fruit':tree.links.new(t.outputs['Color'],shader.inputs['Base Color'])
        elif name=='Normal':
            normal=tree.nodes.new('ShaderNodeNormalMap')
            normal.location=(-500,0)
            tree.links.new(t.outputs['Color'],normal.inputs['Color'])
            tree.links.new(normal.outputs[0],shader.inputs['Normal'])
        else:
            invert=tree.nodes.new('ShaderNodeMath')
            invert.operation='SUBTRACT'
            invert.inputs[0].default_value=1
            invert.location=(-500,-300)
            tree.links.new(t.outputs['Alpha'],invert.inputs[1])
            tree.links.new(invert.outputs[0],shader.inputs['Roughness'])
    for k in range(3):
        for detail in (False,True):master(k,detail,m)
    bpy.ops.wm.save_as_mainfile(filepath=str(library),relative_remap=True)


class Harvest:
    """Reuse master geometry without creating a Blender object per apple."""
    def __init__(self):
        self.groups={}
        self.masters={}
        with bpy.data.libraries.load(str(library),link=False) as (src,dst):
            dst.meshes=[name+part for name in names for part in ('Base','Crown')]
        for obj in dst.meshes:
            self.material=obj.materials[0]
            self.masters[obj.name]=([v.co.copy() for v in obj.vertices],
                                    [tuple(p.vertices) for p in obj.polygons],
                                    [tuple(t.uv) for t in obj.uv_layers.active.data])

    def place(self,group,kind,position,r,detail,rng,leaf=False):
        vertices,faces,tex=self.groups.setdefault(group,([],[],[]))
        points,polys,uv=self.masters[names[kind]+('Crown' if detail else 'Base')]
        first=len(vertices)
        roll=.41 if kind==1 else .29
        rot=Euler((rng.uniform(-roll,roll),rng.uniform(-roll,roll),rng.random()*2*pi)).to_matrix()
        origin=Vector(position)
        vertices.extend(origin+rot@(p*r) for p in points)
        faces.extend(tuple(first+i for i in face) for face in polys)
        tex.extend(uv)
        if leaf:
            # Arched leaf with folded midrib and a paper-thin back face.
            z=profiles[kind][-1][1]+.24
            # Distinct front/back vertices prevent coincident winding from
            # cancelling the smooth normals on the central ridge.
            for back in (False,True):
                start=len(vertices)
                for i in range(6):
                    t=i/5
                    for side in (-1,0,1):
                        p=Vector((.04-1.04*t,.25*side*sin(pi*t)+.075*t,
                                  z+.14*sin(t*pi)-.16*t-.068*abs(side)*sin(pi*t)-.01*back))
                        vertices.append(origin+rot@(p*r))
                for i in range(5):
                    for j in range(2):
                        a=i*3+j
                        ids=[q for q in (a,a+1,a+4,a+3) if q not in (0,2,15,17)]
                        if back:ids.reverse()
                        faces.append(tuple(start+q for q in ids))
                        tex.extend((.55+.075*(q//3),.969+.019*(q%3-1)) for q in ids)

    def finish(self,art):
        for group,(vertices,faces,tex) in self.groups.items():
            m=bpy.data.meshes.new(group)
            m.from_pydata(vertices,[],faces)
            m.materials.append(self.material)
            for f in m.polygons:f.use_smooth=True
            uv=m.uv_layers.new(name='UVMap')
            uv.data.foreach_set('uv',[v for pair in tex for v in pair])
            o=bpy.data.objects.new(group,m)
            bpy.context.collection.objects.link(o)
            art.pieces.append((o,group))


if __name__=='__main__':seed()
