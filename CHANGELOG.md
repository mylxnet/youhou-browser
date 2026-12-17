# 更新日志

## 版本历史速览

| 版本 | 日期 | 摘要 |
|---|---|---|
| v1.0.4 | 2026-12-17 | 修复启动异常只记日志不弹窗导致僵尸进程占锁：启动失败弹窗说明并以退出码 1 退出；缺运行文件（如在压缩包预览中直接运行）提示先完整解压；单实例互斥体全机唯一（`Local\YouhouApp.Browser`），无论从哪个目录启动都只能打开一个实例；dist 与 GitHub Release v1.0.4 已发布 |
| v1.0.3 | 2026-12-06 | 内核换便携 Chrome 158（自带 Widevine），DRM 加密视频可播放；扩展改由调试协议 `Extensions.loadUnpacked` 注入，等待后台就绪后再导航；dist 与 GitHub Release v1.0.3 已发布 |
| v1.0.2 | 2026-12-06 | 换用 Chrome for Testing 161.0.8204.0 内核，支持 H.264/AAC 视频播放；启动时自动为内核补 AppContainer 读取权限 |
| v1.0.1 | 2026-12-06 | 修复脚本注入兼容性：同步到 `ext/scripts` 前统一套油猴式函数包装，顶层 `return` 脚本不再报语法错误 |
| v1.0.0 | 2026-12-06 | 启动器可执行文件更名为 `YouhouBrowser.exe`，版本升至 1.0.0；打包白名单、单实例标识、测试与文档同步，实战目录已替换 |
| v0.7.0 | 2026-12-06 | 顶栏「设置」改为「打包」，生成个人便携 zip（含配置/脚本/内核，默认排除登录档案与日志） |
| v0.6.6 | 2026-12-06 | 界面重排：取消左栏标签页，站点为主界面，顶栏「脚本」进入整页脚本管理（上传/新建/编辑/启停/删除） |
| v0.6.5 | 2026-12-06 | 产品显示名统一为「优猴浏览器」，覆盖界面、exe 属性、扩展名与文档 |
| v0.6.4 | 2026-12-06 | M8：脚本页内置编辑器，新建/编辑 `.user.js` 实时校验并保存入库；打开站点前重建扩展 |
| v0.6.3 | 2026-12-06 | 浏览器窗口标题（任务栏悬停名称）追加身份名，页面换标题后自动补回；便携包同步重打 |
| v0.6.2 | 2026-12-06 | 左栏标签改为「站点」在前、「脚本」在后，启动默认进入站点页；便携包同步重打 |
| v0.6.1 | 2026-12-06 | M7：生成 U 盘便携包（exe + DLL + chromium + 许可证），解压实跑通过；修复新档案首启导航可能丢失 |
| v0.6.0 | 2026-12-06 | M5.1：档案改为「站点 × 身份」，同网址双入口真实内核实测互不串档；取消外部路径回退，纯便携 |
| v0.5.0 | 2026-12-06 | M5：接入便携 Chromium 内核，`--load-extension` + `world: MAIN` 真实注入验收通过 |
| v0.4.0 | 2026-12-05 | M4：启用脚本同步到 ext、按 run-at + order 生成 MV3 manifest |
| v0.3.0 | 2026-12-05 | M3：油猴脚本解析/导入/备份/启停，脚本库界面与同名冲突处理 |
| v0.2.0 | 2026-12-05 | M2：配置持久化、站点增删改与身份绑定、身份管理、进程收口 |
| v0.1.3 | 2026-12-05 | 站点绑定身份：同网址双入口可同时登录、互不影响 |
| v0.1.2 | 2026-12-05 | 站点与脚本解耦：站点用户自建，脚本按 @match 自动注入 |
| v0.1.1 | 2026-12-05 | M1 工程骨架：启动器界面、路径探测、日志、单实例 |
| v0.1.0 | 2026-12-05 | 设计稿：选型、方案、原型、真实脚本校验 |

## 详细更新日志（按版本倒序）

### v1.0.4（2026-12-17）

**背景**

- 本机直接双击 zip 预览里的 `YouhouBrowser.exe` 无法打开产物：zip 预览只解出 exe，缺 `Newtonsoft.Json.dll`，构造主窗口时 `FileNotFoundException` 只写日志并由 `DispatcherUnhandledException` 标记已处理，进程留在后台占着单实例互斥体，用户既看不到错误也无法再次启动；
- 用户要求 v1.0.4 修复：启动异常弹窗并干净退出、缺文件给出「先完整解压再运行」指引；并明确要求整个程序「只能打开一个实例」，即所有目录共用同一个单实例互斥体。

**变更**

- `App.xaml.cs`：
  - 单实例互斥体固定为 `Local\YouhouApp.Browser`（`App.MutexName` 常量），全机当前用户会话内唯一：无论程序放在哪个目录，已有一个实例在跑时再次启动都会唤起已有窗口并立即退出，不写配置、不写日志；
  - `OnStartup` 用 try/catch 包裹启动流程，失败交给 `ReportStartupFailure`：写错误日志 → 弹窗（标题「优猴浏览器」）→ `Shutdown(1)`，经 `OnExit` 释放互斥体，不再残留僵尸进程；
  - 新增 `BuildStartupFailureMessage`：`FileNotFoundException` / `FileLoadException` / `BadImageFormatException` / `DirectoryNotFoundException` 提示「缺少运行文件，程序可能没有完整解压 … 请先把整个压缩包完整解压到普通文件夹，再运行解压目录中的 YouhouBrowser.exe …」并附原始错误详情；其他异常给出通用启动失败提示；
  - `OnDispatcherUnhandledException` 在主窗口尚未显示时也走同一缺文件提示并 `Shutdown(1)`；`OnExit` 释放并释放互斥体。
