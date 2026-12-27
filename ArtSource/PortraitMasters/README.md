# TianfuLife 双人角色源文件

先打开 [离线工作室](../../Reports/Portrait26/index.html) 查看两人。点击“原照姿态”可设置近似原照的机位和表情。切换角色后可以拖动旋转、用滚轮缩放、调节微笑、闭眼、左右视线和下视，或用“表情演示”连续播放。WebGL 版使用游戏步行网格，金属、皮肤与毛发的显示效果会随渲染器变化。页面中的实机截图来自 Mac 玩家程序。

可在[原照对照](../../Private/Portrait26.html)里同步放大整脸、眉眼、鼻唇或发际线，拖动滑块叠加原照与渲染图，在[转头和表情对照](../../Private/Angles27.html)里切换 Lin 的补充角度与男孩视频中的九个时刻。视频只在本机读取。03:17.23 侧脸只显示轮廓对照，按耳廓、近侧眼角和鼻尖估算相机。其余八个时刻分别列出鼻部、嘴唇和下巴的点位偏差，用原视频像素表示。转头时远侧眼角会被遮挡，镜头匹配和点位误差都会影响读数。五个侧转时刻使用成品脸部网格和同帧表情重新估算相机朝向，保留焦距。与初始相机相比，偏差减小也可能来自相机对齐。微信临时文件失效时，可用页面上的选择器重新定位原 MP4。

## 从视频检查男孩的表情

