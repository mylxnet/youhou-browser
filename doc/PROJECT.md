# 优猴浏览器 技术方案

> 版本：v1.0.0（多身份为主 + 内置打包 + 启动器更名） · 作者：by Mr lin · 日期：2026-12-06
> 产品定位：多身份隔离登录为主，油猴脚本为可选增强。
> 本文件是**实现层**技术文档；产品目的、交互规则、边界口径以 [DESIGN.md](DESIGN.md) 为准。

---

## 一、目标与范围

### 1.1 本版本（v1）交付

- Windows 10/11 桌面程序，绿色目录，离线可用，免管理员；
- **主功能：多身份隔离登录**。同一网址可建多个站点入口并绑定不同身份，同时登录多个账号；
- 每个「站点 × 身份」独立 profile 与 Chromium 进程，Cookie、localStorage、IndexedDB、缓存互不可见；
- 站点入口、身份管理、窗口身份标识、实时日志、单实例启动器；
- 个人便携打包：导出站点、身份、内核与可选脚本，换机重新登录即可用；
- **可选增强**：导入、新建/编辑、更新、禁用、删除 `.user.js`；不导入脚本时多身份功能完整可用。

### 1.2 v1 不做

| 项 | 原因 | 后续 |
|---|---|---|
| `GM_*` 接口适配 | 首个脚本 `@grant none`；适配层需隔离世界 + 消息桥，单独排期 | v2 |
| `@require` 本地化 | 需要文件选择与多文件按序注入 | v2 |
| 油猴 zip 批量导入 | 需要 zip 解压与逐条确认交互 | v2 |
| 商店/组策略分发 | 与离线自带内核路线冲突 | 不做 |
| 云同步、自动更新 | 内网环境默认不联网 | 不做 |

## 二、总体架构

```
┌────────────────────────── 启动器（WPF / net48） ──────────────────────────┐
│  MainWindow + MainViewModel                                                │
│  ┌────────────┬────────────┬────────────┬────────────┬─────────────────┐  │
│  │ ConfigSvc  │ ImportSvc  │ LibrarySvc │ ManifestSvc│ ProcessRegistry │  │
│  │ 配置读写    │ 校验/落盘   │ 库/同步     │ 生成清单    │ 进程跟踪/收口     │  │
│  └─────┬──────┴─────┬──────┴─────┬──────┴─────┬──────┴────────┬────────┘  │
│        │            │            │            │               │           │
│   config.json   data/scripts   ext/scripts   ext/manifest.json  chromium.exe│
└────────┼────────────┼────────────┼────────────┼───────────────┼───────────┘
         │            │            │            │               │
         └────────────┴────────────┴────────────┴───────────────┘
                         文件系统（程序目录，全离线）

Chrome 进程 × N（每个站点×身份档案一个）
  --user-data-dir="profiles/<站点id>/<身份id>"
  --remote-debugging-port=0（启动器经 127.0.0.1 加载 ext\ 后导航）
```

设计原则：

1. **单一写者**：只有启动器写配置文件、脚本库、manifest；浏览器只读；
2. **派生目录可重建**：`ext/scripts` 与 `ext/manifest.json` 每次启动由脚本库重新生成，坏了可删；
3. **源与产物分离**：`data/scripts` 是源，`ext/scripts` 是产物；
4. **不执行用户脚本**：启动器只解析、存储、排版，脚本只在 Chromium 中运行。

## 三、技术栈与版本基线

| 项 | 选择 | 约束 |
|---|---|---|
| 操作系统 | Windows 10 1903+ / Windows 11 | 目标机办公环境 |
| 运行时 | .NET Framework 4.8 | 系统自带，免安装 |
| 语言 | C# 7.3 | net48 默认支持上限附近，避免新语法 |
| UI | WPF | 原生窗口、DPI 支持、无第三方 UI 库 |
| 内核 | Chrome 便携副本 | 158.0.8127.108（Win x64，含 H.264/AAC 与 Widevine 4.10.3112.0），锁版本 + SHA256 |
| 扩展 | Manifest V3 | 最小权限，无远程代码 |
| 构建 | .NET SDK 8 + ReferenceAssemblies 包；PowerShell 7 打包 | 国内 NuGet 镜像 |
| 安装形态 | 免安装目录（zip） | 不用 MSI，不做自注册 |

构建说明：net48 不支持单文件发布，启动器 exe 为普通文件（约 200–500 KB），随目录分发；「免装依赖」由系统自带 Framework 满足。

## 四、工程结构

```
youhou/
├─ src/Launcher/
│   ├─ Launcher.csproj            net48 + UseWPF
│   ├─ app.manifest               PerMonitorV2 DPI
│   ├─ App.xaml / App.xaml.cs     单实例、全局异常
│   ├─ MainWindow.xaml(.cs)       主界面
│   ├─ ScriptEditorWindow.xaml(.cs) 脚本编辑器
│   ├─ Models/
│   │   ├─ AppConfig.cs           配置根
│   │   ├─ IdentityEntry.cs
│   │   ├─ ScriptEntry.cs
│   │   ├─ SiteEntry.cs
│   │   ├─ ParseResult.cs
│   │   └─ LogItem.cs
│   ├─ Services/
│   │   ├─ PathService.cs         路径与可写性探测
│   │   ├─ ConfigService.cs       加载/保存/损坏恢复
│   │   ├─ UserscriptParser.cs    头部解析与校验
│   │   ├─ ImportService.cs       冲突、备份、落盘、待生效
│   │   ├─ ScriptLibraryService.cs 源库→ext 同步
│   │   ├─ ManifestService.cs     生成 manifest
│   │   ├─ IdentityService.cs     身份 CRUD
│   │   ├─ BrowserLauncher.cs     参数拼装、进程启动
│   │   ├─ ProcessRegistry.cs     进程跟踪与统一关闭
│   │   ├─ WindowTitleService.cs  窗口标题追加身份名
│   │   └─ LogService.cs          文件日志 + UI 环形缓冲
│   ├─ ViewModels/MainViewModel.cs
│   └─ Assets/app.ico
├─ ext/
│   ├─ manifest.json              运行时生成（不入 git）
│   ├─ manifest.template.json     固定字段模板
│   └─ scripts/                   运行时同步（不入 git）
├─ data/                          用户数据（不入 git）
│   ├─ scripts/
│   ├─ backup/scripts/<sha8>/
│   └─ backup/deleted/
├─ profiles/<站点>/<身份>/        每个站点入口按身份保存的浏览器档案（不入 git）
├─ data/backup/deleted-sites/      删除站点时移入的整站档案（不入 git）
├─ data/backup/deleted-profiles/   删除身份时清理的遗留档案（不入 git）
├─ chromium/                      便携内核（不入 git）
├─ tools/kernel.json              内核版本、下载源、SHA256
├─ scripts/
│   ├─ fetch-kernel.ps1
│   ├─ build.ps1
│   └─ package.ps1
├─ test/ConsoleTests/             零依赖解析/排序测试
├─ prototype/                     界面原型
├─ doc/
└─ config.json                    运行时生成，随包可带默认值
```

