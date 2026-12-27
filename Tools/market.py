"""Author the inferred neighbourhood retail row. Blender space X along facade, Y into shop, Z up.
Floor is z=0. The metre-space collision file and storefront share this frame.
"""
import sys, math, random
from pathlib import Path
from math import sin,cos,pi
from collections import defaultdict
sys.path.insert(0,str(Path('Tools').resolve()))
import art
from art import b,mesh,mat,box,rod,ell
from orchard_models import Harvest
art.reset()
rng=random.Random(4128)
font=b.data.fonts.load(str(art.res.parent/'DriveSans.ttf'))
font.pack()
plain='e8dfcd'; ink='272e31'; light='e2f8ff'; oak='b57a4awood'; alloy='a8adb1metal'
solids=[]
shapes=defaultdict(lambda:([],[]))
def geom(c,points,faces,smooth=False):
    vs,fs=shapes[art.group,c,smooth]
    start=len(vs)
    vs.extend(points)
    fs.extend(tuple(i+start for i in f) for f in faces)
def block(x,y,z,w,d,h,c,r=0,pitch=0):
    if r:return box((x,y,z),(w,d,h),c,r,(pitch,0,0))
    pts=[(x+i*w/2,y+j*d/2*cos(pitch)-k*h/2*sin(pitch),z+k*h/2*cos(pitch)+j*d/2*sin(pitch))
         for k in (-1,1) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    geom(c,pts,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,(i+1)%4+4,i+4) for i in range(4)])
def hull(x,y,w,d,height=3.9):
    solids.append((x,y,w,d,height))
def line(text,x,y,z,h,c=light):
    cv=b.data.curves.new('Type','FONT');cv.font=font;cv.body=text
    cv.size=h;cv.extrude=.0015 if h<.08 else .008;cv.resolution_u=3;cv.align_x='CENTER';cv.align_y='CENTER'
    o=b.data.objects.new('Lettering',cv);b.context.collection.objects.link(o)
    o.location=(x,y,z);o.rotation_euler=(pi/2,0,0);cv.materials.append(mat(c))
    art.pieces.append((o,art.group))
def oval(x,y,z,r,d,h,c,n=10):
    # Rounded produce with smooth normals, joined by colour across all crates.
    pts=[];faces=[]
    for i in range(5):
        a=(i-2)*.723
        pts.extend((x+r*cos(a)*cos(2*pi*j/n),y+d*cos(a)*sin(2*pi*j/n),z+h*sin(a)) for j in range(n))
    for i in range(4):
        for j in range(n):
            a=i*n+j;k=i*n+(j+1)%n
            faces.append((a,k,k+n,a+n))
    geom(c,pts,faces+[tuple(reversed(range(n))),tuple(range(4*n,5*n))],True)
art.group='MarketShell'
block(0,3.1,-.09,32.6,8.85,.18,'9a9d97')
block(0,3.59,3.79,32.55,7.99,.4,'b9ad9d')
block(0,3.64,4.07,32.86,8.17,.17,ink)
block(0,-.49,4.13,32.92,.11,.11,'82796bmetal')
block(0,7.23,1.81,32.24,.24,3.62,plain);hull(0,7.23,32.24,.24)
for x in range(-16,17,8):
    block(x,3.55,1.84,.22,7.2,3.68,plain);hull(x,3.55,.22,7.2)
    block(x,-.14,2.02,.42,.58,4,'74695e');hull(x,-.14,.42,.58)
    for i in range(9):block(x,-.45,.205+i*.419,.402,.06,.403,'a09383')
    block(x,-.5,2.32,.14,.09,.56,ink)
    block(x,-.55,2.32,.084,.032,.44,light)