打开[同步对照页](../../Private/Motion28.html)可在原视频和三维模型之间对照同一时刻，支持半速播放和逐帧查看。在[男孩预览](../../Reports/Portrait26/index.html#Xiao)选择正面，点击“播放动作”，暂停后拖动帧滑块，也可以直接选择转面。对应原视频 05:29.4 至 05:31.6，每秒 30 帧，含首尾共 67 帧。第 19 帧是放松过渡，第 49 帧是转头笑。点击“退出动作”恢复手动表情。

[XiaoPerformance.blend](XiaoPerformance.blend) 是带关键帧的独立场景。头骨采用四元数旋转，Face 和 Cornea 带独立的眼睑、视线和口部关键帧。动作通过估计相机、求解旋转和拟合面部控制权重得到，经过平滑和幅度压缩。受原片分辨率限制，眼球方向和微表情为估计值。动作仅覆盖头脸，保留日常服装，身体和手臂没有复刻视频动作。游戏按驾驶或乘车状态触发视线和表情，这段连续动作供工作室和 Blender 核对。

## 文件用途

- [Pair.blend](Pair.blend) 是额外的双人棚拍场景，内含独立的 Lin 和 Xiao 集合及两套可单独摆姿的骨架。为便于在一张图里查看五官，合影中两套骨架的高度与前后位置已单独调整，不代表真实身高差或游戏中的站位。查看[双人渲染](../../Reports/Portrait26/studio/Pair.png)。
- Lin.blend 与 Xiao.blend 是带可编辑细分、骨架、相机和灯光的独立母版。主要贴图已打包。选中 Face 和 Cornea，在物体数据中调节同名形态键。母版带少量微笑，归零后可查看中性表情。Lin 的 PressLips 在面部和唇缝上同步生效，三维预览与 TianfuLife 会随微笑强度自动减弱抿嘴动作。查看 30 号照片表情时，将 Smile 设为 0.26、PressLips 设为 0.91、Blink 设为 0.087。两套母版含可单独编辑的毛发曲线，Lin 有 80,860 根，Xiao 有 89,586 根。面部按额头、鼻翼、嘴唇和眼周分区调节反光。
- 上一级目录下的 Lin、Xiao 是座舱版本，LinWalk、XiaoWalk 是步行版本。对应 FBX 与贴图在 Project/Assets/Resources/Models。Unity 使用同名资源及 Zero、Aim、UpRef 校准方向。脸和眼睛的材质分别使用 2048 × 2048 与 1024 × 1024 贴图。
- 从空场景开始建模，保留 TianfuLife 骨骼名称、动作接口和座位坐标。每人从五张原始照片拟合 468 个面部点。Lin 用 30、11、03、05、06，Xiao 用 26、21、28、29、14。男孩加入视频第 111、140、321 秒的面部点位，降低受遮挡嘴部的权重。用第 15.05、214.55、390.25 秒三个侧面镜头补充检查口鼻和下巴的深度，再用第 321、331 和 336 秒对照嘴角、上下唇间距和眼睑变化，控制男孩微笑时下颌打开、两颊抬起和眼睑收窄的幅度。服装参考 12 和 19 至 22，恐龙图案从 21 号照片的图案区域烘焙。Lin 以 30 号为主、03 和 11 号为辅，Xiao 以 26 号为主、14 和 28 号为辅。从可见皮肤区域估计亮度变化和色偏，按表面朝向、遮挡和颜色残差调整各视角对脸颊、太阳穴与前额的贡献。眼睑、鼻翼和嘴唇以主照为准。烘焙后移除源图和临时投影坐标。
- 两人的毛发按各自的头皮和前额曲面定位。Lin 根据偏分处的走向分束，Xiao 用视频中的转头画面校正后脑和鬓角。母版使用曲线和发束，游戏中保留发束与 2048 × 1024 的 PortraitRoots 发根贴图。Lin 使用下半区，Xiao 使用上半区。耳侧短发和中央发际线分别按头皮经线上的位置调节密度。轻度美颜调整皮肤反光和色调。面部并未扫描，极近距离可看到发束边缘，在 01:51 和 02:20 的低头镜头中，通过独立的下视和张嘴控制保持放松的嘴角。
- 两人的虹膜、瞳孔和眼白分别制作，合用 PortraitIris 的上下两个区域。Lin 在下半区，Xiao 在上半区。左右转动时按各行角膜的弧长移动网格，眼角保持固定。瞳孔和毛细血管的细节依据可见轮廓推断。少量窗光高光随贴图移动，极端照明下会有局限。耳廓正反两面连续，耳轮、耳甲腔和耳垂使用同一张 PortraitEar 贴图。额头沿发际线向头皮过渡。游戏为两人各生成一张 1024 × 1024 的切线空间法线贴图，按眼周、两颊、鼻翼和嘴唇调整细节。毛孔与耳内褶皱是根据解剖结构补建的，无法从原片逐一辨认。
- 耳后、后脑、身高、手足尺寸和不可见衣褶根据照片及游戏比例估计。没有全身扫描或精确身体测量。马尾随头骨移动，衣物随骨骼变形。侧脸下颌、发际线、肩肘衣褶及抓握手型仍有数字建模痕迹。形态键覆盖眨眼、微笑、水平视线和下视，Lin 还包含抿嘴，男孩还包含自然张嘴，未制作口型库。坐姿双前臂各有一个 RestHand 形态键，握方向盘时为零，乘车时放松手指。
- 影像和点位文件留在 Private。模型、贴图、查看页及截图仍包含可辨认的个人形象，请保留于私人环境。

## 从影像重新生成

在工程根目录执行。运行 portrait_fit.py 时也会更新 Private 下两份以 -pigment.json 结尾的多角度投影数据。已有面部点位时，可用 `.cache/env/bin/python Tools/portrait_reflectance.py` 单独更新投影。需要 Tools/requirements.txt 中的 Python 依赖和 Blender 5.3。已有包含八个对照时刻的 Private/Xiao-poses.json 时可直接使用下方命令。若需重取视频点位，将原视频路径作为 Tools/portrait_fit.py 的第一个参数传入。

```sh
B=/Applications/Blender.app/Contents/MacOS/Blender
.cache/env/bin/python Tools/portrait_fit.py
STAGE="$(mktemp -d)"
PORTRAIT_STAGE="$STAGE" "$B" -b --factory-startup --python-exit-code 1 -P Tools/capture_cast.py
bash Tools/portrait_qa.sh "$STAGE" "$STAGE/qa"
```

生成结果位于暂存目录的 ArtSource 与 Project/Assets/Resources/Models。脚本不读取项目里的角色网格。手工修改过母版时请保留原件，更新 Unity 资源时保留现有 .meta。下列命令读取工程内已安装的版本，重建查看页与截图。

```sh
"$B" -b --factory-startup --python-exit-code 1 -P Tools/portrait_render.py -- ArtSource/PortraitMasters Reports/Portrait26/studio 80 16 Portrait ThreeQuarter Profile Full ClayPortrait ClayThreeQuarter ClayProfile
"$B" -b --factory-startup --python-exit-code 1 -P Tools/portrait_viewer/export.py
"$B" -b --factory-startup --python-exit-code 1 -P Tools/portrait_viewer/pair.py
.cache/env/bin/python Tools/portrait_viewer/pose_match.py
bash Tools/portrait_viewer/build.sh
bash Tools/portrait_qa.sh
"$B" -b --factory-startup --python-exit-code 1 -P Tools/portrait_viewer/validate.py
```

查看页打包复用本机 .cache/xt4-inspect 中的 three 0.178.0 与 esbuild 0.25.6。浏览已经生成的页面无需开发环境。以下命令以独立目录重建 Mac 版并运行性能测试。先把环境变量 ORIGINAL_MP4 设为本机原视频的绝对路径，用于生成转头对照页。

```sh
export DRIVE_BUILD_ROOT="$PWD/Builds/Portrait34B" DRIVE_REPORT_ROOT="$PWD/Reports/Portrait26/final"
bash Tools/unity.sh Mac
"$DRIVE_BUILD_ROOT/TianfuLife.app/Contents/MacOS/TianfuLife" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile "$DRIVE_REPORT_ROOT/play.log" -audit "$DRIVE_REPORT_ROOT" -portraitBench
.cache/env/bin/python Tools/portrait_views.py --capture "$DRIVE_REPORT_ROOT"
.cache/env/bin/python Tools/portrait_viewer/pose_match.py
"$B" -b --factory-startup --python-exit-code 1 -P Tools/portrait_viewer/portrait.py
"$B" -b --factory-startup --python-exit-code 1 -P Tools/portrait_viewer/take.py -- --measure
.cache/env/bin/python Tools/portrait_viewer/motion.py --mesh .cache/portraits28/take-mesh.json
"$B" -b --factory-startup --python-exit-code 1 -P Tools/portrait_viewer/angles.py
.cache/env/bin/python Tools/portrait_viewer/angles_page.py "$ORIGINAL_MP4"
.cache/env/bin/python Tools/portrait_viewer/compare.py
python3 Tools/portrait_viewer/report.py
```

用本机原片重建这段动作时，先提取已安装的男孩母版点位，再解算动作及重建预览。仅动作参数写入 take.json，运行前应保存手工调整过的同名动画场景。

```sh
"$B" -b --factory-startup --python-exit-code 1 -P Tools/portrait_viewer/take.py -- --measure
.cache/env/bin/python Tools/portrait_viewer/track.py "$ORIGINAL_MP4"
.cache/env/bin/python Tools/portrait_viewer/sync.py "$ORIGINAL_MP4"
"$B" -b --factory-startup --python-exit-code 1 -P Tools/portrait_viewer/take.py
bash Tools/portrait_viewer/build.sh
```

## 窗边近景

[Lin 窗光人像](../../Reports/Portrait26/lighting/LinWindow.png) 与 [Xiao 窗光人像](../../Reports/Portrait26/lighting/XiaoWindow.png) 使用同一套高精母版，在 Blender 中搭建独立的窗框、光源、反光面和窗外枝叶。渲染时按人物单独设置视线和表情，未重存母版。可在工程根目录运行以下命令重新生成。

```sh
"$B" -b --factory-startup --python-exit-code 1 -P Tools/portrait_viewer/daylight.py
```

## 侧脸与口型

`Tools/portrait_profile.py` 以毫米为单位调整鼻底、上下唇、下巴和颌下曲线。03:17.23 的侧脸补充了 Xiao 上唇相对鼻尖的位置、耳廓宽度和发顶高度。相机为近似值，原视频中头部高度只有约 120 像素。口腔、眉眼、远近网格和表情目标都会经过相同的变形。发根贴图的渐变沿头皮延伸。Unity 的 PortraitRootsImporter 只对 PortraitRoots.png 生效，在导入时按头皮位置和发束密度补偿实时发束的遮光。新发根贴图的透明度通道描述分散的细发。Unity 的 PortraitHair 材质和 WebGL 的裁切阈值均为 0.42。Blender 使用连续的透明度混合。Unity 在耳廓上方对透明度做局部平滑，缩短阴影边缘的细长缺口。导入阶段的颜色与透明度调整只用于游戏，不改写源文件。发根贴图的上下半区留有间隙，验证脚本分别检查高精母版、座舱版和步行版的取样范围。Blender 母版中的细发尖端逐渐变透，细发投影覆盖前额，减少发根底层的重复投影。额头和鬓角处用径向射线重新定位发根衬底。发根贴图的单人区间中，脚本检查从 10% 到 35% 的过渡带，将顶点及面中心到头皮的间隙写到 masters.json 的 rootGap。头皮与脸部相接处使用 SplitSkin 属性在接缝附近逐渐降低次表面散射，以减弱独立网格带来的暗线。

`Tools/portrait_viewer/validate.py` 逐一检查 Xiao 坐姿和步行时的近景、远景网格。每档抽取七组闭嘴、张嘴、微笑和混合表情，以三角面相交检查牙齿与唇周表面。记录中的 nearestToothVertexMM 只统计牙齿顶点到唇周的最小距离。检测范围是 Blender 源网格的这些采样姿势，动画中间帧和极端姿势仍需目视检查。

## 检查范围

[制作与实测](../../Reports/Portrait26/review.html)包含 72 毫米正面、45° 和侧面材质图、同机位灰模与 TianfuLife 截图。灰模保留眼球材质与视线，隐藏 Cycles 细发。高精版使用曲线发丝与细分，实时版使用发束、两档脸部网格及上衣。两者共用基础形状。

[独立照片检查](../../Reports/Portrait26/final/measurements.json)使用另选的 6 张 Lin 照片与 8 张 Xiao 照片的脸部区域。各角度的误差使用同一归一化尺度，反映特征点投影差异，不能作为真人相似度百分比。检查不会把照片写入报告。

[本机对照页](../../Private/Portrait26.html)在打开时引用 30 和 26 号主照、母版渲染图及实机截图。通过“参考照片”还能切换 Lin 的六个保留画面和 Xiao 的八个保留画面，其中 19 号合照对两人分别取景。页面按外眼角对照片和画面做等比缩放、旋转与对齐。拖动滑块可查看叠加效果。在“原照角度”切换“柔和窗光”，可保持镜头、表情、几何和叠加位置不变，查看降低地面补光、改变主光和曝光后的效果。检查使用近似角度，尤其要考虑透视差异。此页与照片一同保留在 Private。
