"""Refresh the local review from a full player run and reopened assets."""
from pathlib import Path
import re,json
root=Path(__file__).resolve().parents[2]
out=root/'Reports/Portrait26'
run=out/'final'
log=(run/'play.log').read_text()
baseline=(out/'before/play.log').read_text()
models=json.loads((out/'qa/masters.json').read_text())
measure=json.loads((run/'measurements.json').read_text())
assert 'AUDIT COMPLETE' in log and 'Exception:' not in log and 'Portrait LOD incomplete' not in log
assert 'DRIVE BUILD StandaloneOSX Succeeded' in (run/'Mac.log').read_text()
for label in ('walkGarage','walkTurn','walkEyes','walkCity','shoeLin','shoeXiao','Lin0Atlas','Xiao0Atlas','LinGoldFrame','XiaoGoldFrame'):
    assert 'AUDIT '+label+' True' in log,label
def read(pattern,source=log):
    m=re.search(pattern,source)
    if m is None:raise ValueError(pattern)
    return m.groups()
def row(*items):
    return '<tr>'+''.join('<td>'+str(item)+'</td>' for item in items)+'</tr>'
def table(headers,rows):
    return '<div class="scroll"><table><thead><tr>'+''.join('<th>'+h+'</th>' for h in headers.split())+'</tr></thead><tbody>'+''.join(rows)+'</tbody></table></div>'
def card(path,text):
    return f'<figure><a href="{path}.png"><img loading="lazy" src="{path}.png" alt="{text}"></a><figcaption>{text}</figcaption></figure>'
def strip(pairs):
    return '<div class="row">'+''.join(card(*pair) for pair in pairs)+'</div>'
def links(directory,name,pairs):
    return '　'.join(f'<a href="{directory}/{name}{suffix}.png">{title}</a>' for suffix,title in pairs)
drive=r'AUDIT moving 1920x1080 frames (\d+) meanFPS ([.\d]+) p95ms ([.\d]+)'
perf=[row('驾驶基线',*read(drive,baseline)),row('本次驾驶',*read(drive))]
for tag,label in [('Cabin','双人座舱'),('LinClose','Lin 特写'),('XiaoClose','Xiao 特写'),('LinWalk','Lin 跨步'),('XiaoWalk','Xiao 跨步')]:
    perf.append(row(label,*read(r'PORTRAIT '+tag+r' frames (\d+) fps ([.\d]+) p95 ([.\d]+) quality 2')))
geo=[];errors=[]
previous=json.loads((out/'qa/previous-measurements.json').read_text())
page="""<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>TianfuLife · 双人角色实测</title><style>
*{box-sizing:border-box}body{max-width:1080px;margin:0 auto;background:#13191f;color:#e5eaee;padding:4vw;font:16px/1.8 -apple-system,BlinkMacSystemFont,"PingFang SC",sans-serif}
h1,h2{line-height:1.35;font-weight:550}h2{margin:2em 0 .65em}a{color:#adddc8;text-decoration:none}a:hover{color:white}header,.row{display:flex;justify-content:space-between;flex-wrap:wrap;gap:12px}figure{flex:1 1 225px;margin:0}img{width:100%;border-radius:8px;display:block;margin:8px 0}p,figcaption{color:#bdc9d2}small,header,figcaption{font-size:14px}.scroll{overflow:auto}table{border-collapse:collapse;width:100%;font-variant-numeric:tabular-nums}th,td{padding:9px 6px;text-align:right;border-bottom:1px solid #36414c;white-space:nowrap}th:first-child,td:first-child{text-align:left}footer{border-top:1px solid #36414c;padding-top:1em;margin:3em 0 .5em}small{color:#99acbe}
</style><header><a href="index.html">← 互动模型</a><a href="../../ArtSource/PortraitMasters/README.md">制作与复现 ↗</a></header>
<h1>Lin 与 Xiao　角色检查</h1>
<p>从照片和视频重建两人的外形。TianfuLife 沿用座位坐标、骨骼名称与动作接口。原照机位按各自照片估计，标准肖像和灰模用同一组 72 毫米镜头拍摄，点击图片可查看原图。</p>"""
page+='<p><a href="../../Private/Portrait26.html">对照原照</a>　<a href="../../Private/Angles27.html">对照转头和笑容</a></p>'
page+=strip([('studio/'+n+'Match',n+' · 近似原照机位') for n in ('Lin','Xiao')])
photo_check=json.loads((out/'qa/registration.json').read_text())
registration=photo_check['median']
page+=f'<p>将原照和上图的两侧外眼角对齐，统一眼角间距为 100。468 个面部点的平面距离中位数为 Lin {registration["Lin"]:.2f}，Xiao {registration["Xiao"]:.2f}。这两张照片参与了建模，<a href="qa/registration.json">该数值</a>仅用于检查原照机位下的对齐情况，无法评价肤质、头发或其他角度的还原度。</p>'
if 'softLight' in photo_check:
    soft=photo_check['softLight']
    page+=f'<p>同一机位、同一表情换成柔和窗光后，重新检测得到 Lin {soft["Lin"]:.2f}，Xiao {soft["Xiao"]:.2f}。模型没有移动，差异来自光照和曝光对点位检测的影响。对照页切换光照时维持最初的画面对齐。</p>'
