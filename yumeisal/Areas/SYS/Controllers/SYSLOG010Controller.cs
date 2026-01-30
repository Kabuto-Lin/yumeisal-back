
/* 
  程式名稱: 資料歷程記錄控制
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
using Microsoft.Extensions.Configuration;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;

namespace yumeisal.Areas.SYS.Controllers
{
    [Area(nameof(SYS))]
    public class SYSLOG010Controller : Controller
    {
        // GET: SYS/SYSLOG010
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

    public class apiSYSLOG010Controller : MasterApiController, IApiController.MD
    {
        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Initialing += l_Master_Initialing;
            return doInitResult();
        }

        private void l_Master_Initialing(object sender, EventArgs e)
        {
            string sql;
            var connectionStringName = _config.GetValue<string>("appSettings:DataLogUseDB");
            SqlConnectionStringBuilder sqlConnectionStringBuilder = new SqlConnectionStringBuilder(_config.GetConnectionString(connectionStringName));
            string databaseName = sqlConnectionStringBuilder.InitialCatalog;

            DBController dBController = new DBController();

            #region 建立DDL trigger
            sql = $@"
IF EXISTS(
  SELECT *
    FROM sys.triggers
   WHERE name = N'TR_TABLE_DATA_LOG_ON_SCHEME_CHANGE'
     AND parent_class_desc = N'DATABASE'
)
	DROP TRIGGER TR_TABLE_DATA_LOG_ON_SCHEME_CHANGE ON DATABASE
";
            dBController.DbExecuteNonQuery(sql);

            sql = $@"
CREATE TRIGGER TR_TABLE_DATA_LOG_ON_SCHEME_CHANGE ON DATABASE 
	FOR CREATE_TABLE, ALTER_TABLE 
AS 
	SET NOCOUNT ON

    DECLARE @TABLE_NAME SYSNAME, @LOG_TABLE_NAME SYSNAME, @NEW_LOG_TABLE_NAME SYSNAME
	DECLARE @SQL NVARCHAR(MAX)
	DECLARE @ROW_COUNT INT=0, @TABLE_VERSION INT

    SELECT @TABLE_NAME = EVENTDATA().value('(/EVENT_INSTANCE/ObjectName)[1]','SYSNAME')

	IF EXISTS(SELECT * FROM SYSLOGCTRL WHERE TABLE_NAME = @TABLE_NAME) BEGIN
		SET @LOG_TABLE_NAME = 'LOG_'+@TABLE_NAME
		SELECT @TABLE_VERSION=TABLE_VERSION FROM SYSLOGCTRL WHERE TABLE_NAME = @TABLE_NAME

		IF EXISTS(SELECT * FROM {databaseName}.INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = @LOG_TABLE_NAME) BEGIN
			BEGIN TRAN

			SET @SQL = 'SELECT @ROW_COUNT=COUNT(*) FROM {databaseName}.dbo.'+ @LOG_TABLE_NAME;
			EXEC sp_executesql @SQL, N'@ROW_COUNT INT OUTPUT', @ROW_COUNT=@ROW_COUNT OUTPUT;

			/*若舊的Log table有資料則先搬移*/
			IF @ROW_COUNT > 0 BEGIN
				SET @NEW_LOG_TABLE_NAME = @LOG_TABLE_NAME + '_' + CONVERT(NVARCHAR(8), GETDATE(), 112) + '_' + CAST(@TABLE_VERSION AS nvarchar)

				SET @SQL = 'SELECT * INTO {databaseName}.dbo.' + @NEW_LOG_TABLE_NAME + ' FROM {databaseName}.dbo.' + @LOG_TABLE_NAME
				EXEC sp_executesql @SQL

				INSERT INTO [dbo].[SYSLOGTABLE]
					   ([LOG_TABLE_NAME]
					   ,[TABLE_NAME]
					   ,[CREATE_DATE]
					   ,[IS_MAIN_LOG_TABLE]
					   ,[IS_ARCHIVE]
					   ,[ARCHIVE_NO]
					   ,[ARCHIVE_DATE]
					   ,[RESTORE_NO]
					   ,[RESTORE_DATE])
				 VALUES
					   (@NEW_LOG_TABLE_NAME
					   ,@TABLE_NAME
					   ,GETDATE()
					   ,0
					   ,0
					   ,NULL
					   ,NULL
					   ,NULL
					   ,NULL);
			END 

			SET @SQL = 'DROP TABLE {databaseName}.dbo.'+ @LOG_TABLE_NAME
			EXEC sp_executesql @SQL

			/*產生新的Log table*/
			SET @SQL = 'SELECT CAST(NULL AS nchar(1)) LOG_TYPE, CAST(NULL AS datetime) LOG_DATE, * INTO {databaseName}.dbo.'+ @LOG_TABLE_NAME +' FROM ' + @TABLE_NAME + ' WHERE 1=2 UNION ALL SELECT CAST(NULL AS nchar(1)) LOG_TYPE, CAST(NULL AS datetime) LOG_DATE, * FROM ' + @TABLE_NAME + ' WHERE 1=2 '
			EXEC sp_executesql @SQL

			UPDATE SYSLOGCTRL
			   SET TABLE_VERSION = TABLE_VERSION + 1,
			       UPD_NO = 'sys_ddl_trigger',
			       UPD_DATE = GETDATE()
			 WHERE TABLE_NAME = @TABLE_NAME

			UPDATE SYSLOGTABLE
			   SET CREATE_DATE=GETDATE()
			 WHERE LOG_TABLE_NAME=@LOG_TABLE_NAME

			COMMIT
		END
	END
