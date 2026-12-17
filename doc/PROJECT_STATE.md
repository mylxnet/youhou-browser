# 项目状态与交接

> 版本：v1.0.4（启动兜底与全机单实例；已提交、已部署、已发布） · 作者：by Mr lin · 更新：2026-12-17

## 当前阶段

源码与测试已到 v1.0.4：修复本机从 zip 预览运行导致的问题——启动异常只记日志不弹窗、僵尸进程占着单实例互斥体；缺运行文件（如在压缩包预览中直接运行）没有「先完整解压再运行」指引；并按用户要求保持全机唯一单实例：互斥体固定为 `Local\YouhouApp.Browser`，无论程序放在哪个目录，同一时间只能打开一个实例（重复启动唤起已有窗口后退出）。现在启动失败弹「优猴浏览器」错误框并以退出码 1 退出、释放互斥体；缺文件提示明确写明缺少运行文件、先完整解压到普通文件夹并运行 `YouhouBrowser.exe`；半成品主窗口关闭时不再误写「保存配置失败」。Release 构建 0 警告 0 错误，`FileVersion 1.0.4.0`，ConsoleTests 20 组 / 237 项断言通过；临时目录真实场景验证弹窗、退出码 1、互斥体释放，以及另一目录启动 v1.0.4 新 exe 立即退出码 0、原实例不受影响。**已提交并推送 `main`（代码 `b5eb3df`、文档 `ef84259`），tag `v1.0.4` 已推送；正式 dist v1.0.4 已产出（`dist/YouhouApp-v1.0.4-win64/` 与同名 zip，260,224,400 字节，SHA256 `8099ACAF…03AB9F`）并完成解压副本冒烟；实战目录 `D:\mysoft\YouhouApp` 已替换 1.0.4 exe/README/NOTICE，`config.json` 哈希未变，部署冒烟退出码 0；GitHub Release v1.0.4 已发布（ID `486518776`，资产 `896252623`，非草稿/非预发布，digest 与本地一致）。**

## v1.0.4 启动兜底与全机单实例（2026-12-17）

**目标**：启动失败可见、可退出、不占锁；缺运行文件给出可操作提示；全机只允许一个实例，任意目录不例外。

**变更**

1. `App.xaml.cs`：单实例互斥体固定为 `App.MutexName` = `Local\YouhouApp.Browser`（全机当前用户会话内唯一），`OnStartup` 以它创建互斥体，已存在实例则 `NativeMethods.ActivateWindow("优猴浏览器")` 后 `Shutdown()`（退出码 0，不写配置与日志）；`OnStartup` 全程 try/catch，失败交 `ReportStartupFailure`：写错误日志 → 弹窗（标题「优猴浏览器」）→ `Shutdown(1)`，`OnExit` 在 `_ownsMutex` 为真时 `ReleaseMutex` 并 `Dispose`；
2. `App.xaml.cs`：新增 `BuildStartupFailureMessage`，`FileNotFoundException` / `FileLoadException` / `BadImageFormatException` / `DirectoryNotFoundException` 提示「启动失败：缺少运行文件，程序可能没有完整解压…请先把整个压缩包完整解压到普通文件夹，再运行解压目录中的 YouhouBrowser.exe…」并附原始错误详情；其他异常给通用启动失败提示；`DispatcherUnhandledException` 在主窗口不存在或不可见时使用同一提示并 `Shutdown(1)`；
3. `MainWindow.xaml.cs`：新增 `_constructed`（构造函数末尾置位），构造中途抛异常时 WPF 在 `Shutdown` 阶段仍会关闭半成品窗口，`OnClosing` 在未完成构造时直接返回、`OnClosed` 判空 `_titles`，避免启动失败日志中再出现误导性的「保存配置失败」；
4. 版本升至 1.0.4，`Launcher.csproj`（`Version` / `AssemblyVersion` / `FileVersion`）与 `app.manifest` 标识同步 1.0.4.0；`test/ConsoleTests` 新增「启动兜底与单实例」组；README、CHANGELOG、DESIGN、PROJECT 同步。

**完成清单**

- [x] 启动异常弹窗 + 退出码 1 + 释放互斥体
- [x] 缺运行文件提示（含「缺少运行文件」「完整解压」「YouhouBrowser.exe」与原始错误）
- [x] 全机唯一单实例：互斥体固定 `Local\YouhouApp.Browser`，任意目录第二份唤起已有窗口后退出
- [x] 半成品窗口关闭不误写「保存配置失败」
- [x] Release 构建 0 警告 0 错误，`FileVersion 1.0.4.0`
- [x] ConsoleTests 20 组 / 237 项断言通过，失败 0 项
- [x] 真实场景验证（临时目录，已清理）：缺 DLL 目录弹窗并保持响应；关闭弹窗退出码 1、日志含「启动失败」与「启动器退出，退出码 1」、无「保存配置失败」、不生成 `config.json`；再次启动仍能弹窗（互斥体已释放）；任一实例运行期间从另一目录启动 v1.0.4 新 exe 立即退出码 0，无窗口、无 config/logs，原实例保持运行
- [x] 提交本地 `main`（`b5eb3df`，含代码与文档）
- [x] 推送 `main`（`ef84259`）与 tag `v1.0.4`，创建 GitHub Release v1.0.4（Release ID `486518776`，资产 `YouhouApp-v1.0.4-win64.zip` ID `896252623`，非草稿/非预发布，GitHub digest `sha256:8099acaf...03ab9f` 与本地一致）
- [x] 重打正式 dist v1.0.4：`dist/YouhouApp-v1.0.4-win64/` 与同名 zip（282 个文件，260,224,400 字节，SHA256 `8099ACAF196EFFCF5B898A9A43C23D12E1DBA74C5C4B0DAE90F0DF2CC103AB9F`），包结构校验与解压副本冒烟通过
- [x] 替换实战目录 `D:\mysoft\YouhouApp`（exe、`.config`、`README.txt`、`LICENSES/NOTICE.txt`；备份 `D:\mysoft\YouhouApp-backup-20261217-2238-v1.0.3-pre-v1.0.4`；`config.json` 哈希未变；部署冒烟退出码 0）

**验证记录**

| 项目 | 结果 |
|---|---|
| `dotnet build src/Launcher/Launcher.csproj -c Release` | 成功，0 警告 0 错误 |
| 产物版本 | `FileVersion 1.0.4.0` |
| ConsoleTests | 通过 237 项，失败 0 项（含新增「启动兜底与单实例」） |
| 场景 A：仅 exe + `.config`（缺 `Newtonsoft.Json.dll`） | 弹出「优猴浏览器」错误框并保持响应；日志记录「启动失败：System.IO.FileNotFoundException … Newtonsoft.Json」及 `ConfigService.Load` ← `MainWindow..ctor` ← `StartLauncher` ← `OnStartup` 栈；关闭后退出码 1、日志「启动器退出，退出码 1」、无「保存配置失败」、无 `config.json`；重启再次弹窗（注：该场景在互斥体改为固定名称前的临时目录构建上实测，启动兜底代码路径未变） |
| 场景 B：多目录全局单实例 | 已有 `dist\YouhouApp-v1.0.3-win64\YouhouBrowser.exe`（PID 2888）运行时，从另一目录启动 v1.0.4 新 exe：立即退出码 0，无窗口、无 config/logs/data 生成，原实例保持运行 |
| 正式 dist v1.0.4 | 282 个文件，zip 260,224,400 字节，SHA256 `8099ACAF196EFFCF5B898A9A43C23D12E1DBA74C5C4B0DAE90F0DF2CC103AB9F`；无 config/profiles/data/ext/logs；含 `chromium/chromium.exe` 与 `WidevineCdm/LICENSE`；`unzip -t` 无错误；包内 exe SHA256 `6A7DC021C06CD1C7DCD4C22092CACA6F12A525FD133B0A8013B0B6999BCBD7E0`（`FileVersion 1.0.4.0`，`ProductVersion 1.0.4+b5eb3df…`） |
| 解压副本冒烟 | 启动日志 v1.0.4、内核已就绪、沙箱读取权限就绪、启动检查完成；窗口标题「优猴浏览器」；运行中从 dist 目录启动第二份立即退出码 0 且 dist 保持干净；正常关闭退出码 0、残留 0 |
| 实战目录部署 | `D:\mysoft\YouhouApp` exe 已替换为 `6A7DC021…BCBD7E0`，`config.json` 哈希仍为 `04F77107…D7AA`，data/profiles/ext/logs 未改动；部署冒烟日志含 v1.0.4、内核已就绪、沙箱权限就绪、配置已加载、扩展 3 个脚本、启动检查完成，关闭退出码 0、残留 0 |
| GitHub Release v1.0.4 | tag `v1.0.4` 已推送；Release ID `486518776`，非草稿/非预发布，published_at `2026-12-17T14:39:06Z`；资产 `YouhouApp-v1.0.4-win64.zip` ID `896252623`，state `uploaded`，260,224,400 字节，digest `sha256:8099acaf…03ab9f` 与本地一致；下载地址 https://github.com/mylxnet/youhou-browser/releases/download/v1.0.4/YouhouApp-v1.0.4-win64.zip |

## v1.0.3 DRM（Widevine）与注入迁移（2026-12-06）

**目标**：让随包内核可播放 Widevine 加密视频，同时保持多身份档案与油猴脚本注入；不依赖目标机浏览器。

**变更**

1. 内核：官方 Chrome 158.0.8127.108 便携副本，目录结构同前，主程序仍为 `chromium.exe`；含 H.264/AAC 与 `WidevineCdm 4.10.3112.0`（host 10/11，cenc/cbcs）；
2. 扩展加载：品牌版 Chrome 移除 `--load-extension`，改为 `--remote-debugging-port=0` 空启动 → 读取档案目录 `DevToolsActivePort`（仅 127.0.0.1）→ `Extensions.loadUnpacked` → `Page.navigate`；复用已运行进程时仍直接带网址拉起；
3. 安装完成信号：`ManifestService` 生成的扩展带空后台 `bg.js`；`DevToolsClient` 轮询 target 列表等待 `chrome-extension://<id>/` 出现（≤5 s）后再导航，超时记警告并照常开站；
4. 新增 `DevToolsClient`（加载扩展、解析端口文件、导航）；`BrowserLauncher` 去掉两段式等待与新档案特判，统一为“空启动 + 注入 + 导航”；
5. 版本升至 1.0.3，`app.manifest` 标识 1.0.3.0；ConsoleTests 启动参数断言改为 `--remote-debugging-port=0`、新增端口文件解析断言。

**完成清单**

