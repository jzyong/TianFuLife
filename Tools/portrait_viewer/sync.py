"""Write the local clip player without embedding any source video."""
from pathlib import Path
import sys,html
root=Path(__file__).resolve().parents[2]
src=Path(sys.argv[1]).resolve()
assert src.is_file()
page=(root/'Tools/portrait_viewer/index.html').read_text()
page=page.replace('<title>TianfuLife · 角色工作室','<base href="../Reports/Portrait26/"><title>TianfuLife · 原片与三维表情')
page=page.replace('</style>','''
main{max-width:1120px}aside,header #roles,#tag{display:none}.layout{grid-template-columns:1fr 1.14fr;gap:12px}
#reference,#view{position:relative;top:0;min-height:0;height:clamp(310px,62vh,645px);overflow:hidden;border-radius:14px;background-color:#212933}
video{height:100%;width:100%;object-fit:cover;object-position:50% 22%}#reference b{position:absolute;top:14px;left:14px;font-size:13px;background:#12161bd6;padding:6px 10px;border-radius:7px}
#timeline{gap:12px;margin:13px 0}#timeline input{flex:1;min-width:105px}#timeline output{min-width:135px}
#pick{display:block;cursor:pointer;color:#bde1ce}#slow{display:flex;align-items:center;gap:4px}#slow input{min-width:12px;width:auto}
#cue{font-size:14px;color:#c2cfd8}#hint{font-size:12px;bottom:10px;left:12px}
@media(max-width:670px){#reference,#view{height:42vh;min-height:235px}.layout{gap:5px}video{object-fit:contain}#hint{font-size:10px;left:6px}#timeline{gap:6px}}
</style>''')
page=page.replace('角色工作室</b>','原片与三维表情</b><a href="index.html#Xiao">返回工作室 ↗</a>')
page=page.replace('<div class="layout">','''<div class="layout"><div id="reference"><video preload="auto" muted playsinline src="'''+html.escape(src.as_uri(),quote=True)+'''"></video><b>原片　05:29.4 – 05:31.6</b></div>''')
page=page.replace('<a href="../../Private/Motion28.html">同步对照 ↗</a>','')
page=page.replace('<footer>', '''<div class="controls" id="timeline"><button id="syncPlay" disabled>同步播放</button><button id="before">上一帧</button><input id="timeBar" aria-label="动作帧" type="range" min="1" max="67" value="1"><button id="after">下一帧</button><output id="timeCode"></output><label id="slow"><input type="checkbox">半速</label></div>
<div class="controls"><button data-cam="front">正面</button><button data-cam="turn">45°</button><button data-cam="side">侧面</button><label id="pick">选择本机原片<input id="choose" type="file" accept="video/mp4" hidden></label></div>
<p id="cue">正在载入视频和三维模型…</p><small>根据视频估计头部朝向、眼睛与嘴部动作。身体和相机保持固定，手臂未跟踪。原片分辨率为 272 × 480，视线和表情存在估计误差。</small><footer>''')
dst=root/'Private/Motion28.html'
dst.write_text(page);dst.chmod(0o600)