";

            dBController.DbExecuteNonQuery(sql);
            #endregion

            using (var dbConnection = dBController.NewConnection())
            {
                #region 建立SYSLOGCTRL資料歷程trigger
                var dbTransaction = dbConnection.BeginTransaction();

                dBController.DbExecuteNonQuery(GenerateCreateInsertTriggerSQL(databaseName, "SYSLOGCTRL"), new Hashtable(), dbConnection, dbTransaction);
                dBController.DbExecuteNonQuery(GenerateCreateUpdateTriggerSQL(databaseName, "SYSLOGCTRL"), new Hashtable(), dbConnection, dbTransaction);
                dBController.DbExecuteNonQuery(GenerateCreateDeleteTriggerSQL(databaseName, "SYSLOGCTRL"), new Hashtable(), dbConnection, dbTransaction);

                dbTransaction.Commit();
                #endregion

                #region 建立SYSLOGTABLE資料歷程trigger
                dbTransaction = dbConnection.BeginTransaction();

                dBController.DbExecuteNonQuery(GenerateCreateInsertTriggerSQL(databaseName, "SYSLOGTABLE"), new Hashtable(), dbConnection, dbTransaction);
                dBController.DbExecuteNonQuery(GenerateCreateUpdateTriggerSQL(databaseName, "SYSLOGTABLE"), new Hashtable(), dbConnection, dbTransaction);
                dBController.DbExecuteNonQuery(GenerateCreateDeleteTriggerSQL(databaseName, "SYSLOGTABLE"), new Hashtable(), dbConnection, dbTransaction);

                dbTransaction.Commit();
                #endregion
            }

            sql = @"
SELECT TABLE_NAME AS [KEY]
  FROM INFORMATION_SCHEMA.TABLES
 WHERE TABLE_TYPE='BASE TABLE'
   AND TABLE_NAME NOT LIKE 'LOG_%'
EXCEPT
SELECT TABLE_NAME
  FROM SYSLOGCTRL
