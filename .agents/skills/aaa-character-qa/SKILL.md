---
name: aaa-character-qa
description: 对 Blender 角色做交付前质量检查或回归验收，覆盖多角度轮廓、解剖、穿模、表情、骨架、蒙皮与 Unity 动作。包含 TianfuLife 坐姿和步行角色源文件的只读检查脚本，可分别核查 Lin、Xiao、LinWalk、XiaoWalk。
---

# 角色质量验收

按委托范围区分静态源文件、导出回读和运行时画面。只要求检查时保留原件，修改建议与实测结果分开。使用本地对照图，私有肖像、贴图和网格留在本地。

## TianfuLife 源文件

从项目根目录运行 [结构检查脚本](scripts/check_tianfulife.py)。它使用相邻的 `blender-core` 启动独立后台进程，读取磁盘上的活动场景，不会保存文件。检查打开但未保存的场景时可在 Blender 中导入 `runpy`，通过 `check = runpy.run_path(脚本绝对路径)["run"]` 取得函数，按实际姿态调用 `check("seat")` 或 `check("walk")`。

```bash
python3 .agents/skills/blender-core/scripts/run_in_blender.py --blend ArtSource/Lin.blend --require-pass .agents/skills/aaa-character-qa/scripts/check_tianfulife.py
```

- 对 `Lin`、`Xiao`、`LinWalk`、`XiaoWalk` 按任务范围分别执行。副本改名后在命令最后加 `-- --variant seat` 或 `-- --variant walk`。普通角色或 FBX 回读模型使用下方通用检查，避免误套 TianfuLife 源文件规则。
- `ok` 仅表示执行成功，`pass` 仅覆盖脚本列出的结构项。退出码 3 表示运行器要求通过但检查失败。记录具体 `errors`。脚本检查校准空物体、骨骼层级、蒙皮修改器、预期组权重与膝部混合，区分坐姿小腿与步行鞋。
- 脸部检查依照 `Tools/art.py` 的 UV 层和图集内部采样数，另查相对形态键、位移、左右视线方向。`moving` 为局部位移超过 1e-7 的顶点数，`max_local` 为网格局部单位的最大位移。若更改拓扑或 LOD，核对导出约定再解释采样数。两套姿态可比较同一人物的表情统计值，数值一致无法证明外观相同。
- 若项目已更改生成器、控制轴或命名，先核对 `Tools/art.py` 与 `Project/Assets/Scripts/Expression.cs`。误报应单列，勿为通过固定阈值改坏合法资产。

## 按交付目标选择检查

| 环节 | 观察和证据 |
|---|---|
| 建模与拓扑 | 记录版本、对象和比例。正面、侧面、背面与斜侧灰模看剪影、重心、肩髋和耳颈衔接。线框检查口眼与弯曲处布线。几何问题可用 `blender-asset-qa` 的 `qa_check` 复核，分清独立发片、服装开口与意外破洞 |
| 皮肤与眼睛 | 同镜头固定曝光比较底色、法线、最终材质和游戏尺寸。观察眼睑接触、嘴角、发际线、颈部接缝和高光。半闭、全闭、左右看、微笑叠加侧视均需看斜侧面 |
| 动作与穿插 | 先扫关键姿势再细查相邻帧。记录首个异常帧、部件对、方向与可见距离。碰撞候选需用剖面或近景确认，排除正常衣料接触。坐姿查掌指、转向、座椅与大腿，步行查膝盖、鞋底、脚滑与摆臂 |
| 导出与实机 | 干净场景回读导出件，比对比例、轴、骨骼、UV、材质槽与形态位移。Unity 中看实际网格、贴图和 BlendShape 绑定。TianfuLife 对照 `Audit.cs` 的角色截图与 `ShoeCheck`，检查驾驶、乘客特写和步行。指定目标平台和镜头后再判定 LOD、三角形与纹理预算 |

报告按影响排序，给出资产与复现条件、观察证据、影响、建议和复测方式。标出通过、失败、未测及原因。未看实机或动态画面时，保留对应的未测项。
