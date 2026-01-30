# YumeiSal Back-End System

## 專案概述

YumeiSal 是一個基於 ASP.NET Core 5.0 開發的企業級後端管理系統，採用 MVC 架構模式，提供多模組化的業務功能管理平台。

## 站台資訊
 - **網址**：https://yumeisalback.ksi.com.tw/
 - **帳號**：ksi
 - **密碼**：a12345678

## 系統架構

- **框架版本**: .NET 5.0
- **開發架構**: ASP.NET Core MVC
- **資料庫**: SQL Server
- **背景工作**: Hangfire
- **多語系支援**: 中文繁體、簡體
- **前端技術**: Bootstrap, jQuery

## 功能模組

### 🏢 系統管理模組 (SYS)
- **SYSCOMMI**: 系統通用功能管理
- **SYSLOG030**: 系統日誌管理
- **SYSPAS020/030**: 密碼管理與驗證
- **TEST**: 系統測試功能

### 📋 規劃管理模組 (PLA)
- **PLAED03Q1**: 規劃編輯查詢功能
- **PLAED05**: 規劃編輯管理
- **PLAED18**: 專案文件管理 (含郵件通知功能)

### 🏠 前台展示模組 (HOMEWEB)
- 首頁展示與內容管理

### 📊 基礎資料模組 (BAS)
- 基礎資料維護與管理

## 主要功能特色

### 📧 郵件服務系統
- 統一的郵件發送服務 (`EmailService`)
- 支援忘記密碼郵件通知
- 審核結果通知郵件
- PLAED18 文件通知郵件
- 完整的錯誤處理與日誌記錄
- 郵件發送歷程追蹤

### 🔐 安全認證
- 基於 Cookie 的身份驗證
- 防跨站請求偽造 (CSRF) 保護
- 安全的密碼處理機制

### 🌐 多語系支援
- 支援繁體中文 (zh-TW)
- 支援簡體中文 (zh-CN)
- 資源檔案本地化管理

### 📈 背景工作處理
- Hangfire 背景任務調度
- 定時任務管理
- 工作狀態監控

## 專案結構

## 專案結構

```
yumeisal/
├── Areas/                    # 功能區域模組
│   ├── BAS/                 # 基礎資料模組
│   ├── HOMEWEB/             # 前台展示模組
│   ├── PLA/                 # 規劃管理模組
│   └── SYS/                 # 系統管理模組
├── App_Libs/                # 應用程式庫
│   ├── EmailHelper.cs       # 郵件助手
│   ├── UserInfo.cs          # 使用者資訊
│   ├── Utility.cs           # 工具函數
│   └── ...
├── Controllers/             # 主控制器
├── Services/                # 服務層
│   ├── EmailService.cs      # 郵件服務
│   └── SeqNumService.cs     # 序號服務
├── Resources/               # 多語系資源
├── Views/                   # 視圖檔案
├── wwwroot/                 # 靜態資源
└── Reports/                 # 報表範本
```

## 環境需求

- **.NET 5.0 SDK** 或更高版本
- **SQL Server** 2016 或更高版本
- **Visual Studio 2019** 或 **Visual Studio Code**
- **IIS** 或 **Kestrel** Web 伺服器

## 安裝與設定

### 1. 下載專案
```bash
git clone https://gitlab.ksi.com.tw/ksi-v7/yumei/yumeisal-back.git
cd yumeisal-back
```

### 2. 還原 NuGet 套件
```bash
dotnet restore
```

### 3. 設定資料庫連線
編輯 `appsettings.json` 或 `appsettings.Development.json`：
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "您的SQL Server連線字串"
  },
  "MailServerSettings": {
    "SmtpServer": "您的SMTP伺服器",
    "SmtpMailFrom": "系統發送郵件地址",
    "SmtpIsAuth": true,
    "SmtpAuthUsername": "SMTP帳號",
    "SmtpAuthPassword": "SMTP密碼"
  }
}
```

### 4. 建置專案
```bash
dotnet build
```

### 5. 執行專案
```bash
dotnet run
```

## 開發指南

### 郵件服務使用範例

```csharp
// 注入郵件服務
private readonly EmailService _emailService;

