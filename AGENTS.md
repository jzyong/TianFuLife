<!-- CODEGRAPH_START -->
## CodeGraph

In repositories indexed by CodeGraph (a `.codegraph/` directory exists at the repo root), reach for it BEFORE grep/find or reading files when you need to understand or locate code:

- **MCP tool** (when available): `codegraph_explore` answers most code questions in one call — the relevant symbols' verbatim source plus the call paths between them, including dynamic-dispatch hops grep can't follow. Name a file or symbol in the query to read its current line-numbered source. If it's listed but deferred, load it by name via tool search.
- **Shell** (always works): `codegraph explore "<symbol names or question>"` prints the same output.

If there is no `.codegraph/` directory, skip CodeGraph entirely — indexing is the user's decision.
<!-- CODEGRAPH_END -->

## TianfuLife 的 Unity 开发

- 开发和验证 Unity 功能时使用 `.agents/skills/tianfulife-unity/SKILL.md`。规划或只读审查时只说明验证方案，遵循任务约定。
- 主工程是仓库内的 `Project/`，编辑器版本以 `ProjectSettings/ProjectVersion.txt` 为准。仅操作与绝对路径匹配的主实例。保留用户尚未保存的场景、已启动的试玩、已有修改和其他项目。
- 按本次任务的实际改动合并验证范围。L1 检查编译，L2 运行并检查画面，L3 对功能和修复使用独立副本做专项回归，L4 在发布前做完整验证。修改后重新验证，区分通过、失败、过期、未执行和仍待检查的内容。
- 优先用 `.cache/env/bin/python Tools/unity_dev.py`。主工程打开时禁止对它再启动批处理。构建只同步已保存的输入，包含未提交文件和 .meta。副本不回写主工程。
- 日志、截图、私人素材和生成的包留在本机。交付时引用本轮报告和关键画面，说明未覆盖的行为。勿发布或提交生成物。
