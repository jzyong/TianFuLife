# 成都驾驶模拟 0.6.0 · 数据和素材说明

## 道路、轨道与建筑

© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) · [Open Database License 1.0](https://opendatacommons.org/licenses/odbl/1-0/)。使用 [Geofabrik 四川摘录](https://download.geofabrik.de/asia/china/sichuan.html)，输入文件的复制时间戳为 2026-12-18T21:21:19Z。

衍生数据库 Roads.txt、Districts.txt、Rails.txt、Urban.txt 与 Parking.txt 随版本提供，沿用 ODbL 1.0。源工程在 Project/Assets/Resources 下提供文本，分发包在 MapData 下提供相同文本。道路按公开折线切分，保留部分道路类型、方向、名称和来源编号。建筑轮廓按最长边生成体块，部分水体按原始面三角化显示。轨道选用公开线段并将站点投影到线路上。停车点包含设施节点、入口和部分停车区域边界的代表点。道路宽度、楼层缺失值、轨道高程、停车位与最终接驳均为游戏估计。

本草荟门廊的格栅、读卡设备、铺装和万安候车亭均为模拟布景，未实测。本草荟地块来自 OSM way 1010394964，相邻地块参考蔚然集、春风里及其 B 区、翠薇谷。门牌采用[公开楼盘页](https://mfang.58.com/cd/xinfang/xq102024259/huxingtu/)与[小区资料](https://m.haofangdp.com/SecondhouseCommunityDetail?hid=71313127)所列的万东北一路 66 号作为设计参考。入口字墙、候车亭、信号灯、小区楼栋、外观、车库 B1、A13 车位、出入口、坡度、绿化、工地及任务地点均为推测或创作。项目不提供现实导航或建筑测量依据。

Urban.txt 的 I 行为按用地范围、道路和已知建筑排除区生成的 8,283 个推测楼体，行末保留来源地块编号。W 行为 3,631 个水面三角形。模型高度、推测建筑位置、进口信号时序和中和站站台结构均未经过现场验证。

## 天空和材质

[Poly Haven 许可说明](https://polyhaven.com/license) · CC0。采用 [Kloofendal 48d Partly Cloudy Pure Sky](https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky)、[Aerial Asphalt 01](https://polyhaven.com/a/aerial_asphalt_01)、[Concrete Floor 02](https://polyhaven.com/a/concrete_floor_02) 与 [Grass Path 2](https://polyhaven.com/a/grass_path_2)。天空是光照与云层参考，没有成都的实拍地标。

本轮的皮肤微法线、按面部区域分配的光滑度遮罩、皮革颗粒和木纹使用本地程序生成。建筑分格、橱窗、树木、花池、减速带、晴天与雨后光影由程序建模或调节。湿地抓地系数和轮端受力响应均为游戏参数，未做现场材质或天气采集。

## 角色与模型

模型依据用户提供的人物照片及车内参考，在 Blender 本地生成。人物代号 Lin、Xiao 仅用于文件命名。原始照片不随包提供。模型、烘焙脸部材质和截图仍有可辨认的个人形象，包含儿童，仅供本地私人测试。未获得人物或车辆品牌的公开发行许可。

主车按 [2020 年款参数资料](https://www.baiche.com.cn/car/configure/43424) 和 [SUV 车型资料](https://www.cadillac.com.cn/pdf/xt4_202106.pdf#page=24) 参考比例自主建模。后者为跨年款参考。游戏以 2020 款 28T 两驱技术型作计算基线，整备质量 1,642 kg，轴距 2.779 m，峰值扭矩 350 N·m。两位乘员合计按 75 kg 估算。挡位齿比、轮胎抓地、制动、阻尼、重心、灯光和内饰细节是游戏调校值，未经实车采集。

界面字体由 [Noto Sans SC](https://github.com/google/fonts/tree/main/ofl/notosanssc) 生成字符子集，授权文件见 OFL.txt。车辆与警报音效由程序合成。
