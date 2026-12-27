# Front fascia, mirrors of 12867796 and close-up 12867280
def nose(w,z,d=0):
    q=abs(w)/795
    return (-887+97*q**2 + (1-q*q)*(22*ease(931,745,z)-10*ease(736,627,z)+16*ease(454,328,z))-d,w,z)
part('05 Fascia.Bumper')
def crown(w):
    u=abs(w)/795
    return hood(u,0)[2]
grid([[nose(w,mix(278,crown(w),t)) for t in span(0,1,48)] for w in span(-795,795,104)],P)
# Broad shield and chrome perimeter
def symmetric(half):return half+[(-y,z) for y,z in half[-2:0:-1]]
shield=symmetric([(0,938),(329,935),(533,930),(579,919),(575,899),(475,712),(458,696),(432,687),(291,674),(0,661)])
outline=rounded(shield,17,4)
def bezel(w,z,k,d):return nose(w*k,803+(z-803)*k,d)
part('05 Fascia.Shield')
grid([[bezel(w,z,k,d) for k,d in [(1.045,-6),(1.041,3),(1.031,13),(1.012,18),(.998,11),(.982,4)]] for w,z in outline],C,False,True)
grid([[bezel(w,z,k,d) for k,d in [(1.005,8),(.981,13),(.965,7),(.955,4),(.86,4),(.72,4),(.58,4),(.44,4),(.32,4),(.16,4),(.02,4)]] for w,z in outline],D,False,True)
grid([[nose(w,z,19) for z in [917-5*(w/559)**2,935-5*(w/559)**2,940-5*(w/559)**2]] for w in span(-559,559,49)],C)
tube([nose(w,941-6*(w/559)**2,16) for w in span(-553,553,62)],3,K)
part('05 Fascia.Woven lattice')
for j in range(7):
    z=901-34*j
    for i in range(-9,10):
        w=(i+.5*(j%2))*69.5
        h=z+11*(w/478)**2
        if abs(w)+31>min(576,461+(h-695)*.55) or h<682:continue
        # Individual indented enamel hexagons, split bright lower blades
        loop=[(-35,1),(-31,11),(0,17),(31,11),(35,1),(31,-11),(0,-17),(-31,-11)]
        grid([[nose(w+x*k,h+v*k,d) for k,d in [(1.02,4),(1.025,13),(.95,18),(.74,19),(.66,13),(.64,5)]] for x,v in loop],K,False,True)
        for s in [-1,1]:
            loft([[nose(w+s*x,h+v+y,depth) for y,depth in [(0,18),(2,22),(5.5,22),(7,19),(1,15)]] for x,v in [(1,-15),(8,-14),(29,-9),(31,-7)]],A)
for s,key in sides:
    def face(y,z,d):return nose(s*y,z,d)
    part('06 Lighting.Lamp '+key)
    pocket=[(633,756),(769,791),(787,765),(799,715),(797,536),(788,518),(688,511),(677,518),(627,648),(621,690)]
    # Layered housings with inset projector, cooling ribs and clear edging
    for scale,dep,col in [(1.074,5,P),(1.025,10,M),(1,13,K),(.9,17,D)]:
        panel([(720+(y-720)*scale,647+(z-647)*scale) for y,z in pocket],lambda y,z,d:face(y,z,dep+d),col,25,14)
    for i in range(5):
        z=538+i*26;w=701-7*i
        panel([(w,z),(776,z+3),(778,z+16),(w-6,z+12)],lambda y,z,d:face(y,z,d+23),K,9,3)
        tube([face(w,z+6,24.5),face(754,z+9,24.5)],1.6,M,6)
    poly=[(643,749),(766,769),(760,679),(674,667),(648,686)]
    panel(poly,lambda w,z,d:face(w,z,d+22),M,20,11)
    panel([(704+(y-704)*.91,716+(z-716)*.9) for y,z in poly],lambda w,z,d:face(w,z,d+24),K,12,9)
    for radius0,dep in [(43,25),(37,28),(31,30),(25,34)]:
        grid([[face(710+radius0*j*cos(t),720+radius0*.77*j*sin(t),dep+4*(1-j*j)) for t in span(0,tau,28)[:-1]] for j in [1,.93,.8,.5,.01]],[M,'Sapphire',C,'Sapphire'][[25,28,30,34].index(dep)],True)
    tube([face(w,z,37) for w,z in [(680,714),(689,702),(714,700),(736,706)]],2.4,A,6,False,3)
    brow=[(557,872),(583,917),(782,951),(782,896)]
    panel(brow,lambda w,z,d:face(w,z,14+d),K,20,6)
    panel([(574,878),(590,909),(777,942),(777,905)],lambda w,z,d:face(w,z,18+d),M,10,4)
    panel([(584,884),(595,903),(771,933),(771,913)],lambda w,z,d:face(w,z,21+d),L,8,5)
    for i in range(15):
        w=599+i*11;z=893+(w-595)*.164
        tube([face(w,z-9,22),face(w+4,z+9,22)],.65,A,5)
    # Angular bright cheek folding into the body
    grid([[face(w,z,d) for z,d in [(768+64*t,0),(748+60*t,24),(762+56*t,26),(860+28*t,16),(868+28*t,5)]] for t in span(0,1,12) for w in [542+t*220]],P)
    route=[face(w,z,d) for w,z,d in [(774,587,26),(775,691,26),(777,857,26),(780,912,23),(792,941,16)]]
    route+=[flank(s,x,waist(x)-off,10) for x,off in [(-782,24),(-740,19),(-692,18),(-553,18),(-396,17),(-344,14),(-323,10)]]
    for r,ma,oset in [(22,K,0),(13.2,M,14.8),(6.4,L,23.93)]:
        tube([V(p)+V((-oset*.88,s*oset*.912,-oset*.27)) for p in route],r,ma,12,False,5)
    # Corner blade joining the inner vertical and wing
    panel([(779,542),(795,552),(804,830),(787,862)],lambda y,z,d:face(y,z,9+d),K,21,6)
