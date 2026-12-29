# 天府人间 · 工程与复测

*天府之国，烟火人间。*

当前版本 0.8.0。[试玩操作](README.md) · [素材出处](NOTICE.md) · [测试记录](Reports/验收记录.md) · [截图](Reports/index.html)

## TianfuLife 工程与启动

在 Unity Hub 中打开仓库内的 `Project/` 目录，编辑器版本为 6000.6.7f1。使用命令行构建前，先关闭该工程的编辑器窗口。在 Mac 上从仓库根目录运行以下命令。

```bash
export DRIVE_BUILD_ROOT="$PWD/Builds/driveplus" DRIVE_REPORT_ROOT="$PWD/Reports/driveplus"
bash Tools/unity.sh Mac
open "$DRIVE_BUILD_ROOT/TianfuLife.app"
```

安装 Windows 构建模块后，在同一终端运行 `bash Tools/unity.sh Windows` 生成 `Windows/TianfuLife.exe`。本轮驾驶开发包与此前的 roam 构建分目录保存。

正常启动时，检查首屏标题「天府人间」和「天府之国，烟火人间。」是否完整，约 3 秒后应恢复驾驶界面。重新启动并在开场按 **H**，应立即打开「快速出发」。自动化入口（包括 `Tools/play.sh` 的 `-audit`）直接进入测试，跳过开场。

本地 Git 跟踪源码、配置、Unity 资源和对应的 `.meta` 文件、美术源文件及发行说明。构建输出、缓存、私人目录和测试截图留在本机，历史验收记录保留对应版本的名称。项目含真人面部衍生素材，请勿公开上传。

## Codex 自动化验证

在 macOS 仓库根目录运行。当前接入 Unity CLI 1.0.1、Unity 6000.6.7f1 和项目包 com.unity.pipeline 1.2.0。需要 PATH 中的 unity、rsync，以及带 Pillow 的 Python 3.10+。本机使用 .cache/env/bin/python，依赖版本见 Tools/requirements.txt。Unity 会从 Project/Packages 解析 Pipeline，现有 MCP 连接可保持原样。

```bash
.cache/env/bin/python Tools/unity_dev.py doctor --open
.cache/env/bin/python Tools/unity_dev.py plan --files Project/Assets/Scripts/Extras.cs
.cache/env/bin/python Tools/unity_dev.py compile
.cache/env/bin/python Tools/unity_dev.py play
.cache/env/bin/python Tools/unity_dev.py verify --checks driveplus routes
.cache/env/bin/python Tools/unity_dev.py build --checks driveplus
.cache/env/bin/python -m unittest discover -s Tools/tests
```

- `doctor` 核对绝对路径、版本、进程和命令清单。加 `--open` 可启动缺席的主工程。正常开发场景为 `Assets/Scenes/Chengdu.unity`。遇到未保存场景、用户正在试玩或编辑器弹窗，应保留现场。
- `plan --files` 只给建议。把本次任务涉及的路径传给 `verify --files` 自动选择范围。跨系统改动可用 `--checks` 显式指定完整集合，它会替代自动选择。没有指定文件或用例的 verify 默认执行 driveplus。
- L1 的 `compile` 刷新并等待编译、重载完成，读取增量 Console 和 Editor.log。L2 的 `play` 包含 L1，在主工程进入 Play Mode，记录 opening.png、game.png 和帧数，并退出本轮试玩。检查截图内容及交互仍需结合实际任务，不能只看退出码。
- L3 的 `verify` 包含编辑器验证和独立构建。仅需测试磁盘快照时使用 `build`，它不操作主编辑器。构建在 `.cache/unity-automation/work/` 进行，首次 HDRP 导入和着色器编译较慢。后续保留独立 Library，单向同步 Project 下的 Assets、Packages、ProjectSettings 及仓库 Tools，包含已保存的未提交改动。不要在副本中开发或用 Unity Hub 打开它。
- 万安站用 `--checks concourse roam driveplus`。concourse 从万安停车位步行到 D 口，验证站厅内两人跟随、换人、位置恢复、六个出口往返和上车。检查 entry、atrium、hall、mezzanine、transfer，另核对 A、C 两组无障碍电梯的地面出入口、门扇、轿厢和地图标注（liftCourt、liftStreet、liftMap、liftCab、liftExit）。标识改动后运行 `.cache/env/bin/python Tools/halltype.py`，再运行 `.cache/env/bin/python Tools/font.py`。
- 本地同游用 `--checks local`，东广场用 `--checks tide`，四人分屏性能用 `--checks parkbench`。性能测试要求无其他同名播放器。修改中文、道路名称时先按下文生成字体和字图。
- L4 发布前运行 `.cache/env/bin/python Tools/unity_dev.py release --edition park60`，按当前发行说明替换 park60。先确认 Tools/package.sh 支持该版本、本机有 Windows 构建模块和版本说明。流程逐项检查驾驶、步行、同游和场景，复用本轮包进行 1440p 与 1080p 验证，再构建 Windows、打包并校验归档。核对本轮截图、复现用例和实际设备表现。Windows 构建不代表 Windows 实机通过。此命令只在本地打包。
- 每次运行打印 `Reports/automation/<批次>/result.json`。成功、失败、未运行、输入已过期分别标为 passed、failed、not_run、stale。失败时先看对应步骤的日志，修复后重跑。独立包位于 `Builds/automation/<批次>/`。仅使用同批次的证据。日志、截图、包和私人素材留在本地，不上传。需要释放空间时可在没有构建任务时清理已确认不用的批次。

- 若多次脚本重载后 Play Mode 出现黑屏，先保留 `play.log` 和 `play-console.json`。若首个异常来自 HDRP 的 `DisposeProbeCameraPool` 或 `MipGenerator`，核对工程路径、PID、停止状态及场景是否已保存。仅对本次自动化启动且无人使用的干净实例，可通过 Pipeline 正常退出后加 `--open` 从头重跑。不要强制退出、丢弃修改或忽略 Console 异常。

## 城市驾驶回归

道路名称变化时先运行 `.cache/env/bin/python Tools/road_labels.py`，生成道路字图和天府大道清单。修改中文界面后运行 `.cache/env/bin/python Tools/font.py`。两者需要本地的 `.cache/Noto.ttf`。重新构建 Mac 后可运行以下检查。

```bash
DRIVE_REPORT_ROOT="$PWD/Reports/driveplus/recheck" bash Tools/drive_checks.sh driveplus handling roam routes
WIDTH=2560 HEIGHT=1440 DRIVE_REPORT_ROOT="$PWD/Reports/driveplus/high" bash Tools/drive_checks.sh driveplus
```

- `driveplus` 在独立场景验证动力、地图与驾驶切换、重算、车损和抢修、倒车空间、复位、交叉让行、慢车超越。地图和道路截图保存在同名子目录。
- `lexue-lock` 和 `fuzhou-merge` 按乐学巷、福州路的堵点坐标摆放静止车队，前者用公交车轮廓覆盖长车阻挡。每项需在 2,000 个物理步内越过目标点前方 14 米，全程检查车身无重叠、保留自动驾驶与原目的地。
- `routes` 和 `contacts` 分别从种子 17095 和 17091 开始驾驶。两者手动推进 20 毫秒仿真步，截图期间暂停引擎自动物理步。`contacts` 连续保留三次往返、中途取消泊车及长途导航间的车流。单程预算仍为 7,000 步，长途每站 145,000 步。用 `ROUTE progress` 和 `ROUTE ticks` 区分原地等待、复位后绕行和超时。
- `handling` 检查碰撞、信号和定安路，`roam` 注入地图事件并完成驾车与步行往返。用 `routes` 运行长途到站测试。可用 `contacts` 追加碰撞、万安往返和另一轮长途车流测试。
- `Guidance.cs` 保存已确认的目的地，`Roam.cs` 管理预览。排查卡死时核对 `ROUTE stalled`、同车道前车、交叉等待、倒车尝试数及附近交通车的状态。路网数据、车流随机数和出发位置都影响结果。
- `Avenue.cs` 仅在反向主路间生成中央花带。道路字图来自本地路名。请沿各段检查交叉口、桥面及主辅路，不能用道路记录数代替逐路口实景核验。


## P1 当前构建 · 自由探索

