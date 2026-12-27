---
name: tianfulife-unity
description: 在 TianfuLife 仓库中用 Unity Pipeline 编译 C#、检查 Console 和 Play Mode、捕获游戏画面、构建独立播放器并按改动选择回归。适用于游戏开发、排错和发布验证。
---

从仓库根目录工作。下文用 `DEV` 表示 `.cache/env/bin/python Tools/unity_dev.py`，执行时替换为实际命令。环境要求和输出目录见 `DEVELOPMENT.md` 的“Codex 自动化验证”。

## 选择验证范围

只读任务可用 `DEV plan --files <本次改动路径…>`。文件名只用于建议，检查调用关系和用户描述，再决定是否追加专项。多项改动取并集，避免把其他任务的改动纳入本次修改。

- L1 用 `DEV compile --open`。检查本轮编译、重载和新增 Console 错误，保留原日志。不要把 `Tools/unity.sh` 的默认 Prepare 当作编译检查，它会写入工程。
- L2 用 `DEV play --open`，包含 L1。查看 opening.png 和 game.png，判断画面是否符合预期。开场使用普通启动，检查“天府人间”和“天府之国，烟火人间。”、约三秒后恢复驾驶。重新启动时在 Game 视图用真实 H 键检查快速出发，自动化启动参数会跳过开场。新 Input System 模拟按键不保证触发旧 Input.GetKeyDown。
- L3 用 `DEV verify --open --files <路径…>`，或 `DEV verify --open --checks driveplus routes` 显式给出完整专项列表。修复路口问题要先复现原路口与车流，再检查交叉让行、脱困、11 个不同目的地。碰撞和信号加 handling，地图步行选 roam，同游选 local，东广场选 tide。具体场景未复现时注明限制。
- L4 使用 `DEV release --open --edition <当前发行目录名>`。先核对 Tools/package.sh 的目录、发行说明和平台模块。确认双分辨率、各专项、两平台构建和压缩包检查。单独核对实际开场、目标硬件和版本特有的性能要求，不能把成功构建 Windows 包说成 Windows 实机通过。

## 处理阻塞

`DEV doctor` 检查已连接的主实例。未启动时加 --open。若用户正在试玩或有未保存场景，保留现场，可用 `DEV build --checks driveplus` 单独验证磁盘快照，列明跳过的编辑器步骤。不要复用旧包、清空用户 Console、抢占副本锁或结束别的进程。

先读命令打印的 result.json，再查同目录对应日志和截图。失败时定位首个异常，在主工程修复，重新运行相关检查。仅当新证据支持继续时再迭代。过期报告需重新同步，无法核实的步骤明确保留为未验证。
