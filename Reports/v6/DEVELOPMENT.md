# 工程与复测

当前版本 0.6.0。[试玩操作](README.md) · [素材出处](NOTICE.md) · [测试记录](Reports/验收记录.md) · [截图](Reports/index.html)

## Unity 工程

打开 Project 目录，主场景为 Assets/Scenes/Chengdu.unity。场景根节点在运行时加载模型并生成世界，编辑视图中不预先铺设城市。工程锁定 Unity 6000.6.7f1，使用 HDRP 17.6.0 和传统输入轴。此 Mac 上为该 Unity 编辑器补装了配套的 Windows Standalone Support 模块。

从项目根目录依次运行以下命令。Unity 同一个项目一次只开一个构建进程。重建使用仓库中现成的 FBX、材质和数据文件，无需私照或联网获取地图。

```sh
./Tools/unity.sh Prepare
./Tools/unity.sh Mac
./Tools/unity.sh Windows
./Tools/play.sh
./Tools/package.sh
```

play.sh 默认 1920 × 1080，在 Reports 下重写本地截屏与 play.log。以下命令生成另一份 1440p 日志供 check.py 检查。

```sh
"$PWD/Builds/ChengduDrive.app/Contents/MacOS/Chengdu Drive" -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -logFile "$PWD/Reports/qhd.log" -audit "$PWD/.cache/qhd"
```

若只需复测性能，运行 ./Tools/bench_mac.sh qhd 单独测试 1440p，或省略 qhd 顺序测试 1440p 与 1080p。脚本会检查是否有其他游戏窗口在运行，不关闭已有进程。通过后将结果保存到 Reports/solo-qhd.log 和 Reports/solo-play.log，不覆盖交付记录。

运行 ./Tools/endurance.sh 360 endurance 生成本地持续驾驶样本。如需保留当前交付数据，按下方方法使用独立的 repeat 文件名。已有持续驾驶数据时，执行 ./Tools/verify_release.sh，它会校验压缩包摘要、解压并验签 Mac 程序、用 1440p 重跑功能测试，再生成性能对比页和检查结果。可单独用 python3 Tools/check.py 检查已有日志、资源、图集和压缩包。

Windows 测试机可在解压目录用 PowerShell 执行下列命令。程序运行完会退出，日志中应出现 AUDIT COMPLETE，逐项核对墙体、返程、车辆、停车、地铁和画质。启动与性能结果仍待测试。

```powershell
.\ChengduDrive.exe -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile "$PWD\windows-play.log" -audit "$PWD\Audit"
```

## 数据约定

Unity 单位为米。以本草荟附近 104.0961°E、30.4946298°N 为近似原点，X 向东，Y 向上，Z 向北。地表 Y=0，推测 B1 为 −4 米。经纬度分别按每度 96,000 米与 110,865 米转换。选取的道路起点范围为 X −5600 至 2350 米，Z −11550 至 13000 米，边缘和源数据缺失处不完整。共 31,892 个有方向属性的道路折线段，双幅路及平行线可能重复。343 个停车相关要素包含入口和设施。高铁线可超出地面道路截取范围。

Blender 为 X 向右、Y 向前、Z 向上，导出 Zero、Aim 和 UpRef 三个标记供 Unity 校准。人物原点为坐姿髋部，汽车原点为轴间地面。表情贴图采用本地成人照片 11、3、5 和儿童照片 21、26、28 三视角混合后在 Cycles 中烘焙，面部形状按选定照片中可用的 5 组成人与 7 组儿童关键点对齐取中值。29 张参考照片均校验留存于 Private，未全部参与人脸拟合。

## 0.6.0 开发和复测

