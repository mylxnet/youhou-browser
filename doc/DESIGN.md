# 优猴桌面版（YouhouApp）设计方案

> 名称可改。定位：把现役油猴脚本封装成离线可用的 Windows 桌面程序，自带浏览器内核，双击即用。
> 版本：v0.4.0（M4 已实施） · 作者：by Mr lin · 日期：2026-12-05

---

## 一、背景与目标

- **现状**：脚本依赖 Tampermonkey。目标机因网络原因装不上油猴，脚本无法分发到别的电脑。
- **约束**：目标机为 Windows 办公机，内网环境，可能无外网、可能无管理员权限。
- **目标**：
  1. 绿色目录（U 盘可拷）拷过去即可运行，不依赖任何在线服务；
  2. 不向目标机已有浏览器安装任何扩展；
  3. 原脚本业务逻辑不改，只做一层 `GM_*` 适配；
  4. 目标机使用者可自行导入、更新脚本，无需重新打包。
- **非目标**：不做商店上架、不做企业组策略分发、不打包 Tampermonkey 本体（其许可不允许再分发）。

## 二、技术选型（已确认）

| 层 | 选型 | 说明 |
|---|---|---|
| 浏览器内核 | 开源 Chromium 稳定打包（BSD） | 支持 `--load-extension`，可自由分发；无 H.264 等专有编解码 |
| 脚本承载 | 自研 MV3 扩展 + GM 适配层 | 原脚本放入 content script，接口由扩展实现 |
| 启动器 | .NET Framework 4.8 WPF | Win10 1903+ / Win11 自带运行时，exe 仅几百 KB |
| 配置 | JSON（程序目录） | 站点地址、匹配规则、证书策略 |
| 数据 | 扩展 `chrome.storage.local` + 独立 profile | 重启保留，卸载程序即清 |
| 分发 | 免安装绿色包（zip） | 可选创建桌面快捷方式 |

## 三、为什么不做「装进用户浏览器」

- Chrome/Edge 禁止非商店扩展静默安装，新版 Chrome 还收紧了命令行加载；
- Firefox 正式版强制要求签名；
- 360/QQ 等各有自己的扩展机制，无法统一；
- 打包油猴本体再分发违反其许可。

自带内核是唯一能做到「离线、免管理员、行为一致」的路线。

## 四、目录结构

```
youhou/
├─ src/Launcher/          WPF 启动器源码
├─ ext/                   扩展源码（免打包，直接以解压目录加载）
│   ├─ manifest.json
│   ├─ background.js      跨域请求、存储、菜单
│   ├─ content.js         GM_* 适配层
│   └─ scripts/           启动时从脚本库同步（运行时生成，不入 git）
├─ data/                  用户数据（不入 git）
│   ├─ scripts/           脚本库：导入的 .user.js 原文
│   └─ backup/scripts/    覆盖前备份，每个脚本保留最近 3 份
├─ prototype/             界面原型（HTML，供确认）
├─ doc/                   设计 / 状态 / 测试文档
├─ scripts/               构建与打包脚本（PowerShell）
├─ tools/                 内核下载与校验（可选）
├─ chromium/              便携内核（不入 git）
├─ profiles/<身份>/        每个身份独立的浏览器用户目录（运行时生成，不入 git）
├─ config.json            站点与规则配置
├─ README.md
└─ .gitignore
```

## 五、运行架构

```
启动器（WPF，单实例）
  ├─ 读 config.json → 校验 chromium/ 与 ext/ 存在
  ├─ 同步脚本库 data/scripts/ → ext/scripts/，并生成 ext/manifest.json 的 content_scripts
  │    （按 run-at 分组、组内按导入顺序；同一站点可挂多个脚本）
  ├─ 每个身份启动一个 chromium 进程：
  │    --user-data-dir="profiles/<身份>"，加载同一份扩展
  ├─ 站点列表 / 脚本管理 / 身份切换 / 实时日志 / 版本与署名
  └─ 记录各内核 PID，退出时统一关闭（有窗口在运行时需确认）

Chromium（每个身份一个进程）
  └─ 扩展（MV3，profile 各自加载）
      ├─ 启动器按脚本 @match / @run-at 生成 manifest 的 content_scripts
      │    （world: "MAIN"，等价于油猴 @grant none 的页面环境）
      ├─ 原脚本在页面主环境直接执行
      └─ background.js 仅在后续脚本需要 GM_* 时启用
```

