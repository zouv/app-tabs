# 接力进度 / Handoff · AppTabs

> **这是什么**：AI 断点续作的「交接包」。一次对话没干完，**下一个 AI 会话先读本文件**，就知道「做到哪、还剩什么、卡在哪、下一步从哪开始」。
>
> **维护规则见 AGENTS §5**：只留还在路上的内容；任务完结时在写入 CHANGELOG、ROADMAP 打 ✅ 的同一会话内删掉对应内容；长期有效的坑与理由迁到 ARCH §7；全文不超过 8,000 字。
>
> **接手步骤**：读 `AGENTS.md` → 按「当前任务」的范围查 ARCH §0.5，只读相关文件 → 从「下一步」第 1 条开始 → 每完成一个子步骤就更新本文件。

---

## 状态快照

- **最近更新**：2026-12-11
- **整体状态**：🟡 正在执行 0.5.0 发布（版本 / CHANGELOG / 构建打包 / 推送 / GitHub Release）
- **工作分支**：`main`（0.4.0 已发布；本次 0.5.0 改动尚未提交）
- **最后验证状态**：`test.bat` ✅ 691 项断言；`dev.bat -BuildOnly` ✅；`sh check-docs.sh` ✅；即将执行完整 `build.bat`

---

## 当前任务（In Progress）

- **目标**：完成 0.5.0 发布。
- **范围 / 涉及文件**：`Directory.Build.props`、`CHANGELOG.md`、`ROADMAP.md`、HANDOFF、打包脚本；业务代码为工作区已完成的改动。
- **完成定义（Definition of Done）**：构建 / 测试 / 打包通过；提交、标签、推送与 GitHub Release 完成。

---

## 进行中（子步骤 / 半成品）

- （无。设置页代码 / 文档已完成，待用户确认后提交。）

## 待验收（代码已完成，等用户确认）

1. **设置页外观**：左侧“常规 / 标签栏 / 快捷键”三项带齿轮、标签栏、键盘图标；选中项白底 + 左侧蓝条；三个页面的标题、分组标题、说明对齐一致。
2. **控件一致性与排版**：字段 / 自绘下拉 / 复选框 / 数字输入 / 底部按钮风格一致；分组层级、字段标签对齐、描述精简。
3. **全局快捷键自定义**：点击输入框后按下组合键（Ctrl / Alt / Shift / Win + 字母、数字、F1–F12、Space）；Esc 清空；至少一个修饰键；保存后注册，冲突时提示并回滚。
4. **设置内容**：常规页挂载 / 最近应用；标签栏页 Mini / 隐藏工具栏 / 无边框；快捷键页全局快捷键 / 托盘 / 固定快捷键。
5. **真实交互验收**：关闭到托盘、托盘图标常驻、第三方软件焦点 / 输入 / 弹窗、DPI 与拖动 / 缩放仍需用户实测。

## 阻塞 / 待决策（Blockers）

- （无。）

---

## 下一步（Next Steps）

1. 用户实测设置页三页导航、自绘下拉、快捷键捕获（含 Win 组合、Esc 清空、失焦恢复）与 DPI 缩放。
2. 用户实测收藏与标签组、Mini 模式、关闭到托盘与二次启动。
3. 确认后再决定是否提交并纳入下一次发布。

---

## 本任务验证（Verify）

- 构建 / 测试：`test.bat` ✅ 0 警告 / 0 错误，691 项断言通过（含设置三页导航、控件、快捷键解析 / 捕获、旧候选迁移、管理页两页、Mini 尺寸、二次启动）。
- 开发构建：`dev.bat -BuildOnly` ✅。
- 文档体检：`sh check-docs.sh` ✅ 0 警告。
- 预览：`artifacts\app-tabs-settings-general-96dpi.png`、`app-tabs-settings-tabs-96dpi.png`、`app-tabs-settings-hotkeys-96dpi.png`，以及 `app-tabs-library-*.png`、`app-tabs-mini*.png`。
- 不注册真实全局热键 / 键盘钩子，不操作已有用户软件。

---

## 本任务决策（Decisions）

- 设置页参考 explorer-tabs：三页侧栏 + 图标 + 白底选中态 + 左侧强调条；`SettingsControls.cs` 集中 `SidebarButton`、`FieldHost`、`ThemedSelect`、`ThemedCheckBox`、`HotkeyBox`。
- 设置页新增“标签栏”页承载 Mini 模式、隐藏工具栏与无边框分组；保存时同步写 `AppState.MiniMode` / `ToolbarHidden`，并立即应用到宿主。
- 下拉框改为自绘 `ThemedSelect`（圆角字段 + 文字 + chevron + 菜单选择），复用同一菜单；禁止在 `Closed` 中同步释放。
- 全局快捷键由固定候选迁移为自定义字符串：`HotkeyDefinition` 解析 / 格式化，`GlobalHotkey.Apply(string)` 注册；旧 `HotkeyChoice` 缺失时迁移，3 = 空。
- 捕获交互参考 app-usage-tracker：聚焦显示提示、按组合键写入、Esc 清空；聚焦时临时注销旧热键，失焦 / 关闭设置恢复，保存后由 `SettingsCommit` 应用新键。
- 收藏 / 标签组菜单保持 explorer-tabs 式平铺计数列表；保留“最近窗口组”快捷区，避免移除既有功能。
- 管理页使用两页 ListView + 私有副本 + `Dirty` / `TryCommit`；组内窗口排序同步 `ActiveIndex`，至少保留 1 个。
- Mini 模式 20px、二次启动激活、关闭到托盘等既有改动保留，不随设置页重构改变行为。

---

## 待解问题 / 给用户的提问（Open Questions）

- （无。）