page+='<p>Lin 的下巴、鼻底和抿嘴唇线按 30 号照片调整。Xiao 的颊部轮廓、耳廓和放松时的嘴角参考 26 号照片与视频中的转头画面。前额增加长短不同的细发，分别沿偏分和短发的方向生长。</p>'
page+='<p>每人使用三张照片估计肤色，轻度调匀光照和色偏。额头、脸颊和太阳穴融合不同视角，眼睑和嘴唇保留主照细节。两人的虹膜单独制作，左右看时沿角膜曲面移动，内外眼角保持固定。毛孔和虹膜纤维按结构补建，窗光高光部分来自贴图，无法完全随场景光源变化。</p>'
if all((out/'lighting'/(n+'Window.png')).is_file() for n in ('Lin','Xiao')):
    page+='<h2>窗边近景</h2><p>两张图由独立母版直接渲染。用侧窗、木色反光和浅景深检查发际线、眉眼与皮肤的受光效果。为观察自然视线，这组镜头单独设置了机位和表情，不参与原照点位统计。</p>'
    page+=strip([('lighting/'+n+'Window',n+' · 窗光人像') for n in ('Lin','Xiao')])
    page+='<h2>标准机位</h2>'
page+=strip([('studio/'+n+'Portrait',n+' · 72 毫米肖像') for n in ('Lin','Xiao')])
for n,desc in [('Lin','参考 12 号全身照制作浅色外套、白裤和白鞋，面部颜色主要来自 30 号。'),('Xiao','根据 19 至 22 号的黄色恐龙短袖、浅色长裤和鞋制作，面部颜色主要来自 26 号。')]:
    page+=f'<h2>{n}　<a href="index.html#{n}">三维预览</a>　<a href="../../ArtSource/PortraitMasters/{n}.blend">Blender 母版</a></h2><p>{desc} 母版细分后的角色网格共 {models[n]["evaluatedTriangles"]:,} 个三角面，另有 {models[n]["curves"]:,} 根可编辑发丝。游戏使用发束网格。</p>'
    page+=strip([('studio/'+n+k,l) for k,l in [('ThreeQuarter','45°'),('Profile','侧面'),('Full','全身')]])
    page+=strip([('studio/'+n+'Clay'+k,l) for k,l in [('Portrait','灰模正面'),('ThreeQuarter','灰模 45°'),('Profile','灰模侧面')]])
    page+=strip([('final/'+n+k,l) for k,l in [('0','车内正面'),('45','车内 45°'),('90','车内侧面')]])
    page+='<p>'+links('final',n,[('Lids','眼部'),('Half','半闭'),('BlinkTurn','侧面闭眼'),('Focus','下视'),('Gaze','左看'),('GazeRight','右看'),('Smile','微笑'),('SmileTurn','侧笑'),('Gold','暖光'),('Passenger','乘车')])+'</p>'
    page+=strip([('final/'+n+k,l) for k,l in [('Stride0','跨步一'),('Stride1','跨步二')]])
    page+='<p>'+links('final',n,[('Distance11','1.1 米'),('Distance31','3.1 米'),('Distance52','5.2 米')])+'</p>'
    for d in ('1.1','3.1','5.2'):
        assert 'PORTRAIT distance '+n+' '+d+(' near True far False' if d=='1.1' else ' near False far True') in log
    for key,title in [('geometry','头发与面部'),('garment','上衣主体')]:
        a,c=map(int,read('PORTRAIT '+key+' '+n+r' near (\d+) far (\d+)'))
        geo.append(row(n+' · '+title,f'{a:,}',f'{c:,}',f'{100*(1-c/a):.1f}%'))
    for version in [n,n+'Walk']:
        assert 'PORTRAIT press '+version+' '+('3' if n=='Lin' else '0') in log
        assert 'PORTRAIT controls '+version+' down 1 part '+('2' if n=='Xiao' else '0') in log
    sub=measure['subjects'][n]
    for angle,values in sub['angles'].items():
        before=previous['subjects'][n]['angles'][angle]['mean']
        errors.append(row(n+' · '+angle+'°',sub['observations'],f'{before:.2f}',*[f'{v:.2f}' for v in values.values()]))