- [x] 便携 Chrome 158 副本改名 `chromium.exe`，headless/headful 均验证 Widevine 播放
- [x] CDP 注入扩展在全新档案与 161 档案副本上生效（`data-ext=ok`、`window.__yhExt=ok`）
- [x] 定位并修复 `loadUnpacked` 早返回导致的半安装/注入失效（后台 target 信号）
- [x] 构建 0 警告 0 错误，ConsoleTests 19 组 / 229 项断言通过
- [x] 实战目录替换 exe、内核、`LICENSES/NOTICE.txt` 与 `README.txt`，配置/档案未改动
- [x] 实战启动冒烟：版本、内核就绪、沙箱权限、扩展生成、退出码 0
- [x] 产出正式 dist v1.0.3：`dist/YouhouApp-v1.0.3-win64/` 与同名 zip（282 个文件，527.8 MB；zip 260,223,618 字节，SHA256 `C2114E3A03ED627F6185192683F6488486EC1ACB3D924577A63D63451A233A56`）
- [x] 包结构校验：282 条目、无 config/profiles/data/ext/logs、含 `chromium/chromium.exe` 与 `WidevineCdm/LICENSE`；exe SHA256 与实战一致（`5B782908...4A29F`）
- [ ] 解压副本启动冒烟（单实例互斥被运行中的实战实例占用，待关闭后补测）
- [ ] 真实站点视频（含 DRM）与登录态沿用人工验收
- [x] 提交并推送 `main`（`ba919e8`）；tag `v1.0.3` 与 GitHub Release 已发布（Release ID `471222775`，资产 `841106932`）

## v1.0.2 视频内核替换（2026-12-06）

**目标**：让随包内核直接播放培训站点视频，不依赖目标机已装 Edge/Chrome；保持多身份档案、脚本注入与便携打包不变。

**变更**

1. 内核：Chrome for Testing 161.0.8204.0（Win x64），主程序重命名为 `chromium.exe`，目录结构与启动参数不变，原 161.0.8203.0 档案可直接沿用；
2. 新增 `KernelSecurityService`：检测/授予 `ALL APPLICATION PACKAGES (S-1-15-2-1)` 对内核目录的 `(OI)(CI)(RX)`；`App.xaml.cs` 启动检查与 `BrowserLauncher` 开站前调用；已有权限时记日志「内核沙箱读取权限已具备」；
3. 缺内核提示、打包警告措辞改为「Chrome 便携内核」；版本升至 1.0.2，`app.manifest` 标识 1.0.2.0；
4. `ConsoleTests` 新增「内核沙箱权限」组（临时 `chromium.exe`，两次 `EnsureReadable` 均为真）；
5. README、CHANGELOG、DESIGN、PROJECT、PROJECT_STATE 与部署目录 `LICENSES/NOTICE.txt`、`README.txt` 同步到 CfT 161 与 v1.0.2。

**完成清单**

- [x] 内核下载、能力验证（H.264/AAC、MSE、真实 MP4、扩展注入）
- [x] ACL 服务实现、接入启动与开站流程
- [x] 构建 0 警告 0 错误，ConsoleTests 19 组 / 225 项断言通过
- [x] 部署前备份旧内核：`D:\mysoft\YouhouApp-backup-20261206-211500-v1.0.1-kernel-161.0.8203.0`
- [x] 实战目录替换 exe 与内核，配置/档案/脚本未改动
- [x] 实战启动冒烟：版本、权限日志、配置 3 身份/3 站点/4 脚本、退出码 0
- [ ] 真实站点视频播放与登录验收（含 DRM 判断）
- [ ] 提交/推送、dist/tag/Release（待授权）

## v1.0.1 脚本注入兼容修复（2026-12-06）

**目标**：让与油猴兼容的脚本（含顶层 `return`、顶层变量声明等）在内置内核中行为与 Edge + 油猴一致。

**变更**

1. `ScriptLibraryService`：同步前把脚本包装为 `(function () {\n ... \n})();\n`，剥离源文件 UTF-8 BOM，无 BOM 写入；重复同步按包装后内容比对；
2. `ConsoleTests`：更新 `TestScriptSync` 期望值为包装形式，新增顶层 `return` 脚本同步断言；
3. `Launcher.csproj` / `app.manifest`：版本 1.0.1 / 1.0.1.0；
4. README、CHANGELOG、PROJECT_STATE 同步。

**完成清单**

- [x] 包装实现与测试更新
- [x] Release 构建 0 警告 0 错误，ConsoleTests 19 组 / 223 项断言通过
- [x] 产品代码临时目录实测：真实脚本原文件报 `Illegal return statement`，包装后编译通过
- [x] 部署前备份：`D:\mysoft\YouhouApp-backup-20261206-195300-v1.0.0-pre-v1.0.1`
- [x] 实战目录替换 1.0.1 exe，配置与用户数据未改动
- [x] 实战 `ext/scripts` 三个启用脚本包装并通过编译
- [ ] 新 exe 启动冒烟（需关闭当前运行的旧启动器后重开）
- [ ] 提交/推送、dist/tag/Release（待授权）
- [ ] 目标机/U 盘与真实业务站点重新登录验收

## v1.0.0 启动器更名与实战目录更新（2026-12-06）

**目标**：把用户可见的 `Launcher.exe` 改为更直观的 `YouhouBrowser.exe`，按大版本发布，并更新实战目录且不破坏用户配置、档案与脚本。

**变更**

1. `Launcher.csproj`：`AssemblyName` 改为 `YouhouBrowser`，`Version` 1.0.0，`AssemblyVersion`/`FileVersion` 1.0.0.0；项目文件与根命名空间不变；
2. `app.manifest`：程序集标识改为 `YouhouApp.Browser`；
3. `App.xaml.cs`：单实例互斥体改为 `Local\YouhouApp.Browser`；
4. `PortablePackageService`：打包白名单改为 `YouhouBrowser.exe` / `YouhouBrowser.exe.config`，包内说明同步；
5. `ConsoleTests`：打包夹具、白名单断言与 zip 顶层启动器断言同步；
6. README、CHANGELOG、DESIGN、PROJECT、PROJECT_STATE 与部署目录 `README.txt`、`LICENSES/NOTICE.txt` 更新到新文件名与 v1.0.0。

**完成清单**

- [x] 代码更名、版本升级与打包白名单同步
- [x] Release 构建 0 警告 0 错误，产物 `YouhouBrowser.exe`，FileVersion 1.0.0.0
- [x] ConsoleTests 19 组 / 221 项断言通过
- [x] 部署前轻量回滚备份：`D:\mysoft\YouhouApp-backup-20261206-191905-v0.7.0-pre-v1.0.0`
- [x] 实战目录替换 `YouhouBrowser.exe` / `.config`，移除旧 `Launcher.exe` / `.config`
- [x] `config.json`、`data/`、`profiles/`、`ext/`、`logs/` 保留，配置哈希不变
- [x] 实战目录新 exe 冒烟：窗口、日志、版本、退出码与无残留均通过
- [x] 提交并推送 v1.0.0（`ae7b8d6`，`main`）
- [x] 产出正式 dist v1.0.0：`dist/YouhouApp-v1.0.0-win64/` 与同名 zip
- [x] zip 完整性与解压副本启动冒烟
- [x] 创建 GitHub Release v1.0.0 并上传正式 zip（Release ID `471135377`，资产 ID `840688805`）
- [ ] 目标机/U 盘与真实业务站点重新登录验收

**验证记录**

| 项目 | 结果 |
|---|---|
| Release 构建 | 0 警告 0 错误；`src/Launcher/bin/Release/net48/YouhouBrowser.exe` |
| ConsoleTests | 19 组 / 221 项断言通过 |
| 产物版本 | FileVersion 1.0.0.0，ProductVersion `1.0.0+8072e7c...` |
| 部署前备份 | `D:\mysoft\YouhouApp-backup-20261206-191905-v0.7.0-pre-v1.0.0` |
| 实战目录部署 | `YouhouBrowser.exe` 175,104 字节，SHA256 `E429BBED...64BB88`；`.config` 174 字节 |
| 配置保持 | 部署前后 `config.json` SHA256 均为 `DD6CDAFB...A03F6F` |
| 目录保持 | `data/`、`profiles/`（2 个站点档案）、`ext/`、`logs/` 保留 |
| 启动冒烟 | 窗口标题「优猴浏览器」；日志 v1.0.0；配置 3 身份 / 2 站点 / 4 脚本；扩展复制 4 个脚本；退出码 0；无残留进程 |
| 旧文件 | 已移除 `Launcher.exe` 与 `Launcher.exe.config`，回滚备份保留 |
| 提交与推送 | `ae7b8d6` 已推送至 `origin/main` |
| 正式 dist | `dist/YouhouApp-v1.0.0-win64/`：267 个文件（内核 259）；无 config/profiles/data/ext/logs/debug.log；启动器 SHA256 `E429BBED...64BB88` |
| 正式 zip | `dist/YouhouApp-v1.0.0-win64.zip`：494,309,568 字节，SHA256 `17140DB9...AED16`；`unzip -t` 无错误；274 个条目（267 文件 + 目录） |
| 解压副本冒烟 | 从 zip 解压启动：窗口出现，日志 v1.0.0，默认配置与 `ext/manifest.json` 生成，退出码 0，无残留 |
| GitHub Release | `v1.0.0` 已创建，非草稿/非预发布；Release ID `471135377`；资产 ID `840688805`；资产大小 494,309,568 |
| Release 下载校验 | 下载地址 https://github.com/mylxnet/youhou-browser/releases/download/v1.0.0/YouhouApp-v1.0.0-win64.zip；HTTP 200，`Content-Length` 494,309,568，GitHub digest 与本地 SHA256 一致 |
| 未验证 | 目标机/U 盘启动、真实业务站点重新登录、脚本注入 |

## 前轮：文档重新定位（v0.7.0，2026-12-06）

**决定**：产品主要功能已从“脚本增强”转为“同一站点多身份隔离登录”；油猴脚本保留为可选增强。

**调整**

1. README：标语、阶段徽章、是什么、特性表、截图顺序、快速开始、技术栈、数据隐私、常用操作与英文段均改为身份优先；
2. DESIGN：顶部定位、背景目标、主线与增强说明、启动功能优先级、脚本章节标题与版本历史改为身份为主；
3. PROJECT：交付目标、核心模块引言、界面优先级与 v0.7.0 实现记录改为身份为主；
4. PROJECT_STATE 与 CHANGELOG：记录定位调整、提交与部署状态；
5. 部署目录 `README.txt` 已补「多身份（主功能）」与「脚本（可选增强）」说明，未改代码与配置结构。

**未改**：代码、打包逻辑、配置 schema 与数据结构。

## v0.7.0 功能开发：内置便携打包（2026-12-06）

**目标**：按已确认的便携打包方案，把已配置好的站点、身份、脚本与内核做成 zip，复制到其他电脑或 U 盘即可运行；清理无关文件，确保解压后站点和脚本正常可用。

**过程与步骤**

