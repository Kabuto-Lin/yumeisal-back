# EmailService 使用範例和遷移指南

此文件展示如何將現有的 `eh.SendMail()` 程式碼遷移到新的 `EmailService`。

## 基本遷移步驟

### 1. 修改控制器建構子

**之前：**
```csharp
public apiYourController(IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
{
    this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
    this._config = config;
    this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
}
```

**之後：**
```csharp
using yumeisal.Services;

private readonly EmailService _emailService;

public apiYourController(IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
{
    this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
    this._config = config;
    this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
    this._emailService = new EmailService(config, factory);
}
```

### 2. 遷移忘記密碼郵件發送

**之前：**
```csharp
try
{
    //讀取WebConfig MailServer參數
    string smtpServer = _config.GetValue<string>("MailServerSettings:SmtpServer");
    string smptMailFrom = _config.GetValue<string>("MailServerSettings:SmtpMailFrom");
    bool smtpIsAuth = _config.GetValue<bool>("MailServerSettings:SmtpIsAuth");
    string smtpAuthUsername = _config.GetValue<string>("MailServerSettings:SmtpAuthUsername");
    SecureString smtpAuthPassword = getPwdSecurity(_config.GetValue<string>("MailServerSettings:SmtpAuthPassword"));

    //發送email
    EmailHelper eh = new EmailHelper(smtpServer, "<" + l_EMAIL + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
    
    //組出更改密碼路徑
    string url = _urlHelper.Action("ResetPassword", "Home", new { passno = l_PASS_NO, token = sha }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
    
    string emailHtml = _stringLocalizer.GetString("EmailHtml");
    string sysName = _stringLocalizer.GetString("系統名稱");
    eh.body = string.Format(emailHtml, l_PASS_NO, url, sysName);
    eh.subject = string.Format(_stringLocalizer.GetString("EmailSubject"), sysName);

    eh.SendMail();
    l_dic.Add("OK", "TRUE");
    l_dic.Add("MSG", "");
    myUserlogger.WriteLog(LogType.Info, "[Forget Success]通過驗證，發送驗證信。");
}
catch (Exception ex)
{
    l_dic.Add("OK", "FALSE");
    l_dic.Add("MSG", ex.ToString());
    myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
}
```

**之後：**
```csharp
//組出更改密碼路徑
string url = _urlHelper.Action("ResetPassword", "Home", new { passno = l_PASS_NO, token = sha }, _urlHelper.ActionContext.HttpContext.Request.Scheme);

var emailResult = _emailService.SendForgetPasswordEmail(
    toEmail: l_EMAIL,
    passNo: l_PASS_NO,
    resetUrl: url,
    logContext: "ForgetController.QuOther"
);

if (emailResult.IsSuccess)
{
    l_dic.Add("OK", "TRUE");
    l_dic.Add("MSG", "");
}
else
{
    l_dic.Add("OK", "FALSE");
    l_dic.Add("MSG", emailResult.Message);
}
```

### 3. 遷移審核通知郵件發送

**之前：**
```csharp
try
{
    /*2024.02.27 增加有無信箱判斷-NesH*/
    if (!string.IsNullOrEmpty(email))
    {
        try
        {
            eh.SendMail();
        }
        catch (Exception ex)
        {
            result.Add("OK", "FALSE");
            result.Add("MSG", $"郵件發送失敗: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"General Error: {ex.Message}");
        }
    }
    result.Add("OK", "TRUE");
    result.Add("MSG", "");
}
catch (Exception ex)
{
    result.Add("OK", "FALSE");
    result.Add("MSG", ex.ToString());
}
```

**之後：**
```csharp
var emailResult = _emailService.SendAuditNotificationEmail(
    toEmail: email,
    passNo: pass_no,
    auditStatus: status,
    loginUrl: url,
    logContext: "PLAED02.GetCheck"
);

if (emailResult.IsSuccess)
{
    result.Add("OK", "TRUE");
    result.Add("MSG", emailResult.Message);
}
else
{
    result.Add("OK", "FALSE");
    result.Add("MSG", emailResult.Message);
}
```

### 4. 遷移自訂郵件發送

**之前：**
```csharp
try
{
    EmailHelper eh = new EmailHelper(smtpServer, "<" + toEmail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
    eh.smtpEnabledSSL = false;
    eh.smtpPort = 587;
    eh.attachments = new List<System.Net.Mail.Attachment> { };
    eh.subject = "自訂主旨";
    eh.body = "自訂內容";
    
    eh.SendMail();
    // 成功處理
}
catch (Exception ex)
{
    // 錯誤處理
    result.Add("MSG", ex.ToString());
}
```

**之後：**
```csharp
var emailParams = new EmailService.EmailParameters
{
    ToEmail = toEmail,
    Subject = "自訂主旨",
    Body = "自訂內容",
    EnableSSL = false,
    Port = 587,
    Attachments = new List<System.Net.Mail.Attachment>()
};

var emailResult = _emailService.SendEmail(emailParams, "YourController.YourAction");

if (emailResult.IsSuccess)
{
    // 成功處理
    result.Add("OK", "TRUE");
    result.Add("MSG", emailResult.Message);
}
else
{
    // 失敗處理 - 使用者友善訊息
    result.Add("OK", "FALSE");
    result.Add("MSG", emailResult.Message);
    // 詳細錯誤已自動記錄到日誌
}
```

## 遷移檢查清單

### 每個檔案需要檢查的項目：

1. **[ ]** 加入 `using yumeisal.Services;`
2. **[ ]** 在建構子中建立 `_emailService` 實例
3. **[ ]** 移除舊的郵件設定變數（smtpServer, smptMailFrom 等）
4. **[ ]** 將 `eh.SendMail()` 替換為 `_emailService.SendEmail()` 或專用方法
5. **[ ]** 移除複雜的 try-catch 錯誤處理區塊
6. **[ ]** 確認使用 `emailResult.IsSuccess` 和 `emailResult.Message`
7. **[ ]** 移除不再使用的 `SecureStringToString` 和 `getPwdSecurity` 方法

### 測試檢查項目：

1. **[ ]** 郵件發送成功時的回應正確
2. **[ ]** 郵件發送失敗時顯示使用者友善訊息
3. **[ ]** 錯誤詳情正確記錄到日誌檔案
4. **[ ]** 多語系訊息正常運作
5. **[ ]** 郵件內容格式正確

## 效益統計

使用 EmailService 後的改善：

### 程式碼簡化
- **之前**：每個郵件發送需要 30-50 行程式碼
- **之後**：每個郵件發送僅需 5-10 行程式碼
- **減少量**：約 70-80% 的程式碼量

### 錯誤處理統一
- **之前**：每個地方都需要重複寫 try-catch 和錯誤分類
- **之後**：統一由 EmailService 處理所有錯誤類型
- **維護性**：錯誤處理邏輯集中，易於維護和更新

### 安全性提升
- **之前**：可能意外洩露技術錯誤訊息
- **之後**：保證只回傳使用者友善訊息
- **日誌**：完整的技術細節記錄供除錯使用

### 重用性
- **之前**：郵件設定和發送邏輯散落各處
- **之後**：統一的服務可供所有控制器使用
- **擴充性**：新增郵件類型只需在服務中加入新方法

## 下一步建議

1. **依賴注入設定**：建議在 `Startup.cs` 中註冊 EmailService
2. **單元測試**：為 EmailService 建立完整的單元測試
3. **設定檔管理**：考慮將郵件範本移到設定檔或資料庫
4. **效能監控**：加入郵件發送的效能監控和統計
