/* 
  程式名稱: 出貨單列印
  系統代號: PLAED27
  作    者: 施育霖
  日    期: 2022/12/13
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
 UPDATE PG/DATE: 家弘/2026.02.06
    UPD_DESC:  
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
    public class PLAED27Controller : Controller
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

    public class apiPLAED27Controller : MasterApiController, IApiController.MD
    {
        #region UrlHelper
        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;
        #endregion

        public apiPLAED27Controller(IWebHostEnvironment webHostEnvironment, IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
        {
            this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
            this._actionContextAccessor = actionContextAccessor;
            this._config = config;
            this._webHostEnvironment = webHostEnvironment;
            this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
        }

        #region 初始化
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
            addOpData("DELIVERY_GROUP_LIST", @"SELECT DELIVERY_GROUP_ID AS [KEY], DELIVERY_GROUP_NAME AS [DESC] FROM GM_BAS_DELIVERY_GROUP WHERE ISNULL(DEL_CD,0) <> 1 UNION (SELECT 0 AS [KEY], '請選擇' AS [DESC] )");
            addOpData("DELIVERY_TYPE_LIST", @"  SELECT CODE_NO AS [KEY], CODE_TXT AS [DESC] FROM SYSCOMMI WHERE COMM_NO = 'SHIP_KIND' UNION (SELECT '' AS [KEY], '請選擇' AS [DESC])");
        }
        #endregion

        #region CRUD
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
                string NEW_ROW_STATUS = "00";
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
                    var freight = Convert.ToInt32(e.newRow["FREIGHT"]);
                    var total = 0;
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

                        var ORIGIN_QTY = e.details[0].rows[i].oldRow["QTY_NEW"] == null ? e.details[0].rows[i].oldRow["QTY"] : e.details[0].rows[i].oldRow["QTY_NEW"];
                        if (e.details[0].rows[i].newRow["QTY_NEW"] != ORIGIN_QTY)
                        {
                            //CHANGE_PRODUCT_QTY = true;
                            var PRODUCT_NAME = e.details[0].rows[i].newRow["PRODUCT_NAME"];
                            total += Convert.ToInt32(e.details[0].rows[i].newRow["QTY_NEW"]) * Convert.ToInt32(e.details[0].rows[i].newRow["PRICE"]);
                            MSG += "產品：" + PRODUCT_NAME + "購買數量變更為" + e.details[0].rows[i].newRow["QTY_NEW"] + "\n";

                        }
                        else
                        {
                            total += Convert.ToInt32(e.details[0].rows[i].newRow["QTY_NEW"]) * Convert.ToInt32(e.details[0].rows[i].newRow["PRICE"]);
                        }
                        delivery_kind_list.Add(e.details[0].rows[i].oldRow["SHIP_TYPE1"].ToString());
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
                        l_Data_N["STATUS"] = "01";
                        l_Data_N["STATUS_DATE"] = DateTime.Now.ToString();
                        e.newRow["TNAMT"] = total;
                        e.newRow["TAMT"] = total + Convert.ToInt32(e.newRow["FREIGHT"]);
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
        #endregion

        #region 定義主檔
        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"
                SELECT DISTINCT D.code_txt AS COUPON_KIND_NAME,D.COUPON_DISCOUNT,D.COUPON_MEMO,(CASE O.IS_SPECIAL WHEN '1' THEN '是' ELSE '否' END ) AS IS_SPECIAL,
                S.PASS_NA  + (CASE ISNULL(S1.SHOP_BRANCH,'') WHEN '' THEN '' ELSE '(' +  S1.SHOP_BRANCH +')' END) AS SHOP_NAME,C2.code_txt AS ORDER_STATUS,
                CONVERT(varchar, H.SHIP_DATE, 111) AS SHIP_DATE , CONVERT(varchar, H.ORDER_DATE, 111) AS ORDER_DATE2,CONVERT(varchar, H.ORDER_DATE, 111) as ORDER_DATE,
                H.ORDER_ID,H.ORDER_NO,H.VENDOR_ID,H.SHOP_ID,H.BUYER_COPR_NO,H.BUYER_NAME,H.TAMT,H.TAX_RATE,H.TAX_TYPE,H.TNAMT,H.FREIGHT,H.MEMO,H.STATUS,
				H.PAYMENT_METHOD,H.RECEIV_ADDR,H.RECEIV_CITY,H.RECEIV_COUNTRY,H.RECEIV_EMAIL,
				ISNULL(S1.SHOP_BNAME,'') + '-' +H.RECEIV_NAME RECEIV_NAME,H.RECEIV_TEL,H.SHIP_ADDR,H.SHIP_CITY,H.SHIP_COUNTRY,H.PRE_SHIP_DATE,H.SHIP_EMAIL,H.SHIP_ID,H.SHIP_KIND,
				H.SHIP_NAME,H.SHIP_TEL,H.SHIP_TYPE,H.STATUS_DATE,H.TRACK_NO,H.TRADE_NO,
				H.TTAX,H.BOX_QTY,H.ACCEPTANCE_MEMO,H.CHECKED,H.CRT_DATE,H.CRT_NO,H.UPD_DATE,H.UPD_NO,H.DELIVERY_GROUP_ID,G.DELIVERY_GROUP_NAME,H.BTY_CUSTOMER_ID,H.BTY_CONSIGNEE_ID,ISNULL(S1.SHOP_BNAME,'')SHOP_BNAME,'1'chk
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
                AND H.STATUS IN ('10')
                ORDER BY H.ORDER_NO DESC
                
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
                searchData = new SearchClass() { }//查詢條件預設值
            };
        }

        public class SearchClass : ISearchClass
        {
            public string PRINTKIND { get; set; }
            public string STATUS { get; set; }
            public string FILE_NAME { get; set; }
            public string ORDER_NO { get; set; }
            public string TRACK_NO { get; set; }
            public string SHOP_NAME { get; set; }
            public string ORDER_DATE { get; set; }
            public string SHIP_DATE { get; set; }
            public int DELIVERY_ID { get; set; }
            public string DELIVERY_SHIP_KIND { get; set; }
            public string ORDER_ID { get; set; }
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
                l_SQL = l_SQL + "  AND (IsNull(S.pass_na,'') like '%' + @SHOP_NAME + '%')";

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
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {

        }
        #endregion

        #region 定義明細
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
        #endregion

        #region 列印事件
        [System.Web.Http.HttpPost]
        public IActionResult Print([FromBody] SearchClass l_Search)
        {
            try
            {// 1. 取得 zTmp 的完整實體路徑
                string zTmpPath = System.IO.Path.Combine(_webHostEnvironment.ContentRootPath, "zTmp");

                // 2. 如果資料夾不存在，就建立它
                if (!System.IO.Directory.Exists(zTmpPath))
                {
                    System.IO.Directory.CreateDirectory(zTmpPath);
                }

                StringBuilder l_SQL = new StringBuilder();
                Hashtable l_ht = new Hashtable();
                DBController l_dbc = new DBController();
                string l_UseDB = _config.GetValue<string>("appSettings:UseDB");
                string connectionString = _config.GetConnectionString(l_UseDB);
                Dictionary<string, string> param = new Dictionary<string, string>();
                
                string[] ORDER_ID;
                if (l_Search.ORDER_ID != null && l_Search.ORDER_ID != "")
                {
                    ORDER_ID = l_Search.ORDER_ID.Split(',');
                    for (var i = 0; i < ORDER_ID.Length; i++)
                    {
                        string _SQL = @"UPDATE GM_PUR_ORDER_HEAD SET STATUS = '11' WHERE 1=1 AND ORDER_ID = @ORDER_ID";
                        l_ht.Clear();
                        l_ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID[i].ToString(), SqlDbType.NVarChar));
                        l_dbc.DbExecuteNonQuery(_SQL, l_ht);
                    }
                }

                if (l_Search.ORDER_ID != null)
                {
                    param.Add("@ORDER_NO", l_Search.ORDER_ID.ToString());
                }
                else
                {
                    param.Add("@ORDER_NO", "");
                }

                List<FastReportContent> fastReportContents;
                FastReportTool fastReportTool;
                
                // 取得報表檔案名稱
                string reportFileName = l_Search.PRINTKIND == "N" ? "PLAED27_N.frx" : "PLAED27.frx";
                
                // 獲取報表的完整路徑 - 使用 ContentRootPath
                string reportBasePath = System.IO.Path.Combine(_webHostEnvironment.ContentRootPath, "Reports");
                string reportFullPath = System.IO.Path.Combine(reportBasePath, reportFileName);
                
                // 驗證報表檔案是否存在
                if (!System.IO.File.Exists(reportFullPath))
                {
                    // 記錄錯誤日誌
                    System.Diagnostics.Debug.WriteLine($"[Print] Report file not found at: {reportFullPath}");
                    return new BadRequestObjectResult(new 
                    { 
                        success = false,
                        message = $"報表檔案不存在: {reportFileName}",
                        path = reportFullPath
                    });
                }

                if (l_Search.PRINTKIND == "N")
                {
                    fastReportContents = new List<FastReportContent>
                    {
                        new FastReportContent("PLAED27_N.frx", "Table", param, 0, connectionString)
                    };
                    fastReportTool = new FastReportTool(fastReportContents, "PLAED27_N");
                }
                else
                {
                    fastReportContents = new List<FastReportContent>
                    {
                        new FastReportContent("PLAED27.frx", "Table", param, 0, connectionString)
                    };
                    fastReportTool = new FastReportTool(fastReportContents, "PLAED27");
                }

                return DoPrintResult(fastReportTool, l_Search.reportKind);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Print Error] Message: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[Print Error] StackTrace: {ex.StackTrace}");
                
                return new BadRequestObjectResult(new 
                { 
                    success = false,
                    message = ex.Message,
                    stackTrace = ex.StackTrace
                });
            }
        }
        #endregion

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



                string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
						   LEFT JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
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

                ht.Clear();
                ht.Add("@SHIP_DATE", new StructureSQLParameter(date, SqlDbType.NVarChar));

                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                ht.Add("@TNAMT", new StructureSQLParameter(tnamt, SqlDbType.NVarChar));
                ht.Add("@TAMT", new StructureSQLParameter(total, SqlDbType.NVarChar));
                string UPDATE_ORDER_STATUS = "UPDATE GM_PUR_ORDER_HEAD SET  SHIP_DATE = @SHIP_DATE,PRE_SHIP_DATE = GETDATE(), STATUS_DATE = GETDATE(), TNAMT = @TNAMT, TAMT = @TAMT WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_ORDER_STATUS, ht);

                string _ship_sql = @"SELECT M.* 
                            FROM GM_SAL_SHIP_HEAD M
						   where M.ORDER_ID= @ORDER_ID";

                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                var SHIP_LENGTH = dbc.FillDataTable(_ship_sql, ht);
                if (SHIP_LENGTH.Rows.Count == 0)
                {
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
                }
                else
                {

                    string sql_U = @"UPDATE GM_SAL_SHIP_HEAD SET STATUS = '99' where ORDER_ID= @ORDER_ID";
                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                    var result_U = dbc.FillToList<SHIP_DATA>(sql_U, ht);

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
                }



                try
                {
                    //CallAPI(orderID);
                }
                catch (Exception ex)
                {
                }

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
                                  "您的訂單編號為：" + order_no + "的訂單進度：已確認訂單";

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
                string1 = "Login";
                string2 = "Login";
                Area = "HOMEWEB";
                status = "已出貨";
                pass_no = l_searchData["BUYER_NAME"].ToString();
                //組出連結路徑
                //var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
                url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
                // {0} 會員帳號 {1} 訂單編號 {2} 審核狀態 {3} 更改訊息 {4} 網頁連結 {5} 系統名稱
                eh.body = string.Format(emailHtml, pass_no, order_no, status, MSG, url, sysName);
                eh.subject = string.Format("[{0}] 訂單結果通知", sysName);
                #endregion



                try
                {
                    /*2024.02.27 增加有無信箱判斷-NesH*/
                    if (!string.IsNullOrEmpty(SHIP_DATA[0].e_mail))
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
    }

}