[试走路线](Reports/roam/ROAM.md) · [本地实机截图](Reports/roam/index.html) · [回归记录](Reports/roam/QA.md)。用 `bash Tools/streets.sh all` 构建和回归，`python3 Tools/check.py roam` 核对发布物，`bash Tools/streets.sh endurance 120` 复测行驶表现。

- `Roam.cs` 将离线路段、河面三角形和楼体包围框投影到同一正北朝上的地图中。地图只在输入改变视窗或标记时重绘，导航沿用城市有向路网和停车检查。标记按驾驶模式隔离。
- `StreetVerge.cs` 在万东北一路和乐学巷的连续弯道上，仅对相邻直段的纵向冗余取消拦截。其他道路、车库出入口仍做避让。行走高度补查实际梯形边界。`python3 Tools/verge_check.py` 从 Roads.txt 独立计算两臂弯道数量和最短内缘，再核对 `-district` 的步行采样。更新路网后需要复核车库节点与两侧通行宽度。
- `WalkBack.cs` 每走约 0.7 米记录一个三维点，在切换人物时保留。在地图里启用回程后，沿短窗口向前消耗路线，避免相邻楼层误判。
- 播放器参数 `-roam 输出目录` 执行缩放、拖动、点选、无效点保留导航、出库泊车、双人过街、换人回车和芙蓉岛地标选择。运行时会退出该测试实例。测试注入的是地图面板坐标事件，不能替代不同设备上的触控板操作检查。
- 检查发行包时，如果本地缺少原车照片目录或肖像清单，日志会单独标注跳过的项目。目录存在时仍检查照片是否齐全，清单存在时仍核对哈希。需要强制检查两项原始材料时运行 `TIANFU_REQUIRE_PRIVATE_SOURCES=1 python3 Tools/check.py roam`。两种模式都会检查游戏内模型和纹理。
- 本地的实机截图和对照网页不随源码入库。新增汉字须用 `Tools/font.py` 重新生成 DriveSans，保留字库许可。

## P1 历史构建 · 乐学巷口

[实机对照](Reports/rise/index.html) · [资料和操作](Reports/rise/RISE.md) · [验收](Reports/rise/QA.md)。运行 `STREET_EDITION=rise bash Tools/streets.sh all` 完成双平台构建和 Mac 回归，`python3 Tools/check.py rise` 检查已有构建，`STREET_EDITION=rise bash Tools/streets.sh endurance 120` 单独复测。复测前退出其他游戏实例。

- `Lexue.cs` 用道路节点识别支路。修改 Roads.txt 后需同时复核两个锚点、支路宽度和街道朝向。坡道与步行采样共享高度函数，支路末段铺装按 1.6 米上限等分。路牌文字由 `Tools/halltype.py` 烘焙。
- `-district 输出目录` 独立测试 59 米弯道，固定视点轨迹，三轮各 300 帧，随后检查边线连接、路牌碰撞、坡道和双人过街。采样使用 Unity 帧级渲染统计，含后视镜及阴影等绘制。不要用这条测试估计有 AI、场景加载或交通灯等待的长途表现。
- `Geometry.Batch.Front` 按 110 米单元分离窗面装饰并禁用这些面片的投影。住宅主体与阳台仍投影。后视镜省略有效范围之外的远景层。

## P1 历史构建 · 万安住宅

[实机对照](Reports/bays/index.html) · [资料和操作](Reports/bays/BAYS.md) · [验收](Reports/bays/QA.md)。用 `STREET_EDITION=bays bash Tools/streets.sh all` 构建和验证，或 `python3 Tools/check.py bays` 单独检查。独立播放器传入 `-bays 输出目录` 仅测本轮，另加 `-bayMovie` 输出 450 帧。

工程已包含离线数据。重制时在根目录用 Tools/requirements.txt 对应环境执行 `python3 Tools/wanhomes.py`，需要原有 .cache/sichuan.osm.pbf、Urban.txt 和 Roads.txt。随后运行 `python3 Tools/wancheck.py` 复核园路连通性、楼间距和门前铺装与道路的关系。WanHomes 以地块 ID 替换原 I 类估算楼体，WanWalks 用带建筑避让的线段连通前坪并三角化。WanHomes.cs 分面加载，WindowAtlas.cs 按日夜切换共用窗纹理。新增楼不接入本草荟的电梯系统。

## P1 历史构建 · 成都平原与雪山

[实机对照与短片](Reports/peaks/index.html) · [试玩路线](Reports/peaks/PEAKS.md) · [验收](Reports/peaks/QA.md)。运行 `bash Tools/streets.sh all` 构建与检查，或 `python3 Tools/check.py peaks` 单独核验。播放器参数 `-peaks 输出目录` 运行观景测试，加 `-ridgeMovie` 改为输出 450 帧 JPG，使用空目录，25 fps 编码。

- 工程已包含运行所需的离线资源。如需重制，在项目根目录用安装 Tools/requirements.txt 的 Python 分别执行 Tools/peaks.py、Tools/groundcover.py、Tools/outskirts.py。前两个脚本需要 curl 与数值瓦片访问，后者沿用 .cache/sichuan.osm.pbf。缓存位于 .cache/peaks。更新数据后复核验收基准以及 NOTICE.md。
- Basin.bytes 以小端 TIN1、顶点数、面数、基准高程开始，随后为东向、高程、北向三元组和 32 位三角索引。Plain.bytes 为双通道 8 位地表类别覆盖率。第 13 层绘制山体和平原，第 14 层只绘制远楼，四档裁距约 2.9、4.25、6.3 和 8.1 公里。山体在远距离压缩深度并保留观察角度，采用近似地球曲率。
- `python3 Tools/ridge_profile.py` 从 F3 的模拟视点每 0.05° 与地形三角形各边求交，导出 Reports/peaks/horizon.csv。报告页内嵌一份数值，便于离线浏览。改变楼层或高程时需同步重算。
- 观景测试检查 B1 到 F3 路线、换人、倍率、回车和 240 帧转动采样。动画与车流冻结，单独看转动时渲染开销。驾驶性能以独立行驶段为准。

## P1 历史构建 · 本草荟空中花园

[实机对照与短片](Reports/terrace/index.html) · [试玩路线](Reports/terrace/TERRACE.md) · [验收](Reports/terrace/QA.md)。运行 `bash Tools/streets.sh all` 重建，或 `python3 Tools/check.py terrace` 检查发布包。播放器参数 `-terrace 输出目录` 可单测七栋楼。再加 `-liftMovie` 会输出 729 帧 JPG，用空目录，以 25 fps 编码。

- ResidenceDetails 为每栋楼定义本地坐标，HerbalCourt 留出门厅和竖井，机动车碰撞保持封闭。ResidenceVisit 共用一套轿厢和动态光源。乘梯时按角色索引保留站位，切换控制权不会交换两人的位置。
- TerraceAudit 检查 B1 往返、七栋楼边界、运行时关门和中途复位。L 步道以 F2 当前坐标为终点，修改楼位后需要同步 CourtGuide。修改标识文字需重新运行 Tools/halltype.py，界面字库由 Tools/font.py 生成。

## P1 历史构建 · 并肩散步

[实机对照与短片](Reports/stroll/index.html) · [操作](Reports/stroll/STROLL.md) · [测试记录](Reports/stroll/QA.md)。运行 `bash Tools/streets.sh all` 重新打包并检查，或 `python3 Tools/check.py stroll` 复核。单测播放器参数为 `-stroll 输出目录`。增加 `-walkMovie` 可录制 608 个连续编号的 JPG，建议 1600 × 900，按每秒 25 帧编码，使用空目录。

- WalkTick 按实际位移调用 Alongside。普通步速经过短暂直行后，预检同侧和前方约一米的地面和障碍物。切换站位时沿弧线移动。重复使用已检查的方向最多约 0.12 秒，落点逐步检查。车库、台阶和多层桥面保留原有轨迹。快速贴墙掉头仍然可能遇到过近的情况。
- 头部跟随视角并限制转角。小跑时每一步的接地时间缩短至原来的 64%，支撑脚在局部空间反向移动。StrollAudit 检查两个身高、两侧脚踝、腾空、窄道通行、掉头、同行模式切换和镜头遮挡恢复。
- 改动提示文字后需运行 Tools/font.py 更新字库。

## P1 历史构建 · 金融城