## 五、数据与配置

### 5.1 config.json（v3）

```json
{
  "version": 3,
  "identities": [
    { "id": "default", "name": "默认", "note": "" },
    { "id": "admin",   "name": "管理员", "note": "第二账号" }
  ],
  "scripts": [
    {
      "name": "gkexam 自动答题 1246-1340",
      "version": "0.8.1",
      "file": "s_9f3a1c2d.user.js",
      "matches": [
        "https://gwypx.gsdj.gov.cn/gradeExam/gradeExamInfo.do*",
        "http://gwypx.gsdj.gov.cn/gradeExam/gradeExamInfo.do*"
      ],
      "runAt": "document-idle",
      "order": 1,
      "enabled": true,
      "sha256": "9f3a1c2d...",
      "size": 52778,
      "importedAt": "2026-12-05T22:20:00+08:00",
      "sourceFile": "gkexam-1246-1340 (1).user.js",
      "grants": ["none"],
      "requires": []
    }
  ],
  "sites": [
    {
      "name": "党建考试 · 账号A",
      "url": "https://gwypx.gsdj.gov.cn/gradeExam/gradeExamInfo.do?courseId=1246&gradeId=15",
      "identityId": "default"
    },
    {
      "name": "党建考试 · 账号B",
      "url": "https://gwypx.gsdj.gov.cn/gradeExam/gradeExamInfo.do?courseId=1246&gradeId=15",
      "identityId": "admin"
    }
  ],
  "cert": { "allowSelfSigned": true, "spkiHashes": [] },
  "settings": { "lastIdentity": "default", "logKeepDays": 7 }
}
```

字段约束：

| 字段 | 规则 |
|---|---|
| `identities[].id` | `^[a-z0-9_-]{1,32}$`，ASCII；档案目录 `profiles/<siteId>/<identityId>` |
| `scripts[].file` | `s_<sha256前8位>.user.js`，由内容哈希生成 |
| `scripts[].order` | 递增整数，导入顺序；同 run-at 内排序依据 |
| `scripts[].matches` | 仅接受 Chrome match pattern，不接受正则 `@include` |
| 所有时间 | ISO 8601 带时区 |
| `sites[]` | 用户自行添加的快捷入口（名称 + 地址 + `identityId`），与脚本无绑定；脚本生效只看 `matches` |
| `sites[].identityId` | 必填，引用 `identities[].id`；同网址可建多条、绑定不同身份 |

### 5.2 读写策略

- 保存配置：写 `config.json.tmp` → `File.Replace` 覆盖，保留 `config.json.bak`；
- 配置损坏：自动改名 `config.corrupt-<时间戳>.json`，用默认配置启动并在日志中告警；
- 路径可写性：启动时在程序目录写探针文件；失败直接报错退出，不回退任何外部目录（保证 U 盘便携、数据不外泄）；
- 所有相对路径以程序目录为基准，运行时转绝对路径。

## 六、核心模块设计

> 产品优先级：身份/站点/档案/进程是主线；脚本解析与注入是可选增强模块。下文按现有实现顺序排列，不代表产品优先级。

### 6.1 UserscriptParser

**输入**：文件字节 + 原始文件名；**输出**：`ParseResult`（成功条目或错误码）。

处理步骤：

1. 大小检查：`> 2 MB` → `E-IMP-006`；
2. 编码检查：存在 `EF BB BF` → `E-IMP-007`（要求 UTF-8 无 BOM）；
3. 解码：严格 UTF-8，失败 → `E-IMP-008`；
4. 截取 `// ==UserScript==` 到 `// ==/UserScript==`，缺失 → `E-IMP-001`；
5. 逐行提取 `@key value`，支持多值（match/include/grant/require）；
6. 必填：`@name`、至少一条 `@match`/`@include`；
7. `@match` 只接受 `http/https` 通配模式；`@include` 若是 `/正则/` 形式 → `E-IMP-010`；
8. `@grant`：仅允许缺省或 `none`，否则 `E-IMP-011` 并列出接口名；
9. `@require`：非空 → `E-IMP-012`（v1 不支持）；
10. `@run-at`：`document-start|document-end|document-idle`，缺省 `document-idle`；
11. 版本：提取 `@version`，缺失按 `0.0.0`；
12. 计算 SHA256，生成 `file = s_<sha8>.user.js`。

版本比较：按 `.` 切分、逐段数值比较，非数字段按字符串比较；用于同名脚本的新旧判断。

`@run-at` → manifest `run_at`：

| 油猴 | manifest |
|---|---|
| document-start | document_start |
| document-end | document_end |
| document-idle（缺省） | document_idle |

### 6.2 ImportService

```
导入请求（文件/拖拽）
  → 读字节 → Parser → 失败则提示错误码，不落盘
  → 同名冲突：@name 相同
       新版本更高 → 提示"更新"
       相同或更低 → 覆盖 / 另存 / 取消
  → 覆盖前：旧文件复制到 data/backup/scripts/<旧sha8>/<时间戳>.user.js
  → 写入 data/scripts/s_<sha8>.user.js（原子写）
  → 更新 config：追加或替换条目，order 取当前最大值+1
  → 记录日志（时间、来源名、SHA256、匹配规则）
  → 浏览器在运行 → 状态栏提示「有改动待生效」，不假装即时生效
```

备份保留：每个脚本目录保留最近 3 份，超出按时间删除最旧。

### 6.3 ScriptLibraryService（v0.4.0 已实现）

- `Sync(paths, config)`：只处理启用且源文件存在的脚本；目标文件缺失或内容不同才复制；
- 复制走 `dest.tmp` + `File.Replace`/`File.Move`，避免半成品；
- 删除 `ext/scripts/` 下不在当前集合的 `.user.js`；
- 源文件缺失的启用脚本跳过并返回警告；只在**启动时**执行，浏览器运行中不写 `ext/`。

### 6.4 ManifestService（v0.4.0 已实现）

- 读取启用且源文件存在的脚本，按 `@run-at` 优先级分组：`document_start` < `document_end` < `document_idle`；
- 组内按 `order` 升序，再按文件名保证确定性；
- 每个脚本生成一条 `content_scripts`，字段为 `matches`、`js`、`run_at`、`world: "MAIN"`；
- 生成最小 MV3 manifest（`manifest_version`、`name`、`version`、`description`、`content_scripts`），UTF-8 无 BOM；
- 写 `manifest.json.tmp` 后替换；
- 扩展 `version` 固定 `1.0.0`（Manifest 版本只接受数字段，与应用版本解耦）。