1. 新增 `PortablePackageService`：按白名单构建打包计划，校验启动器文件、内核、脚本大小与 SHA256，统计站点/身份/脚本数量与总体积；
2. 脚本只收集 `config.json` 引用的文件，未被引用的孤儿脚本、`profiles/`、`logs/`、`data/backup/`、`ext/` 与缓存一律排除；
3. 配置以 `JObject` 快照写入包内，逐条移除脚本的本机 `sourceFile`，保持其余字段与当前配置一致；
4. 生成 `README-PACKAGE.txt`，说明解压运行、重新登录、系统要求、许可与保密提示；
5. 压缩使用 `ZipArchive`（ZIP64、UTF-8 文件名、1 MB 流式复制），写 `.partial` 临时文件后原子改名，并计算最终 SHA256；检查输出位置与磁盘剩余空间，支持取消且不留半成品；
6. 新增 `PackageWindow` 对话框：摘要、预估体积、警告、可编辑保存路径、进度、结果、打开文件夹与取消；主窗口顶栏「设置」替换为「打包」；
7. 版本升至 0.7.0，控制台测试补打包用例，README/CHANGELOG/DESIGN/PROJECT/状态文档同步。

**完成清单**

- [x] 顶栏「设置」替换为「打包」，打开打包对话框
- [x] 白名单打包：启动器、DLL、内核、许可证、配置引用脚本、配置快照、包内说明
- [x] 默认排除登录档案、日志、备份、扩展缓存与未引用脚本
- [x] 配置快照移除 `sourceFile`，包内无本机绝对路径
- [x] 脚本存在性/大小/SHA256 校验；缺文件、缺内核时阻止打包
- [x] 进度、取消、空间检查、`.partial` + 原子改名、结果 SHA256
- [x] Release 构建 0 警告 0 错误；19 组 / 221 项断言
- [x] UI Automation：打开对话框、摘要正确、设置路径、完成打包、包内配置去本机路径、退出码 0
- [x] README/CHANGELOG/DESIGN/PROJECT/状态文档更新
- [x] 完整内核（约 1.1 GB）临时包：494,634,057 字节、273 条目、SHA256 `4E57313D42A273A5FF2D3A916498998A1F28C84F4A4AA306993BC9DC54B88BE4`
- [x] 完整包解压副本启动：v0.7.0、身份 3 / 站点 2 / 脚本 4、扩展复制 4、退出码 0
- [ ] 目标机/解压副本打开真实站点并重新登录
- [x] 提交并推送 v0.7.0（`a75073d`）
- [x] 部署到 `D:\mysoft\YouhouApp`（保留 config/data/profiles）并完成本机验收
- [x] 产出正式 dist v0.7.0：`dist/YouhouApp-v0.7.0-win64/` 与同名 zip（267 个文件，494,309,545 字节，SHA256 `E1098BC6...931F20`）

**验证记录**

| 项目 | 结果 |
|---|---|
| Release 构建 | 0 警告 0 错误，FileVersion 0.7.0.0 |
| ConsoleTests | 19 组 / 221 项断言通过 |
| UI Automation（dummy） | 顶栏「打包」→ 摘要「站点 2 个 / 身份 2 个」→ 设置路径 → 生成 zip → 退出码 0 |
| UI Automation（完整内核） | 摘要「站点 2 个 / 身份 3 个 / 脚本 4 个（启用 4 个）」；待打包 1.08 GB；生成 494,634,057 字节 zip |
| 完整包内容 | 273 条目；4 个脚本、内核齐全；无 profiles/logs/backup/ext/`config.bak`；配置 2 站点 / 3 身份 / 4 脚本 |
| 配置快照 | 无 `sourceFile`、无 `D:\mysoft` 本机路径 |
| 解压副本启动 | 窗口标题「优猴浏览器」；日志 v0.7.0；配置 3/2/4；扩展复制 4；退出码 0 |
| 提交与推送 | 提交 `a75073d`；远程 `main` 同步 |
| 部署 | `D:\mysoft\YouhouApp\Launcher.exe` FileVersion 0.7.0.0，SHA256 `B22CAEA9...DF77C`；`config.json` 哈希不变（`DD6CDAFB...A03F6F`）；profiles 2 个 / 脚本 4 个 |
| 部署前备份 | `D:\mysoft\YouhouApp-backup-20261206-183336-v0.6.6-pre-v0.7.0` |
| 部署冒烟 | 窗口「优猴浏览器」；「打包」可用；摘要站点 2 / 身份 3 / 脚本 4（启用 4）；预估 1.08 GB / 496.1 MB；退出码 0、无残留 |
| 正式 dist | 267 个文件（内核 259）；zip 494,309,545 字节，SHA256 `E1098BC6...931F20`；无 config/profiles/data/ext/logs/debug.log；`unzip -t` 无错误 |
| dist 解压冒烟 | 从 zip 解压后启动：窗口出现，日志 v0.7.0，config 与 ext/manifest.json 生成，退出码 0，无残留 |
| 未验证 | 目标机解压打开真实业务站点并重新登录 |

## 前轮：界面重排 v0.6.6（2026-12-06）

**目标**：按已确认的 B 方案，把脚本从「左栏标签页」改为「主窗口内整页管理」，让主界面以站点为主，同时保留上传、编辑、删除等完整操作。

**过程与步骤**

1. 主窗口结构拆为 `SitesRoot` 与 `ScriptsPage` 两层，同一行内整页切换；删除 `TabSites`/`TabScripts` 及 `TabRadio` 样式；
2. 顶栏加「脚本」按钮与数量徽标，激活时高亮；「‹ 返回站点」回到站点页；
3. 脚本页重排：头部统计「共 N 个 · M 启用」、工具栏「上传脚本/新建脚本/编辑/启用禁用/删除」、五列表格（名称与文件、版本、匹配、状态、导入时间）、空状态与底部「启用 N · 已禁用 M」；
4. 复用 `ImportScripts_Click`、`NewScript_Click`、`EditScript_Click`、`ToggleScript_Click`、`DeleteScript_Click` 与双击编辑；`RefreshScriptList` 同步徽标与统计，`ScriptRow` 增加匹配数与导入时间；
5. 因本机已有 v0.6.5 单实例在运行，未关闭用户实例；在 `_scratch/ui-harness` 建立临时 WPF 宿主加载 `MainWindow` 与样式，用 UI Automation 完成实机验证并截取新界面；
6. 版本升至 0.6.6，更新 README 截图与 CHANGELOG/DESIGN/PROJECT/状态文档。

**完成清单**

- [x] 取消左栏标签页，站点列表常驻主界面
- [x] 顶栏「脚本」入口 + 数量徽标，整页切换与返回
- [x] 脚本页工具栏、五列表格、统计与空状态
- [x] 上传/新建/编辑/启停/删除复用既有逻辑，双击编辑保留
- [x] 版本号升至 0.6.6
- [x] Release 构建 0 警告 0 错误；18 组 / 182 项断言
- [x] UI Automation：进入脚本页、统计「共 4 个 · 3 启用」、4 行渲染、禁用后变 2 启用、恢复、返回站点
- [x] README/CHANGELOG/DESIGN/PROJECT/状态文档与截图更新
- [x] 重打 v0.6.6 便携包目录与 zip，目录包与解压副本冒烟通过
- [x] 提交并推送 v0.6.6（`cbc0aa6`）
- [x] 部署到 `D:\mysoft\YouhouApp`（v0.6.3 → v0.6.6，保留 config/data/profiles）并完成本机验收
- [ ] 目标机与真实业务站点验收

**本轮交付物**

| 版本 | 路径 | 大小（字节） | SHA256 |
|---|---|---|---|
| v0.6.6 | `dist/YouhouApp-v0.6.6-win64.zip` | 481,748,962 | `6D55F7EE58664B1795747BCC2C17AE3E017490D9AF4056FBE19066E28284E981` |

截图：`doc/images/launcher-sites.png`、`launcher-scripts.png`、`launcher-scripts-disabled.png`。

## 前轮：品牌统一 v0.6.5（2026-12-06）

**目标**：把产品对外显示名由「优猴桌面版」统一为「优猴浏览器」，界面、元数据、扩展与文档一致，内部标识不变。

**过程与步骤**

1. 在仓库内检索「优猴工具」无命中，按用户意图落到当前对外品牌「优猴桌面版」；
2. 全量替换源文件与文档中的「优猴桌面版」→「优猴浏览器」：`App.xaml.cs`、`Launcher.csproj`、`MainWindow.xaml/.cs`、`ManifestService.cs`、`MainViewModel.cs`、README、DESIGN、PROJECT、状态文档与两个界面原型；
3. 版本号 0.6.4 → 0.6.5（Version/AssemblyVersion/FileVersion）；
4. Release 构建与 182 项断言回归；用 WPF UI Automation 核对窗口名、产品名与文件版本；
5. 无内核运行时打开站点触发扩展重建，核对生成的 `ext/manifest.json` 名称与描述已更新；
6. 重打便携包目录与 zip，目录包与解压副本各启动一次冒烟；
7. 项目改为 MIT 开源：新增根目录 `LICENSE`，README 许可段与英文段同步，便携包内附 `LICENSE.txt` 并重打 zip；
8. 文档补 v0.6.5 记录并提交。

**完成清单**

- [x] 源码/界面/manifest/文档「优猴桌面版」→「优猴浏览器」
- [x] 版本号升至 0.6.5
- [x] Release 构建 0 警告 0 错误；18 组 / 182 项断言
- [x] UI Automation：窗口名/产品名「优猴浏览器」，FileVersion 0.6.5.0，退出码 0
- [x] 生成 manifest 名称与描述已更新
- [x] 内部标识（程序集名、包名、数据目录）保持 YouhouApp
- [x] 项目改为 MIT 开源，新增 LICENSE 并随包附带
- [x] 重打 v0.6.5 便携包目录与 zip，并分别冒烟
- [x] 提交 v0.6.5

**本轮交付物**

| 版本 | 路径 | 大小（字节） | SHA256 |
|---|---|---|---|
| v0.6.5 | `dist/YouhouApp-v0.6.5-win64.zip` | 481,747,973 | `2F7CAE5092040121E28F81FFEFFB413F23613DA23DBD1BA50C369ABCE70CB9FB` |

## 前轮：脚本编辑器 v0.6.4（2026-12-06）

**目标**：让使用者不离开启动器就能粘贴 `.user.js`、保存并应用到内置内核，同时不绕过既有的解析、备份与同名冲突规则。

**过程与步骤**