part('05 Fascia.Air dam')
low=symmetric([(0,603),(403,602),(448,590),(481,577),(670,431),(629,362),(458,353),(311,385),(0,386)])
for k,d,c in [(1.046,10,T),(1.025,16,K),(1,19,D)]:
    # Cross-car curvature sampled on the inner surfaces
    grid([[nose(w*k*t,475+(z-475)*k*t,d) for t in span(.001,1,22)] for p,q in zip(rounded(low,30,5),rounded(low,30,5)[1:]+rounded(low,30,5)[:1]) for w,z in [p.lerp(q,t) for t in span(0,1,1+int((p-q).length/35))[:-1]]],c,False,True)
for j in range(5):
    width=314+j*12
    grid([[nose(y,397+j*20+v,d) for v,d in [(0,21),(0,32),(6,34),(10,31),(10,19)]] for y in span(-width,width,32)],K)
for w in range(-290,301,48):tube([nose(w,392,23),nose(w,489,22)],2.2,T,6)
for s,key in sides:
    panel([(339,396),(411,380),(596,386),(640,429),(494,539),(402,533)],lambda y,z,d:nose(s*y,z,33+d),K,26,10)
    for i in range(4):
        tube([nose(s*w,395+i*28,34.5) for w in span(401+i*9,601-i*26,7)],4,T,6)
    grid([[nose(s*w,z,d) for z,d in [(552,15),(560,28),(585,28),(594,16)]] for w in span(222,424,9)],M)
    grid([[nose(s*w,z,d) for z,d in [(282,0),(292,22),(306,36),(327,35),(h-5,21),(h,12),(h,2)]] for w,h in [(0,395),(150,395),(245,395),(278,395),(317,391),(393,376),(410,367),(601,360),(635,367),(679,418),(705,415),(790,406),(800,406)]],T)
    grid([[nose(s*w,z,d) for z,d in [(300,36),(323,39),(h,38)]] for w,h in [(0,362),(264,359),(390,326)]],D)
    tube([nose(s*w,330,39) for w in span(0,305,13)],3,M)
part('03 Details.Front plinth')
box((-901,0,514),(34,476,162),K,13)
box((-919,0,515),(10,453,142),T,4)
for s,key in sides:
    part('05 Fascia.Corner returns '+key)
    grid([[flank(s,x,mix(bottom(x),sill(x),t),k) for t,k in [(0,-2),(.12,12),(.49,13),(.97,10),(1,2)]] for x in [-790,-789,-787,-781,-771,-755,-716,-671,-619,-560,-503,-462]],T)
    grid([[nose(s*w,z,d) for w,z,d in [(791,z,12), (798,z,4),(798,z,-12)]] for z in span(280,404,7)],T)
# Close the painted cheek at its lower edge, merge the corner garnish into splitter
for s,key in sides:
    part('05 Fascia.Returns '+key)
    grid([[nose(s*w,z,d) for w,z,d in [(w,748+t*60,24),(w,730+t*57,11),(w,694+t*60,-4)]] for t in span(0,1,16) for w in [542+t*220]],P)
    grid([[nose(s*w,z,d) for w,d in [(751,18),(790,17),(800,10),(807,0),(814,-11)]] for z in span(286,402,7)],T)
    # segmented matrix blocks
    for i in range(4):
        w=688+14*i
        tube([nose(s*w,710,37),nose(s*w,721,37)],2.3,A,6)
part('05 Fascia.Skid')
grid([[nose(y,z,d) for z,d in [(268,-15),(272,25),(279,32),(287,34),(295,24)]] for y in span(-782,782,58)],T)
for sign in (-1,1):
    for y,z in [(523,571),(712,486)]:
        disc(nose(y*sign,z,0),nose(y*sign,z,4),10,T,24)
        disc(nose(y*sign,z,4),nose(y*sign,z,5),8,P,24)
part('05 Fascia.Lower grille returns')
for sign in (-1,1):
    grid([[nose(sign*w,z,d) for z,d in [(323,5),(356,8),(395,7),(399,3)]] for w in span(165,640,24)],T)
