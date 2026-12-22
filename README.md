<div align="center">
  <img src="assets/app-tabs.svg" width="96" height="96" alt="AppTabs 图标">
  <h1>AppTabs</h1>
  <p><strong>把已打开的 Windows 桌面软件收进一个标签工作区。</strong></p>
  <p>集中切换、排序、移动和分离窗口，不重新启动软件，也不改变它原本的运行状态。</p>
  <p>
    <a href="https://github.com/zouv/app-tabs/releases/latest"><img src="https://img.shields.io/github/v/release/zouv/app-tabs?label=release" alt="最新版本"></a>
    <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D6?logo=windows&logoColor=white" alt="平台：Windows 10 / 11 x64">
    <img src="https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white" alt=".NET Framework 4.8">
    <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-2ea44f" alt="许可证：MIT"></a>
  </p>
</div>

> AppTabs 只管理你明确加入的已打开窗口，不会自动接管、关闭或启动任何软件。

AppTabs 是一个面向 Windows 的标签式窗口管理器。它通过原生 Win32 把已运行的桌面软件主窗口放进同一个工作区，让你像浏览器标签页一样在多个软件之间切换；需要时可以随时把窗口分离回普通桌面窗口，软件本身继续运行。

它适合同时使用多个聊天、文档、笔记、开发工具等桌面程序的场景，不替代软件自身的会话管理，也不改变软件的数据与状态。

## 功能亮点

- **加入已打开窗口**：从最近应用或完整选择器中选择窗口，同一软件有多个窗口时可按应用筛选；不自动启动软件。
- **单行标签栏**：软件图标、拖动排序、重命名、搜索、滚轮横向滚动与溢出边缘自动滚动。
- **两种挂载模式**：优先尝试嵌入；条件不满足时回退到分组。每个标签可独立切换。
- **无边框分组**：默认去掉目标窗口的原生标题栏 / 边框并隐藏任务栏项，由 AppTabs 统一接管拖动、缩放、最大化与最小化；可在设置中回退原生边框。
- **标签组与收藏**：平铺的“收藏与标签组…”菜单，支持收藏当前应用、命名标签组、追加恢复；管理页可排序、改名、编辑组内窗口与别名。恢复只匹配已经打开且身份一致的唯一窗口。
- **快捷键与托盘**：应用内标签快捷键、可配置的全局呼出组合、可选常驻的系统托盘图标。
- **恢复保护**：接管前先落盘恢复日志；异常退出后由看门狗还原仍存活的窗口。正常退出默认分离并保留所有软件。
- **本地优先**：无第三方 NuGet 依赖，免安装便携发布，设置、标签组与恢复日志均保存在本机。

## 快速开始

### 系统要求

| 项目 | 要求 |
|---|---|
| 系统 | Windows 10 1703+ / Windows 11，x64 |
| 运行时 | .NET Framework 4.8（Windows 10 / 11 通常已内置） |
| 权限 | 管理员权限的软件需要以同等权限启动 AppTabs |

### 下载并运行

