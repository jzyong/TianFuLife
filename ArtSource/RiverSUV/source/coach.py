# Reference stations derived from lateral 12867794. 785 px between axle centres.
axles=[0,2779]
sides=[(1,'R'),(-1,'L')]
def sill(x):return 443+80*sat((x-360)/2070)+75*ease(3060,3535,x)-37*ease(-380,-790,x)
def bottom(x):return 247+26*sat(x/2500)+31*ease(-340,-790,x)+57*ease(3150,3535,x)
def waist(x):return sample([(-790,968),(-436,1019),(210,1080),(540,1110),(1490,1162),(2440,1198),(3010,1210),(3300,1204),(3535,1174)],x)
def topw(x):return sample([(-790,795),(-370,852),(280,855),(540,845),(1600,828),(2860,816),(3230,811),(3535,782)],x)
def dist(x):return min(abs(x),abs(x-2779))
def side(x,z):
    h=waist(x);t=h-z;d=dist(x)
    w=topw(x)
    end=ease(-790,-469,x)**.34*ease(3535,3150,x)**.295
    mid=ease(260,755,x)*ease(2510,2100,x)
    b=sill(x)
    # Soft shoulder, upper character break, concave lower door and outward return
    v=sample([(0,0),(18,19),(41,40),(75,60),(89,65),(96,67),(104,65),(165,58),(245,49),(355,45),(480,43),(800,40),(1000,23)],max(0,t))
    u=sample([(-300,-2),(-180,15),(-20,31),(12,32),(102,21),(128,17),(138,14),(158,3),(260,-9),(350,-13),(430,-10),(515,0)],z-b)
    f=ease(725,440,hypot(d,max(z-354,0)))
    body=w+v+(u*mid)+(929-w-v)*f+(23*ease(-305,-720,x)+41*ease(3130,3450,x))*ease(0,65,t)
    body-=sat(1-(z-bottom(x))/125)**2*21
    body=min(933,body)
    return mix(w,body,end)
def op(x):
    d=dist(x)
    return 355+sqrt(max(0,445**2-d*d)) if d<445 else bottom(x)
def xs(a,b):
    q=span(a,b,max(4,round((b-a)/18)))
    if a==-790:q.extend([-789.75,-789,-787,-781])
    if b==3535:q.extend([3526,3532,3534,3534.75])
    for x in axles:
        q.extend(x+445*cos(t) for t in span(0,pi,72)[1:-1] if a<x+445*cos(t)<b)
        q.extend(p for p in [x-445.1,x-444.99,x+444.99,x+445.1] if a<p<b)
    return sorted(set(q))
