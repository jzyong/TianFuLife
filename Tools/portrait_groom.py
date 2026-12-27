"""Short taper and swept-back part. All roots are located on the character's own skin."""
import numpy as np
from math import pi,tau,sin,cos
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree

def scalp(shell,face,origin,kid,project):
    # Reconstruct a meridian table on the forehead and cranial vault, excluding ears.
    vault=project(shell.vault.reshape(-1,3))
    n,m=shell.vault.shape[:2]
    faces=[(i*m+j,i*m+(j+1)%m,(i+1)*m+(j+1)%m,(i+1)*m+j)
           for i in range(n-1) for j in range(m)]
    offset=len(vault)
    mesh=face.data
    coords=np.vstack((vault,project(np.array([v.co[:] for v in mesh.vertices])*1000)))
    faces.extend(tuple(offset+j for j in p.vertices) for p in mesh.polygons)
    surface=BVHTree.FromPolygons(coords,faces)
    angles=np.linspace(-pi,pi,241)
    polar=np.linspace(.001,2.49,146)
    radii=np.full((len(angles),len(polar)),np.nan)
    for i,a in enumerate(angles):
        for j,t in enumerate(polar):
            v=V((sin(a)*sin(t),cos(a)*sin(t),cos(t)))
            r=surface.ray_cast(origin,v,164)[3]
            if r and r>46:radii[i,j]=r
        known=np.isfinite(radii[i])
        radii[i]=np.interp(polar,polar[known],radii[i,known])
    for _ in range(3):
        radii[:,1:-1]=.25*(radii[:,:-2]+radii[:,2:]+2*radii[:,1:-1])
        radii[1:-1]=.25*(radii[:-2]+radii[2:]+2*radii[1:-1])
        radii[0]=radii[-1]=.5*(radii[1]+radii[-2])
    # Height relative to the outer canthi. The boy has a higher, squarer
    # forehead with a tight fade. Lin has a peaked, off-centre part.
    knots=[0,.21,.4,.57,.74,.9,1.06,1.18,1.3,1.42,1.59,1.81,2.15,2.5,pi]
    levels=([74,74,73,70,62,51,37,18,0,0,3,-4,-26,-43,-54] if kid else
            [86,86,83,74,64,49,29,9,-8,-3,5,-3,-37,-54,-60])
    height=np.interp(abs(angles),knots,levels)
    height+=np.sin(angles*6+.4)*1.14+np.sin(angles*15)*.64+np.sin(angles*39)*.37
    height+=(1.27*np.sin(angles*3.7+.9) if kid else -.59*np.exp(-((angles-.1)/.22)**2)-2*np.sin(4*angles))*np.exp(-(angles/1.2)**4)
    limits=[]
    for i,r in enumerate(radii):
        alt=r*np.cos(polar)
        # Near the part, a radial ray may cross the target altitude twice.
        # Select the brow-facing branch and clamp heights above the local crest.
        arc=np.minimum.accumulate(alt[31:])
        limits.append(np.interp(height[i],arc[::-1],polar[31:][::-1]))
    limits=np.array(limits)
    for _ in range(2):
        limits[1:-1]=(limits[:-2]+2*limits[1:-1]+limits[2:])*.25
    assert limits.min()>.52 and limits.max()<=2.49 and np.max(abs(np.diff(limits)))<.19
    # Keep a natural tilt across the clipped temples, as seen from above.
    if kid:
        limits-=.064*np.exp(-((angles-.69)/.27)**2)+.021*np.exp(-((angles+.63)/.27)**2)
    # Projected root gradients from the original temple-to-temple arcs
    # (26 and 30), expressed as shifts along a scalp meridian, not a
    # planar mask. The far temple is attenuated where the ear occludes it.
    arc=np.deg2rad(np.arange(-80,81,10))
    bias=([0,.019,.044,.027,.045,.022,.016,.012,.014,-.008,-.017,-.035,-.053,-.046,-.022,.019,0]
          if kid else [0,.027,.049,.018,.021,.015,.027,.014,.011,.016,.007,.019,.015,.033,.043,.015,0])
    shift=np.interp(angles,arc,bias)
    for _ in range(4):
        shift[1:-1]=.25*(shift[:-2]+2*shift[1:-1]+shift[2:])
    limits+=shift
    # Leave an irregular band of short cropped tips above the forehead.
    # Ease the left peak into the part above Lin's brow.
    if kid:
        limits+=.036*np.exp(-((angles-.69)/.365)**2)-.048*np.exp(-((angles+.32)/.375)**2)
    else:
        limits+=.013*np.exp(-((angles-.26)/.29)**2)+.015*np.exp(-((angles+.16)/.32)**2)
    return radii,limits,surface

