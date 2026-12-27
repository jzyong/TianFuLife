# Black cabin, 33-inch wraparound cluster, waterfall console
part('10 Interior.Floor and cards')
box((1850,0,415),(2990,1530,105),D,34)
box((2980,0,694),(978,1510,513),S,64)
for s,key in sides:
    for x,y,w in [(1080,777,1090),(2150,772,1030)]:
        box((x,s*y,741),(w,108,620),S,57)
        box((x-11,s*733,715),(w*.82,122,92),S,40)
        tube([(x+a,s*732,903+o) for a,o in [(-469,45),(-381,-9),(-83,-22),(257,18),(469,69)]],9,A,10,False,5)
        tube([(x-366,s*725,912),(x-254,s*708,867),(x-168,s*720,899)],14,C,10,False,6)
        for i in range(4):box((x-270+49*i,s*694,764),(34,34,13),K,4)
    tube([(x,s*(topw(x)-32),waist(x)-32) for x in span(560,3150,30)],35,T)
    tube([wind(s*.964,t)+V((35,-13*s,-13)) for t in span(.016,1,19)],38,T,12)
    tube([(1636+68*t,s*(782-136*t),1123+395*t) for t in span(0,1,16)],45,T)
part('10 Interior.Seating')
for x in [1252,2245]:
    for s,key in sides:
        y=s*394
        box((x,y,529),(502,501,160),T,57)
        box((x,y,628),(525,499,143),S,61)
        box((x-15,y,677),(446,343,66),S,32)
        for k in [-1,1]:
            box((x,y+k*209,675),(472,101,130),S,47)
            tube([(x+q,y+k*168,714+3*cos(q*.007)) for q in span(-214,210,12)],1.4,'Stitch',6)
            box((x+103,y+k*249,655),(61,44,116),R,12)
            box((x+104,y+k*249,711),(39,34,8),'Red',3)
        def seatpoint(h,a,b):return x+150+.22*h+a,y+b,655+h
        loft([[seatpoint(h,a,b) for a,b in rounded(rect(0,0,d,w),min(54,d*.43),6)] for h,w,d in [(0,408,142),(73,485,161),(263,478,169),(446,423,133),(533,361,119),(551,308,82)]],S)
        for k in [-1,1]:
            loft([[seatpoint(h,a-72,b+k*w) for a,b in rounded(rect(0,0,depth,width),min(40,width*.41),6)] for h,w,depth,width in [(20,196,88,65),(142,199,142,112),(281,194,142,97),(419,175,102,85),(496,149,62,51)]],S)
            tube([seatpoint(h,a,k*w) for h,a,w in [(54,-115,148),(148,-137,150),(286,-131,151),(419,-113,141),(487,-93,128)]],1.45,'Stitch',5,False,7)
            disc(seatpoint(520,0,k*71),seatpoint(626,-16,k*71),8,C,16)
        box(seatpoint(676,-30,0),(161,279,219),S,68)
        for k in (-1,1):
            tube([seatpoint(675+i,-109,k*82) for i in span(-65,69,8)],1.1,'Stitch',6)
box((2245,0,613),(490,347,157),S,51)
box((2449,0,913),(196,374,527),S,66)
box((2504,0,1216),(156,264,183),S,53)
part('10 Interior.Fascia')
loft([[(x+58*(y/771)**2,y,z) for x,z in [(318,631),(635,627),(708,725),(730,829),(718,894),(706,944),(665,1001),(566,1064),(319,1076)]] for y in span(-787,787,39)],S)
for z,w,r,c in [(920,748,22,K),(931,751,4,M),(896,745,6,A),(887,736,2,'Dial'),(955,743,1.6,'Stitch')]:
    tube([(742+53*(y/762)**2,y,z+14*(y/760)**2) for y in span(-w,w,41)],r,c)
for y in range(-685,720,44):box((763+56*(y/770)**2,y,922),(11,3,26),M,1)
for y in [-665,-136,120,665]:
    box((773+50*(y/760)**2,y,922),(24,64,9),C,4)
# continuous curved display
def oled(y,z,d=0):return (699+.00030*(y+252)**2-(z-975)*.39+d,y,z)
part('10 Interior.Curved OLED')
for pad,delta,ma in [(0,1,K),(11,4,'Sapphire')]:
    grid([[oled(mix(-687+pad+56*t,207-pad-74*t,u),mix(976+pad,1164-pad,t)+sin(pi*u)*12,delta) for u in span(0,1,54)] for t in span(0,1,10)],ma)
for y in [-505,-312]:
    for i in range(33):
        t=mix(-2.18,2.18,i/32)
        tube([oled(y+r*sin(t),1069+r*cos(t),9) for r in [62,68 if i%4 else 72]],1.48,'Dial',5)
    tube([oled(y+73*sin(t),1069+73*cos(t),8) for t in span(-2.18,2.18,52)],1.15,A,6)