### 6.5 IdentityService

| 操作 | 规则 |
|---|---|
| 创建 | 输入显示名，系统生成 `id`（如 `id_1a2b`）；不预建档案目录，打开站点时才生成 `profiles/<siteId>/<identityId>` |
| 改名 | 只改 `name`，不改目录 |
| 删除 | 先确认；被站点引用时要求先改绑或同时删除站点；扫描各站点下同名档案，移入 `data/backup/deleted-profiles/<站点>-<身份>-<时间戳>`，不物理删除 |
| 默认 | 首次启动自动建 `default` |

隔离：档案键 `siteId/identityId`；Cookie、localStorage、IndexedDB、缓存、`chrome.storage` 均随档案隔离；`ext/` 与 `config.json` 共享。

### 6.6 BrowserLauncher 与 ProcessRegistry

启动参数（每次一个站点×身份档案一个进程）：

```
chromium.exe
  --user-data-dir="<root>\profiles\<siteId>\<identityId>"
  --remote-debugging-port=0
  --no-first-run
  --no-default-browser-check
  --disable-sync
  --lang=zh-CN
  [--ignore-certificate-errors-spki-list=<hash1>,<hash2>]   // 可选
  <startUrl>                                                // 仅复用已运行进程时
```

新起进程时先不带网址空启动，读取档案目录下 `DevToolsActivePort`，通过 `Extensions.loadUnpacked` 加载 `ext\`，确认扩展后台 target 出现后再 `Page.navigate` 到站点；扩展由 `ManifestService` 生成，含空后台 `bg.js` 作为安装完成信号。

- `ProcessStartInfo`: `UseShellExecute=false`，`WorkingDirectory=<root>`，参数逐个加引号；
- 启动后记录 `profileKey (siteId/identityId) → rootPid`；`WaitForExit` 异步监听，退出码写日志；
- 同一档案再次启动：Chromium 自行复用现有实例，URL 在已开窗口的新标签打开（不强制另开窗口，避免新窗口落到屏幕外）；
- 窗口标识：`WindowTitleService` 每 600ms 遍历已登记档案的可见顶层窗口，把标题补成 `页面标题 - Chromium - 身份名`；只改窗口标题，不改网页 `document.title`；
- 删除站点：若该站点仍有档案在运行则拒绝；删除配置后把 `profiles/<siteId>/` 移入 `data/backup/deleted-sites/`；
- 关闭：先 `CloseMainWindow()`，等 3 秒；未退则 `taskkill /PID <pid> /T /F`；
- 启动器退出时若有档案运行：弹确认「一并关闭 / 取消」，确认后逐个关闭并等待退出。

### 6.7 ConfigService / LogService

- `ConfigService`：加载、校验、迁移（`version` 字段）、原子保存、损坏恢复；
- `LogService`：UI 环形缓冲 2000 条 + 文件日志 `logs/app-yyyyMMdd.log`；按 `logKeepDays` 清理；
- 日志内容：操作、路径、进程参数（不含密码）、错误码、退出码。

## 七、扩展设计

### 7.1 manifest 生成示例（两个脚本同站点）

```json
{
  "manifest_version": 3,
  "name": "优猴脚本容器",
  "version": "1.0.0",
  "description": "离线注入用户导入的脚本",
  "content_scripts": [
    {
      "matches": ["https://gwypx.gsdj.gov.cn/gradeExam/gradeExamInfo.do*",
                  "http://gwypx.gsdj.gov.cn/gradeExam/gradeExamInfo.do*"],
      "js": ["scripts/s_9f3a1c2d.user.js"],
      "run_at": "document_idle",
      "world": "MAIN",
      "all_frames": false
    },
    {
      "matches": ["https://gwypx.gsdj.gov.cn/gradeExam/gradeExamInfo.do*"],
      "js": ["scripts/s_5b7c9e01.user.js"],
      "run_at": "document_idle",
      "world": "MAIN",
      "all_frames": false
    }
  ]
}
```

### 7.2 世界（world）策略

| 脚本 `@grant` | 注入世界 | 说明 |
|---|---|---|
| 缺省 / `none` | `MAIN` | 与油猴 `@grant none` 等价，可用页面 `fetch`、`location` |
| 其他 GM 接口 | `ISOLATED` + 适配层 | **v1 拒绝导入**；v2 实现 background 代发请求 |

### 7.3 权限与安全

- v1 权限为空 `"permissions": []`，不申请 `host_permissions`；
- 不启用远程代码，脚本随包明文；
- MAIN 世界脚本拿不到 `chrome.*` API，权限边界等同页面脚本，这是可接受的风险上限；
- 导入界面固定提示「仅导入可信来源」，每次导入记录 SHA256。

## 八、关键时序

### 8.1 启动

1. 以固定名称 `Local\YouhouApp.Browser` 创建单实例互斥体（全机当前用户会话内唯一，与程序目录无关），已有实例则 `SetForegroundWindow` 后立即退出（退出码 0，不写配置与日志）；
2. `PathService` 探测可写目录，确定 Root；
3. `ConfigService.Load()`，异常走恢复流程；
4. 校验 `chromium/`、`ext/manifest.template.json` 存在；
5. `ScriptLibraryService.Sync()` → `ManifestService.Generate()`；
6. 打开主窗口，恢复上次身份；
7. 用户点「打开」→ 启动对应身份进程。

启动流程任一步抛异常：写错误日志 → 弹窗（缺 `FileNotFoundException` / `FileLoadException` / `BadImageFormatException` / `DirectoryNotFoundException` 时提示缺少运行文件、先完整解压再运行 `YouhouBrowser.exe`）→ `Shutdown(1)`，`OnExit` 释放互斥体，不残留后台进程。

### 8.2 导入（浏览器未运行）

解析 → 校验 → 冲突处理 → 备份 → 写源库 → 更新配置 → pending → 日志。

### 8.3 打开站点（按站点×身份档案）

```
用户打开站点条目
  → 以 site.id + site.identityId 组成档案键
  → 该档案进程未运行：启动 chromium --user-data-dir=profiles/<siteId>/<identityId> <site.url>
  → 该档案进程已运行：复用进程，在已开窗口的新标签打开 URL（登录态延续）
  → 不影响其它站点或其它身份的进程与窗口