- `MainWindow.xaml.cs`：新增 `_constructed` 标记，构造函数全程完成后才置位；构造中途抛异常时 WPF 在 `Shutdown` 阶段仍会关闭半成品窗口，`OnClosing` 跳过运行中进程检查与 `SaveQuiet`，`OnClosed` 判空 `_titles`，避免启动失败日志里再出现误导性的「保存配置失败」。
- 版本升至 1.0.4，`Launcher.csproj` 的 `Version` / `AssemblyVersion` / `FileVersion` 与 `app.manifest` 标识同步为 1.0.4 / 1.0.4.0；
- `test/ConsoleTests` 新增「启动兜底与单实例」组，覆盖互斥名为固定全机唯一名称（无目录哈希后缀）、缺文件提示文案与通用提示文案。

**验证**

- 构建 0 警告 0 错误，`FileVersion 1.0.4.0`；ConsoleTests 20 组 / 237 项断言通过，失败 0 项；
- 全局单实例实测：已有一个实例在运行（`dist\YouhouApp-v1.0.3-win64\YouhouBrowser.exe`，PID 2888）时，从另一临时目录启动 v1.0.4 新 exe → 立即以退出码 0 退出，不产生窗口、`config.json`、日志或数据目录，原实例保持运行且不受影响；
- 启动失败弹窗与退出路径（临时目录，先前构建已验证）：目录只放 exe 与 `.config`、缺 `Newtonsoft.Json.dll` 时，进程弹出「优猴浏览器」错误框并保持响应，日志记录「启动失败：System.IO.FileNotFoundException … Newtonsoft.Json」及调用栈（`ConfigService.Load` ← `MainWindow..ctor` ← `StartLauncher` ← `OnStartup`）；关闭弹窗后退出码 1、日志记录「启动器退出，退出码 1」、无「保存配置失败」、不生成 `config.json`；再次启动仍能弹窗（互斥体已释放）；
- 提交：`b5eb3df`（`main`，含代码与文档）；本地已构建、产出 dist 并部署；
- 正式 dist：`dist/YouhouApp-v1.0.4-win64/` 与同名 zip（282 个文件，260,224,400 字节，SHA256 `8099ACAF196EFFCF5B898A9A43C23D12E1DBA74C5C4B0DAE90F0DF2CC103AB9F`），无 config/profiles/data/ext/logs，含 `chromium/chromium.exe` 与 `WidevineCdm/LICENSE`；包内 `YouhouBrowser.exe` SHA256 `6A7DC021C06CD1C7DCD4C22092CACA6F12A525FD133B0A8013B0B6999BCBD7E0`（`ProductVersion 1.0.4+b5eb3df…`）；zip 完整性 `unzip -t` 无错误；解压副本冒烟：启动日志 v1.0.4、内核已就绪、沙箱读取权限就绪、启动检查完成，窗口标题「优猴浏览器」；运行期间从 dist 目录启动第二份立即退出码 0 且 dist 目录保持干净；正常关闭退出码 0、无残留进程；
- 部署：`D:\mysoft\YouhouApp` 已替换 1.0.4 exe（`6A7DC021…BCBD7E0`）、`.config`、`README.txt` 与 `LICENSES/NOTICE.txt`；`config.json` 哈希未变（SHA256 `04F77107…D7AA`），data/profiles/ext/logs 未改动；旧文件备份于 `D:\mysoft\YouhouApp-backup-20261217-2238-v1.0.3-pre-v1.0.4`；部署后冒烟：日志 v1.0.4、内核已就绪、沙箱权限就绪、配置已加载、脚本 3 个启用、启动检查完成，退出码 0、无残留；
- 临时验证目录与脚本已清理；
- 发布：`main` 推送至 `ef84259`（代码 `b5eb3df`、文档 `ef84259`），tag `v1.0.4` 已推送；GitHub Release 已创建（ID `486518776`，非草稿/非预发布，https://github.com/mylxnet/youhou-browser/releases/tag/v1.0.4），资产 `YouhouApp-v1.0.4-win64.zip`（ID `896252623`，260,224,400 字节，state `uploaded`），GitHub digest `sha256:8099acaf196effcf5b898a9a43c23d12e1dba74c5c4b0dae90f0df2cc103ab9f` 与本地 SHA256 一致。

**已知边界**

- 单实例为当前 Windows 用户会话级（`Local\` 命名空间）：同一用户同时只能运行一个优猴浏览器启动器，从任何目录启动第二份都会唤起已有窗口并退出；切换 Windows 用户或会话可各自运行一个；
- 缺文件提示覆盖程序集加载类异常；其他启动失败（不可写目录、路径自检失败）沿用原有错误弹窗或通用提示；
- 本版本未涉及内核与扩展逻辑，内核行为与 v1.0.3 相同。

### v1.0.3（2026-12-06）

**背景**

- 用户要求「附带上 DRM（Widevine CDM）」：v1.0.2 的 Chrome for Testing 161 不含 Widevine 组件，`requestMediaKeySystemAccess` 虽可通过，但不会发起 license 请求（Shaka 报 6001），DRM 加密课程无法播放；
- 仍要求随包内核直接播放，不依赖目标机安装的 Edge/Chrome。

**变更**

- 内核换成官方 Chrome 158.0.8127.108 便携副本（Windows x64，528 MB），主程序仍为 `chromium.exe`；随包 `WidevineCdm 4.10.3112.0`（host 10/11，cenc/cbcs），同时保留 H.264/AAC；
- 品牌版 Chrome 137+ 已移除 `--load-extension`，注入扩展改为启动后通过 DevTools 协议 `Extensions.loadUnpacked` 加载：内核以 `--remote-debugging-port=0` 空启动，启动器读取档案目录下 `DevToolsActivePort`（仅监听 127.0.0.1），加载扩展后再用 `Page.navigate` 打开站点；复用已运行进程时仍直接带网址拉起；
- 修复 `loadUnpacked` 早于安装完成的问题：该命令在安装中途即返回，若立刻导航会使安装半途而废、注入失效。生成的扩展新增空后台 `bg.js`，启动器轮询调试端口的 target 列表，确认 `chrome-extension://<id>/` 的 service worker 出现后再导航（最多等 5 秒，超时记警告并照常打开站点）；
- 版本升至 1.0.3，`app.manifest` 标识同步为 1.0.3.0；未装内核提示与打包逻辑不变。

