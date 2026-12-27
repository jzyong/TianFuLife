def back(w,z,d=0):
    q=abs(w)/782
    y=sample([(330,3581),(365,3620),(514,3660),(577,3669),(620,3677),(674,3642),(733,3641),(786,3665),(870,3626),(975,3612),(1007,3642),(1092,3652),(1121,3647),(1130,3563),(1174,3535)],z)
    return mix(y,3535,q**2.6)-67*ease(381,246,abs(w))*ease(782,845,z)*ease(1006,986,z)+d,w,z
part('07 Tailgate.Skin')
grid([[back(w,z) for z in sorted(set(span(596,1174,49)+[620,674,734,782,801,976,990,1007,1117,1121,1126,1130]))] for w in span(-782,782,86)],P)
grid([[back(w,z,2) for z in [330,350,400,486,502,544,574,601]] for w in span(-782,782,45)],T)
grid([[(mix(back(w,1174)[0],hatch(w/782,0).x,t),w,1174+23*t*(w/782)**2) for t in span(0,1,6)] for w in span(-782,782,42)],P)
for s,key in sides:
    def aft(y,z,d):return back(y*s,z,d)
    part('07 Tailgate.Join')
    tube([aft(y,715,3) for y in span(0,602,28)]+[aft(623,716,3),aft(641,727,3)]+[aft(645,z,3) for z in span(743,1080,38)],2.15,D)
    disc(aft(334,667,4),aft(334,667,1),10,T,22)
    disc(aft(334,667,6),aft(334,667,4),8,P,22)
    panel([(759,604),(785,586),(780,775),(765,798),(739,801)],lambda y,z,d:aft(y,z,12+d),K,22,13)
    tube([aft(760,z,17) for z in span(627,776,17)],10,'Red')
    part('06 Lighting.Tail '+key)
    # Faceted L-shaped light pipes running up the D-pillars
    stations=[(965,663,3583,22),(982,689,3579,63),(1007,699,3576,77),(1060,702,3567,79),(1140,702,3540,72),(1188,719,3497,66),(1260,710,3402,53),(1391,676,3258,42),(1482,649,3128,31),(1515,654,3077,14)]
    for fac,k,c in [(1,7,'Red')]:
        loft([[(x+k+u*wid*fac,s*(w+v*wid*fac),z+k*.24) for u,v in [(0,-1),(.27,-.93),(.35,-.8),(.29,.31),(.09,.92),(-.14,1.08),(-1.13,1.26),(-1.34,.6),(-1.24,-1)]] for z,w,x,wid in stations],c)
    for f,r,ma in [(-.57,7,'Stop'),(.47,5,'Red')]:
        tube([(x+.35*wid+13,s*(w+wid*f),z) for z,w,x,wid in stations[1:]],r,ma,10,False,4)
    for (z,w,x,q),(Z,W,X,Q) in zip(stations[2:],stations[3:]):
        for t in span(.1,.95,max(1,int((Z-z)/10))):
            j=mix(q,Q,t)
            tube([(mix(x,X,t)+.307*j+8.4,s*(mix(w,W,t)+j*u),mix(z,Z,t)) for u in (-.4,.29)],1.6,'Stop',5)
    panel([(431,963),(470,1008),(637,1021),(646,969)],lambda y,z,d:aft(y,z,d+7),K,32,8)
    tube([aft(y,z,18) for y,z in [(477,984),(515,988),(580,994),(638,1002)]],6,'Stop',8,False,4)
    part('07 Tailgate.Diffuser')
    grid([[aft(y,z,d) for z,d in [(336,9),(359,22),(468,20),(526,14),(543,4)]] for y in span(0,741,24)],K)
    tip=rounded([(-138,-41),(115,-41),(143,-31),(119,41),(-113,41)],24,6)
    def endcap(u,v,k,d):return (3610-0.23*u+d,s*(558+u*k),426+v*k)
    for c,seq in [(D,[(.01,-33),(.85,-32),(.86,21)]),(C,[(.84,16),(.86,24),(.9,27),(.98,27),(1.04,25),(1.06,16),(1.07,-24)])]:
        grid([[endcap(u,v,k,d) for k,d in seq] for u,v in tip],c,False,True)
    tube([(3600,s*(559+42*cos(t)),426+22*sin(t)) for t in span(0,tau,27)[:-1]],2.5,M,6,True)
part('07 Tailgate.Diffuser')
grid([[back(y,z,d) for z,d in [(329,27),(388,30),(488,27),(503,23),(519,12)]] for y in span(-335,335,23)],T)
tube([back(y,581,7) for y in span(-121,121,12)],7,M)
part('03 Details.Tail plinth')
box((3552,0,889),(30,474,166),K,13)
box((3570,0,889),(10,451,143),T,4)
part('07 Tailgate.Spoiler')
loft([[(x-68*u*u,u*665,z-22*u*u) for x,z in [(2924,1573),(3038,1571),(3220,1554),(3243,1547),(3235,1535),(3186,1515),(3099,1508),(2960,1538)]] for u in span(-1,1,29)],P)
tube([(3238-68*u*u,665*u,1530-22*u*u) for u in span(-.38,.38,21)],6,'Red')
tube([hatch(u,.853)+V((6,0,3)) for u in span(-.54,.25,15)],6,T)
for i in range(9):
    tube([hatch(u,.1+.075*i)+V((2,0,1)) for u in span(-.83,.83,20)],.48,M,4)
for s,key in sides:
    part('06 Lighting.Return '+key)
    grid([[(x+u*q,s*(w+v*q),z) for u,v in [(.03,1.02),(-.1,1.14),(-.47,1.23),(-1.11,1.21),(-1.37,1.02)]] for z,w,x,q in stations],'Red')
    tube([(x-.55*q,s*(w+1.26*q),z) for z,w,x,q in stations[1:]],4.3,'Stop',8,False,4)
disc(hatch(.205,.853),hatch(.205,.853)+V((12,0,9)),14,K,16)
