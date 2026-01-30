/* 
  程式名稱: MIS未出貨修改
  系統代號: PLAED32
  作    者: 廖才智
  日    期: 2023/02/04
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
UPDATE PG/DATE: 家弘/2026.01.13
    UPD_DESC: 1.修改運費計算邏輯
              2.修改訂單總金額計算邏輯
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
using static yumeisal.Areas.PLA.Controllers.PLAED20Controller;
using System.IO;
using OfficeOpenXml;
using System.Data.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.VisualBasic.FileIO;
using System.Net;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]

    public class PLAED32Controller : Controller
    {
        public IActionResult Index()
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
    }

    public class apiPLAED32Controller : MasterApiController, IApiController.MD
    {
        #region UrlHelper
        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;
        #endregion
        public apiPLAED32Controller(IWebHostEnvironment webHostEnvironment, IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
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
            //CallAPI("50054");
            addOpData("EDIT_KING_LIST", @"  SELECT CODE_NO AS [KEY], CODE_TXT AS [DESC] FROM SYSCOMMI WHERE COMM_NO = 'EDIT_KIND' UNION (SELECT '' AS [KEY], '請選擇' AS [DESC])");

            addOpData("ORDER_STATUS_LIST", "    SELECT code_no AS [KEY],code_txt AS [DESC] FROM SYSCOMMI  WHERE comm_no = 'ORDER_STATUS' UNION (SELECT '' AS [KEY], '請選擇' AS [DESC]) ");
            addOpData("DELIVERY_GROUP_LIST", @"SELECT DELIVERY_GROUP_ID AS [KEY], DELIVERY_GROUP_NAME AS [DESC] FROM GM_BAS_DELIVERY_GROUP WHERE ISNULL(DEL_CD,0) <> 1  UNION (SELECT 0 AS [KEY], '請選擇' AS [DESC] )");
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
                if (NEW_ROW_STATUS == "20" || NEW_ROW_STATUS == "11" || NEW_ROW_STATUS == "10")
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

                    if (e.newRow["TAMT"].ToString() != e.oldRow["TAMT"].ToString())
                    {
                        //CHANGE_SHIP_DATE = true;
                        MSG += "訂單總金額修正" + "\n";
                    }

                    decimal freight = Convert.ToDecimal(e.newRow["FREIGHT"]);
                    decimal total = 0; // 改用 decimal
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
                    for (var i = 0; i < e.details[0].rows.Length; i++)
                    {
                        // 1. 先把 數量 跟 價格 都轉成 decimal (保留小數點)
                        decimal qty = Convert.ToDecimal(e.details[0].rows[i].newRow["QTY_NEW"]);
                        decimal price = Convert.ToDecimal(e.details[0].rows[i].newRow["PRICE"]);

                        // 2. 相乘後，使用 Math.Round 進行標準四捨五入 (小數點後 0 位)
                        total += Math.Round(qty * price, 0, MidpointRounding.AwayFromZero);
                        if (e.details[0].rows[i].newRow["SHIP_TYPE1"] != null)
                        {
                            delivery_kind_list.Add(e.details[0].rows[i].newRow["SHIP_TYPE1"].ToString());

                        }
                        else
                        {
                            delivery_kind_list.Add("01");
                        }
                    }
                    if (total != Convert.ToInt32(l_Data_O["TNAMT"]))
                    {
                        if (delivery_kind_list.Exists(type => type == "00"))
                        {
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
                        if (delivery_kind_list.Exists(type => type == "01"))
                        {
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
                        if (delivery_kind_list.Exists(type => type == "02"))
                        {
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
                        if (count > 1)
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
                    if (MSG != "")
                    {
                        l_Data_N["STATUS"] = "01"; // 或保留原本邏輯
                        l_Data_N["STATUS_DATE"] = DateTime.Now.ToString();
                        e.newRow["TNAMT"] = total; // 更新未稅/未含運金額
                        // 總金額 = 商品總計 + 運費，再一次四捨五入確保精準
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

                        //LineNotify
                        string sql_passNo = @"
                        SELECT S.pass_no,(ISNULL(P.SHOP_BNAME,'') + '-' +P.SHOP_NAME)SHOP_NAME,M.ORDER_NO FROM GM_PUR_ORDER_HEAD M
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
                        eh.body = string.Format(emailHtml, pass_no, order_no, status, MSG, url, sysName);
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
				H.SHIP_NAME,H.SHIP_TEL,H.SHIP_TYPE,H.STATUS_DATE,H.TRACK_NO,H.TRADE_NO,H.EDIT_KIND,H.EDIT_MEMO,
				H.TTAX,H.DISCOUNT_AMT,H.COUPON_NO,H.BOX_QTY,H.ACCEPTANCE_MEMO,H.CHECKED,H.CRT_DATE,H.CRT_NO,H.UPD_DATE,H.UPD_NO,H.DELIVERY_GROUP_ID,G.DELIVERY_GROUP_NAME,H.BTY_CUSTOMER_ID,H.BTY_CONSIGNEE_ID,ISNULL(S1.SHOP_BNAME,'')SHOP_BNAME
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
                AND H.STATUS IN ('11','10','20')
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
                searchData = new SearchClass() { SHIP_DATE = DateTime.Now.ToString("yyyy/MM/dd") }//查詢條件預設值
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
            l_SQL = l_SQL + "AND H.STATUS IN ('10','11','20')";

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
            String l_SQL_D1 = @"SELECT H.*,HD.*,P.PRODUCT_NAME,P.SHIP_TYPE
                                FROM GM_PUR_ORDER_DETAIL HD
								JOIN GM_PUR_ORDER_HEAD H ON HD.ORDER_ID = H.ORDER_ID
                                LEFT JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
                                JOIN SYSCOMMI C2 ON C2.comm_no = 'ORDER_STATUS' AND C2.code_no = H.STATUS
								JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = HD.PRODUCT_ID
                                WHERE 1=1 AND H.ORDER_ID = @ORDER_ID
                                ORDER BY HD.ORDER_DETAIL_ID";

            //回傳Detail Object
            return new DetailClass[1]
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
                string orderID = l_searchData["ORDER_ID"].ToString();

                string date = Convert.ToDateTime(l_searchData["SHIP_DATE"].ToString()).ToString("yyyy-MM-dd");
                JArray datas = JArray.FromObject(l_searchData["DATA"]); //資料



                string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
						    LEFT JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
                            LEFT JOIN (
                            SELECT C3.code_txt,D.COUPON_DISCOUNT,D.ORDER_HEAD_ID,H.MEMO AS COUPON_MEMO
                            FROM GM_SAL_COUPON_D D 
                            JOIN GM_SAL_COUPON H ON H.COUPON_ID = D.COUPON_ID
                            JOIN SYSCOMMI C3 ON C3.COMM_NO = 'COUPON_KIND' AND C3.code_no = D.COUPON_KIND AND D.COUPON_KIND !='01')
                            D ON D.ORDER_HEAD_ID = M.ORDER_ID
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

                    //轉成 decimal 保留小數點
                    decimal d_qty = Convert.ToDecimal(row["QTY_NEW"]);
                    decimal d_price = Convert.ToDecimal(row["PRICE"]);

                    // 2. 相乘後四捨五入
                    tnamt += Math.Round(d_qty * d_price, 0, MidpointRounding.AwayFromZero);
                }
                var freight = SHIP_DATA[0].FREIGHT;
                var coupon_discount = SHIP_DATA[0].COUPON_DISCOUNT;
                total = tnamt + freight - coupon_discount;

                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                ht.Add("@TNAMT", new StructureSQLParameter(tnamt, SqlDbType.NVarChar));
                ht.Add("@TAMT", new StructureSQLParameter(Math.Round(total, 0, MidpointRounding.AwayFromZero), SqlDbType.Decimal));
                string UPDATE_ORDER_STATUS = "UPDATE GM_PUR_ORDER_HEAD SET STATUS = 10 , PRE_SHIP_DATE = GETDATE(), STATUS_DATE = GETDATE(), TNAMT = @TNAMT, TAMT = @TAMT WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                string _ship_sql = @"SELECT M.* 
                            FROM GM_SAL_SHIP_HEAD M
						   where M.ORDER_ID= @ORDER_ID";

                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                var SHIP_LENGTH = dbc.FillDataTable(_ship_sql, ht);
                if (SHIP_LENGTH.Rows.Count == 0)
                {

                }
                else
                {
                    UPDATE_ORDER_STATUS = "UPDATE GM_SAL_SHIP_HEAD SET STATUS = 99 WHERE 1=1 AND ORDER_ID = @ORDER_ID";
                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                    int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_ORDER_STATUS, ht);
                }

                //新增出貨M檔，匯出SHIP_ID
                string sql_M = @"INSERT INTO GM_SAL_SHIP_HEAD(ORDER_ID,SHIP_DATE,TNAMT,TAMT,FREIGHT,STATUS,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
                                     OUTPUT INSERTED.SHIP_ID  
                                     VALUES(@ORDER_ID,@SHIP_DATE,@TNAMT,@TAMT,@FREIGHT,'90',@UPD_DATE,@UPD_NO,@CRT_DATE,@CRT_NO)";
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
                try
                {
                    var msg = CallAPI(orderID).ToString();
                    result.Add("OK", "TRUE");
                    result.Add("MSG", msg);
                }
                catch (Exception ex)
                {
                    result.Add("OK", "FALSE");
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

        #region 介接API
        public string CallAPI(string ORDER_ID)
        {

            string _clientid = _config.GetValue<string>("ProgramPrj:Type");

            if (_clientid == "3")
            {
                return "";
            }

           // CallAPI2(ORDER_ID);

            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();

            string _sql = @"SELECT D.code_no AS COUPON_KIND,D.COUPON_DISCOUNT,A.ORDER_ID,A.ORDER_NO,A.ORDER_DATE,A.SHOP_ID,A.BUYER_COPR_NO
,A.BUYER_NAME,A.RECEIV_NAME,A.RECEIV_EMAIL,A.RECEIV_TEL,A.RECEIV_CITY
,A.RECEIV_COUNTRY,A.RECEIV_ADDR,A.TNAMT,A.TAMT,A.FREIGHT,A.MEMO
,B.SHOP_CITY,B.SHOP_COUNTRY,B.SHOP_ADDR,B.SHOP_TEL,B.SHOP_PRINCIPAL
,B.BTY_CUSTOMER_ID,B.BTY_CONSIGNEE_ID,A.SHIP_DATE,A.STATUS,ISNULL(B.SHOP_BNAME,B.SHOP_NAME) AS SHOP_NAME
,C.DELIVERY_GROUP_NAME,isnull(C.DELIVERY_SHIP_KIND,'01')DELIVERY_SHIP_KIND
FROM GM_PUR_ORDER_HEAD A
JOIN GM_PUR_SHOP B ON A.SHOP_ID = B.SHOP_ID
LEFT JOIN GM_BAS_DELIVERY_GROUP C ON A.DELIVERY_GROUP_ID = C.DELIVERY_GROUP_ID
LEFT JOIN (SELECT C3.code_no,D.COUPON_DISCOUNT,D.ORDER_HEAD_ID FROM GM_SAL_COUPON_D D JOIN SYSCOMMI C3 ON C3.COMM_NO = 'COUPON_KIND' AND C3.code_no = D.COUPON_KIND AND D.COUPON_KIND !='01') D ON D.ORDER_HEAD_ID = A.ORDER_ID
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
JOIN GM_SAL_SHIP_HEAD D1 ON D1.ORDER_ID = A.ORDER_ID AND D1.STATUS != '99'
LEFT JOIN GM_SAL_SHIP_DETAIL D on D.ORDER_DETAIL_ID = A.ORDER_DETAIL_ID AND D.SHIP_ID = D1.SHIP_ID
JOIN BTY_CMS_PRODUCT C ON B.ORIGIN_PRODUCT_ID = C.product_id
where 1=1
and ISNULL(ISNULL(ISNULL(D.QTY_NEW,D.QTY),A.QTY_NEW),A.QTY) > 0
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
                    entity.ORDER_DATE = Convert.ToDateTime(ORDER.Rows[0]["ORDER_DATE"].ToString()).ToString("yyyy/MM/dd");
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
                    entity.CONSIGNEE_NAME = ORDER.Rows[0]["SHOP_NAME"] + "-" + ORDER.Rows[0]["RECEIV_NAME"].ToString();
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
                    if(ORDER.Rows[0]["COUPON_KIND"].ToString() == "02")
                    {
                        decimal productDiscount = 0;
                        decimal[] productDiscountArray = new decimal[ORDER_D.Rows.Count]; //每個detail的折讓金額->存進Array
                        decimal totalDiscount = 0; //折讓比例加總
                        for(var i = 0; i < ORDER_D.Rows.Count; i++)
                        {
                            decimal tnamt = Convert.ToInt32(ORDER.Rows[0]["TNAMT"]);
                            decimal discount = Convert.ToInt32(ORDER.Rows[0]["COUPON_DISCOUNT"]);
                            decimal amt = Convert.ToInt32(ORDER_D.Rows[i]["SQTY"]) * Convert.ToInt32(ORDER_D.Rows[i]["PRICE"]);
                            //decimal productDiscount = Math.Round(discount * (Math.Round(Convert.ToDecimal(amt / tnamt) * 100 / 100,2)),2);
                            productDiscountArray[i] = Math.Round(discount * Math.Round(amt / tnamt, 2));
                            totalDiscount += productDiscountArray[i];
                        }
                        //如果加總的折讓金額超出(因為四捨五入) 就將超出或少於的部分在比例最高的第一筆金額做處理
                        if(Convert.ToInt32(totalDiscount) != Convert.ToInt32(ORDER.Rows[0]["COUPON_DISCOUNT"]))
                        {
                            productDiscountArray[0] = productDiscountArray[0] + (Convert.ToInt32(totalDiscount) - Convert.ToInt32(ORDER.Rows[0]["COUPON_DISCOUNT"]));
                        }
                        //HEAD 更新價錢
                        string HEAD = @" UPDATE GM_PUR_ORDER_HEAD SET DISCOUNT_AMT=@DISCOUNT_AMT WHERE ORDER_ID=@ORDER_ID";
                        string HEAD_S = @" UPDATE GM_SAL_SHIP_HEAD SET DISCOUNT_AMT=@DISCOUNT_AMT WHERE ORDER_ID=@ORDER_ID";
                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        ht.Add("@DISCOUNT_AMT", new StructureSQLParameter(ORDER.Rows[0]["COUPON_DISCOUNT"], SqlDbType.NVarChar));
                        dbc.DbExecuteNonQuery(HEAD, ht);
                        dbc.DbExecuteNonQuery(HEAD_S, ht);
                        for (var i = 0; i < ORDER_D.Rows.Count; i++)
                        {
                            
                            DETAIL_List DETAIL_List = new DETAIL_List();
                            DETAIL_List.order_detail_id = ORDER_D.Rows[i]["ORDER_DETAIL_ID"].ToString();
                            DETAIL_List.order_head_id = ORDER_D.Rows[i]["ORDER_ID"].ToString();
                            DETAIL_List.product_id = ORDER_D.Rows[i]["ORIGIN_PRODUCT_ID"].ToString();
                            DETAIL_List.order_qty = ORDER_D.Rows[i]["SQTY"].ToString();
                            DETAIL_List.UNIT_PRICE = ORDER_D.Rows[i]["PRICE"].ToString();
                            DETAIL_List.DIS_AMT = productDiscountArray[i].ToString();
                            DETAIL_List.part_id = ORDER_D.Rows[i]["part_id"].ToString();
                            entity.DETAIL_List.Add(DETAIL_List);

                            //DETAIL
                            string DETAIL = @" UPDATE GM_PUR_ORDER_DETAIL SET DISCOUNT_AMT=@DISCOUNT_AMT WHERE ORDER_DETAIL_ID=@ORDER_DETAIL_ID";
                            string DETAIL_S = @" UPDATE GM_SAL_SHIP_DETAIL SET DISCOUNT_AMT=@DISCOUNT_AMT WHERE ORDER_DETAIL_ID=@ORDER_DETAIL_ID";
                            ht.Clear();
                            ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(ORDER_D.Rows[i]["ORDER_DETAIL_ID"], SqlDbType.NVarChar));
                            ht.Add("@DISCOUNT_AMT", new StructureSQLParameter(productDiscountArray[i], SqlDbType.NVarChar));
                            dbc.DbExecuteNonQuery(DETAIL, ht);
                            dbc.DbExecuteNonQuery(DETAIL_S, ht);
                        }
                    }
                    else
                    {
                        for(var i = 0; i < ORDER_D.Rows.Count; i++)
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
                    }
                   
                    var jsonText = "[" + Newtonsoft.Json.JsonConvert.SerializeObject(entity) + "]";

                    WebClient client = new WebClient();
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
                    client.Encoding = Encoding.UTF8;
                    client.Headers.Add(HttpRequestHeader.ContentType, "application/json");
                    try
                    {
                        //var api_response = Encoding.UTF8.GetString(client.UploadData("https://isn.sinon.com.tw/api/api_bty_order", "POST", Encoding.UTF8.GetBytes(jsonText)));
                        // 測試用先註解isn.sinon.com.tw 假資料，騙過後面的程式
                        var api_response = "{\"ReturnCode\":\"0000\", \"ReturnMsg\":\"測試模式假裝成功\"}";
                        string MIS_sql = @"INSERT INTO MIS_LOG(ORDER_ID,MIS_LOG_MSG,ORDER_STATUS,MIS_LOG_TYPE,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
								   VALUES(@ORDER_ID,@MSG,@ORDER_STATUS,'MIS未出貨修改',GETDATE(),@USER,GETDATE(),@USER)";
                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        ht.Add("@MSG", new StructureSQLParameter(api_response, SqlDbType.NVarChar));
                        ht.Add("@ORDER_STATUS", new StructureSQLParameter(ORDER.Rows[0]["STATUS"].ToString(), SqlDbType.NVarChar));
                        ht.Add("@USER", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                        dbc.DbExecuteNonQuery(MIS_sql, ht);
                        return api_response;
                    }
                    catch(Exception ex)
                    {
                        var LOG = ex;
                    }
                   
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

                Member.CONSIGNEE_NAME = ORDER.Rows[0]["SHOP_BNAME"].ToString() + "-" + ORDER.Rows[0]["RECEIV_NAME"].ToString();
                Member.ADDR = ORDER.Rows[0]["RECEIV_CITY"].ToString() + ORDER.Rows[0]["RECEIV_COUNTRY"].ToString() + ORDER.Rows[0]["RECEIV_ADDR"].ToString();
                Member.TEL = ORDER.Rows[0]["RECEIV_TEL"].ToString();
                Member.CELL_PHONE = "";
                Member.CUSTOMER_ID = ORDER.Rows[0]["BTY_CUSTOMER_ID"].ToString();
                Member.CONSIGNEE_ID = ORDER.Rows[0]["BTY_CONSIGNEE_ID"].ToString();
                if (ORDER.Rows[0]["BTY_CONSIGNEE_ID"].ToString() == "01")
                {
                    Member.HOME_DELIVERY = "Y";
                }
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
            public string DIS_AMT { get; set; }
            public string sale_product_status { get; set; }
            public string UNIT_PRICE { get; set; }
            public string sale_product_comment { get; set; }
            public string part_id { get; set; }

            public string entry_id { get; set; }
            public string entry_date { get; set; }
            public string tr_id { get; set; }

            public string tr_date { get; set; }
        }
        #endregion

    }
}