```

同一网址建立两个站点条目、绑定两个身份，即得到两个独立浏览器进程；两者可同时登录不同账号，Cookie、localStorage、缓存互不干扰。即使两个条目绑定同一身份，也因站点不同而各自使用独立档案。

### 8.4 导入（浏览器运行中）

同上，但提示「待生效」；点「立即重启」：关闭该身份进程 → 重新 Sync+Generate → 重新启动。

### 8.5 退出

有运行中身份 → 确认 → 逐个关闭 → 保存配置 → 退出。

## 九、并发与一致性

| 风险 | 处理 |
|---|---|
| 双开启动器 | 命名互斥体 `Local\YouhouApp.Browser`，全机唯一，任意目录都互斥 |
| 配置写一半 | 临时文件 + `File.Replace` |
| 浏览器读 manifest 时被改 | 只在启动前生成，运行期不写 |
| 同身份双启动 | Chromium 自身复用；启动器记录"已运行" |
| 导入与同步竞争 | 同步只在启动前；导入只写源库与配置 |
| 进程残留 | 退出前统一关闭；记录 PID；启动时清理无效记录 |

## 十、安全边界

1. **不执行脚本**：启动器仅做文本解析与文件复制；
2. **MAIN 世界**：脚本与页面同权，无法调用扩展 API；
3. **可信来源**：固定提示 + SHA256 留痕，不做签名校验（内网自用）；
4. **权限最小**：扩展 v1 零权限；
5. **路径安全**：脚本文件名由哈希生成，不使用用户输入拼接路径；
6. **日志**：不记录账号密码，只记录 URL 与操作。

## 十一、错误处理矩阵

| 场景 | 检测 | 提示 | 恢复 |
|---|---|---|---|
| 内核目录缺失 | 启动检查 | "缺少 chromium/，请重新解压完整包" | 阻止启动 |
| manifest 模板缺失 | 启动检查 | 同上 | 阻止启动 |
| 配置损坏 | 反序列化失败 | "配置已损坏，已备份并重建" | 自动恢复默认 |
| 程序目录不可写 | 探针失败 | "已切换到用户目录" | 自动切 LocalAppData |
| 脚本非 UTF-8 / 带 BOM | 解析 | 错误码与修正建议 | 拒绝导入 |
| 缺 @match | 解析 | "脚本不会在任何页面生效" | 拒绝导入 |
| 含 GM 接口 | 解析 | 列出接口名，"当前版本暂不支持" | 拒绝导入 |
| 同名冲突 | 比对 | 更新/覆盖/另存/取消 | 用户选择 |
| 备份失败 | IO 异常 | "未能备份旧版本，已取消覆盖" | 中止导入 |
| 磁盘已满 | IO 异常 | "磁盘空间不足" | 中止操作 |
| 档案被占用 | 启动异常/锁检测 | "该身份可能已在运行" | 提示复用或关闭 |
| 内核异常退出 | 退出码 | 日志记录退出码 | 可重试 |
| 启动器重复启动（任意目录） | 互斥体 `Local\YouhouApp.Browser` | 无提示，唤起窗口 | 第二实例退出码 0 退出 |
| 启动阶段异常 / 缺运行文件 | 启动 try/catch | 弹窗说明原因；缺文件提示先完整解压再运行 | 退出码 1 退出并释放互斥体 |

错误码：`E-IMP-001` 头部缺失、`002` 名称缺失、`003` 匹配缺失、`006` 超大小、`007` BOM、`008` 非 UTF-8、`010` 正则 include、`011` GM 接口、`012` 外部 require、`020` 冲突取消、`021` 备份失败、`022` 写盘失败。

## 十二、UI 规格

- 窗口 960×600，最小 880×560，PerMonitorV2 DPI；
- 布局：顶栏（名称、版本、作者、身份、打包）；左侧（站点/脚本切换 + 列表 + 内核版本），启动默认选中站点；右侧（地址栏/详情 + 日志）；底部（状态、数据目录、运行身份）；
- 产品优先级：站点/身份/打开/打包在前，脚本管理作为顶栏增强入口；
- 站点页：用户添加/编辑/删除站点（名称 + 地址 + 身份），列表项显示绑定身份；双击或按钮按绑定身份打开；不展示、不配置站点与脚本的绑定关系；
- 状态：未启动 / 正在启动 / 就绪 / 有改动待生效；长操作按钮禁用；
- 危险操作（删除脚本、删除身份、退出时关闭所有窗口）一律二次确认；
- 版本号显示在署名之前：「vX.Y.Z · by Mr lin」；
- 浏览器窗口标题追加身份名，便于任务栏悬停区分账号（格式 `页面标题 - Chromium - 身份名`）；
- 图标：`Assets/app.ico`，待提供。

## 十三、构建与打包

```powershell
# 1. 拉内核（一次）
pwsh scripts/fetch-kernel.ps1        # 按 tools/kernel.json 下载并校验 SHA256
# 2. 构建启动器
dotnet build src/Launcher/Launcher.csproj -c Release
# 3. 组装目录
#    dist/YouhouApp-v<版本>-win64/：YouhouBrowser.exe + YouhouBrowser.exe.config
#    + Newtonsoft.Json.dll + chromium/ + LICENSES/ + README.txt
# 4. 打包
#    C:\Windows\System32\tar.exe -a -c -f dist\YouhouApp-v<版本>-win64.zip -C dist YouhouApp-v<版本>-win64
```

约束：

- 二进制、内核、profile 不入 git；
- 打包脚本与 `tools/kernel.json` 保留；
- 应用内打包（v0.7.0）：顶栏「打包」按白名单生成个人便携 zip（启动器、DLL、内核、许可证、配置引用脚本、配置快照、包内说明），默认排除 profiles/logs/backup/ext/缓存；配置快照移除 `sourceFile`；解压后首次打开站点需重新登录；
- 包内启动器为 `YouhouBrowser.exe`（项目文件仍为 `Launcher.csproj`），版本写入 exe 属性、界面、README 与包名；
- 包名 ASCII，目录与 zip 同名；
- 内核升级：替换 `chromium/`，保留 `profiles/` 与 `data/`；
- 随包附 Newtonsoft MIT、`NOTICE.txt` 与内核自带 `ABOUT`；Chrome 为 Google 构建（含专有组件），NOTICE 如实说明来源、版本与再分发提示；Widevine 许可随 `WidevineCdm` 目录分发；

## 十四、测试方案

### 14.1 单元测试（test/ConsoleTests，零依赖断言）

| 用例 | 输入 | 预期 |
|---|---|---|
| 正常脚本 | gkexam 原文 | 6/6 通过，matches=2，runAt=document-idle |
| 缺头部 | 普通 JS | E-IMP-001 |
| 缺名称 | 无 @name | E-IMP-002 |
| 缺匹配 | 无 @match | E-IMP-003 |
| 含 GM 接口 | @grant GM_setValue | E-IMP-011 |
| 外部 require | @require https://… | E-IMP-012 |
| 正则 include | @include /^https:/ | E-IMP-010 |
| 带 BOM | UTF-8 BOM | E-IMP-007 |
| 超大文件 | 2.1 MB | E-IMP-006 |
| 版本比较 | 0.8.1 vs 0.10.0 | 后者更高 |
| 排序 | 两脚本不同 run-at | start 在 idle 前 |
| manifest 生成 | 两脚本同站点 | 两条 content_scripts，顺序正确 |
| 哈希命名 | 同一内容两次导入 | 文件同名、幂等跳过 |
| 同名冲突 | 同内容/更高版本/更低版本 | 幂等跳过；默认覆盖；弹窗选择另存或取消 |
| 备份保留 | 同一脚本覆盖 4 次 | 备份目录只留最近 3 份 |
| 脚本删除 | 删除已导入脚本 | 文件移入备份，配置条目移除 |
| 扩展同步 | 2 启用 + 1 禁用 + 1 过期文件 | 只复制启用脚本，过期文件清除 |
| 同步幂等 | 连续两次同步 | 第二次复制 0、清理 0 |
| manifest 排序 | start/end/idle 混合、同组 order 不同 | start 最前，同组 order 小者在前 |
| manifest 字段 | 正常脚本 | `world=MAIN`、`run_at` 下划线、无 BOM、无 `.tmp` |
| 空脚本库 | 无启用脚本 | 生成空 `content_scripts` 数组 |
| 打包白名单 | 2 站点/2 身份/1 脚本 + 内核/许可证/噪声目录 | 仅含白名单文件，排除 profiles/logs/backup/ext/孤儿脚本 |
| 打包配置快照 | 导入脚本含本机 `sourceFile` | 包内 `config.json` 无 `sourceFile`、无本机路径 |
| 打包取消 | 已取消的令牌 | 不留下 zip 或 `.partial` |
| 打包前置校验 | 缺脚本、缺内核 | 阻止打包并返回原因 |

命令：`dotnet run --project test/ConsoleTests -c Release`。

### 14.2 集成测试（真实内核）

| 用例 | 预期 |
|---|---|
| 启动一个身份打开 gkexam 页面 | 脚本面板出现，自动勾选 |
| 两身份同时打开同站点 | 两个进程、两份 profile |
| 同网址两个站点绑定不同身份 | 分别打开后两个进程同时在线，登录态互不影响 |
| 同网址两个站点绑定同一身份 | 复用同一进程，共享登录态 |
| 导入后重启生效 | 新脚本生效 |
| 禁用脚本后重启 | 不再注入 |
| 关闭启动器 | 所有内核退出 |

### 14.3 人工验收（需真实账号）

双账号同时在线、刷新/重启后各自保留、打印、断网运行、U 盘路径、中文与空格路径。

## 十五、里程碑与工作量

| 阶段 | 内容 | 人日 | 状态 |
|---|---|---|---|
| M1 | 工程骨架、路径、日志、单实例 | 1.5 | 已完成 |
| M2 | 配置、站点绑定身份、身份、进程管理 | 2 | 已完成 |
| M3 | 解析、导入、备份、校验 | 2.5 | 已完成 |
| M4 | 同步、manifest、扩展骨架 | 1.5 | 已完成 |
| M5 | 内核接入 | 1 | 已完成 |
| M5.1 | 站点×身份档案隔离、纯便携路径 | 1 | 已完成 |
| M6 | 完整界面与状态机 | 2.5 | 待开始 |
| M7 | 打包与自测 | 1 | 已完成（打包与自测；目标机验收待做） |
| M8 | 脚本编辑器 | 1 | 已完成 |
| M9 | 内置便携打包 | 1 | 已完成（本机 UI 验证；完整内核/目标机待验收） |
| 缓冲 | 环境与兼容问题 | 2 | — |
| 合计 | | 约 15 人日 | — |

M1 实际落地：`src/Launcher/`（App/主窗口/路径/日志/单实例/图标），Release 构建通过，启动与单实例已实测。

M2 实际落地：`Models/`（AppConfig/IdentityEntry/SiteEntry/ScriptEntry）、`Services/`（ConfigService/IdentityService/SiteService/ProcessRegistry/BrowserLauncher）、站点与身份对话框；JSON 由 `Newtonsoft.Json` 13.0.3 读写（`System.Web.Extensions` 会触发 XAML 编译器缺少 System.Web 引用的问题）；`test/ConsoleTests` 58 项断言通过，UI Automation 实测同网址双身份站点落盘与退出收口。

M3 实际落地：`Services/`（UserscriptParser/ImportService/ScriptStorage/ScriptService）、`ViewModels/ScriptRow`、`ScriptConflictWindow` 与脚本页；解析覆盖 E-IMP-001～022，导入支持同内容幂等、同名覆盖/另存/取消、覆盖前备份保留 3 份、脚本原子写与删除入备份；`test/ConsoleTests` 扩至 14 组 / 116 项断言，UI Automation 经真实文件对话框导入并禁用后回读配置通过。

M4 实际落地：`ScriptLibraryService`（同步/清理/内容比较/原子复制/缺失警告）与 `ManifestService`（run-at 分组、order 排序、world MAIN、无 BOM、原子替换）；启动时生成扩展并记录启用/复制/清理数量，运行中改动只提示待生效；`test/ConsoleTests` 17 组 / 149 项断言，端到端实测空库→导入→重启同步→禁用→重启清理全链路通过。

M5 实际落地（v0.5.0）：官方 Chromium 快照 161.0.8203.0 放在 `Launcher.exe` 同级 `chromium\`，`--load-extension` 加载运行时生成的扩展，`world: "MAIN"` 脚本真实执行；本地测试页标题被改为 `UH-INJECTED` 并出现 `INJECTED-OK` 标记。该快照首次创建档案会丢弃命令行网址，`BrowserLauncher` 对首次启动采用「先起窗口、再复用档案打开网址」两步；已有档案直接带网址启动。另修复日志列表同步滚动导致的 ItemsControl 异常退出。

M5.1 实际落地（v0.6.0）：档案目录与进程登记键改为 `siteId/identityId`；`ProcessRegistry` 增加 `IsAnyRunning` 供删除站点时拦截运行中档案；`SiteService.Delete` 把整站档案移入 `data/backup/deleted-sites/`；`IdentityService.Delete` 清理各站点遗留同名档案至 `deleted-profiles/`；`PathService` 移除 LocalAppData 回退，探针失败直接抛错并在 `App` 中提示退出。`test/ConsoleTests` 17 组 / 160 项断言通过；真实内核实测同网址双入口（不同身份）互不串档，复开入口 A 会话延续为 `PREV-A`。

M7 实际落地（v0.6.1）：生成 `dist/YouhouApp-v0.6.1-win64/` 与同名 zip（约 472 MB，SHA256 `5ED421E3...BBF013`），含启动器、`Newtonsoft.Json.dll`、`chromium/`、`LICENSES/`、`README.txt`；包目录与 zip 解压副本分别实跑，页面标题 `PACK-OK`、档案落在包内 `profiles/site_pack01/default`、退出码 0 且内核进程清零。修复新档案首启时第二次导航可能早于实例通道就绪而丢失空白页的问题（`WaitForWindow` 后等待 1.5 秒）。内核快照未内置 `LICENSES.chromium.html` 与 credits 页，改附对应 revision 的 BSD 全文并在 NOTICE 说明。

v0.6.2 界面调整：左栏标签顺序改为「站点」在前、「脚本」在后，启动默认进入站点页；版本升至 0.6.2，便携包重打为 `YouhouApp-v0.6.2-win64`（SHA256 `3DBBA3FF...BCC2B`），包解压启动日志为 v0.6.2、默认站点页、退出码 0。

v0.6.3 窗口标识：新增 `WindowTitleService`，启动器为已登记档案的可见顶层窗口追加 ` - 身份名`（如 `页面标题 - Chromium - 管理员`），页面自身改标题后 600ms 内补回；不改网页 `document.title`。`test/ConsoleTests` 增至 17 组 / 164 项断言；真实内核本地页实测初始与改名后标题均带身份名，退出码 0、内核 0 个。

M8 实际落地（v0.6.4）：`ScriptEditorWindow` 提供新建/编辑两种模式，左侧行号文本区、右侧实时解析预览（`@name`/`@version`/`@match`/`@run-at`/`@grant`/文件名），支持 Ctrl+S、载入示例与清空；`ImportService.ImportText` 复用字节解析与 `ImportParsed`，新增可选 `targetEntry` 使编辑固定更新原条目并保留 `enabled`/`order`，改名撞到其他脚本返回 E-IMP-023；新建同名仍走覆盖/另存/取消。`MainWindow` 增加「新建脚本/编辑/双击」入口，并在无内核运行时于打开站点前重建扩展与 manifest，使导入或编辑后的脚本无需重启启动器即可下次生效。`test/ConsoleTests` 增至 18 组 / 182 项断言；WPF UI Automation 完成新建、非法输入禁用保存、编辑回读与改版本保存，退出码 0。便携包重打为 `dist/YouhouApp-v0.6.4-win64/` 与 zip（481,747,136 字节，SHA256 `97F4918C...9419E1`），目录与解压副本冒烟通过。

品牌统一（v0.6.5）：产品显示名由「优猴桌面版」改为「优猴浏览器」，同步到主窗口标题、应用入口标题、错误对话框标题、`Launcher.csproj` 的 AssemblyTitle/Product、扩展 manifest 名（`优猴浏览器脚本注入`）与描述、README/设计/技术/状态文档及界面原型；程序集名、包名与数据目录等内部标识保持 `YouhouApp` 不变。版本升至 0.6.5；Release 构建 0 警告 0 错误、182 项断言通过，UI Automation 实测窗口名与产品名均为「优猴浏览器」、FileVersion 0.6.5.0、退出码 0。便携包重打为 `dist/YouhouApp-v0.6.5-win64/` 与 zip（481,747,973 字节，SHA256 `2F7CAE50...0CB9FB`），目录包与解压副本冒烟通过。

界面重排（v0.6.6）：按先前确认的 B 方案落地。主窗口取消左栏「站点/脚本」标签页，站点列表常驻；顶栏新增带数量徽标的「脚本」按钮，点击后在主窗口内整页切换脚本管理，不另开窗口。管理页含「‹ 返回站点」、总数/启用统计、上传/新建/编辑/启用禁用/删除工具栏、五列表格（名称与文件、版本、匹配、状态、导入时间）与底部统计；双击行仍可编辑。上传/新建/编辑/冲突/备份/启停/删除完全复用既有服务。版本升至 0.6.6；Release 构建 0 警告 0 错误、182 项断言通过；WPF UI Automation 验证旧标签已移除、整页可开关、统计与 4 行列表渲染、禁用/启用刷新、返回站点；README 截图同步更新。便携包重打为 `dist/YouhouApp-v0.6.6-win64/` 与 zip（481,748,962 字节，268 个文件，SHA256 `6D55F7EE...84E981`），目录包与解压副本冒烟通过。

启动器更名（v1.0.0）：用户可见可执行文件由 `Launcher.exe` 改为 `YouhouBrowser.exe`，输出配置同步为 `YouhouBrowser.exe.config`；项目文件 `Launcher.csproj`、根命名空间 `YouhouApp` 与目录结构保持不变。`app.manifest` 程序集标识改为 `YouhouApp.Browser`，单实例互斥体由 `Local\YouhouApp.Launcher` 改为 `Local\YouhouApp.Browser`。应用内打包白名单、包内 `README-PACKAGE.txt`、控制台打包测试与用户/开发文档全部切换到新文件名。版本升至 1.0.0；Release 构建 0 警告 0 错误，`test/ConsoleTests` 19 组 / 221 项断言通过，产物 FileVersion 1.0.0.0。正式 dist v1.0.0 已产出：`dist/YouhouApp-v1.0.0-win64/` 与同名 zip，267 个文件（内核 259），494,309,568 字节，SHA256 `17140DB9...AED16`；无 config/profiles/data/ext/logs/debug.log，`unzip -t` 无错误，解压副本启动日志 v1.0.0、退出码 0、无残留。GitHub Release v1.0.0 已创建并上传正式 zip：Release ID `471135377`，资产 ID `840688805`，下载地址 https://github.com/mylxnet/youhou-browser/releases/download/v1.0.0/YouhouApp-v1.0.0-win64.zip；GitHub digest 与本地 SHA256 一致，下载端 HTTP 200、`Content-Length` 494,309,568。

视频内核替换（v1.0.2）：实战站点视频报「Error loading media: File could not be played」，定位为原开源 Chromium 快照未带 H.264/AAC。选用 Chrome for Testing 161.0.8204.0（Windows x64 `chrome-win64.zip`），重命名主程序为 `chromium.exe`，保持目录与启动参数不变，档案可直接沿用。新增 `KernelSecurityService`：启动检查与打开站点前探测 `ALL APPLICATION PACKAGES (S-1-15-2-1)` 对内核目录的 `(OI)(CI)(RX)` 访问，缺失时调用 `icacls` 授予并回读验证；权限已存在时也写一条日志，便于目标机排查。验证：构建 0 警告 0 错误，ConsoleTests 19 组 / 225 项断言通过；headless 探针 H.264/AAC/VP9 均为 `probably`、MSE 支持 `avc1+mp4a`；真实 MP4 播放 `VIDEO_OK`，`--load-extension` 注入有效；实战目录已替换 exe 与新内核，`config.json` 未改动，启动日志含权限就绪行，退出码 0。已知边界：未附带 Widevine，DRM 视频可能仍无法播放；CfT 为 Google 构建，再分发需评估条款。

DRM 与注入迁移（v1.0.3）：用户要求随包支持 Widevine。CfT 不含 CDM，手动放入 WidevineCdm 后仍不发起 license 请求（Shaka 6001），故内核换为官方 Chrome 158.0.8127.108 便携副本（528 MB，重命名 `chromium.exe`），自带 WidevineCdm 4.10.3112.0（host 10/11，cenc/cbcs）并保留 H.264/AAC。品牌版 Chrome 137+ 已移除 `--load-extension`，扩展改为 `--remote-debugging-port=0` 空启动 → 读 `DevToolsActivePort`（仅 127.0.0.1）→ `Extensions.loadUnpacked`；实测该命令在安装完成前就返回，立即导航会让安装半途而废，故生成的扩展新增空后台 `bg.js`，启动器轮询 target 列表确认 `chrome-extension://<id>/` 出现后再导航（5 秒超时记警告）。验证：构建 0 警告 0 错误，ConsoleTests 19 组 / 229 项断言通过；Widevine 演示流播放 `ks=com.widevine.alpha`、1.2 s、768 px；全新档案与 Chrome 161 档案副本均完成“注入 + 导航”，副本档无版本拦截、`Last Version` 写回 158；沙箱 ACL 沿用 v1.0.2 方案。已知边界：DRM 仍需站点 license 服务器可达；Chrome 为 Google 专有构建，再分发需评估条款；会话期间本机存在随机回环调试端口。