## 六、GM 接口映射

| 原接口 | 扩展实现 |
|---|---|
| `GM_xmlhttpRequest` | 后台 service worker `fetch`（`host_permissions` 免 CORS），结果经消息回传 |
| `GM_setValue / getValue / deleteValue / listValues` | `chrome.storage.local`，按脚本名加命名空间 |
| `GM_addStyle` | 注入 `<style>` |
| `GM_registerMenuCommand` | 工具栏菜单 + 右键菜单 |
| `GM_openInTab` | `chrome.tabs.create` |
| `GM_download` | `chrome.downloads` |
| `GM_setClipboard` | `navigator.clipboard`（受用户手势限制，需实测） |
| `GM_notification` | `chrome.notifications`（可选实现） |
| `GM_info` | 静态对象 |
| `unsafeWindow` | content script 以 `world: "MAIN"` 注入，直接使用 `window` |

未在原脚本出现的接口不实现，避免无谓膨胀。

**现有脚本 gkexam v0.8.1 为 `@grant none`，不调用任何 GM 接口**，首版可暂不实现适配层，上表保留给后续脚本使用。

## 七、启动器功能

1. 单实例：Mutex，重复启动唤起已有窗口；
2. 站点列表：用户自行添加/编辑/删除（名称 + 地址 + **绑定身份**），双击或按钮打开，**与脚本无绑定**；
3. 脚本管理：导入、更新、禁用、删除、查看详情（见 §八）；
4. 首次运行：生成 `profile/`、体检内核与扩展、缺文件给出明确修复提示；
5. 日志：实时滚动，展示内核启动参数与退出码；
6. 设置：证书指纹、清除缓存、打开数据目录；
7. 界面保留版本号（署名之前）与「by Mr lin」；
8. 关闭窗口即结束内核进程，不留后台；
9. 身份切换：右上角选择当前身份，作为新增站点的默认绑定；打开站点时按**站点绑定的身份**启动。

### 7.1 身份档案与数据隔离

**目的**：同一站点同时登录两个账号，互不踢线；不同站点数据本就按 origin 隔离，无需额外开发。

| 层 | 隔离方式 |
|---|---|
| 不同站点 | 浏览器同源策略，Cookie / localStorage / IndexedDB / 缓存按 origin 隔离 |
| 不同身份 | 每个身份独立 `profiles/<id>/` 作为 `--user-data-dir`，等同于两个互不相干的浏览器 |
| 同一身份多窗口 | 共享登录态（浏览器设计如此，不是缺陷） |
| 脚本库与配置 | 全局共享（同一份脚本与站点入口） |
| 脚本 GM 存储 | `chrome.storage.local` 按档案天然隔离；内部再按脚本名加命名空间 |

- **启动**：每个身份一个 chromium 进程，同一 exe、同一 `ext/`；进程间互不影响；
- **多开**：不同身份可同时运行；同一身份再次打开由浏览器自身接管为同一进程的新窗口；
- **生命周期**：启动器单实例，记录所有内核 PID；关闭启动器时若有身份在运行，弹确认「一并关闭 / 取消」；
- **成本**：每多一个身份，多一个浏览器进程，内存约 200–400 MB、磁盘各有缓存；
- **限制**：身份只隔离浏览器数据，不隔离脚本与站点配置；脚本若自建跨站存储需自行处理。
- **验收**：需真实账号人工验证——两身份同时登录同站点、刷新后仍各自在线、`profiles/` 下目录独立。

**站点与身份绑定**

- 每个站点条目保存 `identityId`；打开站点即启动/复用该身份的进程，不依赖顶部选择；
- 站点1、站点2 可指向**同一网址**并分别绑定不同身份：两个独立 Chromium 进程、各自 Cookie 与登录态，可同时登录不同账号；
- 两个站点绑定**同一身份**时共享登录态，属于同一账号，不构成双账号；
- 切换或打开另一个站点只唤起对应进程窗口，不关闭、不重载已运行的身份；
- 删除身份前检查站点引用：被引用时要求先改绑或同时删除相关站点。

## 八、脚本导入与更新（目标机使用者自助）

### 8.1 入口与支持格式

