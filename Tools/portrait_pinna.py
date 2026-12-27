"""Continuous auricular surface in local millimetres, with concha and triangular fossa."""
import numpy as np
from math import pi

def forms(u,v,r):
    def g(x,y):return np.exp(-x*x-y*y)
    def line(x,y,dx,dy,thickness,extent):
        return g((x*dy-y*dx)/thickness,(x*dx+y*dy)/extent)
    def soft(x):
        t=np.clip(x,0,1)
        return t*t*(3-2*t)
    # Crease behind the folded helix, fading into the rounded lower lobe.
    upper=soft((v+19)/12)
    helix=upper*g((r-.857)/.143,0)
    groove=upper*g((r-.69)/.105,0)
    lobe=g((u+.3)/7,(v+17.4)/6.3)
    bowl=g((u+.7)/5.15,(v+1.4)/7.8)
    canal=g((u+2.25)/2.6,(v+3.05)/3.3)
    # Antihelix divides into two crura with a recessed triangle between them.
    ridge=g((u-4.3+.027*(v+1)**2)/2.06,(v+2.25)/9.2)
    fork=line(u-2.6,v-9.9,.26,.966,1.91,6.1)
    branch=line(u+.12,v-6.4,-.945,.327,1.43,5.9)
    root=line(u+5.2,v-2.72,.958,-.285,1.36,5.2)
    tip=g((u+5.96)/2.57,(v+3.82)/3.61)
    anti=g((u-.51)/2.32,(v+9.02)/2.51)
    folds=ridge+.83*fork+.74*branch+.88*root
    depth=2.57*helix-1.07*groove+1.92*lobe-2.62*bowl-1.76*canal
    depth+=2.67*folds+3.48*tip+1.67*anti
    depth-=1.23*g((u+.86)/2.82,(v-11.65)/3.93)
    return depth,helix,groove,bowl,canal,folds,tip,lobe

def outline(a,r):
    v=r*np.sin(a)*23.4
    u=r*np.cos(a)*(10.13+.111*v+1.22*np.exp(-((v+18)/4.8)**2))
    return u,v

def pinna(shell,side,kid,R,front,level):
    a=np.arange(84)*2*pi/84
    # Two discs share a curved outer edge. Step across the thickness of
    # the rim so the posterior view has no exposed cuts or floating parts.
    radii=np.r_[np.linspace(.012,.91,33),.947,.98,.997,1.,.996,.972,.908,.78,.62,.45,.31,.18,.008]
    r=radii[:,None]
    u,v=outline(a,r)
    d=forms(u,v,r)[0]
    depth=3.26+d+.79*np.exp(-((v+17)/5.8)**2)
    depth[33:]=np.array([4.21,3.28,2.06,.72,-.77,-1.92,-2.91,-3.87,-4.64,-5.13,-5.31,-5.37,-5.38])[:,None]
    depth[33:36]+=d[33:36]*np.array([.52,.23,.08])[:,None]
    depth+=np.clip((-u-3)/6,0,1)*.83
    def pos(u,v,depth):
        axis=u+(.226 if kid else .21)*v
        x=R-(-.94 if kid else 1.16)+axis*(.83 if kid else .65)+depth*.68
        y=front-(60.4 if kid else 63.2)-axis*(1.16 if kid else .81)+depth*.752
        z=level-(18.6 if kid else 17.5)+v*(.978 if kid else 1.084)+side*.51
        return side*x,y,z
    geom=np.stack(pos(u,v,depth),axis=-1)
    uv=np.stack([.5+u/27,.5+v/49],axis=-1)
    uv[37:]=(.95,.03)
    shell.grid(geom,'ffffffear',reverse=side<0,uv=uv)
    # Close the two tiny central rings with triangle fans.
    count=geom.shape[1]
    for row,reverse in [(0,side>0),(-1,side<0)]:
        start=len(shell.v)-geom.shape[0]*count if row==0 else len(shell.v)-count
        for j in range(1,count-1):
            face=(start,start+j,start+j+1)
            shell.f.append(face[::-1] if reverse else face)
            shell.ids.append(shell.codes.index('ffffffear'))
    if not kid:
        shell.oval(pos(.4,-17.8,6.23),(2.32,2.32,2.32),'ecc188metal')

def shade(m,save):
    import bpy as b
    x,y=np.meshgrid(((np.arange(256)+.5)/256-.5)*27,((np.arange(512)+.5)/512-.5)*49)
    r=np.hypot(y/23.4,x/(10.13+.111*y+1.22*np.exp(-((y+18)/4.8)**2)))
    _,rim,groove,bowl,canal,folds,tip,lobe=forms(x,y,r)
    value=np.clip(1-.177*groove-.212*bowl-.46*canal+.047*rim+.047*folds,.39,1.06)
    warmth=np.clip(.68*bowl+.29*groove+.21*rim+.18*lobe,0,1)
    col=np.stack([198*value,144*value*(1-.18*warmth),114*value*(1-.15*warmth)],axis=2)
    img=b.data.images.new('PortraitEar',256,512,alpha=True)
    img.pixels.foreach_set(np.dstack([col/255,np.ones_like(x)]).astype('f').ravel())
    save(img)
    tree=m.node_tree
    tex=tree.nodes.new('ShaderNodeTexImage');tex.image=img
    p=tree.nodes.get('Principled BSDF')
    tree.links.new(tex.outputs[0],p.inputs['Base Color'])
    p.inputs['Subsurface Weight'].default_value=.26
    p.inputs['Subsurface Scale'].default_value=.0018
    p.inputs['Roughness'].default_value=.55
