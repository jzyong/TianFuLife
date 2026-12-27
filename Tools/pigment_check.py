"""Compare motion-compensated paint contrast from the uncompressed HDRP player."""
from pathlib import Path
import re
import sys
import numpy as np

def sample(path,road):
    cam=np.loadtxt(path/(road+'.csv'),delimiter=',',skiprows=1)
    frame=np.memmap(path/(road+'.rgb'),dtype=np.uint8,mode='r').reshape(108,216,896,3)
    if cam.shape!=(108,9) or not np.array_equal(cam[:,0],np.arange(108)):
        raise ValueError(f"Incomplete trajectory {path}/{road}")
    # Track fixed points on the ground with the projection measured by Unity.
    # With fixed pitch and no bank, y is affine in 1/(z+height*tan(pitch)).
    pitch=2.8875 if 'tianfu' in road else 3.25
    far=cam[:,3:6,None,None]
    near=cam[:,6:9,None,None]
    tilt=np.deg2rad(7)
    offset=2.516*np.tan(tilt)
    t=np.arange(108)[:,None,None]
    result=[]
    for distance in (np.arange(49,81,.25),np.arange(96,150,.25)):
        z=distance[None,None,:]-cam[:,1,None,None]
        # Two centre lane dashes, then the continuous white shoulder. Integrate
        # the band against nearby asphalt. The old shoulder sits only 20 cm
        # inside the curb, so both reference and edge samples stay on the road.
        inset=.2 if path.name =="before" else .36
        for offset_x in ([0.,1.],[2.-inset/pitch]):
            edge=len(offset_x)==1
            rise=((.047 if edge else .048)-.024) if path.name=='before' else 0.
            # Invert the depth relation for a stripe elevated by rise above
            # the reference plane. The image ordinate is equivalent to that
            # of a point on the reference plane scaled about the camera.
            scale=2.516/(2.516-rise)
            u=(1/(z*scale+offset)-1/(120+offset))/(1/(50+offset)-1/(120+offset))
            left,right,y=far.transpose(1,0,2,3)+(near-far).transpose(1,0,2,3)*u
            left=448+(left-448)*scale;right=448+(right-448)*scale
            ppm=(right-left)/pitch
            x=left+np.asarray(offset_x)[None,:,None]*(right-left)
            def band(delta):
                xx=x+delta*ppm-.5
                yy=y-.5
                ix=np.floor(xx).astype(int)
                iy=np.floor(yy).astype(int)
                dx=xx-ix;dy=yy-iy
                def read(shift):
                    return (frame[t,iy+shift,ix,1]*(1-dx)+frame[t,iy+shift,ix+1,1]*dx)
                return read(0)*(1-dy)+read(1)*dy
            contrast=sum(band(j*.015) for j in range(-9,10))/19
            reference=range(-15,-7) if edge else (-12,-11,-10,-9,9,10,11,12)
            contrast-=sum(band(j*.04) for j in reference)/8
            moving=contrast[18:]
            result.append((np.mean(np.abs(np.diff(moving,2,axis=0))),np.mean(moving),np.std(contrast[:18],axis=0).mean()))
    return np.array(result)

def validate(root,scene,*checks):
    log=(root/scene/"player.log").read_text(errors="replace")
    if re.search(r"Exception:|Shader error|Assertion failed",log):
        raise ValueError(f"Runtime error in {scene}")
    for pattern in checks:
        if not re.search(pattern,log,re.M):
            raise ValueError(f"{scene}: missing {pattern}")
    print(scene,"OK")


if __name__=="__main__":
    reports=Path(__file__).resolve().parents[1]/"Reports"
    base=reports/(sys.argv[1] if len(sys.argv)>1 else "pigment")
    before=reports/"pigment"/"before"
    validate(base,"joint",r"^INK joints [1-9]\d* reversed \d+ breaks 0$",r"^INK COMPLETE")
    validate(base,"trips",r"^TRIP starts 13 pairs 13",r"^TRIP pass .*blocked True clear True .*returned True error 0\.00",
             r"^TRIP speed .*warning True",r"^TRIP fleet 5",r"^AUDIT market visits 4 barriers 4 cameras 4 return True")
    validate(base,"district",r"^DISTRICT shoulders [1-9]\d* broken 0",r"^DISTRICT bends .*gaps 0 drops 0",
             r"^DISTRICT walk True return True",r"^DISTRICT COMPLETE")
    validate(base,"driveplus",r"^PLUS COMPLETE failures=0")
    validate(base,"handling",r"^HANDLING WanAn parked True .*hard 0",r"^HANDLING COMPLETE")
    validate(base,"roam",r"^ROAM walk True clear True boarded True",r"^ROAM COMPLETE")
    validate(base,"orchard",r"^SHOP route True .*parked True",r"^SHOP paid True visible True .*boarded True stowed 3",r"^SHOP COMPLETE")
    for road in ("tianfu2","dingan2","tianfu0","dingan0"):
        print(road)
        now=sample(base/"joint",road)
        if not np.all(np.isfinite(now)) or now[:,1].min()<10:
            raise ValueError("Missing paint signal")
        if not before.is_dir():
            print("No legacy raw capture, skipping comparison. Current metrics:",now)
            continue
        csv=road+".csv"
        if not np.allclose(np.loadtxt(before/csv,delimiter=",",skiprows=1),
                           np.loadtxt(base/"joint"/csv,delimiter=",",skiprows=1),rtol=0,atol=.02):
            raise ValueError("Camera trajectories differ")
        ref=sample(before,road)
        for name,a,b in zip(("near dash","near edge","far dash","far edge"),ref,now):
            print("%s  %.3f -> %.3f (%+.1f%%) mean %.1f -> %.1f  stopped %.3f -> %.3f"%
                  (name,a[0],b[0],100*(b[0]/a[0]-1),a[1],b[1],a[2],b[2]))
            if b[0]>=a[0] or b[1]<.8*a[1]:
                raise ValueError(f"{road} {name}: unstable or faint")