启动兜底与全机单实例（v1.0.4）：本机从 zip 预览直接运行 `YouhouBrowser.exe` 时，预览只解出 exe、缺 `Newtonsoft.Json.dll`，`MainWindow` 构造抛 `FileNotFoundException` 后仅写日志并被 `DispatcherUnhandledException` 标为已处理，进程留在后台占用全局互斥体 `Local\YouhouApp.Browser`，导致无窗口、无提示且其他副本无法启动。修复三项：① `App.OnStartup` 全程 try/catch，失败由 `ReportStartupFailure` 写日志、弹「优猴浏览器」错误框后 `Shutdown(1)`，`OnExit` 释放互斥体；② 新增 `BuildStartupFailureMessage`，对 `FileNotFoundException` / `FileLoadException` / `BadImageFormatException` / `DirectoryNotFoundException` 明确提示「缺少运行文件…先完整解压到普通文件夹…运行 YouhouBrowser.exe」并附原始错误；③ 按用户最终要求保持全机唯一单实例：互斥体固定为 `App.MutexName` = `Local\YouhouApp.Browser`，无论程序放在哪个目录，已有实例运行时第二份都会唤起已有窗口并以退出码 0 退出。另修复 `MainWindow` 半成品关闭问题：新增 `_constructed`，构造未完成时 `OnClosing` 不执行检查与 `SaveQuiet`、`OnClosed` 判空 `_titles`，启动失败日志不再出现误导性的「保存配置失败」。版本升至 1.0.4，`app.manifest` 同步 1.0.4.0。验证：构建 0 警告 0 错误，`FileVersion 1.0.4.0`，`ProductVersion 1.0.4+b5eb3df…`；ConsoleTests 20 组 / 237 项断言通过（新增「启动兜底与单实例」）；临时目录真实场景：缺 DLL 目录弹窗且保持响应，关闭后退出码 1、日志含「启动失败」与「启动器退出，退出码 1」、无「保存配置失败」、不生成 `config.json`，再次启动仍能弹窗（互斥体已释放）；任一实例运行期间从另一目录启动 v1.0.4 新 exe，立即退出码 0，无窗口、无 config/logs，原实例不受影响。提交本地 `main` `b5eb3df`；正式 dist `dist/YouhouApp-v1.0.4-win64/` 与同名 zip（282 个文件，260,224,400 字节，SHA256 `8099ACAF…03AB9F`，包内 exe SHA256 `6A7DC021…BCBD7E0`），解压副本冒烟通过（v1.0.4、内核与沙箱权限就绪、跨目录第二实例退出码 0、正常关闭退出码 0）；实战目录 `D:\mysoft\YouhouApp` 已替换 exe/README/NOTICE（备份 `D:\mysoft\YouhouApp-backup-20261217-2238-v1.0.3-pre-v1.0.4`），`config.json` 哈希未变，部署冒烟退出码 0。已推送 `main`（`b5eb3df`、`ef84259`）与 tag `v1.0.4`，GitHub Release v1.0.4 已创建并上传正式 zip：Release ID `486518776`，资产 ID `896252623`，下载地址 https://github.com/mylxnet/youhou-browser/releases/download/v1.0.4/YouhouApp-v1.0.4-win64.zip；GitHub digest 与本地 SHA256 一致。