def flank(s,x,z,k=0):return x,s*(side(x,z)+k),z
for s,key in sides:
    part('01 Shell.Flank '+key)
    for start,end in [(-790,492),(492,1585),(1585,2678),(2678,3535)]:
        rows=[];trim=[]
        for x in xs(start,end):
            h=waist(x);low=op(x);base=max(low,sill(x))
            # Pack sample rows near the two break lines
            zs=[mix(h,base,t) for t in [0,.012,.032,.06,.096,.124,.138,.147,.156,.17,.19,.22,.27,.34,.41,.49,.56,.64,.71,.748,.77,.78,.79,.8,.817,.84,.88,.93,.98,1]]
            rows.append([flank(s,x,z) for z in zs])
            trim.append([flank(s,x,mix(base,low,t),k) for t,k in [(0,0),(.018,4),(.05,6),(.19,7),(.68,7),(.87,4),(.975,-1),(1,-11),(1,-60)]])
        grid(rows,P);part('02 Trim.Skirting '+key)
        strip=[]
        for row in trim:
            if row[0][2]-row[-1][2]>.3:strip.append(row)
            else:
                if len(strip)>1:grid(strip,T)
                strip=[]
        if len(strip)>1:grid(strip,T)
        part('01 Shell.Flank '+key)
    part('02 Trim.Arches '+key)
    for cx in axles:
        rings=[];liner=[]
        for j in range(-3,84):
            ang=sat(j/80)*pi;v=max(0,-j,j-80)/3
            def polar(r,w):
                x=cx+r*cos(ang);z=mix(355+r*sin(ang),bottom(x)-4,v)
                return (x,s*w,z)
            rings.append([polar(r,w-v*v*9) for r,w in [(414,670),(412,899),(414,931),(418,938),(425,940.5),(461,940.5),(467,939),(470,932),(479,907),(457,885),(445,686)]])
            liner.append([polar(410,672),polar(411,910)])
        loft(rings,T);grid(liner,D)
        tube([polarPt for polarPt in [row[6] for row in rings]],1.5,R,6)
        # Stamped painted lip trailing into panel
        rows=[]
        for t in span(.143,pi-.143,81):
            row=[]
            for r,k in [(466,6),(470,7),(474,7),(490,5),(503,1.5),(512,-.3)]:
                x=cx+r*cos(t);z=355+r*sin(t)
                row.append(flank(s,x,max(z,sill(x)+1),k))
            rows.append(row)
        grid(rows,P)
    part('02 Trim.Sill inlay '+key)
    grid([[flank(s,x,303+.024*x+(dz+15)*ease(535,713,x)*ease(2242,2130,x),k*ease(535,690,x)*ease(2242,2130,x)) for dz,k in [(-15,8),(1,19),(7,21),(10,20),(23,13),(27,6)]] for x in span(534,2245,46)],M)
    tube([flank(s,x,sill(x)+3,2) for x in span(461,2318,70)],2.3,R)
    part('03 Details.Door joints '+key)
    for seq in [[(549,1109),(486,1020),(475,927),(510,481),(526,361),(566,249)],[(1630,1169),(1590,1015),(1577,744),(1589,471),(1624,264)],[(2692,1205),(2684,1015),(2678,800)],[(-788,833),(-621,811),(-333,691)],[(3118,696),(3295,878),(3535,1083)]]:
        tube([flank(s,x,z,1.6 if z>sill(x) else 8) for x,z in curve(seq,24)],1.77,D,8)
    if s>0:
        tube([flank(s,x,z,1) for x,z in rounded(rect(2935,987,240,164),61,9)],1.9,D,8,True)
    for cx in [1412,2422]:
        z=waist(cx)-127;w=side(cx,z)
        grid([[(cx+rx*cos(t),s*(w+k),z+rz*sin(t)) for t in span(0,tau,40)[:-1]] for rx,rz,k in [(71,46,-8),(66,45,1),(59,40,4),(36,27,1),(3,2,-1)]],M,True)
        loft([[(cx+i,s*(w+off+sin(t)*d),z+h*cos(t)) for t in span(0,tau,16)[:-1]] for i,d,h,off in [(-119,4,6,1),(-108,16,14,11),(-91,19,19,17),(-78,15,19,28),(-30,11,18,36),(62,12,18,34),(86,18,17,22),(105,15,14,12),(117,6,6,4)]],C)
        tube([(cx+i,s*(w+v),z+7) for i,v in [(-96,34),(-60,45),(0,47),(61,45),(94,32)]],4,P,8,False,5)
        box((cx+54,s*(w+46),z-2),(16,3,6),R,1)
    panel([(308,955),(377,959),(373,936),(344,924),(311,934)],lambda x,z,d:flank(s,x,z,d+6),C,9,3)
# Bonnet with twin converging ridges and a depressed channel
def hood(u,t):
    x=mix(-887+97*u*u,342+198*u*u,t)
    w=topw(x);q=abs(u)
    h=waist(x)+(1-q*q)*mix(-5,22,t)+sin(pi*t)*30*(1-q*q)
    h+=sample([(0,19),(.28,18),(.44,16),(.51,11),(.565,-3),(.595,-5),(.62,-1),(.81,6),(.88,9),(.93,6),(1,0)],q)*sin(pi*t)**.64
    return x,w*u,h
part('01 Shell.Bonnet')
grid([[hood(u,t) for u in span(-1,1,97)] for t in span(0,1,44)],P)
for s,key in sides:
    tube([V(hood(s*(.72+.18*ease(0,.76,t)),t))+V((0,0,1)) for t in span(0,1,55)],2.05,D)
