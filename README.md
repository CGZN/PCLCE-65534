**简体中文** | [English](README-EN.md) | [繁體中文](README-ZH_TW.md)

<div align="center">

<img src="PCL.Launcher/Assets/Images/brand-wordmark.svg" alt="PCLCE-65534" width="320" height="56">

# PCLCE-65534

**PCL Community Edition 的个人维护分支**

![Version](https://img.shields.io/badge/version-65534.7-2f6fd0?style=for-the-badge)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?style=for-the-badge&logo=dotnet)
![Platform](https://img.shields.io/badge/platform-Windows%20x64-0078D4?style=for-the-badge&logo=windows)

[下载](https://github.com/CGZN/PCLCE-65534/releases) |
[更新日志](CHANGELOG.md) |
[提交问题](https://github.com/CGZN/PCLCE-65534/issues) |
[上游 PCL CE](https://github.com/PCL-Community/PCL-CE) |
[PCL 原版](https://github.com/Meloong-Git/PCL)

</div>

## 这是什么

PCLCE-65534 由 **CGZN** 维护，基于 [PCL Community Edition](https://github.com/PCL-Community/PCL-CE) 二次开发，而 PCL CE 本身源自 [Plain Craft Launcher 2](https://github.com/Meloong-Git/PCL)。

本分支的定位是「在原版基础上做减法与加固」：移除用不到的社区服务和推广模块，补齐上游缺失的安全防护，并精简若干界面。

> ⚠️ 这是**第三方个人分支**，不是 PCL 官方或 PCL 社区版官方发布的产物。
> 遇到问题请提到[本仓库](https://github.com/CGZN/PCLCE-65534/issues)，**不要**向 PCL 或 PCL CE 上游仓库反馈。

## 版本号

采用 `65534.<构建号>` 的形式。前面的 `65534` 固定，后缀随每次改动递增。

当前分支对应的上游版本为 **PCL CE 2.12.1**。

## 与上游的差异

### 隐私与联网

- 移除遥测上报、地区策略模块，以及 Link / EasyTier 联机模块。
- 移除启动页的社区提示卡、个性化页的快照版推广横幅、语言设置页的「走向国际化」横幅与翻译平台入口。

公告数据源与社区 DoH 服务器（`doh.pysio.online`）均正常使用，未做域名层面的限制。

### 启动安全

| 能力 | 说明 |
|---|---|
| 启动前安全预检查 | 启动前检测实例是否使用存在已知漏洞的 Log4j2（< 2.10）与 `lwjgl-freetype`（< 3.4）。只提示、不阻断，可勾选「不再提示」 |
| 旧版 Log4j 缓解 | 为 1.7.2–1.16.5 注入 `-Dlog4j.configurationFile`，指向 Mojang 官方修补配置（内置 `client-1.12.xml` / `client-1.7.xml`），补上 `-Dlog4j2.formatMsgNoLookups` 对这些老版本无效的缺口 |
| Minecraft2Shell 缓解 | 装配库列表时把 `lwjgl-freetype` 的 3.4.3 / 3.4.1 替换为 Mojang 修补分支；3.3.3 不在覆盖范围，仍由启动前提示兜底 |
| 版本 JSON `logging` 字段 | 实现官方的 `logging.client` 通道：下载配置到 `assets/log_configs` 并注入参数，校验 SHA1 后才使用。失败自动回退内置配置，不中断启动 |
| 参数优先级 | 用户/整合包自带 > 调试级 log4j 配置 > 版本 JSON 官方配置 > 内置修补配置 |

旧版 Log4j 修复可在「实例设置 → 高级」中按实例关闭（「禁用旧版本 Log4j 修复配置」），全局开关为配置项 `LaunchAdvanceDisableLegacyLog4jFix`。

### 版本文件维护

实例概览页的「管理」卡片新增**校验版本文件**：

- 沿 `inheritsFrom` 找到最底层原版版本，对照 Mojang 官方清单比较 `libraries`、`assetIndex`、`downloads`、`logging` 四个字段；
- 差异以列表展示，确认后才写入，写前在同目录保留 `.pclbak` 备份；
- 加载器段、`inheritsFrom`、个人改动全部保留，只同步官方字段。

这一项用于解决「安装后版本 JSON 永不刷新」的问题 —— 例如 2026 年 11 月 `lwjgl-freetype` 修复发布后，旧实例仍停留在存在漏洞的 `3.3.3`。更新只改版本文件，原生库在下次启动时由补全流程下载。

### 其他

- 标题栏左侧的品牌标识改为白色等线体文字 `PCLCE-65534`，不再显示 PCL 图形与 CE 徽章。
- 关于页显示名称为 `PCLCE-65534`，「查看源代码」指向本仓库。
- 保留 PCL 许可证要求的 Minecraft 正版购买劝导：已有微软档案时跳过，否则提示支持正版，选择「下次一定」不阻断启动。

## 支持平台

| 平台 | 架构 | 状态 |
|---|---|---|
| Windows 10 1809 (17763) 及以上 / Windows 11 | x64 | ✅ 维护 |
| Windows 10 1809 及以上 / Windows 11 | ARM64 | ⚠️ 未验证 |
| Linux（glibc 桌面发行版） | x64 / ARM64 | ⚠️ 未验证 |
| macOS 12 及以上 | ARM64 / x64 | ⚠️ 未验证 |

需要 [.NET 10 Runtime](https://get.dot.net/10)。本仓库目前只提供 Windows x64 的框架依赖构建；Windows 8.1 / 7 及更早版本未验证。

## 构建

```bash
# 还原
dotnet restore "PCL Community Edition.slnx"

# 编译
dotnet build "PCL Community Edition.slnx" -c Beta

# 发布单平台产物
dotnet publish PCL.Launcher/PCL.Launcher.csproj \
  -c Beta -r win-x64 -p:Platform=x64 --no-self-contained \
  -o dist/win-x64
```

发布后可运行 `scripts/verify-artifact.sh win-x64 dist/win-x64` 校验产物完整性。

`Beta` 为发布配置；`Debug` / `DebugCI` 会排除正版劝导与赞助提示。

> 若 `dotnet restore` 报 `NU1301`（SSL EOF），通常是系统代理拦截了 `api.nuget.org`：
> `NO_PROXY="api.nuget.org,*.nuget.org,nuget.org" HTTPS_PROXY="" HTTP_PROXY="" ALL_PROXY="" dotnet restore ...`

## 项目结构

| 目录 | 内容 |
|---|---|
| `PCL.Launcher/` | Avalonia 界面层，页面、控件、视图模型 |
| `PCL.Launcher.Core/` | 启动、下载、安装等核心业务；含 `Launch/Security` 下的安全检查 |
| `PCL.Core/` | 基础设施：配置、日志、网络、Minecraft 模型 |
| `PCL.Core.UI/`、`PCL.Platform/` | 跨平台 UI 抽象与平台适配 |
| `PCL.Localization/` | 本地化资源（`Languages/*.axaml`） |
| `PCL.Core.Test/` | 单元测试 |
| `scripts/` | 打包、发布与产物校验脚本 |

## 许可证与合规

- `PCL.Launcher/`、`PCL.Launcher.Core/`：[PCL 自定义许可证](PCL.Launcher.Core/LICENCE)
- 其余目录：[Apache License 2.0](LICENSE)

按 PCL 许可证的要求，本分支：

1. 明确标注为第三方基于 PCL 的独立二次创作，名称以 PCL 开头并带有可辨识的第三方后缀；
2. 在关于页保留原作者**龙腾猫跃**的署名与赞助链接；
3. 公开源代码，并继续以原许可证作为使用指南；
4. 保留 Minecraft 正版购买劝导逻辑；
5. 界面主色相维持蓝色，不提供与赞助解锁类似的功能。

## 致谢

- [龙腾猫跃](https://github.com/Meloong-Git) —— Plain Craft Launcher 原作者
- [PCL Community](https://github.com/PCL-Community) —— PCL Community Edition 维护团队
- `PCL.Launcher/Resources/metadata.json` 中列出的所有第三方组件作者