[实机对照](Reports/twins/index.html) · [操作与资料](Reports/twins/TWINS.md) · [验收](Reports/twins/QA.md)。`bash Tools/streets.sh all` 执行重建及全量回归，`python3 Tools/check.py twins` 检查现有输出，播放器支持 `-twins 输出目录`。修改标牌文字后用装有 Shapely 2.1 和 fontTools 的 Python 运行 `Tools/halltype.py`，UI 字符变化后运行 `Tools/font.py`。

- 通过 Districts 的中文楼名匹配南北两塔与六栋花瓣楼，沿用原始轮廓。BuildTile 的碰撞和渲染分两次生成。塔楼外墙按顺时针排列，幕墙展开坐标按边长累计。更换地图后需核对楼名、点序、入口坐标及路口分隔带。
- 入区时用 IceBloom 着色器生成基础色纹理，HDRP Lit 处理实际曲面光照。日间静态贴图在画质改变或重新进入时刷新。夜间以模拟时间驱动两塔的灯光，最高每秒 16 次。超过 1.6 公里时释放资源，1.5 公里内重建。
- TwinAudit 沿同一方向测试白天、夜景与灯光变化，另测双人步行、两种身高仰视、落座、换人和上车。测试不代表所有镜头方向和时段。检查 Mac 和 Windows 日志的着色器错误，避免构建成功但材质异常。

## P1 历史构建 · 世纪城 5 号馆

[实机导览](Reports/hall/index.html) · [操作与来源](Reports/hall/HALL.md) · [复测](Reports/hall/QA.md)。运行 `python3 Tools/check.py hall` 校验现有输出。播放器接受 `-hall 输出目录` 单独检查乘车及复位。

- Exhibition 在第 8 分区内侧为行人留中央门洞并单独拦车。ExpoHall 建立静态围护和低矮护栏碰撞，靠近后加载 Exhibits、ExpoTour 及展灯。地面与水面共用一个按需更新的平面反射探针。字体变更时用装有 fontTools 和 Shapely 的 Python 运行 `Tools/halltype.py`，输入 .cache/Noto.ttf。
- HallAudit 测试下车入馆、同行上车、环线转向、轨道碰撞、视角切换、下车返回和再次乘车后中断。手动改变轨道时需同步检查两端弧线、站台位置与相机采样。
 
## P1 历史构建 · 锦江西岸

[实机对照](Reports/sky/index.html) · [操作和来源](Reports/sky/SKY.md) · [验收](Reports/sky/QA.md)。运行 `python3 Tools/check.py sky` 复核已有双端包。单测参数为 `-sky 输出目录`。

- 运行 `python3 Tools/skyline.py` 重新生成 Skyline.txt，需要 Shapely 2.1。来源为 Districts 和 Roads，地面坐标按米。Peak 和 Pavilion 用原始首点匹配，包含顺时针外墙、屋顶索引和内接圆心。Expo 按内外点对表示径向截面，末列为各点的广场进深。更换地图快照需要重查首点、展馆圆心和缺失层数。
- World 仅替换命中首点的旧外壳及龙湖世纪地块内两栋推测填充楼。外墙碰撞在启动时生成，画面随分块加载。SkylineAudit 采样外墙中点并从第 13 个快速出发点模拟双人来回，跨区自动驾驶另由 LongRoutes 验证。
- 旧版芙蓉岛日志和性能数据保留，复核时可使用下方链接。重建当前源码请使用 terrace 版检查项。

## P1 历史构建 · 芙蓉岛公园

[导览](Reports/isle/index.html) · [操作和来源](Reports/isle/ISLE.md) · [测试](Reports/isle/QA.md)。`python3 Tools/check.py isle` 复核已有输出。单测参数为 `-isle 输出目录`。

- 旧版单独执行 `STREET_EDITION=isle bash Tools/streets.sh endurance 360`，确认没有第二个游戏实例。复核日志后用 `python3 Tools/endurance_report.py --current isleRun --out isle-performance --timeline` 生成[连续驾驶图表](Reports/isle-performance.html)。图表按时间对齐，里程相差较大时会在页首提示。
- `Tools/furong.py` 用 osmium 与 shapely 从本机 .cache/sichuan.osm.pbf 生成 Furong.txt。提取方式与 Jinjiang 共用米制坐标系。若更换数据快照，核对岛岸、三处 Districts 建筑起点、桥头及步道接点。
- Furong 和 IslandGallery 在城市分块内生成公园。桥梁和观景台共用 BridgeWalk 查询，车行阻挡独立于可见分块。IslandGuide 计算步行剩余距离。IslandAudit 按约 0.25 米间隔采样 22 条步道的铺装外边缘，检查水面重叠，再模拟下车、过桥、登顶换人、返程和上车。LongRoutes 先跑芙蓉岛，再跑五岔子大桥，留在实际泊车点衔接 RiverAudit。

## P1 本草荟亲子散步

[导览](Reports/sprout/index.html) · [操作和参考](Reports/sprout/SPROUT.md) · [测试](Reports/sprout/QA.md)。旧版使用 `python3 Tools/check.py sprout` 复核。单测用启动参数 `-sprout 输出目录`。切换旧版本时同时恢复相应源码与素材，新功能可能与旧版检查条件不兼容。

- PlayCourt 中的 Pad 使用相对于活动区中心的米制坐标。BedLevel 与 BedGrade 定义设备与乘坐动作共用的高度、坡度。Editor/StreetStone 生成 RubberGrain，修改参数后移除旧派生 PNG 并保留 meta，再运行 Prepare。
- SlideVisit 将机位与角色选择分离。动作按成人和男孩分别驱动，不因 T 换人而重启动作。B1 步行引导使用 CourtGuide 里的三维折线，车辆导航不受影响。座位码 0–3 为街角，4–5 为亭内，6–7 为儿童区。
- PlayAudit 复核设备碰撞、镜头、四张长椅、16 种站位与一次车位往返。改变路径后，要同时复核引导投影和实际可走性。场景回归与手动操作覆盖范围见测试记录。

### 万安返库

- 锦翰路右转进入定安路时，按两条外侧车道轴线的交点修圆。定安路西行转入新程南四路时，PrepareLeft 每次检查一条相邻车道。位置预测只用于决定是否并线，实际移动仍经过 Blocked 的车体扫掠。普通长直道超车沿用 PlanPass 的往返轨迹。
- NPC 侧向让行根据 HalfLength 预留车头间距。擦碰后若已越过短弯道采样点，RecoverPilot 只允许在下一段中心线附近重新跟线，保留倒车、换道和最终泊车节点。车库门口重新选择目的地时，避免先开向身后的道闸。
- 启动参数 `-handling` 在种子 17093、17095 下各跑一次完整往返，核对两次向左并线、内道位置与入库。另测闸口双向重导航、擦碰路点恢复和公交车头净距。全场景审计结束跳时红灯演示后，从固定种子 17091 重新生成车流，连续跑三次往返，单程仍为 7000 步。固定种子不能覆盖所有实时路况。

## P1 历史构建 · 万安站双人过街

[实机导览](Reports/crossing/index.html) · [路线与资料](Reports/crossing/CROSSING.md) · [测试记录](Reports/crossing/QA.md)。使用 `bash Tools/streets.sh all` 构建并验证，输出到 Builds/crossing 和 Reports/crossing。复查用 `python3 Tools/check.py crossing`。原生程序参数 `-crossing 输出目录` 可单测站口步行。

- 分辨率回归出现并发游戏进程时只采信功能结果。单独复测用 `bash Tools/streets.sh endurance 120`，输出 Reports/crossingRun.log 与 .csv。默认 360 秒，检查采样期间只有一个游戏进程。该测试使用 4 倍模拟时钟，不等同于常速驾驶。
- StreetJoints 处理等宽路段交接，Crosswalk 以四条道路方向与宽度计算站前路口的过街落点、路缘和停车线。PedSignals 与车灯共用时钟。CornerGarden 登记座位和低矮家具，步行时阻挡，跟随镜头可从上方越过。
- Editor/StreetStone 生成 Footway 和 LanePigment。改烘焙参数后按原流程重新生成资源。CrosswalkAudit 测试整轮信号、每端坡道和灯杆、双向过街、座位和往返。固定步长测试隔离了随机车流，等红灯时直接跳到下轮绿灯，不用于测速。

