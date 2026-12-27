"""Generate a local registration viewer in Private, with no copied photographs."""
import json,os,sys
from pathlib import Path
import cv2,mediapipe as mp,numpy as np
root=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(root/'Tools'))
from portrait_views import photos
private=root/'Private'
result=root/'Reports/Portrait26/final'
def view(file,aligned=None,rect=None):
    src=cv2.imread(str(file))
    original_width=src.shape[1]
    x0=y0=0
    if rect is not None:
        x0,y0,x1,y1=rect
        src=src[y0:y1,x0:x1]
    height,width=src.shape[:2]
    faces=detector.process(cv2.cvtColor(src,cv2.COLOR_BGR2RGB)).multi_face_landmarks
    candidates=[np.array([[v.x*width,v.y*height] for v in f.landmark[:468]]) for f in faces]
    points=max(candidates,key=lambda x:np.linalg.norm(x[263]-x[33]))
    if rect is not None:assert len(candidates)==1
    points+=[x0,y0]
    eyes=points[[33,263]]
    axis=eyes[1]-eyes[0]
    if aligned is not None:
        rotation=np.array([axis,[-axis[1],axis[0]]])
        aligned.append((points-eyes.mean(axis=0))@rotation.T*100/(axis@axis))
    return [os.path.relpath(file,private),original_width,*eyes.mean(axis=0),float(np.linalg.norm(axis)),float(np.arctan2(axis[1],axis[0]))]
data={}
summary={'unit':'outer canthus distance = 100','landmarks':468,'median':{},'softLight':{}}
with mp.solutions.face_mesh.FaceMesh(static_image_mode=True,max_num_faces=2,refine_landmarks=True,min_detection_confidence=.36) as detector:
    for name,photo in [('Lin','30.jpg'),('Xiao','26.jpg')]:
        aligned=[]
        data[name]=[view(private/photo,aligned),view(result.parent/'studio'/(name+'Match.png'),aligned),
                    view(result/(name+'0.png')),view(result/(name+'45.png'))]
        alt=result.parent/'lighting'/(name+'Match.png')
        assert alt.stat().st_mtime>=(root/'ArtSource/PortraitMasters'/(name+'.blend')).stat().st_mtime
        assert cv2.imread(str(alt)).shape==cv2.imread(str(private/data[name][1][0])).shape
        # Both lights share one camera. A second registration would turn
        # detector variation into an artificial shift when toggling lights.
        data[name].append([os.path.relpath(alt,private),*data[name][1][1:]])
        # Additional references use the exact face boxes from the checks.
        # Keep only framing data in Private. No crops are written to disk.
        data[name].append([data[name][0]]+[view(private/f'{index:02}.jpg',rect=box)
                                           for index,box in photos[name].items()])
        # Diagnostic only. Detect the soft-light version independently
        # for the report without altering either view transform on the page.
        view(alt,aligned)
        summary['softLight'][name]=round(float(np.median(np.linalg.norm(aligned[0]-aligned[2],axis=1))),3)
        distances=np.linalg.norm(aligned[0]-aligned[1],axis=1)
        summary['median'][name]=round(float(np.median(distances)),3)
