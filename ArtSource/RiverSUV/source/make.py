"""SUV • millimetre drafting, -X forward, -Y driver, Z up."""
import bpy as B,bmesh,math,os,sys,json
from math import *
from mathutils import Vector as V, Matrix
from pathlib import Path
root=Path(__file__).resolve().parents[1]
B.ops.wm.read_factory_settings(use_empty=True)
sc=B.context.scene
sc.unit_settings.system='METRIC'
B.context.preferences.filepaths.save_version=0
def run(name):exec(compile((root/'source'/name).read_text(),name,'exec'),globals())
mats={}
def material(key,col,m=0,r=.35,c=0,light=0,alpha=1,grain=0):
    ma=B.data.materials.new(key);mats[key]=ma;ma.use_nodes=True
    nt=ma.node_tree;p=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    rgb=tuple((int(col[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
    ma.diffuse_color=rgb[:3]+(alpha,);ma.metallic=m;ma.roughness=r
    for k,v in {'Base Color':rgb,'Metallic':m,'Roughness':r,'Coat Weight':c,'Coat Roughness':.105,'Alpha':alpha,'Emission Color':rgb,'Emission Strength':light}.items():p.inputs[k].default_value=v
    if alpha<1:ma.surface_render_method='DITHERED'
    if grain:
        t=nt.nodes.new('ShaderNodeTexNoise');t.location=(-580,30)
        tc=nt.nodes.new('ShaderNodeTexCoord');tc.location=(-820,30)
        nt.links.new(tc.outputs['Object'],t.inputs['Vector']);t.inputs['Scale'].default_value=grain;t.inputs['Detail'].default_value=2.5
        d=nt.nodes.new('ShaderNodeBump');d.location=(-290,10);d.inputs['Distance'].default_value=.00011;d.inputs['Strength'].default_value=.08 if key=='Alaska' else .34
        nt.links.new(t.outputs['Fac'],d.inputs['Height']);nt.links.new(d.outputs[0],p.inputs['Normal'])
    return ma
P='Alaska';C='Chrome';K='Ceramic';T='TPO';R='Rubber';G='Glass';A='Alloy';M='Titanium';D='Depth';L='DRL';S='Leather'
material(P,'f3f5f7',.24,.235,.62,grain=1080)
material(C,'eef1f4',.98,.117,.22)
material(A,'e3e5e7',.9,.206,.22)
material(M,'69717b',.85,.26,.15)
material(K,'101318',.29,.177,.55)
material(T,'24272c',.08,.42,grain=585)
material(R,'191a1c',.01,.59,grain=460)
material(D,'090a0b',.02,.53)
material(S,'2c2c31',.03,.485,grain=770)
material(G,'192630',.09,.071,.02,alpha=.49)
material('Smoke','111c27',.16,.095,.22,alpha=.67)
material('Sapphire','22334a',.62,.08,.75)
material('Red','970422',.35,.165,.72)
material('Stop','ff1024',.27,.14,.53,2.75)
material('Claret','42091b',.24,.145,.72)
material('Gold','edb747',.66,.215,.51)
material('Blue','1b4584',.36,.19,.32)
material('Dial','77cdff',.21,.22,.3,1.85)
material(L,'dbefff',.05,.16,.26,4.8)

material('Stitch','a9a19a',0,.55)
material('Disc','90908e',.81,.34,grain=1100)
def mix(a,b,t):return a+(b-a)*t
def sat(t):return max(0,min(1,t))
def ease(a,b,x):
    t=sat((x-a)/(b-a));return t*t*(3-2*t)
def span(a,b,n):return [mix(a,b,i/n) for i in range(n+1)]
def sample(points,x): # cubic Hermite with slope limiter
    if x<=points[0][0]:return points[0][1]
    for j in range(1,len(points)):
        a,u=points[j-1];b,v=points[j]
        if x>b:continue
        def slope(i):
            h,k=points[i];l,m=points[i+1];return (m-k)/(l-h)
        def tang(i):
            if i==0:return slope(0)
            if i==len(points)-1:return slope(i-1)
            q,w=slope(i-1),slope(i)
            return 2*q*w/(q+w) if q*w>0 else 0
        t=(x-a)/(b-a)
        return mix(u,v,t*t*(3-2*t))+(b-a)*t*(1-t)*((1-t)*tang(j-1)-t*tang(j))
    return points[-1][1]
def curve(seq,n=5,loop=False):
    pts=list(map(V,seq));out=[]
    at=lambda i:pts[i%len(pts)] if loop else pts[min(len(pts)-1,max(i,0))]
    for i in range(len(pts)-(not loop)):
        a,b,c,d=[at(i+k) for k in (-1,0,1,2)]
        for t in span(0,1,n)[:-1]:out.append(b+(c-a)*(.5*t)+(2*a-5*b+4*c-d)*(.5*t*t)+(3*(b-c)+d-a)*(.5*t**3))
    if not loop:out.append(pts[-1])
    return out
def rounded(poly,r=6,n=4):
    out=[];p=list(map(V,poly))
    for i,b in enumerate(p):
        a=p[i-1];c=p[(i+1)%len(p)]
        q=min(r,(b-a).length*.45,(c-b).length*.45)
        f=b+(a-b).normalized()*q;l=b+(c-b).normalized()*q
        out.extend(f*(1-t)**2+b*(2*t*(1-t))+l*t*t for t in span(0,1,n))
    return out
parts={};coll={};pivots={}
def part(g):
    global group
    group=g
def add(v,f,mat,smooth=True):
    vs,fs,ms,ss=parts.setdefault(group,([],[],[],[]))
    o=len(vs);vs.extend(tuple(a*.001 for a in pt) for pt in v)
    fs.extend(tuple(o+i for i in face) for face in f);ms.extend([mat]*len(f));ss.extend([smooth]*len(f))
def grid(rows,mat,wrap=False,closed=False,cap=False,smooth=True):
    h,w=len(rows),len(rows[0]);assert all(len(r)==w for r in rows)
    faces=[]
    for j in range(h-1+int(closed)):
        for i in range(w-1+int(wrap)):
            a=j*w;b=((j+1)%h)*w;k=(i+1)%w
            faces.append((a+i,a+k,b+k,b+i))
    if cap:faces.extend([tuple(reversed(range(w))),tuple(range((h-1)*w,h*w))])
    add([p for r in rows for p in r],faces,mat,smooth)
def loft(rows,mat,smooth=True):grid(rows,mat,True,False,True,smooth)
def tube(seq,r,mat,n=8,loop=False,soft=0):
    pts=curve(seq,soft,loop) if soft else list(map(V,seq))
    rows=[];up=None
    for i,p in enumerate(pts):
        v=(pts[(i+1)%len(pts)] if loop or i+1<len(pts) else p)-(pts[i-1] if i or loop else p)
        v.normalize()
        if up==None:up=v.orthogonal().normalized()
        h=v.cross(up).normalized();up=h.cross(v).normalized()
        rows.append([p+r*(up*cos(t)+h*sin(t)) for t in span(0,tau,n)[:-1]])
    grid(rows,mat,True,loop,not loop)
def disc(p,q,r,mat,n=32,r2=None):
    a=V(p);b=V(q);v=(b-a).normalized();u=v.orthogonal().normalized();w=v.cross(u)
    loft([[o+radius*(u*cos(t)+w*sin(t)) for t in span(0,tau,n)[:-1]] for o,radius in [(a,r),(b,r if r2 is None else r2)]],mat)
def panel(poly,func,mat,depth=8,rad=0):
    seq=rounded(poly,rad) if rad else poly
    loft([[func(x,y,d) for x,y in seq] for d in (-depth,0)],mat)
def rect(cx,cy,w,h):return [(cx+w*i/2,cy+h*j/2) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
def box(o,d,mat,r=0):
    x,y,z=o;a,b,c=d;r=min(r,a*.48,b*.48,c*.48)
    if not r:return panel(rect(x,y,a,b),lambda X,Y,k:(X,Y,z+c/2+k),mat,c)
    rows=[]
    for h,f in [(-c/2,.96),(-c/2+.293*r,.293),(-c/2+r,0),(c/2-r,0),(c/2-.293*r,.293),(c/2,.96)]:
        rows.append([(u,v,z+h) for u,v in rounded(rect(x,y,a-2*r*f,b-2*r*f),r*(1-f),4)])
    loft(rows,mat)
def letters(txt,loc,size,mat,normal,axis,scale=1):
    cv=B.data.curves.new('type','FONT');cv.body=txt;cv.size=size;cv.align_x='CENTER';cv.align_y='CENTER';cv.extrude=.6;cv.resolution_u=3
    o=B.data.objects.new('type',cv);sc.collection.objects.link(o)
    B.context.view_layer.update();m=o.evaluated_get(B.context.evaluated_depsgraph_get()).to_mesh()
    u=V(axis);n=V(normal);w=n.cross(u)
    add([V(loc)+u*p.co.x*scale+w*p.co.y+n*p.co.z for p in m.vertices],[tuple(f.vertices) for f in m.polygons],mat,False)
    B.data.objects.remove(o,do_unlink=True)
def assemble():
    for name,(v,f,ms,ss) in parts.items():
        label=name.split('.')[0]
        if label not in coll:
            col=B.data.collections.new(label);sc.collection.children.link(col);coll[label]=col
        me=B.data.meshes.new(name);me.from_pydata(v,[],f);me.update()
        keys=list(dict.fromkeys(ms))
        for k in keys:me.materials.append(mats[k])
        me.polygons.foreach_set('material_index',[keys.index(k) for k in ms])
        me.polygons.foreach_set('use_smooth',ss)
        bm=bmesh.new();bm.from_mesh(me)
        bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.000003)
        bmesh.ops.dissolve_degenerate(bm,edges=list(bm.edges),dist=.000003)
        bmesh.ops.triangulate(bm,faces=[p for p in bm.faces if len(p.verts)>4])
        bmesh.ops.delete(bm,geom=[p for p in bm.faces if p.calc_area()<1e-12],context='FACES')
        bmesh.ops.delete(bm,geom=[e for e in bm.edges if not e.link_faces],context='EDGES')
        bmesh.ops.delete(bm,geom=[q for q in bm.verts if not q.link_faces],context='VERTS')
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.normal_update()
        for e in bm.edges:
            if e.is_manifold and e.calc_face_angle()>.68:e.smooth=False
        bm.to_mesh(me);bm.free();me.update()
        ob=B.data.objects.new(name,me);coll[label].objects.link(ob)
        if name in pivots:
            ob.location=V(pivots[name])*.001;me.transform(Matrix.Translation(-ob.location))
        print(name,len(me.loop_triangles))
for file in ['coach.py','face.py','tail.py','rolling.py','cabin.py','sculpt.py','metric.py']:run(file)
assemble()
run('stage.py')