**验证**

- 构建 0 警告 0 错误，`FileVersion 1.0.3.0`；ConsoleTests 19 组 / 229 项断言通过（新增端口文件解析断言，启动参数断言改为校验 `--remote-debugging-port=0` 且不再含 `--load-extension`）；
- 内核能力：便携副本（改名 `chromium.exe`）headful/headless 均能加载注入扩展；Widevine 演示流 `angel-one-widevine` 播放成功（`ks=com.widevine.alpha`，duration 1.2 s，768 px，ok=true）；
- 端到端：用真实启动器代码路径在“全新档案”和“Chrome 161 档案副本”上分别打开测试站点，页面地址正确、脚本注入 `data-ext=ok`、`window.__yhExt=ok`；副本档案无版本拦截，`Last Version` 自动改写为 158；
- 沙箱 ACL：沿用 v1.0.2 的 `KernelSecurityService`，实测未授权时出现「Sandbox cannot access executable」，授权后消失；
- 部署：`D:\mysoft\YouhouApp` 已替换为 1.0.3 exe、Chrome 158 内核与新许可说明，`config.json` 与登录档案未改动，启动冒烟通过；
- 正式 dist：`dist/YouhouApp-v1.0.3-win64/` 与同名 zip（282 个文件，260,223,618 字节，SHA256 `C2114E3A03ED627F6185192683F6488486EC1ACB3D924577A63D63451A233A56`），无 config/profiles/data/ext/logs，含 `WidevineCdm/LICENSE`；包内 `YouhouBrowser.exe` SHA256 `5B78290813E7836E5240849928A2B84681DD2C8F974933C28565F270E224A29F`，与实战目录一致；副本启动冒烟未做（单实例互斥被运行中的实战实例占用）；
- 发布：`main` 推送至 `ba919e8`，tag `v1.0.3` 已推送；GitHub Release 已创建（ID `471222775`，非草稿/非预发布），资产 `YouhouApp-v1.0.3-win64.zip`（ID `841106932`，260,223,618 字节），GitHub digest `sha256:c2114e3a...233a56` 与本地一致。

**已知边界**

- Chrome 为 Google 专有二进制，随包再分发需自行评估 Google 条款；Widevine 许可见包内 `chromium\158.0.8127.108\WidevineCdm\LICENSE`；
- DRM 播放仍依赖站点提供的 license 服务器与网络，随包只解决 CDM 缺失问题；
- 会话期间本机回环调试端口处于开启状态（随机端口，仅绑定 127.0.0.1），供启动器加载扩展使用；
- 档案由 161 降到 158：实测副本可沿用、Cookie 保留，`Last Version` 会写回 158；如后续改用更高版本内核，需重新回归注入与 DRM；
- 由 161 档案首次改用 158 时，Chrome 会提示一次「发生个人资料错误」：161 的 `Web Data` / `Account Web Data` 为 schema 163（最低兼容 162），158 只支持 161，报错后自动重建，登录 Cookie、书签与密码不受影响；可在切换前把两个库备份移走以避免弹窗；
- dist 为干净发行包（不含站点/脚本配置与登录档案）；带配置的个人便携包用应用内「打包」生成。

### v1.0.2（2026-12-06）

**背景**

- 实战站点视频报「Error loading media: File could not be played」：原内置开源 Chromium 快照未带 H.264/AAC 等专有编解码，站点依赖这些编码时无法播放；
- 要求不依赖目标机是否装有 Edge/Chrome，必须由随包内核直接播放。

**变更**

- 内核替换为 Chrome for Testing 161.0.8204.0（Windows x64，`chrome-win64.zip`），可执行文件仍重命名为 `chromium.exe`，目录结构、启动参数与档案格式保持兼容；
- 新增 `KernelSecurityService`：启动检查与打开站点前探测并补齐 `ALL APPLICATION PACKAGES (S-1-15-2-1)` 对内核目录的 `(OI)(CI)(RX)` 权限；权限已存在时只记日志，缺失时调用 `icacls` 授予并回读验证。原因是便携 Chrome 的 AppContainer 子进程若读不到可执行文件，会出现「Sandbox cannot access executable」并使网络服务崩溃重启；
- 未装内核时的错误提示、打包警告措辞同步为「Chrome 便携内核」；版本升至 1.0.2，`app.manifest` 程序集标识同步为 1.0.2.0。

**验证**

- 构建 0 警告 0 错误，`FileVersion 1.0.2.0`，`ProductVersion 1.0.2+ed8cd6c8...`；ConsoleTests 19 组 / 225 项断言通过（新增「内核沙箱权限」组：临时目录伪造 `chromium.exe`，连续两次 `EnsureReadable` 均返回真）；
- 内核能力：headless 探针 `canPlayType` 对 `avc1.42E01E`、`avc1+mp4a.40.2`、`mp4a.40.2`、`vp9` 均返回 `probably`，`MediaSource` 支持 `avc1+mp4a`（MSE=true）；
- 真实 MP4 播放验证通过（本地页 `VIDEO_OK`），`--load-extension` + `world: MAIN` 注入在新内核同样有效；
- 档案版本兼容：新内核可沿用原 161.0.8203.0 档案，无降级提示；
- 部署：`D:\mysoft\YouhouApp` 已替换为 1.0.2 exe 与新内核（687 MB / 32 个顶层条目），旧内核移入 `D:\mysoft\YouhouApp-backup-20261206-211500-v1.0.1-kernel-161.0.8203.0`；`config.json` 未改动（SHA256 `04F77107...D7AA`），启动冒烟日志含 `内核沙箱读取权限已具备（ALL APPLICATION PACKAGES）`，退出码 0。

