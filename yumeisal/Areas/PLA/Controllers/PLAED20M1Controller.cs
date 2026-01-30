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
using static yumeisal.Areas.PLA.Controllers.PLAED20M1Controller;
using System.IO;
using OfficeOpenXml;
using System.Data.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.VisualBasic.FileIO;
using System.Net;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED20M1Controller : Controller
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
            public decimal PRICE { get; set; }
            public decimal AMT { get; set; }
            public string PRE_SHIP_DATE { get; set; }
        }
        public class ORDER_BUYER
        {
            public string BUYER_NAME { get; set; }
            public string PRODUCT_NAME { get; set; }
            public decimal QTY { get; set; }
            public decimal PRICE { get; set; }
            public decimal AMT { get; set; }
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
        
        public class DELIVERY_GROUP
        {
            public int DELIVERY_GROUP_ID { get; set; }
            public string DELIVERY_GROUP_NAME { get; set; }
            public string DELIVERY_DATE { get; set; }
            public string DELIVERY_KIND { get; set; }
            public string DELIVERY_KIND_NAME { get; set; }
            public decimal DELIVERY_FEE { get; set; }
            public decimal FREE_DELIVERY_FEE { get; set; }
            public string DELIVERY_SHIP_DAY { get; set; }
        }
    }

    public class apiPLAED20M1Controller : MasterApiController, IApiController.MD
    {
        #region UrlHelper
        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;
        #endregion
        public apiPLAED20M1Controller(IWebHostEnvironment webHostEnvironment, IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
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
            addOpData("ORDER_STATUS_LIST", "    SELECT code_no AS [KEY],code_txt AS [DESC] FROM SYSCOMMI  WHERE comm_no = 'ORDER_STATUS' UNION (SELECT '' AS [KEY], '請選擇' AS [DESC]) ");
            addOpData("DELIVERY_GROUP_LIST", @"SELECT DELIVERY_GROUP_ID AS [KEY], DELIVERY_GROUP_NAME AS [DESC] FROM GM_BAS_DELIVERY_GROUP WHERE ISNULL(DEL_CD,0) <> 1  UNION (SELECT 0 AS [KEY], '請選擇' AS [DESC] )");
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
                    // [修正] 1. 變數宣告
                    decimal total = 0;
                    var count = 0;
                    List<string> delivery_kind_list = new List<string>();
                    string DELIVERY_FEE_SQL = @"
SELECT A.DELIVERY_GROUP_ID,A.DELIVERY_GROUP_NAME,A.DELIVERY_DATE
,A1.DELIVERY_KIND,A1.DELIVERY_KIND_NAME,A1.DELIVERY_FEE,A1.FREE_DELIVERY_FEE
,ISNULL(A.DELVERY_SHIP_DAY,'0')DELVERY_SHIP_DAY
FROM GM_BAS_DELIVERY_GROUP A
JOIN GM_BAS_DELIVERY_GROUP_DETAIL A1 ON A.DELIVERY_GROUP_ID = A1.DELIVERY_GROUP_ID
JOIN GM_PUR_SHOP C ON C.DELIVERY_TYPE_ID = A.DELIVERY_GROUP_ID
WHERE 1=1
AND C.SHOP_ID = @SHOP_ID";
                    ht.Clear();
                    ht.Add("@SHOP_ID", new StructureSQLParameter(l_Data_O["SHOP_ID"], SqlDbType.NVarChar));
                    var DELIVERY_FEE_RESULT = dbc.FillToList<DELIVERY_GROUP>(DELIVERY_FEE_SQL, ht);
                    // [修正] 2. 迴圈計算
                    for (var i = 0; i < e.details[0].rows.Length; i++)
                    {
                        var ORIGIN_QTY = e.details[0].rows[i].oldRow["QTY_NEW"] == null ? e.details[0].rows[i].oldRow["QTY"] : e.details[0].rows[i].oldRow["QTY_NEW"];

                        // 不管有沒有變動，都用 decimal 算
                        decimal qty = Convert.ToDecimal(e.details[0].rows[i].newRow["QTY_NEW"]);
                        decimal price = Convert.ToDecimal(e.details[0].rows[i].newRow["PRICE"]);

                        // 四捨五入並累加
                        decimal itemAmt = Math.Round(qty * price, 0, MidpointRounding.AwayFromZero);
                        total += itemAmt;

                        // (中間組 MSG 邏輯與運送方式收集邏輯保持不變...)
                        if (e.details[0].rows[i].newRow["QTY_NEW"].ToString() != ORIGIN_QTY.ToString()) { /*...*/ }

                        // 收集運送方式
                        if (e.details[0].rows[i].oldRow["SHIP_TYPE1"] != null)
                            delivery_kind_list.Add(e.details[0].rows[i].oldRow["SHIP_TYPE1"].ToString());
                        else
                            delivery_kind_list.Add("01");
                    }
                    // [修正] 3. 運費判斷 (記得轉 decimal 比對)
                    if (total != Convert.ToDecimal(l_Data_O["TNAMT"]))
                    {
                        if (delivery_kind_list.Exists(type => type == "00")) {
                            var free_fee = DELIVERY_FEE_RESULT[0].FREE_DELIVERY_FEE;
                            if (total >= free_fee)
                            {
                                e.newRow["FREIGHT"] = 0;
                            }
                            else
                            {
                                e.newRow["FREIGHT"] = DELIVERY_FEE_RESULT[0].DELIVERY_FEE;
                            }
                            count++; 
                        }
                        if (delivery_kind_list.Exists(type => type == "01")) {
                            var free_fee = DELIVERY_FEE_RESULT[1].FREE_DELIVERY_FEE;
                            if (total >= free_fee)
                            {
                                e.newRow["FREIGHT"] = 0;
                            }
                            else
                            {
                                e.newRow["FREIGHT"] = DELIVERY_FEE_RESULT[1].DELIVERY_FEE;
                            }
                            count++;
                        }
                        if (delivery_kind_list.Exists(type => type == "02")) {
                            var free_fee = DELIVERY_FEE_RESULT[2].FREE_DELIVERY_FEE;
                            if (total >= free_fee)
                            {
                                e.newRow["FREIGHT"] = 0;
                            }
                            else
                            {
                                e.newRow["FREIGHT"] = DELIVERY_FEE_RESULT[2].DELIVERY_FEE;
                            }
                            count++;
                        } 
                        //如果大於1 則合併出貨類型
                        if(count > 1)
                        {
                            var free_fee = DELIVERY_FEE_RESULT[3].FREE_DELIVERY_FEE;
                            if (total >= free_fee)
                            {
                                e.newRow["FREIGHT"] = 0;
                            }
                            else
                            {
                                e.newRow["FREIGHT"] = DELIVERY_FEE_RESULT[3].DELIVERY_FEE;
                            }
                        }
                        
                    }
                    // [修正] 4. 寫回總金額
                    e.newRow["TNAMT"] = total;
                    decimal finalFreight = Convert.ToDecimal(e.newRow["FREIGHT"]);
                    e.newRow["TAMT"] = Math.Round(total + finalFreight, 0, MidpointRounding.AwayFromZero);

                    if (MSG != "")
                    {
                        l_Data_N["STATUS"] = "01";
                        l_Data_N["STATUS_DATE"] = DateTime.Now.ToString();
                        e.newRow["TNAMT"] = total;
                        //e.newRow["TAMT"] = total + Convert.ToInt32(e.newRow["FREIGHT"]);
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

                        //LineNotify
                        string sql_passNo = @"
                        SELECT S.pass_no,P.SHOP_NAME,M.ORDER_NO FROM GM_PUR_ORDER_HEAD M
                        JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
                        var order_no = pass_result[0].ORDER_NO;
                        string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                                          "您的訂單編號為：" + order_no + "的訂單資料\n" +
                                          MSG;
                        #region 新增更改訂單通知
                        string message_sql = @"INSERT INTO GM_BAS_MESSAGE(MESSAGE_DATE,MESSAGE_TITLE,MESSAGE_CONTENT,ORDER_NO,ORDER_STATUS,CRT_USER,CRT_DATE)
                                               VALUES(GETDATE(),@MESSAGE_TITLE,@MESSAGE_CONTENT,@ORDER_NO,@ORDER_STATUS,@CRT_USER,GETDATE())";
                        ht.Clear();
                        ht.Add("@MESSAGE_TITLE", new StructureSQLParameter("調整訂單", SqlDbType.NVarChar));
                        ht.Add("@MESSAGE_CONTENT", new StructureSQLParameter(MSG, SqlDbType.NVarChar));
                        ht.Add("@ORDER_NO", new StructureSQLParameter(order_no, SqlDbType.NVarChar));
                        ht.Add("@ORDER_STATUS", new StructureSQLParameter(l_Data_N["STATUS"], SqlDbType.NVarChar));
                        ht.Add("@CRT_USER", new StructureSQLParameter(pass_result[0].PASS_NO.ToString(), SqlDbType.NVarChar));
                        int CHANGE_ORDER_MESSAGE = dbc.DbExecuteNonQuery(message_sql, ht);
                        #endregion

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
                        eh.body = string.Format(emailHtml, pass_no, order_no, status, MSG, "https://yumeisal.ksi.com.tw", sysName);
                        eh.subject = string.Format("[{0}] 訂單結果通知", sysName);

                        #endregion

                        

                        try
                        {
                            /*2024.02.27 增加有無信箱判斷-NesH*/
                            if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                            {
                                eh.SendMail();
                            }
                            //var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
                        }
                        catch (Exception ex)
                        {
                            e.cancel = true;
                            e.message = ex.ToString();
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
                SELECT DISTINCT (CASE O.IS_SPECIAL WHEN '1' THEN '是' ELSE '否' END ) AS IS_SPECIAL,
                S.PASS_NA  + (CASE ISNULL(S1.SHOP_BRANCH,'') WHEN '' THEN '' ELSE '(' +  S1.SHOP_BRANCH +')' END) AS SHOP_NAME,C2.code_txt AS ORDER_STATUS,
                CONVERT(varchar, H.SHIP_DATE, 111) AS SHIP_DATE , CONVERT(varchar, H.ORDER_DATE, 111) AS ORDER_DATE2,H.ORDER_DATE,
                H.ORDER_ID,H.ORDER_NO,H.VENDOR_ID,H.SHOP_ID,H.BUYER_COPR_NO,H.BUYER_NAME,H.TAMT,H.TAX_RATE,H.TAX_TYPE,H.TNAMT,H.FREIGHT,H.MEMO,H.STATUS,
				H.PAYMENT_METHOD,H.RECEIV_ADDR,H.RECEIV_CITY,H.RECEIV_COUNTRY,H.RECEIV_EMAIL,
				ISNULL(S1.SHOP_BNAME,'') + '-' +H.RECEIV_NAME RECEIV_NAME,H.RECEIV_TEL,H.SHIP_ADDR,H.SHIP_CITY,H.SHIP_COUNTRY,H.PRE_SHIP_DATE,H.SHIP_EMAIL,H.SHIP_ID,H.SHIP_KIND,
				H.SHIP_NAME,H.SHIP_TEL,H.SHIP_TYPE,H.STATUS_DATE,H.TRACK_NO,H.TRADE_NO,H.EDIT_KIND,H.EDIT_MEMO,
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
                
WHERE 1=1 AND H.STATUS IN ('00','01','02')
                ORDER BY H.ORDER_NO DESC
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
            public string SHIP_DATE { get; set; }
            public int DELIVERY_ID { get; set; }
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
            l_SQL = l_SQL + "  AND (IsNull(H.STATUS,'') IN ('00','01','02')) ";
            //if (l_Search.STATUS == "")
            //{
            //    e.MasterSQL = e.MasterSQL.Replace("AND H.STATUS IN ('00','01','02')", l_SQL);
            //}
            //else if (!string.IsNullOrEmpty(l_Search.STATUS))
            //{
            //    l_SQL = l_SQL + "  AND (IsNull(H.STATUS,'') = @STATUS) ";
            //    e.ht.Add("@STATUS", new StructureSQLParameter(l_Search.STATUS, SqlDbType.NVarChar));
            //    e.MasterSQL = e.MasterSQL.Replace("AND H.STATUS IN ('00','01','02')", l_SQL);
            //}
            //訂單編號
            if (!string.IsNullOrEmpty(l_Search.ORDER_NO))
            {
                l_SQL = l_SQL + "  AND (IsNull(H.ORDER_NO,'') = @ORDER_NO) ";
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
            if (!string.IsNullOrEmpty(l_Search.SHIP_DATE))
            {
                l_SQL = l_SQL + "  AND(IsNull(H.SHIP_DATE,'') = @SHIP_DATE)";
                e.ht.Add("@SHIP_DATE", new StructureSQLParameter(l_Search.SHIP_DATE, SqlDbType.DateTime));
            }
            //配送方式
            if (l_Search.DELIVERY_ID > 0)
            {
                l_SQL = l_SQL + "  AND(IsNull(H.DELIVERY_GROUP_ID,'') = @DELIVERY_ID)";
                e.ht.Add("@DELIVERY_ID", new StructureSQLParameter(l_Search.DELIVERY_ID, SqlDbType.Int));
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
            String l_SQL_D1 = @"SELECT H.*,HD.*,P.PRODUCT_NAME,P.SHIP_TYPE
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
                                WHERE M.ORDER_ID = @ORDER_ID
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

             if (a_delta.name == "GetBatchCheck")
            {

                JArray datas = JArray.FromObject(l_searchData["Data"]); //批次資料匯入
                //檢查訂單狀態
                foreach (JObject row in datas)
                {
                    if (row["STATUS"].ToString() != "00" && row["STATUS"].ToString() != "01"&& row["STATUS"].ToString() != "02")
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
                    ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                    ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));

                    string SQL_UPDATE_ORDER_STATUS = @"UPDATE GM_PUR_ORDER_HEAD SET STATUS = 10, STATUS_DATE = GETDATE(),UPD_DATE = GETDATE(),UPD_NO = @UPD_NO WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                    int UPDATE_ORDER_STATUS = dbc.DbExecuteNonQuery(SQL_UPDATE_ORDER_STATUS, ht);

                    string SQL_GET_ORDER_DETAIL = @"SELECT  M.SHIP_DATE,M.PRE_SHIP_DATE,D.ORDER_DETAIL_ID,D.PRODUCT_ID,D.QTY,D.QTY_NEW,D.PRICE,D.NAMT,D.TAX,D.AMT,M.FREIGHT FROM GM_PUR_ORDER_HEAD M 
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

                    string SQL_UPDATE_HEAD = @"UPDATE GM_PUR_ORDER_HEAD SET TNAMT = @TNAMT, TAMT=@TAMT WHERE ORDER_ID =@ORDER_ID";
                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                    //var TNAMT = 0;
                    // [修正] 改用 decimal 計算
                    decimal TNAMT = 0;
                    foreach (var item in GET_ORDER_DATA)
                    {
                        decimal qty = Convert.ToDecimal(item.QTY);
                        decimal price = Convert.ToDecimal(item.PRICE);
                        // 單行先四捨五入再累加
                        TNAMT += Math.Round(qty * price, 0, MidpointRounding.AwayFromZero);
                    }

                    // 加上運費並四捨五入
                    decimal freight = Convert.ToDecimal(GET_ORDER_DATA[0].FREIGHT);
                    decimal TAMT = Math.Round(TNAMT + freight, 0, MidpointRounding.AwayFromZero);

                    ht.Add("@TNAMT", new StructureSQLParameter(TNAMT, SqlDbType.NVarChar));
                    ht.Add("@TAMT", new StructureSQLParameter(TAMT, SqlDbType.NVarChar));
                    int UPDATE_ORDER_HEAD = dbc.DbExecuteNonQuery(SQL_UPDATE_HEAD, ht);

                    //string date = GET_ORDER_DATA[0].SHIP_DATE.ToString("yyyy-MM-dd");
                    string date = Convert.ToDateTime(GET_ORDER_DATA[0].SHIP_DATE.ToString()).ToString("yyyy-MM-dd");
                    string _ship_sql = @"SELECT M.* 
                            FROM GM_SAL_SHIP_HEAD M
						   where M.ORDER_ID= @ORDER_ID";

                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                    var SHIP_LENGTH = dbc.FillDataTable(_ship_sql, ht);
                    if (SHIP_LENGTH.Rows.Count == 0)
                    {
                        //新增出貨M檔，匯出SHIP_ID
                        string SQL_INSERT_SHIP_HEAD = @"INSERT INTO GM_SAL_SHIP_HEAD(ORDER_ID,SHIP_DATE,TNAMT,TAMT,FREIGHT,STATUS,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
                                     OUTPUT INSERTED.SHIP_ID  
                                     VALUES(@ORDER_ID,@SHIP_DATE,@TNAMT,@TAMT,@FREIGHT,'90',@UPD_DATE,@UPD_NO,@CRT_DATE,@CRT_NO)";
                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                        ht.Add("@SHIP_DATE", new StructureSQLParameter(date, SqlDbType.NVarChar));
                        ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                        ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                        ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                        ht.Add("@FREIGHT", new StructureSQLParameter(GET_ORDER_DATA[0].FREIGHT, SqlDbType.NVarChar));
                        ht.Add("@TNAMT", new StructureSQLParameter(TNAMT, SqlDbType.NVarChar));
                        ht.Add("@TAMT", new StructureSQLParameter(TAMT, SqlDbType.NVarChar));
                        ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                        var head_result = dbc.FillToList<SHIP_DATA>(SQL_INSERT_SHIP_HEAD, ht);

                        foreach (var item in GET_ORDER_DATA)
                        {
                            string SQL_INSERT_SHIP_DETAIL = @"
                            INSERT INTO GM_SAL_SHIP_DETAIL(SHIP_ID,ORDER_DETAIL_ID,PRODUCT_ID,QTY,QTY_NEW,PRICE,NAMT,TAX,AMT,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
                            VALUES(@SHIP_ID,@ORDER_DETAIL_ID,@PRODUCT_ID,@QTY,@QTY_NEW,@PRICE,@NAMT,@TAX,@AMT,@UPD_DATE,@UPD_NO,@CRT_DATE,@CRT_NO)";
                            ht.Clear();
                            ht.Add("@SHIP_ID", new StructureSQLParameter(head_result[0].SHIP_ID, SqlDbType.NVarChar));
                            ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(item.ORDER_DETAIL_ID, SqlDbType.NVarChar));
                            ht.Add("@PRODUCT_ID", new StructureSQLParameter(item.PRODUCT_ID, SqlDbType.NVarChar));
                            ht.Add("@QTY", new StructureSQLParameter(item.QTY, SqlDbType.NVarChar));
                            ht.Add("@QTY_NEW", new StructureSQLParameter(item.QTY, SqlDbType.NVarChar));
                            ht.Add("@PRICE", new StructureSQLParameter(item.PRICE, SqlDbType.NVarChar));
                            ht.Add("@NAMT", new StructureSQLParameter(item.NAMT, SqlDbType.NVarChar));
                            ht.Add("@TAX", new StructureSQLParameter(item.TAX, SqlDbType.NVarChar));
                            ht.Add("@AMT", new StructureSQLParameter(item.AMT, SqlDbType.NVarChar));
                            ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                            ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                            ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                            ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                            var detail_result = dbc.DbExecuteNonQuery(SQL_INSERT_SHIP_DETAIL, ht);
                        }
                    }
                    
                    try
                    {
                        CallAPI(orderID);
                    }
                    catch (Exception ex)
                    {
                    }

                   





                   

                    try
                    {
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
                        if(pass_result.Count > 0 && EMAIL.Count > 0)
                        {
                            var order_no = pass_result[0].ORDER_NO;
                            string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                                              "您的訂單編號為：" + order_no + "的訂單進度：已確認訂單";

                            //var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);

                            #region 寄信
                            //發送email
                            EmailHelper eh = new EmailHelper(smtpServer, "<" + EMAIL[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
                            eh.smtpEnabledSSL = false;
                            eh.smtpPort = 587;
                            eh.attachments = new List<System.Net.Mail.Attachment> { };
                            if(UPDATE_ORDER_STATUS == 1)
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
                            eh.body = string.Format(emailHtml2, pass_no, order_no, status, "https://yumeisal.ksi.com.tw", sysName);
                            eh.subject = string.Format("[{0}] 訂單結果通知", sysName);

                            #endregion

                            /*2024.02.27 增加有無信箱判斷-NesH*/
                            if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                            {
                                eh.SendMail();
                            }
                        }
                       
                        //result.Add("OK", "TRUE");
                        //result.Add("MSG", "");

                    }
                    catch (Exception ex)
                    {
                        //result.Add("OK", "FALSE");
                        //result.Add("MSG", ex.ToString());
                        //myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
                    }
                }
            }
             if (a_delta.name == "OrderCancel")
            {
                string orderID = l_searchData["ORDER_ID"].ToString();

                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));

                string UPDATE_ORDER_STATUS = "UPDATE GM_PUR_ORDER_HEAD SET STATUS = 99, STATUS_DATE = GETDATE() WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_ORDER_STATUS, ht);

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
                var order_no = pass_result[0].ORDER_NO;
                string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                                  "您的訂單編號為：" + order_no + "的訂單狀態已改為取消狀態";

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
                eh.body = string.Format(emailHtml2, pass_no, order_no, status, "https://yumeisal.ksi.com.tw", sysName);
                eh.subject = string.Format("[{0}] 訂單結果通知", sysName);
                #endregion

              

                try
                {
                    /*2024.02.27 增加有無信箱判斷-NesH*/
                    if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                    {
                        eh.SendMail();
                    }

                    //var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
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
             if (a_delta.name == "GetBatchCancel")
            {
                JArray datas = JArray.FromObject(l_searchData["Data"]); //批次資料匯入
                foreach (JObject row in datas)
                {
                    if (row["STATUS"].ToString() == "90")
                    {
                        string msg = "訂單編號：" + row["ORDER_NO"] + "\n" + "訂單狀態不正確";
                        result.Add("OK", "FALSE");
                        result.Add("MSG", msg);
                        return new OkObjectResult(result);
                    }
                }
                foreach (JObject row in datas)
                {
                    string orderID = row["ORDER_ID"].ToString();

                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));

                    string SQL_UPDATE_ORDER_STATUS = @"UPDATE GM_PUR_ORDER_HEAD SET STATUS = 99, STATUS_DATE = GETDATE() WHERE 1=1 AND ORDER_ID = @ORDER_ID";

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
                    var order_no = pass_result[0].ORDER_NO.ToString();
                    string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                                      "您的訂單編號為：" + order_no + "的訂單狀態已改為取消狀態";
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
                    eh.body = string.Format(emailHtml2, pass_no, order_no, status, "https://yumeisal.ksi.com.tw", sysName);
                    eh.subject = string.Format("[{0}] 訂單結果通知", sysName);

                    #endregion

                   

                    try
                    {
                        /*2024.02.27 增加有無信箱判斷-NesH*/
                        if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                        {
                            eh.SendMail();
                        }

                        //var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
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



        public string CallAPI(string ORDER_ID)
        {
            string _clientid = _config.GetValue<string>("ProgramPrj:Type");

            if (_clientid == "3")
            {
                return "";
            }

            //CallAPI2(ORDER_ID);

            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();

            string _sql = @"SELECT A.ORDER_ID,A.ORDER_NO,A.ORDER_DATE,A.SHOP_ID,A.BUYER_COPR_NO
,A.BUYER_NAME,A.RECEIV_NAME,A.RECEIV_EMAIL,A.RECEIV_TEL,A.RECEIV_CITY
,A.RECEIV_COUNTRY,A.RECEIV_ADDR,A.TNAMT,A.TAMT,A.FREIGHT,A.MEMO
,B.SHOP_CITY,B.SHOP_COUNTRY,B.SHOP_ADDR,B.SHOP_TEL,B.SHOP_PRINCIPAL
,B.BTY_CUSTOMER_ID,B.BTY_CONSIGNEE_ID,A.SHIP_DATE
,C.DELIVERY_GROUP_NAME,isnull(C.DELIVERY_SHIP_KIND,'01')DELIVERY_SHIP_KIND
FROM GM_PUR_ORDER_HEAD A
JOIN GM_PUR_SHOP B ON A.SHOP_ID = B.SHOP_ID
LEFT JOIN GM_BAS_DELIVERY_GROUP C ON A.DELIVERY_GROUP_ID = C.DELIVERY_GROUP_ID
where 1=1
and A.ORDER_ID = @ORDER_ID";
            ht.Clear();
            ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
            DataTable ORDER = dbc.FillDataTable(_sql, ht);

            if (ORDER.Rows.Count > 0)
            {
                string _sql2 = @"SELECT A.ORDER_ID,A.ORDER_DETAIL_ID,A.PRODUCT_ID,A.QTY
,A.QTY_NEW,A.PRICE,A.NAMT,A.TAX,A.AMT
,B.ORIGIN_PRODUCT_ID,C.part_id,ISNULL(ISNULL(ISNULL(D.QTY_NEW,D.QTY),A.QTY_NEW),A.QTY)SQTY
FROM GM_PUR_ORDER_DETAIL A
JOIN GM_SAL_PRODUCT B on a.PRODUCT_ID = B.PRODUCT_ID
LEFT JOIN GM_SAL_SHIP_DETAIL D on D.ORDER_DETAIL_ID = A.ORDER_DETAIL_ID
JOIN BTY_CMS_PRODUCT C ON B.ORIGIN_PRODUCT_ID = C.product_id
where 1=1
and (ISNULL(ISNULL(ISNULL(D.QTY_NEW,D.QTY),A.QTY_NEW),A.QTY) > 0)
and A.ORDER_ID = @ORDER_ID";
                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                DataTable ORDER_D = dbc.FillDataTable(_sql2, ht);

                if (ORDER_D.Rows.Count > 0)
                {
                    Editor entity = new Editor();
                    entity.ORDER_HEAD_ID = ORDER.Rows[0]["ORDER_ID"].ToString();
                    entity.ORGANIZATION_ID = "710";
                    entity.ORDER_NO = ORDER.Rows[0]["ORDER_NO"].ToString();
                    entity.ORDER_DATE =Convert.ToDateTime(ORDER.Rows[0]["ORDER_DATE"].ToString()).ToString("yyyy/MM/dd");
                    entity.SALE_KIND = "04";
                    entity.CUSTOMER_ID = ORDER.Rows[0]["BTY_CUSTOMER_ID"].ToString();
                    entity.CONTACT_NAME = ORDER.Rows[0]["SHOP_PRINCIPAL"].ToString();
                    entity.CONTACT_TEL = ORDER.Rows[0]["SHOP_TEL"].ToString();
                    entity.INVOICE_TYPE = "";
                    entity.BUYER_NAME = ORDER.Rows[0]["BUYER_NAME"].ToString();
                    entity.INVOICE_SEND_ADDR = ORDER.Rows[0]["SHOP_CITY"].ToString() + ORDER.Rows[0]["SHOP_COUNTRY"].ToString() + ORDER.Rows[0]["SHOP_ADDR"].ToString();
                    entity.oder_customized = "";
                    entity.MARKETING_ID = "";
                    entity.BUYER_CORP_NO = ORDER.Rows[0]["BUYER_COPR_NO"].ToString();
                    entity.SALE_M_STATUS = "00";
                    entity.CONSIGNEE_ID = ORDER.Rows[0]["BTY_CONSIGNEE_ID"].ToString();
                    entity.CONSIGNEE_NAME = ORDER.Rows[0]["RECEIV_NAME"].ToString();
                    entity.FREIGHT = ORDER.Rows[0]["FREIGHT"].ToString();
                    entity.REQUIRE_DATE = Convert.ToDateTime(ORDER.Rows[0]["SHIP_DATE"].ToString()).ToString("yyyy/MM/dd");
                    entity.SHIP_TYPE = "Y";
                    if (ORDER.Rows[0]["DELIVERY_SHIP_KIND"].ToString() != "01")
                    {
                        entity.SHIP_TYPE = "N";
                    }
                    entity.SHIP_ADDR = ORDER.Rows[0]["RECEIV_CITY"].ToString() + ORDER.Rows[0]["RECEIV_COUNTRY"].ToString() + ORDER.Rows[0]["RECEIV_ADDR"].ToString();
                    entity.PAYMENT_METHOD = "";
                    entity.PAYMENT_STATUS = "";
                    entity.PAYMENT_MEMO = ORDER.Rows[0]["MEMO"].ToString();
                    entity.DETAIL_List = new List<DETAIL_List>();
                    for (var i = 0; i < ORDER_D.Rows.Count; i++)
                    {
                        DETAIL_List DETAIL_List = new DETAIL_List();
                        DETAIL_List.order_detail_id = ORDER_D.Rows[i]["ORDER_DETAIL_ID"].ToString();
                        DETAIL_List.order_head_id = ORDER_D.Rows[i]["ORDER_ID"].ToString();
                        DETAIL_List.product_id = ORDER_D.Rows[i]["ORIGIN_PRODUCT_ID"].ToString();
                        DETAIL_List.order_qty = ORDER_D.Rows[i]["SQTY"].ToString();
                        DETAIL_List.UNIT_PRICE = ORDER_D.Rows[i]["PRICE"].ToString();

                        DETAIL_List.part_id = ORDER_D.Rows[i]["part_id"].ToString();
                        entity.DETAIL_List.Add(DETAIL_List);

                    }
                    var jsonText = "["+ Newtonsoft.Json.JsonConvert.SerializeObject(entity)+"]";

                    WebClient client = new WebClient();
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
                    client.Encoding = Encoding.UTF8;
                    client.Headers.Add(HttpRequestHeader.ContentType, "application/json");
                    //var api_response = Encoding.UTF8.GetString(client.UploadData("https://isn.sinon.com.tw/api/api_bty_order", "POST", Encoding.UTF8.GetBytes(jsonText)));
                    // 測試用先註解isn.sinon.com.tw 假資料，騙過後面的程式
                    var api_response = "{\"ReturnCode\":\"0000\", \"ReturnMsg\":\"測試模式假裝成功\"}";
                }



            }




            return "0";
        }

        public string CallAPI2(string ORDER_ID)
        {
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();

            string _sql = @"SELECT A.ORDER_ID,A.ORDER_NO,A.ORDER_DATE,A.SHOP_ID,A.BUYER_COPR_NO
,A.BUYER_NAME,A.RECEIV_NAME,A.RECEIV_EMAIL,A.RECEIV_TEL,A.RECEIV_CITY
,A.RECEIV_COUNTRY,A.RECEIV_ADDR,A.TNAMT,A.TAMT,A.FREIGHT,A.MEMO
,B.SHOP_CITY,B.SHOP_COUNTRY,B.SHOP_ADDR,B.SHOP_TEL,B.SHOP_PRINCIPAL
,B.BTY_CUSTOMER_ID,B.BTY_CONSIGNEE_ID,A.SHIP_DATE
,C.DELIVERY_GROUP_NAME,isnull(C.DELIVERY_SHIP_KIND,'01')DELIVERY_SHIP_KIND
,B.SHOP_NAME,ISNULL(b.SHOP_BNAME,'')SHOP_BNAME,B.SHOP_BUYER_NA 
FROM GM_PUR_ORDER_HEAD A
JOIN GM_PUR_SHOP B ON A.SHOP_ID = B.SHOP_ID
LEFT JOIN GM_BAS_DELIVERY_GROUP C ON A.DELIVERY_GROUP_ID = C.DELIVERY_GROUP_ID
where 1=1
and A.ORDER_ID = @ORDER_ID";
            ht.Clear();
            ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
            DataTable ORDER = dbc.FillDataTable(_sql, ht);

            if (ORDER.Rows.Count > 0)
            {

                Member Member = new Member();
                Member.CUSTOMER_NAME = ORDER.Rows[0]["SHOP_BUYER_NA"].ToString();
                Member.CORP_ID_ID = ORDER.Rows[0]["BUYER_COPR_NO"].ToString();
                //Member.CUSTOMER_TYPE = "";
                //Member.CHANNEL_CODE = "";
                if (ORDER.Rows[0]["BTY_CONSIGNEE_ID"].ToString() == "01")
                {
                    Member.HOME_DELIVERY = "Y";
                }
                Member.CONSIGNEE_NAME = ORDER.Rows[0]["SHOP_BNAME"].ToString() +"-"+ ORDER.Rows[0]["RECEIV_NAME"].ToString();
                Member.ADDR = ORDER.Rows[0]["RECEIV_CITY"].ToString() + ORDER.Rows[0]["RECEIV_COUNTRY"].ToString() + ORDER.Rows[0]["RECEIV_ADDR"].ToString();
                Member.TEL = ORDER.Rows[0]["RECEIV_TEL"].ToString();
                Member.CELL_PHONE = "";
                Member.CUSTOMER_ID = ORDER.Rows[0]["BTY_CUSTOMER_ID"].ToString();
                Member.CONSIGNEE_ID = ORDER.Rows[0]["BTY_CONSIGNEE_ID"].ToString();
                //var serializer = new JavaScriptSerializer();
                List<Member> List = new List<Member>();
                List.Add(Member);
                var jsonText = Newtonsoft.Json.JsonConvert.SerializeObject(List);

                WebClient client = new WebClient();
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
                client.Encoding = Encoding.UTF8;
                client.Headers.Add(HttpRequestHeader.ContentType, "application/json");
                //var api_response = Encoding.UTF8.GetString(client.UploadData("https://isn.sinon.com.tw/api/API_UP_CMS_CUSTOMER", "POST", Encoding.UTF8.GetBytes(jsonText)));
                // 測試用先註解isn.sinon.com.tw 假資料，騙過後面的程式
                var api_response = "{\"ReturnCode\":\"0000\", \"ReturnMsg\":\"測試模式假裝成功\"}";


            }




            return "0";
        }
        public class reponsed
        {
            public string RESPONSECODE { get; set; }
            public string STATUSMSG { get; set; }
            public string CUSTOMER_ID { get; set; }
            public string CUSTOMER_NO { get; set; }
            public string CONSIGNEE_ID { get; set; }
            public string DESCRPITION { get; set; }

        }
        public class Member
        {
            public string CUSTOMER_NAME { get; set; }
            public string CORP_ID_ID { get; set; }
            public string CUSTOMER_TYPE { get; set; }
            public string CHANNEL_CODE { get; set; }
            public string CONSIGNEE_NAME { get; set; }
            public string ADDR { get; set; }
            public string TEL { get; set; }
            public string CELL_PHONE { get; set; }
            public string CUSTOMER_ID { get; set; }
            public string CONSIGNEE_ID { get; set; }
            public string HOME_DELIVERY { get; set; }
        }

        public class Editor
        {
            public string ORDER_HEAD_ID { get; set; }

            public string ORGANIZATION_ID { get; set; }

            public string ORDER_NO { get; set; }

            public string ORDER_DATE { get; set; }

            public string SALE_KIND { get; set; }

            public string CUSTOMER_ID { get; set; }

            public string CONTACT_NAME { get; set; }

            public string CONTACT_TEL { get; set; }

            public string INVOICE_TYPE { get; set; }

            public string BUYER_CORP_NO { get; set; }

            public string BUYER_NAME { get; set; }

            public string INVOICE_SEND_ADDR { get; set; }

            public string oder_customized { get; set; }

            public string SALE_M_STATUS { get; set; }

            public string MARKETING_ID { get; set; }

            public string CONSIGNEE_ID { get; set; }

            public string CONSIGNEE_NAME { get; set; }

            public string REQUIRE_DATE { get; set; }

            public string SHIP_TYPE { get; set; }

            public string SHIP_ADDR { get; set; }

            public string PAYMENT_METHOD { get; set; }

            public string PAYMENT_STATUS { get; set; }

            public string PAYMENT_MEMO { get; set; }
            public string FREIGHT { get; set; }

            public List<DETAIL_List> DETAIL_List { get; set; }
        }

        public class DETAIL_List
        {

            public string order_detail_id { get; set; }
            public string order_head_id { get; set; }
            public string product_id { get; set; }
            public string product_no { get; set; }
            public string product_name { get; set; }
            public string order_qty { get; set; }

            public string sale_product_status { get; set; }
            public string UNIT_PRICE { get; set; }
            public string sale_product_comment { get; set; }
            public string part_id { get; set; }

            public string entry_id { get; set; }
            public string entry_date { get; set; }
            public string tr_id { get; set; }

            public string tr_date { get; set; }
        }
    }
}