for i,(title,en,accent) in enumerate([('小 满 生 鲜','XIAOMAN    /    FRESH MARKET','235b47'),('邻 里 诊 所','LINLI    /    CLINIC','176479'),('青 禾 理 发','QINGHE    /    HAIR STUDIO','57372a'),('爪 印 宠 物','PAWS    /    PET CARE','b55230')]):
    x=-12+8*i
    art.group='MarketShell'
    block(x,-.157,3.463,7.58,.52,1.015,accent)
    block(x,-.417,2.956,7.58,.075,.046,alloy)
    block(x,-.419,3.954,7.58,.075,.036,alloy)
    # Open door recessed behind a pair of glazed bays.
    for s in (-1,1):
        block(x+2.42*s,.066,1.465,2.72,.04,2.84,'82a3abshopglass')
        hull(x+2.42*s,.066,2.72,.14)
        block(x+2.42*s,.04,.151,2.72,.17,.302,ink)
        for k in [1.06,2.42,3.76]:block(x+k*s,.023,1.485,.068,.15,2.97,ink)
        for h in [.327,2.41,2.92]:block(x+2.42*s,.022,h,2.72,.16,.072,ink)
        block(x+2.42*s,.035,1.05,2.7,.01,.057,plain)
        block(x+1.17*s,-.044,1.22,.041,.057,.61,alloy)
    block(x,.07,2.67,2.08,.18,.57,ink)
    block(x,-.037,2.42,2.2,.063,.056,light)
    for j in range(3):
        block(x,1.26+j*2.33,3.51,6.82,.101,.091,ink)
        block(x,1.26+j*2.33,3.448,6.71,.084,.048,light)
    for j in range(2):
        for s in [-1,1]:
            block(x+3.864*s,1.784+j*3.55,1.1,.039,3.54,2.2,accent)
    art.group='MarketType'
    line(title,x+.185,-.448,3.578,.55)
    line(en,x+.185,-.453,3.166,.145,'ffdda2')
    line('0'+str(i+1),x,-.036,2.66,.185,plain)
    # Separate relief marks instead of a real business logo.
    a=x-2.01
    if i==0:
        oval(a,-.48,3.42,.237,.053,.204,'eeb953',36)
        oval(a+.118,-.48,3.67,.131,.042,.058,plain,24)
    if i==1:
        block(a,-.465,3.48,.183,.043,.571,light)
        block(a,-.468,3.48,.574,.045,.181,light)
    if i==2:
        for s in [-1,1]:
            rod((a+.162*s,-.464,3.755),(a-.127*s,-.464,3.32),.008,'e7c485',.03)
            art.tor((a-.131*s,-.474,3.275),.076,.019,'e7c485',(pi/2,0,0))
    if i==3:
        oval(a,-.48,3.39,.208,.035,.139,plain)
        for j in range(4):oval(a+.146*(j-1.5),-.48,3.66-.09*(abs(j-1.5)-.5),.062,.032,.081,plain)
    art.group='MarketShell'
    if i in (0,3):
        for j in range(18):
            u=x+(j-8.5)*.407
            hue=accent if j%2 else 'f1dfb6'
            block(u,-.964,2.755,.407,1.979,.031,hue,pitch=.159)
            block(u,-1.94,2.514,.407,.05,.18,hue)
        for s in [-1,1]:
            rod((x+3.535*s,-.121,1.884),(x+3.535*s,-1.91,2.56),.026,ink)
    else:
        block(x,-.695,2.919,7.48,1.46,.131,ink)
        block(x,-1.4,2.909,7.52,.088,.081,alloy)
        block(x,-1.34,2.841,6.98,.048,.023,light)
    # Slatted rooftop service screen with setback condensers.
    art.group='MarketDetail'
    block(x,3.2,4.65,3,1.29,1.03,'aca79b')
    for j in range(9):block(x,2.538,4.32+.084*j,2.75,.063,.043,ink)
    for j in range(6):block(x,.56,4.26+.177*j,7.99,.124,.118,'857362')
    for s in [-1,1]:block(x+3.75*s,.642,4.64,.107,.109,1.07,ink)