**已知边界**

- 未附带 Widevine CDM，DRM 加密视频（部分付费课程）仍可能无法播放；需在真实站点确认是否走 DRM；
- Chrome for Testing 为 Google 构建的 Chrome 二进制（含专有组件），不同于原 BSD 快照；随包再分发需自行评估 Google 条款，`LICENSES/NOTICE.txt` 已改为如实描述并指向包内 `ABOUT`；
- CfT Canary 更新频繁，当前锁 161.0.8204.0；升级时先回归 `--load-extension` 注入与 H.264 播放。

### v1.0.1（2026-12-06）

**修复**

- 脚本注入兼容性：`ScriptLibraryService.Sync` 在写入 `ext/scripts` 前统一套一层 `(function () { ... })();` 包装，与油猴执行方式一致；此前脚本原样注入，含顶层 `return` 的脚本作为普通 content script 会报 `SyntaxError: Illegal return statement`，整个脚本不执行（实测：实战脚本「自动登录培训网」在 Edge + 油猴可用、内置内核报错）；
- 包装时剥离源文件 UTF-8 BOM，写入无 BOM 的 UTF-8；重复同步按包装后内容比对，避免每次启动重写；
- 版本号升至 1.0.1，`app.manifest` 程序集标识同步为 1.0.1.0。

**验证**

- Release 构建 0 警告 0 错误，`FileVersion 1.0.1.0`，`ProductVersion 1.0.1+e7b21bc...`；
- ConsoleTests 19 组 / 223 项断言全部通过（新增顶层 `return` 脚本同步与包装断言）；
- 用产品代码在临时目录同步真实「自动登录培训网」脚本：原文件编译报 `SyntaxError: Illegal return statement`，包装后编译通过；重复同步 `Copied=0`；
- 实战目录 `D:\mysoft\YouhouApp` 已替换 exe（SHA256 `7971AAF4...38C2`，旧 exe 改名备份），`config.json` 未改动（SHA256 `04F77107...D7AA`）；`ext/scripts` 三个启用脚本均为包装形式并全部通过经典脚本编译；
- 部署时旧启动器实例仍在运行，新 exe 将在下次启动优猴浏览器时生效并完成幂等同步；
- 部署前备份：`D:\mysoft\YouhouApp-backup-20261206-195300-v1.0.0-pre-v1.0.1`。

### v1.0.0（2026-12-06）

**变更**

- 用户可见可执行文件由 `Launcher.exe` 更名为 `YouhouBrowser.exe`，运行时配置同步为 `YouhouBrowser.exe.config`；
- 项目文件仍为 `src/Launcher/Launcher.csproj`，根命名空间、目录结构与内部 `YouhouApp` 技术标识保持不变；
- `app.manifest` 程序集标识改为 `YouhouApp.Browser`，单实例互斥体由 `Local\YouhouApp.Launcher` 改为 `Local\YouhouApp.Browser`；
- 应用内「打包」白名单与 `README-PACKAGE.txt` 改为 `YouhouBrowser.exe` / `YouhouBrowser.exe.config`；
- 控制台打包测试夹具与断言、README、DESIGN、PROJECT、PROJECT_STATE 同步新文件名，版本号升至 1.0.0；
- 实战目录 `D:\mysoft\YouhouApp` 替换为 `YouhouBrowser.exe`，移除旧 `Launcher.exe` 与旧配置，保留 `config.json`、`data/`、`profiles/`、`ext/`、`logs/`。

**验证**

- Release 构建 0 警告 0 错误，产物 `src/Launcher/bin/Release/net48/YouhouBrowser.exe`，FileVersion 1.0.0.0，ProductVersion `1.0.0+8072e7c...`；
- ConsoleTests 19 组 / 221 项断言全部通过；
- 实战目录新 exe 启动：窗口标题「优猴浏览器」，日志 v1.0.0，配置加载身份 3 个 / 站点 2 个 / 脚本 4 个，扩展生成并复制 4 个脚本，退出码 0，无残留进程；
- 部署前后 `config.json` SHA256 均为 `DD6CDAFB...A03F6F`，用户配置与数据未被改动；
- 部署前回滚备份：`D:\mysoft\YouhouApp-backup-20261206-191905-v0.7.0-pre-v1.0.0`；
- 新 exe SHA256 `E429BBED...64BB88`；已提交并推送 `ae7b8d6`（`main`）；
- 正式 dist v1.0.0 已产出：`dist/YouhouApp-v1.0.0-win64/` 与同名 zip，267 个文件（内核 259），494,309,568 字节，SHA256 `17140DB9...AED16`；无 config/profiles/data/ext/logs/debug.log，`unzip -t` 无错误；
- 正式 zip 解压副本启动：窗口出现，日志 v1.0.0，默认配置与 `ext/manifest.json` 生成，退出码 0，无残留；
- GitHub Release v1.0.0 已创建并上传正式 zip：Release ID `471135377`，资产 ID `840688805`，下载地址 https://github.com/mylxnet/youhou-browser/releases/download/v1.0.0/YouhouApp-v1.0.0-win64.zip；GitHub digest 与本地 SHA256 一致，下载端 HTTP 200、`Content-Length` 494,309,568；
- 目标机解压与真实业务站点重新登录仍待验收。

### v0.7.0（2026-12-06）

**新增**