def comb(shell,face,kid,front,level,project):
    from math import copysign
    origin=V((0,front-63,level))
    r,lim,skin=scalp(shell,face,origin,kid,project)
    rng=np.random.default_rng(7194 if kid else 5264)
    colors=(['252328strand','302d30strand','403a39strand','544844strand'] if kid else
            ['261b1astrand','33221dstrand','49312astrand','69462fstrand'])
    guides=[]
    def surface(a,h,extra=0):
        # h=0 at the root line, 1 at the crown. Signed values allow baby hairs.
        ia=(a+pi)%tau*(240/tau)
        i=int(ia);f=ia-i
        base=(1-f)*lim[i]+f*lim[i+1]
        # On the flat central forehead the projected height changes very
        # slowly with angle. Give the fine root layer room to spread.
        delta=max(0,.94-base)*min(0,h)*.42
        t=base*(1-h)-delta
        it=min(144.99,max(0,(t-.001)*(145/2.489)))
        j=int(it);g=it-j
        radius=(1-f)*((1-g)*r[i,j]+g*r[i,j+1])+f*((1-g)*r[i+1,j]+g*r[i+1,j+1])
        if kid:
            bulk=1.03+4.16*max(0,cos(t))**1.6+.86*sin(a*5+3*t)*sin(2*t)
        else:
            bulk=4.43+11.16*max(0,cos(t))**2+1.25*sin(a*4+2*t)*sin(2*t)
        # Blend the cranial volume toward a smooth envelope through the crown,
        # preserving the anatomical scalp at the temples.
        axial=cos(t)
        radius0=(1/((sin(a)*sin(t)/(78 if kid else 79))**2+
                    (cos(a)*sin(t)/(80 if kid else 92))**2+
                    (axial/(82 if kid else 99))**2)**.5)
        weight=min(1,max(0,h*2.95))*min(1,max(0,1.4-.85*t))
        radius+=max(0,radius0-radius)*weight*weight*(3-2*weight)
        w=min(1,max(0,h*(4.6 if kid else 3.85)))
        radius+=bulk*w*w*(3-2*w)+extra
        point=origin+V((sin(a)*sin(t),cos(a)*sin(t),cos(t)))*float(radius)
        if kid:
            # Crop closely above the ear and follow the lighter band of short
            # undergrowth below the parietal ridge visible in the turning shots.
            point.y+=max(0,-cos(a))**3*max(0,min(1,(t-1.2)*2.3))*.8
        return point
    # Feathered roots below the actual hair volume. Never paint a hairline on the face.
    rows=[];mapping=[]
    # Duplicate the seam at the nape. Each column follows one radial ray.
    for h in np.r_[np.linspace(-.305,.195,24),np.linspace(.21,.999,42)]:
        row=[];uv=[]
        for angle in np.linspace(-pi,pi,181):
            side=min(1,max(0,(abs(angle)-.52)/.79))
            reach=(.267+side*.248) if kid else (.214+side*.12)
            # Bring the base out under the first wisps. Its light edge
            # disappears inside the skin before the clipped tips end.
            spread=(.182 if kid else .207)/(1+(.29 if kid else .96)*side)
            fall=min(1,max(0,(h+spread)/(reach+spread)))
            # Cast against the actual cheek and vault along this meridian.
            # Keep a continuous tangent as the roots emerge, even where
            # a ray crosses the junction between the two skin objects.
            p=surface(angle,h,.21-.44*min(1,max(0,h*7)))
            if fall<.49:
                delta=p-origin
                length=delta.length
                axis=delta.normalized()
                hit=skin.ray_cast(origin,axis,164)[3]
                if hit and hit>46:
                    t=max(0.,min(1.,(h+spread+.072)/.162))
                    clearance=-.54+1.07*t*t*(3.-2.*t)
                    fade=max(0.,min(1.,(fall-.235)/.255))
                    offset=hit+clearance
                    # Keep the rising crest outside the head.
                    radius=offset+(max(length,hit+.39)-offset)*fade*fade*(3.-2.*fade)
                    p=origin+axis*radius
            row.append(p)
            base=.018
            uv.append((angle/tau+.5,(.5 if kid else 0)+.5*(base+(.96-base)*fall)))
        rows.append(row);mapping.append(uv)
    shell.grid(rows[::-1],'ffffffroots',wrap=False,uv=mapping[::-1])
    def tail(t,a,d):
        rr=30+19*max(0,sin(pi*t))**.6-17*t**3
        return V((4+16*sin(5*t)+(rr+d)*cos(a),-80-19*sin(t*3.6)-24*t+(rr*.62+d)*sin(a),level+22-337*t))
    if not kid:
        shell.grid([[tail(t,a,0) for a in np.linspace(0,tau,42,endpoint=False)] for t in np.linspace(0,1,52)],colors[0],reverse=True)
        shell.oval((5,-84,level-17),(34,25,8),'1e2630')
    from math import atan2
    def strand(path,width,tone):
        # Expose the meridian texture beneath the sparse cropped sides.
        # The same guide widths drive the game strips and the Cycles fibres.
        a=abs(atan2(path[0].x,path[0].y-origin.y))
        h=path[0].z-level
        if kid:
            clipped=min(1.,max(0.,(a-.63)/.63))*min(1.,max(0.,(64-h)/35))
            width*=1-.905*clipped
            if a<.87 and h>40:width*=1-.48*min(1.,max(0.,(82-h)/12))
        elif a<1.38:
            width*=1-.62*min(1.,max(0.,(91-h)/24))
        guides.append((path,width))
        rows=[]
        for i,p in enumerate(path):
            u=i/(len(path)-1)
            tangent=path[min(i+1,len(path)-1)]-path[max(0,i-1)]
            n=(p-origin).normalized()
            w=width*(.024+.976*sin(pi*(.07+.93*u))**.65)
            side=n.cross(tangent).normalized()*w
            rows.append([p+side,p+n*(w*.37),p-side])
        shell.grid(rows,tone,False,False)
    # Mixed lengths avoid a straight cutoff. Rotate out of the temple and back
    # around the skull, with a distinct directional change at the part.
    for i in range(5480 if kid else 4320):
        rim=i<2280
        a=rng.uniform(-pi,pi) if i%3 else rng.uniform(-1.4,1.4)
        start=rng.normal(.108,.048 if kid else .047) if rim else rng.uniform(.112,.96)
        if kid:
            # The sides in 26 and the turns at 15s and 214s show a light,
            # closely cropped band beneath the longer crown hair.
            clip=min(1,max(0,(abs(a)-.67)/.64))
            start+=clip*.145*(1-start)**2
            # Offset the central fringe toward the short, oblique locks in
            # 21 and 26. Defer the thicker bands until behind the fine tips.
            start+=.053*np.exp(-((a+.34)/.38)**2)*(1-start)**2
        sign=1 if a>rng.normal(.14,.134) else -1
        if kid:
            side=max(0,min(1,(abs(a)-.8)*2.3))*(1-min(1,start*2))
            length=rng.uniform(.112,.288)*(1-.56*side)
            bend=rng.normal(.04,.09) if abs(a)<.94 else sign*rng.uniform(.015,.18)
            lift=rng.uniform(.56,3.45)*(1-side*.64)
            steps=7
        else:
            length=rng.uniform(.24,.75)
            bend=sign*rng.uniform(.26,.82)*(1 if abs(a)<2.2 else .52)
            lift=rng.uniform(.62,4.7)
            steps=11
        width=rng.uniform(.018,.061) if rim else rng.uniform(.075,.51 if not kid else .39)
        if i%23==0:lift*=1.94;width*=.42
        wave=rng.normal(0,.016)
        path=[]
        for u in np.linspace(0,1,steps):
            h=start+u*length
            ang=a+bend*(u**1.24 if kid else u**1.5)+wave*sin(6*u)
            if h>1:h=2-h;ang+=pi
            d=lift*sin(pi*u)**.84+(.79 if not rim else .47)-(.72 if rim else .45)*(1-u)**3
            path.append(surface(ang,h,d))
        tone=rng.choice(colors,p=[.46,.36,.155,.025])
        if kid and abs(a)>.83 and start<.17:
            tone=rng.choice(['453132strand','58403astrand','695149strand',colors[1]])
        strand(path,width,tone)
        if i==515:shell.flush('FarHead')
    # Irregular, very fine baby hairs and tightly clipped vertical temple hairs.
    for j in range(1880 if kid else 1250):
        a=rng.uniform(-1.49,1.49)
        sign=1 if a>.12 else -1
        start=rng.triangular(-.122,.061,.162)
        turn=rng.normal(.043,.037) if kid else sign*rng.uniform(.092,.294)
        length=rng.uniform(.059,.173) if kid else rng.uniform(.135,.31)
        height=rng.uniform(.34,1.25)
        curve=rng.normal(0,.016)
        path=[surface(a+turn*u+curve*sin(pi*u),start+length*u,
                      height*sin(pi*u)+.47*u-.065*(1-u)**3) for u in np.linspace(0,1,7)]
        strand(path,rng.uniform(.011,.036),rng.choice([colors[2],colors[3],"725144strand","583e34strand"]))
    if not kid:
        for i in range(355):
            a=rng.uniform(-pi,pi);length=rng.uniform(.83,1.12)
            h=rng.uniform(.2,3)
            path=[tail(t,a+.36*t+.035*sin(11*t+a),h) for t in np.linspace(0,length,21)]
            guides.append((path,.88))
            shell.cord(path,np.linspace(rng.uniform(.2,.86),.028,21),rng.choice(colors),3)
    if not kid:
        # Overlap the two sets of roots across the part. The swept sections
        # diverge toward the ears only after passing the upper forehead.
        for i in range(412):
            a=rng.normal(.086,.19)
            h=rng.normal(.072,.046)
            turn=rng.uniform(-.54,.64)
            lift=rng.uniform(.67,4.7)
            length=rng.uniform(.41,.83)
            path=[surface(a+turn*u*u+.034*sin(pi*u),h+u*length,
                          lift*sin(pi*u)+.43-1.01*(1-u)**4) for u in np.linspace(0,1,12)]
            strand(path,rng.uniform(.037,.177),rng.choice(colors))
    # Irregular rootlets, with local cowlicks along the measured contour.
    for i in range(520 if kid else 430):
        a=rng.uniform(-.83,.82)
        h=rng.triangular(-.118,-.031,.049)
        turn=(rng.normal(.063,.04) if kid else (1 if a>.14 else -1)*rng.uniform(.096,.29))
        length=rng.uniform(.074,.26)
        lift=rng.uniform(.63,2.28)
        brush=rng.normal(0,.015)
        path=[surface(a+turn*u+brush*sin(4*u),h+length*u,
                      lift*sin(pi*u)+.15-.53*(1-u)**6) for u in np.linspace(0,1,8)]
        strand(path,rng.uniform(.021,.051),rng.choice([colors[2],colors[3],"614233strand"]))
    # Short, fine hairs stand proud of the frontal skin. The angle
    # advances faster than the crown tangent near the central hairline.
    for i in range(490 if kid else 370):
        a=rng.uniform(-.87,.87)
        h=rng.triangular(-.172,-.065,.047)
        turn=rng.normal(.042,.044) if kid else (.14 if a>.12 else -.14)*rng.uniform(.45,1.64)
        length=rng.uniform(.10,.26)
        lift=rng.uniform(.58,1.67)
        path=[surface(a+turn*u,h+length*u,lift*sin(pi*u)+.49-.63*(1-u)**5)
              for u in np.linspace(0,1,9)]
        strand(path,rng.uniform(.018,.045),rng.choice(["745344strand","594139strand",colors[2]]))
    # Unbound strands bend away from the tied mass. Vary their length,
    # direction and departure point to break up the outline in backlight.
    for i in range(254 if kid else 376):
        a=rng.uniform(-pi,pi)
        turn=(1 if a>.12 else -1)*rng.uniform(.29,.84)
        h=rng.uniform(-.06 if not kid else .03,.62)
        amp=rng.uniform(2.4,7.1) if kid else rng.uniform(5.2,14.6)
        length=rng.uniform(.09,.26) if kid else rng.uniform(.18,.46)
        path=[surface(a+turn*u*(.31 if kid else 1),h+length*u,
                      amp*sin(pi*u)**1.35-.2+sin(u*tau)*1.3) for u in np.linspace(0,1,12)]
        strand(path,rng.uniform(.022,.054),colors[2])
    # Fine oblique hairs cross the sparse margin between the denser
    # locks. Sample lengths continuously, then taper before the sideburns.
    for _ in range(740 if kid else 680):
        a=rng.uniform(-1.30,1.30)
        h=rng.uniform(-.179,.126)
        flow=-1 if a<.125 else 1
        slope=rng.normal(.029,.087) if kid else flow*rng.uniform(.139,.317)
        width=rng.uniform(.011,.031)
        length=rng.uniform(.065,.168) if kid else rng.uniform(.094,.187)
        depth=rng.uniform(.17,.84)
        path=[surface(a+slope*u,h+length*u,-.044+.28*u+depth*sin(pi*u)) for u in np.linspace(0,1,6)]
        strand(path,width,rng.choice([colors[2],colors[3],'614233strand']))
    # Sparse, short tips over the cropped front hair and at the part.
    # These fine strands have their own length and growth direction.
    for _ in range(590 if kid else 397):
        a=rng.uniform(-1.08,1.08)
        if kid:
            h=rng.uniform(-.056,.046)
            length=-rng.uniform(.031,.167)*(.58+.66*np.exp(-((a+.31)/.34)**2))
            turn=rng.normal(.056,.126)
        else:
            h=rng.uniform(-.17,-.04)
            length=rng.uniform(.118,.261)
            turn=np.sign(a-.14)*rng.uniform(.075,.224)+rng.normal(0,.065)
        lift=rng.uniform(.66,1.77)
        path=[surface(a+turn*u,h+length*u,.14+lift*sin(pi*u)+.16*u) for u in np.linspace(0,1,6)]
        strand(path,rng.uniform(.014,.038),rng.choice([colors[1],colors[2],colors[3]]))
    # Short groups emerge from a common root then diverge slightly.
    # The leading hairs of the crop point across the forehead. Lin's
    # fine hairs sweep back from the part and curl toward either temple.
    for _ in range(139 if kid else 108):
        a=rng.uniform(-1.21,1.21)
        margin=rng.uniform(-.045,.089) if kid else rng.uniform(-.187,-.059)
        turn=rng.normal(.051,.142) if kid else np.sign(a-.14)*rng.uniform(.09,.295)
        reach=rng.uniform(-.177,-.103) if kid else rng.uniform(.134,.279)
        lift=rng.uniform(.89,2.73)
        for j in range(4):
            root=a+rng.normal(0,.013)
            slope=turn+rng.normal(0,.032)
            dist=reach*rng.uniform(.76,1.26)
            h=margin+rng.uniform(-.019,.019)
            path=[surface(root+slope*u,h+dist*u,.27+lift*sin(u*pi)+.33*u) for u in np.linspace(0,1,7)]
            strand(path,rng.uniform(.018,.049),rng.choice(colors[:3]))
    return guides

