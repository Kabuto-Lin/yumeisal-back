
/* 
  程式名稱: 查詢部門
  系統代號: SYS
  作    者: 張哲瑋
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
*/
using KSIKernel_Core;
using KSIKernel_Core.Database;
using yumeisal.App_Libs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace yumeisal.Areas.SYS.Controllers
{
    [Area(nameof(SYS))]
    public class SYSPAS010Q1Controller : Controller
    {
        //
        // GET: /SYS/SYSPAS010Q1/
        public ActionResult Index()
        {
            #region 檢查使用者使用程式的權限
            string l_viewName = "";
            if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
                return Redirect(l_viewName);
            #endregion
            #region 定義本程式使用到的[瀏覽按鍵](請將用不到按鍵mark起來)
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(save: true, search: true);
            UserPermissions.AddUserPri(Request, navBtns, HttpContext.Session);
            ViewBag.NavBtns = navBtns;
            #endregion
            var l_ctr = HttpContext.Request.RouteValues["controller"].ToString();
            //回應controller名稱相同的網頁，例MKCMNUMI.cshtml，附檔名.cshtml可以省略
            return View(l_ctr);
        }
    }
    public class apiSYSPAS010Q1Controller : MasterApiController, IApiController.Q
    {       /// <summary>
            /// ----初始化 initializing ----------------------------------------------
            /// GET: /api/api程式名稱/Init
            /// </summary>
            /// <returns>Return MasterClass</returns>
        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            this.Searching += l_Master_Searching; //加入查詢條件
            this.Initialing += l_Master_Initialing; //加入下拉元件
            // (l_Master.searchData as SearchClass).COMM_NA = myMvcObj.PosLib(System.Web.HttpContext.Current.HttpContext.Session).MK_NO;
            return this.doInitResult();
        }

        void l_Master_Initialing(object sender, EventArgs e)
        {
            MasterClass l_Master = (MasterClass)sender;
            //加入來自SQL的下拉，命名為STR_NO

            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"  select '' [KEY], '全部' [DESC]
union all
select dpd_no[KEY], dpd_na[DESC]
from
SYSDPDMI
where dpd_level = 0
order by[KEY]  ");
            this.addOpData("OpLevel1", l_SQL.ToString());

            StringBuilder l_SQL2 = new StringBuilder();
            l_SQL2.Append(@" select '' [GROUP],'' [KEY], '全部' [DESC]
union all
select dpd_sn[GROUP], dpd_no[KEY], dpd_na[DESC]
from
SYSDPDMI
where dpd_level = 1
order by[KEY] ");
            this.addOpData("OpLevel2", l_SQL2.ToString());
        }
        /// <summary>
        /// ----查詢doSearch ----------------------------------------------
        /// Post: /api/api程式名稱/Search
        /// </summary>
        /// <returns>return DataTable</returns>
        [System.Web.Http.HttpPost]
        public IActionResult Search([FromBody] SearchClass a_Search)
        {
            this.Searching += l_Master_Searching; //加入查詢條件
            return this.doSearchResult(a_Search);
        }

        /// <summary>
        /// ----主檔批次儲存BatchSave ----------------------------------------------
        /// Post: /api/api程式名稱/BatchSave
        /// </summary>
        /// <returns>return DataTable</returns>
        [System.Web.Http.HttpPost]
        public IActionResult BatchSave([FromBody] DeltaMD a_dr)
        {
            return this.doPostResult(enStatus.BatchSave, a_dr);
        }

        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(" select dpd_sn,dpd_no,dpd_na  ");
            l_SQL.Append("   from SYSDPDMI  m");
            l_SQL.Append(" where 1=1  AND m.dpd_no <>'' ");
            l_SQL.Append(" order by m.dpd_sn ,m.dpd_no  ");
            //回傳Master Object 
            return new MasterClass()
            {
                tableName = "SYSDPDMI",
                isNoDataFirstLoad = true, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[0] { },
                notNullField = new string[0] { },//不可空白欄位
                noEditButInsertField = new string[0] { },//不可編輯,但可新增欄位
                noEditField = new string[0] { }, //不可編輯欄位 
                noCopyField = null,//不複製欄位
                searchData = new SearchClass() { },//查詢條件預設值
                rptNa = ""
            };
        }


        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {
            //代碼
            public string DEPTNO { get; set; }

        }

        //查詢事件，組SQL
        void l_Master_Searching(object sender, SearchingEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            string l_SQL = "";

            //代碼
            if (!string.IsNullOrEmpty(l_Search.DEPTNO))
            {
                l_SQL = l_SQL + "  and (m.dpd_sn = @DEPTNO or m.dpd_no = @DEPTNO )  ";
                e.ht.Add("@DEPTNO", new StructureSQLParameter(l_Search.DEPTNO, SqlDbType.NVarChar));
            }

            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        //匯出Excel
        [System.Web.Http.HttpPost]
        public IActionResult ExpXls(SearchClass a_Search)
        {
            this.Searching += l_Master_Searching; //加入查詢條件
            //加入欄位定義
            List<XlsColumn> l_cols = new List<XlsColumn>();
            l_cols.Add(new XlsColumn("COMM_NO", "類別代碼"));
            return this.doExpXlsResult(a_Search, l_cols);
        }

        //以下為Excel分頁範例, 使用時必須將名稱改為ExpXls  -----------------------------
        [System.Web.Http.HttpPost]
        public IActionResult ExpXls2(SearchClass a_Search)
        {
            this.Searching += l_Master_Searching; //加入查詢條件
            //加入Detail 1 欄位定義
            List<XlsColumn> l_cols_D1 = new List<XlsColumn>();
            l_cols_D1.Add(new XlsColumn("COMM_NO", "類別代碼"));
            l_cols_D1.Add(new XlsColumn("COMM_NA", "類別中文"));
            l_cols_D1.Add(new XlsColumn("SYS_ID", "系統代碼"));
            l_cols_D1.Add(new XlsColumn("SYS_ID_C", "系統中文"));
            l_cols_D1.Add(new XlsColumn("CODE_LEN", "Code長度", XlsColumnType.Int));//設定型別範例
            l_cols_D1.Add(new XlsColumn("TEXT_LEN", "Text長度"));
            l_cols_D1.Add(new XlsColumn("MEMO", "備註"));
            l_cols_D1.Add(new XlsColumn("UPD_NO", "異動者代碼"));
            l_cols_D1.Add(new XlsColumn("UPD_DATE", "異動日期", XlsColumnType.Date));
            l_cols_D1.Add(new XlsColumn("CRT_NO", "建檔者代碼"));
            l_cols_D1.Add(new XlsColumn("CRT_DATE", "建檔日期", XlsColumnType.DateTime, "yyyy/mm/dd hh:MM")); //設定型別及格式範例
            //2個分頁
            List<XlsColumn>[] l_detailCols = new List<XlsColumn>[2] { l_cols_D1, l_cols_D1 };

            this.masterClass.searchData = a_Search;
            this.masterClass.isPaging = false; //使不分頁
            this.fillMasterData();
            DataSet l_ds = new DataSet();
            //第1頁資料
            DataTable l_dt1 = this.masterClass.masterData.Clone(); //複製schema
            l_ds.Tables.Add(l_dt1);
            l_dt1.TableName = "第1頁";
            //複製過濾後第1頁資料 (條件COMM_NO <= '30')
            foreach (DataRow l_row in this.masterClass.masterData.Select("COMM_NO <= '30'"))
            {
                l_dt1.ImportRow(l_row);
            }
            //第2頁資料
            DataTable l_dt2 = this.masterClass.masterData.Clone(); //複製schema
            l_ds.Tables.Add(l_dt2);
            l_dt2.TableName = "第2頁";
            //複製過濾後第2頁資料 (條件COMM_NO > '30')
            foreach (DataRow l_row in this.masterClass.masterData.Select("COMM_NO > '30'"))
            {
                l_dt2.ImportRow(l_row);
            }
            return this.doExpDetailXlsResult(l_ds, l_detailCols);
        }

        //列印
        [System.Web.Http.HttpPost]
        public IActionResult Print(SearchClass a_Search)
        {
            throw new NotImplementedException();
        }
    }
}