- 顶栏原禁用「设置」占位替换为「打包」，把当前站点、身份、脚本、启动器与内核打成一个个人便携 zip；
- 打包对话框显示站点/身份/脚本/启用数量、预估体积与警告，保存路径可编辑，提供进度、结果大小与 SHA256、打开文件夹与取消；
- 包内只放必要文件：`Launcher.exe`、`Launcher.exe.config`、`Newtonsoft.Json.dll`、`chromium/`、`LICENSES/`、`LICENSE.txt`、`README.txt`、配置引用的脚本、配置快照与 `README-PACKAGE.txt`；
- 默认排除 `profiles/`、`logs/`、`data/backup/`、`ext/`、缓存、`config.bak` 与未被配置引用的脚本；
- 配置快照移除每个脚本的本机 `sourceFile`，包内路径保持相对，解压到其他电脑或 U 盘后可直接运行；
- 打包前校验脚本文件存在、大小与 SHA256；缺内核、缺启动器文件或脚本不一致时阻止打包并列出原因；
- 写入使用 `.partial` 临时文件、1 MB 流式复制与磁盘剩余空间检查，完成后原子改名并计算 SHA256；取消或失败不留下半成品。

**验证**

- Release 构建 0 警告 0 错误，FileVersion 0.7.0.0；
- ConsoleTests：19 组 / 221 项断言全部通过（新增打包计划白名单/排除项、配置快照去本机路径、取消无残留、缺脚本与缺内核阻止打包）；
- WPF UI Automation：顶栏「打包」可打开对话框，摘要站点 2 个 / 身份 2 个正确，设置输出路径后完成打包，生成 zip（临时 dummy 内核，365,504 字节），包内 `config.json` 不含 `sourceFile` 与本机路径，退出码 0；
- 完整内核临时验证包：站点 2 个、身份 3 个、脚本 4 个，zip 494,634,057 字节、273 个条目，SHA256 `4E57313D42A273A5FF2D3A916498998A1F28C84F4A4AA306993BC9DC54B88BE4`；无 profiles/logs/backup/ext/`config.bak` 条目，包内 4 个脚本与内核齐全；
- 完整包解压副本启动：窗口标题「优猴浏览器」，日志 v0.7.0，配置加载身份 3 个 / 站点 2 个 / 脚本 4 个，扩展生成并复制 4 个脚本，退出码 0；
- 目标机与真实业务站点重新登录尚未验收；正式 dist v0.7.0 已产出：`dist/YouhouApp-v0.7.0-win64/` 与同名 zip，267 个文件，494,309,545 字节，SHA256 `E1098BC68E2807909C871F2A9D5EC91DBF7461FB94994C83D75C01CA16931F20`；zip 完整性通过，解压副本启动日志 v0.7.0、退出码 0；
- 已提交并推送 `a75073d`，部署到 `D:\mysoft\YouhouApp`（0.7.0.0，保留 config/data/profiles），本机启动与打包预检通过；
- 文档定位调整：README/DESIGN/PROJECT/PROJECT_STATE 与部署目录 `README.txt` 统一为「多身份隔离登录为主、油猴脚本可选增强」，脚本相关功能保留为增强项。

### v0.6.6（2026-12-06）

**变更**

- 主界面改为「站点为主」：删除左栏「站点/脚本」标签页，站点列表常驻，打开即见站点；
- 顶栏新增「脚本」入口与数量徽标，点击后在同一窗口整页显示脚本管理，不再另开窗口；
- 脚本管理页包含「‹ 返回站点」、总数/启用统计、上传脚本/新建脚本/编辑/启用禁用/删除工具栏；
- 列表改为表格：名称与文件、版本、匹配条数、状态、导入时间；双击行仍可直接编辑；
- 空状态与底部统计（启用/已禁用、脚本与备份目录提示）补齐；
- 上传、新建、编辑、冲突处理、备份、启停、删除全部复用既有服务与处理逻辑，行为不变；
- 便携包同步重打为 v0.6.6，包内 README 更新为「顶栏脚本入口」操作说明。

**验证**

- Release 构建 0 警告 0 错误，FileVersion 0.6.6.0；
- ConsoleTests：18 组 / 182 项断言全部通过；
- WPF UI Automation：旧标签页已移除；顶栏「脚本」可打开整页，统计「共 4 个 · 3 启用」、4 行脚本正常渲染；选中首行禁用后统计变为「2 启用」，再次启用恢复；「返回站点」回到站点列表；
- 目录包与解压副本启动冒烟均通过：FileVersion 0.6.6.0、窗口标题「优猴浏览器」、脚本页空态「共 0 个 · 0 启用」、日志 v0.6.6、退出码 0、无残留；
- 更新 README 截图为新布局（站点页、脚本管理、禁用状态）；
- 便携包：`dist/YouhouApp-v0.6.6-win64/` 与同名 zip（481,748,962 字节，268 个文件，SHA256 `6D55F7EE...84E981`）。

### v0.6.5（2026-12-06）

**变更**

- 产品显示名由「优猴桌面版」统一改为「优猴浏览器」；
- 主窗口标题、界面品牌、退出确认、错误提示、`AssemblyTitle`/`Product` 全部同步；
- 注入扩展名改为「优猴浏览器脚本注入」，manifest 描述同步更新；
- 项目改为 MIT 开源许可，新增根目录 `LICENSE`，便携包内附 `LICENSE.txt`；
- README、设计/技术/状态文档、HTML 原型同步改名；程序集名、命名空间、目录结构与 `YouhouApp` 技术标识保持不变。

**验证**

- Release 构建 0 警告 0 错误，exe FileVersion 0.6.5.0；
- ConsoleTests：18 组 / 182 项断言全部通过；
- WPF UI Automation：窗口标题与 exe ProductName 均为「优猴浏览器」，退出码 0；
- 生成的扩展 manifest：`name` 为「优猴浏览器脚本注入」，描述同步；
- 便携包重打为 `dist/YouhouApp-v0.6.5-win64/` 与 zip（481,747,973 字节，SHA256 `2F7CAE50...0CB9FB`），目录包与解压副本启动冒烟均通过。

### v0.6.4（2026-12-06）

**新增**