1. 先做独立 HTML demo（`prototype/script-editor-demo.html`）确认信息层级：左侧代码、右侧解析结果、底部状态与保存；
2. 用 `ImportService.ImportText` 复用既有解析/落盘流程；`ImportParsed` 增加可选 `targetEntry`，编辑时定向更新原条目；
3. 新增 `ScriptEditorWindow`：行号、UTF-8 无 BOM 提示、行数/体积、载入示例/清空、Ctrl+S、实时校验与元数据预览；
4. 脚本页增加「新建脚本/编辑」与双击编辑；编辑读取源文件失败时提示并留在列表；
5. 编辑保存保留 `enabled`/`order`，改名撞其他脚本返回 E-IMP-023；新建同名仍弹覆盖/另存/取消；
6. 打开站点前若无内核运行则重建扩展与 manifest，使改动在下次打开站点时生效，而不必重启启动器；
7. 测试补到 18 组 / 182 项断言，并用 WPF UI Automation 实跑新建、非法输入、编辑保存。

**完成清单**

- [x] 编辑器新建/编辑、行号、实时校验、元数据预览
- [x] 保存复用校验/备份/冲突；编辑保留启停与排序
- [x] 名称撞车 E-IMP-023；同内容幂等
- [x] 无内核运行时打开站点前重建扩展
- [x] Release 构建 0 警告 0 错误；18 组 / 182 项断言
- [x] WPF 界面实测新建、编辑、非法输入禁用保存；退出码 0
- [x] 文档与版本号同步到 v0.6.4
- [x] 重打 v0.6.4 便携包目录与 zip，并分别冒烟
- [x] 提交 v0.6.4
- [ ] 目标机与真实业务站点验收

**本轮交付物**

| 版本 | 路径 | 大小（字节） | SHA256 |
|---|---|---|---|
| v0.6.4 | `dist/YouhouApp-v0.6.4-win64.zip` | 481,747,136 | `97F4918CE3B561A842AA54045AC79ACA2FCC001D4D8DF93D4B5C2A00D59419E1` |

## 前序收尾：v0.6.1～v0.6.3（2026-12-06）

**目标**：在 v0.6.0 基础上完成界面易用性调整、任务栏身份标识和可交付便携包，并核对已有部署的升级方式。

**过程与步骤**

1. 评估「设置」按钮：确认当前只是禁用占位（`IsEnabled=False`），`logKeepDays` 仅存配置、尚无清理实现；本轮不改代码。
2. v0.6.1 便携包：把 M7 交付物定稿为 `exe + config + Newtonsoft.Json.dll + chromium/ + LICENSES/ + README.txt`；修复新档案首启时导航命令早于实例通道就绪导致的空白页（`WaitForWindow` 后等 1.5 秒）；目录包与 zip 解压副本分别实跑。
3. v0.6.2 默认站点页：左栏标签改为「站点」在前、「脚本」在后，启动调用 `ShowSites()`；UI Automation 验证默认选中站点页；便携包重打。
4. v0.6.3 任务栏身份名：
   - 先澄清「浏览器名称」指任务栏图标悬停名称，即窗口标题，不是网页标题；
   - 新增 `WindowTitleService`，每 600ms 给已登记档案的可见顶层窗口补写 ` - 身份名`；
   - `AppendIdentity` 保证幂等；身份重命名时替换旧后缀，不叠加；
   - `BrowserLauncher.Launch` 传入身份显示名，`ProcessRegistry` 提供运行中快照；
   - 用本地页模拟页面换标题，验证身份名自动补回；正式 zip 包再启动冒烟。
5. 交付核对：Release 构建 0 警告 0 错误；控制台测试 17 组 / 164 项断言；核对 `D:\mysoft\YouhouApp`（v0.6.2）与 v0.6.3 包，`Launcher.exe.config`、`Newtonsoft.Json.dll`、`chromium.exe` 哈希一致，配置 schema 均为 3，升级只需替换 `Launcher.exe`。
6. 文档同步：CHANGELOG、README、DESIGN、PROJECT、PROJECT_STATE 更新到 v0.6.3，并记录本次收尾信息。

**今日完成清单**

- [x] 确认「设置」按钮为占位，未接入功能
- [x] 标签顺序对调，启动默认进入站点页（v0.6.2）
- [x] 窗口标题（任务栏悬停名称）追加身份名并自动补回（v0.6.3）
- [x] 新增标题拼接/去重/重命名单元断言
- [x] Release 构建、164 项断言、真实内核验证通过
- [x] 产出 v0.6.1/v0.6.2/v0.6.3 便携包目录与 zip
- [x] v0.6.3 正式 zip 包解压启动冒烟通过
- [x] 核对已有部署升级路径与文件差异
- [x] 文档与版本号同步
- [x] 合并提交 v0.6.1 + v0.6.2 + v0.6.3（`9d87540`）
- [ ] 把 v0.6.3 的 `Launcher.exe` 替换到 `D:\mysoft\YouhouApp`（待执行）
- [ ] 目标机与真实业务站点双账号验收

**今日交付物**

| 版本 | 路径 | 大小（字节） | SHA256 |
|---|---|---|---|
| v0.6.1 | `dist/YouhouApp-v0.6.1-win64.zip` | 494,290,751 | `5ED421E34223802C0B9DA9FD204C89E6FF58D83D70F3C758BB5E4AAF65BBF013` |
| v0.6.2 | `dist/YouhouApp-v0.6.2-win64.zip` | 494,290,756 | `3DBBA3FF287837B13F906A625037F814CC79AD9F97FC51949A5B413ABBB3CC2B` |
| v0.6.3 | `dist/YouhouApp-v0.6.3-win64.zip` | 494,292,057 | `B6847826B9FCF89A5AF3D3A35A3F7D676D39A3C8E19B920A3891A17671E40938` |

**风险与遗留（截至 v1.0.0）**

- 身份名在页面换标题后最多约 600ms 内恢复，期间任务栏悬停可能短暂缺少身份名；
- 便携包只做了启动与打包冒烟，未在包内打开业务站点做完整登录验收；
- v0.6.1～v0.6.3 已合并提交为 `9d87540`，未推送、未打标签；
- v1.0.0 已部署到实战目录，正式 dist v1.0.0 已产出并完成 zip 完整性、解压启动冒烟；
- v1.0.3 已部署到实战目录；正式 dist v1.0.3 已产出（干净发行，不含配置/档案），zip 结构与哈希已核对，副本启动冒烟因单实例互斥未做；
- v1.0.3 已推送 `main`、打 tag 并创建 GitHub Release，zip 资产大小与 digest 已核对；
- v1.0.4 已部署到实战目录，正式 dist 与 GitHub Release 已发布（Release ID `486518776`，资产 `896252623`），zip 大小与 digest 已核对；
- `dist/` 下保留旧版本包，尚未清理；
- 跨机/跨 Windows 用户拷贝时登录态受 DPAPI 绑定限制，需重新登录；个人便携包默认不含 profiles，目标机首次打开站点必须重新登录。

**下一步**

1. 真实站点验收：在 `D:\mysoft\YouhouApp` 用 1.0.4 + Chrome 158 内核打开培训站点，验证视频播放（含 DRM）与脚本注入；
2. 目标机/U 盘验收：用 `dist/YouhouApp-v1.0.4-win64` 或带配置的个人包打开业务站点、重新登录并验证视频与脚本；
3. 视反馈进入 M6：完整界面状态机、错误提示、「立即重启内核」与 `.zip` 批量导入。

## 已完成

1. 技术选型：便携内核（v1.0.3 起为 Chrome 158，含 Widevine）+ MV3 扩展（CDP 注入）+ .NET Framework 4.8 WPF 启动器；
2. 设计方案 `doc/DESIGN.md`、实现层方案 `doc/PROJECT.md`；
3. 界面原型 `prototype/index.html`；真实脚本 gkexam v0.8.1 校验通过；
4. M1：启动器骨架、路径探测、日志、单实例、图标、README/CHANGELOG；
5. M2：
   - `config.json` schema v3，原子写入（`.tmp` → `File.Replace` → `.bak`），损坏备份与配置自动修复；
   - 站点管理：添加/编辑/删除，名称/网址/身份校验；同一网址可建多个入口；
   - 身份管理：新增/重命名/删除；拦截最后一个身份与被引用身份；档案移入 `data/backup/deleted-profiles/`；
   - 打开站点：按站点绑定身份拼装 `--user-data-dir` / `--remote-debugging-port=0`，CDP 加载扩展后导航；同身份复用进程；
   - 退出：有内核在跑时二次确认，宽限后 `taskkill /T /F`；
   - 顶部身份下拉持久化 `lastIdentity`，`管理` 打开身份管理窗口；
   - `test/ConsoleTests`：8 组 / 58 项断言全部通过；
6. M3：
   - `UserscriptParser`：≤ 2 MB、UTF-8 无 BOM、标准头部、`@name`、http/https `@match`、拒绝正则 `@include`、`@grant` 仅 `none`、拒绝 `@require`、`@run-at` 归一；错误码 E-IMP-001～022；
   - `s_<sha8>.user.js` 哈希命名与 SHA256；版本逐段数值比较；
   - `ImportService`：同内容幂等跳过；同名冲突弹窗「更新覆盖 / 另存新条目 / 取消」；更高版本默认覆盖；
   - `ScriptStorage`：原子写；覆盖前备份并保留 3 份；删除脚本移入 `data/backup/deleted/`；
   - 脚本页：列表（名称/版本/匹配数/状态）、导入、禁用/启用、删除；浏览器运行时状态栏提示待生效；
   - 修复小于 1 KB 的脚本日志显示为「0 KB」；
   - `test/ConsoleTests`：14 组 / 116 项断言全部通过，含真实 gkexam 回归；
7. M4：
   - `ScriptLibraryService`：启用脚本同步到 `ext/scripts/`，内容比较后按需复制，原子替换；清理不在集合中的 `.user.js`；缺失源文件给警告；
   - `ManifestService`：生成最小 MV3 manifest，`content_scripts` 按 start→end→idle、组内按 `order` 排序，字段含 `matches`、`js`、`run_at`、`world: MAIN`；UTF-8 无 BOM；
   - 启动编排：配置加载后生成扩展并写日志（启用/复制/清理数）；内核运行中跳过；运行中改动待下次启动生效；
   - `test/ConsoleTests`：17 组 / 149 项断言全部通过；
   - 界面截图更新为 v0.4.0。
