using KSIKernel_Core;
using KSIKernel_Core.CryptoHelper;
using KSIKernel_Core.Database;
using yumeisal.App_Libs;
using yumeisal.Extensions;
using yumeisal.Resources.Views.Home;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Net.Mail;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;

namespace yumeisal.Areas.HOMEWEB.Controllers
{
    [Area(nameof(HOMEWEB))]
    public class LoginController : Controller
    {
        private IConfiguration _config;
        public LoginController(IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
        {
            this._config = config;
        }
        public ActionResult Login()
        {
            string _clientid = _config.GetValue<string>("ProgramPrj:Type");

            if (_clientid == "2")
            {
                return Redirect("/HOME/Login");
            }
            if (_clientid == "1")
            {
                if (HttpContext.Session.GetObject<UserInfo_fronted>("FRONTED_USERINFO") != null && UserInfo_fronted.getUserInfo(HttpContext.Session).FLOWFLAG == "3")
                    return Redirect("/SHOP/HOME/INDEX");
            }

            //if(HttpContext.Session.GetObject<UserInfo>("_USERINFO") == null)
            //{
            //    return Redirect("/HOME/LOGIN");
            //}
            return View();
        }
        private string newValidateCode()
        {
            ValidateCode l_vCode = new ValidateCode();
            string l_code = l_vCode.CreateValidateCode(4);
            return l_code;
        }
        //回傳驗証碼圖片
        public ActionResult GetValidateCode()
        {
            string l_code = CreateValidateCode(4);
            ValidateCode l_vCode = new ValidateCode();
            //改成大寫圖示
            byte[] l_bytes = l_vCode.CreateValidateGraphic(l_code.ToUpper());
            HttpContext.Session.SetString("CODE", l_code);
            return File(l_bytes, @"image/jpeg");
        }

        public string CreateValidateCode(int length)
        {
            int number;
            char code;
            string checkCode = String.Empty;

            Random random = new Random();

            for (int i = 0; i < length; i++)
            {
                number = random.Next();
                code = (char)('0' + (char)(number % 10));
                checkCode += code.ToString();
            }

            return checkCode;
        }
    }

    public class apiForget2Controller : ControllerBase
    {
        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IUrlHelper _urlHelper;

        MyLogger myUserlogger = new MyLogger(LoggerType.USER, "apiForgetController");

