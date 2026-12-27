"""Raised bilingual signs on the estimated B1 and street furniture. Coordinates in game order."""
import sys,os
sys.path.insert(0,os.path.abspath('Tools'))
import art
from art import *
art.reset()
font=b.data.fonts.load(str(res.parent/'DriveSans.ttf'))
def sign(text,x,h,z,size,angle,colour='fff1c6',group='Entry',depth=.009):
    cv=b.data.curves.new(group,'FONT')
    cv.font=font;cv.body=text;cv.size=size;cv.align_x='CENTER';cv.align_y='CENTER'
    cv.extrude=depth;cv.resolution_u=2 if group.startswith('Exit') else 4
    ob=b.data.objects.new(group,cv);b.context.collection.objects.link(ob)
    ob.location=(x,z,h);ob.rotation_euler=(pi/2,0,angle*pi/180)
    cv.materials.append(mat(colour));art.pieces.append((ob,group))
for a in (1,-1):
    sign('三 利 麓 山 城    ·    本 草 荟',-76+.221*a,3.86,0,.57,90*a)
    for i in range(7):
        sign('B1   /   A %02d'%(i+9),-18+i*9,-2.25,a*19.57,.76,0 if a>0 else 180,'e2f5e9','Parking')
sign('↑  出口    EXIT',-17.906,-1.17,2,.44,90,'e2f8ff','Parking')
sign('本 草 荟',-80.99,1.62,-10.37,.95,-90,'e5bf7dmetal')
sign('S A N L I    /    L U S H A N   C I T Y',-80.986,.88,-10.37,.23,-90,'ffe5ac')
sign('万东北一路   66 号',-80.99,1.37,10.37,.51,-90,'ffe5ac')
angle=math.atan2(38,53.75);c=cos(angle);s=sin(angle)
# Match SignalHead in Wanan.cs. Keep the lettering on the driver-facing side.
for label,y,size in [('定安路   →',5.48,.385),('DINGAN LU',5.15,.218)]:
    sign(label,-181.06+s*13.134+c*4.53,y,172.74-c*13.134+s*4.53,size,angle*180/pi,'ffffff','Street')
for a in (-1,1):
    for label,y,size in [('万东北一路',5.48,.405),('WANDONGBEI 1 LU',5.15,.206)]:
        sign(label,-181.06-a*16.134,y,177.53-a*9.19,size,-90*a,'ffffff','Street')
sign('万 安     WAN AN',-119.566,2.73,70.812,.39,123.5,'ffffff','Street')
# Same stop-line centres and mast offset as TransferJunction.cs.
for x,z,yaw,w,label,en in [(75.6,167.89,90.91,9.75,'锦翰路','JINHAN LU'),
        (127.6,177.37,-87.29,9.75,'锦翰路','JINHAN LU'),
        (113.94,154.21,-11.58,11.55,'定安路','DINGAN LU'),
        (90.66,194.27,169.47,11.55,'定安路','DINGAN LU')]:
    f=math.radians(yaw);across=w*.5+1.134-2.08
    for line,h,size in [(label,5.48,.405),(en,5.15,.217)]:
        sign(line,x+cos(f)*across-sin(f)*.132,h,z-sin(f)*across-cos(f)*.132,size,-yaw,'ffffff','Crossroads')
# Geometry and letters share the same site transforms. Blender +Y is game +Z.
for row in (res.parent/'Wanan.txt').read_text().splitlines():
    code,xy,angle,street=row.split('|')
    x0,z0=map(float,xy.split(','));yaw=float(angle)
    a=math.radians(yaw)
    def metro(text,x,h,z,size,turn=0):
        sign(text,x0+x*cos(a)+z*sin(a),h,z0-x*sin(a)+z*cos(a),size,-yaw-turn,'e2f8ff','Exit'+code,depth=.004)
    metro('6',-2.69,3.496,-8.375,.49)
    metro("万 安    Wan'an",-.34,3.5,-8.375,.59)
    metro(code,2.594,3.496,-8.375,.55)
    metro(code,-4.23,3.096,-9.62,.55)
    metro("6    万 安    Wan'an      "+code,3.268*int(street),3.53,-2.19,.44,-90*int(street))
art.export('Wayfinding')