内置便携打包（v0.7.0）：顶栏原「设置」占位改为「打包」。新增 `PortablePackageService` 与 `PackageWindow`：服务按白名单构建打包计划，校验启动器文件、内核、脚本存在性/大小/SHA256，收集配置引用的脚本与 `chromium/`、`LICENSES/` 等；默认排除 `profiles/`、`logs/`、`data/backup/`、`ext/`、缓存与未引用脚本。配置以 `JObject` 快照写入，逐条移除脚本 `sourceFile`；包内附加 `README-PACKAGE.txt`。写入使用 ZIP64、UTF-8 文件名与 1 MB 流式复制，先写 `.partial` 再原子改名，检查剩余空间并支持取消，完成后计算 SHA256。版本升至 0.7.0；Release 构建 0 警告 0 错误，`test/ConsoleTests` 增至 19 组 / 221 项断言；WPF UI Automation 从顶栏打开对话框、核对摘要、设置路径并完成生成 zip，包内配置不含本机路径，退出码 0。完整内核临时包（494,634,057 字节、273 条目、SHA256 `4E57313D...B88BE4`）无 profiles/logs/backup/ext 条目，解压副本启动日志为 v0.7.0、身份 3 / 站点 2 / 脚本 4、扩展复制 4 个脚本，退出码 0。已提交并推送 `a75073d`，部署到 `D:\mysoft\YouhouApp`（0.7.0.0，config/data/profiles 保留），本机启动与打包预检通过。文档同期重新定位为「多身份为主、脚本为副」。正式 dist v0.7.0 已产出：`dist/YouhouApp-v0.7.0-win64/` 与同名 zip，267 个文件、494,309,545 字节、SHA256 `E1098BC6...931F20`，zip 完整性通过，解压副本启动日志 v0.7.0、退出码 0；目标机真实业务站点重新登录尚待验收。

