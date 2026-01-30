
/* 
  程式名稱: 箱號維護
  系統代號: PLAED25
  作    者: 施育霖
  日    期: 2022/12/01
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
UPDATE PG/DATE: 家弘/2026.01.13
    UPD_DESC: 小數點修正，出貨單匯出金額欄位改為整數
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
    public class PLAED25Controller : Controller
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

    public class apiPLAED25Controller : MasterApiController, IApiController.MD 
    {
        #region UrlHelper
        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;
        #endregion    
        public apiPLAED25Controller(IWebHostEnvironment webHostEnvironment, IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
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
                AND H.STATUS != '99'
                AND H.STATUS IN ('01','10','11')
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
,BOX_NO = left((
SELECT cast(T.BOX_NO AS nvarchar) +  ';'
FROM (
SELECT isnull(B.BOX_NO,'1')BOX_NO,B.ORDER_DETAIL_ID
FROM GM_PUR_ORDER_BOX B
) T
WHERE HD.ORDER_DETAIL_ID = T.ORDER_DETAIL_ID
FOR XML PATH('')),len((
SELECT cast(T.BOX_NO AS nvarchar) +  ';'
FROM (
SELECT isnull(B.BOX_NO,'1')BOX_NO,B.ORDER_DETAIL_ID
FROM GM_PUR_ORDER_BOX B
) T
WHERE HD.ORDER_DETAIL_ID = T.ORDER_DETAIL_ID
FOR XML PATH('')))-1)  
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
                                WHERE M.ORDER_ID = @ORDER_ID  AND ISNULL(M.STATUS,'') != '99' 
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

        //QuOther
        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta) 
        {
            Dictionary<string, object> l_searchData = a_delta.oldRow;
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
            Dictionary<string, object> result = new Dictionary<string, object>();

            if (a_delta.name == "OrderSave")
            {
                string ORDER_ID = l_searchData["ORDER_ID"].ToString();
                int BOX_QTY = int.Parse(l_searchData["BOX_QTY"].ToString());
                JArray BoxNoArray = JArray.FromObject(l_searchData["BoxNoArray"]);


                //查詢資料庫中是否有資料
                string sql_query = @"SELECT *
                                     FROM GM_PUR_ORDER_BOX
                                     WHERE ORDER_ID = @ORDER_ID";
                ht.Clear();
                ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                var queryResult = dbc.FillDataTable(sql_query, ht);

                if (queryResult.Rows.Count == 0)
                {
                    for (int i = 0; i < BOX_QTY; i++)
                    {
                        string sql_BoxNo = @"INSERT INTO GM_PUR_ORDER_BOX(ORDER_ID , ORDER_DETAIL_ID, BOX_NO , QTY , UPD_DATE , UPD_NO ,CRT_DATE , CRT_NO)
                                         VALUES (@ORDER_ID , @ORDER_DETAIL_ID , @BOX_NO , @QTY , @UPD_DATE , @UPD_NO ,@CRT_DATE , @CRT_NO)";

                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(BoxNoArray[i][0], SqlDbType.NVarChar));
                        ht.Add("@BOX_NO", new StructureSQLParameter(BoxNoArray[i][1], SqlDbType.NVarChar));
                        ht.Add("@QTY", new StructureSQLParameter(BoxNoArray[i][2], SqlDbType.NVarChar));
                        ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                        ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                        ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                        ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                        int InsertBoxNo = dbc.DbExecuteNonQuery(sql_BoxNo, ht);
                    }
                }
                else
                {
                    string delete_BoxNo = @"DELETE FROM GM_PUR_ORDER_BOX WHERE ORDER_ID = @ORDER_ID";
                    ht.Clear();
                    ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                    int DeleteBoxNo = dbc.DbExecuteNonQuery(delete_BoxNo,ht);

                    for (int i = 0; i < BOX_QTY; i++)
                    {
                        string sql_BoxNo = @"INSERT INTO GM_PUR_ORDER_BOX(ORDER_ID , ORDER_DETAIL_ID, BOX_NO , QTY , UPD_DATE , UPD_NO ,CRT_DATE , CRT_NO)
                                         VALUES (@ORDER_ID , @ORDER_DETAIL_ID , @BOX_NO , @QTY , @UPD_DATE , @UPD_NO ,@CRT_DATE , @CRT_NO)";

                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(BoxNoArray[i][0], SqlDbType.NVarChar));
                        ht.Add("@BOX_NO", new StructureSQLParameter(BoxNoArray[i][1], SqlDbType.NVarChar));
                        ht.Add("@QTY", new StructureSQLParameter(BoxNoArray[i][2], SqlDbType.NVarChar));
                        ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                        ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                        ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                        ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                        int InsertBoxNo = dbc.DbExecuteNonQuery(sql_BoxNo, ht);
                    }
                }

                try
                {
                    result.Add("MSG", "存檔成功");
                    result.Add("OK", "TRUE");
                }
                catch (Exception ex)
                {
                    result.Add("FALSE", "TRUE");
                    result.Add("MSG", ex.ToString());
                }
            }

            if (a_delta.name == "PostExcelFromShipDate")
            {
                string ORDER_NO = l_searchData["ORDER_NO"].ToString();
                string TRACK_NO = l_searchData["TRACK_NO"].ToString();
                string SHOP_NAME = l_searchData["SHOP_NAME"].ToString();
                string ORDER_DATE = l_searchData["ORDER_DATE"].ToString();
                string SHIP_DATE = l_searchData["SHIP_DATE"].ToString();
                string DELIVERY_ID = l_searchData["DELIVERY_ID"].ToString();
                string DELIVERY_SHIP_KIND = l_searchData["DELIVERY_SHIP_KIND"].ToString();

                string sql = @"SELECT distinct 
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
                                WHERE H.STATUS in ('01','10','11')";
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
                    var ship_type = dbc.FillToList<PRODUCT>(sql_ship_type, ht);

                    string ship_type_txt = "";
                    if (ship_type[0].SHIP_TYPE == "00")
                    {
                        ship_type_txt = "1";//常溫
                    }
                    else if (ship_type[0].SHIP_TYPE == "01")
                    {
                        ship_type_txt = "2";//冷藏
                    }

                    l_dt.Rows[i]["SHIP_TYPE"] = ship_type_txt;
                    #endregion

                    #region 金額
                    tmpAMT.Add(l_dt.Rows[i]["TAMT"]);
                    l_dt.Rows[i]["TAMT"] = 0;
                    l_dt.Rows[0]["TAMT"] = tmpAMT[0];
                    if (i > 0 && l_dt.Rows[i]["ORDER_ID"] != l_dt.Rows[i - 1]["ORDER_ID"])
                    {
                        l_dt.Rows[i]["TAMT"] = tmpAMT[i];
                    }
                    #endregion

                    #region 品項字串處理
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
    }
}
