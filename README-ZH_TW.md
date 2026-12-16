[简体中文](README.md) | [English](README-EN.md) | **繁體中文**

<div align="center">

<img src="PCL.Launcher/Assets/Images/brand-wordmark.svg" alt="PCLCE-65534" width="320" height="56">

# PCLCE-65534

**PCL Community Edition 的個人維護分支**

![Version](https://img.shields.io/badge/version-65534.11.3.2-2f6fd0?style=for-the-badge)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?style=for-the-badge&logo=dotnet)
![Platform](https://img.shields.io/badge/platform-Windows%20x64-0078D4?style=for-the-badge&logo=windows)

[歷史版本下載](https://github.com/CGZN/PCLCE-65534/releases) |
[更新日誌](CHANGELOG.md) |
[PCLCE Lite（後續專案）](https://github.com/CGZN/PCLCE-Lite-Release) |
[上游 PCL CE](https://github.com/PCL-Community/PCL-CE) |
[PCL 原版](https://github.com/Meloong-Git/PCL)

</div>

> [!IMPORTANT]
> **專案已封存**：本專案已停止開發與維護，儲存庫轉為唯讀，不再接受新的 Issue 或 Pull Request。
> 後續版本由 **PCLCE Lite** 接替，請前往 [CGZN/PCLCE-Lite-Release](https://github.com/CGZN/PCLCE-Lite-Release) 取得下載、原始碼與問題回饋。
> 本儲存庫的既有版本、原始碼與 Releases 僅作歷史保留，仍可查閱。

## 這是什麼

PCLCE-65534 由 **CGZN** 維護，基於 [PCL Community Edition](https://github.com/PCL-Community/PCL-CE) 二次開發，而 PCL CE 本身源自 [Plain Craft Launcher 2](https://github.com/Meloong-Git/PCL)。

本分支的定位是「在原版基礎上做減法與加固」：移除用不到的社群服務與推廣模組，補齊上游缺少的安全防護，並精簡若干介面。

> ⚠️ 這是**第三方個人分支**，不是 PCL 官方或 PCL 社群版官方發佈的產物。
> 遇到問題請提到 [PCLCE Lite 的 Issues](https://github.com/CGZN/PCLCE-Lite-Release/issues)，**不要**向 PCL 或 PCL CE 上游儲存庫回饋。

> **封存狀態**：本專案已封存並停止維護，儲存庫轉為唯讀，不再接受 Issue / PR；後續開發、發佈與問題回饋已轉至 [PCLCE Lite](https://github.com/CGZN/PCLCE-Lite-Release)。既有版本的下載、授權條款與致謝保持不變。

## 版本號

採用 `65534.<版本號>` 的形式（例如 `65534.11.3.2`），前綴 `65534` 固定，後續編號隨每次改動遞增。

目前分支從上游 `dev` 分支的 [`5f4dbc2e`](https://github.com/PCL-Community/PCL-CE/commit/5f4dbc2e5dc870929c26f09491a3dafe184c7680) 分出（2026-11-22，#3839，位於 `v2.15.1` 之後 69 個提交），此後上游提交按需移植。

> `PCL.Launcher/Resources/metadata.json` 中的 `"upstream": "2.12.1"` 沿用上游欄位語義，指原版 PCL2 的版本，並非本分支對應的 PCL CE 版本。

## 與上游的差異

### 隱私與連線

- 移除遙測回報、地區策略模組，以及 Link / EasyTier 連線模組。
- 移除啟動頁的社群提示卡、個人化頁的快照版推廣橫幅、語言設定頁的「走向國際化」橫幅與翻譯平台入口。

公告資料來源與社群 DoH 伺服器（`doh.pysio.online`）均正常使用，未做網域層面的限制。

### 下載與載入器

- 載入器相容性只提示、不阻擋：選擇頁允許同時勾選 Forge、NeoForge、OptiFine 等，提示合併展示，不再變灰、清空已選項目或在安裝管線中攔截。
- 同時選擇多個主載入器時，安裝階段只執行其中一個（Forge 與 NeoForge 同時選定時按 NeoForge 處理），組合能否正常運作需自行判斷。
- 同步 OptiFine 對 NeoForge 的相容處理（`RequiredNeoForgeVersion`），版本清單按要求排序而不隱藏。

### 啟動安全

| 能力 | 說明 |
|---|---|
| 啟動前安全預檢查 | 啟動前偵測實例是否使用存在已知漏洞的 Log4j2（< 2.10）與 `lwjgl-freetype`（< 3.4）。只提示、不阻擋，可勾選「不再提示」 |
| 舊版 Log4j 緩解 | 為 1.7.2–1.16.5 注入 `-Dlog4j.configurationFile`，指向 Mojang 官方修補設定（內建 `client-1.12.xml` / `client-1.7.xml`），補上 `-Dlog4j2.formatMsgNoLookups` 對這些舊版無效的缺口 |
| Minecraft2Shell 緩解 | 組裝程式庫清單時把 `lwjgl-freetype` 的 3.4.3 / 3.4.1 換成 Mojang 修補分支；3.3.3 不在覆蓋範圍，仍由啟動前提示把關 |
| 版本 JSON `logging` 欄位 | 實作官方的 `logging.client` 通道：將設定下載到 `assets/log_configs` 並注入參數，校驗 SHA1 後才使用。失敗會自動回退內建設定，不中斷啟動 |
| 參數優先順序 | 使用者／整合包自帶 > 除錯級 log4j 設定 > 版本 JSON 官方設定 > 內建修補設定 |

舊版 Log4j 修復可在「實例設定 → 進階」中按實例關閉（「停用舊版本 Log4j 修復設定」），全域開關為設定項 `LaunchAdvanceDisableLegacyLog4jFix`。

### 版本檔案維護

實例概覽頁的「管理」卡片新增**校驗版本檔案**：

- 沿 `inheritsFrom` 找到最底層原版版本，對照 Mojang 官方清單比較 `libraries`、`assetIndex`、`downloads`、`logging` 四個欄位；
- 差異以清單呈現，確認後才寫入，寫入前在同目錄保留 `.pclbak` 備份；
- 載入器區段、`inheritsFrom`、個人改動全部保留，只同步官方欄位。

這一項用於解決「安裝後版本 JSON 永不刷新」的問題 —— 例如 2026 年 11 月 `lwjgl-freetype` 修復發布後，舊實例仍停留在存在漏洞的 `3.3.3`。更新只改版本檔案，原生程式庫在下次啟動時由補全流程下載。

### 其他

- 標題列左側的品牌標識改為白色等線體文字 `PCLCE-65534`，不再顯示 PCL 圖形與 CE 徽章。
- 軟體圖示改為本分支自己的藍底白字單行 `PCLCE-65534` 字標設計，不再使用上游圖示（`icon.png` / `icon.ico` / `icon.icns` / `icon-mac.png` / `icon.svg`）。
- 修復實例預設圖示不顯示的問題，歷史設定中的相對路徑會自動規範化為封裝資源 URI。
- 關於頁顯示名稱為 `PCLCE-65534`，「檢視原始碼」指向本儲存庫。
- 保留 PCL 授權條款要求的 Minecraft 正版購買勸導：已有 Microsoft 設定檔時跳過，否則提示支持正版，選擇「下次再說」不會阻擋啟動。

## 支援平台

| 平台 | 架構 | 狀態 |
|---|---|---|
| Windows 10 1809 (17763) 及以上 / Windows 11 | x64 | 已封存（停止維護） |
| Windows 10 1809 及以上 / Windows 11 | ARM64 | ⚠️ 未驗證 |
| Linux（glibc 桌面發行版） | x64 / ARM64 | ⚠️ 未驗證 |
| macOS 12 及以上 | ARM64 / x64 | ⚠️ 未驗證 |

框架相依版需要 [.NET 10 Runtime](https://get.dot.net/10)；Releases 同時提供自帶執行階段的可攜版。目前僅發佈 Windows x64 建置，Windows 8.1 / 7 及更早版本未驗證。

## 建置

```bash
# 還原
dotnet restore "PCL Community Edition.slnx"

# 編譯
dotnet build "PCL Community Edition.slnx" -c Beta

# 發佈單一平台產物（框架相依版）
dotnet publish PCL.Launcher/PCL.Launcher.csproj \
  -c Beta -r win-x64 -p:Platform=x64 --no-self-contained \
  -o dist/win-x64

# 發佈可攜版（自帶 .NET 執行階段）
dotnet publish PCL.Launcher/PCL.Launcher.csproj \
  -c Beta -r win-x64 -p:Platform=x64 --self-contained true \
  -o dist/win-x64-portable
```

發佈後可執行 `scripts/verify-artifact.sh win-x64 dist/<產物目錄>` 校驗產物完整性。

`Beta` 為發佈設定；本機 `Debug` 建置不顯示正版勸導與贊助提示。

> 若 `dotnet restore` 回報 `NU1301`（SSL EOF），通常是系統代理攔截了 `api.nuget.org`：
> `NO_PROXY="api.nuget.org,*.nuget.org,nuget.org" HTTPS_PROXY="" HTTP_PROXY="" ALL_PROXY="" dotnet restore ...`

## 專案結構

| 目錄 | 內容 |
|---|---|
| `PCL.Launcher/` | Avalonia 介面層，頁面、控制項、檢視模型 |
| `PCL.Launcher.Core/` | 啟動、下載、安裝等核心業務；含 `Launch/Security` 下的安全檢查 |
| `PCL.Core/` | 基礎設施：設定、日誌、網路、Minecraft 模型 |
| `PCL.Core.UI/`、`PCL.Platform/` | 跨平台 UI 抽象與平台適配 |
| `PCL.Localization/` | 在地化資源（`Languages/*.axaml`） |
| `PCL.Core.Test/` | 單元測試 |
| `scripts/` | 打包、發佈與產物校驗腳本 |

## 授權條款與合規

- `PCL.Launcher/`、`PCL.Launcher.Core/`：[PCL 自訂授權條款](PCL.Launcher.Core/LICENCE)
- 其餘目錄：[Apache License 2.0](LICENSE)

依 PCL 授權條款的要求，本分支：

1. 明確標註為第三方基於 PCL 的獨立二次創作，名稱以 PCL 開頭並帶有可辨識的第三方後綴；
2. 在關於頁保留原作者**龍騰貓躍**的署名與贊助連結；
3. 公開原始碼，並繼續以原授權條款作為使用指南；
4. 保留 Minecraft 正版購買勸導邏輯；
5. 介面主色相維持藍色，不提供與贊助解鎖類似的功能。

## 致謝

- [龍騰貓躍](https://github.com/Meloong-Git) —— Plain Craft Launcher 原作者
- [PCL Community](https://github.com/PCL-Community) — PCL Community Edition 維護團隊
- `PCL.Launcher/Resources/metadata.json` 中列出的所有第三方元件作者