- 启动器「脚本」页：点「导入脚本」或直接把文件拖进窗口；
- 支持 `.user.js` 单文件，以及油猴「实用工具 → 导出」得到的 `.zip`（批量解压其中的 `.user.js`）；
- 限制：UTF-8（无 BOM）、单文件 ≤ 2 MB、必须带标准 UserScript 头部。

### 8.2 导入校验（提前拦截）

| 检查项 | 处理 |
|---|---|
| `==UserScript==` 头部 | 缺失直接拒绝，提示「这不是油猴脚本」 |
| `@name` / 版本 | 缺失拒绝；解析 `@version` 用于冲突判断 |
| `@match` / `@include` | 一条都没有则拒绝；有则列出将生效的站点 |
| `@grant` | 首版仅接受 `none`；含 GM 接口的脚本列出接口名并拒绝导入（后续补适配层再放开） |
| `@require` | 首版拒绝外链；后续版本支持映射到本地文件并按序注入 |
| 编码 / 大小 | 不符合限制直接拒绝 |

校验不通过不落盘，明确列出缺哪一项、怎么改。

### 8.3 存放与生效

- 脚本库：`data/scripts/`（程序目录内，便携优先）；程序目录不可写时回退 `%LOCALAPPDATA%\Youhou\scripts`；
- 文件名用内容哈希 `s_<sha8>.user.js`，显示名取 `@name`，避免中文、空格与同名覆盖问题；
- 每次启动前由启动器把启用的脚本同步到 `ext/scripts/`，并按各脚本的 `@match` / `@run-at` 生成 `ext/manifest.json` 的 `content_scripts`（`world: "MAIN"`），不依赖运行时动态注册；
- 导入时浏览器未运行 → 下次启动生效；
- 导入时浏览器正在运行 → 标记「待生效」，提供「立即重启」按钮（关内核再拉起），不假装即时生效。

### 8.4 冲突、更新与备份

- 同 `@name`：`@version` 更高 → 提示更新；相同或更低 → 覆盖 / 另存 / 取消三选一，默认不静默覆盖；
- 覆盖前把旧文件复制到 `data/backup/scripts/<脚本名>/`，每个脚本保留最近 3 份；
- 禁用：只改配置，不删文件；删除：文件移入 `data/backup/deleted/`，规则同步移除；
- 每次导入写入日志：时间、原文件名、SHA256、匹配规则、校验结果。

### 8.5 多脚本共存

- **以脚本为中心**：脚本按自身 `@match` 生效；站点列表只是启动入口，不决定注入范围；
- **同页多脚本**：一个页面可同时运行多个脚本，执行顺序先按 `@run-at`（document-start → document-end → document-idle），同一时机再按导入顺序（`order` 字段）；
- **manifest 生成**：按 run-at 分组，每个脚本一条 `content_scripts`（`world: "MAIN"`），组内按 `order` 排序，浏览器按声明顺序注入；
- **共享环境**：MAIN 世界下多个脚本共享页面 `window`，脚本必须自包含，建议 IIFE 包裹（现有 gkexam 脚本已用 IIFE）；变量冲突由脚本作者负责，界面通过禁用开关隔离；
- **可视化**：站点页只做入口（名称/地址/打开）；脚本页显示匹配规则与导入顺序，界面不建立站点-脚本绑定；
- **不做**脚本间依赖解析与自动排序，顺序完全由导入先后和 run-at 决定。

### 8.6 权限边界与提示

- 导入的脚本拥有与扩展同等的权限（可读写页面、发起请求）；
- 界面固定提示「仅导入可信来源的脚本」，不省略；
- 不提供内置代码编辑器（避免误改导致故障），提供「打开所在文件夹」；
- 程序不联网下载脚本，`@require` 外链一律要求本地化。

## 九、配置格式（config.json）

```json
{
  "version": 3,
  "identities": [
    { "id": "default", "name": "默认" },
    { "id": "admin", "name": "管理员" },
    { "id": "clerk", "name": "经办人" }
  ],
  "scripts": [
    {
      "name": "gkexam 自动答题 1246-1340",
      "version": "0.8.1",
      "file": "scripts/gkexam-1246-1340.user.js",
      "matches": [
        "https://gwypx.gsdj.gov.cn/gradeExam/gradeExamInfo.do*",
        "http://gwypx.gsdj.gov.cn/gradeExam/gradeExamInfo.do*"
      ],
      "runAt": "document-idle",
      "order": 1,
      "enabled": true
    }
  ],
  "sites": [
    { "name": "党建考试 · 账号A", "url": "https://gwypx.gsdj.gov.cn/gradeExam/gradeExamInfo.do?courseId=1246&gradeId=15", "identityId": "default" },
    { "name": "党建考试 · 账号B", "url": "https://gwypx.gsdj.gov.cn/gradeExam/gradeExamInfo.do?courseId=1246&gradeId=15", "identityId": "admin" }
  ],
  "cert": {
    "allowSelfSigned": true,
    "spkiHashes": []
  }
}
```

