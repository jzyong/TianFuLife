"""Local-only multi-angle comparison. References stay in place and the clip is never copied."""
from pathlib import Path
import json,sys,cv2,mediapipe as mp,numpy as np
base=Path(__file__).resolve().parents[2]
private=base/'Private'
src=Path(sys.argv[1]).resolve()
assert src.is_file()
data=json.loads((private/'Angles27.json').read_text())
rows=[]
observations=json.loads((private/'Xiao-poses.json').read_text())
checks=[]
def compare_pose(obs,render):
    # Match exactly the translation and isotropic scale used on this page.
    # No camera refit, extra rotation or local deformation of either view.
    def span(x):return np.linalg.norm(x[263]-x[33])
    ref=obs[[33,263]].mean(axis=0)
    mapped=(render[:468]-render[[33,263]].mean(axis=0))*(span(obs)/span(render))+ref
    err=np.linalg.norm(mapped-obs,axis=1)
    def region(points):
        return round(float(np.median(err[points])),2)
    assert np.isfinite(err).all() and span(obs)>10
    return dict(span=round(float(span(obs)),2),nose=region([1,2,4,98,327]),
                lips=region([61,291,0,13,14,17]),chin=region([152,148,377]))
def eye(points,width):
    p=np.array(points)
    x,y=p.mean(axis=0)
    return [width,x,y,np.linalg.norm(p[1]-p[0])]
with mp.solutions.face_mesh.FaceMesh(static_image_mode=True,max_num_faces=1,refine_landmarks=True,min_detection_confidence=.24) as fm:
    for a in data:
        time=a['time']
        image=a['name']+'View'+str(time)+'.png'
        frame=cv2.imread(str(base/'Reports/Portrait26/studio'/image))
        h,w=frame.shape[:2]
        face=fm.process(cv2.cvtColor(frame,cv2.COLOR_BGR2RGB)).multi_face_landmarks[0]
        q=np.array([(v.x*w,v.y*h) for v in face.landmark])
        rows.append(dict(time=time,image='../Reports/Portrait26/studio/'+image,ref=eye(a['eyes'],a['width']),render=eye(q[[33,263]],w)))
        if time:
            obs=np.array(observations[str(float(time))])*[1,-1]
            assert np.allclose(obs[[33,263]],a['eyes'])
            rows[-1]['error']=compare_pose(obs,q)
            checks.append(dict(seconds=time,**rows[-1]['error']))
assert len(checks)==8
# Fixed 8x crop. Frame the profile by the ear-to-eye baseline instead
# of an intercanthal span that would include an invisible landmark.
side='XiaoView197.23.png'
assert cv2.imread(str(base/'Reports/Portrait26/studio'/side)).shape[:2]==(1200,1120)
rows.append(dict(time=197.24,image='../Reports/Portrait26/studio/'+side,
                 ref=[272,155,200,50],render=[1120,560,520,400]))
stats=base/'Reports/Portrait26/qa/clip.json'
stats.write_text(json.dumps(dict(unit='original video pixels',alignment='outer canthus midpoint and span',
                                 statistic='median distance by region',frames=checks),indent=2)+'\n')
