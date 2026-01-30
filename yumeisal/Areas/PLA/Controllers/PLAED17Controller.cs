
/* 
  程式名稱: 訂單出貨
  系統代號: PLAED17
  作    者: 廖才智
  日    期: 2022/10/20
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
 UPDATE PG/DATE: 家弘/2026.02.06
    UPD_DESC: 新增欄位(____籃/____板) ，並修改出貨單匯出Excel格式
    Gmail 改版後強制要求加密連線 (SSL)，但舊程式碼設定為 false 導致連線被拒絕。
---------   ---------  -------------------------
*/

using KSIKernel_Core;
using KSIKernel_Core.Database;
using KSIKernel_Core.Report;
using yumeisal.App_Libs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using System.Security;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using static yumeisal.Areas.PLA.Controllers.PLAED16Controller;
using System.IO;
using OfficeOpenXml;
using System.Data.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.VisualBasic.FileIO;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED17Controller : Controller
    {
        //
        // GET: /PLA/PLAED15/
        public ActionResult Index()
        {
            #region 檢查使用者使用程式的權限
            string l_viewName = "";
            if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
                return Redirect(l_viewName);
            #endregion
            #region 定義本程式使用到的[瀏覽按鍵](請將用不到按鍵mark起來)
            //Button加入User權限控管
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: false, delete: false, save: false, search: true, copy: false, print: false, expXls: false, expDetailXls: false, xls: false);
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
        public class ORDER_PRODUCT
        {
            public int PRODUCT_ID { get; set; }
            public string PRODUCT_NAME { get; set; }
            public decimal QTY { get; set; }
            public int PRICE { get; set; }
            public int AMT { get; set; }
            public string PRE_SHIP_DATE { get; set; }
        }
        public class ORDER_BUYER
        {
            public string BUYER_NAME { get; set; }
            public string PRODUCT_NAME { get; set; }
            public decimal QTY { get; set; }
            public int PRICE { get; set; }
            public int AMT { get; set; }
            public string PRE_SHIP_DATE { get; set; }
        }
        public class REPORT_INFO
        {
            public string PASS_NO { get; set; }
            public string PASS_NA { get; set; }
            public int VENDOR_ID { get; set; }
        }
        public class SHIP_DATA
        {
            public int SHIP_ID { get; set; }
            public int SHIP_DETAIL_ID { get; set; }
            public string PRODUCT_NAME { get; set; }
            public string e_mail { get; set; }
            public int TNAMT { get; set; }
            public int TAMT { get; set; }
            public int FREIGHT { get; set; }
        }

        public class ORDER_DELIVERY
        {
            public int ORDER_NO { get; set; }
            public string TRACK_NO { get; set; }
        }
        public class LINE_DATA
        {
            public int PASS_NO { get; set; }
            public string SHOP_NAME { get; set; }
        }

        public class ORDER_DATA
        {
            public int ORDER_DETAIL_ID { get; set; }
            public DateTime PRE_SHIP_DATE { get; set; }
            public DateTime SHIP_DATE { get; set; }
            public int PRODUCT_ID { get; set; }
            public decimal QTY { get; set; }
            public decimal QTY_NEW { get; set; }
            public int PRICE { get; set; }
            public int NAMT { get; set; }
            public int TAX { get; set; }
            public int AMT { get; set; }
        }
    }

    public class apiPLAED17Controller : MasterApiController, IApiController.MD
    {
        #region UrlHelper
        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;
        #endregion
        public apiPLAED17Controller(IWebHostEnvironment webHostEnvironment, IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
        {
            this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
            this._actionContextAccessor = actionContextAccessor;
            this._config = config;
            this._webHostEnvironment = webHostEnvironment;
            this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
        }

        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Initialing += l_Master_Initialing; //加入下拉元件在init
            Searching += l_Master_Searching;
            return doInitResult();
        }
        void l_Master_Initialing(object sender, EventArgs e)
        {
            addOpData("ORDER_STATUS_LIST", "    SELECT code_no AS [KEY],code_txt AS [DESC] FROM SYSCOMMI  WHERE comm_no = 'ORDER_STATUS' UNION (SELECT '' AS [KEY], '請選擇' AS [DESC]) ");
            addOpData("DELIVERY_GROUP_LIST", @"SELECT DELIVERY_GROUP_ID AS [KEY], DELIVERY_GROUP_NAME AS [DESC] FROM GM_BAS_DELIVERY_GROUP WHERE ISNULL(DEL_CD,0) <> 1 UNION (SELECT 0 AS [KEY], '請選擇' AS [DESC] )");
            addOpData("DELIVERY_TYPE_LIST", @"  SELECT CODE_NO AS [KEY], CODE_TXT AS [DESC] FROM SYSCOMMI WHERE COMM_NO = 'SHIP_KIND' UNION (SELECT '' AS [KEY], '請選擇' AS [DESC])");
            addOpData("DELIVERY_SHIP_KIND_LIST", @"SELECT code_no AS [KEY], code_txt AS [DESC] FROM SYSCOMMI S WHERE S.comm_no = 'SHIP_KIND'");
        }
        [System.Web.Http.HttpPost]
        public IActionResult Insert([FromBody] DeltaMD a_dr)
        {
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
            RefreshMasterData += l_Master_RefreshMasterData;
            Posting += l_Master_Posting;
            return doPostResult(enStatus.Edit, a_dr);
        }
        void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            Dictionary<string, object> l_Data_O = e.oldRow; //主檔舊資料
            Dictionary<string, object> l_Data_N = e.newRow; //主檔新資料
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
            if (e.status == enStatus.Edit)
            {
                string NEW_ROW_STATUS = l_Data_N["STATUS"].ToString();
                if (NEW_ROW_STATUS == "00")
                {
                    var OLD_DATE = l_Data_O["SHIP_DATE"] != null ? l_Data_O["SHIP_DATE"].ToString() : "";
                    var NEW_DATE = l_Data_N["SHIP_DATE"].ToString();
                    var MSG = "";
                    //var CHANGE_SHIP_DATE = false;
                    //var CHANGE_PRODUCT_QTY = false;
                    if (OLD_DATE != NEW_DATE)
                    {
                        //CHANGE_SHIP_DATE = true;
                        MSG += "出貨日更改為" + NEW_DATE + "\n";
                    }
                    for (var i = 0; i < e.details[0].rows.Length; i++)
                    {
                        var ORIGIN_QTY = e.details[0].rows[i].oldRow["QTY_NEW"] == null ? e.details[0].rows[i].oldRow["QTY"] : e.details[0].rows[i].oldRow["QTY_NEW"];
                        if (e.details[0].rows[i].newRow["QTY_NEW"] != ORIGIN_QTY)
                        {
                            //CHANGE_PRODUCT_QTY = true;
                            var PRODUCT_ID = e.details[0].rows[i].newRow["PRODUCT_ID"];
                            MSG += "產品編號：" + PRODUCT_ID + "購買數量變更為" + e.details[0].rows[i].newRow["QTY_NEW"] + "\n";
                        }

                    }
                    if (MSG != "")
                    {
                        l_Data_N["STATUS"] = "01";
                        var ORDER_ID = l_Data_N["ORDER_ID"].ToString();

                        string url = "";        //網頁連結
                        string string1 = "";    //連結字串1
                        string string2 = "";    //連結字串2
                        string Area = "";       //區域
                        string status = "";     //審核狀態
                                                //string vendor_memo = ""; //審核狀態
                        string pass_no = "";

                        //讀取WebConfig MailServer參數
                        string smtpServer = _config.GetValue<string>("MailServerSettings:SmtpServer");
                        string smptMailFrom = _config.GetValue<string>("MailServerSettings:SmtpMailFrom");
                        bool smtpIsAuth = _config.GetValue<bool>("MailServerSettings:SmtpIsAuth");
                        string smtpAuthUsername = _config.GetValue<string>("MailServerSettings:SmtpAuthUsername");

                        SecureString smtpAuthPassword = getPwdSecurity(_config.GetValue<string>("MailServerSettings:SmtpAuthPassword"));
                        //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                        //確認訂單信件
                        string emailHtml = EmailHtml();
                        //訂單狀態信件(出貨、完成)
                        string emailHtml2 = EmailHtml_OrderStatus();

                        string sysName = Resources.PublicLangString.系統名稱;
                        string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
						   JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
						   where m.ORDER_ID= @ORDER_ID";

                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        var EMAIL = dbc.FillToList<SHIP_DATA>(email_sql, ht);

                        #region 寄信

                        //發送email
                        EmailHelper eh = new EmailHelper(smtpServer, "<" + EMAIL[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
                        eh.smtpEnabledSSL = false;
                        eh.smtpPort = 587;
                        eh.attachments = new List<System.Net.Mail.Attachment> { };
                        if (MSG != "")
                        {
                            string1 = "Login";
                            string2 = "Login";
                            Area = "HOMEWEB";
                            status = "成立訂單";
                        }
                        pass_no = l_Data_N["BUYER_NAME"].ToString();
                        //組出連結路徑
                        //var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
                        url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
                        // {0} 會員帳號 {1} 訂單編號 {2} 審核狀態 {3} 網頁連結 {4} 系統名稱
                        eh.body = string.Format(emailHtml, pass_no, ORDER_ID, status, MSG, "https://yumeisal.ksi.com.tw", sysName);
                        eh.subject = string.Format("[{0}] 訂單結果通知", sysName);

                        #endregion

                        //LineNotify
                        string sql_passNo = @"
                        SELECT S.pass_no,P.SHOP_NAME FROM GM_PUR_ORDER_HEAD M
                        JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
                        string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                                          "您的訂單編號為：" + ORDER_ID + "的訂單資料\n" +
                                          MSG;
                        try
                        {
                            /*2024.02.27 增加有無信箱判斷-NesH*/
                            if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                            {
                                eh.SendMail();//寄送 Email (測試無法寄送)
                            }
                            ////var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
                        }
                        catch (Exception ex)
                        {
                        }

                    }
                }

            }
        }
        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"
                SELECT DISTINCT D.code_txt AS COUPON_KIND_NAME,D.COUPON_DISCOUNT,D.COUPON_MEMO,(CASE O.IS_SPECIAL WHEN '1' THEN '是' ELSE '否' END ) AS IS_SPECIAL,H.PAYMENT_USE,H.MYPAY_RTNCODE,
                S.PASS_NA  + (CASE ISNULL(S1.SHOP_BRANCH,'') WHEN '' THEN '' ELSE '(' +  S1.SHOP_BRANCH +')' END) AS SHOP_NAME,C2.code_txt AS ORDER_STATUS,
                CONVERT(varchar, H.SHIP_DATE, 111) AS SHIP_DATE , CONVERT(varchar, H.ORDER_DATE, 111) AS ORDER_DATE2,H.ORDER_DATE,
                H.ORDER_ID,H.ORDER_NO,H.VENDOR_ID,H.SHOP_ID,H.BUYER_COPR_NO,H.BUYER_NAME,H.TAMT,H.TAX_RATE,H.TAX_TYPE,H.TNAMT,H.FREIGHT,H.MEMO,H.STATUS,
				H.PAYMENT_METHOD,H.RECEIV_ADDR,H.RECEIV_CITY,H.RECEIV_COUNTRY,H.RECEIV_EMAIL,
				ISNULL(S1.SHOP_BNAME,'') + '-' +H.RECEIV_NAME RECEIV_NAME1,H.RECEIV_NAME,H.RECEIV_TEL,H.SHIP_ADDR,H.SHIP_CITY,H.SHIP_COUNTRY,H.PRE_SHIP_DATE,H.SHIP_EMAIL,H.SHIP_ID,H.SHIP_KIND,
				H.SHIP_NAME,H.SHIP_TEL,H.SHIP_TYPE,H.STATUS_DATE,H.TRACK_NO,H.TRADE_NO,
				H.TTAX,H.ACCEPTANCE_MEMO,H.CHECKED,H.CRT_DATE,H.CRT_NO,H.UPD_DATE,H.UPD_NO,H.DELIVERY_GROUP_ID,G.DELIVERY_GROUP_NAME,ISNULL(S1.SHOP_BNAME,'')SHOP_BNAME
                FROM GM_PUR_ORDER_HEAD H
                LEFT JOIN (
                SELECT M.ORDER_ID,P.IS_SPECIAL FROM GM_PUR_ORDER_DETAIL M 
                LEFT JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = M.PRODUCT_ID
                WHERE P.IS_SPECIAL = 1
                ) O ON O.ORDER_ID = H.ORDER_ID
				LEFT JOIN GM_BAS_DELIVERY_GROUP G ON G.DELIVERY_GROUP_ID = H.DELIVERY_GROUP_ID
                LEFT JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
                LEFT JOIN SYSCOMMI C2 ON C2.comm_no = 'ORDER_STATUS' AND C2.code_no = H.STATUS
                JOIN GM_PUR_SHOP S1 ON S1.SHOP_ID = H.SHOP_ID 
 LEFT JOIN (
SELECT C3.code_txt,D.COUPON_DISCOUNT,D.ORDER_HEAD_ID,H.MEMO AS COUPON_MEMO
FROM GM_SAL_COUPON_D D 
JOIN GM_SAL_COUPON H ON H.COUPON_ID = D.COUPON_ID
JOIN SYSCOMMI C3 ON C3.COMM_NO = 'COUPON_KIND' AND C3.code_no = D.COUPON_KIND AND D.COUPON_KIND !='01')
D ON D.ORDER_HEAD_ID = H.ORDER_ID
                WHERE 1=1 
                AND H.STATUS IN ('10','11')
                ORDER BY H.ORDER_ID
            ");
            return new MasterClass()
            {
                tableName = "GM_PUR_ORDER_HEAD",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[] { "ORDER_ID" },
                notNullField = new string[] { },//不可空白欄位
                noEditButInsertField = new string[0] { },//不可編輯,但可新增欄位
                noEditField = new string[] { }, //不可編輯欄位 
                searchData = new SearchClass() { SHIP_DATE_B = DateTime.Now.ToString("yyyy/MM/dd") }//查詢條件預設值
            };
        }

        public class SearchClass : ISearchClass
        {
            public string STATUS { get; set; }
            public string FILE_NAME { get; set; }
            public string ORDER_NO { get; set; }
            public string TRACK_NO { get; set; }
            public string SHOP_NAME { get; set; }
            public string ORDER_DATE { get; set; }
            public string SHIP_DATE_B { get; set; }
            public string SHIP_DATE_E { get; set; }
            public int DELIVERY_ID { get; set; }
            public string DELIVERY_SHIP_KIND { get; set; }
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
            //訂單狀態
            if (!string.IsNullOrEmpty(l_Search.STATUS))
            {
                l_SQL = l_SQL + "  AND (IsNull(H.STATUS,'') = @STATUS) ";
                e.ht.Add("@STATUS", new StructureSQLParameter(l_Search.STATUS, SqlDbType.NVarChar));
            }
            //訂單編號
            if (!string.IsNullOrEmpty(l_Search.ORDER_NO))
            {
                l_SQL = l_SQL + "   AND (IsNull(H.ORDER_NO,'') like '%' + @ORDER_NO + '%') ";
                e.ht.Add("@ORDER_NO", new StructureSQLParameter(l_Search.ORDER_NO, SqlDbType.NVarChar));
            }
            //託運單號
            if (!string.IsNullOrEmpty(l_Search.TRACK_NO))
            {
                l_SQL = l_SQL + "  AND (IsNull(H.TRACK_NO,'') = @TRACK_NO) ";
                e.ht.Add("@TRACK_NO", new StructureSQLParameter(l_Search.TRACK_NO, SqlDbType.NVarChar));
            }
            //商家名稱
            if (!string.IsNullOrEmpty(l_Search.SHOP_NAME))
            {
                l_SQL = l_SQL + "  AND (ISNULL(S1.SHOP_BNAME,'') + '-' +H.RECEIV_NAME like '%' + @SHOP_NAME + '%')";

                e.ht.Add("@SHOP_NAME", new StructureSQLParameter(l_Search.SHOP_NAME, SqlDbType.NVarChar));
            }
            //訂單日
            if (!string.IsNullOrEmpty(l_Search.ORDER_DATE))
            {
                l_SQL = l_SQL + "  AND(IsNull(H.ORDER_DATE,'') = @ORDER_DATE)";
                e.ht.Add("@ORDER_DATE", new StructureSQLParameter(l_Search.ORDER_DATE, SqlDbType.DateTime));
            }
            //出貨日
            if (!string.IsNullOrEmpty(l_Search.SHIP_DATE_B) || !string.IsNullOrEmpty(l_Search.SHIP_DATE_E))
            {
                if (!string.IsNullOrEmpty(l_Search.SHIP_DATE_B) && !string.IsNullOrEmpty(l_Search.SHIP_DATE_E))
                {
                    l_SQL = l_SQL + "  AND(IsNull(H.SHIP_DATE,'') >= @SHIP_DATE_B) AND (IsNull(H.SHIP_DATE,'') <= @SHIP_DATE_E)";
                    e.ht.Add("@SHIP_DATE_B", new StructureSQLParameter(l_Search.SHIP_DATE_B, SqlDbType.DateTime));
                    e.ht.Add("@SHIP_DATE_E", new StructureSQLParameter(l_Search.SHIP_DATE_E, SqlDbType.DateTime));
                }
                else
                {
                    if (!string.IsNullOrEmpty(l_Search.SHIP_DATE_B))
                    {
                        l_SQL = l_SQL + "  AND(IsNull(H.SHIP_DATE,'') = @SHIP_DATE_B)";
                        e.ht.Add("@SHIP_DATE_B", new StructureSQLParameter(l_Search.SHIP_DATE_B, SqlDbType.DateTime));
                    }
                    else if (!string.IsNullOrEmpty(l_Search.SHIP_DATE_E))
                    {
                        l_SQL = l_SQL + "  AND(IsNull(H.SHIP_DATE,'') = @SHIP_DATE_E)";
                        e.ht.Add("@SHIP_DATE_E", new StructureSQLParameter(l_Search.SHIP_DATE_E, SqlDbType.DateTime));
                    }
                }
            }
            //配送方式
            if (l_Search.DELIVERY_ID > 0)
            {
                l_SQL = l_SQL + "  AND(IsNull(H.DELIVERY_GROUP_ID,'') = @DELIVERY_ID)";
                e.ht.Add("@DELIVERY_ID", new StructureSQLParameter(l_Search.DELIVERY_ID, SqlDbType.Int));
            }
            //出貨類型
            if (!string.IsNullOrEmpty(l_Search.DELIVERY_SHIP_KIND))
            {
                l_SQL = l_SQL + "  AND(IsNull(G.DELIVERY_SHIP_KIND,'') = @DELIVERY_SHIP_KIND)";
                e.ht.Add("@DELIVERY_SHIP_KIND", new StructureSQLParameter(l_Search.DELIVERY_SHIP_KIND, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1 ", "1=1 " + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            //string l_SQL = @" AND M.ID = @ID ";
            //e.ht.Add("@ID", new StructureSQLParameter(e.newRow["ID"].ToString(), SqlDbType.Int));
            //e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        public DetailClass[] getDetails()
        {
            //訂單明細
            String l_SQL_D1 = @"SELECT H.*,HD.*,P.PRODUCT_NAME
                                FROM GM_PUR_ORDER_DETAIL HD
								JOIN GM_PUR_ORDER_HEAD H ON HD.ORDER_ID = H.ORDER_ID
                                LEFT JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
                                JOIN SYSCOMMI C2 ON C2.comm_no = 'ORDER_STATUS' AND C2.code_no = H.STATUS
								JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = HD.PRODUCT_ID
                                WHERE 1=1 AND H.ORDER_ID = @ORDER_ID
                                ORDER BY HD.ORDER_DETAIL_ID";
            //出貨單明細
            String l_SQL_D2 = @"SELECT D.*,M.*,P.*
                                FROM GM_SAL_SHIP_HEAD M
                                JOIN GM_SAL_SHIP_DETAIL D ON D.SHIP_ID = M.SHIP_ID
                                JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = D.PRODUCT_ID
                                WHERE M.ORDER_ID = @ORDER_ID AND ISNULL(M.STATUS,'') != '99' 
                                ORDER BY D.ORDER_DETAIL_ID";
            //回傳Detail Object
            return new DetailClass[2]
            {
					//訂單明細
					new DetailClass()
                    {
                        tableName = "GM_PUR_ORDER_DETAIL",
                        sQL = l_SQL_D1.ToString(),
                        keyField = new string[1] { "ORDER_DETAIL_ID"},
                        linkKey_M = new string[1] {"ORDER_ID" },
                        linkKey = new string[1] { "ORDER_ID" },
                        notNullField = new string[0] {},//不可空白欄位
						noEditButInsertField = new string[0] {},//不可編輯,但可新增欄位
						noEditField = new string[0] {   },//不可編輯欄位
						noCopyField = new string[0] { },//不可複製欄位
						rptNa = "明細",
                    },
                    //出貨單明細
					new DetailClass()
                    {
                        tableName = "GM_SAL_SHIP_HEAD",
                        sQL = l_SQL_D2.ToString(),
                        keyField = new string[1] { "ORDER_ID"},
                        linkKey_M = new string[1] {"ORDER_ID" },
                        linkKey = new string[1] { "ORDER_ID" },
                        notNullField = new string[0] {},//不可空白欄位
						noEditButInsertField = new string[0] {},//不可編輯,但可新增欄位
						noEditField = new string[0] {   },//不可編輯欄位
						noCopyField = new string[0] { },//不可複製欄位
						rptNa = "明細2",
                    }
            };
        }

        [System.Web.Http.HttpPost]
        public IActionResult Detail([FromBody] DeltaMD a_dr)
        {
            return doGetDetailResult(a_dr);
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
            //string vendor_memo = ""; //審核狀態
            string pass_no = "";

            //讀取WebConfig MailServer參數
            string smtpServer = _config.GetValue<string>("MailServerSettings:SmtpServer");
            string smptMailFrom = _config.GetValue<string>("MailServerSettings:SmtpMailFrom");
            bool smtpIsAuth = _config.GetValue<bool>("MailServerSettings:SmtpIsAuth");
            string smtpAuthUsername = _config.GetValue<string>("MailServerSettings:SmtpAuthUsername");

            SecureString smtpAuthPassword = getPwdSecurity(_config.GetValue<string>("MailServerSettings:SmtpAuthPassword"));
            //////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
            //確認訂單信件
            string emailHtml = EmailHtml();
            //訂單狀態信件(出貨、完成)
            string emailHtml2 = EmailHtml_OrderStatus();

            string sysName = Resources.PublicLangString.系統名稱;

            ////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
            ////取得收信人信箱
            //string sql = @" SELECT E_MAIL FROM SYSPASMI WHERE PASS_NO=@PASS_NO ";
            //ht.Clear();
            //ht.Add("@PASS_NO", new StructureSQLParameter(l_searchData["PASS_NO"], SqlDbType.NVarChar));
            //string email = dbc.DbExecuteScalar_Str(sql, ht);

            ////發送email
            //EmailHelper eh = new EmailHelper(smtpServer, "<" + email + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
            //eh.smtpEnabledSSL = false;
            //eh.smtpPort = 587;
            //eh.attachments = new List<System.Net.Mail.Attachment> { };

            //狀態設定 00未審  90 通過   99 失敗

            if (a_delta.name == "OrderCheck")
            {
                //string email = l_searchData["EMAIL"].ToString();
                string orderID = l_searchData["ORDER_ID"].ToString();
                string date = Convert.ToDateTime(l_searchData["SHIP_DATE"].ToString()).ToString("yyyy-MM-dd");
                bool ship_date_change = (bool)l_searchData["SHIP_DATE_STATUS"];
                JArray datas = JArray.FromObject(l_searchData["DATA"]); //資料

                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));

                string UPDATE_ORDER_STATUS = "UPDATE GM_PUR_ORDER_HEAD SET STATUS = 10 , PRE_SHIP_DATE = GETDATE() WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_ORDER_STATUS, ht);

                string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
						   JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
						   where m.ORDER_ID= @ORDER_ID";

                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                var SHIP_DATA = dbc.FillToList<SHIP_DATA>(email_sql, ht);
                string MSG = "";
                decimal total = 0;
                decimal tnamt = 0;
                foreach (JObject row in datas)
                {
                    var price = row["PRICE"];
                    var qty_new = row["QTY_NEW"];
                    tnamt += Convert.ToInt32(row["QTY_NEW"]) * Convert.ToInt32(row["PRICE"]);

                }
                var freight = SHIP_DATA[0].FREIGHT;
                total = tnamt + freight;
                //新增出貨M檔，匯出SHIP_ID
                string sql_M = @"INSERT INTO GM_SAL_SHIP_HEAD(ORDER_ID,SHIP_DATE,TNAMT,TAMT,FREIGHT,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
                                     OUTPUT INSERTED.SHIP_ID  
                                     VALUES(@ORDER_ID,@SHIP_DATE,@TNAMT,@TAMT,@FREIGHT,@UPD_DATE,@UPD_NO,@CRT_DATE,@CRT_NO)";
                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                ht.Add("@SHIP_DATE", new StructureSQLParameter(date, SqlDbType.NVarChar));
                ht.Add("@TNAMT", new StructureSQLParameter(tnamt, SqlDbType.NVarChar));
                ht.Add("@FREIGHT", new StructureSQLParameter(SHIP_DATA[0].FREIGHT, SqlDbType.NVarChar));
                ht.Add("@TAMT", new StructureSQLParameter(total, SqlDbType.NVarChar));
                ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                var head_result = dbc.FillToList<SHIP_DATA>(sql_M, ht);
                //新增出貨明細
                foreach (JObject row in datas)
                {
                    var ORDER_ID = row["ORDER_ID"];
                    var ORDER_DETAIL_ID = row["ORDER_DETAIL_ID"];
                    var PRODUCT_ID = row["PRODUCT_ID"];
                    var QTY = row["QTY"];
                    var QTY_NEW = row["QTY_NEW"];
                    var PRICE = row["PRICE"];
                    var NAMT = row["NAMT"];
                    var TAX = row["TAX"];
                    var AMT = row["AMT"];
                    var SHIP_DATE = row["SHIP_DATE"];
                    bool QTY_CHANGE = (bool)row["QTY_CHANGE"];

                    string update_sql_order_detail = @"UPDATE GM_PUR_ORDER_DETAIL SET QTY_NEW =@QTY_NEW WHERE ORDER_DETAIL_ID =@ORDER_DETAIL_ID ";

                    ht.Clear();
                    ht.Add("@QTY_NEW", new StructureSQLParameter(QTY_NEW, SqlDbType.NVarChar));
                    ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(ORDER_DETAIL_ID, SqlDbType.NVarChar));
                    int update_qty_new = dbc.DbExecuteNonQuery(update_sql_order_detail, ht);

                    string sql_D = @"INSERT INTO GM_SAL_SHIP_DETAIL(SHIP_ID,ORDER_DETAIL_ID,PRODUCT_ID,QTY,QTY_NEW,PRICE,NAMT,TAX,AMT,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
                                     OUTPUT INSERTED.SHIP_DETAIL_ID 
                                     VALUES(@SHIP_ID,@ORDER_DETAIL_ID,@PRODUCT_ID,@QTY,@QTY_NEW,@PRICE,@NAMT,@TAX,@AMT,@UPD_DATE,@UPD_NO,@CRT_DATE,@CRT_NO)";
                    ht.Clear();
                    ht.Add("@SHIP_ID", new StructureSQLParameter(head_result[0].SHIP_ID, SqlDbType.NVarChar));
                    ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(ORDER_DETAIL_ID, SqlDbType.NVarChar));
                    ht.Add("@PRODUCT_ID", new StructureSQLParameter(PRODUCT_ID, SqlDbType.NVarChar));
                    ht.Add("@QTY", new StructureSQLParameter(QTY, SqlDbType.NVarChar));
                    ht.Add("@QTY_NEW", new StructureSQLParameter(QTY_NEW, SqlDbType.NVarChar));
                    ht.Add("@PRICE", new StructureSQLParameter(PRICE, SqlDbType.NVarChar));
                    ht.Add("@NAMT", new StructureSQLParameter(NAMT, SqlDbType.NVarChar));
                    ht.Add("@TAX", new StructureSQLParameter(TAX, SqlDbType.NVarChar));
                    ht.Add("@AMT", new StructureSQLParameter(AMT, SqlDbType.NVarChar));
                    ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                    ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                    ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                    ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                    var detail_result = dbc.FillToList<SHIP_DATA>(sql_D, ht);

                    if (QTY_CHANGE == true)
                    {
                        string sql_product = @"SELECT P.PRODUCT_NAME FROM GM_SAL_SHIP_DETAIL D
                                               JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = D.PRODUCT_ID
                                               WHERE D.SHIP_DETAIL_ID = @SHIP_DETAIL_ID";
                        ht.Clear();
                        ht.Add("@SHIP_DETAIL_ID", new StructureSQLParameter(detail_result[0].SHIP_DETAIL_ID, SqlDbType.NVarChar));
                        var product_result = dbc.FillToList<SHIP_DATA>(sql_product, ht);
                        MSG += "<tr>商品：<strong>" + product_result[0].PRODUCT_NAME + "</strong>, 收購數量被更改為<strong>" + QTY + "</strong></tr>";
                    }

                }

                #region 寄信
                if (ship_date_change == true)
                {
                    MSG += "<tr>訂單編號：<strong>" + orderID + "</strong>，出貨日期被更改為<strong>" + date + "</strong></tr>";
                }
                //發送email
                EmailHelper eh = new EmailHelper(smtpServer, "<" + SHIP_DATA[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
                eh.smtpEnabledSSL = false;
                eh.smtpPort = 587;
                eh.attachments = new List<System.Net.Mail.Attachment> { };
                if (GET_ORDER_STATUS == 1)
                {

                    string1 = "Login";
                    string2 = "Login";
                    Area = "HOMEWEB";
                    status = "已確認";
                }
                pass_no = l_searchData["BUYER_NAME"].ToString();
                //組出連結路徑
                //var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
                url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
                // {0} 會員帳號 {1} 訂單編號 {2} 審核狀態 {3} 更改訊息 {4} 網頁連結 {5} 系統名稱
                eh.body = string.Format(emailHtml, pass_no, orderID, status, MSG, "https://yumeisal.ksi.com.tw", sysName);
                eh.subject = string.Format("[{0}] 訂單結果通知", sysName);
                #endregion

                //LineNotify
                string sql_passNo = @"
                        SELECT S.pass_no,P.SHOP_NAME FROM GM_PUR_ORDER_HEAD M
                        JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
                string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                                  "您的訂單編號為：" + orderID + "的訂單狀態已改為確認狀態";

                try
                {
                    /*2024.02.27 增加有無信箱判斷-NesH*/
                    if (!string.IsNullOrEmpty(SHIP_DATA[0].e_mail))
                    {
                        eh.SendMail();
                    }
                    ////var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
                    result.Add("OK", "TRUE");
                    result.Add("MSG", "");

                }
                catch (Exception ex)
                {
                    result.Add("OK", "FALSE");
                    result.Add("MSG", ex.ToString());
                    //myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
                }
            }
            else if (a_delta.name == "OrderShip")
            {
                string orderID = l_searchData["ORDER_ID"].ToString();
                //string email = l_searchData["EMAIL"].ToString();

                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));

                string UPDATE_ORDER_STATUS = "UPDATE GM_PUR_ORDER_HEAD SET STATUS = 20 WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_ORDER_STATUS, ht);

                string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
						   JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
						   where m.ORDER_ID= @ORDER_ID";

                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                var EMAIL = dbc.FillToList<SHIP_DATA>(email_sql, ht);

                //LineNotify
                string sql_passNo = @"
                    SELECT S.pass_no,P.SHOP_NAME FROM GM_PUR_ORDER_HEAD M
                    JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                    JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                    WHERE M.ORDER_ID = @ORDER_ID
                ";
                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
                if (EMAIL.Count > 0 && pass_result.Count > 0)
                {
                    #region 寄信

                    //發送email
                    EmailHelper eh = new EmailHelper(smtpServer, "<" + EMAIL[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));

                    // ★修正 1: 開啟 SSL (Gmail 必須)
                    eh.smtpEnabledSSL = true;
                    eh.smtpPort = 587;

                    eh.attachments = new List<System.Net.Mail.Attachment> { };
                    if (GET_ORDER_STATUS == 1)
                    {
                        string1 = "Login";
                        string2 = "Login";
                        Area = "HOMEWEB";
                        status = "已出貨";
                    }

                    // 注意：如果 EMAIL[0].BUYER_NAME 報錯(找不到欄位)，請改用 l_searchData["BUYER_NAME"].ToString()
                    pass_no = EMAIL[0].BUYER_NAME;
                    string MSG = "";

                    // ... (中間省略組網址程式碼) ...

                    eh.body = string.Format(emailHtml2, pass_no, orderID, status, "https://yumeisal.ksi.com.tw", sysName);
                    eh.subject = string.Format("[{0}] 訂單結果通知", sysName);

                    #endregion

                    string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                                  "您的訂單編號為：" + orderID + "的訂單進度：訂單出貨";
                    try
                    {
                        /*2024.02.27 增加有無信箱判斷-NesH*/
                        if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                        {
                            eh.SendMail(); // 寄出信件
                        }

                        // Line Notify 如果沒用可以註解
                        ////var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);

                        result.Add("OK", "TRUE");
                        result.Add("MSG", "出貨通知已發送"); // 加個訊息比較清楚
                    }
                    catch (Exception ex)
                    {
                        result.Add("OK", "FALSE");
                        // 顯示真實錯誤以便除錯
                        result.Add("MSG", "寄信失敗: " + ex.Message);
                    }
                }

            }
            else if (a_delta.name == "OrderFinish")
            {
                //string email = l_searchData["EMAIL"].ToString();
                string orderID = l_searchData["ORDER_ID"].ToString();

                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));

                string UPDATE_ORDER_STATUS = "UPDATE GM_PUR_ORDER_HEAD SET STATUS = 90 WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_ORDER_STATUS, ht);

                string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
						   JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
						   where m.ORDER_ID= @ORDER_ID";

                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                var EMAIL = dbc.FillToList<SHIP_DATA>(email_sql, ht);
                #region 寄信
                //發送email
                EmailHelper eh = new EmailHelper(smtpServer, "<" + EMAIL[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
                eh.smtpEnabledSSL = false;
                eh.smtpPort = 587;
                eh.attachments = new List<System.Net.Mail.Attachment> { };
                if (GET_ORDER_STATUS == 1)
                {

                    string1 = "Login";
                    string2 = "Login";
                    Area = "HOMEWEB";
                    status = "已完成";
                }
                pass_no = l_searchData["BUYER_NAME"].ToString();
                //組出連結路徑
                //var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
                url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
                // {0} 會員帳號 {1} 訂單編號 {2} 審核狀態 {3} 網頁連結 {4} 系統名稱
                eh.body = string.Format(emailHtml2, pass_no, orderID, status, "https://yumeisal.ksi.com.tw", sysName);
                eh.subject = string.Format("[{0}] 訂單結果通知", sysName);
                #endregion

                //LineNotify
                string sql_passNo = @"
                        SELECT S.pass_no,P.SHOP_NAME FROM GM_PUR_ORDER_HEAD M
                        JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
                string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                                  "您的訂單編號為：" + orderID + "的訂單狀態已改為完成狀態";

                try
                {
                    /*2024.02.27 增加有無信箱判斷-NesH*/
                    if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                    {
                        eh.SendMail();
                    }
                    ////var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
                    result.Add("OK", "TRUE");
                    result.Add("MSG", "");

                }
                catch (Exception ex)
                {
                    result.Add("OK", "FALSE");
                    result.Add("MSG", ex.ToString());
                    //myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
                }
            }
            else if (a_delta.name == "GetBatchCheck")
            {

                JArray datas = JArray.FromObject(l_searchData["Data"]); //批次資料匯入
                //檢查訂單狀態
                foreach (JObject row in datas)
                {
                    if (row["STATUS"].ToString() != "00")
                    {
                        string msg = "訂單編號：" + row["ORDER_ID"] + "\n" + "訂單狀態不正確";
                        result.Add("OK", "FALSE");
                        result.Add("MSG", msg);
                        return new OkObjectResult(result);
                    }
                }
                foreach (JObject row in datas)
                {
                    //string email = row["RECEIV_EMAIL"].ToString();
                    string orderID = row["ORDER_ID"].ToString();

                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));

                    string SQL_UPDATE_ORDER_STATUS = @"UPDATE GM_PUR_ORDER_HEAD SET STATUS = 10 WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                    int UPDATE_ORDER_STATUS = dbc.DbExecuteNonQuery(SQL_UPDATE_ORDER_STATUS, ht);

                    string SQL_GET_ORDER_DETAIL = @"SELECT M.PRE_SHIP_DATE,D.ORDER_DETAIL_ID,D.PRODUCT_ID,D.QTY,D.QTY_NEW,D.PRICE,D.NAMT,D.TAX,D.AMT FROM GM_PUR_ORDER_HEAD M 
                                                JOIN GM_PUR_ORDER_DETAIL D ON M.ORDER_ID = D.ORDER_ID
                                                WHERE M.ORDER_ID = @ORDER_ID";
                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                    var GET_ORDER_DATA = dbc.FillToList<ORDER_DATA>(SQL_GET_ORDER_DETAIL, ht);

                    string SQL_UPDATE_DETAIL_QTY_NEW = @"UPDATE GM_PUR_ORDER_DETAIL SET QTY_NEW = @QTY WHERE ORDER_DETAIL_ID = @ORDER_DETAIL_ID";
                    ht.Clear();
                    ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(GET_ORDER_DATA[0].ORDER_DETAIL_ID, SqlDbType.NVarChar));
                    ht.Add("@QTY", new StructureSQLParameter(GET_ORDER_DATA[0].QTY, SqlDbType.NVarChar));
                    int UPDATE_QTY_NEW = dbc.DbExecuteNonQuery(SQL_UPDATE_DETAIL_QTY_NEW, ht);

                    string date = GET_ORDER_DATA[0].SHIP_DATE.ToString("yyyy-MM-dd");
                    //新增出貨M檔，匯出SHIP_ID
                    string SQL_INSERT_SHIP_HEAD = @"INSERT INTO GM_SAL_SHIP_HEAD(ORDER_ID,SHIP_DATE,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
                                     OUTPUT INSERTED.SHIP_ID  
                                     VALUES(@ORDER_ID,@SHIP_DATE,@UPD_DATE,@UPD_NO,@CRT_DATE,@CRT_NO)";
                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                    ht.Add("@SHIP_DATE", new StructureSQLParameter(date, SqlDbType.NVarChar));
                    ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                    ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                    ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                    ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                    var head_result = dbc.FillToList<SHIP_DATA>(SQL_INSERT_SHIP_HEAD, ht);

                    string SQL_INSERT_SHIP_DETAIL = @"
                            INSERT INTO GM_SAL_SHIP_DETAIL(SHIP_ID,ORDER_DETAIL_ID,PRODUCT_ID,QTY,QTY_NEW,PRICE,NAMT,TAX,AMT,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
                            VALUES(@SHIP_ID,@ORDER_DETAIL_ID,@PRODUCT_ID,@QTY,@QTY_NEW,@PRICE,@NAMT,@TAX,@AMT,@UPD_DATE,@UPD_NO,@CRT_DATE,@CRT_NO)";
                    ht.Clear();
                    ht.Add("@SHIP_ID", new StructureSQLParameter(head_result[0].SHIP_ID, SqlDbType.NVarChar));
                    ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(GET_ORDER_DATA[0].ORDER_DETAIL_ID, SqlDbType.NVarChar));
                    ht.Add("@PRODUCT_ID", new StructureSQLParameter(GET_ORDER_DATA[0].PRODUCT_ID, SqlDbType.NVarChar));
                    ht.Add("@QTY", new StructureSQLParameter(GET_ORDER_DATA[0].QTY, SqlDbType.NVarChar));
                    ht.Add("@QTY_NEW", new StructureSQLParameter(GET_ORDER_DATA[0].QTY, SqlDbType.NVarChar));
                    ht.Add("@PRICE", new StructureSQLParameter(GET_ORDER_DATA[0].PRICE, SqlDbType.NVarChar));
                    ht.Add("@NAMT", new StructureSQLParameter(GET_ORDER_DATA[0].NAMT, SqlDbType.NVarChar));
                    ht.Add("@TAX", new StructureSQLParameter(GET_ORDER_DATA[0].TAX, SqlDbType.NVarChar));
                    ht.Add("@AMT", new StructureSQLParameter(GET_ORDER_DATA[0].AMT, SqlDbType.NVarChar));
                    ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                    ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                    ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                    ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                    var detail_result = dbc.DbExecuteNonQuery(SQL_INSERT_SHIP_DETAIL, ht);

                    string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
						   JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
						   where m.ORDER_ID= @ORDER_ID";

                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                    var EMAIL = dbc.FillToList<SHIP_DATA>(email_sql, ht);
                    #region 寄信
                    //發送email
                    EmailHelper eh = new EmailHelper(smtpServer, "<" + EMAIL[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
                    eh.smtpEnabledSSL = false;
                    eh.smtpPort = 587;
                    eh.attachments = new List<System.Net.Mail.Attachment> { };
                    if (UPDATE_ORDER_STATUS == 1)
                    {

                        string1 = "Login";
                        string2 = "Login";
                        Area = "HOMEWEB";
                        status = "已確認";
                    }
                    pass_no = row["BUYER_NAME"].ToString();
                    //組出連結路徑
                    //var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
                    url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
                    // {0} 會員帳號 {1} 訂單編號 {2} 審核狀態 {3} 網頁連結 {4} 系統名稱
                    eh.body = string.Format(emailHtml2, pass_no, orderID, status, "https://yumeisal.ksi.com.tw", sysName);
                    eh.subject = string.Format("[{0}] 訂單結果通知", sysName);

                    #endregion

                    //LineNotify
                    string sql_passNo = @"
                        SELECT S.pass_no,P.SHOP_NAME FROM GM_PUR_ORDER_HEAD M
                        JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                    var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
                    string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                                      "您的訂單編號為：" + orderID + "的訂單狀態已改為確認狀態";

                    try
                    {
                        /*2024.02.27 增加有無信箱判斷-NesH*/
                        if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                        {
                            eh.SendMail();
                        }
                        ////var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
                        //result.Add("OK", "TRUE");
                        //result.Add("MSG", "");

                    }
                    catch (Exception ex)
                    {
                        result.Add("OK", "FALSE");
                        result.Add("MSG", ex.ToString());
                        //myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
                    }
                }
            }
            else if (a_delta.name == "GetBatchShip")
            {
                JArray datas = JArray.FromObject(l_searchData["Data"]); //批次資料匯入
                                                                        //檢查訂單狀態
                foreach (JObject row in datas)
                {
                    if (row["STATUS"].ToString() != "10" && row["STATUS"].ToString() != "11")
                    {
                        string msg = "訂單編號：" + row["ORDER_ID"] + "\n" + "訂單狀態不正確";
                        result.Add("OK", "FALSE");
                        result.Add("MSG", msg);
                        return new OkObjectResult(result);
                    }
                }
                foreach (JObject row in datas)
                {
                    string orderID = row["ORDER_ID"].ToString();
                    string TRACK_NO = row["TRACK_NO"].ToString();

                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                    ht.Add("@TRACK_NO", new StructureSQLParameter(TRACK_NO, SqlDbType.NVarChar));

                    string SQL_UPDATE_ORDER_STATUS = @"UPDATE GM_PUR_ORDER_HEAD SET STATUS = 20,TRACK_NO = @TRACK_NO, STATUS_DATE = GETDATE() WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                    int UPDATE_ORDER_STATUS = dbc.DbExecuteNonQuery(SQL_UPDATE_ORDER_STATUS, ht);
                    string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
						   JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
						   where m.ORDER_ID= @ORDER_ID";

                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                    var EMAIL = dbc.FillToList<SHIP_DATA>(email_sql, ht);


                    //LineNotify
                    string sql_passNo = @"
                        SELECT S.pass_no,P.SHOP_NAME,M.ORDER_NO FROM GM_PUR_ORDER_HEAD M
                        JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                    var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);

                    if (pass_result.Count > 0 && EMAIL.Count > 0)
                    {
                        string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                                     "您的訂單編號為：" + pass_result[0].ORDER_NO + "的訂單狀態已改為出貨狀態";

                        try
                        {
                            #region 寄信
                            //發送email
                            EmailHelper eh = new EmailHelper(smtpServer, "<" + EMAIL[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));

                            // ★修正 1: 開啟 SSL
                            eh.smtpEnabledSSL = true;
                            eh.smtpPort = 587;

                            eh.attachments = new List<System.Net.Mail.Attachment> { };
                            if (UPDATE_ORDER_STATUS == 1)
                            {
                                string1 = "Login";
                                string2 = "Login";
                                Area = "HOMEWEB";
                                status = "已出貨";
                            }

                            // 這裡用 row["SHOP_NAME"] 或是 EMAIL[0] 的資料皆可，視前端傳什麼而定
                            pass_no = row["SHOP_NAME"].ToString();

                            // ... (中間省略組網址程式碼) ...

                            eh.body = string.Format(emailHtml2, pass_no, row["ORDER_NO"], status, "https://yumeisal.ksi.com.tw", sysName);
                            eh.subject = string.Format("[{0}] 訂單結果通知", sysName);

                            #endregion

                            /*2024.02.27 增加有無信箱判斷-NesH*/
                            if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                            {
                                eh.SendMail();

                                // ★修正 2: 批次寄信務必加入延遲 (1.5秒)
                                System.Threading.Thread.Sleep(1500);
                            }
                        }
                        catch (Exception ex)
                        {
                            // 建議把這裡的註解拿掉，不然批次失敗會不知道哪筆錯
                            // 但為了不讓整批停下來，通常會記錄 Log
                            // System.Diagnostics.Trace.TraceError("Batch Ship Mail Error: " + ex.ToString());
                        }
                    }

                }
            }
            else if (a_delta.name == "OrderCancel")
            {
                string orderID = l_searchData["ORDER_ID"].ToString();

                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));

                string UPDATE_ORDER_STATUS = "UPDATE GM_PUR_ORDER_HEAD SET STATUS = 99 WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_ORDER_STATUS, ht);

                string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
						   JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
						   where m.ORDER_ID= @ORDER_ID";

                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                var EMAIL = dbc.FillToList<SHIP_DATA>(email_sql, ht);
                #region 寄信
                //發送email
                EmailHelper eh = new EmailHelper(smtpServer, "<" + EMAIL[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
                eh.smtpEnabledSSL = false;
                eh.smtpPort = 587;
                eh.attachments = new List<System.Net.Mail.Attachment> { };
                if (GET_ORDER_STATUS == 1)
                {

                    string1 = "Login";
                    string2 = "Login";
                    Area = "HOMEWEB";
                    status = "已取消";
                }
                pass_no = l_searchData["BUYER_NAME"].ToString();
                //組出連結路徑
                //var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
                url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
                // {0} 會員帳號 {1} 訂單編號 {2} 審核狀態 {3} 網頁連結 {4} 系統名稱
                eh.body = string.Format(emailHtml2, pass_no, orderID, status, "https://yumeisal.ksi.com.tw", sysName);
                eh.subject = string.Format("[{0}] 訂單結果通知", sysName);
                #endregion

                //LineNotify
                string sql_passNo = @"
                        SELECT S.pass_no,P.SHOP_NAME FROM GM_PUR_ORDER_HEAD M
                        JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
                string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                                  "您的訂單編號為：" + orderID + "的訂單狀態已改為取消狀態";

                try
                {
                    /*2024.02.27 增加有無信箱判斷-NesH*/
                    if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                    {
                        eh.SendMail();
                    }
                    ////var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
                    result.Add("OK", "TRUE");
                    result.Add("MSG", "");

                }
                catch (Exception ex)
                {
                    result.Add("OK", "FALSE");
                    result.Add("MSG", ex.ToString());
                    //myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
                }
            }
            else if (a_delta.name == "PostExcelFromShipDate")
            {
                var excel_order_status = l_searchData["EXCEL_ORDER_STATUS"].ToString();
                string start_date = l_searchData["START_DATE"].ToString() != "" ? Convert.ToDateTime(l_searchData["START_DATE"].ToString()).ToString("yyyy-MM-dd") : "";
                string end_date = l_searchData["END_DATE"].ToString() != "" ? Convert.ToDateTime(l_searchData["END_DATE"].ToString()).ToString("yyyy-MM-dd") : "";
                //string date_simple = "2022-06-21";
                string sql = "";

                sql = @"SELECT H.ORDER_NO, 
                                Convert(varchar,H.ORDER_DATE,111) AS ORDER_DATE,Convert(varchar,H.SHIP_DATE,111) AS SHIP_DATE,
                                P.SHOP_NAME, 
                                H.RECEIV_NAME, 
                                H.RECEIV_TEL, 
                                (H.RECEIV_CITY + H.RECEIV_COUNTRY + H.RECEIV_ADDR) AS R_ADDR, 
                                C.CODE_TXT AS STATUS, 
                                C2.CODE_TXT AS PAY_METHOD, 
                                C3.CODE_TXT AS SHIP_KIND, 
                                PD.PRODUCT_NO, 
                                PD.DISPLAY_NAME, 
                                ISNULL(D.QTY_NEW,D.QTY) AS QTY,
                                --PF.PRICE, 
                                D.PRICE, 
                                H.FREIGHT,H.TRACK_NO
                                FROM GM_PUR_ORDER_HEAD H 
                                LEFT JOIN GM_PUR_SHOP P ON P.SHOP_ID = H.SHOP_ID
                                LEFT JOIN GM_PUR_ORDER_DETAIL D ON D.ORDER_ID = H.ORDER_ID 
                                LEFT JOIN GM_SAL_PRODUCT PD ON PD.PRODUCT_ID = D.PRODUCT_ID
                                --LEFT JOIN GM_SAL_PRODUCT_FORM PF ON PF.PRODUCT_ID = PD.PRODUCT_ID 
                                LEFT JOIN GM_SAL_VENDOR V ON V.VENDOR_ID = H.VENDOR_ID
                                LEFT JOIN SYSPASMI S ON S.VENDOR_ID = H.VENDOR_ID
                                LEFT JOIN SYSCOMMI C ON C.COMM_NO = 'ORDER_STATUS' AND　C.CODE_NO = H.STATUS
                                LEFT JOIN SYSCOMMI C2 ON C2.COMM_NO = 'PAYMENT_METHOD' AND　C2.CODE_NO = H.PAYMENT_METHOD
                                LEFT JOIN SYSCOMMI C3 ON C3.COMM_NO = 'SHIP_KIND' AND　C3.CODE_NO = H.SHIP_KIND
                                WHERE 1=1";
                ht.Clear();
                if (excel_order_status != "")
                {
                    sql += " AND H.STATUS = @excel_order_status";
                    ht.Add("@excel_order_status", new StructureSQLParameter(excel_order_status, SqlDbType.NVarChar));
                }
                if (start_date != "")
                {
                    sql += " AND H.SHIP_DATE >= @START_DATE";
                    ht.Add("@START_DATE", new StructureSQLParameter(start_date, SqlDbType.NVarChar));
                }
                if (end_date != "")
                {
                    sql += " AND H.SHIP_DATE <= @END_DATE";
                    ht.Add("@END_DATE", new StructureSQLParameter(end_date, SqlDbType.NVarChar));
                }
                DataTable l_dt = dbc.FillDataTable(sql, ht);


                //加入序號、小計、總計欄位、訂單狀態設定

                l_dt.Columns.Add("INDEX");
                l_dt.Columns.Add("SUBTOTAL", typeof(Int32));
                l_dt.Columns.Add("TOTAL", typeof(Int32));
                var l_sql = "";
                for (var i = 0; i < l_dt.Rows.Count; i++)
                {
                    var row = l_dt.Rows[i]["ORDER_NO"];
                    if (i != 0)
                    {
                        var row2 = l_dt.Rows[i - 1]["ORDER_NO"];
                        if (row.ToString() != row2.ToString())
                        {
                            l_sql += ",'" + row + "'";
                        }
                    }
                    else
                    {
                        l_sql += "'" + row + "'";
                    }
                }
                string reply_sql = @"SELECT DISTINCT H.ORDER_NO,R.REPLY_MEMO,R.MEMO FROM GM_SAL_ORDER_REPLY R 
								     JOIN GM_PUR_ORDER_HEAD H ON H.ORDER_ID = R.ORDER_ID
								     WHERE H.ORDER_NO in (" + l_sql + ")";
                ht.Clear();
                //ht.Add("@l_sql", new StructureSQLParameter(l_sql, SqlDbType.NVarChar));
                DataTable l_dt2 = dbc.FillDataTable(reply_sql, ht);
                l_dt.Columns.Add("REPLY_MEMO");
                l_dt.Columns.Add("MEMO");
                for (var i = 0; i < l_dt.Rows.Count; i++)
                {
                    var row = l_dt.Rows[i]["ORDER_NO"];
                    if (i != 0)
                    {
                        var row2 = l_dt.Rows[i - 1]["ORDER_NO"];
                        if (row.ToString() != row2.ToString())
                        {
                            for (var x = 0; x < l_dt2.Rows.Count; x++)
                            {
                                if (row.ToString() == l_dt2.Rows[x]["ORDER_NO"].ToString())
                                {
                                    l_dt.Rows[i]["REPLY_MEMO"] = l_dt2.Rows[x]["REPLY_MEMO"];
                                    l_dt.Rows[i]["MEMO"] = l_dt2.Rows[x]["MEMO"];
                                }
                            }
                        }
                    }
                    else
                    {
                        for (var x = 0; x < l_dt2.Rows.Count; x++)
                        {
                            if (row.ToString() == l_dt2.Rows[x]["ORDER_NO"].ToString())
                            {
                                l_dt.Rows[i]["REPLY_MEMO"] = l_dt2.Rows[x]["REPLY_MEMO"];
                                l_dt.Rows[i]["MEMO"] = l_dt2.Rows[x]["MEMO"];
                                break;
                            }
                        }
                    }
                }

                l_dt.Columns["ORDER_DATE"].ReadOnly = false;
                l_dt.Columns["SHIP_DATE"].ReadOnly = false;

                l_dt.Columns["R_ADDR"].ReadOnly = false;
                l_dt.Columns["STATUS"].ReadOnly = false;
                l_dt.Columns["PAY_METHOD"].ReadOnly = false;
                l_dt.Columns["SHIP_KIND"].ReadOnly = false;
                l_dt.Columns["INDEX"].SetOrdinal(9);
                l_dt.Columns["SUBTOTAL"].SetOrdinal(14);
                l_dt.Columns["TOTAL"].SetOrdinal(15);

                int Rownum = l_dt.Rows.Count;
                int Colnum = l_dt.Columns.Count;
                int index = 0;

                //剔除已退貨數量為0的商品
                if (Rownum > 1)
                {
                    for (int i = 0; i < Rownum; i++)
                    {
                        for (int j = 0; j < Colnum; j++)
                        {
                            if (Convert.ToInt32(l_dt.Rows[i]["QTY"]) == 0)
                            {
                                l_dt.Rows[i].Delete();
                                l_dt.AcceptChanges();
                                Rownum--;
                            }
                        }
                    }
                }

                if (Rownum > 1)
                {
                    int order_index = 1;
                    for (int i = index + 1; i <= Rownum; i++)
                    {
                        foreach (DataColumn col in l_dt.Columns)
                        {
                            //不包含最後
                            if (i != Rownum && index != Rownum - 1)
                            {

                                if (col.ToString() == "INDEX")
                                {
                                    l_dt.Rows[i - 1][col] = order_index;
                                }
                                if (col.ToString() == "SUBTOTAL")
                                {
                                    if (DBNull.Value.Equals(l_dt.Rows[i - 1]["PRICE"]))
                                    {
                                        l_dt.Rows[i - 1]["PRICE"] = 0;
                                    }
                                    if (DBNull.Value.Equals(l_dt.Rows[i - 1]["QTY"]))
                                    {
                                        l_dt.Rows[i - 1]["QTY"] = 0;
                                    }
                                    l_dt.Rows[i - 1][col] = Convert.ToInt32(l_dt.Rows[i - 1]["QTY"]) * Convert.ToInt32(l_dt.Rows[i - 1]["PRICE"]);
                                }

                                //清除重複
                                if (col.ToString() == "TRACK_NO" || col.ToString() == "ORDER_NO" || col.ToString() == "ORDER_DATE" || col.ToString() == "SHIP_DATE" || col.ToString() == "SHOP_NAME" || col.ToString() == "RECEIV_NAME" || col.ToString() == "RECEIV_TEL" || col.ToString() == "R_ADDR" || col.ToString() == "STATUS" || col.ToString() == "PAY_METHOD" || col.ToString() == "SHIP_KIND")
                                {

                                    if (l_dt.Rows[index][col].ToString() == l_dt.Rows[i][col].ToString())
                                    {
                                        if (col.ToString() == "ORDER_DATE")
                                        {
                                            l_dt.Rows[i][col] = DBNull.Value;
                                        }
                                        if (col.ToString() == "SHIP_DATE")
                                        {
                                            l_dt.Rows[i][col] = DBNull.Value;
                                        }
                                        else
                                        {
                                            l_dt.Rows[i][col] = null;
                                        }
                                    }
                                    else
                                    {
                                        l_dt.Rows[i - 1]["INDEX"] = order_index;
                                        if (DBNull.Value.Equals(l_dt.Rows[i - 1]["PRICE"]))
                                        {
                                            l_dt.Rows[i - 1]["PRICE"] = 0;
                                        }
                                        if (DBNull.Value.Equals(l_dt.Rows[i - 1]["QTY"]))
                                        {
                                            l_dt.Rows[i - 1]["QTY"] = 0;
                                        }
                                        l_dt.Rows[i - 1]["SUBTOTAL"] = Convert.ToInt32(l_dt.Rows[i - 1]["QTY"]) * Convert.ToInt32(l_dt.Rows[i - 1]["PRICE"]);

                                        index = i;
                                        order_index = 1;
                                        break;
                                    }
                                }
                            }
                            //最後
                            else
                            {
                                l_dt.Rows[i - 1]["INDEX"] = order_index;
                                if (DBNull.Value.Equals(l_dt.Rows[i - 1]["PRICE"]))
                                {
                                    l_dt.Rows[i - 1]["PRICE"] = 0;
                                }
                                if (DBNull.Value.Equals(l_dt.Rows[i - 1]["QTY"]))
                                {
                                    l_dt.Rows[i - 1]["QTY"] = 0;
                                }
                                l_dt.Rows[i - 1]["SUBTOTAL"] = Convert.ToInt32(l_dt.Rows[i - 1]["QTY"]) * Convert.ToInt32(l_dt.Rows[i - 1]["PRICE"]);
                            }
                        }
                        if (index != 0 && index != i)
                        {
                            order_index++;
                        }
                        else if (index == 0)
                        {
                            order_index++;
                        }
                    }
                }

                //加入空白列及總計
                DataTable newDt = l_dt.Clone();
                int newIndex = 0;
                int newTotal = 0;
                for (int i = newIndex + 1; i <= Rownum; i++)
                {
                    newDt.Rows.Add(l_dt.Rows[i - 1].ItemArray);
                    DataRow newShipRow = newDt.NewRow();
                    DataRow newRow = newDt.NewRow();

                    if (i != Rownum && newIndex != Rownum - 1)
                    {
                        newTotal += Convert.ToInt32(l_dt.Rows[i - 1]["SUBTOTAL"]);
                        //最後兩列計算運費與總計
                        if (l_dt.Rows[i]["INDEX"].ToString() == "1" && l_dt.Rows[newIndex]["INDEX"].ToString() == l_dt.Rows[i]["INDEX"].ToString())
                        {
                            //運費
                            for (int x = 0; x < Colnum; x++)
                            {
                                if (x == 11)
                                {
                                    newShipRow[x] = "運費";
                                }
                                else if (x == 12)
                                {
                                    newShipRow[x] = 1;
                                }
                                else if (x == 13)
                                {
                                    newShipRow[x] = l_dt.Rows[i - 1]["FREIGHT"];
                                }
                                else if (x == 14)
                                {
                                    newShipRow[x] = l_dt.Rows[i - 1]["FREIGHT"];
                                }
                                else
                                {
                                    newShipRow[x] = DBNull.Value;
                                }
                            }
                            for (int x = 0; x < Colnum; x++)
                            {
                                if (x == 11)
                                {
                                    newRow[x] = "總計";
                                }
                                else if (x == 15)
                                {
                                    newRow[x] = newTotal + (Int32)newShipRow[14];
                                }
                                else
                                {
                                    newRow[x] = DBNull.Value;
                                }
                            }
                            newDt.Rows.Add(newShipRow);
                            newDt.Rows.Add(newRow);
                            //加入空白列
                            DataRow newRow_2 = newDt.NewRow();
                            for (int x = 0; x < Colnum; x++)
                            {
                                newRow_2.ItemArray[x] = DBNull.Value;
                            }
                            newDt.Rows.Add(newRow_2);
                            newIndex = i;
                            newTotal = 0;
                        }
                    }
                    else
                    {
                        newTotal += Convert.ToInt32(l_dt.Rows[i - 1]["SUBTOTAL"]);
                        //運費
                        for (int x = 0; x < Colnum; x++)
                        {
                            if (x == 11)
                            {
                                newShipRow[x] = "運費";
                            }
                            else if (x == 12)
                            {
                                newShipRow[x] = 1;
                            }
                            else if (x == 13)
                            {
                                newShipRow[x] = l_dt.Rows[i - 1]["FREIGHT"];
                            }
                            else if (x == 14)
                            {
                                newShipRow[x] = l_dt.Rows[i - 1]["FREIGHT"];
                            }
                            else
                            {
                                newShipRow[x] = DBNull.Value;
                            }
                        }
                        for (int x = 0; x < Colnum; x++)
                        {
                            if (x == 11)
                            {
                                newRow[x] = "總計";
                            }
                            else if (x == 15)
                            {
                                newRow[x] = newTotal + (Int32)newShipRow[14]; ;
                            }
                            else
                            {
                                newRow[x] = DBNull.Value;
                            }
                        }
                        newDt.Rows.Add(newShipRow);
                        newDt.Rows.Add(newRow);
                        newIndex = i;
                    }
                }

                XlsTool l_xlsTool = new XlsTool();
                l_xlsTool.DataSource = newDt;
                l_xlsTool.isUseTemplate = true;
                l_xlsTool.TemplateFileName = "對帳清單匯出範本_供應商.xlsx";
                l_xlsTool.SaveFileName = "出貨清單";
                l_xlsTool.isXlsColumns = false;

                List<XlsColumn> l_cols = new List<XlsColumn>();
                l_cols.Add(new XlsColumn("ORDER_NO", "訂單編號"));
                l_cols.Add(new XlsColumn("ORDER_DATE", "訂單日期", XlsColumnType.DateTime));
                l_cols.Add(new XlsColumn("SHIP_DATE", "出貨日期", XlsColumnType.DateTime));

                l_cols.Add(new XlsColumn("SHOP_NAME", "訂購店家"));
                l_cols.Add(new XlsColumn("RECEIV_NAME", "收件人"));
                l_cols.Add(new XlsColumn("RECEIV_TEL", "電話"));
                l_cols.Add(new XlsColumn("R_ADDR", "地址"));
                l_cols.Add(new XlsColumn("TRACK_NO", "託運單號"));
                l_cols.Add(new XlsColumn("STATUS", "訂單狀態"));
                l_cols.Add(new XlsColumn("PAY_METHOD", "付款方式"));
                l_cols.Add(new XlsColumn("SHIP_KIND", "配送方式"));
                l_cols.Add(new XlsColumn("INDEX", "序號"));
                l_cols.Add(new XlsColumn("PRODUCT_NO", "產品編號"));
                l_cols.Add(new XlsColumn("DISPLAY_NAME", "產品名稱"));
                l_cols.Add(new XlsColumn("QTY", "數量"));
                l_cols.Add(new XlsColumn("PRICE", "單價"));
                l_cols.Add(new XlsColumn("SUBTOTAL", "金額小計"));
                l_cols.Add(new XlsColumn("TOTAL", "總金額"));
                l_cols.Add(new XlsColumn("REPLY_MEMO", "驗收狀況說明"));
                l_cols.Add(new XlsColumn("MEMO", "玉美回覆"));
                #region 自訂欄位值
                List<XlsCustomCell> l_cells = new List<XlsCustomCell>();

                //取得報表表頭所需資料
                string strSql = @"SELECT * FROM SYSPASMI S WHERE S.VENDOR_ID <> 0";
                var vendor = dbc.FillToList<REPORT_INFO>(strSql, ht);
                //

                //string RP_START_DATE;
                //string RP_END_DATE;


                //供應商編號
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 2,
                    col_index = 1,
                    value = "供應商名稱：玉美生技",
                    type = XlsColumnType.Text
                });

                //印表人
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 2,
                    col_index = 14,
                    value = "印表人：" + vendor[0].PASS_NA.ToString(),
                    type = XlsColumnType.Text
                });
                //訂單區間
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 3,
                    col_index = 1,
                    value = "訂單區間：" + start_date + "~" + end_date,
                    type = XlsColumnType.Text
                });
                //印表日期
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 3,
                    col_index = 14,
                    value = "印表日期：" + DateTime.Now.ToString("yyyy/MM/dd"),
                    type = XlsColumnType.Text
                });
                #endregion

                #region Sheet 設定
                string l_SheetName1 = "對帳清單";
                l_xlsTool.XlsSheets.Add(new XlsSheet()
                {
                    SheetName = l_SheetName1,
                    isCreateHeader = false,
                    XlsColumns = l_cols,
                    XlsCustomCells = l_cells,
                    StartPoint = new Point(1, 5)
                });
                #endregion

                l_dt.TableName = l_SheetName1;
                try
                {
                    result.Add("MSG", doExpXlsResult(l_xlsTool, ReportKind.XLS));
                    result.Add("OK", "TRUE");

                    //return doExpXlsResult(l_xlsTool, ReportKind.XLS);

                }
                catch (Exception ex)
                {
                    result.Add("FALSE", "TRUE");
                    result.Add("MSG", ex.ToString());
                    //myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
                }

            }
            else if (a_delta.name == "BatchUpdateTrackNo")
            {
                JArray datas = JArray.FromObject(l_searchData["Data"]); //批次資料匯入
                                                                        //檢查訂單狀態

                try
                {
                    foreach (JObject row in datas)
                    {
                        string trackNO = row["TRACK_NO"].ToString();
                        string orderID = row["ORDER_ID"].ToString();

                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                        ht.Add("@TRACK_NO", new StructureSQLParameter(trackNO, SqlDbType.NVarChar));
                        string UPDATE_TRACK_NO = @"UPDATE GM_PUR_ORDER_HEAD SET TRACK_NO = @TRACK_NO 
                                                        WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                        int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_TRACK_NO, ht);
                    }
                    result.Add("OK", "TRUE");
                }
                catch (Exception ex)
                {
                    result.Add("FALSE", "FALSE");
                    result.Add("MSG", ex);
                }
            }
            else if (a_delta.name == "PostExcel_Order")
            {
                var excel_order_status = l_searchData["EXCEL_STATUS"].ToString();
                string DELIVERY_SHIP_KIND = l_searchData["EXCEL_DELIVERY_SHIP_KIND"].ToString();
                string SHIP_DATE = l_searchData["SHIP_DATE"].ToString() != "" ? Convert.ToDateTime(l_searchData["SHIP_DATE"].ToString()).ToString("yyyy-MM-dd") : "";
                string start_date = l_searchData["START_DATE"].ToString() != "" ? Convert.ToDateTime(l_searchData["START_DATE"].ToString()).ToString("yyyy-MM-dd") : "";
                string end_date = l_searchData["END_DATE"].ToString() != "" ? Convert.ToDateTime(l_searchData["END_DATE"].ToString()).ToString("yyyy-MM-dd") : "";
                //string date_simple = "2022-06-21";
                string sql = "";
                string search_sql = "";
                sql = @"SELECT P.PRODUCT_NO, P.PRODUCT_NAME,SUM(ISNULL(D.QTY_NEW,D.QTY)) AS TOTAL
                        FROM GM_PUR_ORDER_HEAD M
						LEFT JOIN GM_BAS_DELIVERY_GROUP M1 ON M.DELIVERY_GROUP_ID = M1.DELIVERY_GROUP_ID
                        LEFT JOIN GM_PUR_ORDER_DETAIL D ON D.ORDER_ID = M.ORDER_ID
                        LEFT JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = D.PRODUCT_ID
                        WHERE 1=1 
                        AND ISNULL(M.STATUS,'') != '99'
                        GROUP BY P.PRODUCT_NO, P.PRODUCT_NAME
                        ORDER BY P.PRODUCT_NO";
                ht.Clear();
                if (SHIP_DATE != "" && SHIP_DATE != "")
                {
                    search_sql += " AND ISNULL(M.SHIP_DATE,'') = @SHIP_DATE";
                    ht.Add("@SHIP_DATE", new StructureSQLParameter(SHIP_DATE, SqlDbType.NVarChar));
                }
                if (DELIVERY_SHIP_KIND != null && DELIVERY_SHIP_KIND != "")
                {
                    search_sql += " AND ISNULL(M1.DELIVERY_SHIP_KIND,'') = @DELIVERY_SHIP_KIND";
                    ht.Add("@DELIVERY_SHIP_KIND", new StructureSQLParameter(DELIVERY_SHIP_KIND, SqlDbType.NVarChar));
                }
                //if (excel_order_status != "")
                //{
                //    search_sql += " AND ISNULL(M.STATUS,'') = @excel_order_status";
                //    ht.Add("@excel_order_status", new StructureSQLParameter(excel_order_status, SqlDbType.NVarChar));
                //}
                //if (start_date != "" && end_date != "")
                //{
                //    search_sql += " AND ISNULL(M.ORDER_DATE,'')  BETWEEN @START_DATE AND @END_DATE";
                //    ht.Add("@START_DATE", new StructureSQLParameter(start_date, SqlDbType.NVarChar));
                //    ht.Add("@END_DATE", new StructureSQLParameter(end_date, SqlDbType.NVarChar));
                //}
                sql = sql.Replace("1=1 ", "1=1 " + search_sql);
                DataTable l_dt = dbc.FillDataTable(sql, ht);

                l_dt.Columns.Add("INDEX");
                l_dt.Columns["INDEX"].SetOrdinal(0);

                int Rownum = l_dt.Rows.Count;
                int Colnum = l_dt.Columns.Count;
                int row = 1;
                if (Rownum > 0)
                {
                    for (var i = 0; i < Rownum; i++)
                    {
                        foreach (DataColumn col in l_dt.Columns)
                        {
                            if (col.ToString() == "INDEX")
                            {
                                l_dt.Rows[i][col] = row;
                            }
                        }
                        row++;
                    }
                }


                XlsTool l_xlsTool = new XlsTool();
                l_xlsTool.DataSource = l_dt;
                l_xlsTool.isUseTemplate = true;
                l_xlsTool.TemplateFileName = "撿貨明細匯出範本_供應商.xlsx";
                l_xlsTool.SaveFileName = "撿貨明細";
                l_xlsTool.isXlsColumns = false;

                List<XlsColumn> l_cols = new List<XlsColumn>();
                l_cols.Add(new XlsColumn("INDEX", "序號"));
                l_cols.Add(new XlsColumn("PRODUCT_NO", "產品編號"));
                l_cols.Add(new XlsColumn("PRODUCT_NAME", "產品名稱"));
                l_cols.Add(new XlsColumn("TOTAL", "總量"));
                #region 自訂欄位值
                List<XlsCustomCell> l_cells = new List<XlsCustomCell>();

                //取得報表表頭所需資料
                string strSql = @"SELECT * FROM SYSPASMI S WHERE S.VENDOR_ID <> 0";
                var vendor = dbc.FillToList<REPORT_INFO>(strSql, ht);
                //
                string status_sql = @"SELECT CODE_TXT FROM SYSCOMMI WHERE COMM_NO = 'ORDER_STATUS' AND CODE_NO = @STATUS";
                ht.Clear();
                ht.Add("@STATUS", new StructureSQLParameter(excel_order_status, SqlDbType.NVarChar));
                var ORDER_STATUS = dbc.DbExecuteScalar_Str(status_sql, ht);
                //string RP_START_DATE;
                //string RP_END_DATE;


                //供應商編號
                //l_cells.Add(new XlsCustomCell()
                //{
                //    row_index = 2,
                //    col_index = 1,
                //    value = "供應商名稱：玉美生技",
                //    type = XlsColumnType.Text
                //});
                //供應商名稱

                //l_cells.Add(new XlsCustomCell()
                //{
                //	row_index = 2,
                //	col_index = 3,
                //	value = "供應商名稱：玉美生技",
                //	type = XlsColumnType.Text
                //});
                //印表人
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 2,
                    col_index = 4,
                    value = "印表人：" + vendor[0].PASS_NA.ToString(),
                    type = XlsColumnType.Text
                });
                //訂單區間
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 3,
                    col_index = 1,
                    value = "訂單區間：" + SHIP_DATE,
                    type = XlsColumnType.Text
                });
                //訂單狀態
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 3,
                    col_index = 3,
                    value = "訂單狀態：" + ORDER_STATUS,
                    type = XlsColumnType.Text
                });
                //印表日期
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 3,
                    col_index = 4,
                    value = "印表日期：" + DateTime.Now.ToString("yyyy/MM/dd"),
                    type = XlsColumnType.Text
                });
                #endregion

                #region Sheet 設定
                string l_SheetName1 = "撿貨明細";
                l_xlsTool.XlsSheets.Add(new XlsSheet()
                {
                    SheetName = l_SheetName1,
                    isCreateHeader = false,
                    XlsColumns = l_cols,
                    XlsCustomCells = l_cells,
                    StartPoint = new Point(1, 5)
                });
                #endregion

                l_dt.TableName = l_SheetName1;
                try
                {
                    result.Add("MSG", doExpXlsResult(l_xlsTool, ReportKind.XLS));
                    result.Add("OK", "TRUE");

                    //return doExpXlsResult(l_xlsTool, ReportKind.XLS);

                }
                catch (Exception ex)
                {
                    result.Add("FALSE", "TRUE");
                    result.Add("MSG", ex.ToString());
                    //myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
                }
            }
            return new OkObjectResult(result);

        }

        #region 訂單確認信件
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
    <tr><td colspan = ""2""> 您的訂單編號{1} 訂單狀態 : {2}</td></tr> 
    {3}
    <tr class=""color""><td><a href = ""https://yumeisal.ksi.com.tw""> https://yumeisal.ksi.com.tw </a></td></tr>
    <tr><td><h5> 請由此連結登入<h5></td></tr>
    <tr><td> {5} </td></tr>
  <table>
