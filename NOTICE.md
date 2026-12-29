# 天府人间 0.8.0 · 数据和素材说明

## 志学巷和乐学巷过街设施

参考[成都交警护学报道](https://www.ctdsb.net/c1716_202502/2377497.html)、[成都无障碍环境走访](https://finance.sina.com.cn/tech/roll/2024-01-30/doc-inafhxvi6863943.shtml)及[交通运输部资料](https://xxgk.mot.gov.cn/2020/jigou/glj/202006/P020240611383749761265.pdf#page=171)。警告标志与铺装使用程序几何绘制。样式和位置未经现场测绘，不能据此判断现实道路情况。

## 志学巷街景

[志学巷](https://www.openstreetmap.org/way/1010398403)与[天府六小地块](https://www.openstreetmap.org/way/1010394968)采用 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) 数据，ODbL 1.0。项目的 Roads.txt、Campus.txt 随包提供。[天府发布](https://m.thepaper.cn/newsDetail_forward_4326869)提供地址与设施信息，[校方供稿](https://www.scjyxw.com/xiaoxue/news/20220518/1000010000281149.html)提供学校名称与景观描述。校名墙字形使用 Noto Sans SC，见 OFL.txt。未将网页照片用作贴图。沿街围墙、停车点与斑马线等为推测，见 ACADEMY.md。

## 乐学巷口

[乐学巷](https://www.openstreetmap.org/way/1010398404) 和 [万东北一路](https://www.openstreetmap.org/way/1010398405) 的中心线、名称来自 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)，ODbL 1.0。路牌造型参考[成都路名牌试点报道](https://news.sina.com.cn/c/2016-05-24/doc-ifxsktvr1167101.shtml)，沿用项目的 Noto Sans SC 字形。牌位和翻译、标线、铺装和坡道为游戏推定。

## 万安住宅

© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)，由 Geofabrik 四川提取数据推算的 WanHomes.txt 与 WanWalks.txt 在安装包 MapData 中依 [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/) 提供。五块住宅用地内的楼位、楼高分配、立面、园路和亮窗均为近似。地块链接、房源资料分歧和估算方式见包内 BAYS.md。未使用房源照片作为贴图。

## 成都平原与远山

- 高程来自 [Mapzen Terrain Tiles](https://github.com/tilezen/joerd/blob/master/docs/data-sources.md) 的 Terrarium 数值瓦片。SRTM、GMTED2010 数据由美国地质调查局提供。Data courtesy of the U.S. Geological Survey. 采样、异常值修整与三角化见 Tools/peaks.py。[数据署名说明](https://github.com/tilezen/joerd/blob/master/docs/attribution.md)
- 远景地表采用 [ESA WorldCover 2021 v200](https://doi.org/10.5281/zenodo.7254221)，依 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) 使用。经裁切、重投影、重分类，转为建成区和水体覆盖比例。© ESA WorldCover project / Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium
- 远处城区 MapData/Outskirts.txt 来自 [Geofabrik 四川数据](https://download.geofabrik.de/asia/china/sichuan.html)。© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)，衍生数据库按 [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/) 提供。B 为建筑外包矩形，I 为按用地估算的补充体块。生成方法见 Tools/outskirts.py。

## 本草荟住宅及空中花园

参考[项目设计介绍](https://cd.newhouse.fang.com/2015-09-18/17416341.htm)、[小区解读](https://chengdu.anjuke.com/prop/view/S4844668024038414)及[楼层样本](https://cd.zu.anjuke.com/fangyuan/4864436589538306)。楼号落位、出入口、垂直交通及屋顶游览空间为推测或游戏创作，范围见 TERRACE.md。标牌沿用 HallType 字形及下述许可。

## 金融城与交子大道

使用现有 MapData/Districts、Footprints 和 Roads 中的建筑轮廓与道路中心线，地图来源和许可同下。双塔与花瓣楼的立面几何、冰花纹理和动态夜景由 Jiaozi、TwinLights 和 IceBloom 计算。入口牌沿用下述 HallType 字形和 OFL 许可。结构数据和估算范围详见 TWINS.md。未打包公开网页的图片、视频或实际演出素材。

## 世纪城 5 号馆

展厅构造取材及推演范围见 HALL.md。展陈、观光轨道与车体几何由程序生成。HallType 的中英文展牌字形由 Noto Sans SC（字重 650）转换为三角网格，随包提供 SIL Open Font License，见 OFL.txt。展馆平面沿用下述 Skyline 数据。

## 锦江西岸与世纪城

MapData/Skyline.txt 使用包内 Districts 和 Roads 的同一地图快照，保留原轮廓首点用于匹配。© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)，衍生数据沿用 [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/)。扇形展馆为地图轮廓的径向近似，主体几何、窗带、铺装和灯光由程序生成，建筑参考及推测范围见 SKY.md。

## 芙蓉岛公园

MapData/Furong.txt 来自下列同一四川摘录，含 1 个岛岸轮廓、2 条桥线和 18 条步行线，保留原始 way 编号。© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)，衍生数据沿用 [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/)。水面沿用 Jinjiang 数据。岛上建筑外观、植被及夜间照明由程序生成，公开报道及模拟范围见 ISLE.md。

## 本草荟中庭

公开房源描述用于核对凉亭、儿童游戏区与座位的设施类型，链接见 SPROUT.md。熊猫滑梯、路径、灯具、室外设施和胶粒地面纹理由程序生成，均为游戏设计。

## 万安站路口

定安路与锦翰路沿用随包路网。路缘、盲道砖、标线、灯具、花坛及长椅由项目程序生成。路口形状参考路网数据，信号配时、绿化和休憩设施为模拟设计，公开参考资料见本版 CROSSING.md。

## 道路、轨道与建筑

© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) · [Open Database License 1.0](https://opendatacommons.org/licenses/odbl/1-0/)。使用 [Geofabrik 四川摘录](https://download.geofabrik.de/asia/china/sichuan.html)，输入文件的复制时间戳为 2026-12-18T21:21:19Z。

衍生数据库 Roads.txt、Districts.txt、Footprints.txt、Rails.txt、Urban.txt、Lakeside.txt、Campus.txt、BookWalk.txt 与 Parking.txt 随版本提供，沿用 ODbL 1.0。源工程在 Project/Assets/Resources 下提供文本，分发包在 MapData 下提供相同文本。道路按公开折线切分，保留部分道路类型、方向、名称和来源编号。785 处建筑沿公开多边形建墙，其他建筑以最长边估算体块或根据用地推测，部分水体按原始面三角化显示。轨道选用公开线段并将站点投影到线路上。停车点包含设施节点、入口和部分停车区域边界的代表点。道路宽度、楼层缺失值、轨道高程、停车位与最终接驳均为游戏估计。

街景增量数据 Hexu.txt、Jinjiang.txt 和 GlobalCentre.txt 随对应版本附在 MapData，沿用 ODbL 1.0。环球中心主体与前场依据 [OSM 关系 9109042](https://www.openstreetmap.org/relation/9109042) 及附近的停车区、绿地和步道。立面、屋面和园林为近似重建，资料说明见 GARDEN.md。东立面参考[同济大学刊载的工程介绍](https://ricem.tongji.edu.cn/65/13/c25184a222483/page.htm)、[正面](https://commons.wikimedia.org/wiki/File:New_Century_Global_Center.jpg)与[斜向](https://commons.wikimedia.org/wiki/File:Global_center_-_panoramio.jpg)实景照片。照片仅用作建模参考，未随游戏分发。广场动态海景为原创。

本草荟门廊的格栅、读卡设备、铺装和万安候车亭均为模拟布景，未实测。本草荟地块来自 OSM way 1010394964，相邻地块参考蔚然集、春风里及其 B 区、翠薇谷。门牌采用[公开楼盘页](https://mfang.58.com/cd/xinfang/xq102024259/huxingtu/)与[小区资料](https://m.haofangdp.com/SecondhouseCommunityDetail?hid=71313127)所列的万东北一路 66 号作为设计参考。入口字墙、候车亭、信号灯、小区楼栋、外观、车库 B1、A13 车位、出入口、坡度、绿化、工地及任务地点均为推测或创作。项目不提供现实导航或建筑测量依据。

Urban.txt 的 I 行为按用地范围、道路和已知建筑排除区生成的 8,283 个推测楼体，行末保留来源地块编号。W 行为 3,631 个水面三角形。模型高度、推测建筑位置、进口信号时序和中和站站台结构均未经过现场验证。

### 0.8.0 的资料边界

[Lakeside 的兴隆湖轮廓](https://www.openstreetmap.org/relation/6959413)拼接 3 段外环与 12 个内环，局部边界经过拓扑修补、简化和裁切。鹿溪河河道取 OSM way 218576473、503103317、1056587166，宽度按 24 米估算。[生态护岸与滨水绿道资料](https://www.nbd.com.cn/articles/2026-05-19/4398555.html)仅作景观参考。西北岸步道、护栏、岸草密度与过河路段为游戏推测，水面为平面，未模拟水深、水流和完整桥梁。

- [天府发布的定安路报道](https://m.thepaper.cn/newsDetail_forward_18073142)给出约 1600 米、30 米路基和双向六车道。按[东西方向](https://www.openstreetmap.org/way/816296030)和[反向车道](https://www.openstreetmap.org/way/816296029)两组中心线重绘万安附近约 1.6 公里，单向三条 3.25 米车道，向各自外侧移 0.66 米以缓解中心线间距过窄。宽度、路缘、分隔、箭头和信号仍为估算，未把 30 米全部用作路面。锦翰路三车道取自 [OSM 道路属性](https://www.openstreetmap.org/way/203311525)。
- [天府发布开校资料](https://m.thepaper.cn/newsDetail_forward_4326869)记载天府六小建筑面积 21123 平方米，有图书馆和室内篮球馆。[校园介绍](https://www.scjyxw.com/xiaoxue/news/20220518/1000010000281149.html)描述错落的教学楼和林荫路。游戏以[公开地块](https://www.openstreetmap.org/way/1010394968)替换该地块原先的四个通用楼体，五个推测体块按层面积共 21112 平方米。公开地块投影约 23858 平方米，与报道的 49.8 亩有差异，未按报道扩大地界。楼位、分层、立面、跑道、围墙与绿化均为推测。游戏不含校舍内部或真实出入设施。

- 兴隆湖中信书店参考[慕达建筑建成项目](https://www.gooood.cn/chengdu-xinglong-lake-citic-bookstore-china-by-muda-architects.htm)的约 12 × 40 米平面与玻璃、金属屋面，[公开报道](https://m.thepaper.cn/newsDetail_forward_27159593)的约 3 至 16 米高度，以及[竞赛方案](https://www.archdaily.com/zh/900530/mu-da-jian-zhu-muda-architectsying-de-xing-long-hu-shu-dian-she-ji-jing-sai-huo-cheng-cheng-du-zui-mei-shu-dian)的次高角。用 [OSM 建筑轮廓](https://www.openstreetmap.org/way/1052591117)定位。屋面曲率、次高角、铺装、树木、室内陈设和停车位置均为游戏估计，未还原水下空间。
- BookWalk.txt 由 Tools/bookstore.py 从同一四川摘录提取 9 条 way，编号 692982096、1322825317 至 1322825320、1322825323、1322825328、1322825332、1322825333。保留[步道](https://www.openstreetmap.org/way/1322825317)和[栈道](https://www.openstreetmap.org/way/1322825323)折线，将[广场](https://www.openstreetmap.org/way/1322825318)三角化。宽度、标高与护栏为估算。

### 0.7.0 的资料边界

- [本草荟房源说明](https://cd.zu.anjuke.com/fangyuan/4864436589538306)列出 F1 至 F5 和 G1 至 G2 共 7 栋，并出现 32 层房源。[三利麓山城项目资料](https://m.fang.com/xf/cd/3211089316/housedetail.html)为高层层数提供项目级参考。两者均不能确认各栋实际高度。游戏在[公开地块](https://www.openstreetmap.org/way/1010394964)内推测排列、朝向、31 至 32 层的分配、门厅、外墙与步道。
- [万安站出入口资料](https://metroman.cc/cities/chengdu/stations/wan-an/guide)提供 6 号线站名、A、B1、B2、C1、C2、D 口及锦翰路、定安路信息。[成都轨道交通 6 号线三期工程资料](https://www.chengdurail.com/__local/A/B3/F3/FA3C48AB196B725331D2F193FA8_528D8670_397BB26.pdf?e=.pdf#page=24)提供规划路口及车站总平图。以 OSM 节点 6203289669、[万安站节点](https://www.openstreetmap.org/node/8242765682) 和周边路网定街区，入口位置、顶棚、灯带、标识、台阶均为示意。街角候车亭与地铁入口分开建模。
- 万安站 B1 参照上述建设资料与[车站公开条目](https://bkso.baidu.com/item/%E4%B8%87%E5%AE%89%E7%AB%99/53951297?fromModule=lemma_inlink)的车站长 233 米、标准段宽 21.10 米及西侧中部付费、两端与东侧非付费的分区。将车站外包尺寸用于游戏站厅，早期规划总图与现状出口数量有差别，六个口按出入口指南设置。站厅标高、楼梯衔接、柱网、设备、饰面和照明为游戏推定。山水墙为程序绘制，标识用工程内 Noto Sans SC 生成。
- [万安站服务设施](https://metroman.cc/cities/chengdu/stations/wan-an/guide)与[站内设施表](https://bkso.baidu.com/item/%E4%B8%87%E5%AE%89%E7%AB%99/53951297?fromModule=lemma_inlink)用于确认 A、C 口附近各有一部站外无障碍电梯。游戏将南端电梯放在 C1 侧，候梯区、盲道走向、轿厢、灯光和运行参数均为推定。未测量井道轴线，封闭运行段用独立空间连接两层。
- Footprints.txt 是 Districts.txt 的行索引、外环方向和屋面三角形顶点索引，由 Tools/footprints.py 生成。选择近场或有名称且不与道路缓冲带冲突的有效建筑轮廓。建筑材质、分窗和未标注层数为推测。没有拷贝房源图片或地图瓦片。

## 天空和材质

[Poly Haven 许可说明](https://polyhaven.com/license) · CC0。采用 [Kloofendal 48d Partly Cloudy Pure Sky](https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky)、[Aerial Asphalt 01](https://polyhaven.com/a/aerial_asphalt_01)、[Concrete Floor 02](https://polyhaven.com/a/concrete_floor_02) 与 [Grass Path 2](https://polyhaven.com/a/grass_path_2)。天空是光照与云层参考，没有成都的实拍地标。

本轮的皮肤微法线、按面部区域分配的光滑度遮罩、皮革颗粒和木纹使用本地程序生成。建筑分格、橱窗、树木、花池、减速带、晴天与雨后光影由程序建模或调节。湿地抓地系数和轮端受力响应均为游戏参数，未做现场材质或天气采集。

## 角色与模型

模型依据用户提供的人物照片、男孩视频及车内参考，在 Blender 本地生成。人物代号 Lin、Xiao 仅用于文件命名。原始照片和视频不随包提供。模型、烘焙脸部材质和截图仍有可辨认的个人形象，包含儿童，仅供本地私人测试。未获得人物或车辆品牌的公开发行许可。

主车由项目在 Blender 中建模，造型参考[公开车辆图片](https://www.autohome.com.cn/4856#pvareaid=3311273)，车辆尺寸参考[公开配置资料](https://car.autohome.com.cn/config/spec/76725.html)。未随工程分发参考照片。车身、轮毂、方向盘、展示牌和仪表均不显示品牌或型号。车辆以三档游戏网格提供，轴距 2.779 m，滚动半径 0.36425 m。驾驶参数与碰撞响应为游戏模拟。

界面字体由 [Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc) 生成字符子集，授权文件见 OFL.txt。车辆与警报音效由程序合成。

## 万东北一路社区商铺

[本草荟房源中的小区解读](https://chengdu.anjuke.com/prop/view/S3025242119757824)提到周边四类商店和服务设施。[三利麓山城走访](https://www.sohu.com/a/778683438_557202)描述了片区商业配套。游戏中小满生鲜、邻里诊所、青禾理发和爪印宠物为虚构场景，门店名称、位置、标价及装潢均由项目自行设计。沿[万东北一路](https://www.openstreetmap.org/way/1010398405)估算落位。街道数据 © OpenStreetMap 贡献者，许可见上文。MapData/Market.txt 记录店内物件相对模型原点的碰撞尺寸。


### 双人出游版增量

MapData/TrafficSignals.txt 使用上述四川 OpenStreetMap 摘录（© OpenStreetMap contributors，ODbL 1.0）。Tools/traffic_signals.py 保留信号节点编号和进路坐标。路口分组、灯杆位置、停止线与配时为游戏模拟。

MapData/RoadRules.txt 与 Roads.txt 对应，采用上述 OpenStreetMap 数据与 ODbL 1.0 许可，含道路编号、限速值、来源标志和车道数。标志为 0 的限速由游戏按道路类别赋值。植被和树池参考资料见包内 ARBOR.md，未嵌入网页照片。


### 兴隆湖书店室内

公共空间设计资料见 [ArchDaily](https://www.archdaily.com/zh/971351/cheng-du-xing-long-hu-zhong-xin-shu-dian-mu-da-jian-zhu)、[有方](https://www.archiposition.com/items/20211105035108)和[谷德设计网](https://www.gooood.cn/chengdu-xinglong-lake-citic-bookstore-china-by-muda-architects.htm)。书店场景使用自建几何和程序生成的地面、水下纹理，未打包项目摄影或设计图。建筑轮廓与步道沿用上述 OSM 许可，重建范围和估算项见 FOLIO.md。

江滩公园近岸环境与白鹭行为参考[成都公园城市报道](https://news.sina.com.cn/c/2020-01-16/doc-iihnzahk4402711.shtml)。岸线沿用 Jinjiang.txt 的 OSM 数据。步道布置、石滩、植物、坐凳与鸟类动画为本项目程序生成，范围见 REED.md。

## 锦江东岸与府滨北路

[府滨北路](https://www.openstreetmap.org/way/243150586)、[怡丰花园](https://www.openstreetmap.org/way/484509731)、[府河小区](https://www.openstreetmap.org/way/1065034161)的平面数据来自 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)。随包的 MapData/Fubin.txt 包含处理后的几何与场景参数，衍生数据库按 [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/) 提供。滨水改造构想参考[中和街巷报道](https://www.thepaper.cn/newsDetail_forward_16423669)与[街区设计介绍](https://www.sohu.com/a/451991899_120214231)。舞台、廊亭及故事为游戏设计，未使用报道中的图片。牌匾字形沿用项目字体，见 OFL.txt。

## 世纪城路与江滩双桥

随包 MapData/Century.txt 的公园步道和桥梁线形来自 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)，衍生数据库按 [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/) 提供。Link 行为游戏补充连接段，编号 0。世纪峰景的立面设计参考 [CREDAWARD](https://www.credaward.com/project/longfor-peak-view-chengdu/)和[金盘奖](https://award.kinpan.com/webvotedetails/index/20170629142504906250041433a69a1)。立面、桥面、植被和导视为程序建模，未打包项目摄影，导视字形沿用 Noto Sans SC，许可见 OFL.txt。

## 交子大道与银杏书亭

道路沿用 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) 数据，许可见 [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/)。街道空间参考[川观新闻](https://cbgc.scol.com.cn/news/1890917?activeId=scol)，银杏树阵参考[成都极美小分队的交子大道图集](https://static.cdsb.com/micropub/Articles/202511/c2eed19d0004c8cb987f93b07d0f87bf.html)，书亭灵感来自[微成都的朵云书院报道](https://m.thepaper.cn/newsDetail_forward_14719189)。游戏使用程序生成的模型和叶片，未将报道照片用作贴图。

## 本草荟、万安与锦江沿岸的环境细节

本草荟的建筑组团和阳台参考[小区公开资料](https://chengdu.anjuke.com/prop/view/S4844668024038414)与[宏福樘设计案例](https://cdhftzs.com/case_detail/612.html)。街道和绿植参考[夔州大道公交接驳报道](https://m.thepaper.cn/newsDetail_forward_27103255)与[天府新区公园景观介绍](https://www.sohu.com/a/361754313_100046244)。五岔子大桥和绿道参考[桥梁空间报道](https://m.thepaper.cn/newsDetail_forward_5437453)与[江滩公园介绍](https://www.nbd.com.cn/articles/2020-04-30/1430210.html)。模型为程序化绘制，门楼、站台、植物和材料等细部存在推测。无转载网页图像。
