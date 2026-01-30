/* 
  程式名稱: 折價券查詢發送資訊
  系統代號: PLAED39
  作    者: 施育霖
  日    期: 2023/01/09
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
  2023/01/10  施育霖      刪除改為停用
  2023/01/10  施育霖      增加派送功能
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
using System.Linq;
using System.Text;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Hosting;
using yumeisal.Services;
using System.Drawing;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED39Controller : Controller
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

    public class apiPLAED39Controller : MasterApiController, IApiController.M
    {
        #region UrlHelper
        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;
        #endregion
        public apiPLAED39Controller(IWebHostEnvironment webHostEnvironment, IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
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
            Searching += l_Master_Searching;
            return doInitResult();
        }
        void l_Master_Initialing(object sender, EventArgs e)
        {
            addOpData("COUPON_KIND", "SELECT S1.CODE_NO AS [KEY], S1.CODE_TXT AS [DESC] FROM SYSCOMMI S1 WHERE 1=1 AND S1.COMM_NO = 'COUPON_KIND' ORDER BY S1.CODE_NO");
            addOpData("COUPON_TYPE", "SELECT S2.CODE_NO AS [KEY], S2.CODE_TXT AS [DESC] FROM SYSCOMMI S2 WHERE 1=1 AND S2.COMM_NO = 'COUPON_TYPE' ORDER BY S2.CODE_NO");
            addOpData("STATUS", "SELECT S3.CODE_NO AS [KEY], S3.CODE_TXT AS [DESC] FROM SYSCOMMI S3 WHERE 1=1 AND S3.COMM_NO = 'COUPON_STATUS' ORDER BY S3.CODE_NO");
            addOpData("SHOP_ID", "SELECT S4.SHOP_ID AS [KEY] , ISNULL(S4.SHOP_BNAME,S4.SHOP_NAME) AS [DESC] FROM GM_PUR_SHOP S4 WHERE 1=1 ORDER BY S4.SHOP_ID");
            addOpData("PRODUCT_TYPE_ID", "SELECT PRODUCT_TYPE_ID  AS [KEY],PRODUCT_TYPE_NAME AS [DESC] FROM GM_SAL_PRODUCT_TYPE where 1=1 and STATUS = '1'");

        }
        #endregion

        #region CRUD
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

        void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            if (e.status == enStatus.Insert)
            {
                e.newRow["DEL_CD"] = "1";
                if (e.newRow["COUPON_KIND"].ToString() == "01")
                {
                    e.newRow["COUPON_DISCOUNT"] = null;
                }

                if (e.newRow["COUPON_TYPE"].ToString() == "01")
                {
                    e.newRow["COUPON_DAYS"] = null;
                }
                else if (e.newRow["COUPON_TYPE"].ToString() == "02")
                {
                    e.newRow["COUPON_BDATE"] = null;
                    e.newRow["COUPON_EDATE"] = null;
                }
                if(e.newRow["COUPON_KIND"].ToString() == "02")
                {
                    if(Convert.ToInt64(e.newRow["COUPON_DISCOUNT"]) > 500)
                    {
                        e.cancel = true;
                        e.message = "優惠卷金額不可超過500";
                    }
                }
            }
            else if (e.status == enStatus.Edit)
            {
                if (e.newRow["COUPON_KIND"].ToString() == "01")
                {
                    e.newRow["COUPON_DISCOUNT"] = null;
                }

                if (e.newRow["COUPON_TYPE"].ToString() == "01")
                {
                    e.newRow["COUPON_DAYS"] = null;
                }else if(e.newRow["COUPON_TYPE"].ToString() == "02")
                {
                    e.newRow["COUPON_BDATE"] = null;
                    e.newRow["COUPON_EDATE"] = null;
                }
                if(e.newRow["COUPON_KIND"].ToString() == "02")
                {
                    if(Convert.ToInt64(e.newRow["COUPON_DISCOUNT"]) > 500)
                    {
                        e.cancel = true;
                        e.message = "優惠卷金額不可超過500";
                    }
                }
            }

        }
        #endregion

        #region 主檔
        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"
                SELECT DISTINCT S1.code_txt AS COUPON_KIND,
                        ISNULL(H.SHOP_BNAME,H.SHOP_NAME) AS SHOP_NAME  
                        ,M.COUPON_DISCOUNT
                        ,CONVERT(NVARCHAR,D.SEND_DATE,111) AS SEND_DATE
                        ,CASE WHEN M.COUPON_DAYS IS NULL THEN
                        CONVERT(NVARCHAR,ISNULL(M.COUPON_BDATE,M.COUPON_DATE),111) + '~' + CONVERT(NVARCHAR,ISNULL(M.COUPON_EDATE,DATEADD(DAY,M.COUPON_DAYS,M.COUPON_DATE)),111) ELSE
                        CONVERT(NVARCHAR,ISNULL(M.COUPON_BDATE,M.COUPON_DATE),111) + '~' +CONVERT(NVARCHAR,DATEADD(DAY,M.COUPON_DAYS,M.COUPON_DATE),111) END AS USE_DATE
                        ,M.MEMO
						,ISNULL(D1.IS_ALREADY,0) AS IS_ALREADY
						,ISNULL(D2.IS_NEVER,0) AS IS_NEVER
						,ISNULL(D1.IS_ALREADY,0) + ISNULL(D2.IS_NEVER,0) AS COUPON_QTY
						,D.COUPON_ID
                        FROM GM_SAL_COUPON_D D
                        JOIN SYSCOMMI S1 ON S1.comm_no = 'COUPON_KIND' AND D.COUPON_KIND = S1.code_no
                        JOIN GM_PUR_SHOP H ON H.SHOP_ID = D.SHOP_ID
                        JOIN GM_SAL_COUPON M ON M.COUPON_ID = D.COUPON_ID
						LEFT JOIN (
						SELECT COUNT(M.ORDER_HEAD_ID) IS_ALREADY ,M.COUPON_ID,M.SEND_DATE,M.SHOP_ID  FROM GM_SAL_COUPON_D M WHERE M.ORDER_HEAD_ID IS NOT NULL GROUP BY M.COUPON_ID,M.SEND_DATE,M.SHOP_ID
						) D1 ON D1.COUPON_ID = D.COUPON_ID AND D1.SEND_DATE = D.SEND_DATE AND D1.SHOP_ID = D.SHOP_ID
						LEFT JOIN(
						SELECT COUNT(M.COUPON_ID) IS_NEVER ,M.COUPON_ID,M.SEND_DATE,M.SHOP_ID  FROM GM_SAL_COUPON_D M WHERE M.ORDER_HEAD_ID IS NULL GROUP BY M.COUPON_ID,M.SEND_DATE,M.SHOP_ID
						) D2 ON D2.COUPON_ID = D.COUPON_ID AND D2.SEND_DATE = D.SEND_DATE AND D2.SHOP_ID = D.SHOP_ID
                        WHERE 1=1 
ORDER BY SEND_DATE DESC
            ");
            return new MasterClass()
            {
                tableName = "GM_SAL_COUPON",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[] { "COUPON_ID" },
                notNullField = new string[] { "COUPON_ID" },//不可空白欄位
                noEditButInsertField = new string[0] { },//不可編輯,但可新增欄位
                noEditField = new string[] { }, //不可編輯欄位 
                searchData = new SearchClass() {  }//查詢條件預設值
            };
        }

        public class SearchClass : ISearchClass
        {
            public string COUPON_DATE { get; set; }
            public string COUPON_KIND { get; set; }
            public string COUPON_TYPE { get; set; }
            public string STATUS { get; set; }
            public int COUPON_DAYS { get; set; }
            public int COUPON_DISCOUNT { get; set; }
            public string COUPON_NAME { get; set; }
            public string COUPON_BDATE { get; set; }
            public string COUPON_EDATE { get; set; }
            public string COUPON_SENDDATE_B { get; set; }
            public string COUPON_SENDDATE_E { get; set; }
            public string MEMO { get; set; }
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
            //折價券名稱
            if (!string.IsNullOrEmpty(l_Search.COUPON_NAME))
            {
                l_SQL = l_SQL + "  AND (IsNull(M.COUPON_NAME,'') like '%' + @COUPON_NAME + '%') ";
                e.ht.Add("@COUPON_NAME", new StructureSQLParameter(l_Search.COUPON_NAME, SqlDbType.NVarChar));
            }
            //折價券種類
            if (!string.IsNullOrEmpty(l_Search.COUPON_KIND))
            {
                l_SQL = l_SQL + "  AND (IsNull(M.COUPON_KIND,'') = @COUPON_KIND) ";
                e.ht.Add("@COUPON_KIND", new StructureSQLParameter(l_Search.COUPON_KIND, SqlDbType.NVarChar));
            }
            //折價券類型
            if (!string.IsNullOrEmpty(l_Search.COUPON_TYPE))
            {
                l_SQL = l_SQL + "  AND (IsNull(M.COUPON_TYPE,'') = @COUPON_TYPE) ";
                e.ht.Add("@COUPON_TYPE", new StructureSQLParameter(l_Search.COUPON_TYPE, SqlDbType.NVarChar));
            }
            //折價券狀態
            if (!string.IsNullOrEmpty(l_Search.STATUS))
            {
                l_SQL = l_SQL + "  AND (IsNull(M.STATUS,'') = @STATUS) ";
                e.ht.Add("@STATUS", new StructureSQLParameter(l_Search.STATUS, SqlDbType.NVarChar));
            }
            //起始日期
            if (!string.IsNullOrEmpty(l_Search.COUPON_BDATE))
            {
                l_SQL = l_SQL + "  AND (ISNULL(M.COUPON_BDATE,M.COUPON_DATE) >= @COUPON_BDATE) ";
                e.ht.Add("@COUPON_BDATE", new StructureSQLParameter(l_Search.COUPON_BDATE, SqlDbType.DateTime));
            }
            //結束日期
            if (!string.IsNullOrEmpty(l_Search.COUPON_EDATE))
            {
                l_SQL = l_SQL + "  AND ( CASE WHEN M.COUPON_DAYS IS NULL THEN ISNULL(M.COUPON_EDATE,'') ELSE DATEADD(DAY, M.COUPON_DAYS, M.COUPON_DATE) END <= @COUPON_EDATE)";
                e.ht.Add("@COUPON_EDATE", new StructureSQLParameter(l_Search.COUPON_EDATE, SqlDbType.DateTime));
            }
            //發送日期區間
            if(!string.IsNullOrEmpty(l_Search.COUPON_SENDDATE_B))
            {
                l_SQL = l_SQL + "  AND (ISNULL(D.SEND_DATE,'') >= @COUPON_SENDDATE_B) ";
                e.ht.Add("@COUPON_SENDDATE_B", new StructureSQLParameter(l_Search.COUPON_SENDDATE_B, SqlDbType.DateTime));
            }
            if(!string.IsNullOrEmpty(l_Search.COUPON_SENDDATE_E))
            {
                l_SQL = l_SQL + "  AND (ISNULL(D.SEND_DATE,'') <= @COUPON_SENDDATE_E) ";
                e.ht.Add("@COUPON_SENDDATE_E", new StructureSQLParameter(l_Search.COUPON_SENDDATE_E, SqlDbType.DateTime));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            
        }
        #endregion

        #region 功能
        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {
            Dictionary<string, object> l_searchData = a_delta.oldRow;
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
            Dictionary<string, object> result = new Dictionary<string, object>();
            SeqNumService SeqNumService = new SeqNumService();


            if (a_delta.name == "COUPONDATA")
            {   
                try
                {
                string COUPON_NAME = l_searchData["COUPON_NAME"].ToString();
                string COUPON_KIND = l_searchData["COUPON_KIND"].ToString();
                string COUPON_TYPE = l_searchData["COUPON_TYPE"].ToString();
                string STATUS = l_searchData["STATUS"].ToString();
                string COUPON_BDATE = l_searchData["COUPON_BDATE"].ToString() != "" ? Convert.ToDateTime(l_searchData["COUPON_BDATE"].ToString()).ToString("yyyy-MM-dd") : "";
                string COUPON_EDATE = l_searchData["COUPON_EDATE"].ToString() != "" ? Convert.ToDateTime(l_searchData["COUPON_EDATE"].ToString()).ToString("yyyy-MM-dd") : "";
                
                    string SQL = @"
                         SELECT DISTINCT S1.code_txt AS COUPON_KIND,
                        ISNULL(H.SHOP_BNAME,H.SHOP_NAME) AS SHOP_NAME  
                        ,M.COUPON_DISCOUNT
                        ,CONVERT(NVARCHAR,D.SEND_DATE,111) AS SEND_DATE
                        ,CASE WHEN M.COUPON_DAYS IS NULL THEN
                        CONVERT(NVARCHAR,ISNULL(M.COUPON_BDATE,M.COUPON_DATE),111) + '~' + CONVERT(NVARCHAR,ISNULL(M.COUPON_EDATE,DATEADD(DAY,M.COUPON_DAYS,M.COUPON_DATE)),111) ELSE
                        CONVERT(NVARCHAR,ISNULL(M.COUPON_BDATE,M.COUPON_DATE),111) + '~' +CONVERT(NVARCHAR,DATEADD(DAY,M.COUPON_DAYS,M.COUPON_DATE),111) END AS USE_DATE
                        ,M.MEMO
						,ISNULL(D1.IS_ALREADY,0) AS IS_ALREADY
						,ISNULL(D2.IS_NEVER,0) AS IS_NEVER
						,ISNULL(D1.IS_ALREADY,0) + ISNULL(D2.IS_NEVER,0) AS COUPON_QTY
						,D.COUPON_ID
                        FROM GM_SAL_COUPON_D D
                        JOIN SYSCOMMI S1 ON S1.comm_no = 'COUPON_KIND' AND D.COUPON_KIND = S1.code_no
                        JOIN GM_PUR_SHOP H ON H.SHOP_ID = D.SHOP_ID
                        JOIN GM_SAL_COUPON M ON M.COUPON_ID = D.COUPON_ID
						LEFT JOIN (
						SELECT COUNT(M.ORDER_HEAD_ID) IS_ALREADY ,M.COUPON_ID,M.SEND_DATE,M.SHOP_ID  FROM GM_SAL_COUPON_D M WHERE M.ORDER_HEAD_ID IS NOT NULL GROUP BY M.COUPON_ID,M.SEND_DATE,M.SHOP_ID
						) D1 ON D1.COUPON_ID = D.COUPON_ID AND D1.SEND_DATE = D.SEND_DATE AND D1.SHOP_ID = D.SHOP_ID
						LEFT JOIN(
						SELECT COUNT(M.COUPON_ID) IS_NEVER ,M.COUPON_ID,M.SEND_DATE,M.SHOP_ID  FROM GM_SAL_COUPON_D M WHERE M.ORDER_HEAD_ID IS NULL GROUP BY M.COUPON_ID,M.SEND_DATE,M.SHOP_ID
						) D2 ON D2.COUPON_ID = D.COUPON_ID AND D2.SEND_DATE = D.SEND_DATE AND D2.SHOP_ID = D.SHOP_ID
                        WHERE 1=1 ";
                    string searchSQL = "";
                    ht.Clear();
                    #region 查詢條件
                    if(COUPON_NAME != null && COUPON_NAME != "")
                    {
                        searchSQL = searchSQL + " AND (IsNull(M.COUPON_NAME,'') like '%' + @COUPON_NAME + '%')";
                        ht.Add("@COUPON_NAME", new StructureSQLParameter(COUPON_NAME, SqlDbType.NVarChar));
                    }
                    if(COUPON_KIND != null && COUPON_KIND != "")
                    {
                        searchSQL = searchSQL + "AND (IsNull(M.COUPON_KIND,'') = @COUPON_KIND) ";
                        ht.Add("@COUPON_KIND", new StructureSQLParameter(COUPON_KIND, SqlDbType.NVarChar));
                    }
                    if(COUPON_TYPE != null && COUPON_TYPE != "")
                    {
                        searchSQL = searchSQL + "AND (IsNull(M.COUPON_TYPE,'') = @COUPON_TYPE) ";
                        ht.Add("@COUPON_TYPE", new StructureSQLParameter(COUPON_TYPE, SqlDbType.NVarChar));
                    }
                    if(STATUS != null && STATUS != "")
                    {
                        searchSQL = searchSQL + "AND (IsNull(M.STATUS,'') = @STATUS) ";
                        ht.Add("@STATUS", new StructureSQLParameter(STATUS, SqlDbType.NVarChar));
                    }
                    if(COUPON_BDATE != null && COUPON_BDATE != "")
                    {
                        searchSQL = searchSQL + "AND (ISNULL(M.COUPON_BDATE,M.COUPON_DATE) >= @COUPON_BDATE) ";
                        ht.Add("@COUPON_BDATE", new StructureSQLParameter(COUPON_BDATE, SqlDbType.NVarChar));
                    }
                    if(COUPON_EDATE != null && COUPON_EDATE != "")
                    {
                        searchSQL = searchSQL + "AND ( CASE WHEN M.COUPON_DAYS IS NULL THEN ISNULL(M.COUPON_EDATE,'') ELSE DATEADD(DAY, M.COUPON_DAYS, M.COUPON_DATE) END <= @COUPON_EDATE)  ";
                        ht.Add("@COUPON_EDATE", new StructureSQLParameter(COUPON_EDATE, SqlDbType.NVarChar));
                    }
                    SQL = SQL.Replace("1=1", "1=1 " + searchSQL);
                    #endregion
                    DataTable l_dt = dbc.FillDataTable(SQL, ht);

                    XlsTool l_xlsTool = new XlsTool();
                    l_xlsTool.DataSource = l_dt;
                    l_xlsTool.isUseTemplate = true;
                    l_xlsTool.TemplateFileName = "折價卷資料範例.xlsx";
                    l_xlsTool.SaveFileName = "折價卷資料";
                    l_xlsTool.isXlsColumns = false;
                    
                    List<XlsColumn> l_cols = new List<XlsColumn>();
                    l_cols.Add(new XlsColumn("COUPON_KIND", "折價卷類型"));
                    l_cols.Add(new XlsColumn("SHOP_NAME", "發配店家"));
                    l_cols.Add(new XlsColumn("COUPON_DISCOUNT", "金額"));
                    l_cols.Add(new XlsColumn("IS_ALREADY", "已使用張數"));
                    l_cols.Add(new XlsColumn("IS_NEVER", "未使用張數"));
                    l_cols.Add(new XlsColumn("COUPON_QTY", "總張數"));
                    l_cols.Add(new XlsColumn("SEND_DATE", "發配時間", XlsColumnType.DateTime));
                    l_cols.Add(new XlsColumn("USE_DATE", "使用期限", XlsColumnType.DateTime));
                    //l_cols.Add(new XlsColumn("USE_STATUS", "使用狀態"));
                    l_cols.Add(new XlsColumn("MEMO", "備註"));

                    #region 自訂欄位值
                    List<XlsCustomCell> l_cells = new List<XlsCustomCell>();
                    
                    //印表人
                    l_cells.Add(new XlsCustomCell()
                    {
                        row_index = 2,
                        col_index = 1,
                        value = "印表人：" + UserInfo.getUserInfo(HttpContext.Session).PASS_NO,
                        type = XlsColumnType.Text
                    });
                    //訂單區間
                    if(COUPON_BDATE != "" && COUPON_EDATE != "")
                    {
                        l_cells.Add(new XlsCustomCell()
                        {
                            row_index = 3,
                            col_index = 1,
                            value = "起始日期：" + COUPON_BDATE ,
                            type = XlsColumnType.Text
                        });
                        l_cells.Add(new XlsCustomCell()
                        {
                            row_index = 3,
                            col_index = 5,
                            value = "結束日期：" + COUPON_EDATE ,
                            type = XlsColumnType.Text
                        });
                    }
                    else if(COUPON_BDATE != "")
                    {
                        l_cells.Add(new XlsCustomCell()
                        {
                            row_index = 3,
                            col_index = 1,
                            value = "起始日期：" + COUPON_BDATE ,
                            type = XlsColumnType.Text
                        });
                    }
                    else if(COUPON_EDATE != "" )
                    {
                        l_cells.Add(new XlsCustomCell()
                        {
                            row_index = 3,
                            col_index = 1,
                            value = "結束日期：" + COUPON_EDATE ,
                            type = XlsColumnType.Text
                        });
                    }

                    //印表日期
                    l_cells.Add(new XlsCustomCell()
                    {
                        row_index = 2,
                        col_index = 5,
                        value = "印表日期：" + DateTime.Now.ToString("yyyy/MM/dd"),
                        type = XlsColumnType.Text
                    });
                    #endregion
                    #region Sheet 設定
                    string l_SheetName1 = "折價卷資料";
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
                catch (Exception ex)
                {
                    result.Add("FALSE", "FALSE");
                    result.Add("MSG", ex);
                }
            }
            else if (a_delta.name == "doSend")
            {
                int amount = Int32.Parse(l_searchData["Amount"].ToString());
                string coupon_id = l_searchData["COUPON_ID"].ToString();
                string coupon_kind = l_searchData["COUPON_KIND"].ToString();
                string coupon_type = l_searchData["COUPON_TYPE"].ToString();
                string shop_id = l_searchData["SHOP_ID"].ToString();
                string send_date = l_searchData["SEND_DATE"].ToString();
                string coupon_bdate = l_searchData["COUPON_BDATE"].ToString();
                string coupon_edate = l_searchData["COUPON_EDATE"].ToString();
                string coupon_discount = "0";
                if (l_searchData["COUPON_DISCOUNT"].ToString() != null && l_searchData["COUPON_DISCOUNT"].ToString() != "")
                {
                    coupon_discount = l_searchData["COUPON_DISCOUNT"].ToString();
                }

                try
                {
                    for (int i = 0 ; i < amount ; i++)
                    {
                        var coupon_no = SeqNumService.getSeqNum("SP_SYS_SEQ", "ksi", "PLA", "GM_SAL_COUPON_D", "COUPON_NO").FirstOrDefault().Value;
                        
                        string send_sql = @"INSERT INTO GM_SAL_COUPON_D
                                             (COUPON_ID , COUPON_NO , SHOP_ID , SEND_DATE , COUPON_KIND , COUPON_TYPE , COUPON_BDATE , COUPON_EDATE , COUPON_DISCOUNT , STATUS , FLAG , UPD_DATE , UPD_NO , CRT_DATE , CRT_NO)
                                            VALUES
                                             (@COUPON_ID , @COUPON_NO , @SHOP_ID , @SEND_DATE , @COUPON_KIND , @COUPON_TYPE , @COUPON_BDATE , @COUPON_EDATE , @COUPON_DISCOUNT , @STATUS , @FLAG , @UPD_DATE , @UPD_NO , @CRT_DATE , @CRT_NO)";
                        ht.Clear();
                        ht.Add("@COUPON_ID", new StructureSQLParameter(coupon_id, SqlDbType.Int));
                        ht.Add("@COUPON_NO", new StructureSQLParameter(coupon_no, SqlDbType.NVarChar));
                        ht.Add("@SHOP_ID", new StructureSQLParameter(shop_id, SqlDbType.Int));
                        ht.Add("@SEND_DATE", new StructureSQLParameter(send_date, SqlDbType.NVarChar));
                        ht.Add("@COUPON_KIND", new StructureSQLParameter(coupon_kind, SqlDbType.NVarChar));
                        ht.Add("@COUPON_TYPE", new StructureSQLParameter(coupon_type, SqlDbType.NVarChar));
                        ht.Add("@COUPON_BDATE", new StructureSQLParameter(coupon_bdate, SqlDbType.NVarChar));
                        ht.Add("@COUPON_EDATE", new StructureSQLParameter(coupon_edate, SqlDbType.NVarChar));
                        ht.Add("@COUPON_DISCOUNT", new StructureSQLParameter(coupon_discount, SqlDbType.Int));
                        ht.Add("@STATUS", new StructureSQLParameter("00", SqlDbType.NVarChar));
                        ht.Add("@FLAG", new StructureSQLParameter("", SqlDbType.NVarChar));
                        ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                        ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                        ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                        ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));

                        int send = dbc.DbExecuteNonQuery(send_sql, ht);
                    }
                    

                    result.Add("OK", "TRUE");
                }
                catch (Exception ex)
                {
                    result.Add("FALSE", "FALSE");
                    result.Add("MSG", ex);
                }
            }



            return new OkObjectResult(result);
        }
        #endregion
    }
}
