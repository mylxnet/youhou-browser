# 项目状态与交接

> 版本：v0.2.0（M2 配置与身份） · 作者：by Mr lin · 更新：2026-12-05

## 当前阶段

M2 已完成并实测：配置持久化、站点增删改（绑定身份）、身份管理、进程登记/复用/退出收口、内核参数拼装均已落地。浏览器内核文件与脚本导入尚未接入，打开站点会提示安装内核。**未打包；v0.2.0 尚未提交**。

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
   - `test/ConsoleTests`：8 组 / 58 项断言全部通过。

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

## 验证记录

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

## 已知限制

1. 内核文件未随包：界面显示「内核未安装」，需放入 `chromium/chromium.exe` 才能打开站点；
2. 脚本导入、扩展同步、manifest 生成仍是占位（脚本库为空，导入按钮禁用）；
3. 同身份再次打开站点会新开标签并复用进程，但「已开站点 → 切前台」未做精确窗口聚焦；
4. 路径兜底（LocalAppData）未在真实只读目录中实测；
5. 未打包、v0.2.0 未提交、未做目标机验收；
6. 双账号同时在线需真实账号与真实内核验收；
7. 目标机 Windows 版本、打印需求、应用名与图标待最终确认（图标为占位版）。

## 下一步

1. M3：脚本解析（UserScript 头）、导入/更新/备份/禁用、SHA256、待生效提示；
2. M4：`ext` 骨架与 manifest 生成、脚本同步；
3. 接入便携内核，验证 `--load-extension` 与 `world: "MAIN"`；
4. M5 完整界面状态机；M6 打包（exe 带版本号）与 README 定稿。

## 常用命令

```powershell
# 构建（Release）
dotnet build src/Launcher/Launcher.csproj -c Release

# 运行
src\Launcher\bin\Release\net48\Launcher.exe

# 测试（8 组 / 58 项断言）
dotnet run --project test/ConsoleTests -c Release

# 查看日志（构建产物目录内）
type src\Launcher\bin\Release\net48\logs\app-*.log
```
