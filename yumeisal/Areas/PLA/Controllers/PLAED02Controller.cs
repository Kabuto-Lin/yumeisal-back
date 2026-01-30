/* 
  程式名稱: 供應商審核
  系統代號: PLAED02
  作    者: 侯建鴻
  日    期: 2021/11/
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
  2025.07.16  童泓賢     使用EmailService發送審核通知郵件
---------   ---------  -------------------------
UPDATE PG/DATE: 家弘/2026.01.30
UPD_DESC: 修正原先程式碼混用了兩套寄信邏輯
                啟用 eh.smtpEnabledSSL = true; (配合 Gmail)。
                補上 eh.SendMail(); (真的把信寄出去)
                移除或註解掉原本報錯的 _emailService 相關程式碼
*/
using KSIKernel_Core;
using KSIKernel_Core.Database;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading.Tasks;
using yumeisal.App_Libs;
using yumeisal.Services;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED02Controller : Controller
    {
        //
        // GET: /Demo/M/
        public ActionResult Index()
        {
            #region 檢查使用者使用程式的權限
            string l_viewName = "";
            if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
                return Redirect(l_viewName);
            #endregion
            #region 定義本程式使用到的[瀏覽按鍵](請將用不到按鍵mark起來)
            //Button加入User權限控管
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: true, delete: true, save: true, search: true, copy: true, expXls: true);
            UserPermissions.AddUserPri(Request, navBtns, HttpContext.Session);
            ViewBag.NavBtns = navBtns;
            #endregion
            #region 從選單帶過來本程式Title
            //若是由點選Menu執行的程式
            if (UserPermissions.IsFromMenu(Request, HttpContext.Session))
                ViewBag.Title2 = UserPermissions.userPri(HttpContext.Session).Prog_Na;
            #endregion
            var l_ctr = HttpContext.Request.RouteValues["controller"].ToString();
            //回應controller名稱相同的網頁，例MKCMNUMI.cshtml，附檔名.cshtml可以省略
            return View(l_ctr);
        }
    }

    public class apiPLAED02Controller : MasterApiController, IApiController.M
    {

        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private new IConfiguration _config;
        private IUrlHelper _urlHelper;
        private readonly EmailService _emailService;

        public apiPLAED02Controller(IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
        {
            this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
            this._actionContextAccessor = actionContextAccessor;
            this._config = config;
            this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
            this._emailService = new EmailService(config, factory);
        }

        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Searching += l_Master_Searching;
            return doInitResult();
        }
        
        [System.Web.Http.HttpPost]
        public IActionResult Insert([FromBody] DeltaMD a_dr)
        {
            Posting += l_Master_Posting;

            RefreshMasterData += l_Master_RefreshMasterData;
            return doPostResult(enStatus.Insert, a_dr);
        }

        [System.Web.Http.HttpPost]
        public IActionResult Delete([FromBody] DeltaMD a_dr)
        {
            return doPostResult(enStatus.Delete, a_dr);
        }

        [System.Web.Http.HttpPost]
        public IActionResult Edit([FromBody] DeltaMD a_dr)
        {
            Posting += l_Master_Posting;

            RefreshMasterData += l_Master_RefreshMasterData;
            return doPostResult(enStatus.Edit, a_dr);
        }

        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@" select M.* , CONVERT(varchar, AUDIT_RECIEVE_DATE, 111) AS AUDIT_RECIEVE_DATE1 , CONVERT(varchar, AUDIT_DATE, 111) AS AUDIT_DATE1" +
                ", V.VENDOR_NAME , V.VENDOR_CORP_NO , V.VENDOR_CONTACT , V.VENDOR_TEL , V.SHIP_ADDR , V.VENDOR_MAIL ,V.VENDOR_AUDIT_URL " +
                ", V.VENDOR_PIC , C.CODE_TXT AS ORIGIN_TYPE_2 , D.CODE_TXT AS AUDIT_STATUS_2 , V.VENDOR_NO ,V.VENDOR_ID , V.VENDOR_BUYER_NA , F.PASS_NO , V.INTRODUCTION " +
                " ,V.CORP_NO_URL ,V.VENDOR_PRINCIPAL_URL , V.MAIN_CROP ,V.TGAP_NO ,V.TGAP_URL , V.VENDOR_CITY,V.VENDOR_COUNTRY" +
                ",(SELECT STUFF((SELECT  ',' + C.CODE_TXT  FROM GM_SAL_VENDOR_KIND K  LEFT JOIN SYSCOMMI C ON C.COMM_NO = 'VENDOR_KIND'  WHERE 1 = 1 AND M.ORIGIN_ID = K.VENDOR_ID AND C.code_no = K.KIND_ID FOR XML PATH('')),1,1,'')) AS KIND1 " +
                ",(SELECT STUFF((SELECT  ',' + C.CODE_TXT FROM GM_SAL_VENDOR_TYPE K  LEFT JOIN SYSCOMMI C ON C.COMM_NO = 'VENDOR_TYPE'  WHERE 1 = 1 AND M.ORIGIN_ID = K.VENDOR_ID AND C.code_no = K.TYPE_ID  FOR XML PATH('')),1,1,'')) AS TYPE1 " +
               "from GM_PLA_AUDIT M " +
               "join GM_SAL_VENDOR V on V.VENDOR_ID = M.ORIGIN_ID " +
               "join SYSPASMI F on  M.ORIGIN_ID = F.VENDOR_ID " +
               "left join SYSCOMMI D on (D.comm_no = 'FLOWFLAG' and M.AUDIT_STATUS = D.code_no )" +
               "left join SYSCOMMI C on(C.comm_no = 'ORIGIN_TYPE' and C.code_no = M.ORIGIN_TYPE)" +
               "where 1=1 AND M.ORIGIN_TYPE='1' " +
               " order by M.AUDIT_ID");
            return new MasterClass()
            {
                tableName = "GM_PLA_AUDIT",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[] { "AUDIT_ID" },
                notNullField = new string[] { "AUDIT_ID", "ORIGIN_TYPE" },//不可空白欄位
                noEditButInsertField = new string[1] { "AUDIT_ID" },//不可編輯,但可新增欄位
                noEditField = new string[] { "VENDOR_CORP_NO", "ORIGIN_ID", "IS_ON" }, //不可編輯欄位 
                searchData = new SearchClass() { ORIGIN_NA = "", ORIGIN_TYPE = "" }//查詢條件預設值
            };
        }

        public class SearchClass : ISearchClass
        {
            public string ORIGIN_NA { get; set; }

            public string ORIGIN_TYPE { get; set; }
        }

        [System.Web.Http.HttpPost]
        public IActionResult Search([FromBody] SearchClass a_Search)
        {
            Searching += l_Master_Searching;
            return doSearchResult(a_Search);
        }

        void l_Master_Searching(object sender, SearchingEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            string l_SQL = "";
            // 公司名稱 自己定義NAME名稱
            if (!string.IsNullOrEmpty(l_Search.ORIGIN_NA))
            {
                l_SQL = l_SQL + " AND (IsNull( M.ORIGIN_NA,'') LIKE '%'+@ORIGIN_NA+'%')";
                e.ht.Add("@VENDOR_NAME", new StructureSQLParameter(l_Search.ORIGIN_NA, SqlDbType.NVarChar));
            }
            //公司類別 radio選單 ORIGIN_TYPE
            if (!string.IsNullOrEmpty(l_Search.ORIGIN_TYPE))
            {
                l_SQL = l_SQL + " AND (IsNull(M.ORIGIN_TYPE,'') = @ORIGIN_TYPE )";
                e.ht.Add("@ORIGIN_TYPE", new StructureSQLParameter(l_Search.ORIGIN_TYPE, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            string l_SQL = @" AND AUDIT_ID = @AUDIT_ID";
            e.ht.Add("@AUDIT_ID", new StructureSQLParameter(e.newRow["AUDIT_ID"].ToString(), SqlDbType.Int));
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1" + l_SQL);
        }
        private void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            DBController dbController = new DBController(); //呼叫資料庫
            Hashtable ht = new Hashtable();
            //Dictionary<string, object> l_searchData = e.oldRow;
            //l_searchData = e.oldRow;




            if (e.status == enStatus.Insert)
            {

            }
            else if (e.status == enStatus.Edit)
            {
              
            }
        }


        //審核功能
        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {
            Dictionary<string, object> l_searchData = a_delta.oldRow;
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
            Dictionary<string, object> result = new Dictionary<string, object>();

            string url = "";        //網頁連結
            string string1 = "";    //連結字串1
            string string2 = "";    //連結字串2
            string Area = "";       //區域
            string status = "";     //審核狀態
            string pass_no = "";

            // ★★★ 修正補上：讀取 WebConfig MailServer 參數 (解決找不到變數的錯誤) ★★★
            string smtpServer = _config.GetValue<string>("MailServerSettings:SmtpServer");
            string smptMailFrom = _config.GetValue<string>("MailServerSettings:SmtpMailFrom");
            bool smtpIsAuth = _config.GetValue<bool>("MailServerSettings:SmtpIsAuth");
            string smtpAuthUsername = _config.GetValue<string>("MailServerSettings:SmtpAuthUsername");
            SecureString smtpAuthPassword = getPwdSecurity(_config.GetValue<string>("MailServerSettings:SmtpAuthPassword"));

            //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
            //信件內容
            string emailHtml = EmailHtml();
            string sysName = Resources.PublicLangString.系統名稱;

            //狀態設定 00未審  90 通過   99 失敗

            // ==========================================
            // 情境 1: 單筆審核通過 (GetCheck)
            // ==========================================
            if (a_delta.name == "GetCheck")
            {
                //取得收信人信箱
                string sql = @" SELECT E_MAIL FROM SYSPASMI WHERE PASS_NO=@PASS_NO ";
                ht.Clear();
                ht.Add("@PASS_NO", new StructureSQLParameter(l_searchData["PASS_NO"], SqlDbType.NVarChar));
                string email = dbc.DbExecuteScalar_Str(sql, ht);

                /*2024.02.27 增加有無信箱判斷-NesH*/
                if (String.IsNullOrEmpty(email))
                {
                    result.Add("OK", "FALSE");
                    result.Add("MSG", "無法取得收信人信箱");
                    return new OkObjectResult(result);
                }

                //狀態設定 90審核通過
                pass_no = l_searchData["PASS_NO"].ToString();
                l_searchData["AUDIT_STATUS"] = "90";
                l_searchData["FLOWFLAG"] = "3";

                ht.Clear();
                ht.Add("@AUDIT_STATUS", new StructureSQLParameter(l_searchData["AUDIT_STATUS"], SqlDbType.NVarChar));
                ht.Add("@AUDIT_ID", new StructureSQLParameter(l_searchData["AUDIT_ID"], SqlDbType.Int));
                ht.Add("@AUDIT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), SqlDbType.DateTime));
                ht.Add("@FLOWFLAG", new StructureSQLParameter(l_searchData["FLOWFLAG"], SqlDbType.NVarChar));
                ht.Add("@VENDOR_ID", new StructureSQLParameter(l_searchData["VENDOR_ID"], SqlDbType.NVarChar));
                ht.Add("@ORIGIN_ID", new StructureSQLParameter(l_searchData["ORIGIN_ID"], SqlDbType.NVarChar));

                string Get_Check_Update = "UPDATE GM_PLA_AUDIT SET AUDIT_STATUS = @AUDIT_STATUS , AUDIT_DATE = @AUDIT_DATE WHERE 1=1 AND AUDIT_ID = @AUDIT_ID";
                string Get_Check_UpdateVendorFlag = "UPDATE SYSPASMI SET FLOWFLAG = @FLOWFLAG  WHERE 1=1 AND VENDOR_ID = @VENDOR_ID";
                string Get_Check_UpdateVendor = "UPDATE GM_SAL_VENDOR SET VENDOR_AUDIT_DATE = @AUDIT_DATE , VENDOR_AUDIT = @AUDIT_STATUS  WHERE 1=1 AND  VENDOR_ID = @ORIGIN_ID ";

                int Get_CheckUpdate = dbc.DbExecuteNonQuery(Get_Check_Update, ht);
                int Get_CheckUpdateVendorFlag = dbc.DbExecuteNonQuery(Get_Check_UpdateVendorFlag, ht);
                int Get_CheckUpdateVendor = dbc.DbExecuteNonQuery(Get_Check_UpdateVendor, ht);

                if (Get_CheckUpdate == 1)
                {
                    string1 = "Login";
                    string2 = "Login";
                    Area = "HOMEWEB";
                    status = "通過";
                }

                //組出連結路徑
                url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
                string subject = string.Format("玉美採購網 審核結果通知", sysName);
                string body = string.Format(emailHtml, pass_no, status, "https://yumeisal.ksi.com.tw", sysName);

                // ★★★ 改用 EmailHelper (SSL開啟) ★★★
                EmailHelper eh = new EmailHelper(smtpServer, "<" + email + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
                eh.smtpEnabledSSL = true;
                eh.smtpPort = 587;
                eh.attachments = new List<System.Net.Mail.Attachment>();
                eh.subject = subject;
                eh.body = body;

                try
                {
                    eh.SendMail();
                    result.Add("OK", "TRUE");
                    result.Add("MSG", "審核通過通知已發送");
                }
                catch (Exception ex)
                {
                    result.Add("OK", "FALSE");
                    result.Add("MSG", "寄信失敗: " + ex.Message);
                }
            }
            // ==========================================
            // 情境 2: 單筆審核失敗 (GetCheck123)
            // ==========================================
            else if (a_delta.name == "GetCheck123")
            {
                //取得收信人信箱
                string sql = @" SELECT E_MAIL FROM SYSPASMI WHERE PASS_NO=@PASS_NO ";
                ht.Clear();
                ht.Add("@PASS_NO", new StructureSQLParameter(l_searchData["PASS_NO"], SqlDbType.NVarChar));
                string email = dbc.DbExecuteScalar_Str(sql, ht);

                if (String.IsNullOrEmpty(email))
                {
                    result.Add("OK", "FALSE");
                    result.Add("MSG", "無法取得收信人信箱");
                    return new OkObjectResult(result);
                }

                pass_no = l_searchData["PASS_NO"].ToString();
                //狀態設定 99審核失敗
                l_searchData["AUDIT_STATUS"] = "99";
                l_searchData["FLOWFLAG"] = "3";

                ht.Clear();
                ht.Add("@AUDIT_STATUS", new StructureSQLParameter(l_searchData["AUDIT_STATUS"], SqlDbType.NVarChar));
                ht.Add("@AUDIT_ID", new StructureSQLParameter(l_searchData["AUDIT_ID"], SqlDbType.Int));
                ht.Add("@AUDIT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), SqlDbType.DateTime));
                ht.Add("@FLOWFLAG", new StructureSQLParameter(l_searchData["FLOWFLAG"], SqlDbType.NVarChar));
                ht.Add("@VENDOR_ID", new StructureSQLParameter(l_searchData["VENDOR_ID"], SqlDbType.NVarChar));
                ht.Add("@ORIGIN_ID", new StructureSQLParameter(l_searchData["ORIGIN_ID"], SqlDbType.NVarChar));

                string Get_Check_Update = "UPDATE GM_PLA_AUDIT SET AUDIT_STATUS = @AUDIT_STATUS , AUDIT_DATE = @AUDIT_DATE WHERE 1=1 AND AUDIT_ID = @AUDIT_ID";
                string Get_Check_UpdateVendorFlag = "UPDATE SYSPASMI SET FLOWFLAG = @FLOWFLAG  WHERE 1=1 AND VENDOR_ID = @VENDOR_ID";
                string Get_Check_UpdateVendor = "UPDATE GM_SAL_VENDOR SET VENDOR_AUDIT_DATE = @AUDIT_DATE , VENDOR_AUDIT = @AUDIT_STATUS  WHERE 1=1 AND  VENDOR_ID = @ORIGIN_ID ";

                int Get_CheckUpdate = dbc.DbExecuteNonQuery(Get_Check_Update, ht);
                int Get_CheckUpdateVendorFlag = dbc.DbExecuteNonQuery(Get_Check_UpdateVendorFlag, ht);
                int Get_CheckUpdateVendor = dbc.DbExecuteNonQuery(Get_Check_UpdateVendor, ht);

                if (Get_CheckUpdate == 1)
                {
                    string1 = "Login"; //controller
                    string2 = "Login";//action
                    status = "失敗";
                }

                string subject = string.Format("玉美採購網 審核結果通知", sysName);
                string body = string.Format(emailHtml, pass_no, status, "https://yumeisal.ksi.com.tw", sysName);

                // ★★★ 改用 EmailHelper (SSL開啟) ★★★
                EmailHelper eh = new EmailHelper(smtpServer, "<" + email + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
                eh.smtpEnabledSSL = true;
                eh.smtpPort = 587;
                eh.attachments = new List<System.Net.Mail.Attachment>();
                eh.subject = subject;
                eh.body = body;

                try
                {
                    eh.SendMail();
                    result.Add("OK", "TRUE");
                    result.Add("MSG", "審核失敗通知已發送");
                }
                catch (Exception ex)
                {
                    result.Add("OK", "FALSE");
                    result.Add("MSG", "寄信失敗: " + ex.Message);
                }
            }
            // ==========================================
            // 情境 3: 批次審核通過 (GetBatchCheck)
            // ==========================================
            else if (a_delta.name == "GetBatchCheck")
            {
                JArray datas = JArray.FromObject(l_searchData["Data"]); //批次資料匯入
                foreach (JObject row in datas)
                {
                    string strSql_Shop = "SELECT * FROM GM_PUR_SHOP WHERE SHOP_NO = @VENDOR_NO";
                    string strSql_Vendor = "SELECT * FROM GM_SAL_VENDOR WHERE VENDOR_NO = @VENDOR_NO AND VENDOR_ID<>@VENDOR_ID";
                    ht.Clear();
                    ht.Add("@VENDOR_NO", new StructureSQLParameter(row["VENDOR_NO"], SqlDbType.NVarChar));
                    ht.Add("@VENDOR_ID", new StructureSQLParameter(row["VENDOR_ID"], SqlDbType.NVarChar));
                    ht.Add("@VENDOR_NAME", new StructureSQLParameter(row["VENDOR_NAME"], SqlDbType.NVarChar));

                    if (row["VENDOR_NO"].ToString() == "")
                    {
                        l_searchData["NULL_VENDOR_NO"] = "NULL"; //空白的公司名稱
                        l_searchData["NULL_NAME"] = row["VENDOR_NAME"]; //空白的公司名稱
                        return new OkObjectResult(l_searchData);
                    }

                    string resultShop = dbc.DbExecuteScalar_Str(strSql_Shop, ht);
                    string resultVendor = dbc.DbExecuteScalar_Str(strSql_Vendor, ht);

                    if (resultVendor != null && resultVendor != "" || resultShop != null && resultShop != "")
                    {
                        l_searchData["VENDOR_NO_REPEAT"] = "REPEAT";
                        l_searchData["REPEAT_NAME"] = row["VENDOR_NAME"];
                        return new OkObjectResult(l_searchData);
                    }

                    pass_no = row["PASS_NO"].ToString();

                    //取得收信人信箱
                    string sql = @" SELECT E_MAIL FROM SYSPASMI WHERE PASS_NO=@PASS_NO ";
                    ht.Clear();
                    ht.Add("@PASS_NO", new StructureSQLParameter(row["PASS_NO"], SqlDbType.NVarChar));
                    string email = dbc.DbExecuteScalar_Str(sql, ht);

                    //狀態設定 90審核成功
                    row["AUDIT_STATUS"] = "90";
                    row["FLOWFLAG"] = "3";

                    ht.Clear();
                    ht.Add("@AUDIT_STATUS", new StructureSQLParameter(row["AUDIT_STATUS"], SqlDbType.NVarChar));
                    ht.Add("@AUDIT_ID", new StructureSQLParameter(row["AUDIT_ID"], SqlDbType.Int));
                    ht.Add("@AUDIT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), SqlDbType.DateTime));
                    ht.Add("@FLOWFLAG", new StructureSQLParameter(row["FLOWFLAG"], SqlDbType.NVarChar));
                    ht.Add("@VENDOR_ID", new StructureSQLParameter(row["VENDOR_ID"], SqlDbType.NVarChar));
                    ht.Add("@ORIGIN_ID", new StructureSQLParameter(row["ORIGIN_ID"], SqlDbType.NVarChar));
                    ht.Add("@VENDOR_NO", new StructureSQLParameter(row["VENDOR_NO"], SqlDbType.NVarChar));

                    string Get_Check_Update = "UPDATE GM_PLA_AUDIT SET AUDIT_STATUS = @AUDIT_STATUS , AUDIT_DATE = @AUDIT_DATE WHERE 1=1 AND AUDIT_ID = @AUDIT_ID";
                    string Get_Check_UpdateVendorFlag = "UPDATE SYSPASMI SET FLOWFLAG = @FLOWFLAG  WHERE 1=1 AND VENDOR_ID = @VENDOR_ID";
                    string Get_Check_UpdateVendor = "UPDATE GM_SAL_VENDOR SET VENDOR_AUDIT_DATE = @AUDIT_DATE , VENDOR_AUDIT = @AUDIT_STATUS , VENDOR_NO = @VENDOR_NO WHERE 1=1 AND  VENDOR_ID = @ORIGIN_ID ";

                    int Get_CheckUpdate = dbc.DbExecuteNonQuery(Get_Check_Update, ht);
                    int Get_CheckUpdateVendorFlag = dbc.DbExecuteNonQuery(Get_Check_UpdateVendorFlag, ht);
                    int Get_CheckUpdateVendor = dbc.DbExecuteNonQuery(Get_Check_UpdateVendor, ht);

                    if (Get_CheckUpdate == 1)
                    {
                        string1 = "Login"; //controller
                        string2 = "Login";//action
                        status = "通過";
                    }

                    string body = string.Format(emailHtml, pass_no, status, url, sysName);
                    string subject = string.Format("[{0}] 審核結果通知", sysName);

                    // ★★★ 改用 EmailHelper (SSL開啟 + 批次延遲) ★★★
                    EmailHelper eh = new EmailHelper(smtpServer, "<" + email + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
                    eh.smtpEnabledSSL = true;
                    eh.smtpPort = 587;
                    eh.attachments = new List<System.Net.Mail.Attachment>();
                    eh.subject = subject;
                    eh.body = body;

                    try
                    {
                        eh.SendMail();
                        // ★★★ 批次防擋信：延遲 1.5 秒 ★★★
                        System.Threading.Thread.Sleep(1500);

                        result.Add("OK", "TRUE");
                        result.Add("MSG", "批次審核通知已發送");
                    }
                    catch (Exception ex)
                    {
                        result.Add("OK", "FALSE");
                        result.Add("MSG", "寄信失敗: " + ex.Message);
                    }
                }
                l_searchData["AUDIT_STATUSBATCH"] = "90";
            }
            // ==========================================
            // 情境 4: 批次審核失敗 (GetBatchFail)
            // ==========================================
            else if (a_delta.name == "GetBatchFail")
            {
                JArray datas = (JArray)l_searchData["Data"]; //批次資料匯入
                string Get_Check_UpdateVendor = "";
                foreach (JObject row in datas)
                {
                    if (row["VENDOR_NO"].ToString() != "")
                    {
                        string strSql_Shop = "SELECT * FROM GM_PUR_SHOP WHERE SHOP_NO = @VENDOR_NO";
                        string strSql_Vendor = "SELECT * FROM GM_SAL_VENDOR WHERE VENDOR_NO = @VENDOR_NO AND VENDOR_ID<>@VENDOR_ID";
                        ht.Clear();
                        ht.Add("@VENDOR_NO", new StructureSQLParameter(row["VENDOR_NO"], SqlDbType.NVarChar));
                        ht.Add("@VENDOR_ID", new StructureSQLParameter(row["VENDOR_ID"], SqlDbType.NVarChar));
                        ht.Add("@VENDOR_NAME", new StructureSQLParameter(row["VENDOR_NAME"], SqlDbType.NVarChar));

                        string resultShop = dbc.DbExecuteScalar_Str(strSql_Shop, ht);
                        string resultVendor = dbc.DbExecuteScalar_Str(strSql_Vendor, ht);

                        if (resultVendor != null && resultVendor != "" || resultShop != null && resultShop != "")
                        {
                            l_searchData["REPEAT_NAME"] = row["VENDOR_NAME"];
                            l_searchData["VENDOR_NO_REPEAT"] = "REPEAT";
                            return new OkObjectResult(l_searchData);
                        }
                        else
                        {
                            Get_Check_UpdateVendor = "UPDATE GM_SAL_VENDOR SET VENDOR_AUDIT_DATE = @AUDIT_DATE , VENDOR_AUDIT = @AUDIT_STATUS , VENDOR_NO =@VENDOR_NO WHERE 1=1 AND  VENDOR_ID = @ORIGIN_ID ";
                        }
                    }
                    else
                    {
                        Get_Check_UpdateVendor = "UPDATE GM_SAL_VENDOR SET VENDOR_AUDIT_DATE = @AUDIT_DATE , VENDOR_AUDIT = @AUDIT_STATUS WHERE 1=1 AND  VENDOR_ID = @ORIGIN_ID ";
                    }

                    string Get_Check_Update = "UPDATE GM_PLA_AUDIT SET AUDIT_STATUS = @AUDIT_STATUS , AUDIT_DATE = @AUDIT_DATE WHERE 1=1 AND AUDIT_ID = @AUDIT_ID";
                    string Get_Check_UpdateVendorFlag = "UPDATE SYSPASMI SET FLOWFLAG = @FLOWFLAG  WHERE 1=1 AND VENDOR_ID = @VENDOR_ID";

                    //狀態設定 99審核失敗
                    row["AUDIT_STATUS"] = "99";
                    row["FLOWFLAG"] = "3";

                    ht.Clear();
                    ht.Add("@AUDIT_STATUS", new StructureSQLParameter(row["AUDIT_STATUS"], SqlDbType.NVarChar));
                    ht.Add("@AUDIT_ID", new StructureSQLParameter(row["AUDIT_ID"], SqlDbType.Int));
                    ht.Add("@AUDIT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), SqlDbType.DateTime));
                    ht.Add("@FLOWFLAG", new StructureSQLParameter(row["FLOWFLAG"], SqlDbType.NVarChar));
                    ht.Add("@VENDOR_ID", new StructureSQLParameter(row["VENDOR_ID"], SqlDbType.NVarChar));
                    ht.Add("@ORIGIN_ID", new StructureSQLParameter(row["ORIGIN_ID"], SqlDbType.NVarChar));
                    if (row["VENDOR_NO"].ToString() != "")
                    {
                        ht.Add("@VENDOR_NO", new StructureSQLParameter(row["VENDOR_NO"], SqlDbType.NVarChar));
                    }

                    int Get_CheckUpdate = dbc.DbExecuteNonQuery(Get_Check_Update, ht);
                    int Get_CheckUpdateVendorFlag = dbc.DbExecuteNonQuery(Get_Check_UpdateVendorFlag, ht);
                    int Get_CheckUpdateVendor = dbc.DbExecuteNonQuery(Get_Check_UpdateVendor, ht);

                    pass_no = row["PASS_NO"].ToString();

                    //取得收信人信箱
                    string sql = @" SELECT E_MAIL FROM SYSPASMI WHERE PASS_NO=@PASS_NO ";
                    ht.Clear();
                    ht.Add("@PASS_NO", new StructureSQLParameter(row["PASS_NO"], SqlDbType.NVarChar));
                    string email = dbc.DbExecuteScalar_Str(sql, ht);

                    if (Get_CheckUpdate == 1)
                    {
                        string1 = "Login"; //controller
                        string2 = "Login";//action
                        status = "失敗";
                    }

                    string body = string.Format(emailHtml, pass_no, status, url, sysName);
                    string subject = string.Format("[{0}] 審核結果通知", sysName);

                    // ★★★ 改用 EmailHelper (SSL開啟 + 批次延遲) ★★★
                    EmailHelper eh = new EmailHelper(smtpServer, "<" + email + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
                    eh.smtpEnabledSSL = true;
                    eh.smtpPort = 587;
                    eh.attachments = new List<System.Net.Mail.Attachment>();
                    eh.subject = subject;
                    eh.body = body;

                    try
                    {
                        eh.SendMail();
                        // ★★★ 批次防擋信：延遲 1.5 秒 ★★★
                        System.Threading.Thread.Sleep(1500);

                        result.Add("OK", "TRUE");
                        result.Add("MSG", "批次審核失敗通知已發送");
                    }
                    catch (Exception ex)
                    {
                        result.Add("OK", "FALSE");
                        result.Add("MSG", "寄信失敗: " + ex.Message);
                    }
                }
                l_searchData["AUDIT_STATUSBATCH"] = "99";
            }

            return new OkObjectResult(l_searchData);
        }

        #region 信箱
        public string EmailHtml()
        {
            string html = @"
<html>
<head>
  <meta charset=""utf - 8"">
  </head>
  <style>
  body{{
    font - family:微軟正黑體;
    }}
.e_content{{
    margin: 0 auto;
    padding: 0;
    overflow - x: auto;
    max - width: 612px;
    border: solid 1px #bbb;
    box-shadow:4px 4px 3px rgba(20 %,20 %,40 %,0.5);
    }}
.e_content td{{
    padding: 20px;
    }}
.e_content a{{
    background - color:red;
    text - decoration: none;
    color: #000000;
    font - size: 16px;
    font - weight: bold;
    display: block;
    text - align: center;
    padding: 20px;
    }}
.e_content.light{{
    background - color:#efefee;
    }}
</style>
<body>
   <table class=""e_content"">
    <tr><td colspan = ""2""> 會員 {0} 您好：</td></tr>
    <tr><td colspan = ""2""> 您的審核結果 : 審核{1}</td></tr>   
    <tr class=""color""><td><a href = ""{2}""> {2} </a></td></tr>
    <tr><td><h5> 請由此連結登入<h5></td></tr>
    <tr><td> {3} </td></tr>
  <table>
</body>
</html>";
            return html;
        }
        #endregion
        #region 密碼轉置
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
        #endregion

    }
}