8. M5（内核接入，v0.5.0）：
   - 官方 Chromium 快照 161.0.8203.0（Win x64）放在 `Launcher.exe` 同级 `chromium\`，体积约 1.1 GB，不入库；
   - 真实注入：扩展加载成功，`world: "MAIN"` 脚本执行，测试页标题 `UH-INJECTED` + 绿色 `INJECTED-OK` 标记；
   - 首次启动兜底：新档案第一次启动会丢弃命令行网址，改为先起窗口、再复用同一档案打开网址；已有档案直接带网址；
   - 修复日志列表同步 `ScrollIntoView` 在布局中重入导致的 ItemsControl 异常与启动器退出，改为 Background 优先级异步滚动；
   - 异常与退出日志：`AppDomain.UnhandledException`、`OnExit` 落盘。
9. M5.1（站点隔离，v0.6.0）：
   - 档案粒度改为站点×身份：`profiles/<siteId>/<identityId>`，档案键 `siteId/identityId`；
   - 同档案复开复用进程，在已开窗口新标签打开（不再强制 `--new-window`，避免新窗口落到屏幕外）；
   - 删除站点前拦截该站点运行中的档案；删除后整站档案移入 `data/backup/deleted-sites/`；
   - 删除身份时清理各站点遗留同名档案至 `data/backup/deleted-profiles/`；
   - 取消 `%LOCALAPPDATA%` 回退，程序目录不可写即报错退出；
   - `test/ConsoleTests`：17 组 / 160 项断言；真实内核双入口隔离实测通过。
10. M7（便携包，v0.6.1）：
   - 产出 `dist/YouhouApp-v0.6.1-win64/`（exe + config + Newtonsoft.Json.dll + `chromium/` + `LICENSES/` + `README.txt`）与 zip（494,290,751 字节，SHA256 `5ED421E3...BBF013`）；
   - 许可证：对应 revision `da5d17c...` 的 Chromium BSD 全文、Newtonsoft MIT、`NOTICE.txt`；说明该快照未内置 `LICENSES.chromium.html`、credits 页为示例模板；
   - 修复新档案首启时第二次导航早于实例通道就绪导致空白页：`WaitForWindow` 后等待 1.5 秒；
   - 包目录与 zip 解压副本分别实跑通过（`PACK-OK`、包内档案、退出码 0、内核 0 个）。
11. v0.6.2（默认站点页）：
   - 左栏标签顺序改为「站点」在前、「脚本」在后；启动调用 `ShowSites()`，默认显示站点列表与站点操作按钮；
   - UI Automation 实测 `TabSites selected=True`、`TabScripts selected=False`，首屏截图见 `_scratch` 临时文件（未入库）；
   - 便携包重打为 `dist/YouhouApp-v0.6.2-win64/` 与 zip（494,290,756 字节，SHA256 `3DBBA3FF...BCC2B`），解压启动日志 v0.6.2、退出码 0。
12. v0.6.3（窗口身份标识）：
   - 新增 `WindowTitleService`：每 600ms 遍历已登记档案的可见顶层窗口，把标题补成 `页面标题 - Chromium - 身份名`；
   - 只改系统窗口标题，不改网页 `document.title`；页面自身换标题后自动补回；
   - `BrowserLauncher.Launch` 增加可选身份名并注册到标题服务；ProcessRegistry 增加运行中档案快照；
   - 真实内核实测：`UH-TITLE-ONE - Chromium - 管理员`，页面改为 `UH-TITLE-TWO` 后变为 `UH-TITLE-TWO - Chromium - 管理员`；
   - 便携包重打为 `dist/YouhouApp-v0.6.3-win64/` 与 zip（494,292,057 字节，SHA256 `B6847826...E40938`）。
13. v0.6.4（脚本编辑器，M8）：
   - `ScriptEditorWindow`：新建/编辑双模式，行号、UTF-8 无 BOM 提示、行数与体积、示例/清空、Ctrl+S、右侧实时解析预览；
   - `ImportService.ImportText` 复用解析与 `ImportParsed`；可选 `targetEntry` 定向编辑，保留 `enabled`/`order`，改名撞名返回 E-IMP-023；
   - 脚本页增加「新建脚本/编辑」与双击编辑；保存成功刷新列表并提示待生效；
   - 无内核运行时打开站点前重建扩展与 manifest，改动无需重启启动器；
   - `test/ConsoleTests` 18 组 / 182 项断言；WPF UI Automation 新建/编辑/非法输入实测通过。
14. v0.6.5（品牌统一）：
   - 产品显示名「优猴桌面版」→「优猴浏览器」，覆盖窗口标题、入口标题、错误对话框、exe 元数据、扩展 manifest 名与描述、文档与原型；
   - 程序集名、包名、数据目录等内部标识保持 `YouhouApp`；
   - Release 构建 0 警告 0 错误、182 项断言通过；UI Automation 窗口名/产品名「优猴浏览器」、FileVersion 0.6.5.0、退出码 0；
   - 便携包重打为 `dist/YouhouApp-v0.6.5-win64/` 与 zip（481,747,973 字节，SHA256 `2F7CAE50...0CB9FB`），目录包与解压副本冒烟通过。
15. v0.6.6（界面重排）：
   - 取消左栏标签页，主窗口改为站点为主；顶栏「脚本」带数量徽标，点击在窗口内整页切换脚本管理；
   - 脚本页含返回、统计、上传/新建/编辑/启停/删除工具栏、五列表格、空状态与底栏统计；
   - 上传/新建/编辑/冲突/备份/启停/删除复用既有服务；`ScriptRow` 增加匹配数与导入时间；
   - UI Automation 验证开关页、统计、列表渲染、启停刷新与返回；截图更新；
   - 便携包重打为 `dist/YouhouApp-v0.6.6-win64/` 与 zip（481,748,962 字节，268 个文件，SHA256 `6D55F7EE...84E981`），目录包与解压副本冒烟通过；
   - 部署到 `D:\mysoft\YouhouApp`（v0.6.3 → v0.6.6）：仅替换 exe 与文档，保留 config/data/profiles；升级前备份 `D:\mysoft\YouhouApp-backup-20261206-v0.6.3`；本机验收通过（版本 0.6.6.0、数据保留、内核就绪、打开站点启动 Chromium、退出码 0）。
16. v0.7.0（多身份为主 + 内置打包）：
   - 顶栏「设置」改为「打包」；新增 `PortablePackageService` 与 `PackageWindow`；
   - 白名单打包启动器/DLL/内核/许可证/配置引用脚本，排除 profiles/logs/backup/ext/缓存与孤儿脚本；
   - 配置快照移除 `sourceFile`；`.partial` + 原子改名，进度、取消、空间检查与 SHA256；
   - Release 0 警告 0 错误；ConsoleTests 19 组 / 221 项断言；UI Automation 全流程通过；
   - 完整内核临时包 494,634,057 字节 / 273 条目 / SHA256 `4E57313D...B88BE4`，解压副本启动 v0.7.0、扩展复制 4 个脚本；
   - 已提交并推送 `a75073d`，部署到 `D:\mysoft\YouhouApp` 并完成本机验收，保留 config/data/profiles；
   - 文档重新定位为「多身份为主、脚本为副」；正式 dist 已产出（267 个文件、494,309,545 字节、SHA256 `E1098BC6...931F20`），目标机真实站点重新登录待做。

## 关键决策

| 日期 | 决策 | 原因 |
|---|---|---|
| 2026-12-05 | 不装进用户浏览器，自带内核 | 商店/签名/组策略限制，离线免管理员 |
| 2026-12-05 | 选开源 Chromium 而非 Chrome for Testing | BSD 许可可分发，支持 `--load-extension` |
| 2026-12-05 | 启动器用 net48 WPF | Win10/11 自带运行时，exe 体积小 |
| 2026-12-05 | 脚本库置 `data/scripts/`，启动前同步 | 程序目录便携，用户可自助导入 |
| 2026-12-05 | 启动时生成 manifest，不用动态注册 | 首版脚本零 GM 依赖，权限可最小化 |
| 2026-12-05 | 脚本按 `@match` 注入，站点不绑定脚本 | 注入范围由脚本决定；站点入口只负责身份与档案 |
| 2026-12-06 | 产品定位：多身份隔离登录为主，脚本为可选增强 | 主要使用场景是同一站点多账号并行；脚本导入属增强需求，不导入不影响主流程 |
| 2026-12-06 | 个人便携包默认不带登录档案 | profiles 体积大且受 DPAPI 本机绑定，跨机无法复用；目标机重新登录更可靠 |
| 2026-12-06 | 打包配置写入快照并移除 `sourceFile` | 包内只需相对路径，避免把本机目录带到其他电脑 |
| 2026-12-05 | 身份档案：每身份独立 `user-data-dir` | 同站点双账号同时在线；Cookie/缓存/GM 存储互不影响 |
| 2026-12-05 | M1 用程序目录写探针 + LocalAppData 兜底 | 免管理员场景下 U 盘/Program Files 可能不可写 |
| 2026-12-05 | 站点与脚本解耦，站点由用户自建 | 站点只是快捷入口；注入范围只看脚本 `@match` |
| 2026-12-05 | 站点绑定身份 `identityId` | 同网址双入口绑定不同身份即可同时登录、互不影响 |
| 2026-12-05 | JSON 改用 Newtonsoft.Json 13.0.3 | `System.Web.Extensions` 触发 XAML 编译器找不到 System.Web；Newtonsoft 为 MIT，单 DLL 可随包 |
| 2026-12-05 | 配置写入用 `.tmp` + `File.Replace` | 断电/崩溃不产生半截文件，旧版自动留为 `.bak` |
| 2026-12-05 | 删除身份时档案移入备份而非物理删除 | 避免误删登录态，保留可恢复窗口 |
| 2026-12-05 | 脚本文件按内容哈希命名 `s_<sha8>` | 中文名/空格不落路径；同内容天然幂等 |
| 2026-12-05 | 同名冲突不静默覆盖，高于现有版本才默认覆盖 | 防止误降级；其余由用户三选一 |
| 2026-12-05 | 首版只收 `@grant none`、无 `@require` | 不引入 GM API 兼容层，先保证零依赖脚本可用 |
| 2026-12-05 | 覆盖备份每脚本保留 3 份 | 可回退近期版本，又不无限占空间 |
| 2026-12-05 | 扩展同步只在启动时执行 | 内核运行中改 `ext/` 可能读到半成品；下次启动统一落盘 |
| 2026-12-05 | 每个脚本一条 `content_scripts`，`world: MAIN` | 脚本按声明顺序注入，页面上可直接操作 DOM |
| 2026-12-05 | manifest 生成最小字段集 | 首版不需要 background/permissions，减少权限面 |
| 2026-12-06 | 内核用官方 Chromium 快照 161.0.8203.0 | 保留 `--load-extension`；BSD 许可可分发；不用已禁该开关的正式版 Chrome |
| 2026-12-06 | v1.0.2 换 Chrome for Testing 161.0.8204.0 | 开源快照不含 H.264/AAC，站点视频无法播放；用户要求随包内核直接支持视频，不依赖目标机浏览器 |
| 2026-12-06 | 启动时自动补内核 AppContainer 读取权限 | 便携 CfT 子进程需 `ALL APPLICATION PACKAGES` 读权限，否则沙箱拒绝访问并致网络服务崩溃；自动授予比要求用户手动 icacls 更可靠 |
| 2026-12-06 | CfT 许可在 NOTICE 如实说明，不套 BSD | CfT 为 Google 构建、含专有组件；沿用 BSD 全文会误导，NOTICE 记录版本、来源、ABOUT 与再分发提示 |
| 2026-12-06 | v1.0.3 换便携 Chrome 158 并改用 CDP 注入 | CfT 无 Widevine，DRM 不发起 license；品牌版移除 `--load-extension`，需 CDP `Extensions.loadUnpacked`；用后台 target 确认安装完成后再导航 |
| 2026-12-06 | 新档案首次启动分两步打开 | 该快照首次创建档案会丢弃命令行网址，先起窗口再复用档案导航 |
| 2026-12-06 | 日志滚动改为 Background 异步 | 同步 `ScrollIntoView` 在布局中重入，连续日志触发 ItemsControl 不一致并退出 |
| 2026-12-06 | 档案改为站点×身份，而非仅身份 | 用户要求「一个站点的浏览器」与账号绝对不串；同一身份跨站点也不应共享数据 |
| 2026-12-06 | 纯便携：不可写则报错退出 | 用户要求所有文件留在便携包；写入 `%LOCALAPPDATA%` 会脱离 U 盘 |
| 2026-12-06 | 复开同档案不再强制新窗口 | `--new-window` 在该快照上把新窗口放到屏幕外（x=1888）；改为同窗口新标签，会话连续且可见 |
| 2026-12-06 | 删除站点/身份把档案移入备份 | 保留登录态可恢复，避免误删；删除站点还要求对应档案全部关闭 |
| 2026-12-06 | 便携包以目录为源、zip 为交付 | 目录便于直接试跑；zip 便于拷贝分发；两者内容一致并分别实测 |
| 2026-12-06 | 内核许可附 BSD 全文 + NOTICE，不伪造 credits | 该快照未内置 `LICENSES.chromium.html` 且 credits 关闭；BSD 要求保留版权与许可，NOTICE 说明第三方组件与获取源码方式 |
| 2026-12-06 | 启动默认进入站点页，站点标签排在脚本之前 | 打开站点是主流程，脚本导入属低频配置；默认页直接呈现可打开的入口 |
| 2026-12-06 | 窗口标题追加身份名，由启动器定时补写 | 内核不提供按档案设置产品名的参数；任务栏悬停名称即窗口标题，定时补写可在页面换标题后恢复，且不污染网页标题 |
| 2026-12-06 | 编辑器只做纯文本 + 实时校验，不做语法高亮 | 先保证能粘贴完整脚本并通过同一解析器；高亮/补全会增加依赖与维护面，留待后续 |
| 2026-12-06 | 编辑固定更新原条目，不允许另存 | 编辑语义应保留启停状态与顺序；要另存可新建脚本，避免同一操作产生两个入口 |
| 2026-12-06 | 打开站点前重建扩展 | 原实现只在启动器启动时同步，导入/编辑后必须重启启动器；改在无内核时开站前同步，贴近「保存后生效」的预期 |
| 2026-12-06 | 对外显示名统一为「优猴浏览器」，内部标识保留 YouhouApp | 用户要求品牌统一；改程序集名/数据目录会导致升级丢档，故只改显示层 |
| 2026-12-06 | 项目采用 MIT 开源许可 | 用户选择 MIT：宽松、易被目标单位接受；随包内核后换 CfT，许可事实改由 NOTICE 单独说明 |
| 2026-12-06 | 脚本管理改为主窗口内整页，站点为主界面 | 用户选定 B 方案：站点是主流程，脚本属低频配置；整页空间足够放表格与工具栏，又避免多窗口状态同步 |

## 验证记录

### v0.6.6 界面重排（2026-12-06）

环境：Windows 10.0.29639 x64，.NET SDK 8.0.424；本机已有 v0.6.5 单实例在运行，未关闭用户实例；在 `_scratch/ui-harness` 用临时 WPF 宿主加载 `MainWindow`，配置 4 个演示脚本 / 3 个站点，UI Automation 驱动并截图。

| 检查项 | 结果 | 证据 |
|---|---|---|
| Release 构建 | 通过 | 0 警告 0 错误；FileVersion 0.6.6.0 |
| 控制台测试 | 通过 | 18 组 / 182 项断言，0 失败 |
| 旧标签移除 | 通过 | UIA 找不到 `TabScripts` 元素 |
| 脚本页开关 | 通过 | 点顶栏「脚本」后 `BackToSitesButton` 可见；返回后 `SiteList` 可见 |
| 统计与列表 | 通过 | 头部「共 4 个 · 3 启用」；`ScriptList` 4 行，首行含「公考刷题助手」 |
| 启停刷新 | 通过 | 禁用首行后统计变「共 4 个 · 2 启用」，再次启用恢复 |
| 截图 | 通过 | 站点页、脚本管理、禁用状态三张，路径为干净便携目录 |
| 目录包冒烟 | 通过 | FileVersion 0.6.6.0；窗口标题「优猴浏览器」；脚本页空态「共 0 个 · 0 启用」；日志 v0.6.6；退出码 0、无残留 |
| 解压副本冒烟 | 通过 | 解压 zip 后重复上述检查通过；manifest 名「优猴浏览器脚本注入」；无 Launcher/chromium 残留 |
| 部署升级 | 通过 | `D:\mysoft\YouhouApp\Launcher.exe` FileVersion 0.6.6.0，SHA256 `84810931...8DC677`；文档与许可证同步替换 |
| 部署数据保留 | 通过 | `config.json` SHA256 `030BEF9F...E81BD1` 升级前后一致；3 身份 / 2 站点 / 0 脚本；脚本页「共 0 个 · 0 启用」 |
| 部署内核与打开站点 | 通过 | 内核状态「已就绪」；打开首个站点启动 Chromium（PID 12812），日志记录 `site_376124/id_52cd0b`；关闭后启动器退出码 0、无残留进程 |
| 回滚备份 | 通过 | `D:\mysoft\YouhouApp-backup-20261206-v0.6.3` 保留 v0.6.3 exe、config 与 data/ext |
| 压缩包指纹 | 通过 | 481,748,962 字节；268 个文件；SHA256 `6D55F7EE...84E981`；不含 config/data/profiles/logs |
| 退出收口 | 通过 | UI Automation 关闭窗口，无残留进程 |

### v0.6.5 品牌统一（2026-12-06）

环境：Windows 10.0.29639 x64，.NET SDK 8.0.424；在 `_scratch` 副本中运行 UI Automation 核对，不触碰 `D:\mysoft` 部署实例。

| 检查项 | 结果 | 证据 |
|---|---|---|
| Release 构建 | 通过 | 0 警告 0 错误；exe FileVersion 0.6.5.0 |
| 控制台测试 | 通过 | 18 组 / 182 项断言，0 失败 |
| 窗口名 | 通过 | UI Automation 读到 `WINDOW_NAME=优猴浏览器` |
| 产品名 | 通过 | `PRODUCT_NAME=优猴浏览器` |
| 扩展 manifest | 通过 | 生成的 `ext/manifest.json` 名称「优猴浏览器脚本注入」、描述已更新 |
| 退出收口 | 通过 | `EXIT_CODE=0`，无 Launcher/chromium 残留 |
| 残留旧名检索 | 通过 | 源码与文档中「优猴桌面版」0 处命中 |
| 包目录冒烟 | 通过 | 窗口名匹配「优猴浏览器」；日志 v0.6.5；manifest 名称/描述已更新；退出码 0，无残留 |
| zip 解压冒烟 | 通过 | `_scratch` 解压后重复上述检查通过；退出码 0，无残留 |
| 包内许可 | 通过 | 包内 `LICENSE.txt`（MIT）存在；README.txt 已注明 |
| 压缩包指纹 | 通过 | 481,747,973 字节；SHA256 `2F7CAE50...0CB9FB` |

### v0.6.4 脚本编辑器（2026-12-06）

环境：Windows 10.0.29639 x64，.NET SDK 8.0.424；在 `_scratch/ui-editor` 复制 exe、config 与 DLL，使用 UI Automation 操作 WPF 窗口，不触碰 `D:\mysoft` 的部署实例。

| 检查项 | 结果 | 证据 |
|---|---|---|
| Release 构建 | 通过 | 0 警告 0 错误；exe FileVersion 0.6.4.0 |
| 控制台测试 | 通过 | 18 组 / 182 项断言，0 失败（新增编辑器保存组） |
| 非法输入 | 通过 | 粘贴 `console.log(1);` 后保存按钮禁用 |
| 新建保存 | 通过 | 写入 `s_b7e62e9b.user.js`，版本 1.0.0、启用、无 BOM |
| 编辑回读 | 通过 | 重新打开编辑器读回原文；改为 1.1.0 保存为 `s_139b4058.user.js` |
| 编辑保留状态 | 通过 | 条目数保持 1、仍启用、顺序不变（单测覆盖禁用状态与 order=7） |
| 界面截图 | 通过 | `doc/images/launcher-editor.png`，900×620，行号与右侧解析预览正常 |
| 退出收口 | 通过 | UI Automation 关闭主窗口，退出码 0，无 Launcher/chromium 残留 |
| 包目录冒烟 | 通过 | 默认站点页选中；脚本页有「新建脚本」；日志 v0.6.4、扩展已生成；退出码 0 |
| zip 解压冒烟 | 通过 | `_scratch` 解压后重复上述检查通过；退出码 0，无残留 |
| 压缩包指纹 | 通过 | 481,747,136 字节；SHA256 `97F4918C...9419E1` |

### v0.6.3 窗口身份标识（2026-12-06）

环境：Windows 10.0.29639 x64，.NET SDK 8.0.424，Chromium 161.0.8203.0；本地 Node 页初始标题 `UH-TITLE-ONE`，4 秒后改为 `UH-TITLE-TWO`。真实内核测试时本机已有 `D:\mysoft\YouhouApp` 实例占用单实例，故使用 `_scratch` 内仅改互斥名的同源临时构建；该实例退出后，又用 zip 解压出的正式包做了一次启动冒烟。

| 检查项 | 结果 | 证据 |
|---|---|---|
| Release 构建 | 通过 | 0 警告 0 错误；exe FileVersion 0.6.3.0 |
| 控制台测试 | 通过 | 17 组 / 164 项断言，0 失败（新增标题拼接、去重与重命名替换） |
| 初始标题 | 通过 | `UH-TITLE-ONE - Chromium - 管理员` |
| 页面改标题后补回 | 通过 | 页面 4 秒后改为 `UH-TITLE-TWO`，标题变为 `UH-TITLE-TWO - Chromium - 管理员` |
| 不污染网页标题 | 通过 | 只调用 `SetWindowText`；页面 `document.title` 仍为脚本设置值 |
| 退出收口 | 通过 | 退出码 0；内核根进程 0 个 |
| 便携包 | 通过（内容核对） | `YouhouApp-v0.6.3-win64` 含 exe/DLL/chromium/LICENSES/README；zip 494,292,057 字节，SHA256 `B6847826B9FCF89A5AF3D3A35A3F7D676D39A3C8E19B920A3891A17671E40938` |
| 包运行冒烟 | 通过 | zip 解压到 `_scratch` 后启动：默认选中站点页（`TabSites` 选中、`TabScripts` 未选中），退出码 0，内核进程 0 个 |

### v0.6.2 界面调整（2026-12-06）

环境：Windows 10.0.29639 x64，.NET SDK 8.0.424；源码构建与 zip 解压包各启动一次。

| 检查项 | 结果 | 证据 |
|---|---|---|
| Release 构建 | 通过 | 0 警告 0 错误；exe FileVersion 0.6.2.0 |
| 控制台测试 | 通过 | 17 组 / 160 项断言，0 失败 |
| 默认标签 | 通过 | UI Automation：`TabSites selected=True`、`TabScripts selected=False` |
| 默认内容 | 通过 | 首屏截图显示站点列表与「添加站点/编辑/删除/打开」，标签为「站点｜脚本」 |
| 包解压启动 | 通过 | 日志「启动器启动 v0.6.2」；内核路径为包内 `chromium\chromium.exe` |
| 退出收口 | 通过 | 退出码 0；无 Launcher 与 chromium 残留进程 |
| 压缩包指纹 | 通过 | 494,290,756 字节；SHA256 `3DBBA3FF287837B13F906A625037F814CC79AD9F97FC51949A5B413ABBB3CC2B` |

### M7（2026-12-06）

环境：Windows 10.0.29639 x64，.NET SDK 8.0.424，Chromium 161.0.8203.0，本地 Node 静态页；分别在 `dist/YouhouApp-v0.6.1-win64/` 与 zip 解压副本中运行 `Launcher.exe`。

| 检查项 | 结果 | 证据 |
|---|---|---|
| Release 构建 | 通过 | 0 警告 0 错误；exe FileVersion 0.6.1.0 |
| 控制台测试 | 通过 | 17 组 / 160 项断言，0 失败 |
| 包内容 | 通过 | `Launcher.exe`、`Launcher.exe.config`、`Newtonsoft.Json.dll`、`chromium/`（30 项）、`LICENSES/`（3 项）、`README.txt` |
| 目录包实跑 | 通过 | 窗口标题 `PACK-OK`；内核根为 `包内\chromium\chromium.exe` |
| 档案落点 | 通过 | `包内\profiles\site_pack01\default` 生成 `Local State` / `Default` |
| 退出收口 | 通过 | `EXIT code=0`；包内核根进程 0 个 |
| zip 解压实跑 | 通过 | 解压到临时目录后重复上述流程，结果同上；`PACK TEST PASS` |
| 首启导航修复 | 通过 | 未加等待时首开出现空白「无标题」；加 1.5 秒后新档案首开即加载页面 |
| 压缩包指纹 | 通过 | 494,290,751 字节；SHA256 `5ED421E34223802C0B9DA9FD204C89E6FF58D83D70F3C758BB5E4AAF65BBF013` |

### M5.1（2026-12-06）

环境：Windows 10.0.29639 x64（.NET SDK 8.0.424），Chromium 161.0.8203.0，本地 Node 静态页 `http://127.0.0.1:18080/test.html`；探针脚本读取 `localStorage.who` 后写入当前 `who`，标题显示 `UH-<本次>-PREV-<上次>`。

