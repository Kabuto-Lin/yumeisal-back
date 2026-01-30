/* 
  程式名稱: 商品異常處理
  系統代號: PLAED18
  作    者: 廖才智
  日    期: 2022/10/20
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
UPDATE PG/DATE: 家弘/2026.01.30
    UPD_DESC: 修改客訴數量及金額欄位驗證邏輯，避免使用者輸入非數字字元導致資料錯誤
                修正原先程式碼混用了兩套寄信邏輯
                啟用 eh.smtpEnabledSSL = true; (配合 Gmail)。
                補上 eh.SendMail(); (真的把信寄出去)
                移除或註解掉原本報錯的 _emailService 相關程式碼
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
using static yumeisal.Areas.PLA.Controllers.PLAED18Controller;
using System.IO;
using OfficeOpenXml;
using System.Data.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.VisualBasic.FileIO;
using Newtonsoft.Json;
using yumeisal.Services;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED18Controller : Controller
    {
        //
        // GET: /PLA/PLAED18/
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
            public string ORDER_NO { get; set; }
            public string SHOP_NAME { get; set; }
            public string e_mail { get; set; }
            public string SHIP_DATE { get; set; }
            public string REPLY_DATE { get; set; }
        }

        public class ORDER_DATA
        {
            public int ORDER_DETAIL_ID { get; set; }
            public DateTime PRE_SHIP_DATE { get; set; }
            public int PRODUCT_ID { get; set; }
            public decimal QTY { get; set; }
            public decimal QTY_NEW { get; set; }
            public int PRICE { get; set; }
            public int NAMT { get; set; }
            public int TAX { get; set; }
            public int AMT { get; set; }
        }
        public class FEEDBACK_DATA
        {
            public string PRODUCT_NAME { get; set; }
            public string BAD_QTY { get; set; }
        }
        public class MESSAGE_DATA
        {
            public string REPLY_MEMO { get; set; }
            public string BAD_TYPE { get; set; }
            public string MEMO { get; set; }
        }
    }

    public class apiPLAED18Controller : MasterApiController, IApiController.MD
    {
        #region UrlHelper
        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;
        private readonly EmailService _emailService;
        #endregion
        public apiPLAED18Controller(IWebHostEnvironment webHostEnvironment, IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
        {
            this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
            this._actionContextAccessor = actionContextAccessor;
            this._config = config;
            this._webHostEnvironment = webHostEnvironment;
            this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
            this._emailService = new EmailService(config, factory);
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
            return doPostResult(enStatus.Edit, a_dr);
        }
        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"
                SELECT DISTINCT D.code_txt AS COUPON_KIND_NAME,D.COUPON_DISCOUNT,D.COUPON_MEMO,(CASE O.IS_SPECIAL WHEN '1' THEN '是' ELSE '否' END ) AS IS_SPECIAL,
S.PASS_NA  + (CASE ISNULL(S1.SHOP_BRANCH,'') WHEN '' THEN '' ELSE '(' +  S1.SHOP_BRANCH +')' END) AS SHOP_NAME,C2.code_txt AS ORDER_STATUS,
CONVERT(varchar, H.PRE_SHIP_DATE, 111) AS PRE_SHIP_DATE , CONVERT(varchar, H.ORDER_DATE, 111) AS ORDER_DATE,
H.ORDER_ID,H.ORDER_NO,H.VENDOR_ID,H.SHOP_ID,H.BUYER_COPR_NO,H.BUYER_NAME,H.TAMT,H.TAX_RATE,H.TAX_TYPE,H.TNAMT,H.FREIGHT,H.STATUS,
H.PAYMENT_METHOD,H.RECEIV_ADDR,H.RECEIV_CITY,H.RECEIV_COUNTRY,H.RECEIV_EMAIL,
ISNULL(S1.SHOP_BNAME,'') + '-' +H.RECEIV_NAME RECEIV_NAME,H.RECEIV_TEL,H.SHIP_ADDR,H.SHIP_CITY,H.SHIP_COUNTRY,H.SHIP_EMAIL,H.SHIP_ID,H.SHIP_KIND,
H.SHIP_NAME,H.SHIP_TEL,H.SHIP_TYPE,H.STATUS_DATE,H.TRACK_NO,H.TRADE_NO,
H.TTAX,H.ACCEPTANCE_MEMO,H.CHECKED,H.CRT_DATE,H.CRT_NO,H.UPD_DATE,H.UPD_NO,H.MEMO AS ORDER_MEMO
,OR1.ORDER_REPLY_ID,OR1.REPLY_MEMO,OR1.MEMO,C3.CODE_TXT AS BAD_TYPE,CONVERT(varchar, OR1.REPLY_DATE, 111) AS REPLY_DATE,CONVERT(varchar, H.SHIP_DATE, 111) AS SHIP_DATE,H.DELIVERY_GROUP_ID,G.DELIVERY_GROUP_NAME,H.BTY_CUSTOMER_ID,H.BTY_CONSIGNEE_ID,ISNULL(S1.SHOP_BNAME,'')SHOP_BNAME
FROM GM_PUR_ORDER_HEAD H
LEFT JOIN (
SELECT M.ORDER_ID,P.IS_SPECIAL FROM GM_PUR_ORDER_DETAIL M 
LEFT JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = M.PRODUCT_ID
WHERE P.IS_SPECIAL = 1
) O ON O.ORDER_ID = H.ORDER_ID
LEFT JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
LEFT JOIN SYSCOMMI C2 ON C2.comm_no = 'ORDER_STATUS' AND C2.code_no = H.STATUS
LEFT JOIN GM_BAS_DELIVERY_GROUP G ON G.DELIVERY_GROUP_ID = H.DELIVERY_GROUP_ID
JOIN GM_SAL_ORDER_REPLY OR1 ON OR1.ORDER_ID = H.ORDER_ID
JOIN SYSCOMMI C3 ON C3.comm_no = 'BAD_TYPE' AND C3.code_no = OR1.BAD_TYPE
JOIN GM_PUR_SHOP S1 ON S1.SHOP_ID = H.SHOP_ID 

 LEFT JOIN (
SELECT C3.code_txt,D.COUPON_DISCOUNT,D.ORDER_HEAD_ID,H.MEMO AS COUPON_MEMO
FROM GM_SAL_COUPON_D D 
JOIN GM_SAL_COUPON H ON H.COUPON_ID = D.COUPON_ID
JOIN SYSCOMMI C3 ON C3.COMM_NO = 'COUPON_KIND' AND C3.code_no = D.COUPON_KIND AND D.COUPON_KIND !='01')
D ON D.ORDER_HEAD_ID = H.ORDER_ID
WHERE 1=1 
AND OR1.MEMO IS  NULL AND H.STATUS = '30'
--AND H.STATUS IN('30')
ORDER BY REPLY_DATE DESC");
            return new MasterClass()
            {
                tableName = "GM_PUR_ORDER_HEAD",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[] { "ORDER_ID" },
                notNullField = new string[] { "PRE_SHIP_DATE","MEMO" },//不可空白欄位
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
            //public string ORDER_DATE_B { get; set; }
            //public string ORDER_DATE_E { get; set; }
            //public string SHIP_DATE_B { get; set; }
            //public string SHIP_DATE_E { get; set; }
            public string REPLY_DATE_B { get; set; }
            public string REPLY_DATE_E { get; set; }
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
                l_SQL = l_SQL + "  AND (IsNull(S.pass_na,'') like '%' + @SHOP_NAME + '%')";
                 
                e.ht.Add("@SHOP_NAME", new StructureSQLParameter(l_Search.SHOP_NAME, SqlDbType.NVarChar));
            }

            //異常回報日
            if(!string.IsNullOrEmpty(l_Search.REPLY_DATE_B))
            {
                l_SQL = l_SQL + "  AND(IsNull(OR1.REPLY_DATE,'') >= @REPLY_DATE_B)";
                e.ht.Add("@REPLY_DATE_B", new StructureSQLParameter(l_Search.REPLY_DATE_B, SqlDbType.DateTime));
            }
            if (!string.IsNullOrEmpty(l_Search.REPLY_DATE_E))
            {                
                l_SQL = l_SQL + "  AND(IsNull(OR1.REPLY_DATE,'') <= @REPLY_DATE_E)";               
                e.ht.Add("@REPLY_DATE_E", new StructureSQLParameter(l_Search.REPLY_DATE_E, SqlDbType.DateTime));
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
,ISNULL(ISNULL(HD.QTY_NEW,ORD.QTY),HD.QTY)RQTY,
--CASE WHEN ORD.BAD_QTY !='' THEN ORD.BAD_QTY + 'g' ELSE '' END AS BAD_QTY
--,ISNULL(ORD.BAD_QTY + 'g','') AS BAD_QTY
ORD.BAD_QTY,ORD.ORDER_REPLY_DETAIL_ID,ORD.BAD_PRICE
FROM GM_PUR_ORDER_DETAIL HD
JOIN GM_PUR_ORDER_HEAD H ON HD.ORDER_ID = H.ORDER_ID
JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
JOIN SYSCOMMI C2 ON C2.comm_no = 'ORDER_STATUS' AND C2.code_no = H.STATUS
JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = HD.PRODUCT_ID
JOIN GM_SAL_ORDER_REPLY OR1 ON OR1.ORDER_ID = HD.ORDER_ID
JOIN GM_SAL_ORDER_REPLY_DETAIL ORD ON ORD.ORDER_REPLY_ID = OR1.ORDER_REPLY_ID AND ORD.PRODUCT_ID = HD.PRODUCT_ID
WHERE 1=1 AND H.ORDER_ID = @ORDER_ID
ORDER BY HD.ORDER_DETAIL_ID";
            String l_SQL_D2 = @"SELECT M.ORDER_REPLY_ID,M1.ORDER_ID
,M.ORDER_REPLY_PIC_ID
,M.PICURL
,M.UPD_DATE
,M.UPD_NO
,M.CRT_DATE
,M.CRT_NO
FROM GM_SAL_ORDER_REPLY_PIC M
JOIN GM_SAL_ORDER_REPLY M1 ON M.ORDER_REPLY_ID = M1.ORDER_REPLY_ID
WHERE 1=1
AND M1.ORDER_ID = @ORDER_ID
ORDER BY M.ORDER_REPLY_PIC_ID";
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
                    new DetailClass()
                    {
                        tableName = "GM_SAL_ORDER_REPLY",
                        sQL = l_SQL_D2.ToString(),
                        keyField = new string[1] { "ORDER_REPLY_ID"},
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
            string emailHtml2 = Email_OrderFeedback_Save();

            string sysName = Resources.PublicLangString.系統名稱;

            if (a_delta.name == "OrderFinish")
            {
                try
                {
                    string orderID = l_searchData["ORDER_ID"].ToString();
                JArray bad_qty = l_searchData["BAD_QTY"] != null ? (JArray)DeserializeInJson(l_searchData["BAD_QTY"]) : null;
                    //JArray bad_price = l_searchData["BAD_QTY"] != null ? (JArray)DeserializeInJson(l_searchData["BAD_PRICE"]) : null;
                    // 建議修正為改為檢查 BAD_PRICE
                    JArray bad_price = l_searchData["BAD_PRICE"] != null ? (JArray)DeserializeInJson(l_searchData["BAD_PRICE"]) : null;
                    string memo = l_searchData["MEMO"].ToString();
                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                ht.Add("@MEMO", new StructureSQLParameter(l_searchData["MEMO"].ToString(), SqlDbType.NVarChar));

                string UPDATE_ORDER_STATUS = "UPDATE GM_PUR_ORDER_HEAD SET STATUS = 90, STATUS_DATE = GETDATE() WHERE 1=1 AND ORDER_ID = @ORDER_ID";
                string UPDATE_ORDER_REPLY = "UPDATE GM_SAL_ORDER_REPLY SET MEMO = @MEMO WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_ORDER_STATUS, ht);
                int GET_ORDER_R_MEMO = dbc.DbExecuteNonQuery(UPDATE_ORDER_REPLY, ht);
                if(bad_qty.Count > 0)
                {
                    foreach(var i in bad_qty)
                    {
                            //string UPDATE_REPLY_DETAIL = @"UPDATE GM_SAL_ORDER_REPLY_DETAIL SET BAD_QTY = @BAD_QTY WHERE ORDER_REPLY_DETAIL_ID = @ORDER_REPLY_DETAIL_ID";
                            //ht.Clear();
                            //ht.Add("@BAD_QTY", new StructureSQLParameter(i["BAD_QTY"], SqlDbType.NVarChar));
                            //ht.Add("@ORDER_REPLY_DETAIL_ID", new StructureSQLParameter(i["ORDER_REPLY_DETAIL_ID"].ToString(), SqlDbType.NVarChar));
                            //int UPDATE_REPLY_DETAIL_SQL = dbc.DbExecuteNonQuery(UPDATE_REPLY_DETAIL, ht);

                            //修正版具有驗證功能
                            string UPDATE_REPLY_DETAIL = @"UPDATE GM_SAL_ORDER_REPLY_DETAIL SET BAD_QTY = @BAD_QTY WHERE ORDER_REPLY_DETAIL_ID = @ORDER_REPLY_DETAIL_ID";
                            ht.Clear();

                            // --- 加入強制數字驗證邏輯 ---
                            string rawQty = i["BAD_QTY"] != null ? i["BAD_QTY"].ToString() : "0";
                            decimal validQty = 0;

                            // 嘗試將字串轉為數字
                            if (decimal.TryParse(rawQty, out validQty))
                            {
                                if (validQty < 0) validQty = 0; // 確保不為負數
                            }
                            else
                            {
                                validQty = 0; // 若包含文字或符號，強制歸零
                            }

                            // 存入驗證過後的數字字串
                            ht.Add("@BAD_QTY", new StructureSQLParameter(validQty.ToString(), SqlDbType.NVarChar));
                            // --- 修改結束 ---

                            ht.Add("@ORDER_REPLY_DETAIL_ID", new StructureSQLParameter(i["ORDER_REPLY_DETAIL_ID"].ToString(), SqlDbType.NVarChar));
                            int UPDATE_REPLY_DETAIL_SQL = dbc.DbExecuteNonQuery(UPDATE_REPLY_DETAIL, ht);
                        }
                    }
                    //if(bad_price.Count > 0)
                    //{
                    //    foreach(var i in bad_price)
                    //    {
                    //        string UPDATE_REPLY_DETAIL = @"UPDATE GM_SAL_ORDER_REPLY_DETAIL SET BAD_PRICE = @BAD_PRICE WHERE ORDER_REPLY_DETAIL_ID = @ORDER_REPLY_DETAIL_ID";
                    //        ht.Clear();
                    //        ht.Add("@BAD_PRICE", new StructureSQLParameter(i["BAD_PRICE"], SqlDbType.NVarChar));
                    //        ht.Add("@ORDER_REPLY_DETAIL_ID", new StructureSQLParameter(i["ORDER_REPLY_DETAIL_ID"].ToString(), SqlDbType.NVarChar));
                    //        int UPDATE_REPLY_DETAIL_SQL = dbc.DbExecuteNonQuery(UPDATE_REPLY_DETAIL, ht);
                    //    }
                    //}
                    if (bad_price.Count > 0)
                    {
                        foreach (var i in bad_price)
                        {
                            string UPDATE_REPLY_DETAIL = @"UPDATE GM_SAL_ORDER_REPLY_DETAIL SET BAD_PRICE = @BAD_PRICE WHERE ORDER_REPLY_DETAIL_ID = @ORDER_REPLY_DETAIL_ID";
                            ht.Clear();

                            // --- 加入金額驗證邏輯 Start ---
                            string rawPrice = i["BAD_PRICE"] != null ? i["BAD_PRICE"].ToString() : "0";
                            decimal validPrice = 0;

                            // 嘗試將字串轉為數字
                            if (decimal.TryParse(rawPrice, out validPrice))
                            {
                                // 金額也不應為負數
                                if (validPrice < 0) validPrice = 0;
                            }
                            else
                            {
                                // 轉型失敗（如含文字、符號），強制歸零
                                validPrice = 0;
                            }

                            // 存入驗證過後的數字
                            ht.Add("@BAD_PRICE", new StructureSQLParameter(validPrice.ToString(), SqlDbType.NVarChar));
                            // --- 加入金額驗證邏輯 End ---

                            ht.Add("@ORDER_REPLY_DETAIL_ID", new StructureSQLParameter(i["ORDER_REPLY_DETAIL_ID"].ToString(), SqlDbType.NVarChar));
                            int UPDATE_REPLY_DETAIL_SQL = dbc.DbExecuteNonQuery(UPDATE_REPLY_DETAIL, ht);
                        }
                    }
                    string sql_passNo = @"
                            SELECT CONVERT(NVARCHAR,R.REPLY_DATE,111) AS REPLY_DATE,S.e_mail,S.pass_no,P.SHOP_NAME,M.ORDER_NO,CONVERT(NVARCHAR,M.SHIP_DATE,111) AS SHIP_DATE FROM GM_PUR_ORDER_HEAD M
                            LEFT JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                            JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                            JOIN GM_SAL_ORDER_REPLY R ON R.ORDER_ID = M.ORDER_ID
                            WHERE M.ORDER_ID = @ORDER_ID
                        ";
                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
                    #region 寄信
                    //發送email pw.wang@yumeifarm.tw
                    EmailHelper eh = new EmailHelper(smtpServer, "<" + pass_result[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));

                    // ★修正 1: 改為 true (Gmail 強制要求 SSL/TLS)
                    eh.smtpEnabledSSL = true;
                    eh.smtpPort = 587;

                    eh.attachments = new List<System.Net.Mail.Attachment> { };
                    string feedback_sql = @"SELECT  (SELECT P.PRODUCT_NAME FROM GM_SAL_PRODUCT P WHERE P.PRODUCT_ID = D.PRODUCT_ID) AS PRODUCT_NAME
                                    ,D.BAD_QTY FROM GM_SAL_ORDER_REPLY M
                                    JOIN GM_SAL_ORDER_REPLY_DETAIL D ON M.ORDER_REPLY_ID = D.ORDER_REPLY_ID AND ISNULL(D.BAD_QTY,'') != CASE WHEN D.BAD_QTY = '0' THEN '0' ELSE '' END
                                    WHERE M.ORDER_ID = @ORDER_ID";
                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                    var FEEDBACK_DATA = dbc.FillToList<FEEDBACK_DATA>(feedback_sql, ht);
                    string content = "";
                    foreach (var i in FEEDBACK_DATA)
                    {
                        content += "<div class='text'>" + i.PRODUCT_NAME + "：損壞" + i.BAD_QTY + "公克(g)</div>";
                    }

                    //客戶回饋及玉美回覆
                    string msg_sql = @"select R.REPLY_MEMO,S.code_txt AS BAD_TYPE,R.MEMO from GM_SAL_ORDER_REPLY R
                                  JOIN SYSCOMMI S ON S.comm_no = 'BAD_TYPE' AND S.code_no = R.BAD_TYPE
                                  where R.ORDER_ID = @ORDER_ID";
                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));

                    var MESSAGE_DATA = dbc.FillToList<MESSAGE_DATA>(msg_sql, ht);

                    // {0} 回覆內容(處理方式) {1} 餐廳名稱 {2} 訂單編號 {3} 出貨日期 {4} 客訴日期 {5} 客訴原因 {6}反映內容 {7} 異常商品(商品+損壞克種)
                    eh.body = string.Format(emailHtml2, memo, pass_result[0].SHOP_NAME, pass_result[0].ORDER_NO, pass_result[0].SHIP_DATE, pass_result[0].REPLY_DATE, MESSAGE_DATA[0].BAD_TYPE, MESSAGE_DATA[0].REPLY_MEMO, content); //內容
                    eh.subject = string.Format("[{0}] 商品異常回覆通知", sysName); //標題

                    // ★修正 2: 補上寄信動作
                    try
                    {
                        // 檢查信箱是否為空
                        if (!string.IsNullOrEmpty(pass_result[0].e_mail))
                        {
                            eh.SendMail(); // 實際執行寄信
                        }

                        result.Add("OK", "TRUE");
                        result.Add("MSG", "客訴單結案通知已發送");
                    }
                    catch (Exception ex)
                    {
                        // 捕捉真實的 SMTP 錯誤訊息
                        result.Add("OK", "FALSE");
                        result.Add("MSG", "寄信失敗: " + ex.Message);
                    }

                    #endregion

                    /* ★修正 3: 將原本這段 _emailService 的程式碼註解掉或刪除，
                       因為它可能會報 "郵件伺服器暫時無法使用" 且較難除錯。

                    */
                    //string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                    //                  "您的訂單編號為：" + pass_result[0].ORDER_NO + "的訂單狀態已改為完成狀態" +
                    //                  "玉美訂單回覆:" + memo;

                    //string email = pass_result[0].e_mail;

                    //string body = string.Format(emailHtml2, memo, pass_result[0].SHOP_NAME, pass_result[0].ORDER_NO, pass_result[0].SHIP_DATE, pass_result[0].REPLY_DATE, MESSAGE_DATA[0].BAD_TYPE, MESSAGE_DATA[0].REPLY_MEMO, content); //內容
                    //string subject = string.Format("[{0}] 商品異常回覆通知", sysName); //標題
                    ////2025.07.16 NesH 使用EmailService發送審核通知郵件 
                    //var emailResult = _emailService.SendEmailParams(
                    //    toEmail: email,
                    //    subject: subject,
                    //    body: body,
                    //    logContext: "PLAED18 商品異常回報 [OrderFinish]"

                    //);

                    //if (emailResult.IsSuccess)
                    //{
                    //    result.Add("OK", "TRUE");
                    //    result.Add("MSG", emailResult.Message);
                    //}
                    //else
                    //{
                    //    result.Add("OK", "FALSE");
                    //    result.Add("MSG", emailResult.Message);
                    //}

                }
                catch (Exception ex)
                {
                    // 如果 result 已經有值，這裡可能會報錯，加判斷
                    if (!result.ContainsKey("OK"))
                    {
                        result.Add("OK", "FALSE");
                        result.Add("MSG", ex.ToString());
                    }
                }
            }
            else if (a_delta.name == "PostExcelReply")
            {
                string ORDER_NO = l_searchData["ORDER_NO"].ToString();
                string TRACK_NO = l_searchData["TRACK_NO"].ToString();
                string SHOP_NAME = l_searchData["SHOP_NAME"].ToString();
                string REPLY_DATE_B = l_searchData["REPLY_DATE_B"].ToString();
                string REPLY_DATE_E = l_searchData["REPLY_DATE_E"].ToString();
                string DELIVERY_ID = l_searchData["DELIVERY_ID"].ToString();
                string DELIVERY_SHIP_KIND = l_searchData["DELIVERY_SHIP_KIND"].ToString();
                string sql = "";

                sql = @"
SELECT DISTINCT (CASE O.IS_SPECIAL WHEN '1' THEN '是' ELSE '否' END ) AS IS_SPECIAL,
S.PASS_NA  + (CASE ISNULL(S1.SHOP_BRANCH,'') WHEN '' THEN '' ELSE '(' +  S1.SHOP_BRANCH +')' END) AS SHOP_NAME,C2.code_txt AS ORDER_STATUS,
CONVERT(varchar, H.PRE_SHIP_DATE, 111) AS PRE_SHIP_DATE , CONVERT(varchar, H.ORDER_DATE, 111) AS ORDER_DATE,
H.ORDER_ID,H.ORDER_NO,H.VENDOR_ID,H.SHOP_ID,H.BUYER_COPR_NO,H.BUYER_NAME,H.TAMT,H.TAX_RATE,H.TAX_TYPE,H.TNAMT,H.FREIGHT,H.STATUS,
H.PAYMENT_METHOD,H.RECEIV_ADDR,H.RECEIV_CITY,H.RECEIV_COUNTRY,H.RECEIV_EMAIL,
ISNULL(S1.SHOP_BNAME,'') + '-' +H.RECEIV_NAME RECEIV_NAME,H.RECEIV_TEL,H.SHIP_ADDR,H.SHIP_CITY,H.SHIP_COUNTRY,H.SHIP_EMAIL,H.SHIP_ID,H.SHIP_KIND,
H.SHIP_NAME,H.SHIP_TEL,H.SHIP_TYPE,H.STATUS_DATE,H.TRACK_NO,H.TRADE_NO,
H.TTAX,H.ACCEPTANCE_MEMO,H.CHECKED,H.CRT_DATE,H.CRT_NO,H.UPD_DATE,H.UPD_NO,H.MEMO AS ORDER_MEMO
,OR1.ORDER_REPLY_ID,OR1.REPLY_MEMO,OR1.MEMO,C3.CODE_TXT AS BAD_TYPE,CONVERT(varchar, OR1.REPLY_DATE, 111) AS REPLY_DATE,CONVERT(varchar, H.SHIP_DATE, 111) AS SHIP_DATE,H.DELIVERY_GROUP_ID,G.DELIVERY_GROUP_NAME,H.BTY_CUSTOMER_ID,H.BTY_CONSIGNEE_ID,ISNULL(S1.SHOP_BNAME,'')SHOP_BNAME,
C4.code_txt
FROM GM_PUR_ORDER_HEAD H
LEFT JOIN (
SELECT M.ORDER_ID,P.IS_SPECIAL FROM GM_PUR_ORDER_DETAIL M 
LEFT JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = M.PRODUCT_ID
WHERE P.IS_SPECIAL = 1
) O ON O.ORDER_ID = H.ORDER_ID
LEFT JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
LEFT JOIN SYSCOMMI C2 ON C2.comm_no = 'ORDER_STATUS' AND C2.code_no = H.STATUS
LEFT JOIN GM_BAS_DELIVERY_GROUP G ON G.DELIVERY_GROUP_ID = H.DELIVERY_GROUP_ID
JOIN SYSCOMMI C4 ON C4.comm_no = 'SHIP_KIND' AND C4.code_no = G.DELIVERY_SHIP_KIND
JOIN GM_SAL_ORDER_REPLY OR1 ON OR1.ORDER_ID = H.ORDER_ID
JOIN SYSCOMMI C3 ON C3.comm_no = 'BAD_TYPE' AND C3.code_no = OR1.BAD_TYPE
JOIN GM_PUR_SHOP S1 ON S1.SHOP_ID = H.SHOP_ID 
WHERE 1=1 
--AND H.STATUS IN('30')
ORDER BY REPLY_DATE DESC";
                ht.Clear();
                //訂單編號
                string l_SQL = "";
                if(ORDER_NO != "")
                {
                    l_SQL += " AND H.ORDER_NO like '%' + @ORDER_NO + '%' ";
                    ht.Add("@ORDER_NO", new StructureSQLParameter(ORDER_NO, SqlDbType.NVarChar));
                }
                //託運單號
                if(TRACK_NO != "")
                {
                    l_SQL += " AND H.TRACK_NO like '%' + @TRACK_NO + '%' ";
                    ht.Add("@TRACK_NO", new StructureSQLParameter(TRACK_NO, SqlDbType.NVarChar));
                }
                //店家名稱
                if(SHOP_NAME != "")
                {
                    l_SQL += " AND ISNULL(S.SHOP_BNAME,S.SHIP_NAME) like '%' + @SHOP_NAME + '%' ";
                    ht.Add("@SHOP_NAME", new StructureSQLParameter(SHOP_NAME, SqlDbType.NVarChar));
                }
                //異常日期
                if(REPLY_DATE_B != "")
                {
                    l_SQL += " AND (IsNull(OR1.REPLY_DATE,'') <= @REPLY_DATE_E)";
                    ht.Add("@REPLY_DATE_B", new StructureSQLParameter(REPLY_DATE_B, SqlDbType.NVarChar));
                }
                if(REPLY_DATE_E != "")
                {
                    l_SQL += " AND (IsNull(OR1.REPLY_DATE,'') >= @REPLY_DATE_B)";
                    ht.Add("@REPLY_DATE_E", new StructureSQLParameter(REPLY_DATE_E, SqlDbType.NVarChar));
                }

                //配送方式
                if(DELIVERY_ID != "0")
                {
                    l_SQL += " AND H.DELIVERY_GROUP_ID = @DELIVERY_GROUP_ID ";
                    ht.Add("@DELIVERY_GROUP_ID", new StructureSQLParameter(DELIVERY_ID, SqlDbType.NVarChar));
                }
                //出貨類型
                if(DELIVERY_SHIP_KIND != "")
                {
                    l_SQL += " AND G.DELIVERY_SHIP_KIND = @DELIVERY_SHIP_KIND ";
                    ht.Add("@DELIVERY_SHIP_KIND", new StructureSQLParameter(DELIVERY_SHIP_KIND, SqlDbType.NVarChar));
                }
                 sql = sql.Replace("1=1", "1=1 " + l_SQL);
                DataTable l_dt = dbc.FillDataTable(sql, ht);


                //加入序號、小計、總計欄位、訂單狀態設定

                //l_dt.Columns.Add("INDEX");
                //l_dt.Columns.Add("SUBTOTAL", typeof(Int32));
                //l_dt.Columns.Add("TOTAL");

                //l_dt.Columns["ORDER_DATE"].ReadOnly = false;
                //l_dt.Columns["R_ADDR"].ReadOnly = false;
                //l_dt.Columns["STATUS"].ReadOnly = false;
                //l_dt.Columns["PAY_METHOD"].ReadOnly = false;
                //l_dt.Columns["SHIP_KIND"].ReadOnly = false;
                //l_dt.Columns["INDEX"].SetOrdinal(9);
                //l_dt.Columns["SUBTOTAL"].SetOrdinal(14);
                //l_dt.Columns["TOTAL"].SetOrdinal(15);

                //int Rownum = l_dt.Rows.Count;
                //int Colnum = l_dt.Columns.Count;
                //int index = 0;

                

                ////加入空白列及總計
                //DataTable newDt = l_dt.Clone();
                //int newIndex = 0;
                //int newTotal = 0;
     

                XlsTool l_xlsTool = new XlsTool();
                l_xlsTool.DataSource = l_dt;
                l_xlsTool.isUseTemplate = true;
                l_xlsTool.TemplateFileName = "商品異常匯出範本.xlsx";
                l_xlsTool.SaveFileName = "商品異常單";
                l_xlsTool.isXlsColumns = false;

                List<XlsColumn> l_cols = new List<XlsColumn>();
                l_cols.Add(new XlsColumn("ORDER_NO", "訂單編號"));
                l_cols.Add(new XlsColumn("SHOP_NAME", "店家名稱"));
                l_cols.Add(new XlsColumn("REPLY_MEMO", "店家回覆資訊"));
                l_cols.Add(new XlsColumn("BAD_TYPE", "損壞類型"));
                l_cols.Add(new XlsColumn("MEMO", "玉美回覆資訊"));
                l_cols.Add(new XlsColumn("STATUS", "訂單狀態"));
                l_cols.Add(new XlsColumn("REPLY_DATE", "回覆日期"));
                l_cols.Add(new XlsColumn("TRACK_NO", "託運單號"));
                l_cols.Add(new XlsColumn("DELIVERY_GROUP_NAME", "配送方式"));
                l_cols.Add(new XlsColumn("CODE_TXT", "出貨類型"));

                #region 自訂欄位值
                List<XlsCustomCell> l_cells = new List<XlsCustomCell>();

                //取得報表表頭所需資料
                string strSql = @"SELECT * FROM SYSPASMI S WHERE S.VENDOR_ID <> 0";
                var vendor = dbc.FillToList<REPORT_INFO>(strSql, ht);
                //

                //string RP_START_DATE;
                //string RP_END_DATE;


                //印表人
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 2,
                    col_index = 10,
                    value = "印表人：" + UserInfo.getUserInfo(Session).PASS_NA,
                    type = XlsColumnType.Text
                });
                //印表日期
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 3,
                    col_index = 10,
                    value = "印表日期：" + DateTime.Now.ToString("yyyy/MM/dd"),
                    type = XlsColumnType.Text
                });
               
                #endregion

                #region Sheet 設定
                string l_SheetName1 = "商品異常單";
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
                foreach (JObject row in datas)
                {
                    try
                    {
                        string trackNO = row["TRACK_NO"].ToString();
                        string orderID = row["ORDER_ID"].ToString();

                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                        ht.Add("@TRACK_NO", new StructureSQLParameter(trackNO, SqlDbType.NVarChar));
                        string UPDATE_TRACK_NO = @"UPDATE GM_PUR_ORDER_HEAD SET TRACK_NO = @TRACK_NO 
                                                    WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                        int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_TRACK_NO, ht);
                        result.Add("OK", "TRUE");
                    }
                    catch (Exception ex)
                    {
                        result.Add("FALSE", "FALSE");
                        result.Add("MSG", ex);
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
        public string Email_OrderFeedback_Save()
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
.text{{
    font-weight:bold;
    font-size:18px;
}}
.color{{
    color:red;
}}
</style>
<body>
<div class='text color'>客服回覆：{0}</div>
<div class='text'>餐廳名稱：{1}</div>
<div class='text'>訂單編號 ：{2}</div>  
<div class='text'>出貨日期 ：{3}</div> 
<div class='text'>客訴日期 ：{4}</div>  
<div class='text color'>客訴原因 ：{5}</div>  
<div class='text color'>反映內容 ：{6}</div>  
<div class='text'>客訴商品 ：</div>  
{7}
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
                        if (rows.Length > 0 && check != "")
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
            }

            return doImportOKResult(l_Succ, l_Msg, l_dic);
        }
        #endregion
        public static object DeserializeInJson(object obj)
        {
            var SerObj = JsonConvert.SerializeObject(obj);
            var DesObj = JsonConvert.DeserializeObject(SerObj);

            return DesObj;
        }
    }
}
