# 锦江东岸实机验证

Unity 6000.6.7f1，Mac 独立播放器 2560 × 1440。Windows 仅交叉构建。两份发布包通过解压检查和 [SHA-256 校验](SHA256SUMS)，Mac 通过 codesign 验签。操作与来源见 [FUBIN.md](FUBIN.md)。

## 画面与步行

- [八组同机位对比](Compare.html)使用前后两次播放器截图。[街道](fubin/lane.png)、[观景亭](fubin/shelter.png)、[座椅视角](fubin/seated.png)、[鱼灯夜景](fubin/theatre.png)和[故事](fubin/story.png)可直接放大查看。
- [东岸日志](fubin/player.log)记录 92 处楼体外墙边缘的 15,671 次采样。步行、车辆碰撞都能拦截，采样未触及游戏车道。这里只检查轮廓，未逐个测试突出阳台和空调。步道里程 10 至 460 米，每半米检查中线与左右各 1.22 米，2,703 个位置均可站立，避开车道和水面。[几何检查](geometry.log)核对新增的 38 根灯杆中心、三个观景平台和舞台基座，距水面边界最少分别为 14.79、7.65 和 14.39 米。
- 西岸停车点到东岸步道再回到车边，模拟行走累计约 2,004.9 米，含绕行和进出亭子的路程。两位角色的最大空间间距 1.31 米。三次同坐、切换、起身，舞台故事自然结束、主动关闭和走开取消均成功。测试移开背景车流，使用脚本输入步行方向并调用交互函数，回程引导开启后按测试坐标返回。主桥两侧须绕过护栏和坡脚，入座须走到椅子正面。
- 从住宅外上空的 houses 机位预热 15 帧，随后横移采样 90 帧。画质索引 2 下[旧版](before/player.log)与[新版](fubin/player.log)均约 59.99 FPS。短测不能代表持续驾驶、后台流送或 Windows 表现。

## 迭代回归

[自动检查](verified.log)覆盖 11 个场景。[行程](trips/player.log)确认 13 个出生点的上下车及同伴、地图剩余距离、万东北一路超速提示、五类交通车辆、天府大道北段相邻车道被占时等待及让空后的超车归道。[操控](handling/player.log)的万安路线顺利泊车，急刹计数 0。[校园](academy/player.log)检查了两处过街点、两种车长、双向停车与重新起步。另有[江滩](reed/player.log)、[主桥与下层](river/player.log)、[双塔](twins/player.log)、[街区](district/player.log)、[步行](roam/player.log)、[接管与恢复](driveplus/player.log)和[购物](orchard/player.log)。