| 检查项 | 结果 | 证据 |
|---|---|---|
| Release 构建 | 通过 | 0 警告 0 错误；exe FileVersion 0.6.0.0 |
| 控制台测试 | 通过 | `test/ConsoleTests`：17 组、160 项断言，0 失败 |
| 双入口首次隔离 | 通过 | 入口 A 标题 `UH-A-PREV-none`；入口 B（同网址、另一身份）标题 `UH-B-PREV-none` |
| 档案目录 | 通过 | 两个内核根进程分别使用 `profiles/site_iso001/default` 与 `profiles/site_iso002/id_iso`，均生成 `Local State` / `Default` |
| 进程隔离 | 通过 | 两个浏览器根进程，各档案 1 个；无共享 `--user-data-dir` |
| 复开会话连续 | 通过 | 复开入口 A，标题 `UH-A-PREV-A`；A/B 进程数仍各为 1 |
| 界面截图 | 通过 | `doc/images/v060-isolation.png`（左 A `PREV-A`，右 B `PREV-none`） |
| 退出收口 | 通过 | 关闭启动器确认退出，退出码 0；内核根进程 0 个 |
| 路径回退移除 | 通过（代码/单测） | `PathService` 探针失败抛错；未在真实只读介质验收 |

### M5（2026-12-06）