        public apiForget2Controller(IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
        {
            this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
            this._actionContextAccessor = actionContextAccessor;
            this._config = config;
            this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {
            Dictionary<string, object> l_oldRow = a_delta.oldRow;
            string pass_No = l_oldRow["PASS_NO"].ToString();
            string email = l_oldRow["EMAIL"].ToString();
            //string l_CODE = l_oldRow["CODE"].ToString();
            //string l_Msg = "";
            var l_Session = HttpContext.Session;

            //驗證
            DBController dbc = new DBController();
            Hashtable ht = new Hashtable();
            string sql = @" /*[Forget].[QuOther] 忘記密碼驗證*/
select 'success'
from SYSPASMI m
where UPPER(m.pass_no) = UPPER(@PASS_NO) and m.e_mail = @E_MAIL  ";
            ht.Add("@PASS_NO", new StructureSQLParameter(pass_No, SqlDbType.NVarChar));
            ht.Add("@E_MAIL", new StructureSQLParameter(email, SqlDbType.NVarChar));
            string result = dbc.DbExecuteScalar_Str(sql, ht);

            Dictionary<string, object> l_dic = new Dictionary<string, object>();

            //驗證成功
            if (result == "success")
            {
                string code = pass_No + Guid.NewGuid().ToString("N");
                string sha = SHACryptoHelper.EncryptSHA512(code);

                Hashtable insertHt = new Hashtable();
                string insertSql = @" /*[Forget].[QuOther] insertSql*/
delete SYSPASFG where UPPER(pass_no) = UPPER(@PASS_NO)
INSERT INTO SYSPASFG (pass_no,e_mail,apply_time,token) VALUES (@PASS_NO,@E_MAIL,@APPLY_TIME,@TOKEN)";

                insertHt.Add("@PASS_NO", new StructureSQLParameter(pass_No, SqlDbType.NVarChar));
                insertHt.Add("@E_MAIL", new StructureSQLParameter(email, SqlDbType.NVarChar));
                insertHt.Add("@APPLY_TIME", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), SqlDbType.DateTime));
                insertHt.Add("@TOKEN", new StructureSQLParameter(sha, SqlDbType.VarChar));

                int insertResult = dbc.DbExecuteNonQuery(insertSql, insertHt);

                //讀取WebConfig MailServer參數
                string smtpServer = _config.GetValue<string>("MailServerSettings:SmtpServer");
                string smptMailFrom = _config.GetValue<string>("MailServerSettings:SmtpMailFrom");
                bool smtpIsAuth = _config.GetValue<bool>("MailServerSettings:SmtpIsAuth");
                string smtpAuthUsername = _config.GetValue<string>("MailServerSettings:SmtpAuthUsername");

                SecureString smtpAuthPassword = getPwdSecurity(_config.GetValue<string>("MailServerSettings:SmtpAuthPassword"));

                //發送email
                EmailHelper eh = new EmailHelper(smtpServer, "<" + email + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));

                //組出更改密碼路徑
                string url = _urlHelper.Action("ResetPassword", "Home", new { passno = pass_No, token = sha }, _urlHelper.ActionContext.HttpContext.Request.Scheme);

                // {0} 會員帳號  {1}變更密碼連結  {2}系統名稱
                string emailHtml = _stringLocalizer.GetString("EmailHtml");
                string sysName = _stringLocalizer.GetString("系統名稱");
                eh.body = string.Format(emailHtml, pass_No, url, sysName);
                eh.subject = string.Format(_stringLocalizer.GetString("EmailSubject"), sysName);

                try
                {
                    eh.SendMail();
                    l_dic.Add("OK", "TRUE");
                    l_dic.Add("MSG", _stringLocalizer.GetString("驗證信已發送"));
                    myUserlogger.WriteLog(LogType.Info, "[Forget Success]通過驗證，發送驗證信。");
                }
                catch (Exception ex)
                {
                    l_dic.Add("OK", "FALSE");
                    l_dic.Add("MSG", ex.ToString());
                    myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
                }
            }
            else
            {
                l_dic.Add("OK", "FALSE");
                l_dic.Add("MSG", _stringLocalizer.GetString("驗證錯誤"));
                myUserlogger.WriteLog(LogType.Info, "[Forget Error]帳號或Email驗證錯誤。");
            }

