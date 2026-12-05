# 优猴桌面版

> **优猴桌面版** · WPF + 开源 Chromium / 让油猴脚本在离线内网电脑上直接跑起来

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4)](doc/DESIGN.md)
[![Runtime](https://img.shields.io/badge/Runtime-.NET%20Framework%204.8-512BD4)](src/Launcher/Launcher.csproj)
[![Kernel](https://img.shields.io/badge/Kernel-Chromium%20%28%E5%BE%85%E6%8E%A5%E5%85%A5%29-9CA3AF)](doc/DESIGN.md)
[![Version](https://img.shields.io/badge/Version-v0.4.0-0F766E)](CHANGELOG.md)
[![Stage](https://img.shields.io/badge/Stage-M4%20%E6%89%A9%E5%B1%95%E4%B8%8E%20manifest-B45309)](doc/PROJECT_STATE.md)

[English](#english) | [中文](#中文)

## 中文

### ✨ 这是什么

- 目标机装不上油猴、也装不了扩展时的离线替代方案：程序自带浏览器内核，不依赖任何商店；
- 专为固定业务站点设计：从启动器打开站点，脚本自动按 `@match` 注入；
- 脚本由使用者自己导入，支持更新、禁用和备份，不把脚本写死在程序里；
- 站点可绑定身份：同一网址建两个入口、分别用两个账号同时登录，互不影响；
- 绿色目录、免安装、免管理员，整个程序可放 U 盘带走。

> 当前为 **M4 版本**：配置、站点/身份、脚本导入，以及启动时同步脚本并生成 MV3 扩展已可用；浏览器内核尚未接入，打开站点会提示安装内核。

### 🎯 核心特性

| 特性 | 描述 | 状态 |
|---|---|---|
| 便携启动器 | 单实例运行，重复启动唤起已有窗口 | 已完成 |
| 站点入口 | 用户自行添加/编辑/删除站点，每个站点绑定一个身份 | 已完成 |
| 路径自检 | 程序目录不可写时自动切到用户目录 | 已完成 |
| 运行日志 | 界面实时日志 + 按天文件日志 | 已完成 |
| 自带内核 | 开源 Chromium 便携构建，`--load-extension` 注入 | 规划中 |
| 脚本导入 | `.user.js` 头部校验、SHA256 命名、同名覆盖/另存、备份保留 3 份 | 已完成 |
| 脚本启停 | 列表启用/禁用/删除；浏览器运行时提示「待生效」 | 已完成 |
| 扩展生成 | 启动时把启用脚本同步到 `ext/scripts/`，按 run-at + order 生成 MV3 manifest（`world: MAIN`） | 已完成 |
| 多身份 | 每身份独立 `user-data-dir`，同网址双入口各登录一个账号 | 已完成 |

### 📸 界面

| 脚本页 | 已禁用 | 站点页 | 身份管理 |
|---|---|---|---|
| ![脚本页](doc/images/launcher-scripts.png) | ![已禁用](doc/images/launcher-scripts-disabled.png) | ![站点页](doc/images/launcher-sites.png) | ![身份管理](doc/images/launcher-identities.png) |

*M4：启动时日志显示扩展生成结果；截图演示「界面导入测试 v1.2.3」启用与禁用*

### 🚀 快速开始

**用户（部署即用）**

当前版本尚未打包，暂不提供下载；成品发布后解压即用，目标机需 Windows 10/11。

**开发者（从源码构建）**

```powershell
# 需要 .NET SDK 8（仅用于构建），运行只需系统自带 .NET Framework 4.8
dotnet build src/Launcher/Launcher.csproj -c Release

# 产物（exe 与 Newtonsoft.Json.dll 需同目录）
src/Launcher/bin/Release/net48/Launcher.exe
```

NuGet 已配置华为云国内镜像（`NuGet.config`）。

### 🛠️ 技术栈

| 层 | 选型 | 说明 |
|---|---|---|
| 界面 | WPF / .NET Framework 4.8 | Win10/11 自带运行时，免安装 |
| 语言 | C# 7.3 | 兼容 net48 |
| 内核 | 开源 Chromium 便携构建 | 规划中，版本 ≥ 111 |
| 注入 | MV3 扩展 `world: "MAIN"` | 运行时生成 manifest |
| 构建 | .NET SDK 8 + PowerShell 7 | 开发机构建，输出便携目录 |

### 🔒 数据与隐私

- 全部数据保存在程序目录（不可写时为 `%LOCALAPPDATA%\Youhou`），不上传任何服务器；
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
│  ├─ SiteEditWindow.xaml  站点编辑对话框
│  └─ IdentityManagerWindow.xaml 身份管理
├─ doc/                    设计、技术方案、状态文档
│  └─ images/              README 截图
├─ prototype/              界面原型（HTML）
├─ test/ConsoleTests/      net48 控制台测试（149 项断言）
├─ scripts/                构建与打包脚本（规划）
├─ tools/                  内核清单（规划）
├─ config.json             站点/身份/设置（运行时生成，不入库）
├─ data/                   运行时数据（不入库）
├─ profiles/               身份档案（运行时生成）
├─ ext/                    注入扩展（运行时生成）
├─ CHANGELOG.md
├─ NuGet.config
└─ README.md
```

脚本页另有两处新增：导入按钮与同名冲突对话框 `ScriptConflictWindow.xaml`。

### 🖱️ 常用操作

| 想做什么 | 怎么做 |
|---|---|
| 打开数据目录 | 主界面右侧「打开数据目录」 |
| 查看运行日志 | 主界面「运行日志」，或「打开日志目录」 |
| 添加/编辑站点 | 左侧「站点」→「添加站点/编辑」；同一网址可建多个入口 |
| 导入脚本 | 左侧「脚本」→「导入脚本」，可多选 `.user.js`；同名时选择覆盖/另存/取消 |
| 启停脚本 | 选中脚本后点「禁用/启用」；删除会把文件移入 `data/backup/scripts/` |
| 管理身份 | 顶栏「管理」，或切换顶栏「身份」下拉作为默认身份 |
| 再次打开启动器 | 直接双击，会唤起已运行的窗口 |
| 构建最新版本 | `dotnet build src/Launcher/Launcher.csproj -c Release` |
| 运行测试 | `dotnet run --project test/ConsoleTests -c Release` |

### 🐛 故障排查

| 症状 | 原因 / 修复 |
|---|---|
| 双击后没有新窗口 | 程序只允许单实例，已有窗口被唤起；检查任务栏 |
| 内核显示「未安装」 | 当前阶段正常；放入 `chromium/chromium.exe` 后即可打开站点 |
| 删除身份被拒绝 | 该身份仍被站点引用，或已是最后一个身份；先改绑/删除站点 |
| 程序目录被拒绝写入 | 启动器会自动改用 `%LOCALAPPDATA%\Youhou`，日志中有记录 |
| 构建失败提示找不到引用程序集 | 确认网络可访问 `NuGet.config` 中的国内镜像 |

### 📜 更新日志

详见 [CHANGELOG.md](CHANGELOG.md)。

### 📄 许可证

本项目暂未开源，仅限内部使用；后续随发布确定许可方式。将来随包分发的 Chromium 为 BSD 许可，按原许可附许可证文件。

---

## English

### What is this

A portable Windows launcher that runs Tampermonkey-style userscripts offline without installing any browser extension store. It bundles an open-source Chromium build and injects user-imported scripts by their `@match` rules. **Current stage: M4** — config, sites/identities, script import with validation/backup, and generated MV3 extension synced at startup; the browser kernel is not bundled yet.

### Tech Stack

WPF on .NET Framework 4.8 · C# 7.3 · Newtonsoft.Json 13.0.3 · portable Chromium (planned) · Manifest V3 content scripts with `world: "MAIN"`.

### Quick Start

```powershell
dotnet build src/Launcher/Launcher.csproj -c Release
# output: src/Launcher/bin/Release/net48/Launcher.exe
```

### Data & Privacy

All data stays in the program folder (or `%LOCALAPPDATA%\Youhou` when read-only). No telemetry, no uploads.

### License

Internal use only for now; bundled Chromium (planned) remains BSD-licensed.