环境：Windows 10.0.29639 x64（.NET SDK 8.0.424 构建），Chromium 161.0.8203.0（官方快照 Win_x64/1763670），本地 Node 静态页 `http://127.0.0.1:18080/test.html`。

| 检查项 | 结果 | 证据 |
|---|---|---|
| Release 构建 | 通过 | 0 警告 0 错误；exe FileVersion 0.5.0.0 |
| 控制台测试 | 通过 | `test/ConsoleTests`：17 组、149 项断言，0 失败 |
| 内核探测 | 通过 | 日志「内核已就绪：…\chromium\chromium.exe」 |
| 全新档案首次打开 | 通过 | 打开 InjectTest 后标题变为 `UH-INJECTED`，页面出现 `INJECTED-OK` |
| 已有档案再次打开 | 通过 | 直接带网址启动，注入结果同上；截图 `doc/images/kernel-injected.png` |
| 扩展加载 | 通过 | v1.0.3 起 CDP `Extensions.loadUnpacked` 生效；`world: "MAIN"` 脚本可改写页面 DOM 与标题 |
| 退出收口 | 通过 | 关闭主窗口 → 确认退出 → 内核进程 0 个、启动器进程 0 个 |
| 日志稳定性 | 通过 | 连续日志不再触发 ItemsControl 异常，启动器保持运行至正常退出 |

### M4（2026-12-05）

环境：Windows 10.0.29639 x64，.NET SDK 8.0.424，net48 ReferenceAssemblies 1.0.3，Newtonsoft.Json 13.0.3，华为云 NuGet 镜像。

| 检查项 | 结果 | 证据 |
|---|---|---|
| Release 构建 | 通过 | 0 警告 0 错误；exe FileVersion 0.4.0.0 |
| 控制台测试 | 通过 | `test/ConsoleTests`：17 组、149 项断言，0 失败 |
| 同步行为 | 通过 | 2 启用 + 1 禁用 + 1 过期文件：复制 2、清理 1；禁用未复制；重复同步复制 0/清理 0；内容变化重拷 |
| 缺失源文件 | 通过 | 启用但文件不存在：跳过并警告，不进入 `ext` 与 manifest |
| manifest 排序 | 通过 | start→end→idle；同组 order 小者在前；`world` 全为 MAIN |
| manifest 字段 | 通过 | `run_at` 下划线形式、matches 保留、UTF-8 无 BOM、无 `.tmp` 残留 |
| 空脚本库 | 通过 | 生成 `content_scripts: []` 的合法 manifest |
| 端到端：空库启动 | 通过 | 首次启动生成空 manifest，日志「启用脚本 0 个，复制 0 个，清理 0 个」 |
| 端到端：运行中导入 | 通过 | 导入后 `ext` 不变化（待下次启动） |
| 端到端：重启同步 | 通过 | 重启日志「启用脚本 1 个，复制 1 个，清理 0 个」；manifest 含 1 条；`ext/scripts` 有文件 |
| 端到端：禁用后重启 | 通过 | 重启日志「启用脚本 0 个，清理 1 个」；manifest 回到空数组；`ext/scripts` 清空 |
| 界面截图 | 通过 | v0.4.0 脚本页启用/禁用截图更新 |

### M3（2026-12-05）

环境：Windows 10.0.29639 x64，.NET SDK 8.0.424，net48 ReferenceAssemblies 1.0.3，Newtonsoft.Json 13.0.3，华为云 NuGet 镜像。

| 检查项 | 结果 | 证据 |
|---|---|---|
| Release 构建 | 通过 | `dotnet build src/Launcher/Launcher.csproj -c Release`：0 警告 0 错误 |
| exe 版本属性 | 通过 | FileVersion 0.3.0.0 / ProductVersion 0.3.0 |
| 控制台测试 | 通过 | `test/ConsoleTests`：14 组、116 项断言，0 失败 |
| 真实脚本回归 | 通过 | gkexam v0.8.1：双 match、document-idle、`@grant none`、52,778 字节、UTF-8 无 BOM |
| 解析错误码 | 通过 | 缺头部/缺名称/缺匹配/带 BOM/超 2 MB/GM 接口/外链 require/正则 include 均按 E-IMP 拒绝 |
| 导入同名冲突 | 通过 | 同内容幂等跳过；更高版本默认覆盖；另存新增条目；取消返回 E-IMP-020 |
| 备份与删除 | 通过 | 连续覆盖后备份仅留 3 份；删除脚本文件移入 `data/backup/deleted/` |
| UI 实测：导入 | 通过 | UI Automation 经真实文件对话框导入 `界面导入测试 v1.2.3`，列表即时显示 |
| UI 实测：禁用 | 通过 | 点「禁用」后徽标变「禁用」、按钮变「启用」，日志记录 |
| 配置回读 | 通过 | `config.json` 中名称、1.2.3、`s_8a7cea84.user.js`、`enabled=false` 与磁盘文件一致 |
| 日志体积显示 | 通过 | 166 字节脚本显示「166 B」，不再显示 0 KB |
| 界面截图 | 通过 | `doc/images/launcher-scripts.png`、`launcher-scripts-disabled.png` |

### M2（2026-12-05）

环境：Windows 10.0.29639 x64，.NET SDK 8.0.424，net48 ReferenceAssemblies 1.0.3，Newtonsoft.Json 13.0.3，华为云 NuGet 镜像。

| 检查项 | 结果 | 证据 |
|---|---|---|
| Release 构建 | 通过 | `dotnet build src/Launcher/Launcher.csproj -c Release`：0 警告 0 错误 |
| exe 版本属性 | 通过 | FileVersion 0.2.0.0 / ProductVersion 0.2.0 |
| 控制台测试 | 通过 | `test/ConsoleTests`：8 组、58 项断言，0 失败 |
| 配置保存/回读 | 通过 | 两个身份 + 两个同网址站点，身份绑定与 `lastIdentity` 原样回读；`.bak` 生成、无 `.tmp` 残留 |
| 损坏恢复 | 通过 | 写入非法 JSON 后启动：生成 `config.corrupt-*.json`，恢复默认身份 |
| 身份删除保护 | 通过 | 最后一个身份被拒；被站点引用被拒并列出站点名；未引用身份删除后档案进备份目录 |
| 站点校验 | 通过 | 空名称、非 http(s)、非法网址、缺失身份均被拒；合法站点 id 为 `site_` + 6 位 |
| 内核参数 | 通过 | 含独立 `--user-data-dir`、`--remote-debugging-port=0`、末位网址；缺内核时返回「内核尚未安装」 |
| 配置自动修复 | 通过 | 重复身份去重、空名称回填、缺失身份回退、空站点 id/名称修复、设置纠正 |
| 进程登记/关闭 | 通过 | 登记后 AnyRunning=true；CloseAll 关闭 1 个进程并回到 false |
| UI 实测：站点 A | 通过 | UI Automation 在界面新增站点 A，绑定默认身份 |
| UI 实测：身份 B | 通过 | 身份管理新增「账号B」，档案目录 `profiles/id_xxxxxx` 生成 |
| UI 实测：同网址双入口 | 通过 | 新增站点 B（同 URL）并绑定账号B；关闭后 `config.json` 中两条站点的 `identityId` 分别为 `default` 与新建身份 id |
| 界面截图 | 通过 | `doc/images/launcher-main.png`、`launcher-sites.png`、`launcher-identities.png` |