</body>
</html>";
            return html;
        }
        #endregion

        #region 訂單狀態信件(出貨、完成)
        public string EmailHtml_OrderStatus()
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
    <tr><td colspan = ""2""> 您的訂單編號{1}  訂單狀態 : {2}</td></tr>   
    <tr class=""color""><td><a href = ""https://yumeisal.ksi.com.tw""> https://yumeisal.ksi.com.tw </a></td></tr>
    <tr><td><h5> 請由此連結登入<h5></td></tr>
    <tr><td> {4} </td></tr>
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

        #region excel匯出
        public IActionResult ExpXls([FromBody] SearchClass a_Search)
        {
            XlsTool l_xlsTool = new XlsTool();
            DBController l_dbc = new DBController();
            Hashtable l_ht = new Hashtable();

            return doExpXlsResult(l_xlsTool, ReportKind.XLS);
        }
        #endregion

        #region ImpMasterXls csv自定義匯入
        [System.Web.Http.HttpPost]
        public IActionResult ImpMasterXls([FromBody] SearchClass a_Search)
        {
            bool l_Succ = false; string l_Msg = "";
            DBController db = new DBController();
            Hashtable l_ht = new Hashtable();
            DataSet ds = new DataSet();
            List<Dictionary<string, object>> a_dic = new List<Dictionary<string, object>>();
            Dictionary<string, object> l_dic = new Dictionary<string, object>();
            String l_Filename = a_Search.FILE_NAME;
            //批次存檔用
            List<DeltaRow> listDetail = new List<DeltaRow>();

            string l_root = Path.GetFullPath("zTmpUp");

            string l_data_na = '\\' + l_Filename;
            string l_userid = "";
            string ErrMsg = "";//紀錄錯誤訊息
            bool status = true;
            l_userid = UserInfo.PassNo(Session);

            using (FileStream fs = new FileStream(l_root + l_data_na, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                //成功開啟excel
                //載入Excel檔案


                using (StreamReader sr = new StreamReader(fs, Encoding.GetEncoding(950), true))
                {

                    if (sr.EndOfStream)
                    {
                        l_Msg = "讀取完畢";
                        status = true;
                        l_Succ = true;
                    }
                    var ORDER_NO_ROW = 0;
                    var DELIVERY_NO_ROW = 0;
                    //var RECEIVE_ROW =0;
                    if (!sr.EndOfStream)
                    {
                        //List<string> title = new List<string>();
                        var title = sr.ReadLine().Split(",");
                        //找尋對應欄位位置 (a=欄位號碼)
                        for (var a = 0; a < title.Length; a++)
                        {
                            if (title[a] == "訂單編號")
                            {
                                ORDER_NO_ROW = a;
                            }
                            else if (title[a] == "託運單號")
                            {
                                DELIVERY_NO_ROW = a;
                            }
                            //else if (title[a] == "收件人")
                            //{
                            //    RECEIVE_ROW = a;
                            //}
                        }
                        //title.Add(sr.ReadLine());
                        //string[] title = csv.ReadLine().Split();
                    }
                    var ORDER_NO = "";
                    var DELIVERY_NO = "";
                    //var RECEIVE = "";
                    var data_row = 2;
                    while (!sr.EndOfStream)
                    {
                        var csvLine = sr.ReadLine();

                        var rows = csvLine.Split(',');
                        string check = csvLine != null || csvLine != "" ? csvLine.Replace(",", "") : "";
                        if (rows.Length > 0 && check != "")
                        {
                            ORDER_NO = rows[ORDER_NO_ROW];
                            DELIVERY_NO = rows[DELIVERY_NO_ROW];

                            //RECEIVE = rows[RECEIVE_ROW];
                            if (ORDER_NO == "")
                            {
                                ErrMsg += "第" + data_row + "列訂單編號欄位資料錯誤\n";
                                status = false;
                            }
                            if (DELIVERY_NO == "")
                            {
                                ErrMsg += "第" + data_row + "列託運單號欄位資料錯誤\n";
                                status = false;
                            }
                            else
                            {
                                //判斷單號開頭
                                //if (DELIVERY_NO.ToString().Split("、").Length > 1)
                                //{
                                //    var checkTrackNo = DELIVERY_NO.ToString().Split("、");
                                //    foreach (var item in checkTrackNo)
                                //    {
                                //        var index = item.IndexOf('6');
                                //        if (index != 0)
                                //        {
                                //            ErrMsg += "第" + data_row + "列託運單號欄位資料錯誤 單號開頭應為6\n";
                                //            status = true;
                                //        }
                                //    }
                                //}
                                //else

                                //var index = DELIVERY_NO.IndexOf('6');
                                //if (index != 0)
                                //{
                                //    ErrMsg += "第" + data_row + "列託運單號欄位資料錯誤 單號開頭應為6\n";
                                //    status = true;
                                //}
                                var index = DELIVERY_NO.Length;
                                if (index != 12)
                                {
                                    ErrMsg += "第" + data_row + "列託運單號欄位資料錯誤 單號長度要為12碼\n";
                                    status = true;
                                }
                            }
                            //if (RECEIVE == "")
                            //{
                            //    ErrMsg += "第" + data_row + "列收件人欄味資料錯誤\n";
                            //    status = false;
                            //}
                            DeltaRow temp_md = new DeltaRow
                            {
                                newRow = new Dictionary<string, object>()
                            };

                            //if ()
                            //{

                            //}
                            temp_md.newRow.Add("ORDER_NO", ORDER_NO);//訂單編號
                            temp_md.newRow.Add("DELIVERY_NO", DELIVERY_NO);//託運單號
                                                                           //temp_md.newRow.Add("RECEIVE", RECEIVE);//收件人
                                                                           //temp_md.newRow.Add("SHIP_DATE", cellValue_Ship_Date);//出貨日期
                            var check_order = false;
                            for (var i = 0; i < listDetail.Count; i++)
                            {
                                if (listDetail[i].newRow["ORDER_NO"].ToString() == ORDER_NO)
                                {
                                    listDetail[i].newRow["DELIVERY_NO"] += "," + DELIVERY_NO;
                                    check_order = true;
                                }
                            }
                            if (!check_order)
                            {
                                listDetail.Add(temp_md);
                            }

                        }
                        data_row++;
                    }
                }
                //批次存檔
                if (ErrMsg == "" && status == true)
                {
                    using (DbConnection conn = db.NewConnection())
                    {
                        //建立連線
                        DbTransaction trans;
                        //建立交易序
                        if (db.dataBaseType == DBController.DataBaseType.SQLServer)
                        {
                            trans = conn.BeginTransaction(IsolationLevel.ReadUncommitted);
                        }
                        else
                        {
                            trans = conn.BeginTransaction();
                        }

                        try
                        {
                            for (var i = 0; i < listDetail.Count; i++)
                            {
                                if (listDetail[i].newRow["ORDER_NO"].ToString() != "")
                                {
                                    //取得相對應的訂單資訊(查詢ORDER_NO)
                                    string get_order_no = @"
                                    SELECT M.ORDER_NO,M.TRADE_NO FROM GM_PUR_ORDER_HEAD M
                                    WHERE M.ORDER_NO = @ORDER_NO";
                                    l_ht.Clear();
                                    l_ht.Add("@ORDER_NO", new StructureSQLParameter(listDetail[i].newRow["ORDER_NO"], SqlDbType.NVarChar));
                                    int get_orderNo = db.FillToList<ORDER_DELIVERY>(get_order_no, l_ht).Count();
                                    if (get_orderNo > 0)
                                    {
                                        string insert_track_no = @"
                                        UPDATE GM_PUR_ORDER_HEAD SET TRACK_NO = @TRACK_NO
                                        WHERE ORDER_NO = @ORDER_NO";
                                        l_ht.Clear();
                                        l_ht.Add("@TRACK_NO", new StructureSQLParameter(listDetail[i].newRow["DELIVERY_NO"], SqlDbType.NVarChar));
                                        l_ht.Add("@ORDER_NO", new StructureSQLParameter(listDetail[i].newRow["ORDER_NO"], SqlDbType.NVarChar));
                                        db.DbExecuteNonQuery(insert_track_no, l_ht);
                                    }
                                    else
                                    {
                                        status = false;
                                        l_Msg += "並無此訂單編號：" + listDetail[i].newRow["ORDER_NO"] + "\n";
                                    }
                                }

                            }
                            if (status == true)
                            {
                                l_Succ = true;
                            }
                            else
                            {
                                l_Succ = false;
                            }
                            //l_Succ = true;
                        }
                        catch (Exception ex)
                        {
                            try { if (trans.Connection != null) trans.Rollback(); } catch (Exception) { }
                            l_Msg = ex.Message ?? "NullException";
                            //l_Msg = ex.Message == null ? "NullException" : ex.Message;
                            l_Succ = false;
                        }
                        finally
                        {
                            trans.Dispose();//釋放資源
                        }
                    }
                }
                else
                {
                    l_Msg = ErrMsg;
                    l_Succ = false;
                }
            }

            return doImportOKResult(l_Succ, l_Msg, l_dic);
        }
        #endregion
    }
}
