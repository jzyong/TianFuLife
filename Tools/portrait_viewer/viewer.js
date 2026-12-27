import cameras from './cameras.json'
import track from './take.json'
import * as T from 'three'
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'
import {OrbitControls} from 'three/addons/controls/OrbitControls.js'
const $=s=>document.querySelector(s),box=$('#view'),canvas=$('canvas'),hint=$('#hint'),still=$('#still')
let role='Lin',mode='turn',shot='',wire=false,model,renderer,controls
const cache={},scene=new T.Scene(),camera=new T.PerspectiveCamera(23,1,.005,30)
const vals={Smile:.25,Blink:0,Gaze:0,LookDown:0,PartLips:0,PressLips:0}
let demo=0,stored,since,playing=0,turn=null,performanceFace=null,prior=null
function pauseTake(){
 cancelAnimationFrame(playing);playing=0
 $('#take').textContent='播放动作'
}
function leaveTake(){
 pauseTake()
 if(!performanceFace)return
 turn.quaternion.identity()
 performanceFace=null
 Object.assign(vals,prior);displayValues()
 $('#cursor').value=1;$('#number').value=1
 pose()
}
function sampleTake(index){
 if(role!=='Xiao'||!model||!renderer||!turn)return
 stop()
 if(shot)frame('front')
 if(!performanceFace)prior={...vals}
 const i=Math.min(track.keys.length-1,Math.max(0,Math.round(index)))
 const [x,y,z,w,Smile,Blink,gaze,LookDown,PartLips]=track.keys[i]
 turn.quaternion.set(x,z,-y,w).normalize()
 performanceFace={Smile,Blink,LookLeft:Math.max(0,-gaze),LookRight:Math.max(0,gaze),LookDown,PartLips}
 Object.assign(vals,{Smile,Blink,Gaze:gaze,LookDown,PartLips})
 $('#cursor').value=i+1;$('#number').value=i+1
 displayValues();pose()
}
$('#cursor').oninput=e=>{pauseTake();sampleTake(+e.target.value-1)}
$('#return').onclick=leaveTake
$('#take').onclick=()=>{
 if(playing){pauseTake();return}
 if(!turn||!model||role!=='Xiao')return
 const last=track.keys.length-1
 const frameIndex=+$('#cursor').value-1
 const start=performance.now()-1000*(frameIndex>=last?0:frameIndex)/track.fps
 function step(time){
   const i=(time-start)*track.fps/1000
   sampleTake(i)
   if(i>=last){pauseTake();return}
   playing=requestAnimationFrame(step)
 }
 $('#take').textContent='暂停'
 playing=requestAnimationFrame(step)
}
function displayValues(){
 const inputs=document.querySelectorAll('#sliders input')
 for(const [k,key] of ['Smile','Blink','Gaze','LookDown','PartLips','PressLips'].entries()){
   const input=inputs[k];input.value=Math.round(vals[key]*100)
   input.nextElementSibling.value=input.value
 }
}
function stop(){
 if(!demo)return
 cancelAnimationFrame(demo);demo=0
 Object.assign(vals,stored);displayValues()
 $('#play').textContent='表情演示';$('#play').setAttribute('aria-pressed','false')
 pose()
}
function animate(now){
 const t=(now-since)/1000,pi=Math.PI
 if(t>=7.2){stop();return}
 const ease=x=>(1-Math.cos(pi*Math.max(0,Math.min(1,x))))*.5
 const event=(at,length)=>ease((t-at)/length)-ease((t-at-length)/length)
 const w=ease(t/.56)*ease((7.2-t)/.58)
 vals.Smile=stored.Smile*(1-w)+w*(.08+.9*event(2.35,1.8))
 vals.Blink=stored.Blink*(1-w)+event(.86,.103)+event(2.23,.096)+event(5.7,.12)
 vals.LookDown=stored.LookDown*(1-w)+.86*event(4.98,.82)
 vals.PressLips=stored.PressLips*(1-w)+.89*event(.88,.63)
 vals.PartLips=stored.PartLips*(1-w)+.47*event(4.91,.9)
 vals.Gaze=stored.Gaze*(1-w)+.82*(ease((t-.79)/.19)-ease((t-1.96)/.18))-.75*(ease((t-2.07)/.16)-ease((t-3.65)/.54))
 displayValues();pose();demo=requestAnimationFrame(animate)
}
$('#play').onclick=()=>{
 leaveTake()
 if(demo){stop();return}
 if(!model||!renderer)return
 if(shot)frame('front')
 stored={...vals};since=performance.now()
 $('#play').textContent='停止演示';$('#play').setAttribute('aria-pressed','true')
 demo=requestAnimationFrame(animate)
}
const draw=()=>{if(renderer&&!shot)renderer.render(scene,camera)}
const size=()=>{camera.aspect=box.clientWidth/box.clientHeight;camera.updateProjectionMatrix();renderer?.setSize(box.clientWidth,box.clientHeight,false);draw()}
try {
 renderer=new T.WebGLRenderer({canvas,alpha:true,antialias:true})
 renderer.setPixelRatio(Math.min(2,devicePixelRatio))
 controls=new OrbitControls(camera,canvas)
 controls.minDistance=.19;controls.maxDistance=9
 controls.addEventListener('change',draw)
 // A broad key and fill prevent crushed eye sockets on small displays.
 scene.add(new T.HemisphereLight(0xe7efff,0xffe1d6,1.19))
 for(const [x,y,z,color,power] of [[-2.6,3.6,3.45,0xfff2e6,2.08],[3,1,2,0xc9dfff,.95],[2,2,-2,0xffe2c9,2.96]]){
  const light=new T.DirectionalLight(color,power);light.position.set(x,y,z);scene.add(light)
 }
 new ResizeObserver(size).observe(box);size()
}catch(e){console.warn(e)}
function pose(){
 model?.traverse(n=>{
   if(!n.isMesh)return
   n.material.wireframe=wire
   if(!n.morphTargetDictionary)return
   const lids=vals.Blink+(1-vals.Blink)*vals.Smile*(role==='Xiao'?.208:.076)
   const blink=lids+(1-lids)*vals.LookDown*.24
   const v=performanceFace||{...vals,PressLips:vals.PressLips*(1-.35*vals.Smile),Blink:blink,LookDown:vals.LookDown*(1-blink),PartLips:vals.PartLips*(1-vals.Smile),LookLeft:Math.max(-vals.Gaze,0)*(1-blink),LookRight:Math.max(vals.Gaze,0)*(1-blink)}
   for(const [key,i] of Object.entries(n.morphTargetDictionary))n.morphTargetInfluences[i]=v[key]||0
 })
 draw()
}
function select(){
 for(const b of document.querySelectorAll('button[data-role],button[data-shot],button[data-cam]'))b.setAttribute('aria-pressed',b.dataset.role===role||b.dataset.shot===shot||(!shot&&b.dataset.cam===mode))
 $('#wire').setAttribute('aria-pressed',wire&&!shot)
 $('h1').textContent=role;$('em').textContent='PORTRAIT STUDY  /  0'+(role==='Lin'?1:2)
 $('#link').href='../../ArtSource/PortraitMasters/'+(shot.endsWith('Pair.png')?'Pair':role)+'.blend'
 $('#tag').textContent=((/(Pair|Cabin)\.png$/.test(shot))?'LIN + XIAO':role.toUpperCase())+'  /  '+(shot?(shot.startsWith('studio')?'CYCLES':'TIANFULIFE HDRP'):'3D')
}
function showStill(path){
 leaveTake();stop();shot=path;still.src=path.replace('@',role);still.hidden=false;canvas.hidden=true
 hint.textContent='选择三维视角可返回模型';select()
}
function frame(m){
 if(!renderer){showStill('studio/@Portrait.png');hint.textContent='三维预览需要 WebGL 2';return}
 shot='';mode=m;canvas.hidden=false;still.hidden=true;select();size()
 hint.textContent=model?'拖动旋转 · 滚轮缩放':'正在载入本地模型…'
 camera.up.set(0,1,0)
 if(m==='reference'){
   const {matrix:M,lens}=cameras[role]
   // glTF Y-up conversion followed by the viewer's half turn around Y.
   const axis=j=>new T.Vector3(-M[0][j],M[2][j],M[1][j])
   camera.position.copy(axis(3))
   camera.up.copy(axis(1))
   controls.target.copy(camera.position).addScaledVector(axis(2),role==='Lin'?-.90:-.62)
   camera.fov=2*Math.atan(18/lens*Math.max(1,.8/camera.aspect))*180/Math.PI
   camera.updateProjectionMatrix()
   controls.update();pose();return
 }
 camera.fov=23;camera.updateProjectionMatrix()
 const full=m==='full'||m==='back',k=role==='Lin'?1:.735
 const yaw=({front:0,turn:.7854,side:1.5708,full:.15,back:Math.PI})[m]
 const r=(full?4.72*k:.98*(k===1?1:.92))*Math.max(1,.69/camera.aspect)
 controls.target.set(0,full?-.04*k:k===1?.632:.463,0)
 camera.position.set(r*Math.sin(yaw),controls.target.y+r*.035,r*Math.cos(yaw))
 controls.update();pose()
}
function mount(){
 if(model)scene.remove(model)
 model=cache[role];if(model)scene.add(model)
 if(shot)showStill(shot);else frame(mode)
}
window.loadCast=(key,encoded)=>{
 const a=Uint8Array.from(atob(encoded),c=>c.charCodeAt(0))
 new GLTFLoader().parse(a.buffer,'',g=>{
   g.scene.rotation.y=Math.PI
   const seen=new Set()
   g.scene.traverse(mesh=>{
     if(!mesh.isMesh||seen.has(mesh.material))return
     const m=mesh.material;seen.add(m)
     if(m.name==='mffffff'+key){
       m.color.multiplyScalar(1.075)
       // Atlas coordinates follow the fitted facial frame. Preserve
       // higher gloss on the lower lip, nose and tear film in WebGL.
       const kid=key==='Xiao'
       m.onBeforeCompile=shader=>{
         shader.fragmentShader=shader.fragmentShader.replace('#include <roughnessmap_fragment>',`
          #include <roughnessmap_fragment>
          // Blender exports 1 - V to glTF. Recover the coordinates used
          // by the original skin bake before evaluating the surface oils.
          vec2 mm=(vec2(vMapUv.x,1.-vMapUv.y)-vec2(.5,.6))*vec2(190.,198.);
          vec2 tip=(mm-vec2(0.,${kid?'-25.':'-31.'}))/vec2(13.,17.);
          vec2 lips=(mm-vec2(1.,${kid?'-56.':'-65.'}))/vec2(16.,5.);
          vec2 eyelid=(vec2(abs(mm.x),mm.y)-vec2(${kid?'28.':'32.'},-1.))/vec2(13.,7.);
          vec2 forehead=(mm-vec2(0.,30.))/vec2(34.,18.);
          roughnessFactor=clamp(roughnessFactor-.089*exp(-dot(tip,tip))-.142*exp(-dot(lips,lips))
            -.062*exp(-dot(eyelid,eyelid))-.054*exp(-dot(forehead,forehead)),.31,.61);`)
       }
       m.customProgramCacheKey=()=>key+'Skin'
     }
     if(m.name.endsWith('iris')){
       m.roughness=.205
       // Soft sky reflection varies with camera and corneal normal.
       m.onBeforeCompile=shader=>{
         shader.fragmentShader=shader.fragmentShader.replace('#include <opaque_fragment>',`
          vec3 eyeRay=inverseTransformDirection(reflect(-normalize(vViewPosition),normal),viewMatrix);
          float skylight=smoothstep(.05,.65,eyeRay.y)*(1.-smoothstep(.83,.98,eyeRay.y));
          float fresnel=.023+.977*pow(1.-clamp(dot(normalize(vViewPosition),normal),0.,1.),5.);
          outgoingLight+=vec3(.65,.81,1.)*min(fresnel,.09)*skylight*.52;
          #include <opaque_fragment>`)
       }
       m.customProgramCacheKey=()=>'CornealSky'
     }
     if(m.name.endsWith('roots')){
       m.alphaTest=.42
       m.transparent=false
       m.depthWrite=true
       m.needsUpdate=true
     }
     if(m.name.endsWith('strand'))m.roughness=.49
     if(m.name.endsWith('dermis'))m.color.multiplyScalar(.93)
   })
   if(key==='Xiao'){
     turn=new T.Group()
     const [x,y,z]=track.pivot
     turn.position.set(x,z,-y)
     g.scene.add(turn)
     for(const name of ['Head','Face','Cornea']){
       const mesh=g.scene.getObjectByName(name)
       turn.add(mesh);mesh.position.sub(turn.position)
     }
   }
   cache[key]=g.scene
   if(role===key){
     mount()
     if(movie)movie.dispatchEvent(new Event('modelready'))
   }
 },()=>showStill('studio/@Portrait.png'))
}
function referencePose(){
 leaveTake();stop()
 Object.assign(vals,role==='Lin'
  ?{Smile:.26,Blink:.069,Gaze:-1,LookDown:0,PartLips:0,PressLips:1}
  :{Smile:0,Blink:0,Gaze:.72,LookDown:0,PartLips:0,PressLips:0})
 displayValues();frame('reference')
}
$('#referencePose').onclick=referencePose
function change(name){
 leaveTake();stop();role=name;if(mode==='reference'&&!shot)referencePose();$('#performance').hidden=role!=='Xiao';$('#press').style.display=role==='Lin'?'grid':'none';$('#part').style.display=role==='Xiao'?'grid':'none';mount()
 if(!renderer||cache[name]||document.getElementById(name))return
 const script=document.createElement('script');script.id=name;script.src=name+'.js'
 script.onerror=()=>showStill('studio/@Portrait.png');document.head.append(script)
}
for(const b of document.querySelectorAll('[data-role]'))b.onclick=()=>change(b.dataset.role)
for(const b of document.querySelectorAll('[data-cam]'))b.onclick=()=>frame(b.dataset.cam)
for(const [key,label] of [['Smile','微笑'],['Blink','闭眼'],['Gaze','左右'],['LookDown','下视'],['PartLips','张嘴'],['PressLips','抿嘴']]){
 const el=document.createElement('label');el.innerHTML=label+'<input type="range" min="'+(key==='Gaze'?-100:0)+'" max="100" value="'+100*vals[key]+'"><output>'+100*vals[key]+'</output>'
 const input=el.querySelector('input')
 input.oninput=()=>{const v=input.value;leaveTake();stop();input.value=v;if(shot)frame(mode);vals[key]=input.value/100;el.querySelector('output').value=input.value;pose()}
 if(key==='PressLips')el.id='press'
 if(key==='PartLips')el.id='part'
 $('#sliders').append(el)
}
$('#reset').onclick=()=>{leaveTake();stop();for(const i of document.querySelectorAll('#sliders input')){i.value=0;i.oninput()}}
$('#wire').onclick=()=>{wire=!wire;if(shot)frame(mode);select();pose()}
for(const [label,path] of Object.entries({'双人合影':'studio/Pair','原照角度':'studio/@Match','肖像':'studio/@Portrait','全身照':'studio/@Full','转面':'studio/@ThreeQuarter','侧面照':'studio/@Profile','灰模正面':'studio/@ClayPortrait','灰模斜侧':'studio/@ClayThreeQuarter','灰模侧面':'studio/@ClayProfile','车内':'final/@0','转头':'final/@45','眨眼':'final/@Blink','笑容':'final/@Smile','侧笑':'final/@SmileTurn','下视':'final/@Focus','左看':'final/@Gaze','右看':'final/@GazeRight','乘车':'final/@Passenger','同框':'final/Cabin','暖光':'final/@Gold','远景':'final/@Distance31','迈步一':'final/@Stride0','迈步二':'final/@Stride1'})){
 const b=document.createElement('button');b.textContent=label;b.dataset.shot=path+'.png';b.onclick=()=>showStill(b.dataset.shot);$('#shots').append(b)
}
const movie=$('#reference video')
if(movie)mode='front'
change(movie||location.hash==='#Xiao'?'Xiao':'Lin')
if(movie)syncPlayer()
function syncPlayer(){
 const slider=$('#timeBar'),play=$('#syncPlay'),cue=$('#cue'),end=track.keys.length-1
 let current=-1,local='',tick=0
 const stamp=i=>track.start+i/track.fps+.009
 function update(i){
   i=Math.min(end,Math.max(0,Math.round(i)))
   if(current===i)return
   current=i
   slider.value=i+1
   $('#timeCode').value='05:'+(track.start+i/track.fps-300).toFixed(2)+'　'+(i+1)+' / '+(end+1)
   sampleTake(i)
 }
 function halt(){
   movie.pause();cancelAnimationFrame(tick);play.textContent='同步播放'
 }
 function seek(i){
   halt();update(i)
   if(movie.readyState>=1)movie.currentTime=stamp(current)
 }
 function drawFrame(){
   const i=(movie.currentTime-stamp(0))*track.fps
   if(i>=end){seek(end);return}
   update(i)
   if(!movie.paused)tick=requestAnimationFrame(drawFrame)
 }
 function ready(){
   if(movie.error){cue.textContent='视频无法读取，可重新选择本机原片。';play.disabled=true;return}
   if(!turn||movie.readyState<1)return
   play.disabled=false
   cue.textContent='可逐帧对照，或拖动右侧模型从其他角度观察。'
   current=-1;seek(+slider.value-1)
 }
 movie.onloadedmetadata=movie.onerror=ready
 movie.addEventListener('modelready',ready)
 play.onclick=async()=>{
   if(!movie.paused){halt();return}
   if(current>=end)seek(0)
   try{
     await movie.play()
     play.textContent='暂停';tick=requestAnimationFrame(drawFrame)
   }catch{halt();cue.textContent='无法播放，请重新选择本机原片。'}
 }
 $('#choose').onchange=e=>{
   const f=e.target.files[0];if(!f)return
   halt();play.disabled=true
   if(local)URL.revokeObjectURL(local)
   movie.src=local=URL.createObjectURL(f)
 }
 $('#slow input').onchange=e=>{movie.playbackRate=e.target.checked?.5:1}
 slider.oninput=()=>seek(+slider.value-1)
 $('#before').onclick=()=>seek(current-1)
 $('#after').onclick=()=>seek(current+1)
 update(0);ready()
}
