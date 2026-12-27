"""Continuous facial depth and submental volume, in the outer-canthus frame (mm)."""
import numpy as np

def ramp(u):
    t=np.clip(u,0.,1.)
    return t*t*(3.-2.*t)

def refine(points,front,level,kid):
    # World axes are left, forward, up. A single smooth field deforms skin,
    # oral structures, cranial shell and all LOD and expression targets.
    x,y,z=points.T
    h=z-level
    depth=y-front
    a=abs(x+(4.3 if kid else -.64))
    face=ramp((depth+46)/48)
    cheek=ramp((depth+70)/53)
    def belt(center,radius):
        return np.exp(-((h+center)/radius)**2)
    def width(radius):
        return np.exp(-(a/radius)**4)
    lip=56 if kid else 63
    lower=ramp((-h-6)/47)
    mid=width(46 if kid else 49)
    nose=width(21)*belt(28 if kid else 32,17)
    pad=width(27)*belt(lip,14)
    chin=width(33)*belt(82 if kid else 96,17)
    # Profile views show a shorter nasal base, a distinct roll on each
    # lip and a shallow fold before the mandibular pad.
    y-=face*((2.96 if kid else 2.47)*lower*mid+(1.18 if kid else 1.33)*nose)
    y-=face*(.35 if kid else .34)*pad
    y+=face*width(18)*(.74*belt(lip-4.1,3.5)+.82*belt(lip+4.2,3.5)
                       -.79*belt(lip+12.8,4.3))
    y+=face*(.45 if kid else .62)*chin
    # Less triangular lower cheeks and a rounded transition to the throat.
    throat=ramp((-h-(54 if kid else 65))/21)
    angle=np.exp(-((depth+15)/22)**2)
    z-=throat*angle*width(46)*(1.93 if kid else 1.34)
    x+=np.tanh(x/19)*cheek*np.exp(-((a-42)/18)**2)*belt(59 if kid else 64,19)*(.74 if kid else .31)
    if kid:
        # Off-centre phone perspective exaggerates the rightward shift
        # from the nose to the mouth in 26. Retain the local asymmetry.
        x+=face*(-.21*pad-.38*nose+.12*lower)
        z+=face*(.25*nose-.67*pad)
        z-=cheek*(.63*chin+.62*lower*ramp((a-21)/22))
    else:
        # Natural rest relative to the lightly pressed pose of 30.
        z+=cheek*lower*(1.83+.27*ramp((-h-68)/24))
        z+=face*(-.72*nose+.07*pad)
        x+=face*(.08*nose+.37*pad-.06*lower)
    # The relaxed turn at 03:17 shows the upper lip just behind the nose.
    # Move the whole dental arcade with its lining, then blend the profile
    # into the lower chin. Keep the cheek wide behind the mouth corners.
    if kid:
        y+=face*width(36)*(9.13*belt(54,22)+1.22*belt(33,16)-.35*belt(87,14))
        z+=face*width(37)*(1.12*belt(54,15)+1.79*belt(85,14))
        z+=ramp((-h-57)/26)*cheek*(.86+1.62*ramp((a-13)/22))
        x+=ramp((h-9)/48)*np.tanh(x/39)*3.34
        x-=ramp((-h-51)/26)*cheek*np.tanh(x/29)*1.24
        z-=ramp((-h-41)/29)*ramp((depth+99)/47)*ramp((-depth+3)/35)*8.5
        # The top of the crop is about one eye-to-chin distance above the
        # eyes. Compress the vault behind the forehead without moving the lids.
        z-=ramp((h-17)/93)*(5.2+13.5*ramp((53-y)/60))
        y+=ramp((h-12)/52)*face*2.35
        y+=ramp((-y-36)/42)*ramp((h+38)/46)*9.6
    else:
        # In 05 the relaxed upper lip carries forward into the philtrum.
        y+=face*width(35)*(1.38*belt(60,19)+.47*belt(35,17))
        z-=face*(.21*pad+.71*chin)
        x+=cheek*(.46*lower-.42*np.tanh(x/21)*belt(53,23))
        z-=ramp((h-53)/66)*3.5
    # Restore the curved jaw arc measured from 26, 14 and the near
    # profile. Preserve the mental pad as the lowest point and lift the
    # submental plane gradually to the hyoid behind it.
    if kid:
        cheek_edge=np.exp(-((a-51)/14)**2)
        jaw=ramp((-h-36)/31)*ramp((depth+68)/30)
        z+=jaw*(.35+3.92*cheek_edge-.92*width(20))
        z+=ramp((-h-56)/19)*np.exp(-((depth+27)/20)**2)*3.07
        x-=jaw*2.86*np.tanh((x+3)/29)*np.exp(-((a-44)/22)**2)
        x+=cheek*(.21*lower+.14*nose)
        y+=face*width(25)*(1.87*belt(80,12)-1.05*belt(56,16))
        z+=face*(.75*nose+.17*pad)
    else:
        z-=cheek*lower*(.42+.78*ramp((-h-71)/19))
        x-=cheek*(.45*lower+.35*nose)
        y+=face*width(42)*(.51*belt(90,16)-.72*belt(62,17))
        y+=cheek*.73*np.exp(-((a-41)/15)**2)*belt(32,17)
    # In the levelled photo frame the inner corners sit lower than the
    # outer ones. Carry that slope across the upper lid, medial canthus
    # and sclera, without displacing the orbital arch or hair roots.
    radius=abs(x)
    lateral=np.exp(-((radius-(41 if kid else 43))/10)**2)*belt(-1,8)
    medial=np.exp(-((radius-16)/7)**2)*belt(1,7)
    z+=face*(lateral*(.55 if kid else .69)-medial*(.23 if kid else .56))
    x+=face*np.tanh(x/15)*(lateral*.34+medial*(.13 if kid else .49))
    # Keep the labial seal continuous across phonemes. A small lift
    # of the commissures follows the relaxed video and the half-smile.
    corner=np.exp(-((a-(17 if kid else 21))/8.3)**2)*belt(lip,11)
    if kid:
        x+=face*(1.01*np.tanh((x+3)/11)*corner-.45*nose)
        z+=face*(.43*corner+.34*nose+.12*pad)
        y-=face*width(28)*.42*belt(33,12)
        x-=cheek*lower*.39*ramp((-h-54)/18)
        z-=cheek*chin*1.17
    else:
        x+=face*(.62*pad-.50*nose+.57*np.tanh(x/10)*nose)
        z-=face*(.78*nose+.89*pad)
        z-=cheek*chin*1.64
        x-=cheek*chin*.64
    if kid:
        # Distribute the bend of the mandibular angle along the ramus.
        angle=np.exp(-((a-54)/10)**2-((depth+34)/23)**2)*ramp((-h-36)/26)
        x-=np.tanh(x/20)*angle*1.14
        z+=angle*.72
        z+=face*.44*pad
        x-=face*.27*nose
    else:
        x-=cheek*lower*ramp((-h-61)/26)*.4
        z-=face*.41*pad
        x+=face*(.33*pad-.33*nose)
    return points
