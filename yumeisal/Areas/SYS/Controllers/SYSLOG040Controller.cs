using KSIKernel_Core;
using KSIKernel_Core.Database;
using yumeisal.App_Libs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace yumeisal.Areas.SYS.Controllers
{
    [Area(nameof(SYS))]
    public class SYSLOG040Controller : Controller
    {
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

    public class apiSYSLOG040Controller : MasterApiController, IApiController.T
    {
        /// <summary>
        /// ----初始化 initializing ----------------------------------------------
        /// GET: /api/api程式名稱/Init
        /// </summary>
        /// <returns>Return MasterClass</returns>
        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Initialing += l_Master_Initialing; //加入下拉元件

            return doInitResult();
        }

        void l_Master_Initialing(object sender, EventArgs e)
        {
            addOpData("LOG_DATABASE", "SELECT name as [KEY] FROM sys.databases WHERE name LIKE 'LogArchive%'");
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


        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {
            public string LOG_DATABASE { get; set; }

            public List<string> LOG_TABLE_NAME { get; set; }

            public string USER_ID { get; set; }

            public string PASS_WD { get; set; }
        }

        /// <summary>
        /// ----批次處理BatchOK ----------------------------------------------
        /// Post: /api/api程式名稱/BatchOK
        /// </summary>
        /// <returns>return</returns>
        [System.Web.Http.HttpPost]
        public IActionResult BatchOK([FromBody] SearchClass a_Search)
        {
            bool l_Succ = false; string l_Msg = "";
            Dictionary<string, object> l_dic = new Dictionary<string, object>();
            //參數取值
            SearchClass l_Search = a_Search;
            //執行procedure
            string l_ErrMsg = "";

            if (string.IsNullOrEmpty(a_Search.LOG_DATABASE))
            {
                return doBatchOKResult(false, "資料歷程資料庫不可空白", l_dic);
            }

            if (a_Search.LOG_TABLE_NAME.Count == 0)
            {
                return doBatchOKResult(false, "須選擇一個資料歷程資料表", l_dic);
            }

            if (string.IsNullOrEmpty(a_Search.USER_ID))
            {
                return doBatchOKResult(false, "帳號不可空白", l_dic);
            }

            if (string.IsNullOrEmpty(a_Search.PASS_WD))
            {
                return doBatchOKResult(false, "密碼不可空白", l_dic);
            }

            try
            {
                SqlConnectionStringBuilder projectConnectString = new SqlConnectionStringBuilder(new DBController().ConnStr);

                var logConnectionStringName = _config.GetValue<string>("appSettings:DataLogUseDB");
                SqlConnectionStringBuilder logDatabaseConnectionString = new SqlConnectionStringBuilder(_config.GetConnectionString(logConnectionStringName));

                SqlConnectionStringBuilder connectionStringBuilder = new SqlConnectionStringBuilder
                {
                    DataSource = logDatabaseConnectionString.DataSource,
                    UserID = a_Search.USER_ID,
                    Password = a_Search.PASS_WD
                };

                using (SqlConnection sqlConnection = new SqlConnection(connectionStringBuilder.ConnectionString))
                {
                    sqlConnection.Open();
                    SqlCommand sqlCommand = new SqlCommand("", sqlConnection);

                    string logDatabaseName = logDatabaseConnectionString.InitialCatalog;
                    string logDatabaseUserId = logDatabaseConnectionString.UserID;
                    string archiveDatabaseName = a_Search.LOG_DATABASE;

                    if (string.IsNullOrEmpty(logDatabaseUserId))
                    {
                        return doBatchOKResult(false, "LogDB連線字串中未包含UserId", l_dic);
                    }

                    SqlTransaction sqlTransaction = sqlConnection.BeginTransaction();
                    sqlCommand.Transaction = sqlTransaction;

                    try
                    {
                        sqlCommand.Parameters.Add(new SqlParameter("PASS_NO", UserInfo.getUserInfo(Session).PASS_NO));

                        foreach (var logTableName in a_Search.LOG_TABLE_NAME)
                        {
                            sqlCommand.CommandText = $@"
SELECT * INTO {logDatabaseName}.dbo.{logTableName} FROM {archiveDatabaseName}.dbo.{logTableName}

DROP TABLE {archiveDatabaseName}.dbo.{logTableName}

UPDATE {projectConnectString.InitialCatalog}.dbo.SYSLOGTABLE
   SET RESTORE_NO=@PASS_NO,
       RESTORE_DATE=GETDATE(),
	   IS_ARCHIVE=0
 WHERE LOG_TABLE_NAME = '{logTableName}'
";

                            sqlCommand.ExecuteNonQuery();
                        }
                    }
                    catch (Exception ex)
                    {
                        sqlTransaction.Rollback();
                        throw ex;
                    }

                    sqlTransaction.Commit();
                }
            }
            catch (Exception ex)
            {
                l_ErrMsg = ex.Message;
            }

            //回應訊息
            //成功
            if (string.IsNullOrEmpty(l_ErrMsg))
            {
                l_Succ = true;
                l_Msg = "";
            }
            //失敗
            else
            {
                l_Succ = false;
                l_Msg = l_ErrMsg;
            }
            return doBatchOKResult(l_Succ, l_Msg, l_dic);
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

            string sql;
            Dictionary<string, object> l_oldRow = a_delta.oldRow;
            string l_name = a_delta.name.ToUpper();

            //欲查詢的資料
            if (l_name == "LOG_TABLE_NAME".ToUpper())
            {
                SqlConnectionStringBuilder projectConnectString = new SqlConnectionStringBuilder(new DBController().ConnStr);

                sql = $@"
SELECT M.TABLE_NAME AS [KEY]
  FROM {l_oldRow["LOG_DATABASE"]}.INFORMATION_SCHEMA.TABLES M
  JOIN {projectConnectString.InitialCatalog}.dbo.SYSLOGTABLE T ON M.TABLE_NAME=T.LOG_TABLE_NAME
";

                addOpData(l_name, sql, new Hashtable());
            }

            //回傳DataSet
            return doQuOther();
        }

        /// <summary>
        /// ----刷新下拉OpData資料 ----------------------------------------------
        /// Post: /api/api程式名稱/RefreshOpData
        /// </summary>
        /// <returns>return MasterClass</returns>
        [System.Web.Http.HttpPost]
        public IActionResult RefreshOpData(string[] a_opNames)
        {
            foreach (var l_opName in a_opNames)
            {
                if (l_opName == "LOG_TABLE_NAME")
                {
                    addOpData("LOG_TABLE_NAME", "SELECT LOG_TABLE_NAME AS [KEY] FROM SYSLOGTABLE WHERE IS_ARCHIVE=0 AND IS_MAIN_LOG_TABLE=0");
                }
            }
            return doRefreshOpData();
        }
    }
}