def undercoat(material,save):
    """Trichromatic root gradient, in meridian/density UVs shared by both grooms."""
    import bpy as b
    generator=np.random.default_rng(5971)
    u,v=np.meshgrid((np.arange(2048)+.5)/2048,(np.arange(512)+.5)/512)
    def periodic(n,turn):
        knots=generator.normal(0,1,n)
        return np.interp((u+turn*v+.00054*np.sin(19*v+u*14*pi))%1*n,
                         np.arange(n+1),np.r_[knots,knots[0]])
    # Fine clipped tips become sparse as they approach the temples. Preserve
    # several millimetres of weak coverage before reaching the solid hair mass.
    fibres=periodic(1893,.011)*.087+periodic(913,-.004)*.062
    groups=periodic(78,.009)*.039+periodic(261,-.017)*.034
    t=np.clip(v+(fibres+groups)*np.minimum(1,v*9),0,1)
    # At grazing angles, increase coverage gently before the first dark tufts.
    t=t*t*(3-2*t)
    t+=.22*t*(1-t)
    color=(1-t[:,:,None])*np.array([197,145,116])+t[:,:,None]*np.array([52,43,44])
    color*=1+np.clip(fibres[:,:,None],-.2,.27)*.53*np.minimum(1,v[:,:,None]*6)
    # Two separate halves, with padding at the seam. The boy's short
    # temple hair darkens gradually to the parietal ridge. Restricted
    # length and changing direction break up vertical stripes at the ear.
    side=np.clip((np.abs((u-.5)*tau)-.65)/.69,0,1)
    side=side*side*(3-2*side)
    phase=v*38+periodic(290,0)*.74
    clipped=periodic(1803,.043)*np.sin(phase)+periodic(1767,-.021)*np.cos(phase)
    detail=(clipped*.067+groups*.61)*side+fibres*(1-side)*.98
    q=np.clip(v+detail*np.minimum(1,v*8)+.043*np.sin(2*pi*u*17+v*6)*side,0,1)
    q=(1-side)*q*q*(3-2*q)+side*q**.61
    short=(1-q[:,:,None])*[197,150,120]+q[:,:,None]*[36,34,39]
    short*=1+np.clip(detail[:,:,None],-.25,.25)*.52*np.minimum(1,v[:,:,None]*8)
    color=np.vstack((color,short))
    img=b.data.images.new('PortraitRoots',2048,1024,alpha=True)
    # The same variable edge is sampled by Cycles, WebGL and HDRP.
    # Clamp the two halves at the seam to avoid bleeding across mip levels.
    def coverage(jitter):
        start=.193+.048*side+.037*np.sin(72*pi*u+.37)
        grain=np.clip(jitter*1.18+groups,-.154,.147)
        w=np.clip((v-start+grain)/.218+.5,0.,1.)
        return w*w*(3-2*w)
    opacity=np.vstack((coverage(fibres),coverage(detail)))
    img.alpha_mode='CHANNEL_PACKED'
    img.pixels.foreach_set(np.dstack((color/255,opacity)).astype('f').ravel())
    save(img)
    tree=material.node_tree
    tex=tree.nodes.new('ShaderNodeTexImage');tex.image=img
    p=tree.nodes.get('Principled BSDF')
    tree.links.new(tex.outputs[0],p.inputs['Base Color'])
    p.inputs['Roughness'].default_value=.62
    p.inputs['Specular IOR Level'].default_value=.21


