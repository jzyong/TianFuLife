# 本草荟 · 在成都看雪山

## 从 B1 上楼

1. 在默认车位按 **E**，两人一起下车。从其他区域可先在车内用 **H** 选本草荟 B1，选择出生点会重置行程。
2. 按 **N** 开启西望路线，跟着左下角的箭头上坡，沿步道走约 146 米到 F3 门厅。WASD 行走，Shift 小跑，T 切换控制的角色。**L** 是另一条去 F2 空中花园的路线。
3. 在电梯口等同伴跟上，按 **E** 乘梯。到顶层走到西侧栏杆前，按住 **V**，移动鼠标找 **285° 至 301°** 附近的山脊。视野被树挡住时，松开 V 换个站位。先用低倍找到天际线，再用滚轮放大到 16 倍。轻微上仰就能看见雪线。
4. 按 **K** 切换天气和时段。晴天可看叠嶂，斜阳时山顶变暖，雨天能见度降低。朝东约 90° 可找龙泉山，G1 楼顶也有东望视野。**P** 可隐藏或恢复界面。
5. 松开 V 恢复原视角。走回电梯口按 **E** 下楼，原来的 N 引导改指回程。沿箭头回到车旁按 **E** 上车。按 N 可关闭该引导。

户外步行时也能用望远镜。观察时角色停步，地下车库、乘梯和驾车时不能使用。若按住 V 没有反应，先关闭菜单并确认窗口在前台。

## 哪些景物可以对照

[四川在线的成都晚霞记录](https://sichuan.scol.com.cn/ggxw/202503/82932127.html)和[龙泉驿的区域介绍](https://www.thepaper.cn/newsDetail_forward_18235197)用于确定观察方向和光色。玩家能否看到远山还受所在楼栋、树木和天气影响。楼号、屋顶、积雪分布、日照和空气透明度均为模拟，无法据此判断特定住宅的实际景观。

山体采用公开高程数据，在与游戏道路相同的局部坐标中构网。远处楼群由建筑轮廓和按用地补齐的体块组成，窗格、楼高和颜色有估算。远景层不扩展可行驶或可步行边界。地图不需要联网。

## 成都平原与远山

- 高程来自 [Mapzen Terrain Tiles](https://github.com/tilezen/joerd/blob/master/docs/data-sources.md) 的 Terrarium 数值瓦片。SRTM、GMTED2010 数据由美国地质调查局提供。Data courtesy of the U.S. Geological Survey. 采样、异常值修整与三角化见 Tools/peaks.py。[数据署名说明](https://github.com/tilezen/joerd/blob/master/docs/attribution.md)
- 远景地表采用 [ESA WorldCover 2021 v200](https://doi.org/10.5281/zenodo.7254221)，依 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) 使用。经裁切、重投影、重分类，转为建成区和水体覆盖比例。© ESA WorldCover project / Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium
- 远处城区 MapData/Outskirts.txt 来自 [Geofabrik 四川数据](https://download.geofabrik.de/asia/china/sichuan.html)。© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)，衍生数据库按 [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/) 提供。B 为建筑外包矩形，I 为按用地估算的补充体块。生成方法见 Tools/outskirts.py。