# Interior fixtures. All four units keep a clear central aisle.
art.group='MarketFit'
def counter(x,y,w,base,top=oak,h=1.04,d=.78):
    block(x,y,h*.5,w,d,h,base,.035);hull(x,y,w+.06,d+.06,h+.05)
    block(x,y,h,w+.06,d+.06,.062,top,.014)
    if x<-8:
        block(x,y-d*.5-.022,h-.066,w-.045,.017,.022,'ce9d63metal',.004)
        for side in (-1,1):
            block(x+side*(w*.5-.047),y-d*.5-.014,h*.51,.046,.031,h-.128,oak,.006)
    block(x,y-d*.5-.008,.086,w-.11,.024,.118,ink)
def till(x,y):
    block(x,y,1.179,.072,.081,.272,ink)
    block(x,y,1.357,.532,.092,.345,ink,.028,.11)
    block(x,y-.056,1.356,.466,.024,.283,'51858cpane',pitch=.11)
    if x<-8:
        block(x,y-.083,1.361,.445,.008,.248,'204942')
        line('小 满 生 鲜',x,y-.093,1.431,.057,'fff2cc')
        for n in range(3):
            block(x-.064,y-.094,1.275+n*.042,.222-n*.028,.005,.01,'b2d2b5')
            block(x+.145,y-.094,1.275+n*.042,.064,.005,.01,'ffcc73')
    else:
        for n in range(4):block(x-.072,y-.089,1.296+n*.038,.241,.009,.013,plain)