(result.parent/'qa'/'registration.json').write_text(json.dumps(summary,indent=2)+'\n')
page="""<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>本机面部对照</title>
<style>
body{margin:3vh auto;padding:0 4vw;max-width:1100px;background:#111820;color:#f5f2ed;font:15px/1.7 system-ui}
header,nav,footer,label{display:flex;align-items:center;justify-content:space-between;gap:12px;flex-wrap:wrap}h1{font-size:23px;font-weight:550}
button,a,select{cursor:pointer;background:#263341;border:0;color:inherit;padding:8px 16px;border-radius:6px;font:inherit;text-decoration:none}
button[aria-pressed=true]{color:#172026;background:#c3ead3}main{display:flex;gap:1.5%;margin:17px 0}
section{position:relative;flex:1;aspect-ratio:1/1.12;overflow:hidden;border-radius:12px;background:#242b32}
img{position:absolute;top:42%;left:50%;transform-origin:0 0;pointer-events:none}
b{position:absolute;top:12px;left:12px;border-radius:6px;font-size:13px;font-weight:500;background:#102032cc;padding:4px 10px}
section:after{content:"";position:absolute;left:0;top:var(--line,42%);height:1px;background:#ceffdf77;width:100%}
main.clean section:after{display:none}
.sources{margin-top:16px;justify-content:flex-start;color:#b9c6d2;font-size:14px}.sources select{color:#fff}#note{font-size:13px}.details{margin-top:15px;justify-content:flex-start}.details label{margin-left:auto}
#light{margin-left:0}#light[hidden]{display:none}.details input{width:16px;height:16px}
input{accent-color:#bce6c9;width:min(28vw,250px)}p{color:#b9c6d2}
@media(max-width:660px){body{font-size:13px}button,a,select{padding:5px 9px}main{display:block}section{margin-bottom:12px}}
</style>
<header><h1>本机面部对照</h1><nav><button>Lin</button><button>Xiao</button><a href="Angles27.html">转头与视频表情 ↗</a><a href="../Reports/Portrait26/index.html">返回三维模型</a></nav></header>
<nav class="sources"><label>参考照片 <select aria-label="参考照片"></select></label><span id="note"></span></nav>
<nav class="details" aria-label="同步放大"><button>整脸</button><button>眉眼</button><button>鼻唇</button><button>发际线</button><label><input type="checkbox" checked>眼角辅助线</label><label id="light"><input type="checkbox">柔和窗光</label></nav>
<main><section><img alt="原始参考"><b></b></section><section><img alt="模型画面"><img alt="参考叠加"><b>TianfuLife · 实机</b></section></main>
<footer><nav><button>原照角度</button><button>实机正面</button><button>实机 45°</button></nav><label>右图叠加原照<input type="range" min="0" max="100" value="0"><output></output></label></footer>
<p>在“原照角度”勾选“柔和窗光”，可在固定机位下对比两种布光与曝光。按两侧外眼角对齐画面，仅调整显示位置、旋转与等比缩放。原照和实机的表情、视角、拍摄距离有所不同。45° 适合观察轮廓，叠加范围不代表重建精度。本页在打开时读取本机照片。</p>
<script>
const data=DATA,buttons=document.querySelectorAll('header button,footer button'),images=document.querySelectorAll('img'),slider=document.querySelector('input[type=range]')
const zones=document.querySelectorAll('.details button'),guide=document.querySelector('.details input'),main=document.querySelector('main')
const light=document.querySelector('#light input')
let name=location.hash==='#Xiao'?'Xiao':'Lin',angle=1,zone=0
// A shared transform in units of the outer canthus span keeps the
// reference and render registered, including when changing the angle.
const framing=[[.423,0],[.85,-.04],[1.17,.51],[.665,-.64]]
function target(im,[url,w,x,y,span,theta]){
 const [size,offset]=framing[zone], k=size*im.parentElement.clientWidth/span
 im.style.top='var(--line)'
 im.style.width=w*k+'px'
 im.style.transform='rotate('+(-theta)+'rad) translate('+(-x*k)+'px,'+(-y*k)+'px)'
 if(im.getAttribute('src')!==url)im.src=url
}
const picker=document.querySelector('select'), note=document.querySelector('#note')
function options(){
 picker.replaceChildren(...data[name][5].map(([url],i)=>new Option(url.slice(0,2)+' 号 · '+(i?'保留照':'主照'),i)))
}
function draw(){
 const [size,offset]=framing[zone]
 main.style.setProperty('--line',(zone===0?42:50-100*offset*size/1.12)+'%')
 main.classList.toggle('clean',!guide.checked)
 zones.forEach((b,i)=>b.setAttribute('aria-pressed',i===zone))
 const alternate=angle===1&&light.checked
 light.parentElement.hidden=angle!==1
 const f=data[name],source=f[5][+picker.value]
 note.textContent=+picker.value?'保留照仅用于核对。右侧机位不会随照片改变。':'主照用于建模。选择其他照片可查看不同角度与表情。'
 target(images[0],source);target(images[1],f[alternate?4:angle]);target(images[2],source)
 images[2].style.opacity=slider.value/100
 document.querySelectorAll('b')[1].textContent=alternate?'Blender · 柔和窗光':angle===1?'Blender · 近似主照角度':'TianfuLife · 实机'
 document.querySelector('output').value=slider.value+'%'
 document.querySelector('b').textContent=name+' · '+source[0]
 buttons.forEach((b,i)=>b.setAttribute('aria-pressed',i<2?b.textContent===name:i-1===angle))
}
buttons.forEach((b,i)=>b.onclick=()=>{if(i<2){name=b.textContent;options()}else angle=i-1;draw()})
zones.forEach((b,i)=>b.onclick=()=>{zone=i;draw()})
options();picker.onchange=light.onchange=guide.onchange=draw
window.onresize=draw;slider.oninput=draw;draw()
</script></html>"""
path=private/'Portrait26.html'
path.write_text(page.replace('=DATA,','= '+json.dumps(data)+','))
path.chmod(0o600)
print(path)