page="""<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>TianfuLife · 转头与表情对照</title>
<style>
*{box-sizing:border-box}body{max-width:1060px;margin:auto;padding:3vh 18px;background:#11171d;color:#eff3f5;font:15px/1.65 system-ui}
header,nav,footer{display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap;gap:9px}
h1{font-size:21px;font-weight:570}button,a,.pick{background:#212b33;color:#d6e6ee;padding:7px 14px;border:1px solid #374550;cursor:pointer;border-radius:8px;font:inherit;text-decoration:none}
button[aria-pressed=true]{background:#c0e4d9;color:#142a26}main{display:grid;grid-template-columns:1fr 1fr;gap:14px;margin:20px 0}
section{aspect-ratio:1/1.1;background:#222c37;border-radius:14px;position:relative;overflow:hidden}
img,video{position:absolute;max-width:none;left:50%;top:44%}b{position:absolute;left:15px;bottom:15px;background:#0a151ecc;font-size:13px;padding:3px 9px;border-radius:6px;font-weight:460}
p,small{color:#a7bbc6}p{max-width:820px}small{font-size:13px}nav{justify-content:start}input{accent-color:#a9e7d0;width:min(36vw,272px);vertical-align:middle}
@media(max-width:640px){body{padding:12px 6px;font-size:13px}button,a,.pick{padding:6px 9px}b{left:6px;bottom:5px;font-size:10px}main{gap:4px}}
</style>
<header><h1>转头与表情对照</h1><a href="Portrait26.html">返回原照对照</a></header>
<nav></nav>
<main>
<section><img src="05.jpg" alt="Lin 原照"><video muted playsinline preload="metadata" hidden></video><b id="label"></b></section>
<section><img alt="同角度三维渲染"><img src="05.jpg" alt="" hidden><video muted playsinline preload="metadata" hidden></video><b>Blender · 近似角度</b></section>
</main>
<footer><label>在模型上叠加原片　<input type="range" min="0" max="100" value="0"> <output>0%</output></label><label class="pick">从本机选取原视频<input type="file" hidden accept="video/*"></label></footer>
<p id="state"></p>
<small>原片和渲染保留各自角度，除 03:17 外，均按外眼角中点和间距定位。头部姿势、视线与光照为估计值。转头时的遮挡和运动模糊会影响对齐。此页只在本机读取原片。</small>
<script>
const rows=ROWS,labels=['Lin · 05 号照片','转左 · 01:51','转右 · 02:20','放松 · 05:21','大笑 · 05:31','微笑 · 05:36','侧面 · 00:15','侧面 · 03:34','侧面 · 06:30','轮廓 · 03:17']
const [src,pic,overlay]=document.querySelectorAll('img'),videos=document.querySelectorAll('video')
const slider=document.querySelector('input'),state=document.querySelector('#state')
let index=0,localURL=''
function place(el,[width,x,y,d]){
  const k=.347*el.parentElement.clientWidth/d
  el.style.width=width*k+'px'
  el.style.transform='translate('+(-x*k)+'px,'+(-y*k)+'px)'
}
function fade(){
  overlay.style.opacity=videos[1].style.opacity=slider.value/100
  document.querySelector('output').value=slider.value+'%'
}
function seek(v){
  if(rows[index].time&&v.readyState>=1)v.currentTime=rows[index].time+.009
}
function change(i){
 index=i
 const row=rows[i]
 document.querySelectorAll('button').forEach((el,k)=>el.setAttribute('aria-pressed',k===i))
 pic.src=row.image
 place(pic,row.render)
 src.hidden=overlay.hidden=!!row.time
 for(const el of [src,overlay,...videos])place(el,row.ref)
 document.querySelector('#label').textContent=row.time?'视频 · '+labels[i].slice(-5):'Lin · 05 号照片'
 state.textContent=row.time?'正在定位视频…':'05 号照片用于检查眉骨到鼻尖的轮廓和下颌转折。'
 for(const v of videos){
  v.hidden=!row.time
  if(row.time){
   if(!v.src)v.src=localURL||CLIP
   else if(v.error)statusMessage()
   else if(v.readyState>=1&&Math.abs(v.currentTime-row.time)<.02)ready()
   else seek(v)
  }
 }
 fade()
}
function ready(){
 if(!index)return
 const e=rows[index].error
 if(!e){
   state.textContent='03:17.23 · 远侧眼角被遮挡。用耳廓、近侧眼角和鼻尖估计机位，核对短发、嘴唇与下颌的轮廓。该帧不计入双眼对齐统计。'
   return
 }
 state.textContent=`原片 272 × 480。按当前机位对齐后，鼻部、嘴唇和下巴的点位偏差中位数分别为 ${e.nose}、${e.lips}、${e.chin} 个原片像素。`
}
function statusMessage(){if(index)state.textContent='无法读取原视频。请从本机选取原 MP4，或在支持该视频编码的浏览器中打开。'}
for (const v of videos){
 v.onloadedmetadata=()=>seek(v);v.onseeked=ready;v.onerror=statusMessage
}
document.querySelector('input[type=file]').onchange=e=>{
 const f=e.target.files[0];if(!f)return
 if(localURL)URL.revokeObjectURL(localURL)
 localURL=URL.createObjectURL(f);for(const v of videos)v.src=localURL
 change(index||1)
}
labels.forEach((label,i)=>{const b=document.createElement('button');b.textContent=label;b.onclick=()=>change(i);document.querySelector('nav').appendChild(b)})
window.onresize=()=>change(index)
slider.oninput=fade
change(0)
</script></html>"""
target=private/'Angles27.html'
target.write_text(page.replace('=ROWS,','= '+json.dumps(rows)+',').replace('||CLIP','||'+json.dumps(src.as_uri())))
target.chmod(0o600)
print(target,len(rows))
