"""Eye colour fields and surface-following ocular motion in millimetres."""
import numpy as np

def ease(v):
    t=np.clip(v,0.,1.)
    return t*t*(3-2*t)

def iris(kid):
    # Reference 26 shows a larger pupil and a cooler, very dark outer iris.
    # The fine stroma and the vessels are reconstructed, not resolved in the photos.
    y,x=np.mgrid[-1.5:1.5:512j,-3:3:1024j]
    r=np.hypot(x,y)
    angle=np.arctan2(y,x)
    rng=np.random.default_rng(12307 if kid else 8103)
    def mix(a,b,weight):
        f=ease(weight)[...,None]
        return (1-f)*np.asarray(a)+f*np.asarray(b)
    def g(z):return np.exp(-z*z)
    # Radial fibres change direction at the collarette. Different bands
    # share the same angular reference so the crypts stay coherent.
    pupil=.612 if kid else .549
    phase=angle+.034*np.sin(11*angle+3.6*r)+.026*np.sin(5*angle-4.1*r)
    collarette=pupil+.111+.023*np.cos(22*phase)+.012*np.sin(49*angle)
    fine=np.zeros_like(x)
    for f in [28,46,89,117,143,179,249,337]:
        fine+=.081*np.sin(f*phase+rng.uniform(-6,6)*r+rng.uniform(0,6))
    cloud=.11*np.sin(19*phase+4*r)+.079*np.sin(31*phase-4*r)
    ring=np.exp(-((r-collarette)/.031)**2)
    base=([20,18,21],[68,51,42]) if kid else ([36,29,27],[84,62,49])
    c=mix(*base,.48+fine+cloud+.19*ring-.19*y)
    c=mix(c,[12,12,17] if kid else [32,26,24],(pupil+.009*np.sin(28*angle)-r)/.059+.43)
    c=mix(c,[18,17,20] if kid else [43,32,31],(r-.81+.021*fine)/.127)
    # Thin capillaries branch in from either corner, never crossing the limbus.
    sclera=mix([167,161,164] if kid else [174,162,154],[98,71,64],(np.abs(x)-.67)/1.23)
    for side in (-1,1):
        u=x*side-1.
        for i in range(9):
            v=y-(i-4)*.165-.046*np.sin(x*6+i)-.019*np.sin(24*x+i*7)
            w=.13*g(v/.011)+.079*g((v-.14*(.48-u))/.007)*ease((.51-u)*12)
            sclera=mix(sclera,[129,64,61],w*ease((u-.03)*2.5))
    c=mix(c,sclera,(r-.862+.014*fine)/(.248 if kid else .346))
    outer=(abs(x)/2.2)**2
    c*=1-.37*ease((y+.29+.46*outer)/.86)[...,None]-.246*ease((-y-.26+.13*outer)/.81)[...,None]
    # Low-frequency sky return under the lid; Cycles and HDRP supply
    # their own view-dependent reflections on top of this diffuse field.
    sky=g((y-.22-.08*x)/.41)*g((x+.07)/1.08)
    mist=(.095 if kid else .115)*sky+.026*g((y+.48)/.26)
    c=c*(1-mist[...,None])+mist[...,None]*np.array([133,150,169])
    # Irregular translucent specks over the collarette and faint
    # interruptions of the scleral blush. Avoid a solid iris rim.
    rands=rng.normal(size=(96,192))
    stroma=rands[(r*50).astype(int)%96,((phase/np.pi+1)*96).astype(int)%192]
    c+=np.clip(stroma,-1.6,1.6)[...,None]*g((r-.77)/.19)[...,None]*[4.4,3.7,3.1]
    c+=(g((y+.42+.055*np.sin(x*7))/.079)*g((x+.14)/.58))[...,None]*[4.8,4.9,5.4]
    # A small, broken window catchlight at the position visible in each photo.
    u=x+(.327 if kid else .336)
    v=y-(.262 if kid else .217)
    for dx,dy,wx,wy,light in [(0,0,.10,.084,248 if kid else 171),(.149,.021,.029,.045,154 if kid else 107),(-.093,-.094,.026,.018,111)]:
        z=((u-dx)/wx)**2+((v-dy)/wy)**2
        c=mix(c,[light*.98,light,light],1.23-.81*z)
    # Break the even sky band into a few soft glazing reflections.
    glint=g((x+.14+.07*np.sin(15*y))/.51)*g((y-.17)/.265)
    window=.06+.052*np.cos(17*x+1.8*y)*np.sin(13*y-2*x)
    c+=glint[...,None]*window[...,None]*np.array([157,170,184])
    return np.clip(c/255,0.,1.)

def eye_material(m,save):
    import bpy as b
    img=b.data.images.new('PortraitIris',1024,1024,alpha=True)
    rgb=np.vstack((iris(False),iris(True)))
    img.pixels.foreach_set(np.dstack((rgb,np.ones(rgb.shape[:2]))).astype('f').ravel())
    save(img)
    tree=m.node_tree
    tex=tree.nodes.new('ShaderNodeTexImage')
    tex.image=img
    tex.extension='EXTEND'
    p=tree.nodes.get('Principled BSDF')
    tree.links.new(tex.outputs[0],p.inputs[0])
    p.inputs['Roughness'].default_value=.246
    p.inputs['Specular IOR Level'].default_value=.113
    p.inputs['Coat Weight'].default_value=.079
    p.inputs['Coat Roughness'].default_value=.074

def traverse(row,direction,kid):
    """Slide UV samples along each curved corneal row with fixed endpoints.

    Arc length is strictly increasing even at the pinched canthi. In this
    parameter the quadratic map stays monotone for both gaze extremes.
    """
    v=np.diff(row,axis=0)
    dist=np.r_[0.,np.linalg.norm(v,axis=1).cumsum()]
    # Pin the first neighbour at either canthus. At these last samples
    # the rolled lid can double back in X even as arc length increases.
    u=np.clip((dist-dist[1])/(dist[-2]-dist[1]),0.,1.)
    shift=direction*(3.88 if kid else 4.55)*4*u*(1-u)
    target=dist+shift
    assert np.all(np.diff(target)>0)
    return np.array([np.interp(target,dist,x) for x in row.T]).T
