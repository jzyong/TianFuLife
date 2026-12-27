"""Render the street review locator from the actual player data, north up."""
from pathlib import Path
from xml.sax.saxutils import escape
root=Path(__file__).resolve().parents[1]
data=root/'Project/Assets/Resources'
out=root/'Reports/streets/location.svg'
def point(p):return tuple(map(float,p.split(',')))
parts=['<svg xmlns="http://www.w3.org/2000/svg" viewBox="-290 -650 700 800"><rect x="-290" y="-650" width="700" height="800" fill="#dde5d9"/>']
for row in (data/'Districts.txt').read_text().splitlines():
    kind,name,_,ring=row.split('|')
    if kind!='E' or not name.startswith('三利麓山城'):continue
    points=' '.join(f'{x},{-z}' for x,z in map(point,ring.split(';')))
    parts.append(f'<polygon points="{points}" fill="#bccfb9" stroke="#95b5a0" stroke-width="2"/>')
ways=[]
for line in (data/'Roads.txt').read_text().splitlines():
    a,b,width,one,name,number=line.split('|')
    x,z=point(a);u,v=point(b)
    if min(x,u)>410 or max(x,u)<-290 or min(z,v)>650 or max(z,v)<-150:continue
    ways.append((name,float(width),f'M{x} {-z} L{u} {-v}'))
for selected in (False,True):
    for name,width,path in ways:
        if selected!=(name in ('万东北一路','定安路','锦翰路')):continue
        color='#698f83' if selected else '#f7faf6'
        parts.append(f'<path d="{path}" stroke="{color}" stroke-width="{width+1}" stroke-linecap="round"/>')
def building(x,z,angle,w,d):
    parts.append(f'<rect transform="translate({x} {-z}) rotate({angle})" x="{-w/2}" y="{-d/2}" width="{w}" height="{d}" fill="#3f625d"/>')
for j in range(3):building(-47+51*j,41+9*j,6,27 if j>=2 else 30,17)
for j in range(4):building(-60+49*j,-54-5*j,-6,27 if j>=2 else 30,17)
for row in (data/'Hexu.txt').read_text().splitlines():
    _,_,p,w,d,yaw=row.split('|')
    building(*point(p),yaw,float(w),float(d))
for x,z,label in [(-28,4,'本草荟'),(-75,218,'定安路'),(113,273,'万安站'),(152,365,'锦翰路'),(208,598,'金泰和序')]:
    parts.append(f'<text x="{x}" y="{-z}" font-weight="600" font-size="27" fill="#22423b" stroke="#dfe8da" stroke-width="6" paint-order="stroke">{escape(label)}</text>')
parts.append('<path d="M-236 -555 l13 -42 13 42 -13 -10Z" fill="#274b42"/><text x="-223" y="-606" font-size="25" text-anchor="middle" fill="#274b42">N</text></svg>')
out.write_text('\n'.join(parts))
