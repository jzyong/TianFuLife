from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont
from fontTools import subset
from pathlib import Path
folder=Path('Project/Assets')
text=''.join(f.read_text() for f in [*folder.glob('Scripts/*.cs'),*folder.glob('Resources/*.txt')])+'川上汽通用↑→·万东北一路号定安路出口本草荟距离到达施工救援站台停车装载作业举升喷水火警出动模式卸货进度操作车门行驶换线自动制动事件前往城市请求开关切换终点'
font=TTFont('.cache/Noto.ttf')
s=subset.Subsetter();s.populate(text=text+''.join(map(chr,range(32,127))));s.subset(font)
instantiateVariableFont(font,{'wght':500},inplace=True)
font.save(folder/'Resources/DriveSans.ttf')
