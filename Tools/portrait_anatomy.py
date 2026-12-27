"""Secondary anatomical forms in the newly triangulated capture. Units are mm."""
import numpy as np
from math import sin,cos,pi

def ramp(x):
    v=np.clip(x,0,1)
    return v*v*(3-2*v)

def gaussian(d,s):
    return np.exp(-(d/s)**2)

def smile(q,kid,lip=None):
    x,y,z=q.T
    xc=x-(1.2 if kid else 0)
    a=np.sqrt(xc*xc+1.76**2) if kid else abs(xc)
    d=y+(55.5 if kid else 65)
    width=17 if kid else 21
    commissure=gaussian(a-width,14)*gaussian(d,14)
    cheek=gaussian(a-34,20)*gaussian(y+27,20)
    left=1.+.058*np.tanh(xc*.14)
    result=q+np.column_stack([np.tanh(xc/12)*((7.42 if kid else 3.1)*commissure+1.45*cheek),
        left*((6.56 if kid else 3.76)*commissure+(4.47 if kid else 3.2)*cheek)+(0 if kid else .81*gaussian(a,14)*gaussian(d,10)),
        -2.4*commissure+2.55*cheek])
    # The lateral canthus and the lower lid rise together with the cheek.
    # Include the cornea in the same displacement so a smile keeps the seal.
    orbit=gaussian(a-(30 if kid else 32),15)*gaussian(y+3.9,8.8)
    result[:,1]+=orbit*(1.86 if kid else 1.13)
    result[:,0]+=orbit*np.tanh(xc/16)*(.53 if kid else .37)
    result[:,2]+=.43*orbit
    # The lower lip and chin follow a mild rotation about the mandibular joint.
    if kid and lip is not None:
        # Increase the gap at the centre of the smile without widening
        # the unexpressive, slightly open mouth during the profile turn.
        result[:,1]+=np.minimum(lip,0)*.213+lip
        result[:,1]-=1.02*gaussian(a-8.4,5.6)*gaussian(d+2.7,5.8)*ramp(-lip/2.8)
        result[:,2]+=lip*.182
    area=gaussian(y+48,13)*gaussian(a-21,9)
    result[:,2]-=area*gaussian(a-20+.34*(y+44),1.7)*.55
    return result

def press_lips(q):
    """Lin's closed, gently pressed lips in 30. Keep the dental seal intact."""
    x,y,z=q.T
    local=y+65
    a=abs(x)
    chin=gaussian(local+17,19)*gaussian(x,26)
    mouth=np.exp(-(x/32)**4-(local/15)**2)
    corner=gaussian(a-19,8)*gaussian(local,9)
    body=gaussian(local,6)*gaussian(a,19)
    out=q.copy()
    out[:,0]+=.84*mouth+.23*chin-.66*np.tanh(x/14)*corner
    out[:,1]-=3.94*mouth+1.02*chin+.24*local*body
    out[:,2]+=.54*chin-.62*body-.41*corner
    out[:,1]-=1.05*gaussian(y+37,14)*gaussian(x,15)
    return out

def jaw(p,kid,top,bottom):
    # 05:21, 05:31 and 05:36 constrain the opening. The smile apex increases
    # the central lip separation by about 9 mm at the calibrated eye span.
    if not kid:return np.zeros(len(p))
    x,y,z=p.T
    a=abs(x-1.2)
    u=gaussian(a,14)
    lower=-6.0*ramp((-y-52)/10)*ramp((67-a)/39)
    upper=3.64*gaussian(y+54,8)*u
    out=lower+upper*ramp((y+57)/4)
    out[top]=3.71*u[top]
    # Broad, rounded lower vermilion in the laughing pose. Ease into
    # the corners instead of forming a point beneath the incisors.
    out[bottom]=-5.95*np.exp(-(a[bottom]/15.9)**3)
    out[top[0]]=out[top[-1]]=0
    return out