## P1 历史构建 · 兴隆湖书店

[实机导览](Reports/folio/index.html) · [行走路线和资料](Reports/folio/FOLIO.md) · [验收记录](Reports/folio/QA.md)。该版输出为 Builds/folio、Reports/folio。用 `python3 Tools/check.py folio` 复查。单测书店可使用玩家启动参数 `-reading 输出目录`。测试输出包含停车点往返、同行、入座与角色切换、碰撞和室内移动镜头采样。

- BookBay 保留原有地图锚点与双曲面外壳。ReadingRoom.BaySurface 裁剪相交的草地、广场和水面，LibraryLevel 在局部纵轴给出走路、地板和跟随角色共用的高度。书店使用有高度的家具碰撞体和车辆禁行区。
- Forum 在角色站位和第一排座席间过渡，保存两人各自起身点。坐姿仍使用步行骨架，不动导入的角色模型。LakeWindow 生成浅水植物和格栅。鱼群只在附近更新。夜景照明使用现有动态灯池，高画质的湖面倒影和锦江共用一个反射探针。
- Editor/ReadingSurfaces 生成 ReadingFloor 和 LakeCaustic 两张纹理。修改固定家具的坐标后同步调整烘焙区域，移除旧的派生 PNG 再执行 Prepare。保留 .meta 以保持材质引用。调整文字后按原流程更新字体子集。

## P1 历史构建 · 双人出游与驾驶

[说明](Reports/arbor/ARBOR.md) · [实机图](Reports/arbor/index.html) · [测试记录](Reports/arbor/QA.md)。该版输出在 Builds/arbor、Reports/arbor。该命令会重建两个平台并跑两档分辨率测试，复核压缩包可运行 `python3 Tools/check.py arbor`。保持平台源文件、字体和资源一致。切换旧版构建需同时使用对应的代码、资源和报告。

- 导入区域数据或替换 Roads.txt 后运行 `python3 Tools/road_rules.py`，要求 .cache/region.json 和道路提取范围一致。RoadRules.txt 依次为 way ID、公里每小时、数值标签标志、车道数（0 为未知）。
- 游戏启动参数 `-trips 输出目录` 复测路线、11 个出生点、两人进店换人、超速、车流和超车。参数 `-arbor 输出目录` 用于树池和人行道测试。完整 `-audit` 包含这两组检查。编辑器 DriveBark 生成树皮纹理和法线。
- 测速应关闭其他玩家实例。仅并行测功能可设置 `FUNCTIONAL_ONLY=1`，此时不要将平均帧率视为独占性能。

## P1 历史构建 · 万东北一路社区商铺

[实机对比](Reports/market/index.html) · [社区商铺与取材](Reports/market/MARKET.md) · [本轮测试](Reports/market/QA.md)。该版输出目录为 Builds/market 和 Reports/market。后文的根目录构建路径和 2020 款展台保留作历史对照。

- 车辆建模脚本、三档 GLB、贴图和尺寸记录见 [RiverSUV](ArtSource/RiverSUV/README.md)。使用 NumPy 执行 `python3 Tools/suv.py --check` 可逐字节核对 Unity 使用的网格。
- 转换工具将坐标变为 Unity 右、上、前，原点移至两轴中点。保留四轮和方向盘局部枢轴，分离前后转向灯、制动灯与四组卡钳。工具依赖这版 GLB 的节点、材质名和静态卡钳位置。若模型拓扑或坐标基准改动，要重新核验分组。SUVImporter 在编辑器中生成网格、HDRP 材质和 LODGroup，游戏中只实例化导入结果。
- 锦江数据可由 `.cache/env/bin/python Tools/jinjiang.py` 从 .cache/sichuan.osm.pbf 以及原有路网重建，依赖 osmium、Shapely 2.1 或以上。修改中文标签后用 `.cache/env/bin/python Tools/font.py` 更新字体。
- 运行 `bash Tools/streets.sh` 构建 Mac、执行双分辨率测试、构建 Windows 并校验两个压缩包。在 `Reports/market/handling.log` 查看驾驶专项结果。两次完整回归都包括高低画质水面、主副桥通行、台阶与相机检测。复核现有包执行 `python3 Tools/check.py market`。单独复测用 `bash Tools/streets.sh qhd`。长测使用 `PLAYER="$PWD/Builds/market/TianfuLife.app/Contents/MacOS/TianfuLife" bash Tools/endurance.sh 90 marketRun`。要保留既有测试记录，请更换最后一个名称。
- 万安站历史对照用 `python3 Tools/endurance_report.py --baseline quayRun --current transferRun --timeline --out transferPerformance` 对比相同起点、同画质的两个独立行程。报告读取进程数、内存、分段帧时和累计里程。车流变化会影响沿途进度。
- Mac 独立播放器的 `-handling` 参数运行跟车、短路点、墙面擦碰、动态车辆碰撞与干湿地高速转向专项。`-river 输出目录` 单独测试锦江双层桥、四级观景台阶、护栏、镜头、灯光和反射。两者都从新行程启动，运行结束后自动退出。

- 万安站口使用 `Project/Assets/Resources/Wanan.txt`。每行依次为编号、x,z、绕 Y 轴的角度和侧面标识方向，以竖线分隔。坐标沿用 Tools/map.py 的米制近似投影，原点为东经 104.0961°、北纬 30.4946298°，经纬每度分别按 96000 米和 110865 米计算。入口朝局部负 Z，侧标识值 ±1 对应局部 X 轴两侧。位置为手工估计，地图署名及依据见 TRANSFER.md。
- 需要重做标识时，在工程根目录运行 `"/Applications/Blender.app/Contents/MacOS/Blender" -b --factory-startup --python-exit-code 1 -P Tools/wayfinding.py`。它使用本地 DriveSans.ttf 和站口编号重建 Wayfinding.blend 与 Wayfinding.fbx。单独检查站口请给独立播放器传入 `-portals 输出目录`，目录使用绝对路径。完整回归还会检查万安自动泊车、下车走到 D 口、折返上车以及红灯停车净距。

### 社区店铺

- 独立播放器参数 `-market 绝对输出路径` 从大门外停车点下车，自动步行往返四家门店并保存日夜、镜面及顾客视角。主回归也会执行这些检查。
- 重建招牌和商铺用 `"/Applications/Blender.app/Contents/MacOS/Blender" -b --factory-startup --python-exit-code 1 -P Tools/market.py`。如需新汉字，先将它们加入 Market.cs 的字表并运行 `.cache/env/bin/python Tools/font.py`。模型按米输出至 ArtSource/Market.blend 和 Project/Assets/Resources/Models/Market.fbx。商品、室内、装饰采用距离裁剪。碰撞代理由同一脚本写入 Project/Assets/Resources/Market.txt，字段依次为沿街位置、进深、宽、深、高。局部原点为店面中央的地面，沿街方向朝北，正进深向西。
- 此版本仍保留万安站、锦江、环球中心的场景和原有驾驶功能。平面镜仅在高画质与极致档靠近理发店且面向镜子时更新。单独测帧率应在其他游戏实例与渲染任务退出后进行。

## Unity 工程与基础版构建

打开 Project 目录，主场景为 Assets/Scenes/Chengdu.unity。场景根节点在运行时加载模型并生成世界，编辑视图中不预先铺设城市。工程锁定 Unity 6000.6.7f1，使用 HDRP 17.6.0。保留传统输入轴处理键鼠，通过 Unity Input System 1.19.0 读取各自绑定的手柄。此 Mac 上为该 Unity 编辑器补装了配套的 Windows Standalone Support 模块。

以下命令将基础版输出到 `Builds/`，与上面的 `Builds/rise/` 分开。请在新终端从项目根目录依次运行。Unity 同一个项目一次只开一个构建进程。重建使用仓库中现成的 FBX、材质和数据文件，无需私照或联网获取地图。

```sh
./Tools/unity.sh Prepare
./Tools/unity.sh Mac
./Tools/unity.sh Windows
./Tools/play.sh
./Tools/package.sh
```

play.sh 默认 1920 × 1080，在 Reports 下重写本地截屏与 play.log。以下命令生成另一份 1440p 日志供 check.py 检查。

```sh
"$PWD/Builds/TianfuLife.app/Contents/MacOS/TianfuLife" -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -logFile "$PWD/Reports/qhd.log" -audit "$PWD/.cache/qhd"
```

