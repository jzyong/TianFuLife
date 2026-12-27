"""Photo-driven TianfuLife cast. No existing blend, FBX, shape prior or texture input.
Blender coordinates in millimetres for patterns, then exported in metres.
"""
from pathlib import Path
import os,sys,json
from math import *
import numpy as np
import bpy as b,bmesh
from mathutils import Vector as V
sys.path.insert(0,str(Path(__file__).resolve().parent))
import portrait_detail as look
import portrait_anatomy as tissue
import portrait_strands
import portrait_profile
import portrait_optics as optics
import portrait_reflectance as pigment
ROOT=Path(__file__).resolve().parents[1]
dest=Path(os.getenv('PORTRAIT_STAGE',ROOT)).resolve()
out=dest/'ArtSource'
res=dest/'Project/Assets/Resources/Models'
for d in out,res:d.mkdir(parents=True,exist_ok=True)
def fade(x):
    u=np.clip(x,0,1)
    return u*u*(3-2*u)
def rgb(s):
    return tuple((int(s[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1.,)
def mat(code):
    if code in mats:return mats[code]
    m=mats[code]=b.data.materials.new('m'+code)
    m.diffuse_color=rgb(code);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=m.diffuse_color
    p.inputs['Roughness'].default_value=.48
    if code.endswith('fleece'):look.knit(m)
    if code.endswith('metal'):p.inputs['Metallic'].default_value=.72
    if code==skin or code.endswith(who):
        p.inputs['Subsurface Weight'].default_value=.11
        p.inputs['Subsurface Scale'].default_value=.0016
        p.inputs['Roughness'].default_value=.51
    if code==skin:look.complexion(m,kid)
    if code.endswith('strand'):
        p.inputs['Roughness'].default_value=.54
        p.inputs['Specular IOR Level'].default_value=.21
        p.inputs['Anisotropic'].default_value=.38
    if code in ('be8075','9b5e55'):
        p.inputs['Roughness'].default_value=.215
    if code=='ffffffear':
        import portrait_pinna
        portrait_pinna.shade(m,save_image)
    if code=='ffffffroots':
        import portrait_groom
        portrait_groom.undercoat(m,save_image)
    if code=='392622iris':
        optics.eye_material(m,save_image)
    if code=='c28a7c':
        p.inputs['Roughness'].default_value=.24
        p.inputs['Specular IOR Level'].default_value=.44
    return m
def save_image(img):
    img.filepath_raw=str(res/(img.name+'.png'));img.file_format='PNG';img.save();img.pack()
def layer(mesh,name,uv):
    indices=np.empty(len(mesh.loops),dtype=np.int32)
    mesh.loops.foreach_get('vertex_index',indices)
    l=mesh.uv_layers.new(name=name)
    l.uv.foreach_set('vector',np.asarray(uv,dtype='f')[indices].ravel())
    return l
def make(key,v,f,uv,colors,ids=None,keys=None):
    data=b.data.meshes.new(key)
    data.from_pydata((np.array(v)*.001).tolist(),[],f)
    data.update()
    layer(data,'Atlas' if key.endswith('Face') else 'UVMap',uv)
    for c in colors:data.materials.append(mat(c))
    if ids is not None:data.polygons.foreach_set('material_index',np.array(ids,dtype='i'))
    data.polygons.foreach_set('use_smooth',np.ones(len(f),dtype=bool))
    o=b.data.objects.new(key,data);b.context.collection.objects.link(o)
    objects[key]=o
    if keys:
        o.shape_key_add(name='Basis')
        for n,q in keys.items():
            k=o.shape_key_add(name=n,from_mix=False);k.value=0
            k.data.foreach_set('co',(np.array(q,dtype='f')*.001).ravel())
    return o

class Group:
    def __init__(self):
        self.v=[];self.f=[];self.uv=[];self.codes=[];self.ids=[]
    def grid(self,arr,c,wrap=True,reverse=False,uv=None):
        a=np.asarray(arr)
        h,w=a.shape[:2];start=len(self.v)
        if c not in self.codes:self.codes.append(c)
        k=self.codes.index(c)
        self.v.extend(a.reshape(-1,3))
        if uv is None:self.uv.extend([(j/(w-1),i/(h-1)) for i in range(h) for j in range(w)])
        else:self.uv.extend(np.array(uv).reshape(-1,2))
        for i in range(h-1):
            for j in range(w if wrap else w-1):
                p=start+i*w+j;q=start+i*w+(j+1)%w
                f=(p,q,q+w,p+w)
                self.f.append(f[::-1] if reverse else f);self.ids.append(k)
    def flush(self,name):
        return make(name,self.v,self.f,self.uv,self.codes,self.ids)
    def oval(self,p,d,c,n=24,h=12):
        self.grid([[(p[0]+d[0]*cos(u)*cos(t),p[1]+d[1]*cos(u)*sin(t),p[2]+d[2]*sin(u)) for t in angles(n)] for u in np.linspace(-1.569,1.569,h+1)],c)
    def cord(self,points,r,c,n=7,flat=1.):
        rows=[];prev=V((0,0,1))
        for j,q in enumerate(points):
            t=(V(points[min(j+1,len(points)-1)])-V(points[max(j-1,0)])).normalized()
            if abs(prev.dot(t))>.98:prev=V((1,0,0))
            x=prev.cross(t).normalized();prev=t.cross(x)
            w=r if np.isscalar(r) else r[j]
            rows.append([V(q)+float(w)*(x*cos(a)+flat*prev*sin(a)) for a in angles(n)])
        self.grid(rows,c)
def angles(n):return [i*tau/n for i in range(n)]
def sub(P,F):
    # Loop surface, sharing the measured boundary with the lid and lip controls.
    n=len(P)
    e=np.vstack([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]]);e.sort(axis=1)
    E,I,N=np.unique(e,axis=0,return_inverse=True,return_counts=True)
    I=I.ravel()
    i,j=E.T
    q=(P[i]+P[j])*.375
    np.add.at(q,I,P[F[:,[2,0,1]].T.ravel()]*.125)
    q[N==1]=(P[i[N==1]]+P[j[N==1]])*.5
    val=np.bincount(E.ravel(),minlength=n)
    avg=np.zeros_like(P)
    np.add.at(avg,i,P[j]);np.add.at(avg,j,P[i])
    w=np.where(val==3,.56,.375)[:,None]
    updated=P*(1-w)+avg*w/val[:,None]
    a,c=E[N==1].T
    updated[a]=P[a]*.75;updated[c]=P[c]*.75
    np.add.at(updated,a,P[c]*.125);np.add.at(updated,c,P[a]*.125)
    a,c,d=F.T;x,y,z=I.reshape(3,-1)+n
    return np.vstack([updated,q]),np.column_stack([a,x,z,x,c,y,z,y,d,x,y,z]).reshape(-1,3)
def to_world(p):
    p=np.asarray(p)
    return np.stack([-p[...,0],p[...,2]+front,p[...,1]+level],axis=-1)
def smile(p):
    return tissue.smile(p,kid)
def bake(o,views,samples,mask,edge):
    m=o.data.materials[0];tree=m.node_tree
    attr=o.data.attributes.new('Coverage','FLOAT','POINT')
    attr.data.foreach_set('value',np.asarray(mask,dtype='f'))
    dst=o.data.uv_layers['Atlas'];dst.active_render=True;o.data.uv_layers.active_index=0
    t=tree.nodes;L=tree.links.new;p=t.get('Principled BSDF')
    points=np.array([v.co[:] for v in o.data.vertices])*1000
    x=-points[:,0];y=points[:,2]-level
    photo,cleanup=pigment.pigment_nodes(tree,o,ROOT/'Private',views,samples,x,y,kid,layer)
    dst=o.data.uv_layers['Atlas'];dst.active_render=True;o.data.uv_layers.active_index=0
    a=t.new('ShaderNodeAttribute');a.attribute_name='Coverage'
    blend=t.new('ShaderNodeMixRGB');blend.inputs[1].default_value=rgb(skin)
    L(a.outputs['Fac'],blend.inputs[0]);L(photo,blend.inputs[2])
    g=t.new('ShaderNodeTexCoord')
    emit=t.new('ShaderNodeEmission')
    color=blend.outputs[0]
    for label,code,w in [
        ('Orbital','915040',(.052 if kid else .068)*np.exp(-((abs(x)-(28 if kid else 32))/17)**2-((y+5)/8)**2)),
        ('Malar','de7663',(.048 if kid else .068)*np.exp(-((abs(x)-39)/17)**2-((y+26)/15)**2)),
        ('Chin','df9b80',.096*np.exp(-(x/19)**2-((y+(77 if kid else 85))/7)**2)),
        ('Tip','d8816e',.10*np.exp(-(x/17)**2-((y+(29 if kid else 35))/9)**2)),
        ('Lip','ac6366',.068*np.exp(-((x/(16 if kid else 21))**4+((y+(55.5 if kid else 65))/5.1)**2))),
        ('Naris','481d17',(.027 if kid else .157)*np.exp(-((abs(x-(1.65 if kid else 0))-(8.05 if kid else 10.4))/3.22)**4-((y+(32.8 if kid else 39.9)-.14*abs(x))/1.38)**2))]:
        o.data.attributes.new(label,'FLOAT','POINT').data.foreach_set('value',np.asarray(w,dtype='f'))
        mask=t.new('ShaderNodeAttribute');mask.attribute_name=label
        dye=t.new('ShaderNodeMixRGB');dye.inputs[2].default_value=rgb(code)
        L(mask.outputs['Fac'],dye.inputs[0]);L(color,dye.inputs[1]);color=dye.outputs[0]
    # Local occlusion follows real contours, independent of scene lights.
    for tag,hue,amount in tissue.pigment(x,y,kid):
        o.data.attributes.new(tag,'FLOAT','POINT').data.foreach_set('value',amount.astype('f'))
        weight=t.new('ShaderNodeAttribute');weight.attribute_name=tag
        tint=t.new('ShaderNodeMixRGB');tint.inputs[2].default_value=rgb(hue)
        L(weight.outputs['Fac'],tint.inputs[0]);L(color,tint.inputs[1]);color=tint.outputs[0]
    # Fade the registration pigment and microdetail together at the skull
    # join. The target shade and noise use the same settings as the vault.
    o.data.attributes.new('RimBlend','FLOAT','POINT').data.foreach_set('value',edge.astype('f'))
    boundary=t.new('ShaderNodeAttribute');boundary.attribute_name='RimBlend'
    tint=t.new('ShaderNodeMixRGB')
    L(boundary.outputs['Fac'],tint.inputs[0])
    L(look.vault_color(tree,rgb(skin),g.outputs['Object']),tint.inputs[1])
    L(look.grain(tree,color,g.outputs['Object'],kid),tint.inputs[2])
    L(tint.outputs[0],emit.inputs[0])
    output=t.get('Material Output');L(emit.outputs[0],output.inputs[0])
    img=b.data.images.new(who+'Face',2048,2048)
    dest=t.new('ShaderNodeTexImage');dest.image=img;t.active=dest
    b.ops.object.select_all(action='DESELECT');o.select_set(True);b.context.view_layer.objects.active=o
    b.ops.object.bake(type='EMIT',margin=24)
    save_image(img)
    for node in list(t):
        if node not in [dest,p,output,g]:t.remove(node)
    L(dest.outputs[0],p.inputs[0]);L(p.outputs[0],output.inputs[0])
    def region(cx,cy,w,h):
        return np.exp(-((abs(x)-cx)/w)**2-((y-cy)/h)**2)
    oil=.102*region(0,-22,16,21)+.092*region(0,30,34,18)+.174*region(0,-55 if kid else -64,18,5)
    oil+=.069*region(28 if kid else 32,-1,15,8)
    oil=(oil+.045)*edge-.045
    o.data.attributes.new('Sebum','FLOAT','POINT').data.foreach_set('value',oil.astype('f'))
    look.complexion(m,kid,True)
    o.data.attributes.remove(o.data.attributes['Coverage'])
    cleanup()

def orientation(F,X):
    edges={};adj={}
    for i,t in enumerate(F):
        for a,c in zip(t,[t[1],t[2],t[0]]):
            pair=tuple(sorted((a,c)))
            if pair in edges:
                j,sign=edges[pair]
                for u,v in [(i,j),(j,i)]:adj.setdefault(u,[]).append((v,(a<c)==sign))
            else:edges[pair]=(i,a<c)
    flags={0:False};todo=[0]
    while todo:
        i=todo.pop()
        for j,t in adj[i]:
            if j not in flags:flags[j]=flags[i]^t;todo.append(j)
    assert len(flags)==len(F)
    for i,f in flags.items():
        if f:F[i]=F[i,::-1]
    a,c,d=X[F].transpose(1,0,2)
    if np.cross(c-a,d-a)[:,2].sum()<0:F=F[:,::-1]
    return F
def face():
    p=np.array(capture['points']);uv=np.array(capture['uv']);mirror=np.array(capture['mirror'])
    # Mild perspective and nasal relief corrections, in local millimetres.
    x,y,z=p.T
    if kid:
        x*=1+.040*fade((abs(x)-34)/25)
        y+=.95*np.exp(-((y+30)/18)**2-(x/24)**2)
        y-=.7*fade((-y-56)/28)
    else:
        y-=.31*fade((-y-33)/32)
        y-=1.68*np.exp(-((y+36)/12)**2-(x/18)**2)
        x*=1+.013*fade((abs(x)-36)/24)
    z-=np.maximum(z-15,0)*(.34 if kid else .23)
    z+=1.55*np.exp(-((abs(x)-33)/16)**2-((y+24)/16)**2)
    z+=1.75*np.exp(-((abs(x)-9)/13)**2-((y+60)/11)**2)
    z+=1.5*np.exp(-((abs(x)-12)/5)**2-((y+36)/6)**2)
    # Soften the underside of the chin and preserve the small upward roll of the lower lid.
    y+= (2.4 if kid else 1.8)*np.exp(-((y+(89 if kid else 99))/9)**2-(x/24)**2)
    z-= (2.2 if kid else 1.3)*np.exp(-((y+(86 if kid else 96))/8)**2-(x/23)**2)
    # Primary-photo residuals are expressed in the outer-canthus frame.
    # Keep the joint with the vault continuous, including during a blink.
    jaw=fade((-y-22)/59)
    x+=jaw*(1.76 if kid else 1.99)
    x*=1-(.032 if kid else .017)*jaw
    y+=jaw*(.03 if kid else .47)
    y+=.66*np.exp(-((y+(56 if kid else 65))/14)**2-(x/23)**2)
    x+=.6*np.exp(-((y+43)/37)**2-((x+16)/36)**2)
    x-=.84*fade((abs(x)-33)/27)*np.exp(-((y+42)/32)**2)*np.sign(x) if kid else 0
    if kid:
        x+=1.15*np.exp(-(x/22)**2-((y+29)/23)**2)
        y+=1.72*np.exp(-((abs(x)-31)/25)**2-((y-19)/9)**2)
        z-=1.51*np.exp(-(x/14)**2-((y+24)/16)**2)
    else:
        y+=.76*np.exp(-((abs(x)-31)/14)**2-((y-4)/8)**2)
        z+=.88*np.exp(-((abs(x)-42)/18)**2-((y+17)/13)**2)
    # Retain the small asymmetry of the closed mouth and nasal bridge.
    if not kid:
        x+=2.06*fade((abs(x)-46)/19)*np.exp(-((y+9)/49)**2)
        x-=.30*np.exp(-((y+64)/10)**2-(x/22)**2)
        y+=1.35*np.exp(-((y+35)/14)**2-(x/18)**2)
        y-=1.06*np.exp(-((y+64)/9)**2-((x+22)/9)**2)
        y-=3.06*fade((-y-51)/26)
        y-=1.48*np.exp(-((y+37)/13)**2-(x/22)**2)
        x+=.44*np.exp(-((y+64)/26)**2-((x-8)/39)**2)
        z-=1.42*np.exp(-((y+32)/17)**2-(x/13)**2)
    else:
        y-=.81*np.exp(-((y+32)/15)**2-(x/17)**2)
        y-=.49*np.exp(-((y+56)/12)**2-(x/28)**2)
        x+=1.56*np.exp(-((y+46)/27)**2-(x/28)**2)
        z-=.96*np.exp(-((y+49)/18)**2-((x-2)/15)**2)
        z+=1.46*np.exp(-((y+70)/15)**2-(x/24)**2)
    # Inner lip seam backed by a dark oral ribbon.
    lip=[78,191,80,81,82,13,312,311,310,415,308]
    lower=[78,95,88,178,87,14,317,402,318,324,308]
    for a,c in zip(lip[1:-1],lower[1:-1]):
        mid=(p[a]+p[c])*.5
        gap=.038 if kid else .088
        p[a]=mid+[0,gap,0];p[c]=mid-[0,gap,0]
    F=orientation(np.array(capture['faces']),p)
    shut=p.copy()
    eyes=[]
    for k in range(2):
        upper=[33,246,161,160,159,158,157,173,133]
        low=[33,7,163,144,145,153,154,155,133]
        if k:upper=mirror[upper];low=mirror[low]
        # An asymmetric arc through the tarsal plate, fixed at both corners.
        for t,i in enumerate(low[1:-1],1):
            p[i,1]-=(.19 if kid else .04)*sin(t*pi/8)
            p[i,2]+=.47*sin(t*pi/8)
            p[upper[t],1]+=(1.42 if kid else .52)*sin(t*pi/8)
        for i,j in zip(upper,low):
            shut[i]=shut[j]=.22*p[i]+.78*p[j]+[0,0,.65]
        eyes.append([upper,low])
    a=p[:,0];h=p[:,1]
    atlas=np.stack([.5+a/190*(1+np.clip(-p[:,2]/205,0,.32)),.6+h/198],axis=1)
    outer=[10,109,67,103,54,21,162,127,234,93,132,58,172,136,150,149,176,148,152]
    outer+=mirror[outer[-2:0:-1]].tolist()
    mask=np.full(len(p),.967 if kid else .952)
    mask[outer]=0
    # Fade the photo before the silhouette where the original view sees the ear or background.
    mask*=1-fade((abs(x)-(39 if kid else 46))/17)*fade((-y+26)/28)
    boundary_weight=np.ones(len(p));boundary_weight[outer]=0
    mask*=fade((z+34)/29)*.87+.13
    for top,low in eyes:
        mask[top]=.76;mask[low]=.64
    if kid:
        # Keep the photographed lip edges. Compress the deep cast at
        # each corner where the mesh already provides its own occlusion.
        corner=np.exp(-((abs(x-2)-17)/4.2)**2-((y+56)/4.3)**2)
        mask*=1-.22*corner
    views,samples=pigment.load(ROOT/'Private',who)
    M=np.column_stack([p,shut,uv,atlas,mask,tissue.jaw(p,kid,lip,lower),boundary_weight,samples])
    for j in range(3):
        M,F=sub(M,F)
        if j==0:continue
        raw=M
        M=M.copy()
        add=tissue.detail(M[:,:3],kid)
        M[:,:3]+=add
        M[:,3:6]+=add
        q=M[:,:3]
        # Anchor the lip and cheek deformation at the shared jaw seam. The
        # cranium stays static, so even a submillimetre shift can leak light.
        delta=tissue.smile(q,kid,M[:,11])-q
        smile_pose=q+delta*fade(M[:,12:13]/.87)
        controls={'Blink':to_world(M[:,3:6]),'Smile':to_world(smile_pose)}
        if kid:
            # The child has a relaxed open mouth when looking down at the
            # craft in the video. Keep the smile and jaw rotation independent.
            opening=M[:,11]*fade(M[:,12]/.87)
            part=q.copy()
            part[:,1]+=np.where(opening>0,.37,.96)*opening
            part[:,2]+=.145*opening
            part[:,0]-=.82*np.tanh((q[:,0]-1.7)/11)*np.exp(-((q[:,1]+56)/11)**2-((abs(q[:,0])-16)/12)**2)*fade(M[:,12]/.87)
            controls['PartLips']=to_world(part)
        else:
            controls['PressLips']=to_world(q+(tissue.press_lips(q)-q)*fade(M[:,12:13]/.87))
        o=make('Face' if j==2 else 'FarFace',to_world(q),F.tolist(),M[:,8:10],['ffffff'+who],keys=controls)
        if j==2:bake(o,views,M[:,13:],M[:,10],fade(M[:,12]/.86))
        else:M=raw
    # Extract the exact smoothed boundary loops shared by the ocular patch and vault.
    edges=np.vstack([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]])
    e,n=np.unique(np.sort(edges,axis=1),axis=0,return_counts=True)
    boundary={}
    for i,j in e[n==1]:
        boundary.setdefault(i,[]).append(j);boundary.setdefault(j,[]).append(i)
    def path(i,j,sign=1):
        r=[i,boundary[i][sign]]
        while r[-1]!=j and len(r)<500:
            r.append(next(v for v in boundary[r[-1]] if v!=r[-2]))
        return r
    def chain(idx):
        l=path(idx[0],idx[-1])
        return l if idx[1] in l else path(idx[0],idx[-1],0)
    pts=[];closed=[];maps=[];polys=[];ids=[];down_rows=[]
    for T,B in eyes:
        t=chain(T);u=chain(B)
        if q[t[0],0]>0:t=t[::-1];u=u[::-1]
        top=q[t];bottom=q[u]
        center=(top[0,0]+top[-1,0])/2
        direction=np.sign(center)
        levels=26;N=len(t)
        for k in range(levels+1):
            f=k/levels
            row=bottom*(1-f)+top*f
            bulge=np.sin(np.linspace(0,pi,N))
            row[:,2]+=1.18*bulge*sin(pi*f)+.055
            eye_y=(top[N//2,1]+bottom[N//2,1])*.5+(.81 if kid else 1.17)
            X=(row[:,0]-center+direction*(1.12 if kid else .04))
            Y=row[:,1]-eye_y
            base=len(pts)
            # Follow the measured meridian on the ocular surface. Both
            # borders stay attached and the reparameterisation is monotone.
            a=f-.188*sin(pi*f)
            lowered=bottom*(1-a)+top*a
            lowered[:,2]+=1.18*bulge*sin(pi*a)+.055
            down_rows.append((base,lowered))
            pts.extend(row)
            radius=5.65 if kid else 5.62
            u_eye=.5+X/(6*radius)
            v_eye=(.75 if kid else .25)+Y/(6*radius)
            assert min(v_eye)>(.5 if kid else 0) and max(v_eye)<(1 if kid else .5)
            maps.extend(np.column_stack([u_eye,v_eye]))
            blink=M[u,3:6]*(1-f)+M[t,3:6]*f
            blink[:,2]-=.23
            closed.extend(blink)
            if k:
                for i in range(N-1):
                    j=base+i
                    polys.append((j-N,j+1-N,j+1,j))
                    inside=(i+.5)/(N-1) if direction>0 else 1-(i+.5)/(N-1)
                    ids.append(4 if inside<.101 else 1 if (k==levels or (inside>.88 and k>=levels-2)) else 0)
        # A moist strip follows the true lower rim. Carry its blink position
        # separately so it meets the upper edge even in a three-quarter view.
        for j,p in enumerate(bottom):
            r=sin(pi*j/(N-1))**.55
            for h in [-1,0,1]:
                offset=np.array([0,h*(.143+.065*sin(j*.22))*r,(.191+.096*(1-abs(h)))*r])
                pts.append(p+offset);closed.append(M[u[j],3:6]+offset)
                maps.append((j/(N-1),.5))
            if j:
                for i in (0,1):
                    k=len(pts)-3+i;polys.append((k-3,k,k+1,k-2));ids.append(5)
        for j in range(7,N-6,2):
            a=j/(N-1)
            length=(.74+.53*sin(j*7.14))*(.78 if kid else 1.)
            for f in (0,.6,1):
                for sign in (-1,1):
                    d=np.array([direction*length*f*.39+sign*(.058-.056*f),-length*f*.74,.18+length*f*.69])
                    pts.append(bottom[j]+d);closed.append(M[u[j],3:6]+d)
                    maps.append((a,f))
                if f:
                    k=len(pts)-1;polys.append((k-3,k-2,k,k-1));ids.append(6)
        # An upper lid margin with separately tapered, deforming lashes.
        if len(top)>1:
            start=len(pts)
            for j,v in enumerate(top):
                u=j/(N-1);amp=sin(pi*u)**.45
                for a in range(3):
                    delta=np.array([0,(a-1)*(.29 if kid else .33)*amp,.29+amp*.21*sin(pi*a/2)])
                    pts.append(v+delta);closed.append(M[t[j],3:6]+delta)
                    maps.append((u,a/2))
                if j:
                    for a in range(2):
                        k=start+j*3+a;polys.append((k-3,k,k+1,k-2));ids.append(2)
        for j in range(4,N-4):
            u=j/(N-1);extent=.5+direction*(u-.5)
            length=rng.uniform(1.77,3.82)*(.55+.87*extent)*(.94 if kid else 1.11)
            start=len(pts)
            for f in [0,.36,.73,1]:
                for sign in [-1,1]:
                    delta=np.array([direction*length*f*(.53+.22*sin(j*1.9))+sign*(.091-.083*f),length*f*(f*(.79+.18*sin(j*2.6))-.23),.25+length*f])
                    pts.append(top[j]+delta);closed.append(M[t[j],3:6]+delta-[0,f*length,0])
                    maps.append((f,.5+sign*.1))
                if f:
                    k=len(pts)-1;polys.append((k-3,k-2,k,k-1));ids.append(2)
    # The lip line deforms with the smile instead of remaining on the cranium.
    seam=[] if kid else q[chain(lip)]
    for j,v in enumerate(seam):
        for off in [-1,1]:
            point=v+[0,off*.63,-.27]
            pts.append(point);closed.append(point);maps.append([.5,.5])
        if j:
            i=len(pts)-1;polys.append((i-3,i-1,i,i-2));ids.append(3)
    pworld=to_world(pts)
    down=np.array(pts);left=down.copy();right=down.copy()
    for i,row in down_rows:
        sel=slice(i,i+len(row))
        left[sel]=optics.traverse(down[sel],1,kid)
        right[sel]=optics.traverse(down[sel],-1,kid)
        down[sel]=row
    extra={}
    if not kid:
        pressed=np.array(pts)
        # The dark backing ribbon moves with the lip seal, not the eyes.
        pressed[-2*len(seam):]=tissue.press_lips(pressed[-2*len(seam):])
        extra['PressLips']=to_world(pressed)
    make('Cornea',pworld,polys,maps,['392622iris','835241','48352f','84504c','875246','c39685','815947'],ids,dict(Blink=to_world(closed),Smile=to_world(smile(np.array(pts))),LookLeft=to_world(left),LookRight=to_world(right),LookDown=to_world(down),**extra))
    shell=Group()
    tissue.dental(shell,to_world,kid)
    # Place follicles on the actual smoothed skin. Nearest vertices give
    # discontinuous depths at the curved brow ridge and the tail of the arch.
    from mathutils.bvhtree import BVHTree
    arch=BVHTree.FromPolygons(q,F,all_triangles=True)
    for side in [-1,1]:
        brow=[70,63,105,66,107];base=[46,53,52,65,55]
        if side>0:brow=mirror[brow];base=mirror[base]
        for i in range(228 if kid else 382):
            t=rng.uniform(.02,3.98);v=rng.triangular(.06,.45,.90)
            u=int(t)
            browline=q[base]*(1-v)+q[brow]*v
            pt=browline[u]*(1-(t-u))+browline[u+1]*(t-u)
            pt[1]-=1.42 if kid else 1.65
            length=rng.uniform(1.38,3.86) if kid else rng.uniform(1.55,4.17)
            browPath=[]
            for f in (0.,.33,.67,1.):
                x,y=pt[:2]+[side*length*f*(1.2-.2*t),length*(sin(f*1.7)*.38+f*(t-2.4)*.248+.097*f*sin(i*.93))]
                hit=arch.ray_cast(V((x,y,60)),V((0.,0.,-1.)))[0]
                if hit is None:break
                browPath.append(to_world([x,y,hit.z+.067+.20*sin(f*pi)+.07*f]))
            if len(browPath)==4:
                # Sparse, finer hairs at the lateral end of the arch.
                taper=.47+.53*min(1.,t/.65)
                shell.cord(browPath,[.014*taper,(.028 if kid else .031)*taper,.021*taper,.002],rng.choice(['422b24','382621','654135']),3)
    
    loop=path(10,10)
    if outer[1] not in loop[:12]:loop=loop[::-1]
    edge=q[loop[:-1]]
    # Extend the scan round the temples, cranium, and underside of the jaw.
    a=np.linspace(0,tau,len(edge),endpoint=False)
    vault=[]
    for i in range(25):
        t=i/24
        w=sin(t*pi/2)
        end=np.column_stack([-sinvec(a)*R,np.cos(a)*R*1.16-5,np.full(len(a),-79)])
        section=(edge*(1-w)+end*w)
        section[:,0]+=np.sign(edge[:,0])*np.sin(pi*t)*4*np.cos(a)**2
        # A continuous curved transition to the crown, above the frontal eminence.
        frontal=np.clip(np.cos(a),0,1)**2
        section[:,2]+=np.sin(pi*t)*frontal*(12 if kid else 13)
        section[:,1]+=np.sin(pi*t)*np.clip(np.cos(a),0,1)*7
        section[:,2]+=frontal*16.8*sin(pi*t)*np.exp(-2.46*t)
        section[:,1]+=frontal*4.25*sin(pi*t)*np.exp(-3*t)
        jawline=np.clip(-np.cos(a),0,1)
        section[:,1]+=w*23*jawline-(12 if kid else 14)*jawline**3*np.sin(t*pi)*np.exp(-t*2.4)
        section[:,0]+=np.sign(edge[:,0])*jawline**1.8*sin(pi*t)*2.9
        vault.append(to_world(section))
    for t in np.linspace(.04,1.57,25):
        sec=end.copy();sec[:,0]*=cos(t);sec[:,1]=(sec[:,1]+5+23*np.clip(-np.cos(a),0,1))*cos(t)-5
        sec[:,2]-=sin(t)*R*1.04
        vault.append(to_world(sec))
    v=np.array(vault)
    # Round the submental plane and the occipital transition. Retain the exact
    # measured face rim, but match its tangent so it reads as one head in profile.
    # Soften the plane under the chin over the first centimetres of the
    # mandible. Tangents transition gradually from the lip pad to the throat.
    for row in range(1,9):
        w=sin(pi*row/9)
        v[row,:,2]-=(2.3 if kid else 3.67)*w*jawline**4
        v[row,:,1]+=1.86*w*jawline**4
    for i in range(14):
        v[1:-1]=(v[:-2]+2*v[1:-1]+v[2:])*.25
    # Follow the tangent at the upper seam for the first few millimetres.
    # Constrain the adjustment to the forehead to preserve the jaw profile.
    normals=np.array([objects['Face'].data.vertices[i].normal[:] for i in loop[:-1]])
    normals/=np.maximum(1.e-8,np.linalg.norm(normals,axis=1,keepdims=True))
    first=v[1]-v[0]
    step=np.sum(first*normals,axis=1)
    weight=fade((edge[:,1]-21)/25)
    for row in range(1,7):
        v[row]-=(.81*row*(1-fade(row/7))*weight*np.clip(step,-1.35,1.35))[:,None]*normals
    # Turn the inferior mental pad under the chin instead of letting
    # the face meet the floor of the mandible at a sharp angle.
    for j in range(1,10):
        fall=jawline**5*sin(pi*j/10)*np.exp(-.24*(j-2))
        v[j,:,2]-=(2.16 if kid else 2.67)*fall
        v[j,:,1]+=(1.34 if kid else 1.79)*fall
    shell.grid(v,skin,reverse=True)
    shell.vault=v
    shell.seam=to_world(edge)
    import portrait_pinna
    for side in [-1,1]:
        portrait_pinna.pinna(shell,side,kid,R,front,level)
    return shell
sinvec=np.sin

def start(name):
    global mats,objects,who,kid,skin,capture,front,R,level,s,rng
    b.ops.wm.read_factory_settings(use_empty=True)
    mats={};objects={};who=name;kid=who=='Xiao'
    skin='c69572dermis' if kid else 'c58e79dermis'
    R=68 if kid else 74
    s=.735 if kid else 1.
    level=491 if kid else 673
    front=58 if kid else 67
    rng=np.random.default_rng(32 if kid else 93)
    capture=json.loads((ROOT/f'Private/{who}-capture.json').read_text())
    b.context.scene.render.engine='CYCLES';b.context.scene.cycles.samples=2
    b.context.preferences.filepaths.save_version=0
def vault_shape():
    # The upper boundary of a tracked facial patch often lies well below
    # the hairline. Fit the frontal vault separately from the orbital rim,
    # measured in the outer-eye frame of photos 30 and 26. Use the exact
    # same displacement field on skin, game strips and source hair guides.
    def project(points):
        out=np.array(points,dtype=float,copy=True)
        x,y,z=out.T
        h=z-level
        frontal=fade((y-front+51)/55)
        upper=fade((h-21)/(26 if kid else 31))
        fall=1-fade((h-56)/55)
        lift=(15.5 if kid else 18.6)*upper*frontal*fall
        z+=lift
        y-=lift*(.073 if kid else .102)
        # Blend the lifted hairline into a rounded, swept-back crown in profile.
        high=np.clip((z-level-(51 if kid else 60))/34,0,1.5)
        y-=(4.25 if kid else 6.67)*high**1.85*fade((y+6)/64)
        z-=frontal*(1.5 if kid else 3.6)*fade((h-55)/21)*fade((96-h)/21)
        # Compensate for the difference between the short-lens reference
        # and the eye-normalised median of the other four camera views.
        # This smooth field follows the entire jaw, oral cavity and ears.
        a=np.abs(x)
        central=fade((y-front+58)/62)
        lower=fade((-h-4)/43)
        if kid:
            cheek=np.exp(-((h+39)/43)**2)*fade((a-21)/26)
            pad=np.exp(-((h+58)/23)**2)*fade((a-8)/21)
            x+=np.sign(x)*(3.66*cheek+.51*pad)*fade((y-front+72)/30)
            x+=.49*lower*central
            # The child's rounded jaw and soft cheek descend together below
            # the zygoma. Preserve the spacing between the nose and lower lip.
            z-=fade((y-front+78)/49)*(2.31*lower+1.18*np.exp(-((h+74)/18)**2))
            z+=central*(.76*np.exp(-((h+57)/12)**2)+.39*np.exp(-((h+28)/10)**2))
            y+=.88*cheek*central
            y-=1.52*np.exp(-((h+54)/14)**2-(a/25)**2)*central
        else:
            x+=np.sign(x)*1.62*fade((a-32)/23)*np.exp(-((h+36)/48)**2)*fade((y-front+74)/28)
            x+=central*(1.56*lower+.72*np.exp(-((h+34)/15)**2-(a/22)**2))
            x-=np.tanh(x/11)*1.05*np.exp(-((h+65)/12)**2-((a-20)/14)**2)*central
            z+=fade((y-front+82)/60)*(1.01*lower+.49*np.exp(-((h+65)/16)**2-(a/34)**2))
            y-=1.21*np.exp(-((h+64)/18)**2-(a/23)**2)*central
        # The near camera exaggerates mid-face projection. Move the
        # maxilla and mandibular pad together, retaining the alar recess,
        # nostril rim, tooth-to-lip clearance and depth of the philtrum.
        bridge=np.exp(-((h+(27 if kid else 33))/18)**2-(a/23)**2)
        lip_pad=fade((-h-(28 if kid else 33))/22)*np.exp(-(a/42)**4)
        y-=central*((1.27 if kid else 1.52)*bridge+(2.07 if kid else 3.12)*lip_pad)
        # Parotid and cheek support blend into the side of the head, with
        # less depth change toward the ear and the hinge of the jaw.
        y+=np.exp(-((a-47)/16)**2-((h+31)/39)**2)*fade((y-front+71)/43)*(1.35 if kid else .94)
        # Keep the neutral muzzle consistent in both the near cabin camera
        # and the longer lens of the secondary view. Move the mouth lining,
        # incisors, chin and smile targets as a unit in their shared frame.
        along=fade((y-front+53)/47)
        mouth=np.exp(-((h+(58 if kid else 63))/15)**2-(a/32)**4)
        hinge=fade((-h-(28 if kid else 34))/26)*np.exp(-(a/44)**4)
        nose=np.exp(-((h+(28 if kid else 34))/17)**2-(a/20)**2)
        if kid:
            y-=along*(3.25*hinge+.97*nose)
            # The resting lip seam in 26 and 05:21 curves down towards
            # both ends. Tie the oral commissure to the cheek, letting the
            # smile key lift the same points without moving the incisors.
            corner=np.exp(-((a-18)/9)**2-((h+57)/12)**2)
            z+=along*(-.31*mouth+.12*nose+.26*corner)
            z-=.79*lower*fade((y-front+76)/45)*fade((a-17)/20)
            x-=.55*np.tanh(x/11)*corner*along
            x+=along*(.51*lower+.78*nose)
            # Keep the angle of the jaw from tapering too early at the chin.
            x+=np.tanh(x/13)*1.09*np.exp(-((h+71)/21)**2-((a-36)/22)**2)*fade((y-front+62)/40)
        else:
            y-=along*(2.37*hinge+.83*nose)
            x+=along*(.59*lower+.37*nose)
            z+=along*(-.72*mouth-.21*nose+.71*mouth*np.exp(-((a-22)/10)**2))
        # Smooth corrections shared by both LODs, the expression keys and
        # mouth lining. Depth is damped where the oblique views disagree.
        lower_face=fade((-h-17)/41)
        tip=np.exp(-((h+(28 if kid else 34))/11.4)**2-(a/12)**2)
        chin=np.exp(-((h+(83 if kid else 94))/14)**2-(a/26)**2)
        support=np.exp(-((h+(55 if kid else 64))/20)**2-(a/31)**4)
        outer=np.exp(-((h+44)/39)**2)*fade((a-26)/32)
        if kid:
            # In the three turning views, the upper lip is ahead of the
            # chin. Add the lip roll but retain the recessed mandibular pad.
            y+=along*(.82*support+.5*tip-1.63*chin-1.62*hinge)
            z+=along*(.52*mouth-.34*nose+.31*chin)
            x-=along*(.78*lower_face+.52*nose)
            x+=.12*np.tanh(x/17)*outer
            z+=.62*outer*fade((-h-36)/32)
            # The lower cheeks turn upward beneath the ears in 26 and
            # the quiet frontal frame around 05:21. Keep the lip seal level.
            z+=fade((-h-39)/26)*fade((y-front+72)/44)*(.58+1.13*fade((a-12)/24))
            x-=along*(.72*support+.54*nose)
            z+=.44*along*nose
        else:
            # Align the resting lip seal with the nasal base. Keep cheek
            # support at the corners as the chin recedes into the neck.
            y+=along*(1.21*support+.17*tip-1.83*chin-.31*nose)
            z+=along*(2.28*mouth+1.66*nose-.68*chin)
            x+=along*(.75*lower_face+.33*nose)
            z+=.35*outer*fade((-h-32)/31)
        # Round the frontal-to-parietal arc. A nearly level span above the
        # forehead hides the short undergrowth at grazing angles. Raise the
        # vault behind the measured seam, preserving face/temple continuity.
        run=front+11.8-y-.0064*x*x
        progress=np.clip(run/(72 if kid else 78),0,1)
        envelope=fade((z-level-18)/45)*fade((y+86)/68)
        z+=(22 if kid else 21)*progress*(2-progress)*envelope
        # Taper the nape below the occiput rather than a uniform heavy edge.
        if kid:
            lower=fade((21-h)/58)*fade((-y-16)/55)
            z+=lower*4.3
            y+=lower*17.8
            x*=1-.038*lower
        return portrait_profile.refine(out,front,level,kid)
    return project

def head():
    global guides
    import portrait_groom
    group=face()
    project=vault_shape()
    # Leave strings at their final scalp coordinates. Apply the cranial
    # transform only to the pre-existing skin, skull and brow vertices.
    n=len(group.v)
    guides=portrait_groom.comb(group,objects['Face'],kid,front,level,project)
    group.flush('Head')
    for name in ('Face','Head','FarFace','FarHead','Cornea'):
        mesh=objects[name].data
        buf=np.empty((len(mesh.vertices),3),dtype='f')
        size=n if name.endswith('Head') else len(buf)
        for block in [mesh.vertices]+([k.data for k in mesh.shape_keys.key_blocks] if mesh.shape_keys else []):
            block.foreach_get('co',buf.ravel())
            buf[:size]=project(buf[:size]*1000)*.001
            block.foreach_set('co',buf.ravel())
        mesh.update()
    group.seam=project(group.seam)
    for near,skull,step in [('Face','Head',1),('FarFace','FarHead',2)]:
        m=objects[near].data;sk=objects[skull].data
        # Smooth shading over a split UV and expression boundary.
        from mathutils.kdtree import KDTree
        def spatial(mesh):
            tree=KDTree(len(mesh.vertices))
            for v in mesh.vertices:tree.insert(v.co,v.index)
            tree.balance();return tree
        mt=spatial(m);st=spatial(sk)
        normals=np.zeros((len(m.vertices),3));other=np.zeros((len(sk.vertices),3))
        for pos in group.seam[::step]:
            _,i,_=mt.find(pos*.001);_,j,_=st.find(pos*.001)
            norm=(m.vertices[i].normal+sk.vertices[j].normal).normalized()
            normals[i]=norm;other[j]=norm
        # Cycles traces subsurface rays per object. A split head has
        # no continuation across this edge and the rays escape, leaving
        # a dark line. Fade only in the last few mm on BOTH meshes.
        seam=group.seam[::step]
        boundary=KDTree(len(seam))
        for index,pos in enumerate(seam):boundary.insert(pos*.001,index)
        boundary.balance()
        for mesh,count in [(m,len(m.vertices)),(sk,n)]:
            dist=np.full(len(mesh.vertices),.02,dtype='f')
            for v in mesh.vertices:
                if v.index>=count:break
                dist[v.index]=boundary.find(v.co)[2]
            weight=1.-fade((dist-.002)/.0055)
            attr=mesh.attributes.new('SplitSkin','FLOAT','POINT')
            attr.data.foreach_set('value',weight.astype('f'))
        m.normals_split_custom_set_from_vertices(normals.tolist())
        sk.normals_split_custom_set_from_vertices(other.tolist())

def smooth(rows,steps=5):
    p=np.array([rows[0],*rows,rows[-1]],float);result=[]
    for a,u,v,d in zip(p,p[1:],p[2:],p[3:]):
        for t in np.linspace(0,1,steps,endpoint=False):
            result.append(u+(v-u)*(3-2*t)*t*t+.5*((v-a)*(1-t)-(d-u)*t)*t*(1-t))
    return result+[p[-2]]
def band(group,rows,c,wrinkle=0,cut=0,printUV=False,n=72):
    # Rings are ordered bottom to top, with the placket open toward +Y.
    grid=[];uv=[]
    tailored=cut or printUV
    for z,x,y,w,r in smooth(rows,6 if tailored else 4):
        row=[];tex=[]
        opening=cut if not cut else cut+.12*sin(.012*z+.6)+.18*max(0,(z-365)/146)
        for a in np.linspace(opening,tau-opening,n,endpoint=bool(cut)):
            d=wrinkle*(2.8*sin(8*a+.015*z)+1.7*sin(15*a-.029*z)+1.2*sin(24*a+.008*z)+4.2*sin(z*.105+4*sin(3*a))*exp(-((z-125)/95)**2))
            if tailored:
                # Pull folds run from each armhole toward the side waist. Compression
                # folds under the elbow and along the hem have shorter wavelengths.
                f=cos(a);u=sin(a);side=abs(u)
                diagonal=z-263-152*side+26*u
                d+=exp(-((side-.79)/.32)**2)*(5.3*exp(-((diagonal-25)/18)**2)-6.9*exp(-(diagonal/13)**2)+3.6*exp(-((diagonal+20)/17)**2))
                d+=exp(-((z-121-32*u)/78)**2)*(3.6*sin(z*.087-6*u)+2.8*sin(z*.132+3.1*u))
                d+=2.35*sin(20*a+z*.018+.9*sin(2*a+z*.02))*exp(-((z-308)/173)**2)
                d+=1.52*sin(42*a-.023*z)*exp(-((z-470)/28)**2)
                d*=1-.61*exp(-((z-497)/21)**2)
            tx=x+(w+d)*sin(a);ty=y+(r+d)*cos(a)
            drop=(36 if printUV else 50)*max(0,cos(a))**3*max(0,min(1,(z-417)/74)) if printUV or c=="ebc9bffleece" else 0
            row.append((tx,ty,z-drop+wrinkle*(2.7*sin(3*a)+1.7*sin(5*a-.02*z))))
            tex.append((.5-tx/203 if cos(a)>.15 else 0,.5+(z-295)/200))
        grid.append(row);uv.append(tex)
    group.grid(grid,c,not cut,True,uv if printUV else None)
    return np.array(grid)
def trim(g,row,r,c):
    g.cord([*row,row[0]],r,c)
def torso():
    g=Group();garment=Group()
    # Derive the neck border from the actual garment opening, including its dip,
    # so the base of the neck never passes through the knit binding.
    def neckline(opening):
        a=np.linspace(0,tau,len(opening),endpoint=False)
        def ring(h,w,d,y):
            return np.column_stack([w*np.sin(a),y+d*np.cos(a),np.full_like(a,h)])
        root=opening.copy();root[:,:2]*=.986;root[:,2]-=1.1
        low=ring(528,53,47,-12)
        clavicle=root*.54+low*.46
        clavicle[:,2]-=7+4*np.cos(3*a)
        rows=[root,root*.91+clavicle*.09,clavicle,low,ring(550,45,45,-15),ring(576,44,47,-16),ring(622,50,52,-20),ring(652,52,56,-24)]
        # Blend the sternomastoid ridges from the clavicles to the mastoids.
        # Keep the attachment rings and shirt binding fixed.
        sections=[]
        for i in range(len(rows)-1):
            for t in np.linspace(0,1,5,endpoint=False):
                r=rows[i]*(1-t)+rows[i+1]*t
                h=np.clip((r[:,2]-486)/137,0,1)
                distance=np.abs(np.arctan2(np.sin(a),np.cos(a)))
                tendon=np.exp(-((distance-(.23+1.12*h))/.207)**2)
                f=np.sin(np.pi*h)**.75
                lift=f*(3.35*tendon+1.87*np.exp(-(distance/.18)**2)-1.82*np.exp(-((distance-.37)/.35)**2))
                lift+=3.3*np.exp(-((r[:,2]-491-20*distance)/6)**2-((distance-.72)/.6)**2)
                lift-=2.9*np.exp(-((r[:,2]-495)/11)**2-(distance/.4)**2)
                lift*=.65 if kid else 1
                r[:,0]+=lift*np.sin(a)
                r[:,1]+=lift*np.cos(a)
                sections.append(r)
        g.grid([*sections,rows[-1]],skin,True,True)
    if kid:
        look.jersey(sys.modules[__name__],shirt)
        top=band(garment,[(31,0,6,172,141),(41,0,5,177,144),(76,0,0,180,141),(166,0,-1,166,134),(272,0,0,169,130),(368,0,-7,184,122),(426,0,-11,202,106),(477,0,-14,170,85),(497,0,-12,119,78),(501,0,-9,75,70)],shirt,1,printUV=True,n=104)
        neckline(top[-1])
        for i,col,r in [(0,'f0d078',3),(2,'839ab3',2.3),(-1,'8fa7c5',4)]:trim(garment,top[i],r,col)
        rib=[top[-1]*(1-u)+top[-7]*u+[0,0,2] for u in np.linspace(0,.61,6)]
        garment.grid(rib,'849cc1')
        trim(garment,rib[-1],1.5,'637fa6')
        for i in range(len(top[-1])):
            if i%2==0:garment.cord([row[i]+[0,0,.32] for row in rib],.48,'9baecc',5)
        for j in [26,78]:
            garment.cord(top[1:-6,j],1.2,'e5c36d')
        trim(garment,top[3],.7,'fff0ac')
    else:
        inner=band(g,[(74,0,5,157,117),(102,0,6,154,115),(155,0,3,138,103),(218,0,0,122,93),(300,0,3,132,100),(368,0,12,149,117),(405,0,3,154,105),(459,0,-13,156,84),(489,0,-11,111,79),(496,0,-8,89,75)],'ebc9bffleece',.45)
        neckline(inner[-1])
        trim(g,inner[-1],3,'f7e2d9')
        trim(g,inner[0],2,'dab4a7')
        trim(g,inner[2],.7,'fbe6db')
        top=band(garment,[(39,0,0,173,121),(51,0,0,176,123),(111,0,1,169,126),(201,0,-2,157,124),(293,0,0,166,134),(362,0,8,173,144),(419,0,0,179,129),(464,0,-8,194,99),(493,0,-12,154,84),(510,0,-13,91,66),(537,0,-13,77,70)],shirt,1.13,.56,n=112)
        for row in [top[0],top[1],top[-1]]:garment.cord(row,3,'e0e9ed')
        for j in [0,-1]:
            path=top[:,j]
            edge=top[:,3 if not j else -4]+[0,1.4,0]
            for a,c in zip(edge,edge[1:]):
                for f in [0,.5]:
                    garment.cord([a+(c-a)*t for t in (f,f+.32)],.64,'f0f8fb',5)
            garment.cord(path,5,'b9cdd8')
            garment.cord(path+[0,4,0],1.35,'f6f6ed')
            for i in range(len(path)-1):
                for t in np.linspace(0,1,3,endpoint=False):
                    pt=path[i]*(1-t)+path[i+1]*t
                    garment.cord([pt+[v,4,0] for v in [-2,2]],.96,'c3c6bfmetal',5)
            # A slant welt pocket with a folded lip and a double row of stitches.
            welt=[]
            for i in range(6,25):
                t=(i-6)/18
                u=4.5+10*t
                k=int(u)
                def sample(jj):
                    idx=jj if not j else -jj-1
                    return top[i,idx]
                at=sample(k)*(1-u+k)+sample(k+1)*(u-k)
                normal=(at-[0,0,at[2]])/[167,120,1]
                normal/=np.linalg.norm(normal)
                udir=sample(k+1)-sample(k);udir/=np.linalg.norm(udir)
                welt.append([at+normal*d+udir*w for w,d in [(-9,1.7),(-6,4),(5,5.4),(8,3),(8.5,.9)]])
            garment.grid(welt,'bed1dffleece',False,not j)
            for k in (0,2):
                garment.cord([r[k] for r in welt],1.13,'e4ecf3')
            garment.cord([r[-1] for r in welt],1.32,'889fae')
            for r in (welt[0],welt[-1]):garment.cord(r,1.7,'d0dee5')
            garment.cord(top[43:,-22 if j else 21],1.3,'f9ffff')
        q=top[6,0]+[0,6,0];garment.oval(q,(5,3,8),'b0b8bbmetal')
        garment.cord([q,q+[0,6,-20]],3,'b2c1cametal')
    if not walk:band(g,[(-64,0,-9,139,91),(-39,0,-8,170,111),(13,0,-6,180,123),(81,0,0,159,112),(116,0,0,143,107),(121,0,0,115,88)],pants,.53)
    if not walk:
        for side in ([-1,1] if kid else [1]):
            path=[(side*157,-65,498),(side*145,17,500),(side*125,93,450),(side*99,145,372),(side*57 if kid else -11,155,254),(side*29 if kid else -126,140,125)]
            g.cord(smooth(path),19,'343a43',12,.22)
        g.cord(smooth([(-164,42,29),(-94,128,71),(0,142,86),(94,128,71),(164,42,29)]),19,'353740',12,.2)
    g.flush('Spine')
    garment.flush('Jersey' if kid else 'Jacket')
    # Same hem, neckline and textile projection. Thin zipper, topstitching and
    # sleeve seams disappear before they are subpixel in the driving camera.
    far=Group()
    sparse=top[::3,::2]
    if not kid:sparse=np.concatenate([sparse,top[::3,-1:]],axis=1)
    faruv=None
    if kid:
        faruv=np.array(garment.uv[:top.shape[0]*top.shape[1]]).reshape(*top.shape[:2],2)[::3,::2]
    far.grid(sparse,shirt,kid,True,faruv)
    if kid:
        far.grid(np.array(rib)[::2,::2],'849cc1')
        trim(far,sparse[-1],4,'849cc1')
    else:
        for j in [0,-1]:far.cord(sparse[:,j],5,'c6dce6',5)
    far.flush('FarGarment')
def limb(g,a,b,profile,c,wave=0):
    a,b=V(a),V(b);u=(b-a).normalized();v=u.cross(V((1,0,0))).normalized();x=v.cross(u)
    rings=[]
    for t,w,d in smooth(profile,7 if wave else 5):
        row=[]
        for angle in angles(44):
            r=wave*(2.8*sin(8*angle+2*t)+2.3*sin(5*angle-t)+3.5*sin(47*t+sin(3*angle)*2)*(.52+.48*cos(10*t)))
            if wave:
                r*=.32+.68*min(1,max(0,t*3.5))
                crease=(t-.69)+.15*cos(angle)+.035*sin(angle*3)
                r+=wave*(3.9*exp(-((crease-.08)/.058)**2)-3.6*exp(-(crease/.049)**2))
                r+=wave*1.45*sin(14*angle+.46*sin(12*t))*exp(-((t-.55)/.41)**2)
            row.append(a+(b-a)*float(t)+x*float((w+r)*cos(angle))+v*float((d+r)*sin(angle)))
        rings.append(row)
    g.grid(rings,c)
    return rings
def arms(side,tag):
    a=(side*166,-11,430);el=(side*217,6,165);wrist=(side*220,69,-116)
    if not walk:
        el=(side*239,101,171)
        wrist=(side*111,310,143) if kid else (side*152,423,387)
    upper='Arm'+tag;lower='Forearm'+tag
    bones[upper]=(a,el,'Spine');bones[lower]=(el,wrist,upper)
    g=Group()
    if kid:
        limb(g,a,el,[(.21,53,55),(.66,50,53),(.85,46,47),(.97,42,44),(1.07,31,32),(1.13,4,4)],skin)
        cloth=limb(g,a,el,[(-.19,6,6),(-.152,32,42),(-.079,55,60),(0,68,77),(.23,76,85),(.52,78,83),(.59,76,81),(.62,75,78)],'f8df8afleece',.93)
        trim(g,cloth[15],1.02,'e8cb7f')
        for row in [-1,-4,-6]:trim(g,cloth[row],2.4,'8194b6' if row!=-4 else 'f5ecb4')
        g.grid(cloth[-7:-3],'909eb0')
        return_ring=[V(p).lerp(V(a).lerp(V(el),.605),.11) for p in cloth[-1]]
        g.grid([cloth[-1],return_ring],'eecb78')
    else:
        cloth=limb(g,a,el,[(-.168,6,7),(-.126,33,43),(-.073,53,56),(.014,60,67),(.21,61,64),(.56,53,55),(.86,47,48),(.98,48,50),(1.1,35,39),(1.15,6,6)],shirt,.93)
        g.cord([r[0 if side>0 else 22] for r in cloth],1.24,'c1d1da')
    g.flush(upper)
    g=Group()
    limb(g,el,wrist,[(-.105,8,10),(-.04,36,38),(.11,43,45),(.28,42,41),(.55,31,34),(.78,23,30),(.89,22,33),(.98,18,37),(1.06,8,31)],skin)
    if not kid:
        cuff=limb(g,el,wrist,[(-.105,20,21),(-.04,46,46),(.18,54,55),(.47,47,44),(.66,43,46),(.71,45,44),(.73,34,36),(.77,32,36),(.79,30,34)],shirt,1.)
        for j in [-1,-5,-10]:trim(g,cuff[j],1.5,'e0ebef')
        for j in range(44):
            g.cord([row[j] for row in cuff[-10:]],.89,'cddde6',4)
        g.grid([cuff[-1],[p.lerp(V(el).lerp(V(wrist),.785),.4) for p in cuff[-1]]],'b5c6d0')
    u=(V(wrist)-V(el)).normalized();v=u.cross(V((1,0,0))).normalized();x=v.cross(u)*side
    hand_start=len(g.v)
    def palm(v1,v2,v3):return V(wrist)+x*v1+v*v2+u*v3
    for j,length in enumerate([70,81,75,60]):
        z=26-j*17
        phalanges=[palm(0,z,2),palm(2,z,18),palm(-2,z,39),palm(-10,z,length-5),palm(-17,z,length)] if walk else [palm(0,z,-4),palm(4,z,19),palm(-6,z,38),palm(-29,z,36),palm(-42,z,20)]
        g.cord(smooth(phalanges,3),[9.2,9.2,8.6,8.7,8.6,7.9,7.4,7.2,7,6.7,6.2,5,1],skin,12)
        if walk:
            g.oval(phalanges[-2]+x*5,(1.85,4.35,5.7),'e2af97')
            for knuckle in (1,2):
                p=phalanges[knuckle]
                g.cord([p+x*6.9+v*t+u*(.05*t*t) for t in [-4,-2,0,2,4]],.28,'bf8268',5)
        else:g.oval(phalanges[-2]+u*5.6,(4.5,4,4.7),'e2af97',10,6)
    g.cord(smooth([palm(-4,-16,-37),palm(-21,-27,-10),palm(-31,-34,14),palm(-33,-36,27)],3),[16,16,15,14,13,12,11,9,7,2],skin,12)
    if not walk:
        # Twist progressively along the lower arm, then uncurl all five digits.
        # The two states keep identical topology and normalized skin weights.
        from mathutils import Quaternion
        up=V((0,0,1));back=(up-u*up.dot(u)).normalized()
        twist=x.rotation_difference(back)
        openpose=Group()
        for point in g.v[:hand_start]:
            d=V(point)-V(wrist)
            a=max(0,min(1,(d.dot(u)+108)/78))
            openpose.v.append(V(wrist)+Quaternion().slerp(twist,a*a*(3-2*a))@d)
        x=back;v=u.cross(back)*side
        for j,length in enumerate([70,81,75,60]):
            z=26-j*17
            joints=[palm(0,z,2),palm(1,z,18),palm(-1,z*1.06,37),palm(-7,z*1.12,length-7),palm(-12,z*1.13,length)]
            openpose.cord(smooth(joints,3),[9.2,9.2,8.6,8.7,8.6,7.9,7.4,7.2,7,6.7,6.2,5,1],skin,12)
            openpose.oval(joints[-2]+x*5.6,(4.5,4.8,1.9),'e2af97',10,6)
        openpose.cord(smooth([palm(-4,-16,-37),palm(-9,-32,-20),palm(-15,-44,4),palm(-18,-46,19)],3),[16,16,15,14,13,12,11,9,7,2],skin,12)
        assert len(openpose.v)==len(g.v)
        rest_hands[lower]=np.array(openpose.v,dtype='f')*.001*s
    g.flush(lower)
def shoes(g,ankle,side):
    x,y,z=ankle
    def pos(a,c,d):return(x+a,y+c,z+d)
    rows=[(-77,53,38,114),(-72,53,54,129),(-55,53,56,132),(-48,52,55,131),(-44,51,53,128),(-30,48,52,128),(-18,35,49,112),(-6,20,46,89),(9,5,42,66),(22,1,38,51),(26,1,19,29)]
    sole='293c55' if kid else 'e5dfd5';top='d7b076' if kid else 'f4f0e8'
    def pattern(seq):return [(z+d,x,y+c,w,r) for d,c,w,r in seq]
    strip=band(g,pattern(rows[:5]),sole)
    trim(g,strip[9],2.4,'c5ac87' if kid else 'faf9f6')
    pad=band(g,pattern(rows[3:]),top)
    trim(g,pad[-4],4,'314566' if kid else 'e4dfd3')
    for a in range(-2,3):
        if kid:
            u=57+15*a
            g.cord([(x+k,y+u,z+14-.277*(u-25)-.006*k*k) for k in range(-33,34,3)],4.4,'203653')
        else:
            for i in range(3):
                tx=a*16;ty=95+19*i
                g.oval(pos(tx,ty,-5-.31*(ty-95)-.007*tx**2),(4.4,5,2.9),'a39582',12,7)
    for k in [-1,1]:
        g.cord([pos(k*42,-20,2),pos(k*50,12,-7),pos(k*47,58,-23),pos(k*39,109,-39)],6,'385477' if kid else 'e0dbcf')
    for j in range(9):g.cord([pos(k,-48+j*26,-77) for k in [-37,37]],3,sole)
    g.oval(pos(0,55,-75),(50,115,4),sole)
    g.oval(pos(0,10,12),(39,44,46),'efece5')
    for j in range(3):
        if kid:
            g.cord([pos(a,30+j*20,18-.25*(30+j*20)-.005*a*a) for a in range(-41,42,3)],6.2,'304266')
    if not kid:
        for k in [-1,0,1]:
            for j in [0,1,2]:
                g.oval(pos(k*21,86+j*22,-1-j*6-abs(k)*3),(5,6,4),'ad9985',12,7)
def legs(side,tag):
    x=side*91;hip=(x,0,0);knee=(x,12,-403);foot=(x,0,-793)
    if not walk:knee=(x,393,-21);foot=(x,475,-390)
    a='Thigh'+tag;d='Leg'+tag;f='Shoe'+tag
    bones[a]=(hip,knee,'Spine');bones[d]=(knee,foot,a)
    g=Group()
    if walk:
        rows=[]
        for h,w,r,y in smooth([(-765,77,83,0),(-757,82,89,0),(-715,80,89,0),(-701,83,85,0),(-658,76,80,0),(-542,75,80,1),(-443,73,74,7),(-400,76,78,8),(-369,78,82,7),(-262,80,85,5),(-148,87,98,3),(-61,93,108,0),(25,92,121,-5),(65,82,96,-6)],5):
            row=[]
            for t in angles(52):
                cloth=3*sin(7*t+.007*h)+1.7*cos(12*t+.022*h)+1.3*sin(16*t)
                for level,strength in [(-707,6),(-401,4),(-102,4)]:
                    cloth+=strength*exp(-((h-level)/56)**2)*sin(.112*h+side*cos(t)*4+sin(t))
                row.append((x+(w+cloth)*sin(t),y+(r+cloth)*cos(t),h+3*sin(t*4)))
            rows.append(row)
        # Merge the two tubular legs into a single, continuous front and back rise.
        rows=rows[:-15]
        panel=Group()
        bridge=[]
        n=len(rows[-1])
        cut=39 if side==1 else 13
        ring=np.array([rows[-1][(cut+side*i)%n] for i in range(n+1)])
        for h,radius,depth in smooth([(-148,177,102),(-104,179,108),(-58,180,113),(-21,181,117),(32,175,115),(93,148,107),(116,145,105)],4):
            line=[]
            u=fade((h+148)/111)
            for j,t in enumerate(np.linspace(0,pi,n+1)):
                a=t-.27*sin(2*t)
                ds=(1.7*sin(14*a+.023*h)+2.3*sin(6*a+.04*h))*sin(a)
                target=np.array([side*(radius+ds)*sin(a),(depth+ds)*cos(a)-3,h])
                point=(1-u)*ring[j]+u*target
                point[2]=h+(ring[j,2]+148)*(1-u)
                line.append(point)
            bridge.append(line)
        panel.grid(bridge,pants,False,side==1)
        for j in [0,-1]:
            sheet=[[(0.,0.,r[j][2]),r[j]] for r in bridge[:13]]
            panel.grid(sheet,pants,False,(j==0)==(side==1))
        for j in [0,-1]:panel.cord([r[j] for r in bridge[12:]],1.4,'c9b79e' if kid else 'e0dbd2')
        panel.cord([r[26] for r in bridge],1.7,'cbbaa5' if kid else 'e1dcd3')
        panel.cord([r[25-i] for i,r in enumerate(bridge[12:])],2.3,'cbbfae' if kid else 'e4dbd3')
        for j in [-1,-4]:panel.cord(bridge[j],2.9,pants)
        panel.flush('Rise'+tag)
        g.grid(rows,pants,reverse=True)
        trim(g,rows[0],2.1,'cfbda1' if kid else 'e4ddd6')
        g.cord([r[13 if side==1 else 39] for r in rows],1.45,'c8b490' if kid else 'e3dbd2')
        g.flush('Thigh'+tag);g=Group()
        bones[f]=(foot,(x,166,-830),d)
    else:
        limb(g,hip,knee,[(-.16,63,75),(.05,92,102),(.41,87,89),(.89,76,77),(1.09,67,62),(1.18,4,6)],pants,1);g.flush(a)
        g=Group()
        limb(g,knee,foot,[(-.13,15,16),(-.08,63,62),(.05,76,81),(.44,79,87),(.93,73,81),(1,77,81)],pants,1)
    shoes(g,foot,side)
    g.flush(f if walk else d)
def export(name):
    arm=b.data.objects.new('SeatRig',b.data.armatures.new('Cast'))
    b.context.collection.objects.link(arm);b.context.view_layer.objects.active=arm
    arm.select_set(True);b.ops.object.mode_set(mode='EDIT')
    for label,(a,z,parent) in bones.items():
        # TianfuLife specifies an 88 mm pivot above the ground at size 1.
        if walk and label.startswith(('Thigh','Leg','Shoe')):
            a=V(a)+V((0,0,8));z=V(z)+V((0,0,8))
        bone=arm.data.edit_bones.new(label);bone.head=V(a)*(.001*s);bone.tail=V(z)*(.001*s)
        if parent:bone.parent=arm.data.edit_bones[parent]
    b.ops.object.mode_set(mode='OBJECT')
    for key,o in objects.items():
        link=key if key in bones else 'Spine' if key.startswith('Rise') or key in ['Jersey','Jacket','FarGarment'] else 'Head'
        if link!='Head' and kid:
            from mathutils import Matrix
            o.data.transform(Matrix.Scale(s,4))
        if key in rest_hands:
            o.shape_key_add(name='Basis')
            pose=o.shape_key_add(name='RestHand',from_mix=False);pose.value=0
            pose.data.foreach_set('co',rest_hands[key].ravel())
        vg=o.vertex_groups.new(name=link);vg.add(range(len(o.data.vertices)),1,'REPLACE')
        if key.startswith('Rise'):
            leg=o.vertex_groups.new(name='Thigh'+key[-2:])
            for v in o.data.vertices:
                t=min(1,max(0,(-v.co.z/s-.034)/.105));w=t*t*(3-2*t)
                leg.add([v.index],w,'REPLACE');vg.add([v.index],1-w,'REPLACE')
        if link.startswith('Thigh') and walk:
            low=o.vertex_groups.new(name='Leg'+key[-2:])
            for v in o.data.vertices:
                t=min(1,max(0,(-v.co.z/s-.328)/.15));w=t*t*(3-2*t)
                if w:low.add([v.index],w,'REPLACE');vg.add([v.index],1-w,'REPLACE')
        o.modifiers.new('Cast','ARMATURE').object=arm;o.parent=arm
    for marker,p in [('Zero',(0,0,0)),('Aim',(0,1,0)),('UpRef',(0,0,1))]:
        o=b.data.objects.new(marker,None);o.location=p;b.context.collection.objects.link(o);o.hide_set(True)
    for k in ('FarFace','FarHead','FarGarment'):objects[k].hide_set(True);objects[k].hide_render=True
    arm.hide_set(True)
    for img in b.data.images:
        if img.packed_file:img.filepath_raw='//'+os.path.relpath(res/(img.name+'.png'),out)
    b.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')),relative_remap=False)
    b.ops.export_scene.fbx(filepath=str(res/(name+'.fbx')),add_leaf_bones=False,axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='STRIP',use_mesh_modifiers=False)
    print('EXPORTED',name,[(k,len(o.data.vertices))for k,o in objects.items()],flush=True)
    if walk:
        import portrait_groom
        portrait_groom.feather_roots(mats['ffffffroots'])
        portrait_strands.plant(guides,kid,arm)
        look.studio(who,out,objects,arm)
def main():
    global walk,shirt,pants,bones,rest_hands
    if not os.getenv('PORTRAIT_STAGE') and (out/'PortraitMasters').exists():
        raise FileExistsError('Preserving masters. Set PORTRAIT_STAGE to a fresh output folder.')
    for name in os.getenv('PORTRAIT_ONLY','').split(',') if os.getenv('PORTRAIT_ONLY') else ['LinWalk','XiaoWalk','Lin','Xiao']:
        rest_hands={}
        walk=name.endswith('Walk');start(name.removesuffix('Walk'))
        shirt='f8df8ajersey' if kid else 'c5d8e6fleece';pants='d8c7a8fleece' if kid else 'f2ede6fleece'
        bones={'Spine':((0,0,0),(0,-14,550),None),'Head':((0,-14,550),(0,0,740),'Spine')}
        head();torso()
        for side,tag in [(-1,'.R'),(1,'.L')]:
            arms(side,tag);legs(side,tag)
        export(name)
if __name__=='__main__':main()
