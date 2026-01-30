using KSIKernel_Core;
using KSIKernel_Core.Database;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using yumeisal.App_Libs;

namespace yumeisal.Services
{
    /// <summary>
    /// 郵件發送服務
    /// 統一處理系統內所有郵件發送功能，包含錯誤處理和日誌記錄
    /// </summary>
    public class EmailService
    {
        private readonly IConfiguration _config;
        private readonly MyLogger _logger;
        private readonly IStringLocalizer _stringLocalizer;

        public EmailService(IConfiguration config, IStringLocalizerFactory stringLocalizerFactory = null)
        {
            _config = config;
            _logger = new MyLogger(LoggerType.USER, "EmailService");
            
            // 如果有提供多語系工廠，則使用多語系；否則使用預設訊息
            if (stringLocalizerFactory != null)
            {
                _stringLocalizer = stringLocalizerFactory.Create("Views.Home.Forget", 
                    System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
            }
        }

        /// <summary>
        /// 發送郵件的結果
        /// </summary>
        public class EmailResult
        {
            public bool IsSuccess { get; set; }
            public string Message { get; set; }
            public string ErrorDetails { get; set; }
        }

        /// <summary>
        /// 郵件參數
        /// </summary>
        public class EmailParameters
        {
            public string ToEmail { get; set; }
            public string Subject { get; set; }
            public string Body { get; set; }
            public List<System.Net.Mail.Attachment> Attachments { get; set; } = new List<System.Net.Mail.Attachment>();
            public bool EnableSSL { get; set; } = false;
            public int Port { get; set; } = 587;
        }

        /// <summary>
        /// 發送郵件主方法
        /// </summary>
        /// <param name="emailParams">郵件參數</param>
        /// <param name="logContext">日誌上下文，用於識別呼叫來源</param>
        /// <returns>發送結果</returns>
        public EmailResult SendEmail(EmailParameters emailParams, string logContext = "")
        {
            var result = new EmailResult();

            try
            {
                // 驗證必要參數
                if (string.IsNullOrEmpty(emailParams.ToEmail))
                {
                    result.IsSuccess = false;
                    result.Message = GetUserFriendlyMessage("無效的收件人信箱");
                    result.ErrorDetails = "收件人信箱為空";
                    //_logger.WriteLog(LogType.Error, $"[{logContext}] 郵件發送失敗 - 收件人信箱為空");
                    INS_MAIL_LOG(LogType.Error.ToString(), emailParams.ToEmail, "", $"[{logContext}] 郵件發送失敗 - 收件人信箱為空");
                    return result;
                }

                // 讀取郵件伺服器設定
                var emailHelper = CreateEmailHelper(emailParams.ToEmail);
                if (emailHelper == null)
                {
                    result.IsSuccess = false;
                    result.Message = GetUserFriendlyMessage("郵件服務設定錯誤");
                    result.ErrorDetails = "無法建立郵件服務";
                    //_logger.WriteLog(LogType.Error, $"[{logContext}] 郵件發送失敗 - 無法建立EmailHelper");
                    INS_MAIL_LOG(LogType.Error.ToString(), emailParams.ToEmail, "", $"[{logContext}] 郵件發送失敗 - 無法建立EmailHelper");
                    return result;
                }

                // 設定郵件內容
                emailHelper.subject = emailParams.Subject ?? "";
                emailHelper.body = emailParams.Body ?? "";
                emailHelper.attachments = emailParams.Attachments;
                emailHelper.smtpEnabledSSL = emailParams.EnableSSL;
                emailHelper.smtpPort = emailParams.Port;

                // 發送郵件
                emailHelper.SendMail();

                result.IsSuccess = true;
                result.Message = GetUserFriendlyMessage("郵件發送成功");
                // _logger.WriteLog(LogType.Info, $"[{logContext}] 郵件發送成功 - 收件人: {emailParams.ToEmail}");
                INS_MAIL_LOG(LogType.Info.ToString(), emailParams.ToEmail, "", $"[{logContext}] 郵件發送成功 - 收件人: {emailParams.ToEmail}");
                return result;
            }
            catch (System.Net.Mail.SmtpException smtpEx)
            {
                result.IsSuccess = false;
                result.Message = GetUserFriendlyMessage("郵件伺服器暫時無法使用，請稍後再試");
                result.ErrorDetails = smtpEx.Message;
                //_logger.WriteLog(LogType.Error, $"[{logContext}] SMTP錯誤 - {smtpEx.GetType().Name}: {smtpEx.Message}");
                INS_MAIL_LOG(LogType.Error.ToString(), emailParams.ToEmail, "", $"[{logContext}] SMTP錯誤 - {smtpEx.GetType().Name}: {smtpEx.Message}");
                return result;
            }
            catch (System.Net.Sockets.SocketException socketEx)
            {
                result.IsSuccess = false;
                result.Message = GetUserFriendlyMessage("網路連線異常，請檢查網路後重試");
                result.ErrorDetails = socketEx.Message;
                //_logger.WriteLog(LogType.Error, $"[{logContext}] 網路錯誤 - {socketEx.GetType().Name}: {socketEx.Message}");
                INS_MAIL_LOG(LogType.Error.ToString(), emailParams.ToEmail, "", $"[{logContext}] 網路錯誤 - {socketEx.GetType().Name}: {socketEx.Message}");
                return result;
            }
            catch (System.TimeoutException timeoutEx)
            {
                result.IsSuccess = false;
                result.Message = GetUserFriendlyMessage("郵件發送超時，請稍後再試");
                result.ErrorDetails = timeoutEx.Message;
                //_logger.WriteLog(LogType.Error, $"[{logContext}] 超時錯誤 - {timeoutEx.GetType().Name}: {timeoutEx.Message}");
                INS_MAIL_LOG(LogType.Error.ToString(), emailParams.ToEmail, "", $"[{logContext}] 超時錯誤 - {timeoutEx.GetType().Name}: {timeoutEx.Message}");
                return result;
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.Message = GetUserFriendlyMessage("郵件發送失敗，請稍後再試或聯絡系統管理員");
                result.ErrorDetails = ex.Message;
                //_logger.WriteLog(LogType.Error, $"[{logContext}] 未知錯誤 - {ex.GetType().Name}: {ex.Message}");
                INS_MAIL_LOG(LogType.Error.ToString(), emailParams.ToEmail, "", $"[{logContext}] 未知錯誤 - {ex.GetType().Name}: {ex.Message}");
                return result;
            }
        }

        /// <summary>
        /// 發送忘記密碼郵件
        /// </summary>
        public EmailResult SendEmailParams(string toEmail, string subject, string body, string logContext = "ForgetPassword")
        {
            var sysName = GetSystemName();
            var emailHtml = GetForgetPasswordEmailTemplate();
            
            var emailParams = new EmailParameters
            {
                ToEmail = toEmail,
                Subject = subject,
                Body = body,
                EnableSSL = false,
                Port = 587
            };

            return SendEmail(emailParams, logContext);
        }
        /// <summary>
        /// 建立EmailHelper實例
        /// </summary>
        private EmailHelper CreateEmailHelper(string toEmail)
        {
            try
            {
                var smtpServer = _config.GetValue<string>("MailServerSettings:SmtpServer");
                var smtpMailFrom = _config.GetValue<string>("MailServerSettings:SmtpMailFrom");
                var smtpIsAuth = _config.GetValue<bool>("MailServerSettings:SmtpIsAuth");
                var smtpAuthUsername = _config.GetValue<string>("MailServerSettings:SmtpAuthUsername");
                var smtpAuthPassword = GetPwdSecurity(_config.GetValue<string>("MailServerSettings:SmtpAuthPassword"));

                if (string.IsNullOrEmpty(smtpServer) || string.IsNullOrEmpty(smtpMailFrom))
                {
                    //_logger.WriteLog(LogType.Error, "郵件伺服器設定不完整 - SmtpServer或SmtpMailFrom為空");
                    INS_MAIL_LOG(LogType.Error.ToString(), toEmail, "", "郵件伺服器設定不完整 - SmtpServer或SmtpMailFrom為空");
                    return null;
                }

                return new EmailHelper(smtpServer, $"<{toEmail}>", smtpMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
            }
            catch (Exception ex)
            {
                _logger.WriteLog(LogType.Error, $"建立EmailHelper失敗 - {ex.Message}");
                INS_MAIL_LOG(LogType.Error.ToString(), toEmail, "", $"建立EmailHelper失敗 - {ex.Message}");
                return null;
            }
        }

        private int INS_MAIL_LOG(string type, string mail, string program, string message)
        {
            Hashtable l_ht = new Hashtable();
            DBController l_dbc = new DBController();
            string sql = @"INSERT INTO MAIL_LOG(DATE, TYPE, MAIL, PROGRAM, MESSAGE) VALUES (GETDATE(), @TYPE, @MAIL, @PROGRAM, @MESSAGE)";
            l_ht.Clear();
            l_ht.Add("@TYPE", new StructureSQLParameter(type, SqlDbType.NVarChar));
            l_ht.Add("@MAIL", new StructureSQLParameter(mail, SqlDbType.NVarChar));
            l_ht.Add("@PROGRAM", new StructureSQLParameter(program, SqlDbType.NVarChar));
            l_ht.Add("@MESSAGE", new StructureSQLParameter(message, SqlDbType.NVarChar));
            var result = l_dbc.DbExecuteNonQuery(sql, l_ht);
            return result;
        }

        /// <summary>
        /// 取得使用者友善的錯誤訊息
        /// </summary>
        private string GetUserFriendlyMessage(string defaultMessage)
        {
            // 如果有多語系支援，優先使用多語系訊息
            if (_stringLocalizer != null)
            {
                try
                {
                    var localizedMessage = _stringLocalizer[defaultMessage];
                    return localizedMessage.ResourceNotFound ? defaultMessage : localizedMessage.Value;
                }
                catch
                {
                    return defaultMessage;
                }
            }
            return defaultMessage;
        }

        /// <summary>
        /// 取得系統名稱
        /// </summary>
        private string GetSystemName()
        {
            try
            {
                if (_stringLocalizer != null)
                {
                    var systemName = _stringLocalizer["系統名稱"];
                    if (!systemName.ResourceNotFound)
                        return systemName.Value;
                }
                
                // 備用系統名稱
                return Resources.PublicLangString.系統名稱 ?? "系統";
            }
            catch
            {
                return "系統";
            }
        }

        /// <summary>
        /// 取得忘記密碼郵件範本
        /// </summary>
        private string GetForgetPasswordEmailTemplate()
        {
            try
            {
                if (_stringLocalizer != null)
                {
                    var template = _stringLocalizer["EmailHtml"];
                    if (!template.ResourceNotFound)
                        return template.Value;
                }
            }
            catch { }

            // 預設範本
            return @"
<html>
<head>
    <meta charset='utf-8'>
</head>
<style>
    body {{ font-family: 微軟正黑體; }}
    .e_content {{ margin: 0 auto; padding: 0; overflow-x: auto; max-width: 612px; border: solid 1px #bbb; box-shadow: 4px 4px 3px rgba(20%, 20%, 40%, 0.5); }}
    .e_content td {{ padding: 20px; }}
    .e_content a {{ background-color: red; text-decoration: none; color: #000000; font-size: 16px; font-weight: bold; display: block; text-align: center; padding: 20px; }}
    .e_content.light {{ background-color: #efefee; }}
</style>
<body>
    <table class='e_content'>
        <tr><td colspan='2'>會員 {0} 您好：</td></tr>
        <tr><td colspan='2'>請點擊以下連結重設密碼：</td></tr>
        <tr class='color'><td><a href='{1}'>{1}</a></td></tr>
        <tr><td><h5>請由此連結重設密碼</h5></td></tr>
        <tr><td>{2}</td></tr>
    </table>
</body>
</html>";
        }

        /// <summary>
        /// 取得審核通知郵件範本
        /// </summary>
        private string GetAuditNotificationEmailTemplate()
        {
            return @"
<html>
<head>
    <meta charset='utf-8'>
</head>
<style>
    body {{ font-family: 微軟正黑體; }}
    .e_content {{ margin: 0 auto; padding: 0; overflow-x: auto; max-width: 612px; border: solid 1px #bbb; box-shadow: 4px 4px 3px rgba(20%, 20%, 40%, 0.5); }}
    .e_content td {{ padding: 20px; }}
    .e_content a {{ background-color: red; text-decoration: none; color: #000000; font-size: 16px; font-weight: bold; display: block; text-align: center; padding: 20px; }}
    .e_content.light {{ background-color: #efefee; }}
</style>
<body>
    <table class='e_content'>
        <tr><td colspan='2'>會員 {0} 您好：</td></tr>
        <tr><td colspan='2'>您的審核結果：審核{1}</td></tr>
        <tr class='color'><td><a href='{2}'>{2}</a></td></tr>
        <tr><td><h5>請由此連結登入</h5></td></tr>
        <tr><td>{3}</td></tr>
    </table>
</body>
</html>";
        }

        /// <summary>
        /// 取得郵件主旨範本
        /// </summary>
        private string GetEmailSubjectTemplate()
        {
            try
            {
                if (_stringLocalizer != null)
                {
                    var template = _stringLocalizer["EmailSubject"];
                    if (!template.ResourceNotFound)
                        return template.Value;
                }
            }
            catch { }

            return "[{0}] 密碼重設通知";
        }

        #region 密碼處理相關方法
        private static SecureString GetPwdSecurity(string password)
        {
            var result = new SecureString();
            if (!string.IsNullOrEmpty(password))
            {
                foreach (char c in password)
                {
                    result.AppendChar(c);
                }
            }
            return result;
        }

        private static string SecureStringToString(SecureString value)
        {
            var valuePtr = IntPtr.Zero;
            try
            {
                valuePtr = Marshal.SecureStringToGlobalAllocUnicode(value);
                return Marshal.PtrToStringUni(valuePtr);
            }
            finally
            {
                Marshal.ZeroFreeGlobalAllocUnicode(valuePtr);
            }
        }
        #endregion
    }
}