若只需复测性能，运行 ./Tools/bench_mac.sh qhd 单独测试 1440p，或省略 qhd 顺序测试 1440p 与 1080p。脚本会检查是否有其他游戏窗口在运行，不关闭已有进程。通过后将结果保存到 Reports/solo-qhd.log 和 Reports/solo-play.log，不覆盖交付记录。

运行 ./Tools/endurance.sh 360 endurance 生成本地持续驾驶样本。如需保留当前交付数据，按下方方法使用独立的 repeat 文件名。已有持续驾驶数据时，执行 ./Tools/verify_release.sh，它会校验压缩包摘要、解压并验签 Mac 程序、用 1440p 重跑功能测试，再生成性能对比页和检查结果。可单独用 python3 Tools/check.py 检查已有日志、资源、图集和压缩包。

Windows 测试机可在解压目录用 PowerShell 执行下列命令。程序运行完会退出，日志中应出现 AUDIT COMPLETE，逐项核对墙体、返程、车辆、停车、地铁和画质。启动与性能结果仍待测试。

```powershell
.\TianfuLife.exe -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile "$PWD\windows-play.log" -audit "$PWD\Audit"
```

## 建筑轮廓检查

运行 `.cache/env/bin/python Tools/site_review.py`。脚本检查三角形朝向、屋顶覆盖和重叠面积，并独立核实七栋住宅主楼轮廓落在本草荟边界内。输出 [可缩放的街区图](Reports/streets.html)。图中的推测建筑与站口由 StreetArchitecture.cs 和 World.cs 的参数绘制，修改模型时需同步参数。图示仅供游戏核对。

## 数据约定

Unity 单位为米。以本草荟附近 104.0961°E、30.4946298°N 为近似原点，X 向东，Y 向上，Z 向北。地表 Y=0，推测 B1 为 −4 米。经纬度分别按每度 96,000 米与 110,865 米转换。选取的道路起点范围为 X −5600 至 2350 米，Z −11550 至 13000 米，边缘和源数据缺失处不完整。共 31,892 个有方向属性的道路折线段，双幅路及平行线可能重复。343 个停车相关要素包含入口和设施。高铁线可超出地面道路截取范围。

Blender 为 X 向右、Y 向前、Z 向上，导出 Zero、Aim 和 UpRef 三个标记供 Unity 校准。人物原点为坐姿髋部，汽车原点为轴间地面。本次重建从多视角原始影像提取面部点位，拟合相机和局部轮廓。制作方法、复现步骤及检查记录见 [角色源文件说明](ArtSource/PortraitMasters/README.md)。

## 0.8.0 开发和复测

- 用 `.cache/env/bin/python Tools/bookstore.py` 从同一四川摘录提取 BookWalk.txt。BookBay.cs 将广场三角片与步道拼接，按建筑边线确定局部轴向。岸边阻挡只在步行者进入栈道时豁免。独立程序传入 `-bay 输出目录` 可以单测步行和书店。正常审计还验证自动泊车。Q 换肩时，碰撞检测覆盖横移和镜头后移。虹膜纹理由 Iris.cs 生成，坐姿、步行使用相同 UV。
- 万安试验记录 approachTicks。首程和往返均使用 7000 步预算。midBay 在独立一趟入位中途切到 B1，验证退出顺序、与临车的车身间距及最终泊车，避免只靠延长预算掩盖碰撞。


- 新角色从原始影像独立生成，成年角色穿浅色外套，男孩穿恐龙短袖。头发随头骨运动，衣物用骨骼蒙皮。Z 触发 FramePortrait，LinGold 和 XiaoGold 在暖光预设下隐藏 HUD 拍摄。
- 早期报告的参考选图和算法见 Tools/portrait_views.py。本次结果见 [角色工作室](Reports/Portrait26/index.html)。
- 运行 `.cache/env/bin/python Tools/lakeside.py` 从同一四川摘录重建 Lakeside.txt。L 为水面三角形，S 为岸线分段，X 为应跳过的推测建筑中心。画面分块与地面碰撞分离。护岸避开路网缓冲区，兴隆湖西北角只做局部绿道。相交岛环合并后从外环扣除。岸线简化到 0.65 米，过水桥面仍使用道路图层。
- 步行时默认锁定光标。Tab 切换锁定与右键拖动，暂停、失焦、上车和复位时释放光标。walkMouse 用相对位移检查镜头角度和行走方向，未模拟物理鼠标。

- 从 Private 中的照片及视频特征重建面部并导出四个角色版本。大腿和小腿在膝盖附近使用连续网格与平滑权重，双鞋独立绑定。Walk.cs 按移动距离推进步相，着地时根据胯高和脚尖轨迹求大腿、小腿与鞋的关节角度。程序补偿横向重心移动。弯道、起停、加速和坡面仍可能滑步，未加入足底逐点地形采样。
- 在 Audit.cs 中，ShoeCheck 对每个角色的每只脚采样 41 个相位，比较世界坐标中的脚踝漂移、抬脚和离地误差。walkTurn 测试面对车辆移动、受阻和转向走开，walkEyes 检查男孩的视高和朝向。按键映射与程序调用测试分开看待。
- 运行 `.cache/env/bin/python Tools/portrait_check.py > Reports/landmarks.txt` 生成第 11 和 21 张照片的正面对照。运行 `.cache/env/bin/python Tools/portrait_views.py` 生成多照片中位位置的对照页。后者使用另外 14 张照片，通过手选区域提取特征点，不进行身份检索。估计深度用于补偿角度，随后只计算平面偏差。斜侧面受遮挡及透视影响大，避免把数值直接当成表面误差或身份相似度。两套照片都已用于本次调校。
- 用 `.cache/env/bin/python Tools/campus.py` 将 region.json 中的地块投影到 Campus.txt，验证校舍在地块内、没有重合、没有占用道路。World.cs 直接跳过 Urban.txt 中该地块的四个原始占位体。Campus.cs 按同一份新数据生成校舍、围墙与碰撞。重建建筑来源图使用 `.cache/env/bin/python Tools/site_review.py`。
- 定安路万安段 44 段道路和锦翰路 106 段道路按每幅三车道绘制。路宽修正位于 World.cs 及 Tools/site_review.py，保留原始路网拓扑用于寻路。lane 取道路中心偏移，trafficLane 取外车道偏移。道路宽度和路口仍需实测复核。
- 当前归档在 Builds/v8，实机图集以 Reports/v7 为旧版，持续测试使用 baseline-v7。验收时先核对当前游戏没有其他实例，避免混入上版数据。历史记录和对应参数见下文。

## 0.7.0 开发和复测

- 先按现有流程生成区域和道路，再运行 `.cache/env/bin/python Tools/footprints.py`。脚本需要 Shapely 支持 constrained_delaunay_triangles。Footprints.txt 以 Districts.txt 的零基行号引用外环。两份数据必须配套更新。StreetArchitecture.cs 保留外环各边并用预计算三角形封顶。
- ReadCity 先登记路面，再以相同地块生成逻辑构建一份常驻障碍网格。每格 24 米，保留所有跨格的车身和建筑投影。渲染分块卸载不修改障碍。大楼与道路冲突时跳过估算体块，保留行车空间。路树和灯柱也在生成时剔除与路口冲突的点。
- Contact.cs 检查两个定向矩形的四条分离轴。玩家的线位移和旋转引起的角点位移共同决定采样数。接触后停在最近可行姿态。地库和道闸还检查 Unity 三维碰撞体。背景车在生成、推进和让行时检查主车和已更新的其他车辆。后车会减速，进入死锁时会尝试让行，持续堵死时回收背景车。
- 导航会检查临时停车区、侧向进场及倒车通道。停车后返程先按原车位方向退出。全程测试保持背景车辆更新。长途加速测试只在出库段运行完整物理和门禁，后程继续路径、驾驶和车流逻辑。全程渲染测试另见 endurance.sh。
- Tools/art.py 生成 Lin、Xiao 和对应的 Walk 版本。共用眼部、面部、发型和面部贴图，分别使用驾驶及站立绑定。Walk.cs 处理车旁空位、车门距离、步态、镜头、坡道和行人阻挡。R 放弃行程并返回初始车辆。
- 用 `-contacts` 参数启动独立程序可快速运行碰撞、步行和导航检查。完整的 `-audit` 还覆盖驾驶、湿滑路面、坡道、手部、地铁、作业和救援。Tools/check.py 验证新增接触与步行标记、785 组屋顶索引、两套步行模型和 59 张截图。发行目录为 Builds/v7，旧截图在 Reports/v6。
- 比对正面参考使用 `.cache/env/bin/python Tools/portrait_check.py`。外眼角间距单位定为 100，标记误差只衡量固定角度的二维距离，并不代表人脸相似百分比。个人参考照片不打包。