if (out/'qa/roots/Xiao45.png').is_file():
    page+='<h2>车内发际线</h2><p>用同一座舱机位对比前后两轮的画面，两轮的下颌和眼睑造型也有调整。发根沿实测头皮曲面排列，透过细发之间的间隙可以看到头皮。两个角色分区取样，近景和远景共用一张贴图。</p>'
    if all('rootGap' in models[n] for n in ('Lin','Xiao')):
        stats=[]
        for n in ('Lin','Xiao'):
            gaps=models[n]['rootGap']
            for region,title in [('forehead','前额'),('temples','两侧鬓角')]:
                checks=[layer[region] for layer in gaps.values()]
                stats.append(row(n+' · '+title,sum(q['samples'] for q in checks),
                    sum(q['inside'] for q in checks),f"{min(q['minimumMM'] for q in checks):.3f}"))
        page+='<p>按坐姿、步行和两档细节，在发根过渡带的顶点及四边形中心取样，沿头皮径向测量间隙。只检查静态源网格中发根带位置为 10% 到 35% 的部分。共用网格会重复计数。光照和纹理边界仍需查看实机截图。</p>'
        page+=table('区域 采样次数 进入头皮 最小间隙（毫米）',stats)
    for n in ('Lin','Xiao'):
        page+=f'<details><summary>{n} · 查看额角与耳侧</summary>'
        for angle,label in [('0','正面'),('45','45°'),('90','侧面')]:
            key=n+angle
            page+=strip([('qa/roots/'+key,label+' · 调整前'),('final/'+key,label+' · 调整后')])
        page+='</details>'
page+='<h2>抿嘴与微笑</h2><p>Lin 在 30 号照片里轻轻抿嘴。对比实机轻微微笑、抿嘴与微笑时的唇峰、嘴角和下巴。在<a href="index.html#Lin">三维预览</a>中点击“原照姿态”可复现近似的视线和口型，也可以单独调节抿嘴幅度。额头和颅顶重新拟合，眉毛逐根沿表面定位，眼睛增加瞳孔边缘和虹膜的放射状纹理。</p>'
page+=strip([('final/Lin0','轻微微笑'),('final/LinPress','抿嘴'),('final/LinSmile','微笑')])
tests=[values for label,values in models['Xiao'].items() if label.endswith('Dental')]
assert len(tests)==4 and all(len(batch)==7 for batch in tests)
assert all(row['intersections']==0 for batch in tests for row in batch)
gap=max(t['lipOpeningMM'] for batch in tests for t in batch)
press=models['Lin']['LinFacePressMM']
page+=f'<h2>口型与侧脸轮廓</h2><p>鼻底、上唇、下巴和下颌下缘用同一组曲面调整，口腔和牙齿随之移动。Lin 抿嘴时上唇中央下移 {press:.2f} 毫米。Xiao 的坐姿与步行模型各测试两档细节，每档检查七组张嘴和微笑组合。共 {sum(map(len,tests))} 次网格检查，牙齿与唇周表面没有相交。上下唇中心最大间距约 {gap:.2f} 毫米。数值来自模型，检查覆盖所列姿势。<a href="qa/masters.json">查看逐组记录</a></p>'
page+=strip([('final/LinSmileTurn','Lin · 侧转微笑'),('final/XiaoSmileTurn','Xiao · 侧转微笑')])
page+='<h2>独立照片检查</h2><p><a href="../../Private/Portrait26.html">打开本机原照对照页 ↗</a> 可同步放大眉眼、鼻唇和发际线，拖动滑块查看主参考照和 Blender 近似原照角度、实机正面或 45° 画面的叠加效果。在原照角度切换“柔和窗光”，可固定机位、表情和叠加位置，只改变照明和曝光。“参考照片”可切换下表使用的保留照。19 号合照中两人各有一个参考区域。</p><p>用未参与脸部拟合的照片核对两人的实机画面。每张脸采用 30 个特征点，校正转角后把外眼角间距归一为 100，与各点在照片中的中位位置比较。偏差越小表示点位越接近，数值受姿态、透视和表情影响，不能换算成相似度百分比。</p>'
page+=table('视角 照片数 上版平均 本版平均 眼睑 眉 鼻 嘴唇 轮廓',errors)
page+='<p>使用上版交付后的<a href="qa/previous-measurements.json">点位统计</a>核对变化。两列使用相同相机和计算方式。保留照未直接用于贴图和几何拟合，迭代过程中参考了检查结果。原片与 3D 模型的视角、焦距和表情仍会影响测量。</p>'
if (run/'directions.json').is_file():
    shifts=json.loads((run/'directions.json').read_text())['subjects']
    if all('SmileTurn' in v for v in shifts.values()):
        offsets=[]
        for n,v in shifts.items():
            for k,title in [('45','侧转'),('SmileTurn','侧转微笑')]:
                dx,dy=v[k]['medianOffset']['lips']
                offsets.append(row(n+' · '+title,f'{dx:+.2f}',f'{dy:+.2f}',f'{v[k]["mean"]:.2f}'))
        page+='<h3>侧转时的唇线</h3><p>把嘴唇六个点与保留照片对齐后，分别计算横向和纵向偏差的中位数。向画面右方和上方为正。两人转头方向不同。微笑会改变唇线位置，数值也受拍摄角度和深度估计误差影响，不能直接当成雕刻位移。<a href="final/directions.json">分部位偏差</a></p>'
        page+=table('表情 唇部横向 唇部纵向 全脸平均距离',offsets)
