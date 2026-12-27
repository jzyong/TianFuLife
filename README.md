# 天府人间 · TianfuLife

*天府之国，烟火人间。*

在四川成都开车、散步，和旅伴一起探索街巷。从本草荟地库出发，到乐学巷看沿街商铺，沿锦江绿道走上五岔子大桥，也可以去兴隆湖书店坐一坐。

这是 Unity HDRP 离线生活模拟原型。两位虚构旅伴由程序生成。白色 SUV 配有三档精度模型、独立车轮和可交互座舱。地图、场景、字体和材质已随工程提供。

## 启动

1. 用 Unity Hub 安装 Unity **6000.6.7f1**。构建时需安装相应的桌面平台模块。
2. 添加仓库下的 `Project` 目录。首次打开时需联网还原 Packages，等待资源导入完成。
3. 打开 `Assets/Scenes/Chengdu.unity`，点击 Play。开场约 3 秒后自动进入游戏，按键可跳过。

## 第一段行程

- **H** 快速出发，**M** 选择目的地。**Y** 打开探索地图，拖动平移，滚轮缩放，左键标点，右键清除。选择「开始导航」自己开车，或选「自动驾驶」。
- **WASD** 驾驶，空格制动，**Tab** 切换托管，**C** 换视角，**B** 后视，**O** 环绕看车，**R** 修复复位。逗号、句号和斜杠控制左右转向灯及双闪。
- 停稳按 **E** 一起下车，**WASD** 行走，**Shift** 快走，**T** 换人带队。步行按 **M** 查看原路回车指引，到车门旁按 **E** 上车。
- **V** 车库，**F** 切换模式，**K** 天气，**G** 画质，**Esc** 菜单。

游玩指南见 [自由探索](Reports/roam/ROAM.md)、[锦江绿道](Reports/roam/RIVERS.md) 和 [双人散步](Reports/roam/STROLL.md)。道路、建筑和车损使用近似模拟，游戏地图仅供游玩。

## 在 macOS 上构建与验证

在仓库根目录执行以下命令。可用环境变量 `UNITY_EDITOR` 指定 Unity 可执行文件。

```bash
bash Tools/unity.sh Mac
bash Tools/unity.sh Windows
bash Tools/test.sh
bash Tools/package.sh
python3 Tools/check.py --logs --packages
```

macOS 程序为 `Builds/TianfuLife.app`，Windows 程序为 `Builds/Windows/TianfuLife.exe`。自动回归使用 macOS 图形会话。打包脚本需要两个构建，生成带地图数据、许可和指南的 ZIP。构建产物、日志、截图和 Unity 缓存均留在本机。

提交前可运行 `python3 Tools/check.py` 检查 Git 暂存区中的工程文件。修改中文文案时，可安装 fonttools，将 Noto Sans SC 可变字体放在 `.cache/Noto.ttf`，从仓库根目录运行 `python3 Tools/font.py` 重新生成字形子集。

## 许可与来源

项目代码见 [MIT 许可](LICENSE)。地图数据 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)，衍生数据库按 ODbL 1.0 提供。字体遵循 [SIL OFL](OFL.txt)。地形、天空与其他素材的来源及条款详见 [NOTICE.md](NOTICE.md)。