## 十六、风险与对策

| 风险 | 影响 | 对策 |
|---|---|---|
| 品牌版 Chrome 不再支持 `--load-extension` | 扩展不加载 | v1.0.3 已改用 CDP `Extensions.loadUnpacked`，并等待后台 target 出现后再导航；升级内核前先回归注入 |
| 在压缩包预览中直接双击 exe / 副本未完整解压 | 缺 DLL 启动失败 | v1.0.4 缺运行文件弹窗提示先完整解压再运行并以退出码 1 退出 |
| 多份副本同时运行 | 同一用户会话只能有一个启动器 | v1.0.4 互斥体固定 `Local\YouhouApp.Browser` 全机唯一，任意目录第二份唤起已有窗口后退出 |
| 启动阶段异常残留僵尸进程占锁 | 无法再次启动且无提示 | v1.0.4 启动流程 try/catch，弹窗说明后 `Shutdown(1)` 并释放互斥体 |
| 杀软拦截便携内核 | 打不开 | 说明文档提示加白；后续考虑签名 |
| SmartScreen 拦截启动器 | 首次运行受限 | 交付说明；后续购证书签名 |
| 多身份内存占用 | 低配机卡顿 | 界面提示；关闭不用的身份 |
| 站点会话策略导致双账号仍互踢 | 需求不达 | 真实账号先验证，再决定是否需站点侧配合 |
| 用户导入恶意脚本 | 页面数据被读 | 固定提示 + SHA256；MAIN 世界无扩展权限 |
| 打包遗漏许可证 | 合规风险 | 包内 `LICENSES/` 强制含 MIT 全文、NOTICE 与内核 `ABOUT`；发布前核对 |
| 个人包误含登录档案/本机路径 | 隐私泄露或目标机无法运行 | 白名单只收集配置引用脚本；配置快照移除 `sourceFile`；打包测试覆盖排除项与路径 |

