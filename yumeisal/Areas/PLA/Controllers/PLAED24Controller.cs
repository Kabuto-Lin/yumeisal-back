/* 
  程式名稱: 分店對點單
  系統代號: PLAED24
  作    者: 廖才智
  日    期: 2022/11/29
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
using Newtonsoft.Json;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Http.Results;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]

    public class PLAED24Controller : Controller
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
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: false, delete: false, save: false, search: false, copy: false, print: false, expXls: false, expDetailXls: false, xls: false);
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

    public class apiPLAED24Controller : MasterApiController, IApiController.MD
    {
        #region UrlHelper
        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;
        #endregion
        public apiPLAED24Controller(IWebHostEnvironment webHostEnvironment, IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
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
            addOpData("SHOP_LIST", @"SELECT SHOP_ID AS [KEY],SHOP_NAME AS [DESC]
FROM GM_PUR_SHOP A
WHERE 1=1
AND SHOP_KIND = '02'
AND SHOP_TYPE = '01'");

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
            Dictionary<string, object> l_Data_O = e.oldRow; //主檔舊資料
            Dictionary<string, object> l_Data_N = e.newRow; //主檔新資料
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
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
                WHERE 1=1 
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
                l_SQL = l_SQL + "  AND (IsNull(S.pass_na,'') like '%' + @SHOP_NAME + '%')";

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

            if (a_delta.name == "GetTable")
            {
                string shop_name = @"合計";
                var SHOP_ID = l_searchData["SHOP_ID"].ToString();
                var SHIP_DATE = l_searchData["SHIP_DATE"].ToString();
                //string date_simple = "2022-06-21";
                string sql = "";

                sql = @"SELECT UPPER(REPLACE(REPLACE((REPLACE( ISNULL(  C.SHOP_BNAME,C.SHOP_NAME)+ (case  isnull(C.SHOP_BRANCH,'') when '' then '' else '_'+ C.SHOP_BRANCH end), '(', '')),')',''),'-','_'))SHOP_NAME
,C.SHOP_ID
FROM GM_PUR_ORDER_HEAD A
JOIN GM_PUR_ORDER_DETAIL A1 ON A.ORDER_ID = A1.ORDER_ID
JOIN GM_PUR_SHOP C ON A.SHOP_ID = C.SHOP_ID
JOIN GM_SAL_PRODUCT D ON A1.PRODUCT_ID = D.PRODUCT_ID
WHERE 1=1
AND (C.FARTHER_ID = @SHOP_ID OR C.SHOP_ID=@SHOP_ID)
AND (A.SHIP_DATE = @SHIP_DATE)

AND (A.STATUS != '99')
GROUP BY C.SHOP_NAME,C.SHOP_ID,C.SHOP_BRANCH,C.SHOP_BNAME
ORDER BY ISNULL(  C.SHOP_BNAME,C.SHOP_NAME)";
                ht.Clear();
                ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));
                ht.Add("@SHIP_DATE", new StructureSQLParameter(SHIP_DATE, SqlDbType.NVarChar));

                DataTable l_dt = dbc.FillDataTable(sql, ht);

                if (l_dt.Rows.Count > 0)
                {
                    shop_name = "";
                    for (var i = 0; i < l_dt.Rows.Count; i++)
                    {
                        if (shop_name != "")
                        {
                            shop_name = shop_name + "," + l_dt.Rows[i]["SHOP_NAME"].ToString();

                        }
                        else
                        {
                            shop_name = l_dt.Rows[i]["SHOP_NAME"].ToString();
                        }
                         shop_name = shop_name.Replace(" ", "_");
                         shop_name = shop_name.Replace("　", "_");
                    }
                    shop_name = shop_name + ",合計";
                }


                sql = @"SELECT *
FROM (
	(SELECT REPLACE(REPLACE((REPLACE( ISNULL(  C.SHOP_BNAME,C.SHOP_NAME)+ (case  isnull(C.SHOP_BRANCH,'') when '' then '' else '_'+ C.SHOP_BRANCH end), '(', '')),')',''),'-','_')SHOP_NAME
,D.PRODUCT_ID,D.PRODUCT_NAME,D.SPEC,D.UNIT,isnull(sum(ISNULL(A1.QTY_NEW,A1.QTY)),0)QTY
FROM GM_PUR_ORDER_HEAD A
JOIN GM_PUR_ORDER_DETAIL A1 ON A.ORDER_ID = A1.ORDER_ID
JOIN GM_PUR_SHOP C ON A.SHOP_ID = C.SHOP_ID
JOIN GM_SAL_PRODUCT D ON A1.PRODUCT_ID = D.PRODUCT_ID
WHERE 1=1
AND (C.FARTHER_ID = @SHOP_ID OR C.SHOP_ID=@SHOP_ID)
AND(A.SHIP_DATE = @SHIP_DATE)
AND (A.STATUS != '99')
AND (A.STATUS != '98')
AND (A.STATUS != '04')

group by C.SHOP_ID,C.SHOP_NAME,C.SHOP_BNAME
,D.PRODUCT_ID,D.PRODUCT_NAME,C.SHOP_BRANCH,D.SPEC,D.UNIT
union
SELECT '合計'SHOP_NAME
,D.PRODUCT_ID,D.PRODUCT_NAME,D.SPEC,D.UNIT,sum(ISNULL(A1.QTY_NEW,A1.QTY))QTY
FROM GM_PUR_ORDER_HEAD A
JOIN GM_PUR_ORDER_DETAIL A1 ON A.ORDER_ID = A1.ORDER_ID
JOIN GM_PUR_SHOP C ON A.SHOP_ID = C.SHOP_ID
JOIN GM_SAL_PRODUCT D ON A1.PRODUCT_ID = D.PRODUCT_ID
WHERE 1=1
AND (C.FARTHER_ID = @SHOP_ID OR C.SHOP_ID=@SHOP_ID)
AND(A.SHIP_DATE = @SHIP_DATE)
AND (A.STATUS != '99')
AND (A.STATUS != '98')
AND (A.STATUS != '04')

group by D.PRODUCT_ID,D.PRODUCT_NAME,D.SPEC,D.UNIT)
) t 
PIVOT (
	-- 設定彙總欄位及方式
	MAX(QTY) 
	-- 設定轉置欄位，並指定轉置欄位中需彙總的條件值作為新欄位
	FOR SHOP_NAME IN (" + shop_name + @")
) p";
                //--AND(A.SHIP_DATE = @SHIP_DATE)
                //    --AND(A.SHIP_DATE = @SHIP_DATE)
                ht.Clear();
                ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));
                ht.Add("@SHIP_DATE", new StructureSQLParameter(SHIP_DATE, SqlDbType.NVarChar));

                DataTable l_dt2 = dbc.FillDataTable(sql, ht);
                result.Add("shop", l_dt);

                result.Add("result", l_dt2);

                return new OkObjectResult(JsonConvert.SerializeObject(result));
            }

            if (a_delta.name == "doExportGrid")
            {

                Newtonsoft.Json.JsonSerializerSettings settings = new Newtonsoft.Json.JsonSerializerSettings
                {
                    TypeNameHandling = TypeNameHandling.All //Any value except TypeNameHandling.None isvulnerable
                };


                List<XlsColumn> l_cols = new List<XlsColumn>();
                var a = a_delta.oldRow["columsData"].ToString();
                JArray colums = JArray.Parse(a_delta.oldRow["columsData"].ToString());

                foreach (var obj in colums)
                {
                    l_cols.Add(new XlsColumn(obj["field"].ToString(), obj["displayName"].ToString(), XlsColumnType.Auto));
                }

                DataTable dt = (DataTable)JsonConvert.DeserializeObject(a_delta.oldRow["masterData"].ToString(), (typeof(DataTable)), settings);


                string title = General.nvl(a_delta.oldRow["title"], "").ToString();
                string l_fileName = DateTime.Now.ToString("yyyyMMddHHmmssff") + ".xlsx";
                string l_path = Path.GetFullPath("zTmp");
                string l_fileNameWithPath = Path.Combine(l_path, l_fileName);
                UtilityBase.DataTable2XlsFile("分店對點單", dt, l_cols, l_fileNameWithPath);
                result.Add("FileName", l_fileName);
                result.Add("SaveName", Uri.EscapeDataString(title + "_" + l_fileName));
                return new OkObjectResult(JsonConvert.SerializeObject(result));
            }
            if (a_delta.name == "doExportGrid2")
            {
                Newtonsoft.Json.JsonSerializerSettings settings = new Newtonsoft.Json.JsonSerializerSettings
                {
                    TypeNameHandling = TypeNameHandling.All //Any value except TypeNameHandling.None isvulnerable
                };


                List<XlsColumn> l_cols = new List<XlsColumn>();
                var a = a_delta.oldRow["columsData"].ToString();
                JArray colums = JArray.Parse(a_delta.oldRow["columsData"].ToString());

                foreach (var obj in colums)
                {
                    l_cols.Add(new XlsColumn(obj["field"].ToString(), obj["displayName"].ToString(), XlsColumnType.Auto));
                }

                DataTable dt = (DataTable)JsonConvert.DeserializeObject(a_delta.oldRow["masterData"].ToString(), (typeof(DataTable)), settings);

                XlsTool l_xlsTool = new XlsTool();
                l_xlsTool.DataSource = dt;
                l_xlsTool.isUseTemplate = true;
                l_xlsTool.TemplateFileName = "分店對點單.xlsx";
                l_xlsTool.SaveFileName =  "分店對點單" + DateTime.Now.ToString("yyyyMMddHHmm");
                l_xlsTool.isXlsColumns = true;

                #region 自訂欄位值
                List<XlsCustomCell> l_cells = new List<XlsCustomCell>();


                //string RP_START_DATE;
                //string RP_END_DATE;
                //出貨日
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 1,
                    col_index = 1,
                    value = "出貨日期：" + l_searchData["SHIP_DATE"].ToString(),
                    type = XlsColumnType.Text
                });
                //印表人
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 2,
                    col_index = 1,
                    value = "印表人：" + UserInfo.getUserInfo(Session).PASS_NA,
                    type = XlsColumnType.Text
                });

                //印表日期
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 2,
                    col_index = 3,
                    value = "印表日期：" + DateTime.Now.ToString("yyyy/MM/dd"),
                    type = XlsColumnType.Text
                });

                //印表日期
                l_cells.Add(new XlsCustomCell()
                {
                    row_index = 3,
                    col_index = 1,
                    value = "總公司：" + l_searchData["SHOP_NAME"].ToString(),
                    type = XlsColumnType.Text
                });

                #endregion

                #region Sheet 設定
                string l_SheetName1 = "分店對點單";
                l_xlsTool.XlsSheets.Add(new XlsSheet()
                {
                    SheetName = l_SheetName1,
                    XlsColumns = l_cols,
                    XlsCustomCells = l_cells,
                    StartPoint = new Point(1, 4)
                });
                #endregion

                dt.TableName = l_SheetName1;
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
