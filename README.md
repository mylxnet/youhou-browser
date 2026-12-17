# 优猴浏览器

> **优猴浏览器** · WPF + 便携 Chrome 内核 / 同一站点多身份隔离登录，油猴脚本作为可选增强

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4)](doc/DESIGN.md)
[![Runtime](https://img.shields.io/badge/Runtime-.NET%20Framework%204.8-512BD4)](src/Launcher/Launcher.csproj)
[![Kernel](https://img.shields.io/badge/Kernel-Chrome%20158.0.8127.108-0F766E)](doc/DESIGN.md)
[![Version](https://img.shields.io/badge/Version-v1.0.4-0F766E)](CHANGELOG.md)
[![License](https://img.shields.io/badge/License-MIT-3DA639)](LICENSE)
[![Stage](https://img.shields.io/badge/Stage-M9%20%E5%A4%9A%E8%BA%AB%E4%BB%BD%E4%B8%8E%E6%89%93%E5%8C%85-B45309)](doc/PROJECT_STATE.md)

[English](#english) | [中文](#中文)

## 中文

### ✨ 这是什么

- **多身份隔离是主线**：同一个网址可以建多个站点入口，每个入口绑定一个身份；两个账号可同时在线，Cookie、缓存与登录态互不串扰；
- **独立档案与进程**：每个「站点 × 身份」使用独立 `profiles/` 档案和 Chromium 进程，任务栏标题自动追加身份名，便于区分账号；
- **绿色便携**：自带浏览器内核，免安装、免管理员；站点、身份、档案与日志都只写在程序目录内，可整目录放 U 盘；
- **打包带走**：顶栏「打包」把当前站点、身份、内核和可选脚本打成个人 zip，换电脑解压即用，首次打开站点重新登录；
- **脚本是可选增强**：需要时再导入油猴脚本，按 `@match` 自动注入；支持编辑、启停和备份，不导入脚本不影响多身份使用；
- **离线可用**：不依赖扩展商店、油猴或外网服务。

> 当前源码为 **v1.0.4**：启动异常改为弹窗说明并以退出码 1 干净退出（不再残留僵尸进程占锁）；缺少运行文件（例如在压缩包预览里直接运行）会明确提示先完整解压再运行；单实例互斥体全机唯一（`Local\YouhouApp.Browser`），无论程序放在哪个目录，同一时间只能打开一个实例（重复启动唤起已有窗口）。内核沿用 v1.0.3 的便携 Chrome 158.0.8127.108（自带 Widevine CDM，H.264/AAC 与 DRM 加密视频可播放）；品牌版 Chrome 已移除 `--load-extension`，注入扩展改由启动器通过调试协议加载，并在后台就绪后再打开站点。可执行文件为 `YouhouBrowser.exe`；产品以「多身份并行登录」为主，脚本管理作为可选增强；顶栏「打包」可生成个人便携 zip。默认不打包登录档案，解压到其他电脑或 U 盘后首次打开站点重新登录。最新发布包为 v1.0.4。

### 🎯 核心特性

| 特性 | 描述 | 状态 |
|---|---|---|
| 多身份站点入口 | 同一网址可建多个入口，每个绑定不同身份，同时登录多个账号 | 已完成 |
| 档案与进程隔离 | 每「站点 × 身份」独立 `user-data-dir` 与进程，Cookie/localStorage/缓存互不可见 | 已完成 |
| 窗口身份标识 | 浏览器标题追加身份名（如 `页面标题 - Chromium - 管理员`），页面换标题后自动补回 | 已完成 |
| 档案备份 | 删除站点/身份时把对应登录档案移入 `data/backup/`，不物理删除 | 已完成 |
| 便携启动器 | 全机单实例（所有目录共用一个互斥体，同一时间只能打开一个实例），重复启动唤起已有窗口；启动失败弹窗说明并退出，缺文件提示先完整解压；数据只写程序目录 | 已完成 |
| 路径自检 | 程序目录不可写时明确报错退出；数据只留在便携目录内 | 已完成 |
| 运行日志 | 界面实时日志 + 按天文件日志 | 已完成 |
| 自带内核 | Chrome 158（含 H.264/AAC + Widevine 4.10.3112.0），为各身份档案提供独立运行环境；启动时自动补沙箱读取权限 | 已完成 |
| 内置打包 | 顶栏「打包」导出站点、身份、内核与可选脚本；默认不含登录档案/日志/备份 | 已完成 |
| 脚本导入与编辑 | 可选导入/新建/编辑 `.user.js`，头部校验、备份、同名冲突处理 | 已完成（增强项） |
| 脚本启停与同步 | 顶栏「脚本」整页管理；启动或打开站点前同步到 `ext/` 并生成 MV3 manifest | 已完成（增强项） |

### 📸 界面

| 多身份隔离实测（同网址、两个身份） | 站点页 | 身份管理 |
|---|---|---|
| ![多身份隔离](doc/images/v060-isolation.png) | ![站点页](doc/images/launcher-sites.png) | ![身份管理](doc/images/launcher-identities.png) |

*主线：同一网址建两个入口并绑定不同身份，两个档案、两个进程同时在线；窗口标题带身份名，互不串档。*

| 脚本管理（可选增强） | 脚本编辑器 |
|---|---|
| ![脚本管理页](doc/images/launcher-scripts.png) | ![脚本编辑器](doc/images/launcher-editor.png) |

*需要脚本增强时，再从顶栏「脚本」导入、编辑或启停；不导入脚本不影响多身份登录。*

| 已禁用脚本 | 真实注入（Chrome 158.0.8127.108） |
|---|---|
| ![已禁用](doc/images/launcher-scripts-disabled.png) | ![注入验证](doc/images/kernel-injected.png) |

*脚本为增强项：禁用/启用即时更新统计；注入验证用本地页确认 `@match` 生效。*

### 🚀 快速开始

**用户（部署即用）**

解压发布包（当前版本 `v1.0.0`）到可写目录（U 盘亦可），双击 `YouhouBrowser.exe`。目标机需 Windows 10/11 及系统自带 .NET Framework 4.8，无需安装。

先配多身份：

1. 顶栏「管理」新建身份，例如「管理员」「学员」；
2. 「添加站点」时同一网址建两个入口，分别绑定两个身份；
3. 双击入口打开，两个账号可同时在线；窗口标题会追加身份名，便于区分。

需要脚本增强时，再从顶栏「脚本」导入或新建 `.user.js`；不导入脚本也能正常使用多身份登录。

包内目录：

```text
YouhouApp-v1.0.0-win64/
├─ YouhouBrowser.exe         启动器
├─ YouhouBrowser.exe.config
├─ Newtonsoft.Json.dll
├─ chromium/                 Chrome 158.0.8127.108（含 H.264/AAC 与 Widevine）
├─ LICENSES/                 Chromium BSD、Newtonsoft MIT、NOTICE
└─ README.txt                启动与便携注意事项
```

应用内「打包」生成的 zip 在根目录下多一个以包名命名的文件夹，内含 `config.json` 与 `README-PACKAGE.txt`；`config.json` 已移除本机脚本路径，登录档案不打包。

- 站点、身份、登录档案全部写在包内；换机请整包拷贝，登录态和已存密码受 Windows 用户绑定保护，跨机器/跨用户不通用；
- 使用「打包」生成的个人便携包默认不含 `profiles/`、日志和备份；到新机器解压后首次打开站点需要重新登录；
- 脚本是可选增强项，脚本文件与启用状态会随配置打包；
- 程序目录必须可写；只读位置（如部分光盘）会直接报错退出；
- 包内 `LICENSES/NOTICE.txt` 记录了内核版本、源码地址与第三方许可说明。

**开发者（从源码构建）**

```powershell
# 需要 .NET SDK 8（仅用于构建），运行只需系统自带 .NET Framework 4.8
dotnet build src/Launcher/Launcher.csproj -c Release

# 产物（exe 与 Newtonsoft.Json.dll 需同目录）
src/Launcher/bin/Release/net48/YouhouBrowser.exe

# 开发运行：把便携 Chrome 放到 YouhouBrowser.exe 同级的 chromium\ 目录（含 chromium.exe）
```

NuGet 已配置华为云国内镜像（`NuGet.config`）。

### 🛠️ 技术栈

| 层 | 选型 | 说明 |
|---|---|---|
| 界面 | WPF / .NET Framework 4.8 | Win10/11 自带运行时，免安装 |
| 语言 | C# 7.3 | 兼容 net48 |
| 身份隔离 | 每「站点 × 身份」独立 profile + Chromium 进程 | 多账号同时在线、互不串档 |
| 内核 | Chrome 便携副本 | 158.0.8127.108（Windows x64），含 H.264/AAC 与 Widevine；启动时自动补 AppContainer 读取权限 |
| 脚本增强 | MV3 扩展 `world: "MAIN"` | 可选导入脚本，运行时生成 manifest |
| 构建 | .NET SDK 8 + PowerShell 7 | 开发机构建，输出便携目录 |

### 🔒 数据与隐私

- 全部数据保存在程序目录（exe 同级），不写 `%LOCALAPPDATA%` 或其它外部位置，不上传任何服务器；
- 每个身份的登录档案独立保存；档案受 Windows 用户加密保护，换机/换 Windows 用户后需要重新登录；
- 程序目录不可写时启动器会报错退出，请把整个目录放到可写文件夹或 U 盘；
- 日志只记录路径、操作与错误，不记录账号密码；
- 脚本为可选增强，由使用者自行导入，导入前请确认来源可信。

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
| 同一站点同时登录多个账号 | 同一网址建多个站点入口，分别绑定不同身份；双击各入口打开 |
| 添加/编辑站点 | 左侧「站点」→「添加站点/编辑」；同一网址可建多个入口 |
| 管理身份 | 顶栏「管理」新建/重命名/删除身份，或切换顶栏「身份」下拉作为默认身份 |
| 打开数据目录 | 主界面右侧「打开数据目录」 |
| 查看运行日志 | 主界面「运行日志」，或「打开日志目录」 |
| 生成个人便携包 | 顶栏「打包」→ 选择保存位置 → 开始打包；默认不含登录档案，目标机首次打开需重新登录 |
| 导入脚本（可选） | 顶栏「脚本」→「上传脚本」，可多选 `.user.js`；同名时选择覆盖/另存/取消 |
| 新建/编辑脚本（可选） | 顶栏「脚本」→「新建脚本」，或选中后点「编辑」/双击；粘贴完整 `.user.js`，右侧预览通过后保存 |
| 启停脚本（可选） | 顶栏「脚本」→ 选中脚本后点「禁用/启用」；删除会把文件移入 `data/backup/scripts/` |
| 再次打开启动器 | 直接双击，会唤起已运行的窗口 |
| 构建最新版本 | `dotnet build src/Launcher/Launcher.csproj -c Release` |
| 运行测试 | `dotnet run --project test/ConsoleTests -c Release` |

### 🐛 故障排查

| 症状 | 原因 / 修复 |
|---|---|
| 双击后没有新窗口 | 程序只允许单实例，已有窗口被唤起；检查任务栏 |
| 内核显示「未安装」 | 缺少 `chromium\chromium.exe`；把它放到 `YouhouBrowser.exe` 同级目录后重试 |
| 删除身份被拒绝 | 该身份仍被站点引用，或已是最后一个身份；先改绑/删除站点 |
| 程序目录被拒绝写入 | 便携模式要求程序目录可写；请把整个目录放到可写文件夹或 U 盘后重试（日志有原因） |
| 构建失败提示找不到引用程序集 | 确认网络可访问 `NuGet.config` 中的国内镜像 |
| 视频提示无法播放 | 先确认内核目录已是 Chrome 158（含 H.264/AAC 与 Widevine）；DRM 视频还需站点 license 服务器可访问，并保持联网 |

### 📜 更新日志

详见 [CHANGELOG.md](CHANGELOG.md)。

### 📄 许可证

本项目采用 [MIT 许可证](LICENSE) 开源，可自由使用、修改与分发，需保留版权与许可声明。随包分发的内核为 Google 构建的 Chrome 158.0.8127.108（含专有组件，非 BSD 许可），包内 `LICENSES/NOTICE.txt` 与内核目录 `ABOUT` 已如实说明来源与版权；再分发前请自行确认 Google 相关条款。随包 Widevine CDM 4.10.3112.0 的许可全文见 `chromium\158.0.8127.108\WidevineCdm\LICENSE`。第三方组件许可见 `LICENSES/`。

---

## English

### What is this

A portable Windows browser for multi-account work: open the same site in several isolated identities at the same time, without switching browsers or leaking sessions between accounts.

- Each site entry binds to one identity; the same URL can be added multiple times with different identities.
- Every site × identity pair gets its own Chromium profile and process, so cookies, localStorage, IndexedDB and cache stay separate.
- Browser window titles append the identity name, making parallel accounts easy to tell apart.
- The program is a green directory: no installer, no admin rights, no data outside the program folder, and it can run from a USB drive.
- Userscripts are an optional enhancement: import Tampermonkey-style `.user.js` files only when needed; they are injected by `@match` and can be enabled, disabled or edited.
- **Current v1.0.4**: startup failures now show an explanatory dialog and exit with code 1 instead of leaving a zombie process holding the single-instance mutex; missing runtime files (for example when running the exe straight from a zip preview) tell the user to extract the whole archive first; the single-instance mutex is machine-user-wide (`Local\YouhouApp.Browser`), so only one instance can run at a time regardless of which folder it was started from (a second launch activates the existing window). The bundled kernel remains a portable Chrome 158.0.8127.108 with H.264/AAC and Widevine CDM, so both ordinary and DRM-protected video can play. Branded Chrome dropped `--load-extension`, so the launcher loads the generated extension through the DevTools protocol and waits for its background service worker before navigating. The launcher still grants the AppContainer read permission on the kernel at startup, and injected userscripts stay wrapped in a Tampermonkey-style function. The executable is `YouhouBrowser.exe`; the top-bar **Package** button creates a personal portable zip with the current sites, identities, kernel and optional scripts. Login profiles, logs and backups are excluded by default. The latest published package is v1.0.4.

### Tech Stack

WPF on .NET Framework 4.8 · C# 7.3 · Newtonsoft.Json 13.0.3 · portable Chrome 158.0.8127.108 (H.264/AAC + Widevine) · one profile and process per site × identity · optional MV3 content scripts with `world: "MAIN"` loaded via CDP.

### Quick Start

```powershell
dotnet build src/Launcher/Launcher.csproj -c Release
# output: src/Launcher/bin/Release/net48/YouhouBrowser.exe
```

Create two identities, add the same URL twice with different identities, then open both entries to run two accounts side by side.

### Data & Privacy

All data stays inside the program folder, which makes the whole directory USB-portable. No fallback outside the folder, no telemetry, no uploads. Profiles are encrypted for the current Windows user and must be logged in again after moving to another PC or Windows account.

### License

Released under the [MIT License](LICENSE). The bundled kernel is Google's Chrome 158.0.8127.108, which contains proprietary components and is not BSD-licensed; see `LICENSES/NOTICE.txt` and the kernel's `ABOUT` file. The bundled Widevine CDM 4.10.3112.0 is covered by `chromium\158.0.8127.108\WidevineCdm\LICENSE`.
