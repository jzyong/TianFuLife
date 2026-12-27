"""Build a mip-safe road glyph atlas and audit existing Tianfu Avenue coverage."""
from pathlib import Path
from collections import Counter
import csv
from PIL import Image, ImageDraw, ImageFont

assets = Path('Project/Assets/Resources')
roads = [s.split('|') for s in (assets/'Roads.txt').read_text().splitlines()]
rules = {s.split('|')[0]:s.split('|')[1:] for s in (assets/'RoadRules.txt').read_text().splitlines()}
glyphs = ''.join(sorted(set(''.join(r[4] for r in roads)+'0123456789左右前方路口')))
assert len(glyphs) <= 1024
atlas = Image.new('RGB',(2048,2048),'#115489')
draw = ImageDraw.Draw(atlas)
font = ImageFont.truetype('.cache/Noto.ttf',51)
for i,ch in enumerate(glyphs):
    x,y = (i%32)*64+32,(i//32)*64+32
    l,t,r,b = draw.textbbox((0,0),ch,font=font)
    draw.text((x-(l+r)/2,y-(b+t)/2),ch,font=font,fill='white')
atlas.save(assets/'RoadGlyphs.png')
(assets/'RoadGlyphs.txt').write_text(glyphs)
out=Path('Reports/driveplus')
out.mkdir(exist_ok=True,parents=True)
counts=Counter()
with (out/'avenue.csv').open('w',newline='',encoding='utf-8-sig') as f:
    writer=csv.writer(f)
    writer.writerow(['路段','道路编号','起点X,Z','终点X,Z','单行','路宽m','限速','限速来源','标注车道数','街景依据'])
    for a,b,width,one,name,way in roads:
        if not name.startswith('天府大道'):continue
        speed,posted,lanes=rules[way]
        counts[name]+=1
        writer.writerow([name,way,a,b,one,round(float(width),2),speed,
                         '路网标注' if posted=='1' else '模拟',lanes,
                         '路网几何，灯型与绿化按路段推定'])
print(len(glyphs),'glyphs, directed road records:',sum(counts.values()),dict(counts))