page+='<h2>转头与表情</h2><p>下方均为三维渲染。<a href="../../Private/Angles27.html">打开本机对照页，按时间查看原片</a>。视频分辨率为 272 × 480，用于核对表情和轮廓。头部朝向与眼睛视线为近似值。</p>'
page+=strip([('studio/LinView0','Lin · 05 号照片'),('studio/XiaoView111','Xiao · 01:51'),('studio/XiaoView140','Xiao · 02:20')])
page+=strip([('studio/XiaoView321','放松 · 05:21'),('studio/XiaoView331','大笑 · 05:31'),('studio/XiaoView336','微笑 · 05:36')])
page+=strip([('studio/XiaoView15.05','转头 · 00:15'),('studio/XiaoView214.55','转头 · 03:34'),('studio/XiaoView390.25','转头 · 06:30')])
page+='<p><a href="studio/XiaoView197.23.png">03:17.23 侧脸特写</a>用近侧眼角、耳廓和鼻尖估计机位。远侧眼角被遮挡，因此这帧只检查轮廓。结合第 111、140 秒的画面检查鼻尖与下巴的位置，放松和笑容对照第 321、331、336 秒。斜侧面嘴唇和下颌仍有偏差。后脑、耳后、身高、手足尺寸和衣服背面根据可见部分推断。<a href="final/measurements.json">点位统计</a></p>'
clip=json.loads((out/'qa/clip.json').read_text())
assert len(clip['frames'])==8
def clock_label(timestamp):
    whole=int(timestamp)
    return f'{whole//60:02}:{timestamp-60*(whole//60):05.2f}'
if (out/'qa/clip-before-camera.json').is_file():
    page+='<p>五个侧转镜头采用相同模型和口型，按成品网格与原片点位估算相机朝向。<a href="qa/clip-before-camera.json">调整机位前的读数</a>可与下表核对。机位修正会降低投影偏差，不能据此判断模型几何有所改善。</p>'
page+='<h3>原视频对齐检查</h3><p>按对照页的外眼角中点和间距等比对齐，保留各自的转角。表中距离采用原视频像素，各区域取点位偏差的中位数。原片分辨率、相机位置、表情和遮挡都会影响结果，尤其是侧转时远端眼角的位置。这些画面参与了制作，不能代表其他镜头的精度。<a href="qa/clip.json">原始统计</a></p>'
page+=table('视频时间 外眼角间距 鼻部 嘴唇 下巴',[row(clock_label(f['seconds']),*[f'{f[k]:.2f}' for k in ('span','nose','lips','chin')]) for f in sorted(clip['frames'],key=lambda f:f['seconds'])])
# Compare exactly the same frame set and registration convention.
prior=out/'qa/previous-clip.json'
if prior.exists():
    prev=json.loads(prior.read_text())
    assert all(prev[k]==clip[k] for k in ('unit','alignment','statistic'))
    def groups(sample,turns):
        rows=[f for f in sample['frames'] if (f['seconds'] in {15.05,111,140,214.55,390.25})==turns]
        assert len(rows)==(5 if turns else 3)
        return [sum(f[k] for f in rows)/len(rows) for k in ('nose','lips','chin')]
    assert {f['seconds'] for f in prev['frames']}=={f['seconds'] for f in clip['frames']}
    stats=[]
    for turns,label in [(True,'五帧侧转'),(False,'三帧正面表情')]:
        a,b=groups(prev,turns),groups(clip,turns)
        stats.append(row(label,*[f'{x:.2f} → {y:.2f}' for x,y in zip(a,b)]))
    page+='<h3>同一组视频帧的变化</h3><p>每帧各部位的点位偏差取中位数，再在组内求平均，单位为原片像素。左侧为<a href="qa/previous-clip.json">上一轮测量</a>，右侧为本轮。五个侧转机位都随网格重新估计，正面组取 05:21、05:31、05:36。请结合原片观察。</p>'
    page+=table('画面 鼻部 嘴唇 下巴',stats)
