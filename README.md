# 优猴浏览器

> **优猴浏览器** · WPF + 开源 Chromium / 让油猴脚本在离线内网电脑上直接跑起来

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4)](doc/DESIGN.md)
[![Runtime](https://img.shields.io/badge/Runtime-.NET%20Framework%204.8-512BD4)](src/Launcher/Launcher.csproj)
[![Kernel](https://img.shields.io/badge/Kernel-Chromium%20161.0.8203.0-0F766E)](doc/DESIGN.md)
[![Version](https://img.shields.io/badge/Version-v0.7.0-0F766E)](CHANGELOG.md)
[![License](https://img.shields.io/badge/License-MIT-3DA639)](LICENSE)
[![Stage](https://img.shields.io/badge/Stage-M9%20%E4%BE%BF%E6%90%BA%E6%89%93%E5%8C%85-B45309)](doc/PROJECT_STATE.md)

[English](#english) | [中文](#中文)

## 中文

### ✨ 这是什么

- 目标机装不上油猴、也装不了扩展时的离线替代方案：程序自带浏览器内核，不依赖任何商店；
- 专为固定业务站点设计：从启动器打开站点，脚本自动按 `@match` 注入；
- 脚本由使用者自己导入或在内置编辑器里粘贴，支持更新、禁用和备份，不把脚本写死在程序里；
- 站点可绑定身份：同一网址建两个入口、分别用两个账号同时登录，互不影响；
- 每个站点入口按「站点 × 身份」保存独立档案和独立浏览器进程，不会与另一个账号串会话；
- 绿色目录、免安装、免管理员；所有数据只写在程序目录内，整个程序可放 U 盘带走。

> 当前为 **M9 版本（v0.7.0）**：顶栏原「设置」占位改为「打包」，可把当前站点、身份、脚本、启动器与内核打成个人便携 zip。默认排除登录档案、日志、备份与缓存，配置中不写入本机路径；解压到另一台电脑或 U 盘即可运行，首次打开站点重新登录。界面仍为「站点为主」，顶栏「脚本」进入整页脚本管理，内置编辑器保存后实时校验、备份并入库。

### 🎯 核心特性

| 特性 | 描述 | 状态 |
|---|---|---|
| 便携启动器 | 单实例运行，重复启动唤起已有窗口 | 已完成 |
| 站点入口 | 用户自行添加/编辑/删除站点，每个站点绑定一个身份 | 已完成 |
| 路径自检 | 程序目录不可写时明确报错退出；数据只留在便携目录内 | 已完成 |
| 运行日志 | 界面实时日志 + 按天文件日志 | 已完成 |
| 自带内核 | 开源 Chromium 便携构建，`--load-extension` 注入 | 已完成 |
| 脚本导入 | `.user.js` 头部校验、SHA256 命名、同名覆盖/另存、备份保留 3 份 | 已完成 |
| 脚本编辑 | 内置编辑器新建/编辑，行号、实时解析预览、Ctrl+S；保存沿用校验/备份/冲突流程 | 已完成 |
| 脚本管理 | 顶栏「脚本」进入整页管理，上传/新建/编辑/启停/删除集中操作，站点列表常驻主界面 | 已完成 |
| 脚本启停 | 列表启用/禁用/删除；浏览器运行时提示「待生效」 | 已完成 |
| 扩展生成 | 启动时及无内核运行时打开站点前，把启用脚本同步到 `ext/scripts/`，按 run-at + order 生成 MV3 manifest（`world: MAIN`） | 已完成 |
| 站点隔离 | 每站点×身份独立 `user-data-dir` 与进程；同网址双入口可同时登录、互不串档 | 已完成 |
| 档案备份 | 删除站点/身份时把对应登录档案移入 `data/backup/`，不物理删除 | 已完成 |
| 窗口标识 | 浏览器窗口标题（任务栏悬停名称）追加身份名，页面换标题后自动补回 | 已完成 |
| 内置打包 | 顶栏「打包」把当前站点、身份、脚本与内核打成个人便携 zip；默认不含登录档案/日志/备份，解压即用 | 已完成 |

### 📸 界面

| 脚本管理页 | 已禁用 | 站点页 | 身份管理 |
|---|---|---|---|
| ![脚本管理页](doc/images/launcher-scripts.png) | ![已禁用](doc/images/launcher-scripts-disabled.png) | ![站点页](doc/images/launcher-sites.png) | ![身份管理](doc/images/launcher-identities.png) |

*界面重排后：站点列表常驻主界面；顶栏「脚本」进入整页管理，启停后统计即时更新*

| 脚本编辑器 |
|---|
| ![脚本编辑器](doc/images/launcher-editor.png) |

*M8：新建或编辑完整 `.user.js`，右侧实时显示校验状态与元数据*

| 真实注入（Chromium 161.0.8203.0） |
|---|
| ![注入验证](doc/images/kernel-injected.png) |

*M5：从启动器打开本地站点后，脚本把标题改为 `UH-INJECTED` 并插入绿色 `INJECTED-OK` 标记*

| 站点隔离实测（同网址、两个身份） |
|---|
| ![站点隔离](doc/images/v060-isolation.png) |

*M5.1：左＝入口 A 复开后读取到自己的 `A`；右＝同网址的入口 B 首次打开为 `none`，两档案、两进程互不串档*

### 🚀 快速开始

**用户（部署即用）**

解压官方包 `YouhouApp-v0.6.6-win64.zip` 到可写目录（U 盘亦可），双击 `Launcher.exe`。目标机需 Windows 10/11 及系统自带 .NET Framework 4.8，无需安装。从 v0.7.0 起，也可以在已配置好的启动器里点顶栏「打包」，直接生成包含当前站点、身份、脚本和内核的个人便携包，不需要手工复制目录。

包内目录：

```text
YouhouApp-v0.6.6-win64/
├─ Launcher.exe              启动器
├─ Launcher.exe.config
├─ Newtonsoft.Json.dll
├─ chromium/                 开源 Chromium 161.0.8203.0
├─ LICENSES/                 Chromium BSD、Newtonsoft MIT、NOTICE
└─ README.txt                启动与便携注意事项
```

应用内「打包」生成的 zip 在根目录下多一个以包名命名的文件夹，内含 `config.json` 与 `README-PACKAGE.txt`；`config.json` 已移除本机脚本路径，登录档案不打包。

- 站点、身份、脚本、登录档案全部写在包内；换机请整包拷贝，登录态和已存密码受 Windows 用户绑定保护，跨机器/跨用户不通用；
- 使用「打包」生成的个人便携包默认不含 `profiles/`、日志和备份；到新机器解压后首次打开站点需要重新登录；
- 程序目录必须可写；只读位置（如部分光盘）会直接报错退出；
- 包内 `LICENSES/NOTICE.txt` 记录了内核版本、源码地址与第三方许可说明。

**开发者（从源码构建）**

```powershell
# 需要 .NET SDK 8（仅用于构建），运行只需系统自带 .NET Framework 4.8
dotnet build src/Launcher/Launcher.csproj -c Release

# 产物（exe 与 Newtonsoft.Json.dll 需同目录）
src/Launcher/bin/Release/net48/Launcher.exe

# 开发运行：把便携 Chromium 放到 Launcher.exe 同级的 chromium\ 目录（含 chromium.exe）
```

NuGet 已配置华为云国内镜像（`NuGet.config`）。

### 🛠️ 技术栈

| 层 | 选型 | 说明 |
|---|---|---|
| 界面 | WPF / .NET Framework 4.8 | Win10/11 自带运行时，免安装 |
| 语言 | C# 7.3 | 兼容 net48 |
| 内核 | 开源 Chromium 便携构建 | 161.0.8203.0（Windows x64），BSD 许可 |
| 注入 | MV3 扩展 `world: "MAIN"` | 运行时生成 manifest |
| 构建 | .NET SDK 8 + PowerShell 7 | 开发机构建，输出便携目录 |

### 🔒 数据与隐私

- 全部数据保存在程序目录（exe 同级），不写 `%LOCALAPPDATA%` 或其它外部位置，不上传任何服务器；
- 程序目录不可写时启动器会报错退出，请把整个目录放到可写文件夹或 U 盘；
- 日志只记录路径、操作与错误，不记录账号密码；
- 脚本由使用者导入，导入前请确认来源可信。

### 📁 项目结构

```
youhou/
├─ src/Launcher/           启动器源码
│  ├─ Models/              配置数据模型
│  ├─ Services/            配置、身份、站点、进程、脚本解析/导入、扩展同步与 manifest
│  ├─ ViewModels/          MVVM 视图模型（含脚本行）
│  ├─ Interop/             Win32 窗口唤醒
│  ├─ Assets/              应用图标
│  ├─ App.xaml             应用入口、单实例
│  ├─ MainWindow.xaml      主界面
│  ├─ PackageWindow.xaml   便携打包对话框
│  ├─ ScriptEditorWindow.xaml 脚本编辑器
│  ├─ SiteEditWindow.xaml  站点编辑对话框
│  └─ IdentityManagerWindow.xaml 身份管理
├─ doc/                    设计、技术方案、状态文档
│  └─ images/              README 截图
├─ prototype/              界面原型（HTML，含脚本编辑器 demo）
├─ test/ConsoleTests/      net48 控制台测试（19 组 / 221 项断言）
├─ scripts/                构建与打包脚本（规划）
├─ tools/                  内核清单（规划）
├─ chromium/               便携内核（体积大，不入库；放在 exe 同级）
├─ config.json             站点/身份/设置（运行时生成，不入库）
├─ data/                   运行时数据（不入库）
├─ profiles/<站点>/<身份>/  每站点×身份独立档案（运行时生成）
├─ ext/                    注入扩展（运行时生成）
├─ CHANGELOG.md
├─ NuGet.config
└─ README.md
```

脚本管理页另有两处新增：上传按钮与同名冲突对话框 `ScriptConflictWindow.xaml`。

### 🖱️ 常用操作

| 想做什么 | 怎么做 |
|---|---|
| 打开数据目录 | 主界面右侧「打开数据目录」 |
| 查看运行日志 | 主界面「运行日志」，或「打开日志目录」 |
| 添加/编辑站点 | 左侧「站点」→「添加站点/编辑」；同一网址可建多个入口 |
| 导入脚本 | 顶栏「脚本」→「上传脚本」，可多选 `.user.js`；同名时选择覆盖/另存/取消 |
| 新建/编辑脚本 | 顶栏「脚本」→「新建脚本」，或选中后点「编辑」/双击；粘贴完整 `.user.js`，右侧预览通过后保存 |
| 启停脚本 | 顶栏「脚本」→ 选中脚本后点「禁用/启用」；删除会把文件移入 `data/backup/scripts/` |
| 管理身份 | 顶栏「管理」，或切换顶栏「身份」下拉作为默认身份 |
| 生成个人便携包 | 顶栏「打包」→ 选择保存位置 → 开始打包；默认不含登录档案，目标机首次打开需重新登录 |
| 再次打开启动器 | 直接双击，会唤起已运行的窗口 |
| 构建最新版本 | `dotnet build src/Launcher/Launcher.csproj -c Release` |
| 运行测试 | `dotnet run --project test/ConsoleTests -c Release` |

### 🐛 故障排查

| 症状 | 原因 / 修复 |
|---|---|
| 双击后没有新窗口 | 程序只允许单实例，已有窗口被唤起；检查任务栏 |
| 内核显示「未安装」 | 缺少 `chromium\chromium.exe`；把它放到 `Launcher.exe` 同级目录后重试 |
| 删除身份被拒绝 | 该身份仍被站点引用，或已是最后一个身份；先改绑/删除站点 |
| 程序目录被拒绝写入 | 便携模式要求程序目录可写；请把整个目录放到可写文件夹或 U 盘后重试（日志有原因） |
| 构建失败提示找不到引用程序集 | 确认网络可访问 `NuGet.config` 中的国内镜像 |

### 📜 更新日志

详见 [CHANGELOG.md](CHANGELOG.md)。

### 📄 许可证

本项目采用 [MIT 许可证](LICENSE) 开源，可自由使用、修改与分发，需保留版权与许可声明。随包分发的 Chromium 为 BSD 许可，包内已附对应修订版许可证全文；第三方组件许可见 `LICENSES/`。

---

## English

### What is this

A portable Windows launcher that runs Tampermonkey-style userscripts offline without installing any browser extension store. It bundles an open-source Chromium build and injects user-imported scripts by their `@match` rules. **Current stage: M9 (v0.7.0)** — the top-bar **Package** button creates a personal portable zip containing the current sites, identities, scripts, launcher and kernel. Login profiles, logs and backups are excluded by default, and the saved config contains no machine-local paths; extract it on another PC or USB drive and log in again on first open. The main window stays site-first, with a full-page script manager and built-in editor.

### Tech Stack

WPF on .NET Framework 4.8 · C# 7.3 · Newtonsoft.Json 13.0.3 · portable Chromium 161.0.8203.0 · Manifest V3 content scripts with `world: "MAIN"`.

### Quick Start

```powershell
dotnet build src/Launcher/Launcher.csproj -c Release
# output: src/Launcher/bin/Release/net48/Launcher.exe
```

### Data & Privacy

All data stays inside the program folder, which makes the whole directory USB-portable. No fallback outside the folder, no telemetry, no uploads.

### License

Released under the [MIT License](LICENSE). The bundled Chromium remains BSD-licensed.
