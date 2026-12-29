"""Bake original bilingual sign lettering into clockwise triangles, with Noto Sans SC (OFL)."""
from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools.pens.basePen import BasePen
import shapely as geo
from shapely.geometry.polygon import orient

font=TTFont('.cache/Noto.ttf')
glyphs=font.getGlyphSet(location={'wght':650})
scale=font['head'].unitsPerEm
cmap=font.getBestCmap()

class Paths(BasePen):
    def __init__(self):
        super().__init__(glyphs)
        self.surface=geo.Polygon()
    def _moveTo(self,p):
        self.path=[p]
    def _lineTo(self,p):
        self.path.append(p)
    def _qCurveToOne(self,p,q):
        a=self.path[-1]
        for t in (.25,.5,.75,1):
            self.path.append(tuple((1-t)**2*x+2*t*(1-t)*y+t*t*z for x,y,z in zip(a,p,q)))
    def _closePath(self):
        if len(self.path)>=3:
            self.surface=self.surface.symmetric_difference(geo.Polygon(self.path).buffer(0))

def letters(label):
    width=0
    polys=[]
    for c in label:
        g=glyphs[cmap[ord(c)]]
        paths=Paths()
        g.draw(paths)
        for p in geo.constrained_delaunay_triangles(paths.surface.simplify(6)).geoms:
            polys.extend((x+width,y) for x,y in list(orient(p,sign=-1).exterior.coords)[:3])
        width+=g.width+45
    center=(max(y for x,y in polys)+min(y for x,y in polys))/2
    return ';'.join('%.4f,%.4f'%((x-width/2)/scale,(y-center)/scale) for x,y in polys)

targets=['锦江漫游','CHENGDU','观光车','出口','5','江','桥','城','RIVER','BRIDGE','CITY','天府双塔','南塔','北塔','TIANFU','F1','F2','F3','F4','F5','G1','G2','本草荟','空中花园','1','R',
         '乐学巷','万东北一路','LEXUE LANE','WANDONGBEI 1ST RD','南','北','东','西','四川天府新区第六小学','志学巷','67','TIANFU NO. 6 PRIMARY SCHOOL','6','府滨北路','中和','锦江','五岔子大桥','茶','书','水岸','FUBIN NORTH RD','渔火水岸','JINJIANG','江滩公园','世纪城路','JIANGTAN PARK','SHIJICHENG RD','1号楼','2号楼','3号楼','4号楼','5号楼','6号楼','7号楼','8号楼','9号楼','10号楼','银杏书亭','交子大道','GINKGO','JIAOZI AVE']
targets+=['进站','万安','WAN AN','售票','服务中心','A','B1','B2','C1','C2','D','A D','B1 B2','C1 C2','EXIT','TICKETS','SERVICE','无障碍电梯','ELEVATOR','C','万安站']
out=Path('Project/Assets/Resources/HallType.txt')
out.write_text(''.join(f'{s}|{letters(s)}\n' for s in targets))
print(out.stat().st_size,'bytes')