## 0.6.0 开发和复测

- 两套面部精度共用 2048² 图集和同名表情键。远景省略独立的细发束，并降低脸部细分。上衣远景版减少衣褶与缝线面数，眼部、四肢和骨架共用。
- SUV 车门和机盖用连续截面拟合。轮辐由五个不同深度的六边形截面生成，车内挡位指示与 Chassis.gear 同步。轮胎侧向力按滚动距离逼近目标并按轴限制。减速带以每轮前、中、后三点加权，新增 AUDIT bank 和 AUDIT release 两项回归。
- 本草荟门廊下的格栅、感应设备和道旁灯具只用于视觉表现。万安候车亭沿万东北一路的路段方向布置。改变其中心或朝向时，同步调整 Wanan.cs 和 Tools/wayfinding.py 的文字并重新导出。
- World.Stream 在中心分块未变且周围分块已就绪时跳过枚举。冷启动或切换世界先构建内圈，之后每帧至多生成一块。复用的网格缓冲在上传后清空，树木变换由各分块保留副本。按实际树位包围盒初筛后再按相机判断。车流在每个物理步读取一次相邻车姿态，SUV 驾驶舱在显示帧统一更新。

### 可复现的 1440p 持续测试

在没有其他游戏窗口的情况下，从项目根目录执行。默认的复测文件名为 repeat，不覆盖交付时的 endurance 日志。

```sh
./Tools/endurance.sh 360 repeat
python3 Tools/endurance_report.py --current repeat --out repeat --timeline
```

工具在 Reports 写出日志、进程采样 CSV 和可离线查看的 HTML。可用 PLAYER 指定另一个包含该测试入口的 Mac 程序路径。脚本接受 30–3600 秒，0.6.0 基线为 360 秒。每 30 秒比较一次距离，偏差超过 5% 或 60 米中的较大值时停止配对。--timeline 仍检查时间窗口与数据完整性，允许展示两次独立行程并标明里程不匹配。保留首次 120 秒基线，可选 --baseline baseline-v5。

仿真以四倍时间尺度运行，仍按 20 ms 仿真时间更新物理。后视常开，雨后预设，高画质。预热 90 帧，第一站为金融城，成功泊车才重新导航。显示帧耗时用真实时钟，仿真时钟总值包含短暂预热。分段 P95 和 P99 使用各段排序后下取整的索引。进程 RSS 自进程启动起约每两秒采样一次，与分段的起点不同。RSS、Unity 分配量和托管堆部分重叠，不相加。每轮车流、系统调度和硬件热状态会变化。

## 0.5.0 开发和复测

- 本版采用分轴摩擦圆。换挡先减扭再恢复，松开油门后按转速、挡位和变矩器接合程度估算拖曳。回正速率随速度变化。Audit.cs 新增弯道制动与松油回正测试。
- 外墙细节按 95 米网格独立合批，主相机用第 12 层按画质限制距离。后视跳过这一层，另用第 13 层覆盖曝光。楼体保留日照投影，外墙薄片细节只接收阴影。高档太阳阴影距离 86 米，最高档 124 米。未降低主画面输出分辨率。
- 角色可通过 Tools/capture_cast.py 或 Tools/art.py 生成。设置 PORTRAIT_STAGE 指向空的暂存目录以保留手工编辑的母版。车辆脚本单独执行。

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

使用 Python 3.12 和 Tools/requirements.txt。仅重新制作角色需要本地 Private/01.jpg 至 30.jpg，原照片和分析中间文件均留在 Private 内。ArtSource 中的源文件和模型材质仍可识别个人，请勿公开。

```sh
.cache/env/bin/python Tools/portrait_fit.py  # 已有 Private/Xiao-poses.json 时可省略视频路径
PORTRAIT_STAGE="$(mktemp -d)" /Applications/Blender.app/Contents/MacOS/Blender -b -t 4 --python-exit-code 1 -P Tools/art.py
bash ArtSource/RiverSUV/rebuild.sh
.cache/env/bin/python Tools/suv.py
.cache/env/bin/python Tools/font.py
/Applications/Blender.app/Contents/MacOS/Blender -b -t 4 --python-exit-code 1 -P Tools/wayfinding.py
```

本地 .cache/sichuan.osm.pbf 是区域摘录，.cache/Noto.ttf 是可变字体源文件。重建地图和字体时依次运行 Tools/region.py、Tools/stations.py、Tools/map.py、Tools/parking.py、Tools/urban.py、Tools/font.py。不同日期的地图源可能变更轨道编号与站点数据。压缩包内 MapData 提供本次使用的衍生数据库。

### 万安站构建的连续驾驶复测

首轮日志保存为 transferRun。在没有其他游戏进程时，用 `PLAYER="$PWD/Builds/transfer/TianfuLife.app/Contents/MacOS/TianfuLife" bash Tools/endurance.sh 90 transferRepeat` 进行第二轮，再用 `python3 Tools/endurance_report.py --baseline transferRun --current transferRepeat --timeline --out transferComparison` 生成同版时间轴。展开超过 50 毫秒的记录可查看分阶段计时。仅对带完整时间戳的帧提供明细。

## P1 生鲜店与双人购物

- 保持项目工作目录为仓库根目录。改品名或店内文字时先更新游戏脚本，再执行 `.cache/env/bin/python Tools/font.py`，随后执行 `/Applications/Blender.app/Contents/MacOS/Blender -t 4 -b --factory-startup --python-exit-code 1 --python Tools/market.py`。价签使用同一子集字体，导出后为实体几何。资产包含带提手的纸袋和三种独立果品。
- 依次运行 `bash Tools/orchard.sh Mac` 和 `bash Tools/orchard.sh Windows`。Mac 端运行 `bash Tools/orchard.sh test` 可复测购物、店内通行、地图、驾驶和车损。`bash Tools/orchard.sh package` 校验日志和截图后打包两个平台，产物在 Builds/orchard。
- 地图落点保留店门位置，车辆目标单独指向北侧可进出车位的路段。购物回归从地库开始，自动驾驶和步行使用固定步长并隔离随机车流。换人共用订单，金额以分计。后备厢数量保留到本次行程结束。

## 路面漆与连续帧检查

- `RoadRules.cs` 沿同宽、同车道数的接缝传播虚线起点。相反方向的边把相位映射到四米线段的另一端。进入路口或车道数变化后重新开始。路缘白线内收 0.36 米，排水篦子外沿与内沿约为 0.014 和 0.202 米。道路几何、车道中心、碰撞体保持不变。
- `Batch.RoadPaint` 在已有批次中按材质分组。UV0 为沿横向及纵向的米数，切线通道保存半宽、长度、相位和虚实标志。虚线以整段四边形提交。HDRP 的 `LaneCover.shader` 在 DBufferMesh 阶段只写漫反射覆盖率，保留接收面的深度、法线与反射。相机须启用 Decals。几何端部按像素足迹裁切，远处仍可能存在轻微跳动。
- 仓库根目录运行 `bash Tools/pigment.sh Mac` 和 `bash Tools/pigment.sh Windows`。运行 `bash Tools/pigment.sh test`，在 Mac 上按顺序记录两个路段及六项回归，用 NumPy 验证。打包执行 `bash Tools/pigment.sh package`。
- 原始 RGB24 片段为 896 × 216，每组 108 帧，原点在左下角。CSV 记录逐帧投影。旧版基线在 Reports/pigment/before，新版在 joint。基线用同一镜头脚本和上版渲染器采集，当时还没有接缝计数。原始帧不进 Git。缺少基线时只验证新版轨迹和对比度，脚本会明确标示未对比。基线与新版齐全时用 `bash Tools/pigment.sh clip` 制作对照视频，需带 drawtext 和 libx264 的 ffmpeg，可通过 FFMPEG 变量指定路径。