def unit(x,y,w,c):
    block(x,y,1.28,w,.35,2.55,c)
    hull(x,y-.14,w,.7,2.56)
    for s in [-1,1]:block(x+s*(w/2-.04),y-.128,1.3,.078,.658,2.6,ink)
    for j in range(6):
        z=.325+j*.398
        block(x,y-.254,z,w,.46,.039,plain)
        if j==5:continue
        art.group='MarketDetail'
        for n in range(int(w/.188)-1):
            r=x-w*.5+.206+.188*n
            h=rng.uniform(.19,.302)
            col=rng.choice([plain,'c75939','e2ab47','477e76','aa927e','658ea0'])
            if x<-8 and (j==1 or j==3 and n<9):
                # Alternate bottles and tins with cartons. Keep the same RNG
                # draws so neighbouring shops retain their authored layouts.
                juice=('d19946','8eab54','be5442')[(n//5+j)%3]
                for height,radius,depth,tone in ((.115,.073,.187,juice),(.123,.074,.098,'fff2cc'),
                                                  (.234,.044,.065,juice),(.277,.046,.027,'245c47')):
                    a=z+height-depth/2
                    pts=[(r+radius*cos(k*pi/7),y-.28+radius*sin(k*pi/7),a+dz)
                         for dz in (0,depth) for k in range(14)]
                    geom(tone,pts,[(k,(k+1)%14,(k+1)%14+14,k+14) for k in range(14)]+[tuple(range(14,28))])
                oval(r,y-.356,z+.122,.031,.004,.03,juice,14)
                continue
            block(r,y-.28,z+h/2+.02,.166,.187,h,col)
            if x < -8:
                # Printed bands, a folded seam and a small seal on the shelf goods.
                block(r,y-.377,z+.053,.16,.006,.022,'d8ae64')
                block(r,y-.281,z+h+.024,.152,.174,.009,'f4e7ca')
                block(r,y-.39,z+h*.57,.068,.007,.009,'5f4430')
            block(r,y-.38,z+h*.57,.125,.013,.05,plain if col!=plain else '176479')
        art.group='MarketFit'
# Fresh produce display tiled in crates. Stems and colour variation remain in the near mesh.
# The front crate, its price card and the in-game selector use the same order.
# Metric, closed lathed skins with a dimple at the stem. Keep the tray bounds.
fruit_names=('红苹果','香梨','蜜橘')
fruit_prices=('4.80','5.90','6.50')
harvest=Harvest()
fruit_rng=random.Random(1227)
# Six groups per shelf and kind. Remove the exposed front clusters first.
# The supporting layer stays in place; no individual fruit needs a GameObject.
def fill_crate(u,v,z,row,kind,tier):
    # Cut a small pocket into the liner only after the fruit above is gone.
    # The stepped edges hold all neighbouring top pieces on their supports.
    sequence=(2,1,0,0,1,2)
    pockets={(3,0):0,(3,1):0,(2,0):1,(4,0):1,(2,1):1,(4,1):1,
             (1,0):2,(5,0):2,(1,1):2,(5,1):2,(3,2):2}
    if (row+kind)%2:pockets={(6-m,k):n for (m,k),n in pockets.items()}
    block(u,v,z+.059,.716,.443,.005,'b0965e')

    for layer in range(2):
        for m in range(7-layer):
            for k in range(4-layer):
                a=u+.103*(m-3+.5*layer)+fruit_rng.uniform(-.006,.006)
                d=v+.109*(k-1.5+.5*layer)+fruit_rng.uniform(-.005,.005)
                h=z+(.106 if kind==1 else .097)+(.092 if kind==1 else .071)*layer
                r=fruit_rng.uniform(.046,.051)
                group='FruitBase'
                if layer or (m,k) in pockets:
                    portion=(sequence[m] if layer else pockets[m,k])+3*tier
                    group=f'Pick_{row}_{kind}_{portion}'
                harvest.place(group,kind,(a,d,h),r,layer,fruit_rng,layer and fruit_rng.random()<.26)


def produce(x,y,row):
    counter(x,y,2.51,'76503b',oak,.67,1.16)
    for i in range(3):
        u=x+.795*(i-1)
        for j in range(2):
            z=.759+.176*j
            v=y-.247+.512*j
            block(u,v,z-.018,.76,.484,.152,'59422dwood',.005)
            if j:
                block(u,v,z-.17,.735,.448,.155,'63442ewood',.006)
                block(u,v-.225,z-.151,.71,.012,.017,'d9aa69metal')
            for side in (-1,1):
                block(u+.378*side,v,z+.025,.032,.493,.192,'cf9463wood',.004)
                for h in (.0,.085):block(u,v+.244*side,z+h,.728,.031,.065,'c68a59wood',.005)
            art.group='MarketGoods'
            if not j:
                block(u,v-.268,z+.038,.46,.015,.148,'e0bc82metal',.006)
                block(u,v-.279,z+.038,.443,.01,.133,'142720',.004)
                for side in (-1,1):
                    oval(u+side*.203,v-.287,z+.039,.005,.003,.005,'dcb472metal')
            fill_crate(u,v,z,row,i,j)
            art.group='MarketFit'
        for j in range(3):
            block(u,y-.6,.211+j*.157,.769,.048,.134,'b77b4cwood',.006)
            block(u,y-.629,.246+j*.157,.152,.013,.016,'553921',.004)
        for side in (-1,1):
            for level in (.193,.508):oval(u+.34*side,y-.627,level,.009,.006,.009,'c89a5cmetal',12)
for s in (-1,1):
    produce(-12+s*2.4,-1.23,s+1)
    produce(-12+s*2.4,2.42,s+2)
    unit(-12+s*1.86,6.77,3.56,'24473a')
    block(-12+s*1.86,6.398,2.826,3.56,.132,.459,'235b47')
    line('当 季 鲜 果' if s<0 else '今 日 鲜 蔬',-12+s*1.86,6.311,2.83,.228)
counter(-10.05,4.79,2.81,'235b47');till(-10.47,4.77)
for j in range(15):block(-11.245+j*.17,4.39,.55,.111,.04,.75,oak)
# At walking eye level the sign is visible from the gap between the stalls.
block(-10.05,4.345,.588,1.34,.048,.344,'235b47',.021)
line('自 助 收 银',-10.05,4.311,.593,.19,'fff2cc')
block(-9.76,4.782,1.112,.52,.363,.072,'838786metal',.018)
block(-9.76,4.782,1.156,.46,.33,.022,'243534',.008)
# Receipt printer, curled slip, scanner glass and warm brass shelf trim.
block(-11.065,4.68,1.185,.27,.293,.185,'344445',.027)
block(-11.065,4.61,1.277,.202,.029,.012,ink,.005)
block(-11.065,4.59,1.32,.145,.004,.106,'f6ecd6',pitch=.35)
for j in range(5):block(-11.065,4.583-j*.005,1.291+j*.014,.1,.004,.003,'695947')
block(-9.76,4.782,1.17,.29,.21,.007,'498f86pane')
for j in range(4):block(-9.76,4.724+.035*j,1.175,.22,.004,.001,'afddd2')
for k in (-1,1):
    rod((-10.17+k*.52,4.65,2.762),(-10.17+k*.52,4.65,3.54),.009,ink)
block(-10.17,4.65,2.60,1.39,.048,.358,'235b47',.025)
line('收银  /  PAY',-10.17,4.615,2.609,.202,'fff2cc')
# Waiting benches, reception desk and cabinets.
counter(-4,4.78,5.82,'176479',plain);till(-5.7,4.76)
line('服 务 台',-4,4.36,.58,.239)
block(-4,7.035,1.63,4,.103,3.26,'176479')
line('邻 里 诊 所',-4,6.961,2.217,.327)
for s in [-1,1]:
    x=-4+s*2.76
    unit(x,6.78,1.63,plain)
    block(x,2.11,.35,.51,2.33,.094,alloy);hull(x,2.11,.882,2.43,1)
    for k in range(4):
        v=1.27+.573*k
        block(x,v,.479,.764,.54,.128,'43818a',.051)
        block(x+.336*s,v,.755,.11,.539,.574,'43818a',.046)
        block(x,v,.18,.125,.125,.36,alloy)
# Styling chairs on hydraulic bases, lit mirror frames and barber pole.
for k in range(3):
    x=1.52+k*2.47
    counter(x,5.99,2.23,'57372a',oak,.879,.52)
    block(x,6.082,1.88,1.63,.128,1.93,light,.058)
    block(x,5.99,1.88,1.57,.075,1.87,'d4dcdfmirror',.05)
    for a,z in [(0,.083),(0,.33)]:
        rod((x,4.645,.01),(x,4.645,z+.083),.32 if z<.1 else .093,alloy)
    block(x,4.645,.53,.79,.843,.18,'45332eleather',.075)
    block(x,4.292,.966,.786,.193,.871,'45332eleather',.084,-.095)
    for s in [-1,1]:block(x+.38*s,4.647,.733,.096,.64,.233,ink,.04)
    hull(x,4.645,.9,.953,1.45)
    for j in range(4):
        u=x-.835+j*.116
        rod((u,5.835,.92),(u,5.835,1.14),.045,plain if j%2 else ink,n=10)
rod((7.463,-.35,1.4),(7.463,-.35,2.34),.121,plain)
for j in range(12):
    block(7.463,-.35,1.44+j*.076,.206,.208,.061,['1e457a',plain,'b43927',plain][j%4],.022,.22)
for h in (1.37,2.372):oval(7.463,-.35,h,.134,.134,.112,alloy)
# Pet supplies, sisal climbing posts and padded beds.
unit(10.23,6.78,3.64,oak);unit(13.93,6.78,3.41,oak)
counter(13.93,4.72,2.8,'b55230');till(14.33,4.73)
for j in range(2):
    x=9.82+j*4.5
    block(x,1.6,.175,1.28,1.22,.33,oak,.086)
    hull(x,1.6,1.28,1.22,1.95)
    for s in [-1,1]:
        h=1.378+.45*s
        rod((x+s*.316,1.6,.33),(x+s*.316,1.6,h),.09,'c4a474')
        block(x+s*.316,1.6,h,.742,.771,.126,plain,.056)
        oval(x+s*.316,1.6,h+.095,.32,.331,.095,'c58e62')
# Stepped planters at party walls.
for j in range(5):
    x=-16+j*8
    hull(x,-1.45,.73,.73,.85)
    rod((x,-1.45,0),(x,-1.45,.566),.23,'827262',.365,18)
    rod((x,-1.45,.533),(x,-1.45,.593),.373,'56463c',n=18)
    art.group='MarketDetail'
    for n in range(47):
        a=n*2.39996;u=rng.uniform(.23,.579);h=rng.uniform(.26,.692)
        vx=cos(a);vy=sin(a)
        p=(x,-1.45,.56);m=(x+.55*u*vx,-1.45+.55*u*vy,.57+h)
        l=(m[0]+vy*.063,m[1]-vx*.063,m[2]-.062);r=(m[0]-vy*.063,m[1]+vx*.063,m[2]-.062)
        end=(x+vx*u,-1.45+vy*u,.438+h)
        geom(['386244','688b46','869d49'][n%3],[p,l,m,r,end],[(0,1,2),(0,2,3),(1,4,2),(2,4,3),(2,1,0),(3,2,0),(2,4,1),(3,4,2)])
    art.group='MarketFit'
# Material transitions for each tenancy, a doormat and skirting, not street asphalt.
art.group='MarketDetail'
for i in range(4):
    x=-12+i*8
    colours=[('bec0ad','b8bca9'),('dad9cf','d5d8d1'),('a27758wood','9e7555wood'),('d4ad83','d7b387')][i]
    n=30 if i==2 else 10
    for k in range(n):
        for j in range(9):
            block(x+(k-(n-1)*.5)*7.8/n,.4+j*.79,.001,7.8/n-.008,.782,.014,rng.choice(colours))
    for side in [-1,1]:
        block(x+3.817*side,3.55,.084,.054,7.1,.165,ink)
        block(x+3.822*side,3.55,2.21,.052,7.1,.058,oak)
    block(x,.447,.015,1.93,.808,.014,'53565b')
    for j in range(16):block(x,.112+j*.045,.025,1.88,.017,.005,ink)
    # Recessed wall panels and trim framing the front window behind the sign.
    for side in [-1,1]:
        for k in range(8):block(x+side*3.8,1+k*.727,2.839,.052,.038,1.17,'bfaf94')
    for j in range(8):block(x+(j-3.5)*.89,3.58,3.582,.028,6.99,.018,'94897e')
    for side in [-1,1]:block(x+side*3.54,3.548,3.522,.21,7.051,.128,'81766b')
# Woven valance and two illustrated cloth drops under the canopy.
art.group='MarketGoods'
for n in range(18):
    x=-12+(n-8.5)*.407
    c='235b47fleece' if n%2 else 'f1dfb6fleece'
    for j in range(12):
        a=j*pi/12
        end=(j+1)*pi/12
        band=[(x+r*cos(t),-1.962,2.431-(r*.50)*sin(t)) for t,r in ((a,.195),(end,.195),(end,.177),(a,.177))]
        geom('c8ac71',band,[(3,2,1,0)])
    ps=[(x+.203*cos(pi*j/12),-1.958,2.43-.104*sin(pi*j/12)) for j in range(13)]
    geom(c,ps+[(a,y+.014,z) for a,y,z in ps],[tuple(reversed(range(13))),tuple(range(13,26))]+[(j,(j+1)%13,(j+1)%13+13,j+13) for j in range(13)])
for side in (-1,1):
    u=-12+side*2.83
    c='f1d997' if side<0 else 'ecac54'
    rod((u-.584,-.262,2.37),(u+.584,-.262,2.37),.018,oak)
    for n in (-1,1):
        rod((u+n*.43,-.262,2.37),(u+n*.43,-.262,2.803),.005,ink)
    block(u,-.26,1.932,.974,.029,.866,c+'fleece')
    for a in (-1,1):
        block(u+a*.451,-.279,1.94,.007,.005,.756,'fce9bb')
        block(u,-.279,1.94+a*.378,.908,.005,.008,'fce9bb')
    block(u,-.278,1.538,.97,.012,.041,'265447')
    oval(u,-.29,2.031,.173,.027,.164,'d03f2d' if side<0 else 'e86a19',24)
    oval(u+.1,-.308,2.225,.104,.017,.034,'477049',14)
    line('今日鲜果' if side<0 else '果园直送',u,-.302,1.716,.148,'203f32')
    for j in range(4):
        u2=-12+side*(1.39+j*.69)
        rod((u2,-1.06,2.884),(u2,-1.06,2.46),.008,ink)
        block(u2,-1.06,2.441,.19,.154,.061,'b68344metal',.023)
        block(u2,-1.06,2.407,.169,.136,.014,light)
for side in (-1,1):
    for v in [-1.23,2.42]:
        for k in range(3):
            u=-12+side*2.4+.795*(k-1)
            line(fruit_names[k],u-.108,v-.537,.797,.060,'fff2cc')
            line(fruit_prices[k],u+.095,v-.537,.797,.074,'ffcc73')
# The grip is the local origin. A separate mesh is carried by the adult.
art.group='OrchardBag'
kraft='dcab6ffleece'; trim='245c47'
for side in (-1,1):
    block(side*.066,0,-.236,.006,.27,.215,kraft)
    block(0,side*.132,-.236,.137,.006,.215,'9f7047')
    block(side*.07,0,-.301,.004,.27,.055,trim)
    block(side*.07,0,-.138,.004,.27,.016,'ebbd7e')
    path=[(side*.071,-.078,-.161),(side*.071,-.066,-.083),(side*.014,-.044,-.013),
          (side*.014,-.033,0),(side*.014,.033,0),(side*.014,.044,-.013),
          (side*.071,.066,-.083),(side*.071,.078,-.161)]
    for a,c in zip(path,path[1:]):rod(a,c,.004,trim,n=7)
    for offset in (-.078,.078):oval(side*.073,offset,-.16,.004,.009,.009,'bc9456metal',16)
    oval(side*.075,0,-.22,.002,.045,.049,'f7d69e',28)
block(0,0,-.343,.132,.26,.006,kraft)
for k in range(3):
    harvest.place('Packed'+str(k),k,(0,0,0),.039,True,fruit_rng,k==0)
# Gusset folds, reinforced rim and stamped fruit motif on both faces.
for side in (-1,1):
    block(side*.073,0,-.146,.004,.268,.009,'f2d39d')
    for offset in (-.103,.103):block(side*.071,offset,-.232,.003,.006,.155,'a37946')
    oval(side*.078,0,-.227,.002,.031,.028,'264d39',24)
    oval(side*.078,-.012,-.192,.002,.013,.006,'43603b',16)
harvest.finish(art)
art.group='MarketDetail'
for s in [-1,1]:
    x=-4+s*2.67
    block(x,6.44,2.88,1.47,.157,.48,'176479')
    line('全 科' if s==1 else '等 候 区',x,6.334,2.859,.212)
    # Slatted salon wall with golden brass detailing.
    for j in range(18):block(4+s*(j+.5)*.208,6.987,1.677,.183,.123,3.35,oak)
    for j in range(3):
        block(4+s*3.779,1.139+j*1.34,1.51,.091,.45,.098,'9f7852metal')
        block(4+s*3.769,1.139+j*1.34,1.58,.081,.39,.022,light)
# Coloured pet shop wall sign and perforated trim
block(12,6.74,2.9,7.44,.27,.525,'b55230')
line('洗 护    /    生 活 馆',12,6.55,2.9,.28)
for (group,c,smooth),(v,f) in shapes.items():
    art.group=group
    mesh(v,f,c,smooth=smooth)
def project(group,o):
    m=o.data
    if group=='FruitBase' or group.startswith(('Pick_', 'Packed')):return
    uv=m.uv_layers.active or m.uv_layers.new(name='UVMap')
    for face in m.polygons:
        axis=max(range(3),key=lambda j:abs(face.normal[j]))
        for k in face.loop_indices:
            x,y,z=m.vertices[m.loops[k].vertex_index].co
            uv.data[k].uv=((y,z),(x,z),(x,y))[axis]
art.export('Market',project)
(art.res.parent/'Market.txt').write_text(''.join('|'.join(f'{n:.4f}' for n in row)+'\n' for row in solids))
