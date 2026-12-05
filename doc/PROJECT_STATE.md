# 项目状态与交接

> 版本：v0.1.3（M1 骨架） · 作者：by Mr lin · 更新：2026-12-05

## 当前阶段

M1 工程骨架已完成并实测：启动器可构建、可运行，具备路径探测、日志、单实例与主界面骨架。浏览器内核、脚本导入、配置与身份管理尚未接入，**未打包、未提交**。

## 已完成

1. 技术选型：开源 Chromium 便携内核 + MV3 扩展 + .NET Framework 4.8 WPF 启动器；
2. 设计方案 `doc/DESIGN.md`（含脚本导入/更新机制）；
3. 实现层技术方案 `doc/PROJECT.md`（工程结构、模块、数据结构、时序、错误矩阵、测试、里程碑）；
4. 界面原型 `prototype/index.html`（站点页、脚本页、导入解析、待生效提示）；
5. 真实脚本校验：gkexam v0.8.1 导入全项通过；
6. M1 落地：`src/Launcher/`（App、主窗口、PathService、LogService、NativeMethods、MVVM）、应用图标、README、CHANGELOG。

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
| 2026-12-05 | 站点与脚本解耦，站点由用户自建 | 站点只是快捷入口；注入范围只看脚本 `@match`，不维护站点-脚本关系 |
| 2026-12-05 | 站点绑定身份 `identityId` | 同网址双入口绑定不同身份即可同时登录、互不影响；打开站点不看全局当前身份 |

## 验证记录

### M1（2026-12-05）

环境：Windows 10.0.29639 x64，.NET SDK 8.0.424，net48 ReferenceAssemblies 1.0.3，华为云 NuGet 镜像。

| 检查项 | 结果 | 证据 |
|---|---|---|
| Release 构建 | 通过 | `dotnet build -c Release`：0 警告 0 错误 |
| exe 版本属性 | 通过 | FileVersion 0.1.3.0 / ProductVersion 0.1.3 / 署名 by Mr lin |
| 启动渲染 | 通过 | 截图 `doc/images/launcher-main.png` |
| 日志落盘 | 通过 | `logs/app-20261205.log`，UTF-8、CRLF、5 条启动记录 |
| 单实例 | 通过 | 第二进程即时退出；进程数保持 1；窗口保留 1 个 |
| 退出收口 | 通过 | CloseMainWindow 后进程数 0 |
| 界面占位 | 通过 | 脚本/站点空状态、设置与导入按钮禁用并注明下阶段 |
| 站点/脚本解耦 | 通过 | 站点页说明脚本按 @match 自动注入；双页截图 `doc/images/launcher-main.png`、`launcher-sites.png` |
| 站点绑定身份（设计/原型） | 通过 | 原型列表显示身份标签，同网址「账号A/账号B」双入口；打开按绑定身份日志；证据 `doc/images/prototype-sites.png` |
| 标签页切换 | 通过 | UI Automation 选中「站点」，界面与截图同步切换 |

### gkexam 脚本校验（2026-12-05）

对象：`F:\UserFiles\DeskTop\gkexam-1246-1340 (1).user.js`（52,778 字节）

| 检查项 | 结果 | 证据 |
|---|---|---|
| UserScript 头部 | 通过 | 解析出 name/version/namespace/author |
| 名称与版本 | 通过 | gkexam 自动答题 1246-1340 / 0.8.1 |
| 匹配规则 | 通过 | https 与 http 两条 `gradeExamInfo.do*` |
| 注入时机 | 通过 | document-idle |
| GM 依赖 | 通过 | `@grant none` |
| 外部依赖 | 通过 | 无 `@require` / `@resource` |
| 编码 | 通过 | UTF-8 无 BOM |
| 大小 | 通过 | 52.8 KB < 2 MB |
| JS 语法 | 通过 | `node --check` 无报错 |
| 原型导入 | 通过 | 无头浏览器截图显示真实名称、版本、双匹配、`@grant none 无需适配` |

## 踩坑记录

| 现象 | 根因 | 处理 |
|---|---|---|
| Edge 无头模式访问 `http://127.0.0.1` 截图挂起或渲染进程异常退出 | Edge 后台同步/网络任务不退出 | 改用 `file://` + `--allow-file-access-from-files`，用 `?demo=fetch&src=file:///...` 加载样脚本 |
| 原型演示大小显示 24.6 KB 与文件实际 51.5 KB 不符 | 演示按字符数估算 | 已改为 `TextEncoder` 计算字节数 |
| 命令行查看 exe 元数据显示中文乱码 | 控制台代码页非 UTF-8 | 设置 `[Console]::OutputEncoding` 为 UTF-8 后显示正常，exe 本身无问题 |

## 已知限制

1. 内核未接入：界面显示「内核未安装」，尚不能打开站点；
2. 脚本导入、站点的增删改与身份绑定、配置读写、身份管理、设置按钮均为占位（绑定模型已在设计与原型确认）；
3. 路径兜底（LocalAppData）未在真实只读目录中实测；
4. 未打包、未提交、未做目标机验收；
5. 双账号同时在线、真实站点注入需用户登录态验收；
6. 目标机 Windows 版本、打印需求、应用名与图标待最终确认（图标为占位版）。

## 下一步

1. 用户确认后进入 M2：config.json、站点增删改（含身份绑定）、身份档案、进程管理与内核参数拼装；
2. 下载并校验便携内核，先验证 `--load-extension` 与 `world: "MAIN"` 可用；
3. M3 起接入脚本解析、导入、备份与待生效；
4. M6 打包（exe 带版本号）与 README 定稿。

## 常用命令

```powershell
# 构建（Release）
dotnet build src/Launcher/Launcher.csproj -c Release

# 运行
src\Launcher\bin\Release\net48\Launcher.exe

# 查看日志（构建产物目录内）
type src\Launcher\bin\Release\net48\logs\app-*.log
```