";
            addOpData("TABLE_NAME", sql);
        }

        [System.Web.Http.HttpPost]
        public IActionResult Insert([FromBody] DeltaMD a_dr)
        {
            Posting += l_Master_Posting;
            RefreshMasterData += l_Master_RefreshMasterData;
            return doPostResult(enStatus.Insert, a_dr);
        }

        [System.Web.Http.HttpPost]
        public IActionResult Edit([FromBody] DeltaMD a_dr)
        {
            Posting += l_Master_Posting;
            RefreshMasterData += l_Master_RefreshMasterData;
            return doPostResult(enStatus.Edit, a_dr);
        }

        private void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            try
            {
                #region 建立資料歷程trigger
                var connectionStringName = _config.GetValue<string>("appSettings:DataLogUseDB");
                SqlConnectionStringBuilder sqlConnectionStringBuilder = new SqlConnectionStringBuilder(_config.GetConnectionString(connectionStringName));
                string databaseName = sqlConnectionStringBuilder.InitialCatalog;
                string tableName = e.newRow["TABLE_NAME"].ToString();

                DBController dBController = new DBController();
                dBController.DbExecuteNonQuery(GenerateCreateInsertTriggerSQL(databaseName, tableName), new Hashtable(), e.dbConnection, e.dbTransaction);
                dBController.DbExecuteNonQuery(GenerateCreateUpdateTriggerSQL(databaseName, tableName), new Hashtable(), e.dbConnection, e.dbTransaction);
                dBController.DbExecuteNonQuery(GenerateCreateDeleteTriggerSQL(databaseName, tableName), new Hashtable(), e.dbConnection, e.dbTransaction);
                #endregion
            }
            catch (Exception ex)
            {
                e.cancel = true;
                e.message = "產生資料歷程trigger時發生錯誤";
            }
        }

        [System.Web.Http.HttpPost]
        public IActionResult Delete([FromBody] DeltaMD a_dr)
        {
            return doPostResult(enStatus.Delete, a_dr);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            string l_SQL = @" AND M.TABLE_NAME = @TABLE_NAME ";
            e.ht.Add("@TABLE_NAME", new StructureSQLParameter(e.newRow["TABLE_NAME"].ToString(), SqlDbType.NVarChar));
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            string l_SQL = @"
SELECT M.*
  FROM SYSLOGCTRL M
 WHERE 1=1
   AND TABLE_NAME != 'SYSLOGCTRL'
 ORDER BY M.TABLE_NAME
";
            return new MasterClass()
            {
                tableName = "SYSLOGCTRL",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                isPaging = true,
                sQL = l_SQL,
                keyField = new string[1] { "TABLE_NAME" },
                notNullField = new string[2] { "TABLE_NAME", "IS_ENABLED" },//不可空白欄位
                noEditButInsertField = new string[] { "TABLE_NAME" },//不可編輯,但可新增欄位
                noEditField = new string[] { "TABLE_VERSION", "UPD_NO", "UPD_DATE", "CRT_NO", "CRT_DATE" }, //不可編輯欄位 
                searchData = new SearchClass()
            };
        }

        [System.Web.Http.HttpPost]
        public IActionResult Detail([FromBody] DeltaMD a_dr)
        {
            return doGetDetailResult(a_dr);
        }

        public DetailClass[] getDetails()
        {
            string l_SQL_D1 = @"
SELECT D.*
  FROM SYSLOGTABLE D
 WHERE 1=1
   AND D.TABLE_NAME=@TABLE_NAME
 ORDER BY LOG_TABLE_NAME
";
            //回傳Detail Object
            return new DetailClass[1]
            {
                    new DetailClass()
                    {
                        tableName = "SYSLOGTABLE",
                        sQL = l_SQL_D1,
                        keyField = new string[] { "LOG_TABLE_NAME"},
                        linkKey_M = new string[1] {"TABLE_NAME" },
                        linkKey = new string[1] { "TABLE_NAME" },
                        notNullField = new string[0] {},//不可空白欄位
						noEditButInsertField = new string[0] {},//不可編輯,但可新增欄位
						noEditField = new string[] { "TABLE_VERSION" },//不可編輯欄位
                        readOnly=true
                    }
            };
        }

        public class SearchClass : ISearchClass
        {
            public string TABLE_NAME { get; set; }

            public bool ONLY_ENABLED { get; set; }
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

            if (!string.IsNullOrEmpty(l_Search.TABLE_NAME))
            {
                l_SQL += " AND M.TABLE_NAME LIKE '%'+@TABLE_NAME+'%' ";
                e.ht.Add("@TABLE_NAME", new StructureSQLParameter(l_Search.TABLE_NAME, SqlDbType.NVarChar));
            }

            if (l_Search.ONLY_ENABLED)
            {
                l_SQL += " AND M.IS_ENABLED=1 ";
            }

            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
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
                if (l_opName == "ON_INSERT_TABLE_NAME")
                {
                    string sql = @"
SELECT TABLE_NAME AS [KEY]
  FROM INFORMATION_SCHEMA.TABLES
 WHERE TABLE_TYPE='BASE TABLE'
   AND TABLE_NAME NOT LIKE 'LOG_%'
EXCEPT
SELECT TABLE_NAME
  FROM SYSLOGCTRL
";
                    addOpData("TABLE_NAME", sql);
                }
                else if (l_opName == "ON_EDIT_TABLE_NAME")
                {
                    string sql = @"
SELECT TABLE_NAME AS [KEY]
  FROM INFORMATION_SCHEMA.TABLES
 WHERE TABLE_TYPE='BASE TABLE'
   AND TABLE_NAME NOT LIKE 'LOG_%'
";
                    addOpData("TABLE_NAME", sql);
                }
            }
            return doRefreshOpData();
        }

        [System.Web.Http.HttpPost]
        public IActionResult MoveLogData(Dictionary<string, string> parameter)
        {
            string tableName;

            if (!parameter.TryGetValue("TABLE_NAME", out tableName) || string.IsNullOrEmpty(tableName))
            {
                return Ok(new { success = false, errorMessage = "table名稱不可空白" });
            }

            try
            {
                var connectionStringName = _config.GetValue<string>("appSettings:DataLogUseDB");
                SqlConnectionStringBuilder sqlConnectionStringBuilder = new SqlConnectionStringBuilder(_config.GetConnectionString(connectionStringName));
                string databaseName = sqlConnectionStringBuilder.InitialCatalog;

                DBController dBController = new DBController();

                var dbCommand = dBController.DbNewCmd_Proc("SP_MOVE_LOG_DATA");

                dbCommand.Parameters["@DATABASE_NAME"].Value = databaseName;
                dbCommand.Parameters["@TABLE_NAME"].Value = tableName;
                dbCommand.Parameters["@DAYS"].Value = 0; //搬移30天前的log資料

                DbParameter errorMessage = dbCommand.Parameters["@ERROR_MESSAGE"];
                errorMessage.Value = DBNull.Value;

                dbCommand.ExecuteNonQuery();

                if (string.IsNullOrEmpty(errorMessage.Value.ToString()))
                {
                    return Ok(new { success = true, errorMessage = "" });
                }
                else
                {
                    return Ok(new { success = false, errorMessage = errorMessage.Value.ToString() });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,  ex.Message);
            }
        }

        #region 產生資料歷程trigger SQL

        /// <summary>
        /// 產生新增資料歷程trigger SQL
        /// </summary>
        /// <param name="databaseName">資料庫名稱</param>
        /// <param name="tableName">table名稱</param>
        /// <returns></returns>
        private string GenerateCreateInsertTriggerSQL(string databaseName, string tableName)
        {
            return $@"
CREATE OR ALTER TRIGGER dbo.TR_LOG_{tableName}_INSERT
   ON  dbo.{tableName} 
   AFTER INSERT
AS 
BEGIN
	SET NOCOUNT ON;

	DECLARE @IS_ENABLED bit;

	SELECT @IS_ENABLED=IS_ENABLED FROM SYSLOGCTRL WHERE TABLE_NAME='{tableName}';

	IF @IS_ENABLED=1 BEGIN
		IF EXISTS(SELECT * FROM {databaseName}.INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'LOG_{tableName}') BEGIN
			INSERT INTO {databaseName}.dbo.LOG_{tableName}
			SELECT 'I', GETDATE(), *
			  FROM inserted;
		END ELSE BEGIN
			BEGIN TRAN

			SELECT CAST('I' AS nchar(1)) LOG_TYPE, GETDATE() LOG_DATE, *
              INTO {databaseName}.dbo.LOG_{tableName}
              FROM inserted
             UNION ALL
            SELECT CAST(NULL AS nchar(1)) LOG_TYPE, NULL LOG_DATE, *
              FROM inserted
             WHERE 1=2

			INSERT INTO [dbo].[SYSLOGTABLE]
					   ([LOG_TABLE_NAME]
					   ,[TABLE_NAME]
					   ,[CREATE_DATE]
					   ,[IS_MAIN_LOG_TABLE]
					   ,[IS_ARCHIVE]
					   ,[ARCHIVE_NO]
					   ,[ARCHIVE_DATE]
					   ,[RESTORE_NO]
					   ,[RESTORE_DATE])
				 VALUES
					   (N'LOG_{tableName}'
					   ,N'{tableName}'
					   ,GETDATE()
					   ,1
					   ,0
					   ,NULL
					   ,NULL
					   ,NULL
					   ,NULL);

			COMMIT
		END
	END
END
";
        }

        /// <summary>
        /// 產生修改資料歷程trigger SQL
        /// </summary>
        /// <param name="databaseName">資料庫名稱</param>
        /// <param name="tableName">table名稱</param>
        /// <returns></returns>
        private string GenerateCreateUpdateTriggerSQL(string databaseName, string tableName)
        {
            return $@"
CREATE OR ALTER TRIGGER dbo.TR_LOG_{tableName}_UPDATE
   ON  dbo.{tableName} 
   AFTER UPDATE
AS 
BEGIN
	SET NOCOUNT ON;

	DECLARE @IS_ENABLED bit;

	SELECT @IS_ENABLED=IS_ENABLED FROM SYSLOGCTRL WHERE TABLE_NAME='{tableName}';

	IF @IS_ENABLED=1 BEGIN
		IF EXISTS(SELECT * FROM {databaseName}.INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'LOG_{tableName}') BEGIN
			INSERT INTO {databaseName}.dbo.LOG_{tableName}
			SELECT 'U', GETDATE(), *
			  FROM inserted;
		END ELSE BEGIN
			BEGIN TRAN

			SELECT CAST('U' AS nchar(1)) LOG_TYPE, GETDATE() LOG_DATE, *
              INTO {databaseName}.dbo.LOG_{tableName}
              FROM inserted
             UNION ALL
            SELECT CAST(NULL AS nchar(1)) LOG_TYPE, NULL LOG_DATE, *
              FROM inserted
             WHERE 1=2

			INSERT INTO [dbo].[SYSLOGTABLE]
					   ([LOG_TABLE_NAME]
					   ,[TABLE_NAME]
					   ,[CREATE_DATE]
					   ,[IS_MAIN_LOG_TABLE]
					   ,[IS_ARCHIVE]
					   ,[ARCHIVE_NO]
					   ,[ARCHIVE_DATE]
					   ,[RESTORE_NO]
					   ,[RESTORE_DATE])
				 VALUES
					   (N'LOG_{tableName}'
					   ,N'{tableName}'
					   ,GETDATE()
					   ,1
					   ,0
					   ,NULL
					   ,NULL
					   ,NULL
					   ,NULL);

			COMMIT
		END
	END
END
";
        }

        /// <summary>
        /// 產生刪除資料歷程trigger SQL
        /// </summary>
        /// <param name="databaseName">資料庫名稱</param>
        /// <param name="tableName">table名稱</param>
        /// <returns></returns>
        private string GenerateCreateDeleteTriggerSQL(string databaseName, string tableName)
        {
            return $@"
CREATE OR ALTER TRIGGER dbo.TR_LOG_{tableName}_DELETE
   ON  dbo.{tableName} 
   AFTER DELETE
AS 
BEGIN
	SET NOCOUNT ON;

	DECLARE @IS_ENABLED bit;

	SELECT @IS_ENABLED=IS_ENABLED FROM SYSLOGCTRL WHERE TABLE_NAME='{tableName}';

	IF @IS_ENABLED=1 BEGIN
		IF EXISTS(SELECT * FROM {databaseName}.INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'LOG_{tableName}') BEGIN
			INSERT INTO {databaseName}.dbo.LOG_{tableName}
			SELECT 'D', GETDATE(), *
			  FROM deleted;
		END ELSE BEGIN
			BEGIN TRAN

			SELECT CAST('D' AS nchar(1)) LOG_TYPE, GETDATE() LOG_DATE, *
              INTO {databaseName}.dbo.LOG_{tableName}
              FROM deleted
             UNION ALL
            SELECT CAST(NULL AS nchar(1)) LOG_TYPE, NULL LOG_DATE, *
              FROM deleted
             WHERE 1=2

			INSERT INTO [dbo].[SYSLOGTABLE]
					   ([LOG_TABLE_NAME]
					   ,[TABLE_NAME]
					   ,[CREATE_DATE]
					   ,[IS_MAIN_LOG_TABLE]
					   ,[IS_ARCHIVE]
					   ,[ARCHIVE_NO]
					   ,[ARCHIVE_DATE]
					   ,[RESTORE_NO]
					   ,[RESTORE_DATE])
				 VALUES
					   (N'LOG_{tableName}'
					   ,N'{tableName}'
					   ,GETDATE()
					   ,1
					   ,0
					   ,NULL
					   ,NULL
					   ,NULL
					   ,NULL);

			COMMIT
		END
	END
END
";
        }

        #endregion
    }
}