## 志学巷、乐学巷及两人过街

- 用项目的 Noto Sans SC 字体运行 `python3 Tools/halltype.py` 可重建校名等矢量字形。已有 HallType.txt 可直接使用。
- 仓库根目录执行 `bash Tools/academy.sh Mac` 和 `bash Tools/academy.sh Windows`，默认输出至 Builds/crosswalk。Mac 环境执行 `bash Tools/academy.sh test` 复跑七组实机测试，使用 `bash Tools/academy.sh package` 校验并打包。检查旧版报告用 `python3 Tools/academy_check.py academy`。
- 测试入口 `-academy` 依次采集固定机位、地图选点、B1 导航和泊车。单车测试隔离随机车流，设置主角和同行者在斑马线两侧，按两条街、两种车长及两个方向测量。双向场景以 20 毫秒步长同时执行 WalkTick 与 Traffic，记录两车同时停车的时间和前保险杠至斑马线中心的最小纵向间距。往返过程包含换人、重新触发让行和回车。折返只检查让行状态，未重复发车。
- Reports/crosswalk/before 是本轮人行道和交通改动前的同机位记录。几何依据及推测范围见 Reports/academy/ACADEMY.md、Reports/crosswalk/CROSSWALK.md。

## P1 江滩公园与双人跟随

- 在根目录执行 `bash Tools/academy.sh Mac reed` 和 `bash Tools/academy.sh Windows reed` 构建。使用 `bash Tools/academy.sh test reed` 运行 Mac 1440p 检查，再用 `bash Tools/academy.sh package reed` 校验并打包。
- 单场景参数 `-reed 输出目录` 从五岔子大桥模拟停车位出发，隔离背景车流，检查三条步道采样线、岸边拦截、白鹭飞行水平投影、地图着色、双人座椅与上车。步行由脚本输入方向，金线仅用于提示。最大间距阈值 2.5 米。地面跟随被障碍拦住时，对间隔小于等于 32 厘米的相邻足迹试探折线路径，按 1.5 厘米间隔校验可站立性。触发条件和局限见 Reports/reed/QA.md。
- 水域填充由两种地图共用。白鹭在相机距江滩步道中点约 96 米内首次创建，远离时停用并复用。石滩按岸段生成，草叶与灌木使用现有近景批次。公开资料、场景推测及署名见 Reports/reed/REED.md。

## 府滨北路与锦江东岸

- 构建与测试沿用 Tools/academy.sh，最后一个参数用 fubin。顺序为 Mac、Windows、test、package。已有 Project/Assets/Resources/Fubin.txt 时无需联网重建。Tools/fubin.py 需要 Tools/region.py 的 .cache/region.json、现有 Districts、Jinjiang、Roads 和 Shapely 2.1。更新牌匾字形后运行 Tools/halltype.py，新增 UI 文本后运行 Tools/font.py。
- EastBank.cs 共用轮廓生成实体墙、外墙、屋面、探索地图与小地图，按 Districts 首点键替换旧体块。远景沿用简化楼体。Fubin.cs 负责铺地、接桥、亭子和照明。QuayStory.cs 负责舞台、鱼灯与 15 秒字幕。改变里程或偏移量时同步更新 Tools/fubin.py 的 deck 计算并重新检查水岸间距。
- 单独运行使用 `-fubin 输出目录`。FubinAudit.cs 走正常步行和同伴逻辑，移开背景车流，模拟从西岸车位过上层桥，依次体验三处座位与鱼灯故事，最后按采样路径折返。Reports/fubin/QA.md 记录范围与限制。对照页使用同目录的 before 和 fubin 截图，移走页面时一并保留。

## 世纪城路与江滩双桥

- 在根目录运行 bash Tools/academy.sh Mac peakview 和 bash Tools/academy.sh Windows peakview。用 bash Tools/academy.sh test peakview 进行 Mac 1440p 回归，再用 bash Tools/academy.sh package peakview 校验并打包。
- 已有 Project/Assets/Resources/Century.txt 可离线构建。更新时先用 Tools/region.py 准备 .cache/region.json 并保留 Jinjiang.txt，再用装有 Shapely 2 的 Python 执行 Tools/century.py。脚本检查接点与水域相交关系。CreekGuide.cs 按数组顺序和顶点连接，源线形变动后需要复查两个方向的引导。导视和界面字形分别运行 Tools/halltype.py 与 Tools/font.py。
- Century.cs 生成桥面、站立面及衔接路段。CenturyPaint.cs 在局部 z 为 6810 至 7330 的连续路段共同计算两侧内线，首尾各 20 米过渡。新增路口触发回退时要重新核对。PeakFront.cs 沿 Skyline.cs 原有楼体构建外挑阳台、门厅与玻璃，建筑拦截保留原轮廓。
- 单场景参数为 `-peakview 输出目录`。PeakAudit.cs 校验双桥内外侧、道路铺地、住宅墙体、引导与同行。对照页依赖 Reports/peakview 下的 base 和 peakview 两组图片，验证范围见同目录 QA.md。

## 交子大道银杏与书亭

- 运行 `bash Tools/academy.sh Mac ginkgo`、`bash Tools/academy.sh Windows ginkgo` 构建。运行 `bash Tools/academy.sh test ginkgo` 在 Mac 检查 14 组场景，`bash Tools/academy.sh package ginkgo` 复核日志并打包。单项启动参数为 `-ginkgo 输出目录`，分辨率为 2560×1440。
- World.cs 在布局阶段记录交子大道外侧树位和道路朝向。Ginkgo.cs 用这些位置选择树种并检查地面叶片覆盖范围。Canopy.cs 复用同一套骨架采样三个细节级别，主相机和后视镜分别剔除。DriveFoliage.Prepare 在 Ginkgo.asset 缺失时创建扇形叶簇。调整叶片算法后需要重新生成此资产。牌匾字形由 Tools/halltype.py 生成，界面字库由 Tools/font.py 生成。
- 路口让行与标线都读取 Extras.cs 的 financeZebras。过街测试分别从两侧让轿车和公交车接近南侧斑马线，先让一个人进入路口，再只留同伴，最后让两人离开。GinkgoRoom.cs 的 leafRoute 穿过两辆车之间的空隙。移动车位、路牌、路口或书亭时，同时复核停车包络和跟随角色的走位。
- 另测标线时，用同一 Mac 包运行 `-pigment "$PWD/Reports/ginkgo/joint"`，再执行 `.cache/env/bin/python Tools/pigment_check.py ginkgo`。需要 NumPy 和 2560×1440。旧版原始帧在 Reports/pigment/before，没有原始帧时只校验本次采样信号。实机截图和日志仅在本地保留。

## 万东北一路 · 视野与投影

- 用 `bash Tools/academy.sh Mac crown` 和 `bash Tools/academy.sh Windows crown` 构建，执行 `bash Tools/academy.sh test crown` 后用 `bash Tools/academy.sh package crown` 打包。运行时校验包含 16 张视角和画质截图、四档车影与车身切换、碰撞后网格修复和三轮 300 帧弯道采样。
- `-district 输出目录` 固定世界状态以比较镜头渲染。保持同一分辨率与后视开关，每次只运行一个实例。用 `-screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -endurance 120` 另测 4 倍模拟的真实行驶，检查 SOAK 和 STALL 行。切勿同时编译其他工程。道路漆测试同上，将 ginkgo 换成 crown。
- 街区批次在原有地图瓦片内按 136 米分区。Streaming 释放时须随 Batch.Rewind 一并清理。树影与树冠使用同一分枝种子。车辆投影读取当帧 MeshFilter，车损系统会更换网格，不能缓存静态 Mesh 引用。

## 本地同游、航拍与夜间驾驶

`LocalInput.cs` 维护手柄和键鼠的归属、加入大厅及单人航拍。`LocalWorld.cs` 维护每人的步行和驾驶状态、视口与渲染目标。城市只模拟一次，`World.cs` 按多个视点需要的区块并集加载。单人和双人智能画质每两秒采样一次，低于 32 FPS 降档，高于 53 FPS 升档，两次调整至少间隔六秒。单人以外的低两档分别以 78%（三、四人为 74%）和 91% 的宽高渲染场景，菜单和 HUD 保持窗口分辨率。