- 角色面部用独立的模型坐标调整脸颊曲率，留住原始贴图采样坐标。下颌区域通过顶点组控制细分后的平滑强度，眼睑边缘和泪膜进入同一组表情形态键。烘焙时减弱逆光边缘和原照片瞳孔的影响。皮肤新增 SkinResponse.png 遮罩，使用线性导入，Alpha 控制额头、鼻、眼周、唇的反光。修改生成公式后，需要重建相应的程序纹理。
- SUV 车门和机盖用连续截面拟合。轮辐由五个不同深度的六边形截面生成，车内挡位指示与 Chassis.gear 同步。轮胎侧向力按滚动距离逼近目标并按轴限制。减速带以每轮前、中、后三点加权，新增 AUDIT bank 和 AUDIT release 两项回归。
- 本草荟门廊下的格栅、感应设备和道旁灯具只用于视觉表现。万安候车亭沿万东北一路的路段方向布置。改变其中心或朝向时，同步调整 Wanan.cs 和 Tools/wayfinding.py 的文字并重新导出。
- World.Stream 在中心分块未变且周围分块已就绪时跳过枚举。冷启动或切换世界先构建内圈，之后每帧至多生成一块。复用的网格缓冲在上传后清空，树木变换由各分块保留副本。按实际树位包围盒初筛后再按相机判断。车流在每个物理步读取一次相邻车姿态，SUV 驾驶舱在显示帧统一更新。

### 可复现的 1440p 持续测试

在没有其他游戏窗口的情况下，从项目根目录执行。默认的复测文件名为 repeat，不覆盖交付时的 endurance 日志。

```sh
./Tools/endurance.sh 360 repeat
python3 Tools/endurance_report.py --current repeat --out repeat
```

工具在 Reports 写出日志、进程采样 CSV 和可离线查看的 HTML。可用 PLAYER 指定另一个包含该测试入口的 Mac 程序路径。脚本接受 30–3600 秒，和现有基线对比需要至少 120 秒。首次运行的 0.5.0 基线是在原游戏代码中加入同一测试入口后重新构建。前 120 秒按 30 秒分段比较行驶距离，偏差超过 5% 或 60 米中的较大值时停止配对。

仿真以四倍时间尺度运行，仍按 20 ms 仿真时间更新物理。后视常开，雨后预设，高画质。预热 90 帧，第一站为金融城，成功泊车才重新导航。显示帧耗时用真实时钟，仿真时钟总值包含短暂预热。分段 P95 和 P99 使用各段排序后下取整的索引。进程 RSS 自进程启动起约每两秒采样一次，与分段的起点不同。RSS、Unity 分配量和托管堆部分重叠，不相加。每轮车流、系统调度和硬件热状态会变化。

## 0.5.0 开发和复测

- 本版采用分轴摩擦圆。换挡先减扭再恢复，松开油门后按转速、挡位和变矩器接合程度估算拖曳。回正速率随速度变化。Audit.cs 新增弯道制动与松油回正测试。
- 外墙细节按 95 米网格独立合批，主相机用第 12 层按画质限制距离。后视跳过这一层，另用第 13 层覆盖曝光。楼体保留日照投影，外墙薄片细节只接收阴影。高档太阳阴影距离 86 米，最高档 124 米。未降低主画面输出分辨率。
- 使用 Blender 重建时，先在项目根目录运行 blender -b --python-exit-code 1 -P Tools/art.py，再运行 blender -b --python-exit-code 1 -P Tools/xt4.py。角色重建依赖本地 Private 中的参考及拟合数据。

- Tools/art.py 用正面参考校准左右方向、鼻唇和眉弓高度，毛发和皮肤贴图在本地制作。运行 .cache/env/bin/python Tools/portrait_check.py 比较成人第 11 张与儿童第 21 张参考照及两版正面截图。检测只取最大面部，按两侧外眼角中心、角度、距离对齐，统计 30 个点的平均二维残差。该测试使用了拟合时的参考照，具有视角和光线偏差，只适合作同机位回归。
- Editor/DriveDetail.cs 在构建时补齐皮肤、皮革、木纹的周期纹理与法线。现场材质源文件在 Resources/Surfaces。新建纹理时使用名称约定 Normal.png，按 Unity 的法线格式导入。
- LightRig.cs 控制三种光线及室外湿地参数。Canopy.cs 为近景提供两种枝叶、远景提供简化网格，Frontage.cs 使用建筑坐标确定随机种子。建筑与道路平面范围沿用上版。
- Chassis.cs 使用手动驾驶的转弯负载调节纵向力。湿地倍率为 0.66。Contact 采样的减速带轮廓与 Wanan.cs 的可视几何共用函数，Road 按四个轮位驱动车身高度和俯仰侧倾。该简化模型没有独立求解悬架连杆或轮胎变形。
- Audit.cs 的 MovingBench 用高画质、雨后、后视常开，从 A13 导航到万安方向。预热 20 帧，记录 380 帧。每个显示帧额外推进 5 个固定步，采用真实显示间隔统计 P95。该压力测试不能代表正常速度长期驾驶的帧率。测试命令的 -audit 参数只用于自动检查，普通启动不会触发。
- 包复测需在打包后解压 Mac 版，运行同样的 -audit 流程，使用独立截图目录，将 -logFile 指定为 Reports/package-play.log。Tools/check.py 还会验证这一份日志（如存在）。

