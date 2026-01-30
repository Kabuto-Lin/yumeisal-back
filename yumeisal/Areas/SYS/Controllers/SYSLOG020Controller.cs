using KSIKernel_Core;
using KSIKernel_Core.Database;
using yumeisal.App_Libs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace yumeisal.Areas.SYS.Controllers
{
    [Area(nameof(SYS))]
    public class SYSLOG020Controller : Controller
    {
        // GET: SYS/SYSLOG020
        public ActionResult Index()
        {
            #region 檢查使用者使用程式的權限
            string l_viewName = "";
            if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
                return Redirect(l_viewName);
            #endregion

            #region 定義本程式使用到的[瀏覽按鍵](請將用不到按鍵mark起來)
            HashSet<NavBtn> l_NavBtns = new HashSet<NavBtn>();
            //Browse
            l_NavBtns.Add(NavBtn.GoBack); l_NavBtns.Add(NavBtn.First); l_NavBtns.Add(NavBtn.Prior); l_NavBtns.Add(NavBtn.Next); l_NavBtns.Add(NavBtn.Last);
            //Insert
            l_NavBtns.Add(NavBtn.Ins); //l_NavBtns.Add(NavBtn.Copy);
            //Edit
            l_NavBtns.Add(NavBtn.Save);
            //Delete
            //l_NavBtns.Add(NavBtn.Del);
            //Search
            l_NavBtns.Add(NavBtn.Search);
            //匯出Excel
            //l_NavBtns.Add(NavBtn.ExpXls);
            //預覽及PDF
            //l_NavBtns.Add(NavBtn.Print);
            //XLS
            //l_NavBtns.Add(NavBtn.Xls);
            //Button加入User權限控管
            UserPermissions.AddUserPri(Request, l_NavBtns, HttpContext.Session);
            ViewBag.NavBtns = l_NavBtns;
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

    public class apiSYSLOG020Controller : MasterApiController, IApiController.Q
    {
        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            this.Initialing += l_Master_Initialing; //加入下拉元件
            return doInitResult();
        }

        private void l_Master_Initialing(object sender, EventArgs e)
        {
            //取得資料表清單
            string sql = @"SELECT TABLE_NAME [KEY] FROM SYSLOGCTRL ORDER BY TABLE_NAME";
            
            this.addOpData("TABLE_NAME", sql);
        }

        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append("SELECT M.* ");
            l_SQL.Append("  FROM SYSCOMMI M ");
            l_SQL.Append(" WHERE 1=1 AND 1=2 ");
            l_SQL.Append(" ORDER BY M.COMM_NO ");
            return new MasterClass()
            {
                tableName = "SYSCOMMI",
                isNoDataFirstLoad = true, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[2] { "COMM_NO", "CODE_NO" },
                notNullField = new string[] { },//不可空白欄位
                noEditButInsertField = new string[] { },//不可編輯,但可新增欄位
                noEditField = new string[] { }, //不可編輯欄位 
                noCopyField = new string[] { },//不複製欄位
                searchData = new SearchClass() { }//查詢條件預設值
            };
        }

        public class SearchClass : ISearchClass
        {
            public string LOG_TABLE_NAME { get; set; }

            public bool IS_INSERT { get; set; }

            public bool IS_UPDATE { get; set; }

            public bool IS_DELETE { get; set; }

            public string LOG_DATE_B { get; set; }

            public string LOG_DATE_E { get; set; }
        }

        private class ColumnDefine
        {
            public string field { get; set; }

            public string displayName { get; set; }
        }

        [System.Web.Http.HttpPost]
        public IActionResult Search([FromBody] SearchClass a_Search)
        {
            Searching += l_Master_Searching;
            return doSearchResult(a_Search);
        }

        void l_Master_Searching(object sneder, SearchingEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            string l_SQL = "";
            string sql = $@"SELECT * FROM {l_Search.LOG_TABLE_NAME} WHERE 1=1 ORDER BY LOG_DATE DESC";
            
            if (!(l_Search.IS_INSERT & l_Search.IS_UPDATE & l_Search.IS_DELETE))
            {
                string logTypeSql = "1=1 AND LOG_TYPE IN (NULL";

                if (l_Search.IS_INSERT)
                {
                    logTypeSql += ", 'I'";
                }

                if (l_Search.IS_UPDATE)
                {
                    logTypeSql += ", 'U'";
                }

                if (l_Search.IS_DELETE)
                {
                    logTypeSql += ", 'D'";
                }

                logTypeSql += ") ";

                sql = sql.Replace("1=1", logTypeSql);
            }

            if (!string.IsNullOrEmpty(l_Search.LOG_DATE_B))
            {
                sql = sql.Replace("1=1", "1=1 AND LOG_DATE >= @LOG_DATE_B ");
                e.ht.Add("@LOG_DATE_B", new StructureSQLParameter(l_Search.LOG_DATE_B, SqlDbType.NVarChar));
            }

            if (!string.IsNullOrEmpty(l_Search.LOG_DATE_E))
            {
                sql = sql.Replace("1=1", "1=1 AND LOG_DATE <= @LOG_DATE_E ");
                e.ht.Add("@LOG_DATE_E", new StructureSQLParameter(l_Search.LOG_DATE_E, SqlDbType.NVarChar));
            }

            e.MasterSQL = sql;
        }

        /// <summary>
        /// ----查詢特定資料 ----------------------------------------------
        /// Post: /api/api程式名稱/QuOther
        /// </summary>
        /// <returns>return DataSet</returns>
        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {
            //檢查參數
            string l_err = UtilityBase.ckDelta(a_delta);
            if (!string.IsNullOrEmpty(l_err))
            {
                return StatusCode(StatusCodes.Status500InternalServerError, l_err);
            }

            StringBuilder l_sb = new StringBuilder();
            Hashtable l_ht = new Hashtable();
            Dictionary<string, object> l_oldRow = a_delta.oldRow;
            string l_name = a_delta.name.ToUpper();
            //欲查詢的資料
            if (l_name == "GET_LOG_TABLE".ToUpper())
            {
                if (!string.IsNullOrEmpty(l_oldRow["TABLE_NAME"].ToString()))
                {
                    l_ht.Add("@TABLE_NAME", new StructureSQLParameter(l_oldRow["TABLE_NAME"].ToString(), SqlDbType.NVarChar));

                    string sql = @" SELECT LOG_TABLE_NAME [KEY] FROM SYSLOGTABLE
                    WHERE IS_ARCHIVE= 0 AND TABLE_NAME=@TABLE_NAME ORDER BY LOG_TABLE_NAME";
                    this.addOpData("LOG_TABLE_NAME", sql, l_ht);
                }
            }

            //回傳DataSet
            return this.doQuOther();
        }

        /// <summary>
        /// 取得資料表清單
        /// </summary>
        /// <returns></returns>
        [System.Web.Http.HttpPost]
        public IActionResult GetTableList()
        {
            try
            {
                string sql = @"SELECT TABLE_NAME FROM SYSLOGCTRL";

                DBController dBController = new DBController();

                var dataTable = dBController.FillDataTable(sql, new Hashtable());

                return Ok(dataTable.AsEnumerable().Select(o => new { KEY = o["TABLE_NAME"].ToString() }).ToList<dynamic>());
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }

        /// <summary>
        /// 取得資料歷程資料表清單
        /// </summary>
        /// <returns></returns>
        [System.Web.Http.HttpPost]
        public IActionResult GetLogTableList(Dictionary<string, string> parameter)
        {
            string tableName;

            if (!parameter.TryGetValue("TABLE_NAME", out tableName) || string.IsNullOrEmpty(tableName))
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "資料表名稱不可空白");
            }

            try
            {
                string sql = @"
SELECT LOG_TABLE_NAME
  FROM SYSLOGTABLE
 WHERE IS_ARCHIVE=0
   AND TABLE_NAME=@TABLE_NAME
 ORDER BY LOG_TABLE_NAME
";

                DBController dBController = new DBController();

                var dataTable = dBController.FillDataTable(sql, new Hashtable() { { "@TABLE_NAME", new StructureSQLParameter(tableName, SqlDbType.NVarChar) } });

                return Ok(dataTable.AsEnumerable().Select(o => new { KEY = o["LOG_TABLE_NAME"].ToString() }).ToList<dynamic>());
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }

        /// <summary>
        /// 取得資料歷程
        /// </summary>
        /// <returns></returns>
        [System.Web.Http.HttpPost]
        public IActionResult GetLogData([FromBody] SearchClass parameter)
        {
            if (string.IsNullOrEmpty(parameter.LOG_TABLE_NAME))
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "資料歷程資料表名稱不可空白");
            }

            try
            {
                string sql = $@"SELECT * FROM {parameter.LOG_TABLE_NAME} WHERE 1=1 ORDER BY LOG_DATE DESC";
                Hashtable hashtable = new Hashtable();

                #region 查詢條件
                if (!(parameter.IS_INSERT & parameter.IS_UPDATE & parameter.IS_DELETE))
                {
                    string logTypeSql = "1=1 AND LOG_TYPE IN (NULL";

                    if (parameter.IS_INSERT)
                    {
                        logTypeSql += ", 'I'";
                    }

                    if (parameter.IS_UPDATE)
                    {
                        logTypeSql += ", 'U'";
                    }

                    if (parameter.IS_DELETE)
                    {
                        logTypeSql += ", 'D'";
                    }

                    logTypeSql += ") ";

                    sql = sql.Replace("1=1", logTypeSql);
                }

                if (!string.IsNullOrEmpty(parameter.LOG_DATE_B))
                {
                    sql = sql.Replace("1=1", "1=1 AND LOG_DATE >= @LOG_DATE_B ");
                    hashtable.Add("@LOG_DATE_B", new StructureSQLParameter(parameter.LOG_DATE_B, SqlDbType.NVarChar));
                }

                if (!string.IsNullOrEmpty(parameter.LOG_DATE_E))
                {
                    sql = sql.Replace("1=1", "1=1 AND LOG_DATE <= @LOG_DATE_E ");
                    hashtable.Add("@LOG_DATE_E", new StructureSQLParameter(parameter.LOG_DATE_E, SqlDbType.NVarChar));
                }
                #endregion

                DBController dBController = new DBController("DataLogUseDB");

                var dataTable = dBController.FillDataTable(sql, hashtable);

                List<ColumnDefine> columnDefines = new List<ColumnDefine>();

                foreach (DataColumn dataColumn in dataTable.Columns)
                {
                    columnDefines.Add(new ColumnDefine() { field = dataColumn.ColumnName, displayName = dataColumn.ColumnName });
                }

                var data = dataTable.AsEnumerable().Select(row =>
                {
                    Dictionary<string, object> dataRow = new Dictionary<string, object>();

                    foreach (DataColumn dataColumn in dataTable.Columns)
                    {
                        object containValue;

                        switch (dataColumn.DataType.Name)
                        {
                            case "DateTime":
                                containValue = ((DateTime)row[dataColumn]).ToString("yyyy/MM/dd HH:mm:ss");
                                break;
                            default:
                                containValue = row[dataColumn];
                                break;
                        }

                        dataRow.Add(dataColumn.ColumnName, containValue);
                    }

                    return dataRow;
                }).ToList();

                return Ok(new { Data = data, ColumnDefine = columnDefines });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }
    }
}
