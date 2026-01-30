
/* 
  程式名稱: 宅配配送單匯出
  系統代號: PLAED26
  作    者: 施育霖
  日    期: 2022/12/05
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
*/

using KSIKernel_Core;
using KSIKernel_Core.Database;
using yumeisal.App_Libs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Security;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using static yumeisal.Areas.PLA.Controllers.PLAED16Controller;
using System.IO;
using System.Data.Common;
using Microsoft.AspNetCore.Hosting;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED26Controller : Controller
    {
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
    }

    public class apiPLAED26Controller : MasterApiController, IApiController.MD
    {
        #region UrlHelper
        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;
        #endregion

        public apiPLAED26Controller(IWebHostEnvironment webHostEnvironment, IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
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
				H.TTAX,H.BOX_QTY,H.ACCEPTANCE_MEMO,H.CHECKED,H.CRT_DATE,H.CRT_NO,H.UPD_DATE,H.UPD_NO,H.DELIVERY_GROUP_ID,G.DELIVERY_GROUP_NAME,H.BTY_CUSTOMER_ID,H.BTY_CONSIGNEE_ID,ISNULL(S1.SHOP_BNAME,'')SHOP_BNAME
                FROM GM_PUR_ORDER_HEAD H
                LEFT JOIN (
                SELECT M.ORDER_ID,P.IS_SPECIAL FROM GM_PUR_ORDER_DETAIL M 
                LEFT JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = M.PRODUCT_ID
                WHERE P.IS_SPECIAL = 1
                ) O ON O.ORDER_ID = H.ORDER_ID
				LEFT JOIN GM_BAS_DELIVERY_GROUP G ON G.DELIVERY_GROUP_ID = H.DELIVERY_GROUP_ID
                LEFT JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
                LEFT JOIN SYSCOMMI C2 ON C2.comm_no = 'ORDER_STATUS' AND C2.code_no = H.STATUS
                LEFT JOIN GM_PUR_SHOP S1 ON S1.SHOP_ID = H.SHOP_ID
LEFT JOIN (
SELECT C3.code_txt,D.COUPON_DISCOUNT,D.ORDER_HEAD_ID,H.MEMO AS COUPON_MEMO
FROM GM_SAL_COUPON_D D 
JOIN GM_SAL_COUPON H ON H.COUPON_ID = D.COUPON_ID
JOIN SYSCOMMI C3 ON C3.COMM_NO = 'COUPON_KIND' AND C3.code_no = D.COUPON_KIND AND D.COUPON_KIND !='01')
D ON D.ORDER_HEAD_ID = H.ORDER_ID
                WHERE 1=1 
                AND TAMT<>0
                AND H.STATUS != '99'
                AND H.STATUS IN ('01','10','11','20')
                ORDER BY H.ORDER_ID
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
            //if(!string.IsNullOrEmpty(l_Search.STATUS))
            //{
            //    l_SQL = l_SQL + "  AND (IsNull(H.STATUS,'') = @STATUS ";
            //    e.ht.Add("@STATUS", new StructureSQLParameter(l_Search.STATUS, SqlDbType.NVarChar));
            //}
            //l_SQL = l_SQL + "  AND (IsNull(H.STATUS,'') in ('10','20')) ";
            //訂單編號
            if (!string.IsNullOrEmpty(l_Search.ORDER_NO))
            {
                l_SQL = l_SQL + "  AND (IsNull(H.ORDER_NO,'') like '%' + @ORDER_NO + '%') ";
                e.ht.Add("@ORDER_NO", new StructureSQLParameter(l_Search.ORDER_NO, SqlDbType.NVarChar));
            }
            //託運單號
            if (!string.IsNullOrEmpty(l_Search.TRACK_NO))
            {
                l_SQL = l_SQL + "  AND (IsNull(H.TRACK_NO,'') like '%' + @TRACK_NO + '%') ";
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


        public class ORDER_DETIAL
        {
            public int ORDER_ID { get; set; }
            public int ORDER_DETAIL_ID { get; set; }
        }

        public class PRODUCT
        {
            public string PRODUCT_NAME { get; set; }
            public string SHIP_TYPE { get; set; }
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
                string ORDER_NO = l_searchData["ORDER_NO"].ToString();
                string TRACK_NO = l_searchData["TRACK_NO"].ToString();
                string SHOP_NAME = l_searchData["SHOP_NAME"].ToString();
                string ORDER_DATE = l_searchData["ORDER_DATE"].ToString();
                string SHIP_DATE = l_searchData["SHIP_DATE"].ToString();
                string DELIVERY_ID = l_searchData["DELIVERY_ID"].ToString();
                string DELIVERY_SHIP_KIND = l_searchData["DELIVERY_SHIP_KIND"].ToString();

                string sql = @"SELECT distinct D.COUPON_MEMO,
                                H.ORDER_ID,
                                H.ORDER_NO,
                                H.BOX_QTY,H.PAYMENT_METHOD,
                                isnull(B.BOX_NO,'1') AS BOX_NO,
                                case isnull(B.BOX_NO,'1') when '1' then (case H.PAYMENT_METHOD when '10' then (case H.PAYMENT_USE when '00' then H.TAMT END) else '0' end) else '0' end TAMT,
                                CONVERT(VARCHAR,isnull(H.BOX_QTY,'1')) + '-' +  CONVERT(VARCHAR,isnull(B.BOX_NO,'1')) + '，' +H.MEMO MEMO,
                                ISNULL(S1.SHOP_BNAME,'') + '-' +H.RECEIV_NAME RECEIV_NAME,
                                H.RECEIV_TEL,
                                H.RECEIV_CITY + H.RECEIV_COUNTRY + H.RECEIV_ADDR AS RECEIV_ADDR,
                                '玉美' AS SHIP_NAME,
                                '(04)2693-7388' AS SHIP_TEL,
                                '台中市大肚區南榮路70巷8號' AS SHIP_ADDR,
                                CONVERT(VARCHAR,H.SHIP_DATE,111) AS SHIP_DATE,
								CONVERT(VARCHAR,H.SHIP_DATE+1,111) AS ARRIVE_DATE,
                                ISNULL(S1.SHOP_PRINCIPAL_TEL,'')SHOP_PRINCIPAL_TEL,
								1 AS PERIOD,
                                PRODUCT_NAME = (
                                 SELECT cast(T.PRODUCT_NAME AS nvarchar) + '*'+ CONVERT(VARCHAR,T.QTY) +''+ ';'
                                 FROM (
                                 SELECT HD.ORDER_DETAIL_ID, isnull(B.BOX_NO,'1')BOX_NO,ISNULL(B.QTY,ISNULL(HD.QTY_NEW,HD.QTY)) AS QTY,P.PRODUCT_NAME,HD.ORDER_ID
                                 FROM GM_PUR_ORDER_DETAIL HD
                                 LEFT JOIN GM_SAL_PRODUCT P ON HD.PRODUCT_ID = P.PRODUCT_ID
                                 LEFT JOIN GM_PUR_ORDER_BOX B ON HD.ORDER_DETAIL_ID = B.ORDER_DETAIL_ID
                                 WHERE ISNULL(HD.QTY_NEW,HD.QTY) > 0
                                 ) T
                                 WHERE HD.ORDER_ID = T.ORDER_ID and T.BOX_NO =  isnull(B.BOX_NO,'1')
                                 FOR XML PATH('')
                                )
                                FROM GM_PUR_ORDER_HEAD H
                                LEFT JOIN GM_PUR_ORDER_DETAIL HD ON H.ORDER_ID = HD.ORDER_ID
                                LEFT JOIN GM_PUR_ORDER_BOX B ON HD.ORDER_DETAIL_ID = B.ORDER_DETAIL_ID
                                LEFT JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
                                LEFT JOIN GM_BAS_DELIVERY_GROUP G ON G.DELIVERY_GROUP_ID = H.DELIVERY_GROUP_ID
								LEFT JOIN GM_PUR_SHOP S1 ON S1.SHOP_ID = H.SHOP_ID
 LEFT JOIN (
                                SELECT C3.code_txt,D.COUPON_DISCOUNT,D.ORDER_HEAD_ID,H.MEMO AS COUPON_MEMO
                                FROM GM_SAL_COUPON_D D 
                                JOIN GM_SAL_COUPON H ON H.COUPON_ID = D.COUPON_ID
                                JOIN SYSCOMMI C3 ON C3.COMM_NO = 'COUPON_KIND' AND C3.code_no = D.COUPON_KIND AND D.COUPON_KIND !='01')
                                D ON D.ORDER_HEAD_ID = H.ORDER_ID
                                WHERE H.STATUS in (10,11,20) AND H.TAMT<>0";
                ht.Clear();
                //訂單編號
                if (ORDER_NO != "")
                {
                    sql += " AND H.ORDER_NO like '%' + @ORDER_NO + '%' ";
                    ht.Add("@ORDER_NO", new StructureSQLParameter(ORDER_NO, SqlDbType.NVarChar));
                }
                //託運單號
                if (TRACK_NO != "")
                {
                    sql += " AND H.TRACK_NO like '%' + @TRACK_NO + '%' ";
                    ht.Add("@TRACK_NO", new StructureSQLParameter(TRACK_NO, SqlDbType.NVarChar));
                }
                //商家名稱
                if (SHOP_NAME != "")
                {
                    sql += " AND S.PASS_NA like '%' + @SHOP_NAME + '%' ";
                    ht.Add("@SHOP_NAME", new StructureSQLParameter(SHOP_NAME, SqlDbType.NVarChar));
                }
                //訂單日期
                if (ORDER_DATE != "")
                {
                    sql += " AND H.ORDER_DATE = @ORDER_DATE ";
                    ht.Add("@ORDER_DATE", new StructureSQLParameter(ORDER_DATE, SqlDbType.NVarChar));
                }
                //出貨日期
                if (SHIP_DATE != "")
                {
                    sql += " AND H.SHIP_DATE = @SHIP_DATE ";
                    ht.Add("@SHIP_DATE", new StructureSQLParameter(SHIP_DATE, SqlDbType.NVarChar));
                }

                //配送方式
                if (DELIVERY_ID != "0")
                {
                    sql += " AND H.DELIVERY_GROUP_ID = @DELIVERY_GROUP_ID ";
                    ht.Add("@DELIVERY_GROUP_ID", new StructureSQLParameter(DELIVERY_ID, SqlDbType.NVarChar));
                }
                //出貨類型
                if (DELIVERY_SHIP_KIND != "")
                {
                    sql += " AND G.DELIVERY_SHIP_KIND = @DELIVERY_SHIP_KIND ";
                    ht.Add("@DELIVERY_SHIP_KIND", new StructureSQLParameter(DELIVERY_SHIP_KIND, SqlDbType.NVarChar));
                }
                DataTable l_dt = dbc.FillDataTable(sql, ht);

                #region 計算特殊欄位
                l_dt.Columns.Add("SHIP_TYPE");
                l_dt.Columns["SHIP_TYPE"].SetOrdinal(2);

                ArrayList tmpAMT = new ArrayList();
                for (var i = 0; i < l_dt.Rows.Count; i++)
                {
                    #region 溫層
                    string sql_ship_type = @"SELECT MAX(P.SHIP_TYPE) AS SHIP_TYPE
                                             FROM GM_SAL_PRODUCT P
                                             LEFT JOIN GM_PUR_ORDER_DETAIL D ON D.PRODUCT_ID = P.PRODUCT_ID
                                             WHERE ORDER_ID = @ORDER_ID";
                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(l_dt.Rows[i]["ORDER_ID"], SqlDbType.NVarChar));
                    var ship_type = dbc.FillToList<PRODUCT>(sql_ship_type,ht);

                    string ship_type_txt = "";
                    if (ship_type[0].SHIP_TYPE == "00")
                    {
                        ship_type_txt = "1";//常溫
                    }else if (ship_type[0].SHIP_TYPE == "01")
                    {
                        ship_type_txt = "2";//冷藏
                    }

                    l_dt.Rows[i]["SHIP_TYPE"] = ship_type_txt;
                    #endregion

                    #region 金額
                    tmpAMT.Add(l_dt.Rows[i]["TAMT"]);
                    l_dt.Rows[i]["TAMT"] = 0;
                    l_dt.Rows[0]["TAMT"] = tmpAMT[0];
                    if (i > 0 && l_dt.Rows[i]["ORDER_ID"] != l_dt.Rows[i-1]["ORDER_ID"])
                    {
                        l_dt.Rows[i]["TAMT"] = tmpAMT[i];
                    }
                    #endregion

                    #region 品項字串處理
                    if(l_dt.Rows[i]["PRODUCT_NAME"].ToString() != "")
                    l_dt.Rows[i]["PRODUCT_NAME"] = l_dt.Rows[i]["PRODUCT_NAME"].ToString()[..^1];
                    #endregion
                }
                #endregion

                XlsTool l_xlsTool = new XlsTool();
                l_xlsTool.DataSource = l_dt;
                l_xlsTool.isUseTemplate = true;
                l_xlsTool.TemplateFileName = "宅配配送單匯出範本.xlsx";
                l_xlsTool.SaveFileName = "宅配配送單";
                l_xlsTool.isXlsColumns = false;

                List<XlsColumn> l_cols = new List<XlsColumn>();
                l_cols.Add(new XlsColumn("ORDER_NO", "訂單單號"));
                l_cols.Add(new XlsColumn("SHIP_TYPE", "溫層"));
                l_cols.Add(new XlsColumn("", "箱號"));
                l_cols.Add(new XlsColumn("TAMT", "金額"));
                l_cols.Add(new XlsColumn("MEMO", "備註"));
                l_cols.Add(new XlsColumn("RECEIV_NAME", "收貨人"));
                l_cols.Add(new XlsColumn("RECEIV_TEL", "電話"));
                l_cols.Add(new XlsColumn("SHOP_PRINCIPAL_TEL", "手機"));
                l_cols.Add(new XlsColumn("RECEIV_ADDR", "收貨人地址"));
                l_cols.Add(new XlsColumn("SHIP_NAME", "寄件人"));
                l_cols.Add(new XlsColumn("SHIP_TEL", "電話"));
                l_cols.Add(new XlsColumn("SHIP_ADDR", "寄件人地址"));
                l_cols.Add(new XlsColumn("SHIP_DATE", "出貨日", XlsColumnType.DateTime));
                l_cols.Add(new XlsColumn("ARRIVE_DATE", "到貨日", XlsColumnType.DateTime));
                l_cols.Add(new XlsColumn("PERIOD", "時段"));
                l_cols.Add(new XlsColumn("PRODUCT_NAME", "品項"));
                //l_cols.Add(new XlsColumn("COUPON_MEMO", "折讓備註"));

                #region 自訂欄位值
                List<XlsCustomCell> l_cells = new List<XlsCustomCell>();

                //印表人
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 2,
                    col_index = 16,
                    value = "印表人：" + UserInfo.getUserInfo(Session).PASS_NA,
                    type = XlsColumnType.Text
                });
                //出貨日期
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 3,
                    col_index = 1,
                    value = "出貨日期：" + SHIP_DATE,
                    type = XlsColumnType.Text
                });
                //印表日期
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 3,
                    col_index = 16,
                    value = "印表日期：" + DateTime.Now.ToString("yyyy/MM/dd"),
                    type = XlsColumnType.Text
                });
                #endregion

                #region Sheet 設定
                string l_SheetName1 = "宅配配送單";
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
    }
}