def feather_roots(material):
    # For path tracing let the irregular leading edge reveal the actual
    # underlying skin. Keep the game texture opaque and depth-writing.
    tree=material.node_tree
    p=tree.nodes.get('Principled BSDF')
    uv=tree.nodes.new('ShaderNodeTexCoord')
    split=tree.nodes.new('ShaderNodeSeparateXYZ')
    rim=tree.nodes.new('ShaderNodeMapRange')
    rim.interpolation_type='SMOOTHSTEP'
    rim.inputs[1].default_value=0.047
    rim.inputs[2].default_value=.398
    tree.links.new(uv.outputs['UV'],split.inputs[0])
    scale=tree.nodes.new('ShaderNodeMath');scale.operation='MULTIPLY'
    scale.inputs[1].default_value=2.
    local=tree.nodes.new('ShaderNodeMath');local.operation='FRACT'
    tree.links.new(split.outputs[1],scale.inputs[0])
    tree.links.new(scale.outputs[0],local.inputs[0])
    tree.links.new(local.outputs[0],rim.inputs[0])
    # The offset undercoat intersects the translucent forehead near the
    # hairline. Let the individual fibres cast the shadow here, otherwise
    # the thin backing surface leaves a second line under the fringe.
    light=tree.nodes.new('ShaderNodeLightPath')
    shadow=tree.nodes.new('ShaderNodeMath')
    shadow.operation='MAXIMUM'
    tree.links.new(light.outputs['Is Shadow Ray'],shadow.inputs[0])
    tree.links.new(light.outputs['Is Diffuse Ray'],shadow.inputs[1])
    transmission=tree.nodes.new('ShaderNodeMixRGB')
    tree.links.new(shadow.outputs[0],transmission.inputs[0])
    tex=next(n for n in tree.nodes if n.type=='TEX_IMAGE' and n.image.name=='PortraitRoots')
    tufts=tree.nodes.new('ShaderNodeMixRGB')
    tufts.inputs[0].default_value=.78
    tree.links.new(rim.outputs[0],tufts.inputs[1])
    tree.links.new(tex.outputs['Alpha'],tufts.inputs[2])
    tree.links.new(tufts.outputs[0],transmission.inputs[1])
    at_crown=tree.nodes.new('ShaderNodeMapRange')
    at_crown.interpolation_type='SMOOTHSTEP'
    at_crown.inputs[1].default_value=.57
    at_crown.inputs[2].default_value=.85
    tree.links.new(local.outputs[0],at_crown.inputs[0])
    tree.links.new(at_crown.outputs[0],transmission.inputs[2])
    tree.links.new(transmission.outputs[0],p.inputs['Alpha'])
