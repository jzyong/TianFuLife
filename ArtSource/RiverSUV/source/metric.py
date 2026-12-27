points=[p for name,(vs,*_) in parts.items() for p in vs if 'Mirror' not in name]
lims=[(min(q),max(q)) for q in zip(*points)]
print('Skin bounds before calibration',lims)
for name,(vs,*_) in parts.items():
    for i,(x,y,z) in enumerate(vs):
        if x<-.5:x=mix(-.5,-.925,(x+.5)/(lims[0][0]+.5))
        if x>3.3:x=mix(3.3,3.677,(x-3.3)/(lims[0][1]-3.3))
        if abs(y)>.928 and 'Mirror' not in name:
            y=copysign(mix(.928,.9405,(abs(y)-.928)/(lims[1][1]-.928)),y)
        if z>1.58:z=mix(1.58,1.638,(z-1.58)/(lims[2][1]-1.58))
        vs[i]=(x,y,z)