// 發送 PLAED18 通知
var result = _emailService.SendPLAED18Email(
    toEmail: "user@example.com",
    memberName: "使用者姓名",
    documentNumber: "PLAED18-2024-001",
    documentTitle: "重要文件",
    loginUrl: "https://system.com/login"
);

if (result.IsSuccess)
{
    // 郵件發送成功
}
```

### 新增功能模組

1. 在對應的 `Areas` 資料夾建立控制器
2. 繼承 `Controller` 或 `MasterApiController`
3. 實作相關介面 (`IApiController.T`, `IApiController.M` 等)
4. 建立對應的視圖檔案

### Git Flow 開發流程

本專案採用 Git Flow 開發模式，請遵循以下流程進行開發：

#### 分支策略
- **main** - 主分支，穩定版本
- **develop** - 開發分支，整合各功能分支
- **feature/** - 功能分支，從 develop 建立

#### 開發流程

1. **建立功能分支**
```bash
# 從 develop 分支建立新的功能分支
git checkout develop
git pull origin develop
git checkout -b feature/功能名稱
```

2. **開發與提交**
```bash
# 進行功能開發
# 提交變更
git add .
git commit -m "feat: 新增功能說明"
git push origin feature/功能名稱
```

3. **合併至 develop**
```bash
# 功能開發完成後，合併至 develop
git checkout develop
git pull origin develop
git merge feature/功能名稱
git push origin develop
```

4. **合併至 main 的策略**

   **單人維護模式：**
   ```bash
   # 直接合併至 main
   git checkout main
   git pull origin main
   git merge develop
   git push origin main
   ```

   **多人協作模式：**
   - 建立 Pull Request 從 develop 到 main
   - 通知主負責人進行測試審核
   - 主負責人測試完成後才可合併至 main

#### 提交訊息規範
- `feat:` 新增功能
- `fix:` 修復問題
- `docs:` 文件更新
- `style:` 程式碼格式調整
- `refactor:` 重構程式碼
- `test:` 測試相關
- `chore:` 其他雜項

## 部署

### Visual Studio 部署 (推薦)

#### 1. Web Deploy 部署 (一鍵部署)

**設定發佈設定檔：**

1. 在 Visual Studio 中右鍵點擊專案 → 選擇「發佈」
2. 選擇「Web 伺服器 (IIS)」→ 「Web Deploy」
3. 輸入伺服器資訊：
   ```
   伺服器: 20.89.65.164
   網站名稱: YumeiSalBack
   使用者名稱: 您的部署帳號
   密碼: 您的部署密碼
   目的地 URL: https://yumeisalback.ksi.com.tw/
   ```
4. 點擊「驗證連線」確認設定正確
5. 點擊「儲存」建立發佈設定檔

**執行部署：**
1. 選擇發佈設定檔
2. 確認組態為「Release」
3. 點擊「發佈」按鈕
4. Visual Studio 會自動建置並部署到目標伺服器

#### IIS 部署
1. 發佈專案：`dotnet publish -c Release`
2. 將發佈檔案複製到 IIS 網站目錄
3. 設定應用程式集區使用 .NET 5.0
4. 確保 `web.config` 正確設定

### 部署前檢查清單

#### Visual Studio 部署前確認：
- [ ] 確認 `appsettings.Production.json` 設定正確
- [ ] 檢查資料庫連線字串
- [ ] 確認郵件伺服器設定
- [ ] 檢查 SSL 憑證設定
- [ ] 確認檔案上傳路徑權限

#### 部署後驗證：
- [ ] 確認網站可正常訪問
- [ ] 測試登入功能
- [ ] 檢查 Hangfire Dashboard (`/hangfire`)
- [ ] 驗證郵件發送功能
- [ ] 檢查應用程式日誌

## 系統監控

- **Hangfire Dashboard**: `/hangfire` - 背景工作監控
- **應用程式日誌**: 使用 `MyLogger` 記錄系統操作
- **郵件日誌**: `MAIL_LOG` 資料表追蹤郵件發送狀態

## 技術特色

- 🏗️ **模組化架構**: 基於 Areas 的功能模組劃分
- 🔒 **安全性**: 完整的身份驗證與授權機制
- 📱 **響應式設計**: 支援多種裝置瀏覽
- 🔧 **可維護性**: 清晰的程式碼結構與文件
- 📈 **擴展性**: 易於新增功能模組