### M1（2026-12-05）

| 检查项 | 结果 | 证据 |
|---|---|---|
| Release 构建 | 通过 | 0 警告 0 错误 |
| 日志落盘 | 通过 | `logs/app-20261205.log`，UTF-8、CRLF |
| 单实例 | 通过 | 第二进程即时退出，窗口保留 1 个 |
| 退出收口 | 通过 | 关闭后进程数 0 |
| 标签页切换 | 通过 | UI Automation 选中「站点」同步切换 |

### gkexam 脚本校验（2026-12-05）

对象：`F:\UserFiles\DeskTop\gkexam-1246-1340 (1).user.js`（52,778 字节）

| 检查项 | 结果 | 证据 |
|---|---|---|
| UserScript 头部 | 通过 | name/version/namespace/author 齐全 |
| 名称与版本 | 通过 | gkexam 自动答题 1246-1340 / 0.8.1 |
| 匹配规则 | 通过 | https 与 http 两条 `gradeExamInfo.do*` |
| 注入时机 | 通过 | document-idle |
| GM / 外部依赖 | 通过 | `@grant none`，无 `@require` / `@resource` |
| 编码与语法 | 通过 | UTF-8 无 BOM；`node --check` 通过 |
| 原型导入 | 通过 | 无头浏览器显示真实名称、版本、双匹配 |

## 踩坑记录

| 现象 | 根因 | 处理 |
|---|---|---|
| XAML 编译报找不到 `System.Web` | 引用 `System.Web.Extensions` 后，WPF 标记编译器需解析其依赖 | 改用 Newtonsoft.Json，移除 System.Web 引用 |
| PowerShell 自动化脚本中按钮条件变空 | PowerShell 变量大小写不敏感，`$save` 覆盖了常量 `$SAVE` | 常量统一 `$TXT_*` 前缀，控件变量另名 |
| UIA 按 `TreeScope.Children` 找不到主窗口 | 顶层窗口不在 RootElement 的直接子级 | 改为 `Descendants` + ProcessId/Window/Name 组合条件 |
| Edge 无头访问本地 http 挂起 | 后台同步/网络任务不退出 | 用 `file://` + `--allow-file-access-from-files` |
| 命令行查看 exe 元数据中文乱码 | 控制台代码页非 UTF-8 | 设置 `[Console]::OutputEncoding` 为 UTF-8 |
| SendKeys 填文件对话框不可靠 | 焦点与自动完成时机不定，可能选中目录里其他文件 | 改 Win32：`GetDlgItem(1148)` → `ComboBox` → `Edit` 发 `WM_SETTEXT`，再对 ID 1 发 `BM_CLICK` |
| 现代文件对话框层级与旧版不同 | 文件名 Edit 不在 `ComboBoxEx32` 直接子级 | 需再下钻一层 `ComboBox` 再找 `Edit`；按 `#32770` 类名 + 进程找窗口更稳 |
| 首次打开停在 about:blank、地址栏却有网址 | 该快照首次创建档案时丢弃命令行网址 | 先不带网址起窗口，待主窗口句柄就绪后再复用档案打开网址 |
| 扩展显示已加载但脚本不生效 | `Extensions.loadUnpacked` 在安装完成前即返回；此时立刻导航会让安装半途而废，档案里只留半条扩展记录 | 生成的扩展带空后台 `bg.js`；加载后轮询 target 列表，确认 `chrome-extension://<id>/` 出现再导航 |
| DRM 视频仍无法播放 | Widevine CDM 已随包，但 license 请求仍需站点许可服务器可用且联网 | 先用 demonstration 流确认 CDM（`ks=com.widevine.alpha`），再查站点 license 接口与网络；回环调试端口仅本机可见 |
| 连续写日志后启动器消失 | 同步 `ScrollIntoView` 在布局中重入触发 ItemsControl 不一致；异常处理里写日志再次触发 | 滚动改为 Background 优先级异步；异常与退出补日志 |
| 启动器日志提示未找到内核 | `AppPaths` 以 exe 所在目录为根，不是仓库根 | 内核放 `YouhouBrowser.exe` 同级 `chromium\`；开发时可在 bin 目录建 junction |
| 复开站点后新窗口「消失」 | `--new-window` 在该内核/分辨率下把新窗口放到屏幕外（x=1888） | 不再传 `--new-window`，复用进程并在原窗口新标签打开 URL |
| 便携包首次打开是空白「无标题」 | 新档案首个窗口出现时，第二个进程的导航命令可能早于实例通道就绪；U 盘/新目录更慢 | `WaitForWindow` 后等待 1.5 秒再导航；新档案仍会先短暂出现空白新标签页 |
| 批量替换 README 版本号后出现乱码、丢 emoji | Windows PowerShell 5.1 的 `Get-Content`/`Set-Content` 按 GBK 解码 UTF-8 文件 | 从 `git show HEAD:README.md` 恢复，再用编辑器逐处精确替换，不对整文件转码 |
| 标题功能需要启动第二个实例但被挡 | 单实例互斥 `Local\YouhouApp.Launcher` 已被运行中的 `D:\mysoft\YouhouApp` 占用 | 复制源码到 `_scratch`，仅改互斥名构建测试，不关闭用户实例；其退出后再用正式包补冒烟 |
| 临时宿主加载 `MainWindow` 时报找不到 `/Launcher;component/app.xaml` | 跨程序集调用 `App.InitializeComponent` 时资源 URI 带版本且解析失败 | 不加载 `App`；在临时宿主内复制 `FlatButton`/`PrimaryButton` 到本地 `ResourceDictionary` 并合并，再创建 `MainWindow` |

## 已知限制

1. 内核已换 Chrome 158.0.8127.108，H.264/AAC 与 Widevine 演示流验证通过，但真实业务站点视频（尤其 DRM 课程）尚未验收；
2. Widevine 已随包，但 DRM 播放仍依赖站点 license 服务器可达；Chrome 为 Google 构建（含专有组件），再分发需评估条款。NOTICE 与 WidevineCdm/LICENSE 已如实说明；
3. 全新档案首次打开会先留下一个空白「新标签页」，随后在同一窗口打开站点；
4. 「待生效」目前是状态栏提示，尚无「立即重启内核」按钮；
5. `.zip` 批量导入未实现，仅支持多选 `.user.js`；
6. 同档案再次打开在已运行窗口新标签打开，但「已开站点 → 切前台」未做精确窗口聚焦；
7. 只读目录的报错退出仅代码与单测覆盖，未在真实只读 U 盘验收；
8. v0.6.1～v0.6.3 已提交（`9d87540`），v0.6.4 已提交（`edd345d`），v0.6.5 已提交（`ca48e13`），v0.6.6 已提交并推送（`cbc0aa6`）；v0.7.0 代码已提交并推送（`a75073d`）、文档已提交并推送（`a7b6c77`），已部署到 `D:\mysoft\YouhouApp` 且本机验收通过；正式 dist v0.7.0 已产出并冒烟，目标机验收未做；v1.0.0 启动器更名已提交并推送（`ae7b8d6`），实战目录已升级为 `YouhouBrowser.exe`，正式 dist v1.0.0 已产出并冒烟；v1.0.1、v1.0.2 代码已提交（`e7b21bc`、`ed8cd6c`），实战目录已升级并冒烟；v1.0.3 代码与文档已提交（`80b7db3`），实战目录已替换 Chrome 158 内核并冒烟；v1.0.4 已提交并推送（`b5eb3df`、`ef84259`），已部署并发布 GitHub Release；
9. 档案隔离已用探针脚本与本地页验证，真实业务站点的账号登录仍需人工验收；
10. 目标机 Windows 版本、打印需求、应用名与图标待最终确认（图标为占位版）；
11. 登录 Cookie 与密码保存受 Windows DPAPI 用户绑定，换机/换用户不通用；密码管理为各档案独立 `Login Data`，无主密码；
12. 身份名通过系统窗口标题补写实现：页面自身换标题后最多约 600ms 内恢复；不影响网页 `document.title`，也不改内核产品名；
13. 顶栏原「设置」占位已替换为「打包」；`logKeepDays` 仍只保存配置，尚无按天清理日志的实现；
14. 脚本编辑器为纯文本，无语法高亮/自动补全；只支持 `@grant none`、无外部 `@require`，与导入限制一致；
15. 有内核在运行时，导入或编辑后仍需关闭全部内核再打开站点；「立即重启内核」按钮仍未实现；
16. 内置打包已用 dummy 内核完成 UI 全流程，并用完整内核生成 494,634,057 字节临时包、解压启动验证通过；但目标机打开真实业务站点并重新登录仍未验收；
17. 个人便携包默认不含登录档案，目标机首次打开站点必须重新登录；受 DPAPI 限制，跨机复制档案也不通用。

## 下一步

1. 目标机/U 盘验收：用便携包打开业务站点、重新登录，验证多身份登录、视频播放与脚本注入；
2. 真实业务站点登录验收：在 `D:\mysoft\YouhouApp` 用真实账号验证多身份登录、视频播放、脚本注入与退出收口；
3. M6 完整界面状态机与错误提示；补「立即重启内核」按钮与 `.zip` 批量导入；
4. 首次打开后自动关闭空白新标签页（可选）。

## 常用命令

```powershell
# 构建（Release）
dotnet build src/Launcher/Launcher.csproj -c Release

# 运行
src\Launcher\bin\Release\net48\YouhouBrowser.exe

# 测试（19 组 / 221 项断言）
dotnet run --project test/ConsoleTests -c Release

# 查看日志（构建产物目录内）
type src\Launcher\bin\Release\net48\logs\app-*.log

# 便携包（不入库；正式 dist 最新为 v1.0.0；应用内「打包」可生成个人包）
dir dist\YouhouApp-v1.0.0-win64
Get-FileHash dist\YouhouApp-v1.0.0-win64.zip -Algorithm SHA256
```