## 十七、附录

### A. 依赖清单

| 用途 | 依赖 | 许可 | 说明 |
|---|---|---|---|
| UI/运行时 | .NET Framework 4.8 | 系统组件 | 免安装 |
| 构建 | Microsoft.NETFramework.ReferenceAssemblies | MIT | 仅构建期 |
| JSON | Newtonsoft.Json 13.0.3 | MIT | 配置读写，随包附 DLL |
| 内核 | Chrome 便携副本 | Google 条款 | 含专有组件，NOTICE 如实说明；Widevine 另有许可文件 |
| 其他 | 无 | — | 不引入第三方 UI 库 |

### B. 关键接口（M2 实现签名）

```csharp
// 配置：首次生成默认值；损坏备份后恢复；保存为 .tmp + File.Replace(.bak)
public sealed class ConfigService {
    AppConfig Load();
    void Save(AppConfig config);
    static AppConfig CreateDefault();
}

// 身份：档案目录随建随删；删除前拦截最后身份与被引用身份
public sealed class IdentityService {
    void EnsureProfileDirectories(AppConfig config);
    IdentityEntry Create(AppConfig config, string name);
    void Rename(AppConfig config, string id, string name);
    DeleteIdentityResult Delete(AppConfig config, string id);
}

// 站点：名称/网址/身份校验；id 为 site_ + 6 位
public sealed class SiteService {
    SiteEntry Add(AppConfig config, string name, string url, string identityId);
    void Update(AppConfig config, SiteEntry entry, string name, string url, string identityId);
    void Delete(AppConfig config, string siteId);
    static string Validate(AppConfig config, string name, string url, string identityId);
}

// 内核启动与进程登记（档案键 = siteId/identityId）
public sealed class BrowserLauncher {
    LaunchResult Launch(string siteId, string identityId, string url, string identityName = null);
    static string ProfileKey(string siteId, string identityId);
    static string ProfileDir(AppPaths paths, string siteId, string identityId);
    static string BuildArguments(AppPaths paths, string siteId, string identityId, string url);
}

public sealed class ProcessRegistry {
    bool AnyRunning { get; }
    bool IsRunning(string profileKey);
    bool IsAnyRunning(Func<string, bool> match);
    List<KeyValuePair<string, Process>> Snapshot();
    void Track(string profileKey, Process process);
    int CloseAll(TimeSpan grace);
}
```

M3 实现签名：

```csharp
public ParseResult UserscriptParser.Parse(byte[] content, string sourceName);
public static string UserscriptParser.NormalizeRunAt(string value);
public static int UserscriptParser.CompareVersions(string left, string right);

public ImportResult ImportService.Import(
    string filePath, AppConfig config,
    Func<ScriptEntry, ParsedScript, int, ConflictChoice> conflictResolver);
public ImportResult ImportService.ImportParsed(
    byte[] content, ParsedScript parsed, AppConfig config,
    Func<ScriptEntry, ParsedScript, int, ConflictChoice> conflictResolver,
    ScriptEntry targetEntry = null); // v0.6.4 编辑器：定向更新原条目
public ImportResult ImportService.ImportText(
    string text, string sourceName, AppConfig config,
    Func<ScriptEntry, ParsedScript, int, ConflictChoice> conflictResolver,
    ScriptEntry targetEntry = null);

public static string ScriptStorage.Backup(AppPaths paths, string fileName);
public static void ScriptStorage.Write(AppPaths paths, string fileName, byte[] content);
public static void ScriptStorage.MoveToBackup(AppPaths paths, string fileName);
```

M4 实现签名：

```csharp
public ScriptSyncResult ScriptLibraryService.Sync(AppPaths paths, AppConfig config);
public ManifestResult ManifestService.Generate(AppPaths paths, AppConfig config);
public static string ManifestService.ToManifestRunAt(string runAt);
```

M5 实现签名：

```csharp
public LaunchResult BrowserLauncher.Launch(string siteId, string identityId, string url, string identityName = null);
public static string BrowserLauncher.BuildArguments(AppPaths paths, string siteId, string identityId, string url); // url 为空时不追加
public static string BrowserLauncher.ProfileKey(string siteId, string identityId);
```

### C. 默认配置生成

首次启动由 `ConfigService.CreateDefault()` 生成 `config.json`（version 3）：仅含 `default` 身份、空脚本/站点、证书与日志设置，不随包附带模板文件。
