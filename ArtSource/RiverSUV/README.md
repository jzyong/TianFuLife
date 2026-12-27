# 白色 SUV

车身长 4,602 mm，不含后视镜宽约 1,881 mm，高 1,638 mm。轴距 2,779 mm，四轮滚动半径为 364.25 mm。尺寸和局部轴心见 [measurements.json](measurements.json)。

前后格栅和尾门、四个轮心、方向盘、展示牌和仪表不含车标或型号。保留轮胎规格、挡位、温度与速度显示。三档网格分别为 436,688、174,909 和 94,910 个三角面。

## 重新生成

正常构建直接使用仓库中的 Unity 资源。若修改建模脚本，请在工程根目录依次执行下列命令。第一步会覆盖当前 Blender 工程和 GLB，手工编辑过的文件请先备份。

```bash
bash ArtSource/RiverSUV/rebuild.sh
python3 Tools/suv.py
python3 Tools/suv.py --check
```

建模使用 Blender 5.3，脚本默认读取 macOS 应用路径，也可用 BLENDER 环境变量指定。简化使用 npm 调用 gltfpack 1.3.0，转换和校验需要 NumPy。Unity 导入器将每档网格分成 21 个渲染部件，用独立枢轴控制车轮、卡钳、方向盘和灯组。
