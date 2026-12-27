"""Relief for the horizon only. Mapzen terrain tiles, USGS SRTM/GMTED2010.
See NOTICE.md. All coordinates share the local projection used by map.py.
Build with .cache/env/bin/python Tools/peaks.py from the repository root.
"""
import math, subprocess, struct
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from scipy.spatial import Delaunay
from scipy.ndimage import maximum_filter, minimum_filter
from PIL import Image

ROOT=Path('.cache/peaks/tiles')
ROOT.mkdir(exist_ok=True,parents=True)
out=Path('Project/Assets/Resources/Basin.bytes')
ZOOM=9
def pixel_lat(lat):return (1-np.arcsinh(np.tan(np.radians(lat)))/np.pi)*2**(ZOOM-1)
def lng_pix(lon):return (1+lon/180)*2**(ZOOM-1)
def fetch(key):
    x,y=key
    url=f'https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{ZOOM}/{x}/{y}.png'
    dst=ROOT/f'{ZOOM}-{x}-{y}.png'
    if not dst.exists():
        tmp=dst.with_suffix('.tmp')
        subprocess.run(['curl','-fsSL','--max-time','25','--retry','3','--retry-all-errors','-D',str(dst.with_suffix('.headers')),url,'-o',str(tmp)],check=True)
        with Image.open(tmp) as im:assert im.size==(256,256) and im.mode=='RGB'
        tmp.replace(dst)
    rgb=np.asarray(Image.open(dst)).astype('float64')
    # Terrarium altitude encoding. The PNG is a numeric field, not a texture.
    return rgb[:,:,0]*256+rgb[:,:,1]+rgb[:,:,2]/256-32768
def build():
    global ZOOM
    ZOOM=9
    xs=range(math.floor(lng_pix(102.05)),math.ceil(lng_pix(104.84)))
    ys=range(math.floor(pixel_lat(31.87)),math.ceil(pixel_lat(29.00)))
    keys=[(x,y) for x in xs for y in ys]
    print('Reading tiles',len(keys),xs,ys,flush=True)
    with ThreadPoolExecutor(max_workers=5) as worker:
        tiles=dict(zip(keys,worker.map(fetch,keys)))
    z=np.block([[tiles[x,y] for x in xs] for y in ys])
    rows,cols=np.indices(z.shape)
    lat=np.degrees(np.arctan(np.sinh(np.pi*(1-2*(ys.start+(rows+.5)/256)/2**ZOOM))))
    lon=((xs.start+(cols+.5)/256)/2**ZOOM-.5)*360
    east=(lon-104.0961)*96000
    north=(lat-30.4946298)*110865
    distance=np.hypot(east,north)
    ref=np.rint(np.median(z[distance<1300]))
    print('Local datum',ref,'m, DEM range',z.min(),z.max(),flush=True)
    # Isolated negative voids in the southern inland tiles. Retain all valid neighbours.
    for i,j in zip(*np.where(z<0)):
        local=z[max(0,i-2):i+3,max(0,j-2):j+3]
        z[i,j]=np.median(local[local>0])
    assert 380<ref<680 and 5500<z.max()<7000 and z.min()>0
    # Irregular TIN. Keep crests, passes and valley bottoms; refine where
    # linear interpolation misses a source elevation by too large an angle.
    w=z.shape[1]
    p=np.column_stack((east.ravel(),north.ravel()))
    edges=(cols==0)|(cols==w-1)|(rows==0)|(rows==len(z)-1)
    extrema=((z==maximum_filter(z,7))|(z==minimum_filter(z,7)))&(distance>5000)
    keep=edges|extrema|((rows%15==0)&(cols%15==0))
    for step in range(4):
        ix=np.flatnonzero(keep)
        geom=Delaunay(p[ix])
        print('vertices',len(ix),flush=True)
        if step==3:break
        from scipy.interpolate import LinearNDInterpolator
        proxy=LinearNDInterpolator(geom,z.ravel()[ix])(p).reshape(z.shape)
        err=np.nan_to_num(abs(proxy-z))
        threshold=np.maximum(6,distance*.00032)
        keep|=(err==maximum_filter(err,7-step*2))&(err>threshold)
    # Reconstruct the horizon at finer resolution in two belts. Retain
    # profile samples seen from the north and south ends of the game as
    # well as the middle, so the ridge shifts with the observer.
    coarse=np.column_stack((east.ravel()[ix],z.ravel()[ix],north.ravel()[ix]))
    belts=[(-129000,-86000,10000,82000),(8200,28700,-23700,24000)]
    ZOOM=11
    chunks=[]
    for a,b,c,d in belts:
        xs=range(int(lng_pix(a/96000+104.0961)),int(lng_pix(b/96000+104.0961))+1)
        ys=range(int(pixel_lat(d/110865+30.4946298)),int(pixel_lat(c/110865+30.4946298))+1)
        keys=[(x,y) for x in xs for y in ys]
        print('Ridge',len(keys),xs,ys,flush=True)
        with ThreadPoolExecutor(max_workers=5) as worker:
            tiles=dict(zip(keys,worker.map(fetch,keys)))
        elev=np.block([[tiles[x,y] for x in xs] for y in ys])
        iy,ixx=np.indices(elev.shape)
        y=(np.degrees(np.arctan(np.sinh(np.pi*(1-2*(ys.start+(iy+.5)/256)/2**ZOOM))))-30.4946298)*110865
        x=(((xs.start+(ixx+.5)/256)/2**ZOOM-.5)*360-104.0961)*96000
        keep=((elev==maximum_filter(elev,9))|(elev==minimum_filter(elev,9))|((iy%6==0)&(ixx%6==0)))
        for ex,ez in [(0,0),(-1620,7140),(-2200,-10700),(-3210,10025),(1800,5500)]:
            dist=np.hypot(x-ex,y-ez)
            alt=(elev-ref-84-dist*dist/12742000)/dist
            bins=(np.arctan2(x-ex,y-ez)*3100).astype(int)+10000
            tops=np.full(20000,-1.)
            np.maximum.at(tops,bins,alt)
            keep|=(alt==tops[bins])&(alt>.001)
        use=(x>=a)&(x<=b)&(y>=c)&(y<=d)&keep&(elev>0)
        chunks.append(np.column_stack((x[use],elev[use],y[use])))
        x,_,y=coarse.T
        coarse=coarse[(x<a)|(x>b)|(y<c)|(y>d)]
    samples=np.vstack([coarse]+chunks)
    geom=Delaunay(samples[:,[0,2]])
    # Encode SI units, local east/absolute elevation/local north. Upward winding in Unity.
    verts=samples.astype('<f4')
    tri=geom.simplices[:,::-1].astype('<i4')
    with out.open('wb') as f:
        f.write(struct.pack('<4sIIf',b'TIN1',len(verts),len(tri),ref))
        f.write(verts.tobytes())
        f.write(tri.tobytes())
    print(out,out.stat().st_size)
if __name__=='__main__':build()