page+='<h2>从放松到微笑</h2><p><a href="../../Private/Motion28.html">同步对照原视频与模型</a>　<a href="index.html#Xiao">播放男孩的三维动作</a>　<a href="../../ArtSource/PortraitMasters/XiaoPerformance.blend">打开动画场景</a>　<a href="qa/take.log">逐帧回读记录</a></p>'
page+='<p>在三维预览中选择“播放动作”，拖动帧滑块可核对 05:29.4 至 05:31.6 的转头和笑容。按原片估计头部旋转、眼睑开度和视线，分别控制张嘴和微笑。动作曲线经过平滑，身体保持原位。下图来自实机的下视测试。</p>'
page+=strip([('final/LinFocus','Lin · 下视'),('final/XiaoFocus','Xiao · 下视与张嘴')])
page+='<h2>SUV 驾驶与步行</h2>'+strip([('final/Cabin','双人座舱'),('final/LinGrip1','方向盘抓握')])
page+='<p>停车后按 E 上下车，T 切换步行角色，Z 进入人像视角，K 切换光照。'+links('final','Lin',[('Grip0','左转打轮'),('Grip2','右转打轮')])+'</p>'
page+=table('场景 帧数 平均FPS P95毫秒',perf)
if (run/'concurrent-run.log').is_file():
    shared=(run/'concurrent-run.log').read_text()
    early=read(r'PORTRAIT LinClose frames (\d+) fps ([.\d]+)',shared)
    page+=f'<p>上表采用复测数据。初测开始时另有一个 TianfuLife 进程在运行，Lin 特写的 {early[0]} 帧平均为 {early[1]} FPS。<a href="final/concurrent-run.log">查看初测日志</a></p>'
if (run/'conditions.txt').is_file():
    from html import escape
    page+='<p>'+escape((run/'conditions.txt').read_text().strip())+'</p>'
page+='<p>Apple M5，Mac 独立程序，1920 × 1080 高画质。驾驶测试开启雨后光照和后视镜。跨步测试让两人分别在原地连续走两个步态周期。P95 表示 95% 的帧在该时间内完成。基线与本轮测试间城市资源也有更新，帧率变化不能单独归因于人物。<a href="final/play.log">实测日志</a> · <a href="before/play.log">基线日志</a></p>'
for label in ['grip','childGrip']:
    assert float(read('AUDIT '+label+r' (\S+)')[0])<.001
page+='<p>两种驾驶模式下，手部定位目标的偏差均小于 1 毫米。此项检查跟踪目标点，手指与方向盘的接触还要结合三张转向截图判断。</p>'
page+='<h2>实时细节层级</h2>'+table('三角面 1.1米 3.1与5.2米 减少',geo)
page+='<p>只统计会切换的网格，眼部、四肢和骨架共用。两人三档距离均只启用一个层级。母版发丝随头骨运动，衣料靠骨骼带动。个别侧面角度可见发束边缘和袖口接缝，未制作独立布料或马尾动力学。</p>'
page+='<p><a href="qa/masters.json">母版核对</a>　FBX 回读　'+'　'.join(f'<a href="qa/{n}-fbx.json">{n}</a>' for n in ['Lin','Xiao','LinWalk','XiaoWalk'])+'</p>'
other=[line[6:] for line in log.splitlines() if line.startswith('AUDIT ') and 'False' in line]
if other:
    import html
    page+='<h2>同次运行中的其他异常</h2><p>以下为游戏回归日志中未通过的检查。此次人物制作没有修改交通和自动导航逻辑。</p><ul>'+''.join('<li>'+html.escape(line)+'</li>' for line in other)+'</ul>'
page+='<footer><a href="studio/Pair.png">双人棚拍</a>　<a href="../../ArtSource/PortraitMasters/Pair.blend">双人 Blender 场景</a>　<a href="index.html">返回工作室</a></footer><small>私人预览。源文件、贴图与截图含个人形象，原始照片及视频未打包进游戏。</small></html>'
for path in re.findall(r'(?:src|href)="([^"]+)"',page):assert (out/path.split('#')[0]).is_file(),path
(out/'review.html').write_text(page)
