# 项目状态与交接

> 版本：v0.6.0（M5.1 站点隔离） · 作者：by Mr lin · 更新：2026-12-06

## 当前阶段

档案隔离从「每身份」升级为「站点 × 身份」：同一网址的两个入口即使绑定不同身份，也分别使用 `profiles/<站点>/<身份>/` 与独立内核进程；真实内核探针实测首次 `PREV-none`、复开 `PREV-A`，两档案互不串。程序目录不可写时直接报错退出，取消 `%LOCALAPPDATA%` 回退，所有数据只落在便携目录。**未打包；v0.5.0 与 v0.6.0 均未提交**。

## 已完成

1. 技术选型：开源 Chromium 便携内核 + MV3 扩展 + .NET Framework 4.8 WPF 启动器；
2. 设计方案 `doc/DESIGN.md`、实现层方案 `doc/PROJECT.md`；
3. 界面原型 `prototype/index.html`；真实脚本 gkexam v0.8.1 校验通过；
4. M1：启动器骨架、路径探测、日志、单实例、图标、README/CHANGELOG；
5. M2：
   - `config.json` schema v3，原子写入（`.tmp` → `File.Replace` → `.bak`），损坏备份与配置自动修复；
   - 站点管理：添加/编辑/删除，名称/网址/身份校验；同一网址可建多个入口；
   - 身份管理：新增/重命名/删除；拦截最后一个身份与被引用身份；档案移入 `data/backup/deleted-profiles/`；
   - 打开站点：按站点绑定身份拼装 `--user-data-dir` / `--load-extension`，同身份复用进程；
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

## 关键决策

| 日期 | 决策 | 原因 |
|---|---|---|
| 2026-12-05 | 不装进用户浏览器，自带内核 | 商店/签名/组策略限制，离线免管理员 |
| 2026-12-05 | 选开源 Chromium 而非 Chrome for Testing | BSD 许可可分发，支持 `--load-extension` |
| 2026-12-05 | 启动器用 net48 WPF | Win10/11 自带运行时，exe 体积小 |
| 2026-12-05 | 脚本库置 `data/scripts/`，启动前同步 | 程序目录便携，用户可自助导入 |
| 2026-12-05 | 启动时生成 manifest，不用动态注册 | 首版脚本零 GM 依赖，权限可最小化 |
| 2026-12-05 | 脚本中心模型，站点仅入口 | 同一站点可挂多个脚本，按 @match 生效 |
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
| 2026-12-06 | 新档案首次启动分两步打开 | 该快照首次创建档案会丢弃命令行网址，先起窗口再复用档案导航 |
| 2026-12-06 | 日志滚动改为 Background 异步 | 同步 `ScrollIntoView` 在布局中重入，连续日志触发 ItemsControl 不一致并退出 |
| 2026-12-06 | 档案改为站点×身份，而非仅身份 | 用户要求「一个站点的浏览器」与账号绝对不串；同一身份跨站点也不应共享数据 |
| 2026-12-06 | 纯便携：不可写则报错退出 | 用户要求所有文件留在便携包；写入 `%LOCALAPPDATA%` 会脱离 U 盘 |
| 2026-12-06 | 复开同档案不再强制新窗口 | `--new-window` 在该快照上把新窗口放到屏幕外（x=1888）；改为同窗口新标签，会话连续且可见 |
| 2026-12-06 | 删除站点/身份把档案移入备份 | 保留登录态可恢复，避免误删；删除站点还要求对应档案全部关闭 |

## 验证记录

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
| 扩展加载 | 通过 | `--load-extension` 生效；`world: "MAIN"` 脚本可改写页面 DOM 与标题 |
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
| 内核参数 | 通过 | 含独立 `--user-data-dir`、`--load-extension`、`--disable-extensions-except`、末位网址；缺内核时返回「内核尚未安装」 |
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
| 连续写日志后启动器消失 | 同步 `ScrollIntoView` 在布局中重入触发 ItemsControl 不一致；异常处理里写日志再次触发 | 滚动改为 Background 优先级异步；异常与退出补日志 |
| 启动器日志提示未找到内核 | `AppPaths` 以 exe 所在目录为根，不是仓库根 | 内核放 `Launcher.exe` 同级 `chromium\`；开发时可在 bin 目录建 junction |
| 复开站点后新窗口「消失」 | `--new-window` 在该内核/分辨率下把新窗口放到屏幕外（x=1888） | 不再传 `--new-window`，复用进程并在原窗口新标签打开 URL |

## 已知限制

1. 内核为 devel 快照 161.0.8203.0，未在目标机与真实业务站点上验收；
2. 快照缺少 `LICENSES.chromium.html`，打包时必须补齐 Chromium 许可文件；
3. 全新档案首次打开会先留下一个空白「新标签页」，随后在同一窗口打开站点；
4. 「待生效」目前是状态栏提示，尚无「立即重启内核」按钮；
5. `.zip` 批量导入未实现，仅支持多选 `.user.js`；
6. 同档案再次打开在已运行窗口新标签打开，但「已开站点 → 切前台」未做精确窗口聚焦；
7. 只读目录的报错退出仅代码与单测覆盖，未在真实只读 U 盘验收；
8. 未打包、v0.5.0/v0.6.0 未提交、未做目标机验收；
9. 档案隔离已用探针脚本与本地页验证，真实业务站点的账号登录仍需人工验收；
10. 目标机 Windows 版本、打印需求、应用名与图标待最终确认（图标为占位版）。

## 下一步

1. M6 完整界面状态机与错误提示；补「立即重启内核」按钮与 `.zip` 批量导入；
2. M7 打包（exe 带版本号、内核 + 许可文件随包）、目标机验收与 README 定稿；
3. 首次打开后自动关闭空白新标签页（可选优化）。

## 常用命令

```powershell
# 构建（Release）
dotnet build src/Launcher/Launcher.csproj -c Release

# 运行
src\Launcher\bin\Release\net48\Launcher.exe

# 测试（17 组 / 160 项断言）
dotnet run --project test/ConsoleTests -c Release

# 查看日志（构建产物目录内）
type src\Launcher\bin\Release\net48\logs\app-*.log
```