脚本的生效范围完全由 `scripts[].matches` 决定；`sites` 由用户自行维护，只是启动入口，与脚本解耦，不做站点-脚本关联配置。启动器按 `matches` 生成 manifest，不使用运行时动态注册。身份 `id` 用 ASCII，目录为 `profiles/<id>/`，显示名可中文。

## 十、内核启动参数

```
chromium.exe
  --user-data-dir="<程序目录>\profiles\<身份id>"
  --load-extension="<程序目录>\ext"
  --disable-extensions-except="<程序目录>\ext"
  --no-first-run
  --no-default-browser-check
  --disable-sync
  --lang=zh-CN
```

每次按身份启动一个进程；`--disable-extensions-except` 用于避免加载到其他扩展。

开源 Chromium 构建保留 `--load-extension`；品牌版 Chrome 137+ 已收紧，故不选。启动参数需在选定构建上实测后固化。

## 十一、构建与打包

1. 内核：下载稳定版 zip → 记录来源与 SHA256 → 解压到 `chromium/`；
2. 扩展：`ext/` 目录直接加载，无需打 crx；
3. 启动器：`dotnet build -c Release`（net48）；
4. 产物：`YouhouApp_vX.Y.Z.zip`，exe 名称带版本号；
5. 二进制与内核不入 git，打包脚本与素材保留在 `scripts/`；
6. 升级：替换 `chromium/` 与 `ext/`，`profile/` 与 `data/` 保留。

## 十二、测试要点（真实环境）

| 用例 | 预期 |
|---|---|
| 内网 http 站点打开 | 正常加载，脚本生效 |
| 自签 https 站点 | 指纹登记后无拦截提示 |
| 跨域接口请求 | 后台代发成功，无 CORS 报错 |
| GM 存储 | 重启后数据仍在 |
| 菜单命令 | 可触发且只执行一次 |
| 自动点击 / 定时 | 与油猴环境行为一致 |
| 打印 / 另存 PDF | 原生对话框可用 |
| 重复启动 | 只保留一个实例 |
| 关闭窗口 | 内核进程同步退出 |
| 完全断网 | 功能不降级 |
| 中文/空格路径、U 盘运行 | 正常启动 |
| 拖入合法 .user.js | 校验通过、入库、提示生效方式 |
| 拖入非脚本 / 缺 @match | 拒绝并说明缺项，不落盘 |
| 拖入油猴导出 zip | 批量识别并逐条确认 |
| 同一站点导入第二个脚本 | 两脚本都注入，执行顺序与列表一致 |
| 禁用其中一个脚本 | 仅另一个生效 |
| 同匹配、不同 run-at | document-start 先于 document-idle |
| 一个脚本匹配多个站点 | 各站点均按规则生效 |
| 同名脚本导入 | 弹覆盖 / 另存 / 取消 |
| 运行中导入 | 标记待生效，立即重启后生效 |
| 覆盖导入 | backup 目录出现旧版本，最多 3 份 |
| 程序目录不可写 | 自动回退到 LocalAppData，日志可见 |
| 两身份同时登录同站点 | 各自保持在线，互不踢线（需真实账号人工验收） |
| 两身份刷新 / 重启程序 | 登录态各自保留 |
| 同身份开两个窗口 | 共享登录态（预期行为） |
| 身份目录 | `profiles/` 下每个身份独立子目录，互不写入 |
| 关闭启动器（有身份运行） | 弹确认，选一并关闭可全部退出 |

## 十三、风险与应对