- 脚本页新增「新建脚本 / 编辑」按钮，双击列表项也可编辑；窗口内直接粘贴完整 `.user.js`；
- 编辑器带行号、UTF-8 无 BOM 提示、行数与体积统计、「载入示例 / 清空」、Ctrl+S 保存；
- 右侧实时解析预览：校验状态与 `@name`、`@version`、`@match`、`@run-at`、`@grant`、生成文件名；
- 保存沿用导入的校验、备份与冲突流程：新建同名仍弹「覆盖 / 另存 / 取消」；编辑沿用原条目并保留启停状态与排序，改名撞名返回 E-IMP-023；
- 无内核运行时，打开站点前重新同步 `ext/scripts` 与 manifest，导入或编辑后的脚本无需重启启动器即可在下次打开站点生效。

**验证**

- Release 构建 0 警告 0 错误，exe FileVersion 0.6.4.0；
- ConsoleTests：18 组 / 182 项断言全部通过（新增编辑器新建、无 BOM、非法输入、编辑保留状态、旧文件清理、备份、改名、撞名、幂等）；
- WPF UI Automation：非法输入时保存按钮禁用；新建 `UI Editor Test v1.0.0` 落盘无 BOM；编辑时读回原文，改为 `1.1.0` 保存后条目数保持 1 且仍启用；退出码 0，无残留进程；
- 编辑器截图 `doc/images/launcher-editor.png`（900×620，行号与解析预览正常）；
- 便携包 `dist/YouhouApp-v0.6.4-win64/` 与同名 zip：481,747,136 字节，SHA256 `97F4918CE3B561A842AA54045AC79ACA2FCC001D4D8DF93D4B5C2A00D59419E1`；
- 目录包与 zip 解压副本分别启动冒烟：默认选中站点页、脚本页存在「新建脚本」按钮、日志为 v0.6.4、退出码 0、无残留进程。

### v0.6.3（2026-12-06）

**新增**

- 浏览器窗口标题（任务栏图标悬停名称）追加身份名，格式为 `页面标题 - Chromium - 身份名`；
- 页面自身切换标题后，启动器在 600ms 内自动补回身份名，不修改网页 `document.title`；
- 同一身份被多个站点入口使用时，各入口窗口仍分别标识；身份重命名后再次打开站点即更新。

**验证**

- Release 构建 0 警告 0 错误，exe FileVersion 0.6.3.0；
- ConsoleTests：17 组 / 164 项断言全部通过（新增标题拼接、去重与重命名替换断言）；
- 真实内核实测：本地页初始标题 `UH-TITLE-ONE - Chromium - 管理员`；页面 4 秒后改为 `UH-TITLE-TWO`，标题自动补回为 `UH-TITLE-TWO - Chromium - 管理员`；
- 关闭启动器退出码 0，内核进程 0 个；
- 便携包 `dist/YouhouApp-v0.6.3-win64/` 与 zip：494,292,057 字节；SHA256 `B6847826B9FCF89A5AF3D3A35A3F7D676D39A3C8E19B920A3891A17671E40938`。

### v0.6.2（2026-12-06）

**变更**

- 左栏标签顺序调整为「站点」在前、「脚本」在后；启动器默认进入站点页，底部默认显示「添加站点/编辑/删除/打开」；
- 版本号升至 0.6.2，便携包重打为 `dist/YouhouApp-v0.6.2-win64/` 与同名 `.zip`。

**验证**

- Release 构建 0 警告 0 错误，exe FileVersion 0.6.2.0；
- ConsoleTests：17 组 / 160 项断言全部通过；
- UI Automation：启动后 `TabSites selected=True`、`TabScripts selected=False`；首屏截图显示站点页与站点操作按钮；
- 包解压实跑：日志「启动器启动 v0.6.2」，内核路径来自包内，正常退出码 0，无残留进程；
- 压缩包 494,290,756 字节；SHA256 `3DBBA3FF287837B13F906A625037F814CC79AD9F97FC51949A5B413ABBB3CC2B`。

### v0.6.1（2026-12-06）

**新增**

- 便携包：`dist/YouhouApp-v0.6.1-win64/` 与同名 `.zip`（约 472 MB），包含 `Launcher.exe`、`Launcher.exe.config`、`Newtonsoft.Json.dll`、`chromium/`、`LICENSES/`、`README.txt`；
- 许可证：`LICENSES/LICENSE.chromium.txt`（对应 snapshot revision 的 BSD 全文）、`LICENSES/LICENSE.newtonsoft-json.txt`（MIT）、`LICENSES/NOTICE.txt`（版本、源码地址、第三方许可说明）；
- 包内 `README.txt`：启动、数据目录、便携注意、登录态与密码跨机限制、排错入口。

**修复**

- 新档案首次启动时，第二个进程的导航命令可能在首个窗口刚出现、实例通道未就绪时丢失，表现为空白「无标题」页；`WaitForWindow` 后增加 1.5 秒等待再导航，从 U 盘/新目录首次启动更稳。

**验证**

- Release 构建 0 警告 0 错误，exe FileVersion 0.6.1.0；
- ConsoleTests：17 组 / 160 项断言全部通过；
- 包目录实跑：内核来自 `包内\chromium\chromium.exe`，档案写入 `包内\profiles\site_pack01\default`，页面标题 `PACK-OK`，退出码 0、内核 0 个；
- 压缩包实跑：把 `.zip` 解压到临时目录后重复上述流程通过，确认“解压即用”；
- 压缩包 SHA256：`5ED421E34223802C0B9DA9FD204C89E6FF58D83D70F3C758BB5E4AAF65BBF013`。

### v0.6.0（2026-12-06）

**调整**

- 档案粒度由「每身份」改为「站点 × 身份」：目录 `profiles/<siteId>/<identityId>`，`--user-data-dir`、进程登记键、复用判断均按档案键 `siteId/identityId`；
- 同一站点条目再次打开：复用该档案已有的内核进程，在同一窗口新标签打开网址，登录会话延续；不同站点条目即使绑定同一身份也不共享 Cookie / localStorage / 缓存；
- 取消 `%LOCALAPPDATA%\Youhou` 回退：程序目录写探针失败时直接报错退出，所有数据只留在便携目录内；
- 删除站点：该站点仍有档案在运行时拒绝删除；删除后把 `profiles/<siteId>/` 整体移入 `data/backup/deleted-sites/`；
- 删除身份：被站点引用时仍拒绝；未被引用时扫描各站点下的同名档案，移入 `data/backup/deleted-profiles/`；
- 界面文案同步为「每个站点按身份保存独立档案」。

