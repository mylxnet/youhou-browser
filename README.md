# 优猴桌面版

> **优猴桌面版** · WPF + 开源 Chromium / 让油猴脚本在离线内网电脑上直接跑起来

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4)](doc/DESIGN.md)
[![Runtime](https://img.shields.io/badge/Runtime-.NET%20Framework%204.8-512BD4)](src/Launcher/Launcher.csproj)
[![Kernel](https://img.shields.io/badge/Kernel-Chromium%20%28%E5%BE%85%E6%8E%A5%E5%85%A5%29-9CA3AF)](doc/DESIGN.md)
[![Version](https://img.shields.io/badge/Version-v0.1.3-0F766E)](CHANGELOG.md)
[![Stage](https://img.shields.io/badge/Stage-M1%20%E9%AA%A8%E6%9E%B6-B45309)](doc/PROJECT_STATE.md)

[English](#english) | [中文](#中文)

## 中文

### ✨ 这是什么

- 目标机装不上油猴、也装不了扩展时的离线替代方案：程序自带浏览器内核，不依赖任何商店；
- 专为固定业务站点设计：从启动器打开站点，脚本自动按 `@match` 注入；
- 脚本由使用者自己导入，支持更新、禁用和备份，不把脚本写死在程序里；
- 站点可绑定身份：同一网址建两个入口、分别用两个账号同时登录，互不影响；
- 绿色目录、免安装、免管理员，整个程序可放 U 盘带走。

> 当前为 **M1 骨架版本**，只有启动器界面、路径探测、日志与单实例；浏览器内核、脚本导入尚未接入，不能作为成品使用。

### 🎯 核心特性

| 特性 | 描述 | 状态 |
|---|---|---|
| 便携启动器 | 单实例运行，重复启动唤起已有窗口 | 已完成 |
| 站点入口 | 用户自行添加站点快捷方式，每个站点绑定一个身份 | 规划中 |
| 路径自检 | 程序目录不可写时自动切到用户目录 | 已完成 |
| 运行日志 | 界面实时日志 + 按天文件日志 | 已完成 |
| 自带内核 | 开源 Chromium 便携构建，`--load-extension` 注入 | 规划中 |
| 脚本导入 | `.user.js` 校验、备份、更新、待生效提示 | 规划中 |
| 多身份 | 每身份独立 `user-data-dir`，同网址双入口各登录一个账号 | 规划中 |

### 📸 界面

| 脚本页 | 站点页 |
|---|---|
| ![脚本页](doc/images/launcher-main.png) | ![站点页](doc/images/launcher-sites.png) |

*M1 骨架：脚本库为空；站点为自建入口，与脚本无绑定*

### 🚀 快速开始

**用户（部署即用）**

当前版本尚未打包，暂不提供下载；成品发布后解压即用，目标机需 Windows 10/11。

**开发者（从源码构建）**

```powershell
# 需要 .NET SDK 8（仅用于构建），运行只需系统自带 .NET Framework 4.8
dotnet build src/Launcher/Launcher.csproj -c Release

# 产物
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
│  ├─ Services/            路径探测、日志
│  ├─ ViewModels/          MVVM 视图模型
│  ├─ Interop/             Win32 窗口唤醒
│  ├─ Assets/              应用图标
│  ├─ App.xaml             应用入口、单实例
│  └─ MainWindow.xaml      主界面
├─ doc/                    设计、技术方案、状态文档
│  └─ images/              README 截图
├─ prototype/              界面原型（HTML）
├─ test/                   测试（规划）
├─ scripts/                构建与打包脚本（规划）
├─ tools/                  内核清单（规划）
├─ data/                   运行时数据（不入库）
├─ profiles/               身份档案（运行时生成）
├─ ext/                    注入扩展（运行时生成）
├─ CHANGELOG.md
├─ NuGet.config
└─ README.md
```

### 🖱️ 常用操作

| 想做什么 | 怎么做 |
|---|---|
| 打开数据目录 | 主界面右侧「打开数据目录」 |
| 查看运行日志 | 主界面「运行日志」，或「打开日志目录」 |
| 再次打开启动器 | 直接双击，会唤起已运行的窗口 |
| 构建最新版本 | `dotnet build src/Launcher/Launcher.csproj -c Release` |

### 🐛 故障排查

| 症状 | 原因 / 修复 |
|---|---|
| 双击后没有新窗口 | 程序只允许单实例，已有窗口被唤起；检查任务栏 |
| 内核显示「未安装」 | 当前阶段正常，Chromium 内核将在下一阶段接入 |
| 程序目录被拒绝写入 | 启动器会自动改用 `%LOCALAPPDATA%\Youhou`，日志中有记录 |
| 构建失败提示找不到引用程序集 | 确认网络可访问 `NuGet.config` 中的国内镜像 |

### 📜 更新日志

详见 [CHANGELOG.md](CHANGELOG.md)。

### 📄 许可证

本项目暂未开源，仅限内部使用；后续随发布确定许可方式。将来随包分发的 Chromium 为 BSD 许可，按原许可附许可证文件。

---

## English

### What is this

A portable Windows launcher that runs Tampermonkey-style userscripts offline without installing any browser extension store. It bundles an open-source Chromium build and injects user-imported scripts by their `@match` rules. **Current stage: M1 skeleton** — launcher UI, path probing, logging and single-instance only.

### Tech Stack

WPF on .NET Framework 4.8 · C# 7.3 · portable Chromium (planned) · Manifest V3 content scripts with `world: "MAIN"`.

### Quick Start

```powershell
dotnet build src/Launcher/Launcher.csproj -c Release
# output: src/Launcher/bin/Release/net48/Launcher.exe
```

### Data & Privacy

All data stays in the program folder (or `%LOCALAPPDATA%\Youhou` when read-only). No telemetry, no uploads.

### License

Internal use only for now; bundled Chromium (planned) remains BSD-licensed.