| 风险 | 应对 |
|---|---|
| 脚本原文未到手，可能用同步 XHR、`unsafeWindow`、外部 `@require` | 拿到脚本后逐项核对，必要时补适配 |
| 站点地址与证书未知 | 配置化，先按 http + 自签兼容设计 |
| 站点播放音视频需要专有编解码 | 开源 Chromium 不含；届时评估 Chrome for Testing（许可风险） |
| 未签名 exe 触发 SmartScreen | 交付说明中写明；后续可购证书签名 |
| 内核安全更新需自行跟进 | 锁定版本 + 哈希，保留升级脚本 |
| 第三方 Chromium 构建断更 | 固定版本留档，必要时切换其他开源构建 |
| 用户导入恶意脚本 | 固定安全提示 + SHA256 留痕；脚本权限与扩展等同，交付说明写清来源要求 |

## 十四、待确认清单

已确认：原脚本全文（gkexam v0.8.1，无 GM 依赖）、目标站点（`gwypx.gsdj.gov.cn`，http/https 均在 `@match` 内）。

1. 目标机 Windows 版本分布；
2. 是否以打印/导出为核心流程；
3. 初始版本号与应用名；
4. 应用图标；
5. 便携内核的具体构建与下载源。

## 十五、现有脚本核验（gkexam v0.8.1）

| 项目 | 实测值 |
|---|---|
| 文件 | `gkexam-1246-1340 (1).user.js`，52,778 字节 |
| 名称 / 版本 | gkexam 自动答题 1246-1340 / 0.8.1 |
| 作者 | Mr lin |
| 匹配 | `https://gwypx.gsdj.gov.cn/gradeExam/gradeExamInfo.do*`、`http://` 同路径 |
| 注入时机 | document-idle |
| GM 依赖 | `@grant none`，零适配 |
| 外部依赖 | 无 `@require` / `@resource` |
| 编码 | UTF-8 无 BOM |
| 语法 | `node --check` 通过 |
| 导入校验 | 6/6 通过（头部、名称、版本、匹配、大小、编码） |

兼容结论：

1. 脚本只用页面 DOM、同源 `fetch` 与 `location` 跳转，在主世界注入即可等价运行；
2. 脚本已自行绕开 https 下原生 JSONP 的混合内容问题，无需额外处理；
3. 无需 `host_permissions`、`scripting`、`storage` 权限，首版扩展可保持最小权限；
4. 头部声明的 http 与 https 两条匹配规则可直接生成 content_scripts。

## 十六、变更记录

| 版本 | 日期 | 内容 |
|---|---|---|
| v0.1.0 | 2026-12-05 | 设计稿：确定自带 Chromium + MV3 扩展 + net48 WPF 启动器 |
| v0.1.0 | 2026-12-05 | 设计稿补充：脚本导入/更新机制（脚本库、校验、备份、待生效） |
| v0.1.0 | 2026-12-05 | 实测 gkexam v0.8.1：零 GM 依赖；改为启动时生成 manifest，扩展保持最小权限 |
| v0.1.0 | 2026-12-05 | 明确多脚本共存：脚本按 @match 生效，同页多脚本按 run-at + 导入顺序执行 |
| v0.1.0 | 2026-12-05 | 增加身份档案：每身份独立 user-data-dir，同站点可双账号同时在线 |
| v0.1.0 | 2026-12-05 | 补充实现层技术方案 `doc/PROJECT.md`（模块、数据结构、时序、错误矩阵、测试与里程碑） |
| v0.1.1 | 2026-12-05 | M1 落地：net48 WPF 启动器骨架、路径探测、日志、单实例、主界面；新增 README/CHANGELOG |
| v0.1.2 | 2026-12-05 | 站点与脚本解耦：站点由用户自建，仅作入口；脚本按 @match 自动注入 |
| v0.1.3 | 2026-12-05 | 站点绑定身份：同网址双入口绑定不同身份，可同时登录、互不影响 |
| v0.2.0 | 2026-12-05 | M2 落地：config v3 原子读写与修复、站点增删改与身份绑定、身份管理、进程复用与退出收口；同网址双身份经 UI Automation 实测 |
| v0.3.0 | 2026-12-05 | M3 落地：UserScript 解析与错误码、哈希命名、同名冲突（覆盖/另存/取消）、备份保留 3 份、脚本启停与删除；真实 gkexam 回归 |
| v0.4.0 | 2026-12-05 | M4 落地：启用脚本同步到 ext、按 run-at + order 生成 MV3 manifest（world MAIN），禁用/过期文件清理；端到端重启验证 |
