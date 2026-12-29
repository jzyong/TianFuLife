# 天府人间 · 万安站双人穿行

[Mac 开发包](../../Builds/automation/20261229-000917-437894/TianfuLife.app) · [本轮检查](../automation/20261229-000917-437894/result.json) · [站厅实机图](../automation/20261229-000917-437894/concourse/atrium.png) · [行走回放日志](../automation/20261229-000917-437894/concourse/player.log)

## 声音

此前持续刮擦时，旧版循环音源会因接触不断更新而一直出声。当前版本使用 0.20 秒原始短采样，播放速度随滑动变化。一次连续接触只触发一声，至少连续 0.32 秒没有达到刮擦条件后才能重新触发。低速停车会停播。车身撞击和碎玻璃音效单独限频。

[声音测试](../automation/20261229-000917-437894/driveplus/player.log)检查了无冲量时静音、单次短音自行结束、持续刮擦不连响、脱离再接触和停车停止。进站时会清除车身接触音并停止输出发动机和警笛声。站厅内街面碰撞音增益为零，回到车内后重新检查同位置增益。这些测试检查 Unity 音源状态及计算值，未录制当时的系统音频。

## 从 D 口进站

1. 按 H 选万安，或导航到万安并停车。按 E 双人下车，绕过车头走上 [D 口平台](../automation/20261229-000917-437894/concourse/entry.png)，看到进站提示再按 E。
2. 按 M 展开[出口示意图](../automation/20261229-000917-437894/concourse/hall.png)，J 轮换目标，跟随箭头和估算距离走。T 换领队，C 换视角。中部沿东侧盲道南北通行，西侧中段为付费区。
3. 走到[出站梯口](../automation/20261229-000917-437894/concourse/transfer.png)按 E，两人回到该口的地面。跨出口会在新的地面位置重记足迹。选 D 口可回停车位，靠近车门按 E。

[成都轨道交通建设资料](https://www.chengdurail.com/__local/A/B3/F3/FA3C48AB196B725331D2F193FA8_528D8670_397BB26.pdf?e=.pdf#page=24)与[车站条目](https://bkso.baidu.com/item/%E4%B8%87%E5%AE%89%E7%AB%99/53951297?fromModule=lemma_inlink)用于核对车站长度、标准段宽度及大致分区。游戏用 233 米 × 21.1 米作为站厅近似外包尺寸。按[出口指南](https://metroman.cc/cities/chengdu/stations/wan-an/guide)接入 A、B1、B2、C1、C2、D。站厅深度、设备、楼梯、饰面、柱距和灯带按游戏体验推定。[售票机](../automation/20261229-000917-437894/concourse/mezzanine.png)和闸机仅为陈设。楼梯以按键切换层级，未接入站台与列车。

## 验证

Mac 独立包的站厅回放为 1920 × 1080。游戏内从停车位起步，经 D 口进入，途中切换领队和视角，写入并加载[独立测试存档](../automation/20261229-000917-437894/concourse/station-test.json)。随后依次到达 B1、B2、C1、C2、A、D，各口检查进出落点与碰撞，最后回车。脚本累计步行 565.7 米，未推进街面交通。实际按键与回放调用分开验证。

[分帧加载数据](../automation/20261229-000917-437894/concourse/player.log)记录了 18 次预加载调用，单次最高 3.80 毫秒，预加载后首次进站调用 0.66 毫秒。这个数值不含该帧的渲染及显卡开销。近距离步行时分帧创建站厅，进入时若仍有剩余工作会同步完成。直接恢复站内存档也要同步创建。离站后模型留在内存并停用，照明随之停用。

在仓库根目录可运行以下命令复测。

```bash
.cache/env/bin/python Tools/unity_dev.py verify --open --checks concourse driveplus handling roam local routes cruisecheck
```

本批次七组独立检查全部通过，包含站厅、驾驶与声音、操控碰撞、街头步行、本地同游、11 条目的地路线，以及[巡航恢复](../automation/20261229-000917-437894/cruisecheck/reload.log)。另有 18 项工具测试通过，git diff --check 无错误。[普通开场](keys/tagline.png)与[驾驶界面](keys/drive.png)已用主工程 Play Mode 截图检查。桌面控制辅助进程无法启动，未能实按 H 确认开场跳转。未做 Windows 实机和 1440p 持续性能测试。