def detail(q,kid):
    x,y,z=q.T
    a=abs(x-(1.86 if kid else .55));smooth=ramp((z+16)/20)
    offset=np.zeros_like(q)
    # Restore the roundness of the cheeks and transition to the jaw angle.
    offset[:,0]=np.tanh(x/18)*gaussian(y+(51 if kid else 54),28)*ramp((abs(x)-22)/26)*(1.64 if kid else .94)
    offset[:,2]=gaussian(a-37,19)*gaussian(y+33,25)*(2.11 if kid else .93)
    offset[:,1]=-gaussian(a-38,21)*gaussian(y+66,29)*(1.25 if kid else .52)
    # U-shaped support around the bony chin; soften the labiomental groove.
    h=55.5 if kid else 65
    b=y+h
    offset[:,2]+=gaussian(a,18)*(2.38*gaussian(b+21,11)-.95*gaussian(b+11,3.8))
    offset[:,1]-=1.1*gaussian(a,25)*gaussian(b+32,12)
    # Paired philtrum columns and a soft, double-peaked vermilion border.
    w=(16.8 if kid else 21.)
    mouth=1-ramp((a-w*.55)/(w*.47))
    seam=b+.66*(a/w)**2+.44*gaussian(a,2.5)
    cupid=seam-.84*gaussian(a-4,2.7)
    offset[:,2]+=mouth*((.54 if kid else .84)*gaussian(cupid-2.45,2.54)+(.74 if kid else .99)*gaussian(seam+3.8,2.85)
         -.28*gaussian(seam,.96)-.29*gaussian(cupid-6.1,1.48))
    offset[:,2]+=(.32*gaussian(a-3.5,1.82)-.16*gaussian(a,2.9))*gaussian(b-10,6)
    offset[:,2]-=(.34 if kid else .62)*gaussian(a-w,2.55)*gaussian(b+1,2.1)
    # Alar grooves, paired nostril recesses, soft columella, nasal tip break.
    na=a-(8.05 if kid else 10.4)
    nh=y+(32.8 if kid else 39.9)-.12*a
    recess=gaussian(na,3.25)*gaussian(nh,1.52)
    offset[:,2]+=(.85 if kid else .99)*gaussian(na-3,4.2)*gaussian(nh-3.3,4.8)-(.32 if kid else .76)*recess
    offset[:,2]-=(.41 if kid else .47)*gaussian(na-6+.19*nh,2.25)*gaussian(nh-1,4.9)
    offset[:,2]+=.66*gaussian(a,2.68)*gaussian(nh,2.6)
    offset[:,2]-=.81*gaussian(a,8)*gaussian(nh-10.2,6)
    offset[:,1]+=.48*recess
    # Eyelid roll, tarsal crease and subtle lower lid shelf. Evaluate depths
    # along the measured eye rims rather than using a generic eye aperture.
    for upper,lower in [([33,246,161,160,159,158,157,173,133],[33,7,163,144,145,153,154,155,133]),
                        ([362,398,384,385,386,387,388,466,263],[362,382,381,380,374,373,390,249,263])]:
        t=q[upper];l=q[lower]
        d=x-(t[0,0]+t[-1,0])*.5;size=(t[-1,0]-t[0,0])*.5
        mask=1-ramp((abs(d)/size-.55)/.57)
        up=y-np.interp(x,t[:,0],t[:,1])
        down=np.interp(x,l[:,0],l[:,1])-y
        offset[:,2]+=mask*(.55*gaussian(up-.9,1.24)-.52*gaussian(up-3.2,1.04)
                         +.49*gaussian(down-1.3,1.72)-.19*gaussian(down-4.4,2.21))
    # Nasolabial transition, infraorbital support and inner brow ridge.
    offset[:,2]+=.76*gaussian(a-22,15)*gaussian(y-15,7)
    offset[:,2]+=1.2*gaussian(a-28,13)*gaussian(y+11,8)
    offset[:,2]-=(.22 if kid else .41)*gaussian(a-(14 if kid else 17)+.42*(y+(35 if kid else 41)),2.6)*gaussian(y+(43 if kid else 50),12)
    offset[:,2]*=smooth
    return offset

def dental(shell,world,kid):
    if not kid:return
    # A compact oral cavity and two curved rows of teeth, behind the lip seal.
    shell.oval(world([1,-56,7]),(23,4.6,11),'351618',40,20)
    shell.oval(world([1,-61,10]),(14,3.5,3.6),'863c41',32)
    for side in (-1,1):
        for j,(x,w) in enumerate([(3.05,3.),(8.55,2.38),(12.9,2.),(16.8,1.85)]):
            z=16.81-.031*x*x
            shade=['c1a890','baa08b','a48975','947362'][j]
            # Rounded corners on the incisal edges, a little individual variation.
            rows=[]
            for dy,r in [(-.06,.5),(.06,.8),(.29,.95),(.7,1.),(2.6,1.),(4.5,.92),(6.2,.74)]:
                arc=[]
                for a in np.linspace(0,2*pi,18,endpoint=False):
                    dx=w*r*np.sign(cos(a))*abs(cos(a))**.67
                    dz=1.59*r*np.sign(sin(a))*abs(sin(a))**.56
                    arc.append(world([1+side*x+dx,-55.31+j*.41+dy+.09*side,z+dz-.07*x*side*dx]))
                rows.append(arc)
            shell.grid(rows,shade,reverse=True)


def pigment(x,y,kid):
    a=abs(x-(1.86 if kid else .55))
    g=gaussian
    b=y+(55.5 if kid else 65)
    w=17 if kid else 21.4
    lip=1-ramp((a-w*.66)/(.38*w))
    line=b+1.42*(a/w)**2+.52*g(a,2.1)
    yield 'UpperLip','915154',.094*lip*g(line-1.95-.75*g(a-4,2.3),2.4)
    yield 'Vermilion','c47e85',.121*lip*g(line+3.6,2.6)
    yield 'Commissure','5b302b',(.053 if kid else .152)*g(a-w,2.6)*g(b+1.35,1.72)
    yield 'LipSeal','401f20',.103*lip*g(line,.66)
    yield 'Ala','7e4536',.077*g(a-(13.5 if kid else 16.9)+.12*(y+33),1.87)*g(y+(31 if kid else 37),4.55)
    yield 'Vascular','bd6c5a',.08*g(a-28,18)*g(y+29,10)
    # Reduce doubled shadows where a dark photographic fold already
    # receives occlusion from the high-resolution alar and lip geometry.
    if kid:
        yield 'Columella','e3aa87',.23*g(a,11)*g(y+34.8,3.6)
        yield 'ChinBounce','dea483',.115*g(a,24)*g(y+63,12)
    else:
        yield 'AlarShadow','6d382c',.23*g(a-10,3.48)*g(y+38.2,1.23)
    yield 'TearTrough','a26751',.072*g(a-(27 if kid else 29),12)*g(y+7.2,3.2)
    yield 'Orbit','694037',.092*g(a-(26 if kid else 30),12)*g(y-6,3.43)
    yield 'BrowRoot','412d27',(.122 if kid else .204)*g(a-(32 if kid else 33),16)*g(y-(20 if kid else 17)+.010*(a-30)**2,3.5)