**验证**

- Release 构建 0 警告 0 错误，exe 版本 0.6.0；
- ConsoleTests：17 组 / 160 项断言全部通过（含档案键区分、站点删除备份、身份遗留档案清理、参数不含 `--new-window`）；
- 真实内核隔离实测（同网址两个入口、绑定两个身份）：入口 A 首次标题 `UH-A-PREV-none`，入口 B 首次 `UH-B-PREV-none`，两进程各自 `--user-data-dir` 为 `profiles/site_iso001/default` 与 `profiles/site_iso002/id_iso`，档案目录均生成 `Local State` / `Default`；
- 会话连续实测：复开入口 A，标题变为 `UH-A-PREV-A`（同一档案读到上次写入值），内核进程数仍为 A=1、B=1；
- 退出收口：关闭启动器 → 确认退出 → 退出码 0，内核根进程 0 个；
- 截图：`doc/images/v060-isolation.png`（左 A 复开 PREV-A，右 B PREV-none）。

### v0.5.0（2026-12-06）

**新增**

- 接入便携内核：官方 Chromium 快照 161.0.8203.0（Win x64），放在 `Launcher.exe` 同级 `chromium\` 目录；启动器探测到内核后打开站点不再提示安装；
- 真实注入验收：`--load-extension` 加载启动时生成的 MV3 扩展，`world: "MAIN"` 的 content script 在页面直接执行；本地测试页脚本把标题改为 `UH-INJECTED` 并插入绿色 `INJECTED-OK` 标记；
- 首次启动兜底：该内核快照在新档案第一次启动时会丢弃命令行网址，`BrowserLauncher` 改为先起窗口、再复用同一档案打开网址；二次及以后启动直接带网址；
- 退出日志：`AppDomain.UnhandledException` 与 `OnExit` 写入日志，便于排查异常退出。

**修复**

- 连续写入运行日志时，`Logs_CollectionChanged` 同步 `ScrollIntoView` 在布局中重入，触发 WPF「ItemsControl 与它的项源不一致」，异常处理中写日志二次触发导致启动器退出；改为 `DispatcherPriority.Background` 异步滚动。

**验证**

- Release 构建 0 警告 0 错误，exe 版本 0.5.0；
- ConsoleTests：17 组 / 149 项断言全部通过；
- 全新档案端到端：启动器 → 站点页打开 InjectTest → 内核进程启动、标题变为 `UH-INJECTED`、页面出现 `INJECTED-OK`；
- 已有档案端到端：直接带网址启动，注入同样通过；
- 退出收口：关闭主窗口 → 确认退出 → 内核进程 0 个、启动器进程 0 个；
- 截图：`doc/images/kernel-injected.png`。

### v0.4.0（2026-12-05）

**新增**

- `ScriptLibraryService`：启动时只同步启用且源文件存在的脚本到 `ext/scripts/`；内容逐字节比较，变化才复制；删除 `ext/scripts/` 中不在当前集合的 `.user.js`；复制走 `.tmp` + Replace/Move；缺失源文件给出警告；
- `ManifestService`：生成最小 MV3 `ext/manifest.json`，`content_scripts` 按 `document_start` → `document_end` → `document_idle` 分组、组内按 `order` 升序，每条含 `matches`、`js`、`run_at`（下划线形式）、`world: "MAIN"`；UTF-8 无 BOM、原子替换；
- 启动编排：加载配置后生成扩展并写日志（启用数、复制数、清理数）；内核运行中跳过同步；导入/启停在运行中只提示待生效，下次启动再落盘；
- `test/ConsoleTests` 增至 17 组 / 149 项断言：同步复制/幂等/变更重拷/禁用排除/过期清理/缺失警告，manifest 排序、run_at 映射、world、空脚本库与无 BOM。

**验证**

- Release 构建 0 警告 0 错误，exe 版本 0.4.0；
- ConsoleTests：149 项断言全部通过；
- 端到端实测：空库启动生成空 manifest；导入脚本运行中不改 `ext`；重启后复制 1 个脚本、manifest 含 1 条；禁用后重启清理 1 个脚本、manifest 回到空数组；
- 截图更新为 v0.4.0：`doc/images/launcher-scripts.png`、`launcher-scripts-disabled.png`。

### v0.3.0（2026-12-05）

**新增**

- `UserscriptParser`：`.user.js` 头部解析与校验——大小 ≤ 2 MB、UTF-8 无 BOM、`==UserScript==` 头部、`@name`、`@match`（http/https 通配）、`@include` 正则拒绝、`@grant` 仅 `none`、`@require` 拒绝、`@run-at` 归一；错误码 E-IMP-001～022；
- 内容哈希命名 `s_<sha8>.user.js` 与 SHA256 落库；同名脚本按 `@version` 逐段数值比较；
- `ImportService`：单/多文件导入；同内容幂等跳过；同名冲突弹窗「更新覆盖 / 另存为新条目 / 取消」，更高版本默认覆盖；
- `ScriptStorage`：脚本原子写入（tmp + Replace/Move）；覆盖前备份到 `data/backup/scripts/<脚本名>/<时间戳>.user.js`，每个脚本保留最近 3 份；
- 脚本页：列表显示名称/版本/匹配数/启用状态；导入、禁用/启用、删除；浏览器运行时状态栏提示「有改动待生效」；
- 删除脚本先把文件移入 `data/backup/deleted/`；日志记录导入、跳过、覆盖、备份、启停与删除；
- 修复 166 字节脚本日志显示为「0 KB」，改为小于 1 KB 显示字节；
- `test/ConsoleTests` 扩到 14 组 / 116 项断言：解析错误码、版本比较、导入覆盖/另存/取消、幂等、备份保留 3 份、脚本删除，并可选用真实 gkexam 脚本回归。

**验证**

- Release 构建 0 警告 0 错误，exe 版本 0.3.0；
- ConsoleTests：116 项断言全部通过（含真实 gkexam v0.8.1：双 match、document-idle、52,778 字节）；
- UI Automation 实测真实文件对话框：导入 `界面导入测试 v1.2.3` → 列表显示 → 禁用 → 关闭；
- 回读 `config.json`：脚本名、版本、`file`、`enabled=false` 与磁盘文件一致，进程正常退出；
- 截图：`doc/images/launcher-scripts.png`、`launcher-scripts-disabled.png`。

### v0.2.0（2026-12-05）

**新增**

- `config.json`（schema v3）：身份、脚本、站点、证书、设置；原子写入（`.tmp` + `File.Replace` 生成 `.bak`），损坏时备份为 `config.corrupt-时间戳.json` 并恢复默认；
- 配置自动修复：去重身份、补齐站点 id/名称、缺失身份回退、`lastIdentity` 与 `logKeepDays` 纠正；
- 站点管理：添加/编辑/删除，必填名称、http(s) 网址、绑定身份；同一网址可建多个入口；
- 身份管理：新增/重命名/删除；删除前拦截「最后一个身份」与「被站点引用」；档案目录移入 `data/backup/deleted-profiles/`；
- 打开站点：按站点绑定的身份拼装内核参数（独立 `--user-data-dir`、加载扩展），同身份复用进程；缺少内核时提示安装；
- 退出收口：有浏览器在运行时二次确认，`CloseMainWindow` 超时后 `taskkill /T /F`；
- 顶部身份下拉可切换默认身份并持久化，`管理` 打开身份管理窗口；
- 引入 `Newtonsoft.Json` 13.0.3（MIT，随包附 DLL）；
- `test/ConsoleTests`（net48 控制台）：默认配置、保存回读、损坏恢复、身份守卫、站点校验、启动参数、自动修复、进程关闭，共 58 项断言。

**验证**

- Release 构建 0 警告 0 错误，exe 版本 0.2.0；
- ConsoleTests：8 组 / 58 项全部通过；
- UI Automation 实测：新增站点 A（默认身份）→ 新增身份「账号B」→ 新增同网址站点 B（绑定账号B）→ 关闭程序；
- 回读 `config.json`：两个同网址站点分别绑定 `default` 与 `id_xxxxxx`，进程退出码正常；
- 截图更新：`doc/images/launcher-main.png`、`launcher-sites.png`，新增 `launcher-identities.png`。

### v0.1.3（2026-12-05）

**调整**

- 站点条目增加 `identityId` 绑定：打开站点即使用绑定身份的独立档案，不依赖顶部当前选择；
- 同一网址可建多个站点入口、绑定不同身份：各自独立进程，可同时登录不同账号，切换互不影响；
- 绑定同一身份的多入口共享登录态；删除身份前检查站点引用；
- 原型站点列表增加身份标签，演示「党建考试 · 账号A / 账号B」同网址双入口；
- 界面站点页文案改为「站点绑定身份，同一网址可建多个入口」。

**验证**

- Release 构建 0 警告 0 错误，exe 版本 0.1.3；
- 双页截图更新（v0.1.3），站点页文案两行显示正常；
- 原型 JS `node --check` 通过，Edge 无头截图显示身份标签与绑定打开提示；
- 关闭后进程为 0。

### v0.1.2（2026-12-05）

**调整**

- 站点与脚本解耦：站点由用户自行添加/编辑/删除，仅作快捷入口，不参与脚本注入配置；
- 脚本生效范围只看自身 `@match`，导入后自动匹配，无需为脚本配置站点；
- 站点页移除「此站点生效脚本 N 个」与顺序列表，改为入口说明；导入日志不再计算命中站点；
- 界面原型与设计文档同步该模型，新增站点页实拍截图。

**验证**

- Release 构建 0 警告 0 错误；
- 启动实测：脚本页、站点页截图正常，版本 v0.1.2；
- UI Automation 切换两个标签页成功，关闭后进程为 0。

### v0.1.1（2026-12-05）

**新增**

- net48 WPF 启动器工程 `src/Launcher/`，`dotnet build` 可产出 `Launcher.exe`；
- 主界面骨架：顶栏（名称/版本/署名/身份占位）、脚本与站点空状态、程序信息卡、实时运行日志、状态栏；
- 路径服务：程序目录写探针，不可写时自动切换 `%LOCALAPPDATA%\Youhou`，自动创建 `data/`、`profiles/`、`ext/`、`logs/`；
- 日志服务：界面环形缓冲 2000 条，按天写 UTF-8 日志文件；
- 单实例：命名互斥体，重复启动唤起已有窗口；
- 应用图标（多尺寸 ICO，占位版，后续可替换）；
- 华为云 NuGet 镜像配置 `NuGet.config`。

**调整**

- 版本号升至 v0.1.1，exe 文件属性、界面、文档同步；
- `.gitignore` 增加运行期目录与构建产物。

**验证**

- Release 构建 0 警告 0 错误；
- 启动实测：窗口正常渲染，日志落盘 UTF-8；
- 单实例实测：第二个进程退出，仅保留一个实例与一个窗口。

### v0.1.0（2026-12-05）

**新增**

- 设计方案 `doc/DESIGN.md`：自带开源 Chromium + MV3 扩展 + net48 WPF 启动器；
- 技术方案 `doc/PROJECT.md`：模块、数据结构、时序、错误矩阵、测试、里程碑；
- 界面原型 `prototype/index.html`；
- 真实脚本 gkexam v0.8.1 导入校验（6/6 通过）。

**说明**

- 本版为设计稿，无可运行程序。