for title,y,z,h in [('0',-505,1074,64),('km/h',-505,1037,14),('P',-312,1075,45),('22°C',-132,1122,16),('10 : 08',88,1123,18)]:
    letters(title,oled(y,z,14),h,L,(1,0,0),(0,1,0))
for i in range(7):
    tube([oled(-160+i*42+sin(t*3+i)*19,1002+t*111,7) for t in span(0,1,12)],1.2,M,5)
    tube([oled(-176+t*297,1008+i*16+sin(t*4+i)*12,7) for t in span(0,1,16)],1,M,5)
tube([oled(y,z,10) for y,z in [(-49,1005),(-21,1034),(-29,1048),(-16,1052),(40,1064),(73,1097)]],3,'Dial',8)
part('10 Interior.Console')
box((763,0,849),(85,422,79),K,23)
for i in range(-6,7):
    box((808,i*29,853),(9,27,21),A,4)
    box((814,i*29,854),(4,9,3),'Red' if i==0 else D,1)
box((1134,0,603),(862,339,311),S,56)
box((1027,0,753),(531,311,38),M,18)
box((1420,0,785),(379,308,141),S,56)
for x in [985,1129]:
    disc((x,63,774),(x,63,778),66,C)
    disc((x,63,778),(x,63,781),61,D)
disc((1176,-71,772),(1176,-71,799),43,C,44)
disc((1176,-71,799),(1176,-71,806),39,K,44)
box((993,-71,798),(128,97,64),K,26)
loft([[(x+u,-71+v,z) for u,v in rounded(rect(0,0,l,w),20)] for x,z,l,w in [(999,801,67,52),(984,873,67,61),(974,924,91,67),(977,938,61,44)]],K)
tube([(1027,-71,813),(1017,-71,883),(1016,-71,915),(1000,-71,933)],4,A,8,False,5)
part('10 Interior.Steering')
def hub(y,z,d=0):return (993-.32*z+d,-395+y,996+z*.95)
pivots[group]=hub(0,0)
disc((694,-395,894),hub(0,0,-20),56,T)
tube([hub(174*cos(t),174*sin(t)) for t in span(0,tau,101)[:-1]],19,S,14,True)
for s in [-1,1]:
    panel([(s*y,z) for y,z in [(35,36),(166,31),(169,-11),(104,-29),(46,-95),(27,-167),(0,-169),(0,-74)]],lambda y,z,d:hub(y,z,d),T,28,13)
    tube([hub(s*y,z,7) for y,z in [(154,-10),(104,-25),(42,-95),(24,-151),(0,-157)]],6,A,9,False,5)
    for j in range(3):box(hub(s*(89+22*j),10,6),(11,20,19),K,4)
panel([(-93,51),(92,51),(72,-45),(35,-78),(-41,-78),(-74,-42)],lambda y,z,d:hub(y,z,23+d),S,66,38)
part('10 Interior.Overhead')
box((810,0,1330),(58,276,79),K,25)
box((842,0,1330),(8,252,62),M,4)
disc((877,0,1428),(810,0,1328),21,K)
part('10 Interior.Controls')
for s in (-1,1):
    tube([hub(s*y,z,6) for y,z in [(77,29),(126,31),(146,11),(145,-6)]],2.6,M,7,False,4)
    for i in range(3):
        c=hub(s*(91+22*i),8,15)
        box(c,(6,16,17),T,2)
        tube([V(c)+V((4,-4,1)),V(c)+V((4,4,1))],.84,A,5)
        if i==1:tube([V(c)+V((4,0,-3)),V(c)+V((4,0,5))],.86,A,5)
    tube([hub(s*y,48,-72) for y in [60,172]],11,T)
    disc(hub(163*s,48,-72),hub(s*181,48,-72),14,M)
for k in range(6):
    tube([(716+54*(y/760)**2-.39*(k*8),y,969+k*8) for y in span(232,686,17)],1.2,M,5)
for y in [-486,-316]:
    box((613,y,546),(46,79 if y<-400 else 132,110),R,11)
    for k in range(4):box((637,y,518+k*17),(2,68,4),M,.8)
for x in [985,1129]:
    tube([(x+63.65*cos(t),63+63*sin(t),782.42) for t in span(0,tau,42)[:-1]],3.1,A,8,True)
for k in range(26):
    t=tau*k/26
    tube([(1176+43.54*cos(t),-71+43.54*sin(t),h) for h in (779,796)],1.3,M,4)
letters('P',(1019.32,-71,898),18,L,(1,0,0),(0,1,0))
