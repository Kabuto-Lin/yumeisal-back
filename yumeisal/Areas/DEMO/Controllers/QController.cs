using KSIKernel_Core;
using KSIKernel_Core.Database;
using KSIKernel_Core.Report;
using yumeisal.App_Libs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace yumeisal.Areas.DEMO.Controllers
{
    [Area(nameof(DEMO))]
    public class QController : Controller
    {
        //
        // GET: /Demo/M/
        public ActionResult Index()
        {
            #region 檢查使用者使用程式的權限
            string l_viewName = "";
            if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
                return Redirect(l_viewName);
            #endregion
            #region 定義本程式使用到的[瀏覽按鍵](請將用不到按鍵mark起來)
            //Button加入User權限控管
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: false, delete: false, save: true, search: true, copy: false, expXls: false);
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

    public class apiQController : MasterApiController, IApiController.Q
    {
        /// <summary>
        /// ----初始化 initializing ----------------------------------------------
        /// GET: /api/api程式名稱/Init
        /// </summary>
        /// <returns>Return MasterClass</returns>
        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Searching += l_Master_Searching; //加入查詢條件
            Initialing += l_Master_Initialing; //加入下拉元件
            return doInitResult();
        }

        void l_Master_Initialing(object sender, EventArgs e)
        {
        }
        /// <summary>
        /// ----查詢doSearch ----------------------------------------------
        /// Post: /api/api程式名稱/Search
        /// </summary>
        /// <returns>return DataTable</returns>
        [System.Web.Http.HttpPost]
        public IActionResult Search([FromBody] SearchClass a_Search)
        {
            Searching += l_Master_Searching; //加入查詢條件
            return doSearchResult(a_Search);
        }

        /// <summary>
        /// ----主檔批次儲存BatchSave ----------------------------------------------
        /// Post: /api/api程式名稱/BatchSave
        /// </summary>
        /// <returns>return DataTable</returns>
        [System.Web.Http.HttpPost]
        public IActionResult BatchSave(DeltaMD a_dr)
        {
            return doPostResult(enStatus.BatchSave, a_dr);
        }

        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@" Select M.* From DEMOMI M Where 1=1 order by m.id ");
            return new MasterClass()
            {
                tableName = "DEMOMI",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[1] { "ID" },
                notNullField = new string[2] { "NAME", "SEX" },//不可空白欄位
                noEditButInsertField = new string[0] { },//不可編輯,但可新增欄位
                noEditField = new string[1] { "ID" }, //不可編輯欄位 
                searchData = new SearchClass() { NAME = "", SEX = "" }//查詢條件預設值
            };
        }

        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {
            public int ID_B { get; set; }
            public int ID_E { get; set; }
            public string NAME { get; set; }
            public string SEX { get; set; }
        }

        //查詢事件，組SQL
        void l_Master_Searching(object sender, SearchingEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            string l_SQL = "";
            //ID 起
            if (!string.IsNullOrEmpty(General.nvl(l_Search.ID_B, "").ToString()))
            {
                l_SQL = l_SQL + "  AND (IsNull(@IDB,'') = '' OR  m.ID >= @IDB)  ";
                e.ht.Add("@IDB", new StructureSQLParameter(l_Search.ID_B, SqlDbType.Int));
            }
            //ID 迄
            if (!string.IsNullOrEmpty(General.nvl(l_Search.ID_E, "").ToString()))
            {
                l_SQL = l_SQL + "  AND (IsNull(@IDE,'') = '' OR  m.ID <= @IDE)  ";
                e.ht.Add("@IDE", new StructureSQLParameter(l_Search.ID_E, SqlDbType.Int));
            }
            //名稱
            if (!string.IsNullOrEmpty(l_Search.NAME))
            {
                l_SQL = l_SQL + "  AND (IsNull(m.NAME,'') like '%'+@NAME+'%') ";
                e.ht.Add("@NAME", new StructureSQLParameter(l_Search.NAME, SqlDbType.NVarChar));
            }
            //性別
            if (!string.IsNullOrEmpty(l_Search.SEX))
            {
                l_SQL = l_SQL + "  AND (IsNull(m.SEX,'') = @SEX ) ";
                e.ht.Add("@SEX", new StructureSQLParameter(l_Search.SEX, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        //匯出Excel
        [System.Web.Http.HttpPost]
        public IActionResult ExpXls([FromBody] SearchClass a_Search)
        {
            Searching += l_Master_Searching; //加入查詢條件
            //加入欄位定義
            List<XlsColumn> l_cols = new List<XlsColumn>
            {
                new XlsColumn("ID", "代碼"),
                new XlsColumn("NAME", "姓名"),
                new XlsColumn("SEX", "性別")
            };
            return doExpXlsResult(a_Search, l_cols);
        }

        //以下為Excel分頁範例, 使用時必須將名稱改為ExpXls  -----------------------------
        [System.Web.Http.HttpPost]
        public IActionResult ExpXls2([FromBody] SearchClass a_Search)
        {
            Searching += l_Master_Searching; //加入查詢條件
            //加入Detail 1 欄位定義
            List<XlsColumn> l_cols_D1 = new List<XlsColumn>
            {
                new XlsColumn("ID", "代碼"),
                new XlsColumn("NAME", "姓名"),
                new XlsColumn("SEX", "性別")
            };
            //2個分頁
            List<XlsColumn>[] l_detailCols = new List<XlsColumn>[2] { l_cols_D1, l_cols_D1 };

            masterClass.searchData = a_Search;
            masterClass.isPaging = false; //使不分頁
            fillMasterData();
            DataSet l_ds = new DataSet();
            //第1頁資料
            DataTable l_dt1 = masterClass.masterData.Clone(); //複製schema
            l_ds.Tables.Add(l_dt1);
            l_dt1.TableName = "第1頁";
            //複製過濾後第1頁資料 (條件COMM_NO <= '30')
            foreach (DataRow l_row in masterClass.masterData.Select("ID <= 30"))
            {
                l_dt1.ImportRow(l_row);
            }
            //第2頁資料
            DataTable l_dt2 = masterClass.masterData.Clone(); //複製schema
            l_ds.Tables.Add(l_dt2);
            l_dt2.TableName = "第2頁";
            //複製過濾後第2頁資料 (條件COMM_NO > '30')
            foreach (DataRow l_row in masterClass.masterData.Select("ID > 30"))
            {
                l_dt2.ImportRow(l_row);
            }
            return doExpDetailXlsResult(l_ds, l_detailCols);
        }

        //列印
        [System.Web.Http.HttpPost]
        public IActionResult Print(SearchClass a_Search)
        {
            DBController dbc = new DBController();
            string l_UseDB = _config.GetValue<string>("appSettings:UseDB");
            string connectionString = _config.GetConnectionString(l_UseDB);
            Dictionary<string, string> parameters = new Dictionary<string, string>();

            //設定報表
            List<FastReportContent> fastReportContents = new List<FastReportContent>
            {
                //報表名稱,參數,起始頁碼,資料
                new FastReportContent("DEMO.frx", "Table", parameters, 0, connectionString)
            };

            FastReportTool fastReportTool = new FastReportTool(fastReportContents, "fastReportDEMO");
            return DoPrintResult(fastReportTool, a_Search.reportKind);
        }
    }
}