从 [Releases](https://github.com/zouv/app-tabs/releases/latest) 选择下载：

- `AppTabs_<版本>_win-x64-setup.exe`：安装版，per-user 安装到 `%LOCALAPPDATA%\Programs\AppTabs`，无需管理员权限，提供开始菜单 / 可选桌面快捷方式与卸载入口。
- `AppTabs_<版本>_win-x64-unpack.zip`：免安装版，解压到任意目录后双击 `AppTabs.exe`。

启动后点击工具栏的 **加入窗口**，选择已经打开的软件主窗口。

已有 AppTabs 运行时再次启动不会打开第二个宿主，而是直接把已运行窗口切到前台；即使它已隐藏到托盘也会恢复。

### 从源码构建

需要 .NET SDK 与 .NET Framework 4.8 Targeting Pack；生成安装包还需 Inno Setup 6（可选）：

```bash
git clone https://github.com/zouv/app-tabs.git
cd app-tabs
sh manager.sh doctor
sh manager.sh build
sh manager.sh test
sh manager.sh package
```

构建、测试与打包产物位于 `dist\`：

```text
dist\release\unpack\AppTabs.exe                              # 可直接运行
dist\release\AppTabs_<版本>_win-x64-unpack.zip               # 免安装发布包
dist\release\AppTabs_<版本>_win-x64-setup.exe                # per-user 安装包
dist\release\SHA256SUMS.txt                                  # 校验和（只含上传资产）
dist\dev\AppTabs_<版本>_win-x64-unpack-debug.zip            # 调试包（仅本地，不上传）
```

## 使用方式

### 加入与切换

点击 **加入窗口** 会平铺最近成功加入的应用（默认 10 个，可在设置中调整 1–20）。同一应用有多个打开窗口时，会打开筛选后的选择器；选择 **选择窗口…** 可多选加入。

标签始终单行显示，支持拖动排序、重命名与搜索。拖动标签时不会激活目标软件；按 `Esc` 或把标签移出栏外可取消排序。

### 快捷键

| 快捷键 | 动作 |
|---|---|
| `Ctrl+Tab` / `Ctrl+Shift+Tab` | 下一个 / 上一个标签 |
| `Ctrl+PageDown` / `Ctrl+PageUp` | 下一个 / 上一个标签 |
| `Ctrl+1` … `Ctrl+9` | 跳转到第 1 … 9 个标签 |
| `Ctrl+0` | 跳转到最后一个标签 |
| `Ctrl+P` | 搜索标签 |
| `Ctrl+Shift+B` | 隐藏 / 显示工具栏 |
| `Ctrl+Shift+M` | 开启 / 关闭 Mini 模式 |
| `Ctrl+W` | 分离当前窗口并保留软件 |
| `Ctrl+Alt+Space` | 全局呼出 / 切后台（默认值，可在设置中自定义或清空停用） |
| `Esc` | 取消拖动排序 / 关闭搜索 |

鼠标中键点击标签同样执行“分离并保留软件”。应用图标菜单顶部提供“Mini 模式 / 隐藏工具栏”两个勾选项：Mini 把标题栏和工具栏同步从 36px 压缩到 20px，并缩小品牌、窗口与工具栏按钮；两者可叠加使用。

### 分离、关闭与退出

- 标签 **×**、中键、`Ctrl+W` 和默认退出：**分离并保留软件**。
- 开启“隐藏到系统托盘”后，关闭窗口 / `Alt+F4` 不会退出，而是隐藏到托盘；从托盘菜单或应用图标菜单选择 **退出并保留所有软件…** 才真正退出并还原软件。
- 关闭某个软件：右键标签 → **关闭这个软件窗口…**。AppTabs 只发送 `WM_CLOSE`，不结束整个进程。
- 正常退出会分离并保留所有软件；若仍有窗口无法还原，AppTabs 会继续运行并保留恢复日志，不会强行结束。
- 不要通过任务管理器结束宿主，否则可能丢失未保存的窗口内容。

### 设置

点击左上角应用图标打开设置：

- **常规**：默认挂载模式、最近加入应用数量。
- **标签栏**：Mini 模式、隐藏工具栏、分组窗口是否使用无边框。
- **快捷键**：点击全局呼出输入框后按下组合键即可自定义（Ctrl / Alt / Shift / Win + 字母、数字、F1–F12 或 Space）；Esc 清空停用。勾选“隐藏到系统托盘”后，关闭窗口或按全局快捷键切后台都不会退出，而是隐藏到托盘；托盘图标在开启期间常驻（窗口显示时也可见）。

挂载模式与无边框设置只影响之后加入的窗口。关闭无边框可回退软件原生的标题栏 / 边框。

### 标签组与收藏

工具栏的 **收藏与标签组…** 菜单采用平铺列表：

- **收藏当前应用…** / **收藏其他应用…**：把当前标签或本地 `.exe` 保存到收藏；点击收藏只启动程序，不自动挂载。
- **保存当前标签组…**：保存当前窗口身份、顺序与标签别名，作为可重复追加的命名快照。
- **收藏（N）** / **标签组（N）**：分别列出收藏与标签组，带计数和空状态；标签组以“追加「名称（N标签）」”打开，只匹配已打开窗口，不启动软件。
- **管理收藏与标签组…**：集中启动 / 重命名 / 删除 / 排序收藏，编辑标签组的窗口、别名与顺序。

恢复只匹配已经打开、映像 / 类名 / 标题一致的唯一窗口，并追加到当前标签。管理页保存失败会保留编辑；取消不会修改库文件；删除记录不会关闭软件。

## 两种挂载模式

### 嵌入

把真实软件主窗口变成 AppTabs 的子窗口。软件的地址栏、编辑内容和操作状态仍由原软件维护。

通用跨进程嵌入属于实验性功能。焦点、自绘标题栏、弹窗和多窗口行为需要按软件逐一验证；浏览器、Electron、WPF、UWP / 打包应用与自绘窗口不保证兼容。

### 分组

保留目标窗口的顶层结构，但默认去掉原生标题栏 / 边框并隐藏其任务栏 / Alt+Tab 项，由 AppTabs 接管拖动、缩放、最大化与最小化。

分组不是严格的单 HWND 容器；客户区自绘标题栏、弹窗或软件自身的窗口操作仍可能自行出现。右键标签可切换模式。

> 自动模式优先尝试满足条件的嵌入。目标 DPI awareness 不一致时回退到分组，不修改目标进程的 DPI 设置。

## 数据与恢复

用户数据存放于 `%LOCALAPPDATA%\AppTabs`，与 ExplorerTabs 分离：

| 文件 | 内容 |
|---|---|
| `settings.json` | 宿主位置、挂载偏好、热键、托盘、单窗口组 |
| `library.json` | 命名标签组与应用收藏 |
| `recovery.json` | 接管中的窗口恢复快照 |
| `app.log` / `watchdog.log` | 本机诊断日志，约 2 MB 轮转 |

设置与库采用原子写盘；损坏的文件不会被静默覆盖。备份或迁移时复制整个 `%LOCALAPPDATA%\AppTabs` 目录即可。

恢复看门狗只能还原异常退出后仍然存活的窗口，无法复活已销毁的窗口，也无法保证未保存的内容。

## 兼容性与已知限制

- 跨进程嵌入不是 Windows 保证的能力；第三方软件兼容性仍处于实验性阶段，需要逐个实测。
- 目标窗口存在未处理的模态对话框、置顶或未响应状态时，不应尝试接管。
- 嵌入模式下，软件自身切换 DPI awareness 可能导致显示异常；自动模式会回退到分组，但不会修改目标进程设置。
- 窗口标题变化会影响已保存标签组的匹配；未匹配时可用 **加入窗口** 重新选择。
- 标签只管理窗口；软件仍在后台运行，AppTabs 不会降低其内存占用或暂停进程。

遇到兼容性问题时，请附上 Windows 版本、软件名称与版本、挂载模式、复现步骤以及 `%LOCALAPPDATA%\AppTabs\app.log`。

## 项目结构

```text
src/AppTabs.Core     纯策略、窗口身份、Win32 接管 / 还原、恢复日志、设置与库存储
src/AppTabs.App      WinForms 主窗、标签栏、对话框、托盘、键盘钩子
tests/AppTabs.Tests  无框架控制台断言、fake、自建跨进程窗口、离屏界面检查
scripts/             构建、开发启动、测试、打包与图标生成
assets/              SVG 源图与多尺寸 ICO
docs/                面向使用者和维护者的文档
```

核心逻辑与 UI 分离：`Core` 不引用 WinForms，便于用 fake 做纯策略测试；`App` 只负责界面编排与原生 API 接线。

## 构建命令 manager.sh

所有命令通过 `sh manager.sh <命令>` 执行（Windows 用 Git Bash），与 `sh manager.sh help` 一致；开关写成 `--kebab-case`（会转成 PowerShell 的 `-PascalCase`）：

| 命令 | 说明 |
|---|---|
| `build` | 构建解决方案（Debug；`--configuration Release` 出 Release） |
| `dev` | 构建 Debug 并启动窗口 |
| `run` | 启动已构建的应用（没有构建产物时先构建） |
| `start` | 同 `run`（后台启动并记录 `.runtime/app.json`） |
| `stop` | 请求应用正常退出并等待最多 30 秒（绝不强杀） |
| `restart` | `stop` 后再 `start` |
| `status` | 查看是否在运行（pid、exe、启动时间） |
| `test` | 构建测试工程并运行控制台断言 |
| `verify` | 交付前总检：test + 严格编译（warnaserror）+ check-docs |
| `package` | 出包到 `dist/dev`（Debug 调试包）与 `dist/release`（`unpack/` + 免安装 zip + setup.exe + SHA256SUMS） |
| `clean` | 清理 bin/obj、`dist/`、`.runtime/staging`、`.runtime/package.lock` |
| `doctor` | 检查 .NET SDK / PowerShell / 目标框架 / Inno Setup |
| `check-docs` | 文档体系机械体检（同 `sh check-docs.sh`） |
| `help` | 显示本帮助 |

## 双击脚本（Windows）

根目录的 `.bat` 是给资源管理器里双击用的快捷入口；它们直接调用 `scripts\*.ps1`（逻辑与上表命令同源），纯 cmd + PowerShell，无需 Git Bash。成功时直接退出，失败时暂停显示错误：

| 脚本 | 作用 |
|---|---|
| `dev.bat` | 构建 Debug 并启动开发版；若仓库内实例正在运行会先强制关闭 |
| `run.bat` | 启动已构建的应用 |
| `stop.bat` | 请求应用正常退出（等待最多 30 秒，不强杀） |
| `build.bat` | 构建解决方案 |
| `test.bat` | 构建测试工程并运行控制台断言 |
| `verify.bat` | 交付前总检（test + 严格编译 + check-docs） |
| `ci.bat` | clean → verify → package 一键流水线 |
| `package.bat` | 出包到 `dist/dev` 与 `dist/release`；若仓库内实例正在运行会先列出进程并询问，输入 Y 才关闭 |
| `clean.bat` | 清理构建产物与 `dist/` |

设置环境变量 `APP_TABS_NO_PAUSE=1` 可跳过失败时的暂停（自动化 / CI 用）；非交互环境需要确认强制关闭运行中的实例时用 `APP_TABS_FORCE_CLOSE=1`。测试只使用 fake 接口与自建的 WinForms 跨进程窗口，不会接管用户已有软件，也不注册真实全局热键 / 键盘钩子。

## 文档

- [docs/02-使用说明.md](docs/02-使用说明.md)：部署、使用、数据与调试说明。
- [docs/01-技术栈说明.md](docs/01-技术栈说明.md)：技术选型、分层与构建发布。
- [ARCHITECTURE.md](ARCHITECTURE.md)：代码链路图谱与任务入口。
- [ROADMAP.md](ROADMAP.md)：总体计划与完成度。
- [CHANGELOG.md](CHANGELOG.md)：按版本记录使用者可感知的变化。
- [AGENTS.md](AGENTS.md)：AI 协作规则、技术约束与验证入口。

## 贡献

欢迎提交 Issue 和 Pull Request。提交前请先运行 `sh manager.sh verify` 或 `test.bat`，并确保改动不接管、不结束用户已有的第三方软件。

报告问题时请提供可复现步骤、Windows 版本、目标软件与挂载模式；请勿在 Issue 中粘贴密钥、个人路径或其他敏感信息。

## 许可证

本项目采用 [MIT](LICENSE) 许可证。© 2026 zouv

## 致谢

Win32 窗口快照、接管、分离与恢复的基础实现改编自同作者的 [ExplorerTabs](https://github.com/zouv/explorer-tabs)。AppTabs 独立维护：保留专用 Explorer Ribbon 裁切，其余接管条件、恢复身份与模式管理已泛化。
