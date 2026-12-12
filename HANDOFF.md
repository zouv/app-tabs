# 接力进度 / Handoff · AppTabs

> **这是什么**：AI 断点续作的「交接包」。一次对话没干完，**下一个 AI 会话先读本文件**，就知道「做到哪、还剩什么、卡在哪、下一步从哪开始」。
>
> **维护规则见 AGENTS §5**：只留还在路上的内容；任务完结时在写入 CHANGELOG、ROADMAP 打 ✅ 的同一会话内删掉对应内容；长期有效的坑与理由迁到 ARCH §7；全文不超过 8,000 字。
>
> **接手步骤**：读 `AGENTS.md` → 按「当前任务」的范围查 ARCH §0.5，只读相关文件 → 从「下一步」第 1 条开始 → 每完成一个子步骤就更新本文件。

---

## 状态快照

- **最近更新**：2026-12-12
- **整体状态**：✅ 0.5.0 已提交、推送、打包并上传 GitHub Release，等待用户实测
- **工作分支**：`main`（已推送到 `origin/main`；`v0.5.0` 标签与 Release 已创建）
- **发布约定**：GitHub Release 上传正式 zip、per-user setup.exe 与 `SHA256SUMS.txt`；`dist\dev` 的 debug zip 仅本地排障，不上传
- **最后验证状态**：`test.bat` ✅ 0 警告 / 0 错误，691 项断言通过；`build.bat` ✅ 0.5.0 打包；`sh check-docs.sh` ✅ 0 警告

---

## 当前任务（In Progress）

- **目标**：无；等待下一个开发需求。
- **范围 / 涉及文件**：无。
- **完成定义（Definition of Done）**：无。

---

## 进行中（子步骤 / 半成品）

- （无。发布提交、打包与 Release 资产已完成。）

## 待验收（代码已完成，等用户确认）

1. **Mini 模式**：应用图标菜单顶部依次为“Mini 模式”“隐藏工具栏”；Mini 标题栏与工具栏 36→20px；`Ctrl+Shift+M` 切换并重启保持；20px 下页签 / 关闭 / 拖动 / 缩放手感需实测。
2. **二次启动**：AppTabs 已运行时再次双击启动不弹提示框，直接激活已有宿主；隐藏到托盘或最小化时也恢复。
3. **收藏与标签组**：菜单为平铺计数列表、无二级子菜单；收藏当前应用、标签组“追加「名称（N标签）」”；管理页两页支持排序、重命名、别名与组内窗口增删。
4. **设置页**：三页“常规 / 标签栏 / 快捷键”图标侧栏；统一字段 / 自绘下拉 / 复选框；全局快捷键可点击捕获、Esc 清空，冲突时回滚。
5. **真实交互验收**：关闭到托盘、托盘常驻、第三方软件焦点 / 输入 / 弹窗、DPI、拖动 / 缩放开箱仍需实测。

## 阻塞 / 待决策（Blockers）

- （无。）

---

## 下一步（Next Steps）

1. 用户用 0.5.0 产物做真实交互验收（见「待验收」）。
2. 重点验证自定义全局快捷键在真实键盘 / Win 组合 / 占用冲突下的表现。
3. 发现问题时记录软件名、挂载模式、触发动作与现象，再建新任务。

---

## 本任务验证（Verify）

- 构建 / 测试：`test.bat` ✅ 0 警告 / 0 错误，691 项断言通过（含 Mini 尺寸、设置三页、控件、快捷键解析 / 捕获 / 迁移、管理页、二次启动）。
- 打包：`build.bat` ✅ `dist\dev\AppTabs_0.5.0_x64-unpack-debug.zip`、`dist\release\unpack\`、`dist\release\AppTabs_0.5.0_x64-unpack.zip`、`SHA256SUMS.txt`。
- Release：`v0.5.0` 标签 / GitHub Release 已创建，三个资产已上传；本地 SHA256 与 `SHA256SUMS.txt` 一致。
- 文档体检：`sh check-docs.sh` ✅ 0 警告。
- 不注册真实全局热键 / 键盘钩子，不操作已有用户软件。

---

## 本任务决策（Decisions）

- Mini 模式采用 20px（普通 36px），标题栏与工具栏同步缩小；`IconButton.Compact`、`TabBar.Compact` 与紧凑工具栏按钮共同适配，切换后立即 `LayoutActiveNow`。
- 二次启动通过 `AppTabs.HostWindow.v1` 窗口属性 + `EnumWindows` 定位宿主，`AllowSetForegroundWindow` 后投递 `WmAppActivateHost`，不再弹 MessageBox。
- 关闭到托盘只拦截 `CloseReason.UserClosing`；托盘 / 应用菜单退出置 `forceExit`；Windows 关机 / 注销不拦截；开启“隐藏到系统托盘”时托盘图标常驻。
- 收藏 / 标签组菜单采用平铺计数列表；保留“最近窗口组”快捷区；管理页两页 ListView + 私有副本 + `Dirty` / `TryCommit`，组内排序同步 `ActiveIndex`。
- 设置页参考 explorer-tabs：`SidebarButton` + `FieldHost` + `ThemedSelect` + `ThemedCheckBox` + `HotkeyBox`；`ThemedSelect` 复用同一菜单，禁止在 `Closed` 中同步释放。
- 全局快捷键持久化为字符串，`HotkeyDefinition` 统一解析 / 格式化；设置页捕获时临时注销旧键，失焦 / 关闭恢复，保存时由 `SettingsCommit` 应用并在失败时回滚。旧 `HotkeyChoice` 缺失时迁移，3 = 空。
- 版本号仍只由 `Directory.Build.props` 维护；本次发布未改用户数据格式版本。

---

## 待解问题 / 给用户的提问（Open Questions）

- （无。）