            return new OkObjectResult(l_dic);
        }
        private static SecureString getPwdSecurity(string vstrPassword)
        {
            var result = new SecureString();
            foreach (char c in string.Format(vstrPassword))
            {
                result.AppendChar(c);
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
    }

    public class apiResetPassword2Controller : ControllerBase
    {

        MyLogger myUserlogger = new MyLogger(LoggerType.USER, "apiResetPasswordController");

        [HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {
            Dictionary<string, object> l_oldRow = a_delta.oldRow;
            Dictionary<string, object> l_dic = new Dictionary<string, object>();

            string pass_No = l_oldRow["PASS_NO"].ToString();
            string pass_Wd = l_oldRow["PASS_WD"].ToString();
            string token = l_oldRow["TOKEN"].ToString();

            if (pass_Wd.Length < 4 || pass_Wd.Length > 16)
            {
                l_dic.Add("OK", "FALSE");
                l_dic.Add("MSG", RestPassword.密碼長度驗證錯誤);
                return new OkObjectResult(l_dic);
            }

            var l_Session = HttpContext.Session;


            DBController dbc = new DBController();
            Hashtable ht = new Hashtable();
            string sql = @" /*[Home].[ResetPassword] 更改密碼驗證*/
select 'success'
from SYSPASFG m
where UPPER(m.pass_no) = UPPER(@PASS_NO) and m.token = @TOKEN and (DATEDIFF(DAY, m.apply_time,@NOWDATE) = 0) 
delete SYSPASFG where UPPER(pass_no) = UPPER(@PASS_NO) and token = @TOKEN ";
            ht.Add("@PASS_NO", new StructureSQLParameter(pass_No, SqlDbType.NVarChar));
            ht.Add("@TOKEN", new StructureSQLParameter(token, SqlDbType.VarChar));
            ht.Add("@NOWDATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), SqlDbType.DateTime));

            string result = dbc.DbExecuteScalar_Str(sql, ht);

            if (result == "success")
            {
                string sqlUpdate = @" /*[Home].[ResetPassword] 更新密碼*/
UPDATE SYSPASMI SET PASS_WD = @PASS_WD, PASS_SALT = @PASS_SALT, UPD_DATE = getdate() 
where UPPER(PASS_NO) = UPPER(@PASS_NO) ";
                Hashtable htUpdate = new Hashtable();

                string _salt = Guid.NewGuid().ToString("N");
                string sha256_PassWd = SHACryptoHelper.EncryptSHA256(_salt + pass_Wd);

                htUpdate.Add("@PASS_WD", new StructureSQLParameter(sha256_PassWd, SqlDbType.VarChar));
                htUpdate.Add("@PASS_SALT", new StructureSQLParameter(_salt, SqlDbType.VarChar));
                htUpdate.Add("@PASS_NO", new StructureSQLParameter(pass_No, SqlDbType.NVarChar));
                int count = dbc.DbExecuteNonQuery(sqlUpdate, htUpdate);

                if (count != 0)
                {
                    //密碼更新成功。
                    l_dic.Add("OK", "TRUE");
                    l_dic.Add("MSG", RestPassword.密碼更新成功);
                }
                else
                {
                    //密碼更新失敗，請重新執行忘記密碼，若問題持續發生請聯絡系統管理員。
                    l_dic.Add("OK", "FALSE");
                    l_dic.Add("MSG", RestPassword.密碼更新失敗);
                }
            }
            else
            {
                //密碼更新失敗，請重新執行忘記密碼，若問題持續發生請聯絡系統管理員。
                l_dic.Add("OK", "FALSE");
                l_dic.Add("MSG", RestPassword.密碼更新失敗);
            }

            return new OkObjectResult(l_dic);
        }
    }

}
public class apiHomeWebLoginController : ControllerBase
{
    MyLogger myUserlogger = new MyLogger(LoggerType.USER, "apiLoginController");

    [HttpPost]
    public IActionResult Login()
    {
        return Redirect("HOMEWEB/Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
    {
        Hashtable ht = new Hashtable();
        DBController dbc = new DBController();
        DataTable dt = new DataTable();
        Dictionary<string, object> l_oldRow = a_delta.oldRow;
        string l_PASS_NO = l_oldRow["Account"].ToString();
        string l_PASS_WD = l_oldRow["Password"].ToString();
        string l_CODE;
        string l_Msg = "";
        var l_Session = HttpContext.Session;
        //Regex regex = new Regex(@"^.*(?=.{8,})(?=.*\d)(?=.*[a-zA-Z]).*$");
        UserInfo_fronted l_user = new UserInfo_fronted(l_PASS_NO, l_PASS_WD, l_Session, ref l_Msg);
        Dictionary<string, object> l_dic = new Dictionary<string, object>();
        if(l_oldRow["CODE"].ToString() == "")
        {
            l_dic.Add("Result", "ValidError");
            l_Msg += "驗證碼尚未填寫";
            l_dic.Add("OK", "FALSE");
            l_dic.Add("MSG", l_Msg);
            myUserlogger.WriteLog(LogType.Info, "[Login Error]" + l_Msg + "[" + l_PASS_NO + "]");
            return new OkObjectResult(l_dic);
        }
        else
        {
            l_CODE = l_oldRow["CODE"].ToString();
            try
            {
                if (l_Session.GetString("CODE").ToUpper() != l_CODE.ToUpper())
                {
                    l_dic.Add("Result", "ValidError");
                    l_Msg += "驗證碼錯誤";
                    l_dic.Add("OK", "FALSE");
                    l_dic.Add("MSG", l_Msg);
                    myUserlogger.WriteLog(LogType.Info, "[Login Error]" + l_Msg + "[" + l_PASS_NO + "]");
                    return new OkObjectResult(l_dic);
                }
            }
            catch (Exception ex)
            {
                l_dic.Add("Result", "ValidError");
                l_Msg += "驗證碼錯誤";
                l_dic.Add("OK", "FALSE");
                l_dic.Add("MSG", l_Msg);
                myUserlogger.WriteLog(LogType.Info, "[Login Error]" + l_Msg + "[" + l_PASS_NO + "]");
                return new OkObjectResult(l_dic);
            }

        }
        //通過
        if (string.IsNullOrEmpty(l_Msg))
        {

            string P_SQL = "SELECT PASS_NO,SHOP_ID, FLOWFLAG FROM SYSPASMI WHERE 1=1 AND PASS_NO = @PASS_NO";

            ht.Clear();
            ht.Add("@PASS_NO", new StructureSQLParameter(l_PASS_NO, SqlDbType.NVarChar));
            string PSQL = dbc.DbExecuteScalar_Str(P_SQL, ht);

            dt = dbc.FillDataTable(P_SQL, ht);

            //檢測是否走完申請流程
            string del_cd = dt.Rows[0]["FLOWFLAG"].ToString();
            if (del_cd == "0")
            {
                string sql = @"SELECT * FROM GM_PUR_SHOP WHERE SHOP_ID =  @SHOP_ID";
                ht.Clear();
                ht.Add("@SHOP_ID", new StructureSQLParameter(dt.Rows[0]["SHOP_ID"].ToString(), SqlDbType.NVarChar));
                DataTable dt1 = dbc.FillDataTable(sql, ht);
                l_dic.Add("FlowFlag", "0");

                //return RedirectToAction("basicData", "Register", new { Area = "HOMEWEB" });
            }
            if (del_cd == "1")
            {
                l_dic.Add("FlowFlag", "1");
                //return RedirectToAction("applyFinish", "Register", new { Area = "HOMEWEB" });
            }
            if (del_cd == "2")
            {
                l_dic.Add("FlowFlag", "2");
            }
            if (del_cd == "3")
            {
                string sql = @"SELECT STATUS FROM GM_PUR_SHOP WHERE SHOP_ID = @SHOP_ID"; //檢測店家是否有被停用
                ht.Clear();
                ht.Add("@SHOP_ID", new StructureSQLParameter(dt.Rows[0]["SHOP_ID"].ToString(), SqlDbType.NVarChar));
                string STATUS = dbc.DbExecuteScalar_Str(sql, ht);
                if(STATUS != "0")
                {
                    l_dic.Add("FlowFlag", "3");
                }
                else
                {
                    l_dic.Add("Result", "ValidError");
                    l_Msg += "帳號已被停用";
                    l_dic.Add("OK", "FALSE");
                    l_dic.Add("MSG", l_Msg);
                    myUserlogger.WriteLog(LogType.Info, "[Login Error]" + l_Msg + "[" + l_PASS_NO + "]");
                    return new OkObjectResult(l_dic);

                }

                
                //return RedirectToAction("Index", "Home", new { Area = "SHOP" });
            }


            
            l_dic.Add("OK", "TRUE");
            l_dic.Add("MSG", "");
            myUserlogger.userId = l_PASS_NO;
            myUserlogger.WriteLog(LogType.Info, "[Login Successes]");
            l_Session.SetObject("LOGOUTTIMER", DateTime.Now);
            //HttpContext.Current.Application.Lock();
            //if (((List<String>)HttpContext.Current.Application["OnLineUserName"]).IndexOf(l_PASS_NO) == -1)
            //    ((List<String>)HttpContext.Current.Application["OnLineUserName"]).Add(l_PASS_NO);
            //HttpContext.Current.Application.UnLock();
            
        }
        else
        {
            l_dic.Add("OK", "FALSE");
            l_dic.Add("MSG", l_Msg);
            myUserlogger.WriteLog(LogType.Info, "[Login Error]" + l_Msg + "[" + l_PASS_NO + "]");
        }
        return new OkObjectResult(l_dic);
    }
}