## P1 复测入口

- 在 Reports/index.html 拖动分隔线对照 0.5.0 和 0.6.0 的截图。拍摄时间和车辆位姿可能略有不同。旧图留在 Reports/v5，新包在 Builds/v6，保留此前的发行包。
- Scripts/Expression.cs 驱动 Blink、Smile、LookLeft、LookRight。左右视线只作用于 Cornea 网格。形态键由 Tools/art.py 在导出前生成。
- Scripts/Chassis.cs 以 20 ms 步长计算手动模式，横向动力学每步细分 4 次，4.5–7.5 m/s 混合低速与动态单轨解。自动驾驶沿规划路径移动，独立计算显示用的挡位与姿态。
- Scripts/RearVision.cs 只在需要后视时启用第二相机，512 × 256，远裁剪 72 米，前进常驻时隔帧刷新，倒车逐帧刷新，关闭后视阴影和环境遮蔽，按转向输入在镜像空间投影参考线。
- Scripts/Cabin.cs 用初始骨长求解手臂，抓握误差度量手掌中心到目标点。转向范围取正负 48°，儿童用独立横向控制杆，驾驶员转头随转向改变。不能通过该数值判定手指或发丝无穿插。
- World.cs 按区块载入 Urban.txt。Canopy.cs 复用三级树木网格，Wanan.cs 定义万东北一路与定安路三进口信号和周围布置。信号试验周期为万东北一路绿 14 秒、黄 2 秒、红 10 秒。定安路在第 17 秒转绿，绿 6 秒、黄 2 秒，两个方向切换前各有 1 秒全红。路口以外尚无统一相位调度。
- 使用 Tools/surfaces.py 重新拉取公开材质会访问 Poly Haven，脚本校验文件大小和内容摘要。只运行游戏或重建程序时可直接使用 Project/Assets/Resources/Surfaces。
- Windows 验收完成前保留平台缺口。P1 复核时重点检查坡道起步、红灯停线、右键绕车、儿童镜头和站台开门位置。

## 可选资源重建

使用 Python 3.12 和 Tools/requirements.txt。仅重新制作角色需要本地 Private/01.jpg 至 29.jpg，原照片和分析中间文件均留在 Private 内。ArtSource 中的源文件和模型材质仍可识别个人，请勿公开。

```sh
.cache/env/bin/python Tools/landmarks.py
/Applications/Blender.app/Contents/MacOS/Blender -b -t 4 --python-exit-code 1 -P Tools/art.py
/Applications/Blender.app/Contents/MacOS/Blender -b -t 4 --python-exit-code 1 -P Tools/xt4.py
.cache/env/bin/python Tools/font.py
/Applications/Blender.app/Contents/MacOS/Blender -b -t 4 --python-exit-code 1 -P Tools/wayfinding.py
```

本地 .cache/sichuan.osm.pbf 是区域摘录，.cache/Noto.ttf 是可变字体源文件。重建地图和字体时依次运行 Tools/region.py、Tools/stations.py、Tools/map.py、Tools/parking.py、Tools/urban.py、Tools/font.py。不同日期的地图源可能变更轨道编号与站点数据。压缩包内 MapData 提供本次使用的衍生数据库。