tube([hood(u,0) for u in span(-1,1,93)],2.4,D)
# Roof and daylight opening
def roof(u,t):
    x=mix(1125+131*u*u,3100-107*u*u,t)
    return x,u*(660+17*sin(pi*t)),1600+12*sin(pi*t)-27*u*u-24*t**3
def glassw(x,z):
    return topw(x)-.302*(z-waist(x))-.000157*(z-waist(x))**2
def wind(u,t):
    a=V(hood(u,1));b=V(roof(u,0))
    p=a.lerp(b,t);p.x-=sin(pi*t)*(46-10*u*u);p.z+=sin(pi*t)*24
    p.y=mix(p.y,u*glassw(p.x,p.z),sin(pi*t)**2)
    return p
def hatch(u,t):
    a=V((3535-112*u*u,782*u,1174+23*u*u));b=V(roof(u,1))
    p=a.lerp(b,t);p.x+=27*sin(pi*t);p.z+=13*sin(pi*t);return p
part('01 Shell.Roof')
grid([[roof(u,t) for u in span(-1,1,41)] for t in span(0,1,32)],P)
part('04 Glass.Panoramic')
for a,b in [(.045,.421),(.43,.826)]:
    grid([[V(roof(u,t))+V((0,0,4)) for u in span(-.83,.83,28)] for t in span(a,b,18)],K)
for fn,label,mat in [(wind,'Windscreen',G),(hatch,'Hatch', 'Smoke')]:
    part('04 Glass.'+label)
    grid([[fn(u,t) for u in span(-1,1,60)] for t in span(0,1,25)],mat)
    for a,b,c in [(0,.042,K),(.935,.96,K),(.96,1,P)]:
        grid([[fn(u,t)+V((-1 if fn==wind else 1,0,1)) for u in span(-1,1,54)] for t in span(a,b,4)],c)
    for s,key in sides:
        grid([[fn(s*u,t)+V((0,s*.9,.8)) for u in [.902,.93,.96,1]] for t in span(0,1,24)],K)
        grid([[fn(s*u,t)+V((0,s*2,1.8)) for u in [.946,.963,.99,1]] for t in span(0,1,24)],P)
