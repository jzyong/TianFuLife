"""Read categorical observations from ESA WorldCover v200 by COG byte range.
Input class codes are physical land cover data. No web imagery at runtime.
Output RG is fractional urbanisation and water coverage in 10 m grid cells.
"""
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import subprocess, zlib
import numpy as np
import tifffile

cache=Path('.cache/peaks')
cache.mkdir(parents=True,exist_ok=True)
url='https://esa-worldcover.s3.amazonaws.com/v200/2021/map/ESA_WorldCover_10m_2021_v200_N30E102_Map.tif'
def fetch(key,a,b):
    dst=cache/key
    if not dst.exists() or dst.stat().st_size!=b-a:
        subprocess.run(['curl','-fsSL','--retry','2','--max-time','60','-r',f'{a}-{b-1}',url,'-o',str(dst)],check=True)
    assert dst.stat().st_size==b-a
    return dst.read_bytes()
fetch('cover.head',0,131072)
with tifffile.TiffFile(cache/'cover.head') as ds:
    plane=ds.pages[0]
    assert plane.shape==(36000,36000) and plane.tilewidth==1024 and plane.compression==8
    assert plane.tags[33922].value[3:5]==(102,33)
    starts=plane.dataoffsets
    lengths=plane.databytecounts
def strip(y):
    def sample(i):
        off=starts[i]-start
        return np.frombuffer(zlib.decompress(data[off:off+lengths[i]]),np.uint8).reshape(1024,1024)
    j=y*36+22
    start=starts[j]
    data=fetch(f'cover-{y}',start,starts[j+4]+lengths[j+4])
    return np.hstack([sample(i) for i in range(j,j+5)])
with ThreadPoolExecutor(max_workers=5) as pool:
    grid=np.vstack(list(pool.map(strip,range(27,32))))
ix=np.floor((104.0961+(np.arange(2560)*10-14395)/96000-102)*12000).astype(int)-22*1024
iz=np.floor((33-30.4946298-(np.arange(4096)*10-20475)/110865)*12000).astype(int)-27*1024
assert min(ix.min(),iz.min())>=0 and max(ix.max(),iz.max())<5120
codes=grid[np.ix_(iz,ix)]
print(np.unique(codes,return_counts=True))
lut=np.zeros((256,2),np.uint8)
for k,v in {10:8,20:32,30:58,40:89,50:228,60:131,70:130,80:0,90:34,95:32,100:64}.items():
    lut[k]=(v,255 if k==80 else 0)
coverage=lut[codes]
assert (codes==80).sum()>30000 and (codes==50).sum()>500000
coverage.tofile('Project/Assets/Resources/Plain.bytes')
