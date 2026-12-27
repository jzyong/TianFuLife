"""Compute the F3 terrain silhouette for the offline viewfinder guide.
Uses the exported faces, interpolating the actual visible angle on every
intersected edge. Buildings, vegetation and weather are deliberately omitted.
"""
from pathlib import Path
import struct, math, csv, json
import numpy as np

root=Path(__file__).resolve().parents[1]
def trace():
    raw=(root/'Project/Assets/Resources/Basin.bytes').read_bytes()
    magic,n,m,datum=struct.unpack_from('<4sIIf',raw)
    assert magic==b'TIN1' and len(raw)==16+12*(m+n)
    xyz=np.frombuffer(raw,'<f4',3*n,16).astype(float).reshape(n,3)
    triangles=np.frombuffer(raw,'<i4',3*m,16+12*n).reshape(m,3)
    edges=np.vstack([triangles[:,[i,(i+1)%3]] for i in range(3)])
    edges=np.unique(np.sort(edges,axis=1),axis=0)
    # World.GardenResidence and RidgeAudit.Roof, yaw about Unity +Y.
    c,s=math.cos(math.radians(-6)),math.sin(math.radians(-6))
    px,pz=-60-8.16*c+7.57*s,-54+8.16*s+7.57*c
    py=datum+32*3.25+.76+1.577
    x,h,z=xyz.T
    x-=px
    z-=pz
    d=np.hypot(x,z)
    apparent=h-py-d*d/12742000
    az=np.degrees(np.arctan2(x,z))%360
    # The western and eastern ranges do not straddle the north meridian.
    edges=edges[(d[edges]>2800).all(1)&(np.ptp(az[edges],axis=1)<180)]
    lo,hi=np.sort(az[edges],axis=1).T
    for left,right in [(255,320),(68,116)]:
        ids=np.flatnonzero((hi>=left)&(lo<=right))
        e=edges[ids]
        a,b=lo[ids],hi[ids]
        for tick in range(left*20,right*20+1):
            angle=tick/20
            i,j=e[(a<=angle)&(b>=angle)].T
            co,si=math.cos(math.radians(angle)),math.sin(math.radians(angle))
            r,l=x[i]*co-z[i]*si,x[j]*co-z[j]*si
            t=r/(r-l)
            distance=(x[i]+t*(x[j]-x[i]))*si+(z[i]+t*(z[j]-z[i]))*co
            rise=apparent[i]+t*(apparent[j]-apparent[i])
            top=np.argmax(rise/distance)
            height=h[i[top]]+t[top]*(h[j[top]]-h[i[top]])
            pitch=math.degrees(math.atan2(rise[top],distance[top]))
            assert 0<distance[top]<250000 and -1<pitch<6
            yield angle,round(pitch,3),round(distance[top]/1000,1),round(height)

if __name__=='__main__':
    rows=list(trace())
    with (root/'Reports/peaks/horizon.csv').open('w',newline='') as f:
        writer=csv.writer(f)
        writer.writerow(['heading_deg','elevation_deg','range_km','height_m'])
        writer.writerows(rows)
    page=root/'Reports/peaks/index.html'
    if page.exists():
        text=page.read_text()
        key='const horizon='
        start=text.index(key)+len(key)
        stop=text.index(';',start)
        page.write_text(text[:start]+json.dumps(rows,separators=(',',':'))+text[stop:])
    for row in rows:
        if row[0] in (277,285,288,301,91):print(row)
    for start,stop in [(255,320),(68,116)]:
        print('Highest angular point',max((row for row in rows if start<=row[0]<=stop),key=lambda row:row[1]))