for s,key in sides:
    part('01 Shell.Cantrail '+key)
    border=[wind(s,t) for t in span(0,1,22)][:-1]+[V(roof(s,t)) for t in span(0,1,33)][:-1]+[hatch(s,t) for t in span(1,0,22)]
    roofline=[(p.x,p.z) for p in border];rim=[(p.x,abs(p.y)) for p in border]
    def pane(x,z,d=0):
        h=sample(roofline,x);base=waist(x)
        t=sat((z-base)/max(1,h-base))
        w=glassw(x,z)+(sample(rim,x)-glassw(x,h))*t**2
        return V((x,s*(w+d),z))
    high=[(603,1124),(874,1295),(1110,1419),(1300,1492),(1530,1524),(1850,1526),(2175,1516),(2400,1497),(2510,1476),(2580,1448),(2710,1367),(2870,1251),(2904,1217)]
    def upper(x):return min(sample(high,x),sample(roofline,x)-17)
    def low(x):return waist(x)+5
    for a,b,c in [(540,603,P),(603,2904,G),(2904,3423,P)]:
        part(('04 Glass.Side ' if c==G else '01 Shell.Cantrail ')+key)
        X=span(a,b,max(8,int((b-a)/22)))
        grid([[pane(x,mix(waist(x),upper(x) if c==G else sample(roofline,x),t)) for t in span(0,1,12)] for x in X],c)
        if c==G:
            part('01 Shell.Cantrail '+key)
            grid([[pane(x,mix(upper(x),sample(roofline,x),t)) for t in span(0,1,7)] for x in X],P)
    part('02 Trim.Window surround '+key)
    for x0,x1,shift in [(1514,1696,91),(2328,2358,23),(602,740,29)]:
        grid([[pane(x+shift*t,mix(low(x),upper(x+shift),t),5) for x in span(x0,x1,8)] for t in span(0,1,14)],K)
    tube([pane(1627+73*t,mix(low(1627),upper(1700),t),7) for t in span(0,1,17)],2.3,M)
    for fn,sg in [(upper,-1),(low,1)]:
        tube([pane(x,fn(x)+sg*6,3) for x in span(603,2904,92)],8,K)
        tube([pane(x,fn(x)-sg*5,6) for x in span(603,2904,92)],8,C)
    panel([(2837,1217),(2906,1212),(3018,1204),(2712,1372),(2808,1285)],lambda x,z,d:pane(x,z,d+11),C,13,5)
    tube([pane(2903,1214,6),pane(3010,1212,5)],7,C)
    # roof rails
    part('02 Trim.Rails')
    loft([[(x,s*(585+18*cos(t)),z+h*sin(t)) for t in span(0,tau,16)[:-1]] for x,z,h in [(1190,1580,4),(1250,1593,12),(1320,1606,15),(1480,1617,14),(1850,1624,14),(2250,1622,14),(2640,1612,14),(2850,1600,15),(2940,1580,14),(2980,1560,5)]],A)
    part('03 Details.Mirror '+key)
    loft([[(x+i,s*(w+j),z) for i,j in rounded(rect(0,0,dx,dy),16)] for x,w,z,dx,dy in [(711,887,1017,121,72),(710,908,1042,121,78),(754,963,1111,97,65),(760,996,1136,117,84)]],K)
    tube([(668,s*907,1029),(688,s*945,1069),(719,s*994,1119),(714,s*1060,1128)],10,A,10,False,4)
    for a,b,c in [(0,4,K),(4,10,P)]:
        spec=[(1110,98,48),(1116,195,96),(1130,239,137),(1153,256,160),(1161+(1 if a else 0),259,161),(1170,258,161),(1212,234,154),(1248,218,144),(1260,195,125),(1268,146,97),(1274,46,36)]
        loft([[(775+i,s*(1012+j),z) for i,j in rounded(rect(0,0,dx,dy),min(48,dy*.35),6)] for z,dy,dx in spec[a:b+1]],c)
    for k,ma,fac in [(0,K,1),(5,'Sapphire',.91)]:
        panel([(1010+i*fac,1190+j*fac) for i,j in [(-121,-55),(116,-56),(112,12),(87,57),(-94,70)]],lambda y,z,d:(856+k+d-.1*(z-1160),s*y,z),ma,29,28)
    tube([(694,s*967,1141),(694,s*1042,1141),(709,s*1103,1143),(744,s*1135,1145),(783,s*1137,1146)],4,A,8,False,6)
    disc((769,s*1040,1116),(769,s*1040,1102),18,K,24,12)
    disc((769,s*1040,1103),(769,s*1040,1100),8,'Sapphire')
part('01 Shell.Fin')
loft([[(x+u,v,z) for u,v in rounded(rect(0,0,w,b),b*.45)] for x,z,w,b in [(2670,1572,208,80),(2690,1602,165,54),(2724,1633,98,19),(2735,1638,66,10)]],P)
part('03 Details.Wipers')
for sign in [-1,1]:
    tube([wind(sign*u,.046+.027*sin(u*pi))+V((-3,0,6)) for u in span(.045,.85,25)],5,T)
    tube([wind(sign*u,.025)+V((-5,0,7)) for u in span(.38,.76,11)],7,K)
# Closing sills, edge returns
for s,key in sides:
    part('02 Trim.Arch ends '+key)
    for cx in axles:
        for sign in (-1,1):
            grid([[flank(s,x,mix(bottom(x),sill(x),t),k) for t,k in [(0,-8),(.09,5),(.44,10),(.97,9),(1,1)]] for x in [cx+sign*i for i in (438,455,472,489,516)]],T)
    part('01 Shell.Hood hems')
    tube([hood(s,t) for t in span(0,1,54)],1.6,P)
    # door top gasket
    tube([flank(s,x,waist(x),2) for x in span(562,2960,64)],3,R)
