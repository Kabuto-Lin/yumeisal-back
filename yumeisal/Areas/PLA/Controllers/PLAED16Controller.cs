/* 
  程式名稱: 訂單查詢-NEW
  系統代號: PLAED16
  作    者: 廖才智
  日    期: 2022/10/20
  異動記錄:
  Date        PG         Memo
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
    public class PLAED16Controller : Controller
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
            public decimal TNAMT { get; set; }
            public decimal TAMT { get; set; }
            public decimal FREIGHT { get; set; }
            public string ORDER_NO { get; set; }
            public string BUYER_NAME { get; set; }

            public int COUPON_DISCOUNT { get; set; }
        }
        
        public class ORDER_DELIVERY
        {
            public int ORDER_NO { get; set; }
            public string TRACK_NO { get; set; }
        }
        public class LINE_DATA
        {
            public int PASS_NO { get; set; }
            public string ORDER_NO { get; set; }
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
            public decimal PRICE { get; set; }
            public decimal NAMT { get; set; }
            public decimal TAX { get; set; }
            public decimal AMT { get; set; }
            public decimal FREIGHT { get; set; }
        }
    }

    public class apiPLAED16Controller : MasterApiController, IApiController.MD
    {
        #region UrlHelper
        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;
        #endregion
        public apiPLAED16Controller(IWebHostEnvironment webHostEnvironment, IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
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
            //Searching += l_Master_Searching;
            return doInitResult();
        }
        void l_Master_Initialing(object sender, EventArgs e)
        {
            addOpData("ORDER_STATUS_LIST", "     SELECT code_no AS [KEY],code_txt AS [DESC] FROM SYSCOMMI  WHERE comm_no = 'ORDER_STATUS' AND code_no <> '98' UNION (SELECT '' AS [KEY], '請選擇' AS [DESC]) ");
            addOpData("DELIVERY_GROUP_LIST", @"SELECT DELIVERY_GROUP_ID AS [KEY], DELIVERY_GROUP_NAME AS [DESC] FROM GM_BAS_DELIVERY_GROUP WHERE ISNULL(DEL_CD,0) <> 1 UNION (SELECT 0 AS [KEY], '請選擇' AS [DESC] )");
            addOpData("DELIVERY_TYPE_LIST", @"  SELECT CODE_NO AS [KEY], CODE_TXT AS [DESC] FROM SYSCOMMI WHERE COMM_NO = 'SHIP_KIND' UNION (SELECT '' AS [KEY], '請選擇' AS [DESC])");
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
                if(NEW_ROW_STATUS  == "00"  )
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
                    //var freight = Convert.ToInt32(e.newRow["FREIGHT"]);
                    decimal freight = Convert.ToDecimal(e.newRow["FREIGHT"]);
                    decimal total = 0; // 明確宣告為 decimal
                    for (var i = 0; i < e.details[0].rows.Length; i++)
                    {
                        var ORIGIN_QTY = e.details[0].rows[i].oldRow["QTY_NEW"] == null ? e.details[0].rows[i].oldRow["QTY"] : e.details[0].rows[i].oldRow["QTY_NEW"];

                        // 取得數量與價格，並轉成 decimal
                        decimal itemQty = Convert.ToDecimal(e.details[0].rows[i].newRow["QTY_NEW"]);
                        decimal itemPrice = Convert.ToDecimal(e.details[0].rows[i].newRow["PRICE"]);

                        if (e.details[0].rows[i].newRow["QTY_NEW"].ToString() != ORIGIN_QTY.ToString())
                        {
                            var PRODUCT_ID = e.details[0].rows[i].newRow["PRODUCT_ID"];

                            // 每一筆明細計算時，建議也做一次四捨五入 (看你的商業邏輯，通常是單行小計先四捨五入)
                            total += Math.Round(itemQty * itemPrice, 0, MidpointRounding.AwayFromZero);

                            MSG += "產品編號：" + PRODUCT_ID + "購買數量變更為" + itemQty + "\n";
                        }
                        else
                        {
                            // 這裡也要改用 decimal 計算
                            total += Math.Round(itemQty * itemPrice, 0, MidpointRounding.AwayFromZero);
                        }
                    }
                    if (MSG != "")
                    {
                        l_Data_N["STATUS"] = "01";
                        e.newRow["TNAMT"] = total;
                        //e.newRow["TAMT"] = total + Convert.ToInt32(e.newRow["FREIGHT"]);
                        // 總金額四捨五入
                        e.newRow["TAMT"] = Math.Round(total + freight, 0, MidpointRounding.AwayFromZero);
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
                        SELECT S.pass_no,P.SHOP_NAME,M.ORDER_ID
FROM GM_PUR_ORDER_HEAD M
JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID or P.FARTHER_ID = S.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
                        string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                                          "您的訂單編號為：" + ORDER_ID + "的訂單資料\n" +
                                          MSG;

                        /*2024.02.27 增加有無信箱判斷-NesH*/
                        if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                        {
                            eh.SendMail();
                        }
                        for (var i = 0; i < pass_result.Count(); i++)
                        {
                            //var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[i].PASS_NO.ToString(), line_msg);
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
                SELECT DISTINCT D.code_txt AS COUPON_KIND_NAME,D.COUPON_DISCOUNT,D.COUPON_MEMO,(CASE O.IS_SPECIAL WHEN '1' THEN '是' ELSE '否' END ) AS IS_SPECIAL,
                S.PASS_NA  + (CASE ISNULL(S1.SHOP_BRANCH,'') WHEN '' THEN '' ELSE '(' +  S1.SHOP_BRANCH +')' END) AS SHOP_NAME,C2.code_txt AS ORDER_STATUS,
                CONVERT(varchar, H.SHIP_DATE, 111) AS SHIP_DATE , CONVERT(varchar, H.ORDER_DATE, 111) AS ORDER_DATE2,H.ORDER_DATE,
                H.ORDER_ID,H.ORDER_NO,H.VENDOR_ID,H.SHOP_ID,H.BUYER_COPR_NO,H.BUYER_NAME,H.TAMT,H.TAX_RATE,H.TAX_TYPE,H.TNAMT,H.FREIGHT,H.MEMO,H.STATUS,
				--H.PAYMENT_METHOD,
				CASE WHEN H.PAYMENT_METHOD != '10' THEN C3.code_txt ELSE C4.code_txt END AS PAYMENT
				,H.RECEIV_ADDR,H.RECEIV_CITY,H.RECEIV_COUNTRY,H.RECEIV_EMAIL,
				ISNULL(S1.SHOP_BNAME,'') + '-' +H.RECEIV_NAME RECEIV_NAME1,H.RECEIV_NAME,H.RECEIV_TEL,H.SHIP_ADDR,H.SHIP_CITY,H.SHIP_COUNTRY,H.PRE_SHIP_DATE,H.SHIP_EMAIL,H.SHIP_ID,H.SHIP_KIND,
				H.SHIP_NAME,H.SHIP_TEL,H.SHIP_TYPE,H.STATUS_DATE,H.TRACK_NO,H.TRADE_NO,
				H.TTAX,H.ACCEPTANCE_MEMO,H.CHECKED,H.CRT_DATE,H.CRT_NO,H.UPD_DATE,H.UPD_NO,H.DELIVERY_GROUP_ID,G.DELIVERY_GROUP_NAME
                FROM GM_PUR_ORDER_HEAD H
                LEFT JOIN (
                SELECT M.ORDER_ID,P.IS_SPECIAL FROM GM_PUR_ORDER_DETAIL M 
                LEFT JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = M.PRODUCT_ID
                WHERE P.IS_SPECIAL = 1
                ) O ON O.ORDER_ID = H.ORDER_ID
				LEFT JOIN GM_BAS_DELIVERY_GROUP G ON G.DELIVERY_GROUP_ID = H.DELIVERY_GROUP_ID
                LEFT JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
                LEFT JOIN SYSCOMMI C2 ON C2.comm_no = 'ORDER_STATUS' AND C2.code_no = H.STATUS
				LEFT JOIN SYSCOMMI C3 ON C3.comm_no = 'PAYMENT_METHOD' AND C3.code_no = H.PAYMENT_METHOD
				LEFT JOIN SYSCOMMI C4 ON C4.comm_no = 'PAYMENT_USE' AND C4.code_no = H.PAYMENT_USE
				JOIN GM_PUR_SHOP S1 ON S1.SHOP_ID = H.SHOP_ID
LEFT JOIN (
SELECT C3.code_txt,D.COUPON_DISCOUNT,D.ORDER_HEAD_ID,H.MEMO AS COUPON_MEMO
FROM GM_SAL_COUPON_D D 
JOIN GM_SAL_COUPON H ON H.COUPON_ID = D.COUPON_ID
JOIN SYSCOMMI C3 ON C3.COMM_NO = 'COUPON_KIND' AND C3.code_no = D.COUPON_KIND AND D.COUPON_KIND !='01')
D ON D.ORDER_HEAD_ID = H.ORDER_ID
                WHERE 1=1 AND H.STATUS != '98'
                ORDER BY H.ORDER_DATE DESC
            ");
            return new MasterClass()
            {
                tableName = "GM_PUR_ORDER_HEAD",
                isNoDataFirstLoad = true, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[] { "ORDER_ID" },
                notNullField = new string[] { },//不可空白欄位
                noEditButInsertField = new string[0] { },//不可編輯,但可新增欄位
                noEditField = new string[] { }, //不可編輯欄位 
                searchData = new SearchClass() { STATUS = "", }//查詢條件預設值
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
            public string ORDER_DATE_B { get; set; }
            public string ORDER_DATE_E { get; set; }
            public string SHIP_DATE { get; set; }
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
                l_SQL = l_SQL + "  AND (IsNull(H.ORDER_NO,'') like '%' + @ORDER_NO + '%') ";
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
                l_SQL = l_SQL + "  AND (IsNull(S.pass_na,'')+IsNull(S1.SHOP_BNAME,'') like '%' + @SHOP_NAME + '%')";

                e.ht.Add("@SHOP_NAME", new StructureSQLParameter(l_Search.SHOP_NAME, SqlDbType.NVarChar));
            }
            //訂單日
            if (!string.IsNullOrEmpty(l_Search.ORDER_DATE_B))
            {
                l_SQL = l_SQL + "  AND(IsNull(H.ORDER_DATE,'') >= @ORDER_DATE_B)";
                e.ht.Add("@ORDER_DATE_B", new StructureSQLParameter(l_Search.ORDER_DATE_B, SqlDbType.DateTime));
            }
            if (!string.IsNullOrEmpty(l_Search.ORDER_DATE_E))
            {
                l_SQL = l_SQL + "  AND(IsNull(H.ORDER_DATE,'') <= @ORDER_DATE_E)";
                e.ht.Add("@ORDER_DATE_E", new StructureSQLParameter(l_Search.ORDER_DATE_E, SqlDbType.DateTime));
            }
            //出貨日
            if (!string.IsNullOrEmpty(l_Search.SHIP_DATE_B))
            {
                l_SQL = l_SQL + "  AND(IsNull(H.SHIP_DATE,'') >= @SHIP_DATE_B)";
                e.ht.Add("@SHIP_DATE_B", new StructureSQLParameter(l_Search.SHIP_DATE_B, SqlDbType.DateTime));
            }
            if (!string.IsNullOrEmpty(l_Search.SHIP_DATE_E))
            {
                l_SQL = l_SQL + "  AND(IsNull(H.SHIP_DATE,'') <= @SHIP_DATE_E)";
                e.ht.Add("@SHIP_DATE_E", new StructureSQLParameter(l_Search.SHIP_DATE_E, SqlDbType.DateTime));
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

          
            if (a_delta.name == "PostExcelFromShipDate")
            {
                var excel_order_status = l_searchData["EXCEL_ORDER_STATUS"].ToString();
                string order_no = l_searchData["ORDER_NO"].ToString();
                string track_no = l_searchData["TRACK_NO"].ToString();
                string delivery_id = l_searchData["DELIVERY_ID"].ToString();
                string delivery_ship_kind = l_searchData["DELIVERY_SHIP_KIND"].ToString();
                string shop_name = l_searchData["SHOP_NAME"].ToString();
                string order_date_b = l_searchData["ORDER_DATE_B"].ToString() != "" ? Convert.ToDateTime(l_searchData["ORDER_DATE_B"].ToString()).ToString("yyyy-MM-dd") : "";
                string order_date_e = l_searchData["ORDER_DATE_E"].ToString() != "" ? Convert.ToDateTime(l_searchData["ORDER_DATE_E"].ToString()).ToString("yyyy-MM-dd") : "";
                string ship_date_b = l_searchData["SHIP_DATE_B"].ToString() != "" ? Convert.ToDateTime(l_searchData["SHIP_DATE_B"].ToString()).ToString("yyyy-MM-dd") : "";
                string ship_date_e = l_searchData["SHIP_DATE_E"].ToString() != "" ? Convert.ToDateTime(l_searchData["SHIP_DATE_E"].ToString()).ToString("yyyy-MM-dd") : "";
                //string date_simple = "2022-06-21";
                string sql = "";

                sql = @"SELECT H.ORDER_NO, 
                                 Convert(varchar,H.ORDER_DATE,111) AS ORDER_DATE, 
                                 
                                 SHOP.SHOP_NAME,H.RECEIV_NAME,H.RECEIV_TEL,H.RECEIV_CITY+H.RECEIV_COUNTRY+H.RECEIV_ADDR AS R_ADDR,
                                 C.CODE_TXT AS STATUS,
                                 CASE WHEN H.PAYMENT_METHOD != '10' THEN C2.code_txt ELSE C3.code_txt END AS PAY_METHOD,
                                 --C2.CODE_TXT AS PAY_METHOD,
                                 DG.DELIVERY_GROUP_NAME AS SHIP_KIND,
                                 PD.PRODUCT_NO, 
                                 ISNULL(PD.DISPLAY_NAME,PD.PRODUCT_NAME) AS DISPLAY_NAME,
                                 ISNULL(D.QTY_NEW,D.QTY) AS QTY,
                                 D.PRICE,  
                                 H.FREIGHT,
                                 R.REPLY_MEMO,R.MEMO,H.TRACK_NO,Convert(varchar,H.SHIP_DATE,111) AS SHIP_DATE
                                 ,Convert(nvarchar,CD.COUPON_DISCOUNT) AS COUPON_DISCOUNT,CM.COUPON_NAME
                                 ,H.MEMO AS ORDER_MEMO
                                 FROM GM_PUR_ORDER_HEAD H 
                                 LEFT JOIN GM_PUR_ORDER_DETAIL D ON D.ORDER_ID = H.ORDER_ID 
                                 LEFT JOIN GM_SAL_PRODUCT PD ON PD.PRODUCT_ID = D.PRODUCT_ID
                                 LEFT JOIN GM_SAL_PRODUCT_FORM PF ON PF.PRODUCT_ID = PD.PRODUCT_ID 
                                 --LEFT JOIN GM_SAL_VENDOR V ON V.VENDOR_ID = H.VENDOR_ID
                                 LEFT JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
                                 LEFT JOIN SYSCOMMI C ON C.COMM_NO = 'ORDER_STATUS' AND　C.CODE_NO = H.STATUS
                                 LEFT JOIN SYSCOMMI C2 ON C2.COMM_NO = 'PAYMENT_METHOD' AND　C2.CODE_NO = H.PAYMENT_METHOD
                                 LEFT JOIN SYSCOMMI C3 ON C3.comm_no = 'PAYMENT_USE' AND C3.code_no = H.PAYMENT_USE
                                 LEFT JOIN GM_BAS_DELIVERY_GROUP DG ON DG.DELIVERY_GROUP_ID = H.DELIVERY_GROUP_ID
                                 LEFT JOIN GM_PUR_SHOP SHOP ON SHOP.SHOP_ID = H.SHOP_ID
                                 LEFT JOIN GM_SAL_ORDER_REPLY R ON R.ORDER_ID = H.ORDER_ID
                                 LEFT JOIN GM_SAL_COUPON_D CD ON CD.ORDER_HEAD_ID = H.ORDER_ID
								 LEFT JOIN GM_SAL_COUPON CM ON CM.COUPON_ID = CD.COUPON_ID
                                 WHERE 1=1 
                                 AND H.STATUS IN ('10','11','20','90')
                                 ORDER BY  Convert(int,RIGHT(ORDER_NO, Len(ORDER_NO)-7))
";
                string dateSql = "";
                ht.Clear();
                if (order_no != null && order_no != "")
                {
                    dateSql = dateSql + "AND H.ORDER_NO like '%' + @order_no + '%'";
                    ht.Add("@order_no", new StructureSQLParameter(order_no, SqlDbType.NVarChar));
                }
                if (delivery_id != null && delivery_id != "0")
                {
                    dateSql = dateSql + "AND H.DELIVERY_GROUP_ID = @delivery_id ";
                    ht.Add("@delivery_id", new StructureSQLParameter(delivery_id, SqlDbType.NVarChar));
                }
                if (delivery_ship_kind != null && delivery_ship_kind != "")
                {
                    dateSql = dateSql + "AND DG.DELIVERY_SHIP_KIND = @delivery_ship_kind ";
                    ht.Add("@delivery_ship_kind", new StructureSQLParameter(delivery_ship_kind, SqlDbType.NVarChar));
                }
                if (shop_name != null && shop_name != "")
                {
                    dateSql = dateSql + "AND SHOP.SHOP_BNAME like '%' + @shop_name + '%'";
                    ht.Add("@shop_name", new StructureSQLParameter(shop_name, SqlDbType.NVarChar));
                }
                //出貨日
                if(!string.IsNullOrEmpty(ship_date_b))
                {
                    dateSql = dateSql + "  AND(IsNull(H.SHIP_DATE,'') >= @SHIP_DATE_B)";
                    ht.Add("@SHIP_DATE_B", new StructureSQLParameter(ship_date_b, SqlDbType.DateTime));
                }
                if(!string.IsNullOrEmpty(ship_date_e))
                {
                    dateSql = dateSql + "  AND(IsNull(H.SHIP_DATE,'') <= @SHIP_DATE_E)";
                    ht.Add("@SHIP_DATE_E", new StructureSQLParameter(ship_date_e, SqlDbType.DateTime));
                }
                //訂單日
                if(!string.IsNullOrEmpty(order_date_b))
                {
                    dateSql = dateSql + "  AND(IsNull(H.ORDER_DATE,'') >= @ORDER_DATE_B)";
                    ht.Add("@ORDER_DATE_B", new StructureSQLParameter(order_date_b, SqlDbType.DateTime));
                }
                if(!string.IsNullOrEmpty(order_date_e))
                {
                    dateSql = dateSql + "  AND(IsNull(H.ORDER_DATE,'') <= @ORDER_DATE_E)";
                    ht.Add("@ORDER_DATE_E", new StructureSQLParameter(order_date_e, SqlDbType.DateTime));
                }
                sql = sql.Replace("1=1", "1=1 " + dateSql);
                //ht.Add("@OrderState", new StructureSQLParameter(excel_order_status, SqlDbType.NVarChar));
                DataTable l_dt = dbc.FillDataTable(sql, ht);


                //加入序號、小計、總計欄位、訂單狀態設定

                l_dt.Columns.Add("INDEX");
                l_dt.Columns.Add("SUBTOTAL", typeof(Int32));
                l_dt.Columns.Add("TOTAL", typeof(Int32));
                
                l_dt.Columns["ORDER_DATE"].ReadOnly = false;
                l_dt.Columns["SHIP_DATE"].ReadOnly = false;

                //l_dt.Columns["R_ADDR"].ReadOnly = false;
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
                if(Rownum >= 1)
                {

                    for(int i = 0; i < Rownum; i++)
                    {
                        if(Convert.ToInt32(l_dt.Rows[i]["QTY"]) == 0 && i != Rownum && index != Rownum - 1)
                        {
                            l_dt.Rows[i].Delete();
                            l_dt.AcceptChanges();
                            Rownum--;
                        }
                        else if(Convert.ToInt32(l_dt.Rows[i]["QTY"]) == 0)
                        {
                            //最後一行剔除不將行數-1
                            l_dt.Rows[i].Delete();
                            l_dt.AcceptChanges();
                        }

                    }
                }

                if (Rownum >= 1)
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
                                if (col.ToString() == "SHIP_DATE" || col.ToString() == "ORDER_DATE" || col.ToString() == "RECEIV_NAME" || col.ToString() == "RECEIV_TEL" || col.ToString() == "R_ADDR" || col.ToString() == "STATUS" || col.ToString() == "PAY_METHOD" || col.ToString() == "SHIP_KIND" || col.ToString() == "TRACK_NO")
                                {

                                    if (l_dt.Rows[index][col].ToString() == l_dt.Rows[i][col].ToString())
                                    {
                                        if (l_dt.Rows[index]["ORDER_NO"].ToString() == l_dt.Rows[i]["ORDER_NO"].ToString())
                                        {
                                            if(col.ToString() == "ORDER_DATE")
                                            {
                                                l_dt.Rows[i][col] = DBNull.Value;
                                            }
                                            else
                                            {
                                                l_dt.Rows[i][col] = null;
                                            }
                                        } 
                                    }
                                    else
                                    {
                                        l_dt.Rows[i - 1]["INDEX"] = order_index;
                                        if(DBNull.Value.Equals(l_dt.Rows[i - 1]["PRICE"]))
                                        {
                                            l_dt.Rows[i - 1]["PRICE"] = 0;
                                        }
                                        if(DBNull.Value.Equals(l_dt.Rows[i - 1]["QTY"]))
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
                                if(DBNull.Value.Equals(l_dt.Rows[i - 1]["PRICE"]))
                                {
                                    l_dt.Rows[i - 1]["PRICE"] = 0;
                                }
                                if(DBNull.Value.Equals(l_dt.Rows[i - 1]["QTY"]))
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
                    DataRow newCouponRow = newDt.NewRow();
                    if (i != Rownum && newIndex != Rownum - 1)
                    {
                        newTotal += Convert.ToInt32(l_dt.Rows[i - 1]["SUBTOTAL"]);
                        var discount = Convert.IsDBNull(l_dt.Rows[i - 1]["COUPON_DISCOUNT"]) ? 0 : Convert.ToInt32(l_dt.Rows[i - 1]["COUPON_DISCOUNT"]);
                        //最後兩列計算運費與總計
                        if(l_dt.Rows[i]["INDEX"].ToString() == "1" && l_dt.Rows[newIndex]["INDEX"].ToString() == l_dt.Rows[i]["INDEX"].ToString())
                        {
                            //折扣
                            if(discount > 0)
                            {
                                for(int x = 0; x < Colnum; x++)
                                {
                                    if(x == 11)
                                    {
                                        newCouponRow[x] = l_dt.Rows[i - 1]["COUPON_NAME"] + "(折扣)";
                                    }
                                    else if(x == 12)
                                    {
                                        newCouponRow[x] = 1;
                                    }
                                    else if(x == 13)
                                    {
                                        newCouponRow[x] = l_dt.Rows[i - 1]["COUPON_DISCOUNT"];
                                    }
                                    else if(x == 14)
                                    {
                                        newCouponRow[x] = l_dt.Rows[i - 1]["COUPON_DISCOUNT"];
                                    }
                                    else
                                    {
                                        newCouponRow[x] = DBNull.Value;
                                    }
                                }
                                newDt.Rows.Add(newCouponRow);
                            }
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
                                    newRow[x] = newTotal + (Int32)newShipRow[14] - discount;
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
                        var discount = Convert.IsDBNull(l_dt.Rows[i - 1]["COUPON_DISCOUNT"]) ? 0 : Convert.ToInt32(l_dt.Rows[i - 1]["COUPON_DISCOUNT"]);
                        //折扣
                        if(discount > 0)
                        {
                            for(int x = 0; x < Colnum; x++)
                            {
                                if(x == 11)
                                {
                                    newCouponRow[x] = l_dt.Rows[i - 1]["COUPON_NAME"] + "(折扣)";
                                }
                                else if(x == 12)
                                {
                                    newCouponRow[x] = 1;
                                }
                                else if(x == 13)
                                {
                                    newCouponRow[x] = l_dt.Rows[i - 1]["COUPON_DISCOUNT"];
                                }
                                else if(x == 14)
                                {
                                    newCouponRow[x] = l_dt.Rows[i - 1]["COUPON_DISCOUNT"];
                                }
                                else
                                {
                                    newCouponRow[x] = DBNull.Value;
                                }
                            }
                            newDt.Rows.Add(newCouponRow);
                        }
                        //運費
                        for(int x = 0; x < Colnum; x++)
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
                                newRow[x] = newTotal + (Int32)newShipRow[14] - discount;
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
                l_cols.Add(new XlsColumn("SHIP_DATE", "訂單日期", XlsColumnType.DateTime));

                l_cols.Add(new XlsColumn("SHOP_NAME", "訂購店家"));
                l_cols.Add(new XlsColumn("RECEIV_NAME", "收件人"));
                l_cols.Add(new XlsColumn("RECEIV_TEL", "電話"));
                l_cols.Add(new XlsColumn("R_ADDR", "地址"));
                l_cols.Add(new XlsColumn("TRACK_NO", "託運單號"));

                //l_cols.Add(new XlsColumn("STATUS", "訂單狀態"));
                l_cols.Add(new XlsColumn("PAY_METHOD", "付款方式"));
                l_cols.Add(new XlsColumn("SHIP_KIND", "配送方式"));
                l_cols.Add(new XlsColumn("INDEX", "序號"));
                //l_cols.Add(new XlsColumn("PRODUCT_NO", "產品編號"));
                l_cols.Add(new XlsColumn("DISPLAY_NAME", "產品名稱"));
                l_cols.Add(new XlsColumn("QTY", "數量"));
                l_cols.Add(new XlsColumn("PRICE", "單價"));
                l_cols.Add(new XlsColumn("SUBTOTAL", "金額小計"));
                l_cols.Add(new XlsColumn("TOTAL", "總金額"));
                l_cols.Add(new XlsColumn("ORDER_MEMO", "備註"));
                //l_cols.Add(new XlsColumn("MEMO", "玉美回覆"));k
                #region 自訂欄位值
                List<XlsCustomCell> l_cells = new List<XlsCustomCell>();

                //取得報表表頭所需資料
                string strSql = @"SELECT * FROM SYSPASMI S WHERE S.VENDOR_ID <> 0";
                var vendor = dbc.FillToList<REPORT_INFO>(strSql, ht);
                //

                //string RP_START_DATE;
                //string RP_END_DATE;


                //供應商編號
                //l_cells.Add(new XlsCustomCell()
                //{
                //    row_index = 2,
                //    col_index = 1,
                //    value = "供應商編號：",
                //    type = XlsColumnType.Text
                //});
                //供應商名稱
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 2,
                    col_index = 7,
                    value = "供應商名稱：玉美生技",
                    type = XlsColumnType.Text
                });
                //印表人
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 2,
                    col_index = 14,
                    value = "印表人：" + UserInfo.getUserInfo(HttpContext.Session).PASS_NO,
                    type = XlsColumnType.Text
                });
                //訂單區間
                if(order_date_b != "" && order_date_e != "" && ship_date_b != "" && ship_date_e != "")
                {
                    l_cells.Add(new XlsCustomCell()
                    {
                        row_index = 3,
                        col_index = 1,
                        value = "出貨日區間：" + ship_date_b + "~" + ship_date_e,
                        type = XlsColumnType.Text
                    });
                    l_cells.Add(new XlsCustomCell()
                    {
                        row_index = 3,
                        col_index = 7,
                        value = "下單日區間：" + order_date_b + "~" + order_date_e,
                        type = XlsColumnType.Text
                    });
                }
                else if(order_date_b != "" && order_date_e != "")
                {
                    l_cells.Add(new XlsCustomCell()
                    {
                        row_index = 3,
                        col_index = 1,
                        value = "下單日區間：" + order_date_b + "~" + order_date_e,
                        type = XlsColumnType.Text
                    });
                }
                else if(ship_date_b != "" && ship_date_e != "")
                {
                    l_cells.Add(new XlsCustomCell()
                    {
                        row_index = 3,
                        col_index = 1,
                        value = "出貨日區間：" + ship_date_b + "~" + ship_date_e,
                        type = XlsColumnType.Text
                    });
                }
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
            else if(a_delta.name == "PostExcelMaster")
            {
                try
                {
                    var excel_order_status = l_searchData["EXCEL_ORDER_STATUS"].ToString();
                    string order_no = l_searchData["ORDER_NO"].ToString();
                    //string track_no = l_searchData["TRACK_NO"].ToString();
                    string delivery_id = l_searchData["DELIVERY_ID"].ToString();
                    string delivery_ship_kind = l_searchData["DELIVERY_SHIP_KIND"].ToString();
                    string shop_name = l_searchData["SHOP_NAME"].ToString();
                    string order_date_b = l_searchData["ORDER_DATE_B"].ToString() != "" ? Convert.ToDateTime(l_searchData["ORDER_DATE_B"].ToString()).ToString("yyyy-MM-dd") : "";
                    string order_date_e = l_searchData["ORDER_DATE_E"].ToString() != "" ? Convert.ToDateTime(l_searchData["ORDER_DATE_E"].ToString()).ToString("yyyy-MM-dd") : "";
                    string ship_date_b = l_searchData["SHIP_DATE_B"].ToString() != "" ? Convert.ToDateTime(l_searchData["SHIP_DATE_B"].ToString()).ToString("yyyy-MM-dd") : "";
                    string ship_date_e = l_searchData["SHIP_DATE_E"].ToString() != "" ? Convert.ToDateTime(l_searchData["SHIP_DATE_E"].ToString()).ToString("yyyy-MM-dd") : "";

                    string sql = @"
                SELECT DISTINCT 
 				H.ORDER_NO
				,ISNULL(S1.SHOP_BNAME,ISNULL(S1.SHOP_SNAME,S1.SHOP_NAME)) AS SHOP_NAME
				--,H.STATUS
                ,C2.code_txt AS STATUS
				,CASE WHEN H.PAYMENT_METHOD != '10' THEN C3.code_txt ELSE C4.code_txt END AS PAYMENT
				,CONVERT(varchar, H.SHIP_DATE, 111) AS SHIP_DATE
				,G.DELIVERY_GROUP_NAME AS SHIP_KIND
				--,CONVERT(varchar, H.CRT_DATE, 111) AS CRT_DATE
				,CONVERT(varchar, H.ORDER_DATE, 111) AS ORDER_DATE
                ,H.TAMT AS TOTAL
                FROM GM_PUR_ORDER_HEAD H
				LEFT JOIN GM_BAS_DELIVERY_GROUP G ON G.DELIVERY_GROUP_ID = H.DELIVERY_GROUP_ID
                LEFT JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
                LEFT JOIN SYSCOMMI C2 ON C2.comm_no = 'ORDER_STATUS' AND C2.code_no = H.STATUS
				LEFT JOIN SYSCOMMI C3 ON C3.comm_no = 'PAYMENT_METHOD' AND C3.code_no = H.PAYMENT_METHOD
				LEFT JOIN SYSCOMMI C4 ON C4.comm_no = 'PAYMENT_USE' AND C4.code_no = H.PAYMENT_USE
				JOIN GM_PUR_SHOP S1 ON S1.SHOP_ID = H.SHOP_ID
                WHERE 1=1 AND H.STATUS IN ('10','11','20','90')
                ORDER BY SHIP_DATE DESC
";
                    string dateSql = "";
                    ht.Clear();
                    #region 查詢條件
                    if(order_no != null && order_no != "")
                    {
                        dateSql = dateSql + "AND H.ORDER_NO like '%' + @order_no + '%'";
                        ht.Add("@order_no", new StructureSQLParameter(order_no, SqlDbType.NVarChar));
                    }
                    //if (track_no != null && track_no != "")
                    //{
                    //    dateSql = dateSql + "AND H.TRACK_NO like '%' + @track_no + '%'";
                    //    ht.Add("@track_no", new StructureSQLParameter(track_no, SqlDbType.NVarChar));
                    //}
                    if(delivery_id != null && delivery_id != "0")
                    {
                        dateSql = dateSql + "AND H.DELIVERY_GROUP_ID = @delivery_id ";
                        ht.Add("@delivery_id", new StructureSQLParameter(delivery_id, SqlDbType.NVarChar));
                    }
                    if(delivery_ship_kind != null && delivery_ship_kind != "")
                    {
                        dateSql = dateSql + "AND G.DELIVERY_SHIP_KIND = @delivery_ship_kind ";
                        ht.Add("@delivery_ship_kind", new StructureSQLParameter(delivery_ship_kind, SqlDbType.NVarChar));
                    }
                    if(shop_name != null && shop_name != "")
                    {
                        dateSql = dateSql + "AND S1.SHOP_NAME like '%' + @shop_name + '%'";
                        ht.Add("@shop_name", new StructureSQLParameter(shop_name, SqlDbType.NVarChar));
                    }
                    if(order_date_b != null && order_date_b != "")
                    {
                        dateSql = dateSql + "AND CONVERT(date, H.ORDER_DATE) >=CONVERT(date, @order_date_b) ";
                        ht.Add("@order_date_b", new StructureSQLParameter(order_date_b, SqlDbType.NVarChar));
                    }
                    if(order_date_e != null && order_date_e != "")
                    {
                        dateSql = dateSql + "AND CONVERT(date, H.ORDER_DATE) <= CONVERT(date,@order_date_e)  ";
                        ht.Add("@order_date_e", new StructureSQLParameter(order_date_e, SqlDbType.NVarChar));
                    }
                    if(ship_date_b != null && ship_date_b != "")
                    {
                        dateSql = dateSql + "AND CONVERT(date, H.SHIP_DATE) >=CONVERT(date, @ship_date_b) ";
                        ht.Add("@ship_date_b", new StructureSQLParameter(ship_date_b, SqlDbType.NVarChar));
                    }
                    if(ship_date_e != null && ship_date_e != "")
                    {
                        dateSql = dateSql + "AND CONVERT(date, H.SHIP_DATE) <= CONVERT(date,@ship_date_e)  ";
                        ht.Add("@ship_date_e", new StructureSQLParameter(ship_date_e, SqlDbType.NVarChar));
                    }
                    sql = sql.Replace("1=1", "1=1 " + dateSql);
                    ht.Add("@OrderState", new StructureSQLParameter(excel_order_status, SqlDbType.NVarChar));
                    #endregion

                    DataTable l_dt = dbc.FillDataTable(sql, ht);

                    XlsTool l_xlsTool = new XlsTool();
                    l_xlsTool.DataSource = l_dt;
                    l_xlsTool.isUseTemplate = true;
                    l_xlsTool.TemplateFileName = "對帳清單無明細.xlsx";
                    l_xlsTool.SaveFileName = "對帳清單無明細";
                    l_xlsTool.isXlsColumns = false;

                    List<XlsColumn> l_cols = new List<XlsColumn>();
                    l_cols.Add(new XlsColumn("ORDER_NO", "訂單編號"));
                    l_cols.Add(new XlsColumn("SHOP_NAME", "訂購店家"));
                    l_cols.Add(new XlsColumn("STATUS", "訂單狀態"));
                    l_cols.Add(new XlsColumn("PAYMENT", "付款方式"));
                    l_cols.Add(new XlsColumn("SHIP_DATE", "出貨日期", XlsColumnType.DateTime));
                    l_cols.Add(new XlsColumn("SHIP_KIND", "配送方式"));
                    l_cols.Add(new XlsColumn("ORDER_DATE", "訂單日期", XlsColumnType.DateTime));
                    //l_cols.Add(new XlsColumn("RECEIV_NAME", "收件人"));
                    //l_cols.Add(new XlsColumn("RECEIV_TEL", "電話"));
                    //l_cols.Add(new XlsColumn("R_ADDR", "地址"));
                    //l_cols.Add(new XlsColumn("TRACK_NO", "託運單號"));
                    //l_cols.Add(new XlsColumn("STATUS", "訂單狀態"));
                    //l_cols.Add(new XlsColumn("INDEX", "序號"));
                    //l_cols.Add(new XlsColumn("PRODUCT_NO", "產品編號"));
                    //l_cols.Add(new XlsColumn("DISPLAY_NAME", "產品名稱"));
                    //l_cols.Add(new XlsColumn("QTY", "數量"));
                    //l_cols.Add(new XlsColumn("PRICE", "單價"));
                    //l_cols.Add(new XlsColumn("SUBTOTAL", "金額小計"));
                    l_cols.Add(new XlsColumn("TOTAL", "總金額"));
                    //l_cols.Add(new XlsColumn("REPLY_MEMO", "驗收狀況說明"));
                    //l_cols.Add(new XlsColumn("MEMO", "玉美回覆"));

                    #region 自訂欄位值
                    List<XlsCustomCell> l_cells = new List<XlsCustomCell>();
                    //供應商名稱
                    l_cells.Add(new XlsCustomCell()
                    {
                        row_index = 2,
                        col_index = 1,
                        value = "供應商名稱：" + "玉美生技",
                        type = XlsColumnType.Text
                    });
                    //印表人
                    l_cells.Add(new XlsCustomCell()
                    {
                        row_index = 2,
                        col_index = 9,
                        value = "印表人：" + UserInfo.getUserInfo(HttpContext.Session).PASS_NO,
                        type = XlsColumnType.Text
                    });
                    //訂單區間
                    if(order_date_b != "" && order_date_e != "" && ship_date_b != "" && ship_date_e != "")
                    {
                        l_cells.Add(new XlsCustomCell()
                        {
                            row_index = 3,
                            col_index = 1,
                            value = "出貨日區間：" + ship_date_b + "~" + ship_date_e,
                            type = XlsColumnType.Text
                        });
                        l_cells.Add(new XlsCustomCell()
                        {
                            row_index = 3,
                            col_index = 5,
                            value = "下單日區間：" + order_date_b + "~" + order_date_e,
                            type = XlsColumnType.Text
                        });
                    }
                    else if(order_date_b != "" && order_date_e != "")
                    {
                        l_cells.Add(new XlsCustomCell()
                        {
                            row_index = 3,
                            col_index = 1,
                            value = "下單日區間：" + order_date_b + "~" + order_date_e,
                            type = XlsColumnType.Text
                        });
                    }
                    else if(ship_date_b != "" && ship_date_e != "")
                    {
                        l_cells.Add(new XlsCustomCell()
                        {
                            row_index = 3,
                            col_index = 1,
                            value = "出貨日區間：" + ship_date_b + "~" + ship_date_e,
                            type = XlsColumnType.Text
                        });
                    }

                    //印表日期
                    l_cells.Add(new XlsCustomCell()
                    {
                        row_index = 3,
                        col_index = 9,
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
                    result.Add("MSG", doExpXlsResult(l_xlsTool, ReportKind.XLS));
                    result.Add("OK", "TRUE");
                }
                catch(Exception ex)
                {
                    result.Add("FALSE", "TRUE");
                    result.Add("MSG", ex.ToString());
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
    <tr class=""color""><td><a href = ""{4}""> {4} </a></td></tr>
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
    <tr class=""color""><td><a href = ""{3}""> {3} </a></td></tr>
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
                    var RECEIVE_ROW = 0;
                    if (!sr.EndOfStream)
                    {
                        //List<string> title = new List<string>();
                        var title = sr.ReadLine().Split(",");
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
                            else if (title[a] == "收件人")
                            {
                                RECEIVE_ROW = a;
                            }
                        }
                        //title.Add(sr.ReadLine());
                        //string[] title = csv.ReadLine().Split();
                    }
                    int i = 0;
                    var ORDER_NO = "";
                    var DELIVERY_NO = "";
                    var RECEIVE = "";
                    while (!sr.EndOfStream)
                    {
                        var csvLine = sr.ReadLine();
                        var rows = csvLine.Split(",");
                        string check = csvLine != null || csvLine == "" ? csvLine.Replace(",", "") : "";
                        if(rows.Length > 0 && check != "")
                        {
                            ORDER_NO = rows[ORDER_NO_ROW];
                            DELIVERY_NO = rows[DELIVERY_NO_ROW];
                            RECEIVE = rows[RECEIVE_ROW];
                            if (ORDER_NO == "")
                            {
                                ErrMsg += "訂單編號欄位資料錯誤\\n";
                                status = true;
                            }
                            if (DELIVERY_NO == "")
                            {
                                ErrMsg += "託運單號欄位資料錯誤\\n";
                                status = true;
                            }
                            if (RECEIVE == "")
                            {
                                ErrMsg += "收件人欄味資料錯誤\\n";
                                status = true;
                            }
                            DeltaRow temp_md = new DeltaRow
                            {
                                newRow = new Dictionary<string, object>()
                            };

                            temp_md.newRow.Add("ORDER_NO", ORDER_NO);//訂單編號
                            temp_md.newRow.Add("DELIVERY_NO", DELIVERY_NO);//託運單號
                            temp_md.newRow.Add("RECEIVE", RECEIVE);//收件人
                                                                   //temp_md.newRow.Add("SHIP_DATE", cellValue_Ship_Date);//出貨日期

                            listDetail.Add(temp_md);
                        }
                        
                    }
                }
                #region EXCEL匯入-收集資料
                //using (ExcelPackage ep = new ExcelPackage(fs))
                //{
                //    ExcelWorksheet sheet = ep.Workbook.Worksheets[0];//取得Sheet1
                //    int startRowNumber = sheet.Dimension.Start.Row;//起始列編號，從1算起
                //    int endRowNumber = sheet.Dimension.End.Row;//結束列編號，從1算起
                //    int startColumn = sheet.Dimension.Start.Column;//開始欄編號，從1算起
                //    int endColumn = sheet.Dimension.End.Column;//結束欄編號，從1算起
                //    startRowNumber = 2;//第一列標題 

                //    //讀取資料
                //    #region 欄位初始化定義
                //    string col_na = "";
                //    int invnchk_order_no = -1;//MIS單號
                //    int invnchk_delivery_no = -1;//黑貓單號
                //    int invnchk_receive = -1;//收件人
                //    int invnchk_ship_date = -1;//出貨日期

                //    #endregion

                //    //3.匯入資料
                //    #region 判斷標題欄位位置
                //    for (int i = 1; i >= startColumn && i <= endColumn; i++)
                //    {
                //        col_na = sheet.Cells[1, i].Value.ToString();
                //        switch (col_na)
                //        {
                //            case "訂單編號":
                //                invnchk_order_no = i;
                //                break;
                //            case "託運單號":
                //                invnchk_delivery_no = i;
                //                break;
                //            case "收件人":
                //                invnchk_receive = i;
                //                break;
                //            case "出貨日":
                //                invnchk_ship_date = i;
                //                break;
                //            default:
                //                break;
                //        }
                //    }
                //    #endregion

                //    #region 判斷null/空白 及 匯入資料
                //    string cellValue_Order_No = "";//MIS單號
                //    string cellValue_Delivery_No = "";//黑貓單號
                //    string cellValue_Receive = "";//收件人
                //    string cellValue_Ship_Date = "";//出貨日期

                //    for (int currentRow = 2; currentRow <= endRowNumber; currentRow++)
                //    {
                //        ExcelRange range = sheet.Cells[currentRow, startColumn, currentRow, endColumn];//抓出目前的Excel列
                //        if (range.Any(c => !string.IsNullOrEmpty(c.Text)) == false)//這是一個完全空白列(使用者用Delete鍵刪除動作)
                //        {
                //            continue;//略過此列
                //        }

                //        //取得欄位資料
                //        #region null判斷及空白清除
                //        if (invnchk_order_no != -1)//MIS單號
                //        {
                //            cellValue_Order_No = sheet.Cells[currentRow, invnchk_order_no] == null ? "" : sheet.Cells[currentRow, invnchk_order_no].Text;
                //            cellValue_Order_No = cellValue_Order_No.Trim(); // 清除左右空白 
                //        }
                //        if (invnchk_delivery_no != -1)//黑貓單號
                //        {
                //            cellValue_Delivery_No = sheet.Cells[currentRow, invnchk_delivery_no] == null ? "" : sheet.Cells[currentRow, invnchk_delivery_no].Text;
                //            cellValue_Delivery_No = cellValue_Delivery_No.Trim(); // 清除左右空白 
                //        }
                //        if (invnchk_receive != -1)//收件人
                //        {
                //            cellValue_Receive = sheet.Cells[currentRow, invnchk_receive] == null ? "" : sheet.Cells[currentRow, invnchk_receive].Text;
                //            cellValue_Receive = cellValue_Receive.Trim(); // 清除左右空白 
                //        }
                //        if (invnchk_ship_date != -1)//出貨日期
                //        {
                //            cellValue_Ship_Date = sheet.Cells[currentRow, invnchk_ship_date] == null ? "" : sheet.Cells[currentRow, invnchk_ship_date].Text;
                //            cellValue_Ship_Date = cellValue_Ship_Date.Trim(); // 清除左右空白 
                //        }

                //        #endregion

                //        #region 欄位驗證
                //        //MIS單號
                //        if (cellValue_Order_No == "")
                //        {
                //            ErrMsg += "列號" + currentRow + "[訂單編號]不可空白 <br>";
                //        }
                //        //黑貓單號
                //        if (cellValue_Delivery_No == "")
                //        {
                //            ErrMsg += "列號" + currentRow + "[託運單號]不可空白 <br>";
                //        }
                //        //收件人
                //        if (cellValue_Receive == "")
                //        {
                //            ErrMsg += "列號" + currentRow + "[收件人]不可空白 <br>";
                //        }
                //        //出貨日期
                //        if (cellValue_Ship_Date == "")
                //        {
                //            ErrMsg += "列號" + currentRow + "[出貨日]不可空白 <br>";
                //        }

                //        #endregion

                //        #region 存檔用欄位
                //        DeltaRow temp_md = new DeltaRow
                //        {
                //            newRow = new Dictionary<string, object>()
                //        };

                //        temp_md.newRow.Add("ORDER_NO", cellValue_Order_No);//MIS單號
                //        temp_md.newRow.Add("DELIVERY_NO", cellValue_Delivery_No);//黑貓單號
                //        temp_md.newRow.Add("RECEIVE", cellValue_Receive);//收件人
                //        temp_md.newRow.Add("SHIP_DATE", cellValue_Ship_Date);//出貨日期

                //        listDetail.Add(temp_md);
                //        #endregion
                //    }
                //    #endregion

                //    l_Msg = ErrMsg;
                //    l_Succ = (ErrMsg != "") ? false : true;
                //}
                #endregion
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
                                    if (get_orderNo > 0 )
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
            }

            return doImportOKResult(l_Succ, l_Msg, l_dic);
        }
        #endregion
    }
}