`LocalMenu.cs` 处理各自的菜单、地图和加入邀请。`LocalEvents.cs` 管理邀请、检查点和恢复。第 20 至 23 层分别用于四个玩家的曝光，第 24 层用于赛车与赛道，第 25 层用于自由世界角色和车辆。比赛保存原车与视角，退赛或结算时恢复并停稳。原位被占用时就近找空位。`LocalGarden.cs` 处理乐园设施和互动狗狗，`LocalCrowd.cs` 管理环境角色。

在仓库根目录构建和回放。修改游戏中文文本后先运行 `.cache/env/bin/python Tools/font.py`。两个 Unity 编辑器构建需依次执行。

```bash
export DRIVE_REPORT_ROOT="$PWD/Reports/localplay" DRIVE_BUILD_ROOT="$PWD/Builds/localplay"
mkdir -p "$DRIVE_REPORT_ROOT" "$DRIVE_BUILD_ROOT"
./Tools/unity.sh Mac
./Tools/unity.sh Windows
player="$DRIVE_BUILD_ROOT/TianfuLife.app/Contents/MacOS/TianfuLife"
for spec in 'release 1920 1080' 'releaseQ 2560 1440'; do
    read -r run width height <<< "$spec"
    "$player" -screen-fullscreen 0 -screen-width "$width" -screen-height "$height" \
      -logFile "$DRIVE_REPORT_ROOT/$run.log" -localtest "$DRIVE_REPORT_ROOT/$run"
done
"$player" -screen-fullscreen 0 -logFile "$DRIVE_REPORT_ROOT/handling.log" -handling
"$player" -screen-fullscreen 0 -logFile "$DRIVE_REPORT_ROOT/routes.log" -routes
.cache/env/bin/python Tools/localplay_check.py "$DRIVE_REPORT_ROOT"/{release,releaseQ}.log \
  --handling "$DRIVE_REPORT_ROOT/handling.log" --routes "$DRIVE_REPORT_ROOT/routes.log"
./Tools/package.sh localplay
shasum -a 256 -c "$DRIVE_REPORT_ROOT/SHA256SUMS"
```

`LocalAudit.cs` 在独立播放器中创建虚拟手柄，并通过输入事件和直接场景操作组合回放。用 `-handling`、`-audit 输出目录`、`-endurance 35` 分别单独回归车辆、城市和持续驾驶。回放期间不要同时运行其他游戏实例。设备与双平台实机验证范围见 [本地同游验证记录](Reports/localplay/QA.md)。

## 四人乐园性能回归

三、四人自动画质固定分屏渲染目标的尺寸，窗口大小变化时才重建。每两秒统计超过 20 毫秒的帧。比例超过 5% 时减少树冠细节、近景绘制范围与实时阴影距离，稳定后逐渐恢复。第 26 层给停在 B1 的轿车使用。各相机独立判断是否位于熊猫乐园附近，进入和离开阈值分别为 36 米和 42 米。只在低档的乐园步行视角使用 ParkContact 脚下阴影，其余视角按设置绘制实时阴影。

WalkMeshLods 在 Unity 导入 LinWalk、XiaoWalk 时生成两级精简索引。目标为原三角形数的 50% 和 25%。不改原始 FBX，不简化有表情形变的网格，不改近景头部。三、四人低两档用已有远景头部及第 2 级索引，离开同游时恢复环境角色的模型选择。检查头发轮廓、衣物、四肢、脚底贴合以及手动调档后的切换效果。

在仓库根目录运行下列命令。关闭占用该项目的编辑器或使用独立项目副本。两次构建和基准测试依次运行，以免编译竞争资源。不要同时跑多个游戏实例。

```bash
export DRIVE_REPORT_ROOT="$PWD/Reports/park60" DRIVE_BUILD_ROOT="$PWD/Builds/park60"
mkdir -p "$DRIVE_REPORT_ROOT" "$DRIVE_BUILD_ROOT"
./Tools/unity.sh Mac
./Tools/unity.sh Windows
player="$DRIVE_BUILD_ROOT/TianfuLife.app/Contents/MacOS/TianfuLife"
for run in six confirm confirm2; do
    "$player" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 \
        -logFile "$DRIVE_REPORT_ROOT/$run.log" -parkbench "$DRIVE_REPORT_ROOT/$run" -parkprobe
done
.cache/env/bin/python Tools/park60_check.py "$DRIVE_REPORT_ROOT"/{six,confirm,confirm2}.log
"$player" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 \
    -logFile "$DRIVE_REPORT_ROOT/local.log" -localtest "$DRIVE_REPORT_ROOT/local"
.cache/env/bin/python Tools/localplay_check.py "$DRIVE_REPORT_ROOT/local.log"
./Tools/package.sh park60
shasum -a 256 -c "$DRIVE_REPORT_ROOT/SHA256SUMS"
```

`-parkprobe` 可选，在全部计时段结束后截取设施、低档及高一档的画面。反复测量时可省略。首次入场单独计时，汇总游玩帧率使用总帧数除以各段时长之和。详见[性能复测](Reports/park60/QA.md)。

### 锦城广场的海景与道路回归

在仓库根目录运行 `.cache/env/bin/python Tools/unity_dev.py release --open --edition tide`。每次以新生成的 Reports/automation 批次为准。先检查 result.json 的状态，再查看 tide-validation.log、routes/player.log、handling/player.log 和 trips/player.log。观察 opening.png 和 game.png，另用普通启动检查实际按键。Windows 运行需在目标机器上另测。

东广场回放在同一机位拍摄晨海和两秒后的画面，对比长屏内部的像素，排除天空与行人。还需检查近景的提示、门廊、夜间亮度、车道碰撞和步行返回。只跑此区域时可用 `.cache/env/bin/python Tools/unity_dev.py verify --open --checks tide garden`。本地横向对照页在 Reports/tide/Compare.html，左侧使用改造前保留的同机位截图，右侧使用本次 garden 结果。

### 交子之环西南广场与刮擦音效

在仓库根目录运行 `.cache/env/bin/python Tools/unity_dev.py verify --open --checks halo ginkgo handling driveplus roam local tide`。在新批次的 halo 目录核对 pavilion、eveningbar、quarter、coffeemap、window、pour 和 twocups。回放从金融城车位沿人行道走到窗口，覆盖双人跟随、碰撞边界、松键、少倒、溢出、退出、计分和返回车位。另用普通启动检查 H 快速出发、E 下车、I 引导和调饮手感。

检查 driveplus/player.log 的 quiet-replay、quiet-contact 和 scrape 系列，再核对 halo/player.log 的 shop scrape。静音回放只验证播放状态，试听要用普通启动。车身擦过墙面时应短响一次，沿墙连续滑动、停车、下车和切到后台均不应留下循环声。离开后再擦碰应能重新听见。单独检查真实音量和是否有其他窗口同时播放。

单独测近景时，等其他游戏进程退出，用本批次的开发版可执行文件附加 `-screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -logFile <新目录>/player.log -halo <新目录> -ringprobe`，先创建空目录并使用绝对路径。查看两条 RINGPERF 和 HALO COMPLETE。该项是预热后按脚本推进的步行和调饮回放，常规车流暂停。行驶加载另用 `DRIVE_BUILD_ROOT="$PWD/Builds/automation/<批次>" bash Tools/endurance.sh 120 <新报告名>` 单独测量。

### 交子之环旋梯与光纹回归

用 `.cache/env/bin/python Tools/unity_dev.py verify --open --checks halo ginkgo handling driveplus roam local tide`。核对新批次 halo/player.log 的 spiral down、spiral up、spiral rail、spiral resume 和 clear-underpass。下楼测试沿每一级踏步行走，上楼测试从下层出口跟随实际 LeafDistance 返回的方向，不能替换为直接设坐标。另看 coilmap、spiral、spiralwalk、coilnight 的入口、护栏、同行者和桥下净空。

夜间在同一机位和同一游戏时间采集 silk 与 silkvisit，再推进两秒采集 silkflow。回读桥面材质的相同像素区，分别比较访客和时间变量，避免由人物或远景本身造成假阳性。检查 silklow、silk release 和 silk rebuild。用上述 -ringprobe 命令追加 RINGPERF glow，观察 720 个实际渲染帧的平均值和长帧，另核对 lit walk。回放暂停常规车流并手动推进步行，单独评估驾驶时的动态加载。
