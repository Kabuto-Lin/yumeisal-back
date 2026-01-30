using KSIKernel_Core;
using KSIKernel_Core.Database;
using KSIKernel_Core.Report;
using yumeisal.App_Libs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using OfficeOpenXml;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;

namespace yumeisal.Areas.SYS.Controllers
{
    [Area(nameof(SYS))]
    public class SYSNEWS020Controller : Controller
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
            //l_NavBtns.Add(NavBtn.GoBack); l_NavBtns.Add(NavBtn.First); l_NavBtns.Add(NavBtn.Prior); l_NavBtns.Add(NavBtn.Next); l_NavBtns.Add(NavBtn.Last);
            //Insert
            //l_NavBtns.Add(NavBtn.Ins); //l_NavBtns.Add(NavBtn.Copy);
            //Edit
            //l_NavBtns.Add(NavBtn.Save);
            //Delete
            //l_NavBtns.Add(NavBtn.Del);
            //Search
            l_NavBtns.Add(NavBtn.Search);
            //匯出Excel
            //l_NavBtns.Add(NavBtn.ExpXls);
            //預覽及PDF
            l_NavBtns.Add(NavBtn.Print);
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
            var l_ctr = HttpContext.Request.RouteValues.GetValueOrDefault("controller").ToString();
            //回應controller名稱相同的網頁，例MKCMNUMI.cshtml，附檔名.cshtml可以省略
            return View(l_ctr);
        }
    }

    public class apiSYSNEWS020Controller : MasterApiController, IApiController.M
    {
        MyLogger myUserlogger = new MyLogger(LoggerType.USER, "apiSYSNEWS020Controller");

        #region Init() l_Master_Initialing()初始化
        /// <summary>
        /// ----初始化 initializing ----------------------------------------------
        /// GET: /api/api程式名稱/Init
        /// </summary>
        /// <returns>Return MasterClass</returns>
        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            this.Searching += l_Master_Searching; //加入查詢條件
            this.Initialing += l_Master_Initialing; //加入下拉元件
            return this.doInitResult();
        }

        void l_Master_Initialing(object sender, EventArgs e)
        {
            MasterClass l_Master = (MasterClass)sender;
        }

        #endregion

        #region getMaster()主檔定義
        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"SELECT mi.news_no
,isNull(ti.isread,'') as isread
      ,mi.news_date
      ,mi.news_bdate
      ,mi.news_edate
      ,mi.news_title
      ,mi.news_content
      ,mi.news_isover
      ,mi.news_weight
      ,mi.crt_user
    ,pa.pass_na crt_userna
  FROM SYSNEWSMI mi
  Left Join SYSNEWSTI ti on (ti.news_no = mi.news_no and ti.pass_no = @PASS_NO) 
Left Join SYSPASMI pa on (pa.pass_no = mi.crt_user)
  where 1=1 
  and mi.news_isover = '0'
  and (MI.NEWS_BDATE is null or MI.NEWS_BDATE <= GETDATE())
  and (MI.NEWS_EDATE is null or MI.NEWS_EDATE >= GETDATE())
order by mi.news_date desc,mi.news_weight desc,mi.news_no desc ");
            //回傳Master Object 
            return new MasterClass()
            {
                tableName = "SYSNEWSMI",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[1] { "NEWS_NO" },
                keyField_C = new string[1] { "編號" },//主鍵值欄位中文
                notNullField = new string[2] { "NEWS_BDATE", "NEWS_EDATE" },//不可空白欄位
                noEditButInsertField = new string[0] { },//不可編輯,但可新增欄位
                noEditField = new string[5] { "NEWS_NO", "UPD_NO", "UPD_DATE", "CRT_NO", "CRT_DATE" }, //不可編輯欄位
                noCopyField = null,//不複製欄位
                searchData = new SearchClass() { ISREAD = "0" },//查詢條件預設值
            };
        }
        #endregion

        #region Insert Edit Delete Search l_Master_Posting 功能事件
        /// <summary>
        /// ----查詢doSearch ----------------------------------------------
        /// Post: /api/api程式名稱/Search
        /// </summary>
        /// <returns>return TransDataClass</returns>
        [System.Web.Http.HttpPost]
        public IActionResult Search([FromBody] SearchClass a_Search)
        {
            this.Searching += l_Master_Searching; //加入查詢條件
            return this.doSearchResult(a_Search);
        }

        /// <summary>
        /// ----新增Insert ----------------------------------------------
        /// Post: /api/api程式名稱/Insert
        /// </summary>
        /// <returns>return TransDataClass</returns>
        [System.Web.Http.HttpPost]
        public IActionResult Insert([FromBody] DeltaMD a_dr)
        {
            this.Posting += l_Master_Posting;
            return this.doPostResult(enStatus.Insert, a_dr);
        }

        /// <summary>
        /// ----修改Edit ----------------------------------------------
        /// Post: /api/api程式名稱/Edit
        /// </summary>
        /// <returns>return TransDataClass</returns>
        [System.Web.Http.HttpPost]
        public IActionResult Edit([FromBody] DeltaMD a_dr)
        {
            this.Posting += l_Master_Posting;
            return this.doPostResult(enStatus.Edit, a_dr);
        }


        /// <summary>
        /// ----刪除 Delete ----------------------------------------------
        /// Post: /api/api程式名稱/Delete
        /// </summary>
        /// <returns>return TransDataClass</returns>
        [System.Web.Http.HttpPost]
        public IActionResult Delete([FromBody] DeltaMD a_dr)
        {
            this.Posting += l_Master_Posting;
            return this.doPostResult(enStatus.Delete, a_dr);
        }

        /// <summary>
        /// Posting事件
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            if (e.status == enStatus.Insert)
            {

            }
            if (e.status == enStatus.Edit)
            {
            }

            if (e.status == enStatus.Delete)
            {
            }

        }
        #endregion

        #region SearchClass l_Master_Searching 查詢
        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {
            public string ISREAD { get; set; }

            public string FILE_NAME { get; set; }
        }

        //查詢事件，組SQL
        void l_Master_Searching(object sender, SearchingEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            string l_SQL = "";
            var Session = HttpContext.Session;
            e.ht.Add("@PASS_NO", new StructureSQLParameter(UserInfo.PassNo(Session), SqlDbType.VarChar));
            if (General.nvl(l_Search.ISREAD, "").ToString() != "")
            {
                l_SQL = "  and isNull(ti.isread,'0') = @ISREAD /*'1'已讀 '0'未讀*/";
                e.ht.Add("@ISREAD", new StructureSQLParameter(l_Search.ISREAD, SqlDbType.VarChar));
            }

            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        #endregion

        #region Print 預覽/另存PDF
        //列印事件
        [System.Web.Http.HttpPost]
        public IActionResult Print([FromBody] SearchClass a_Search)
        {
            DBController dbc = new DBController();

            string l_UseDB = _config.GetValue<string>("appSettings:UseDB");
            string connectionString = _config.GetConnectionString(l_UseDB);

            //設定報表
            List<FastReportContent> fastReportContents = new List<FastReportContent>
            {
                //報表名稱,參數,起始頁碼,資料
                new FastReportContent("TEST.frx", "Table", new Dictionary<string, string>{ { "id", "TEST"} }, 0, connectionString)
            };

            FastReportTool fastReportTool = new FastReportTool(fastReportContents, "fastReportDEMO");
            return DoPrintResult(fastReportTool, a_Search.reportKind);
        }

        #endregion

        #region RefreshOpData QuOther 查詢特定資料
        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {
            Hashtable l_ht = new Hashtable();
            Dictionary<string, object> a_dr = new Dictionary<string, object>();
            DBController l_dbc = new DBController();
            StringBuilder l_SQL = new StringBuilder();
            if (a_delta.name.ToUpper() == "READED")
            {

                string strNewsNo = a_delta.oldRow["NEWS_NO"].ToString();
                string strIsRead = a_delta.oldRow["ISREAD"].ToString();
                var Session = HttpContext.Session;
                string strPass_no = UserInfo.PassNo(Session);
                string strNowDateTime = DateTime.Now.Year - 1911 + DateTime.Now.ToString("MMdd") + DateTime.Now.ToString("HHmmss");

                if (strIsRead == "")
                {
                    l_SQL.Append("  INSERT INTO [SYSNEWSTI] ([NEWS_NO],[PASS_NO],[ISREAD],[UPD_NO],[UPD_DATE],[CRT_NO],[CRT_DATE]) VALUES (@NEWS_NO, @PASS_NO, '1', @PASS_NO, @NOW_DATETIME, @PASS_NO, @NOW_DATETIME) ");
                }
                else if (strIsRead == "0")
                {
                    l_SQL.Append(" UPDATE [SYSNEWSTI] SET ISREAD = '1' , UPD_DATE = @NOW_DATETIME, UPD_NO = @PASS_NO WHERE NEWS_NO = @NEWS_NO AND PASS_NO = @PASS_NO ");
                }

                l_ht.Clear();
                l_ht.Add("@NEWS_NO", new StructureSQLParameter(strNewsNo, SqlDbType.VarChar));
                l_ht.Add("@PASS_NO", new StructureSQLParameter(strPass_no, SqlDbType.NVarChar));
                l_ht.Add("@NOW_DATETIME", new StructureSQLParameter(strNowDateTime, SqlDbType.VarChar));

                l_dbc.DbExecuteNonQuery(l_SQL.ToString(), l_ht);

               
                a_dr.Add("no", strNewsNo);
                //回傳DataSet
                return new OkObjectResult(a_dr);
            }
            if (a_delta.name.ToUpper() == "ALLREAD")
            {
                string select_news_sql = @"SELECT mi.news_no
,isNull(ti.isread,'') as isread
  FROM SYSNEWSMI mi
  Left Join SYSNEWSTI ti on (ti.news_no = mi.news_no and ti.pass_no = 'KSI') 
Left Join SYSPASMI pa on (pa.pass_no = mi.crt_user)
  where 1=1 
  and mi.news_isover = '0'
  and isNull(ti.isread,'') <> 1
  and (MI.NEWS_BDATE is null or MI.NEWS_BDATE <= GETDATE())
  and (MI.NEWS_EDATE is null or MI.NEWS_EDATE >= GETDATE())
order by mi.news_date desc,mi.news_weight desc,mi.news_no desc";
                l_ht.Clear();
                DataTable news = l_dbc.FillDataTable(select_news_sql, l_ht);
                string insert_read_news_sql = @"INSERT INTO SYSNEWSTI(NEWS_NO,PASS_NO,ISREAD,UPD_NO,UPD_DATE,CRT_NO,CRT_DATE)
                                            VALUES(@NEWS_NO,@PASS_NO,1,@PASS_NO,GETDATE(),@PASS_NO,GETDATE())";

                for (var i = 0; i < news.Rows.Count; i++)
                {
                    l_ht.Clear();
                    l_ht.Add("@NEWS_NO", new StructureSQLParameter(news.Rows[i]["NEWS_NO"], SqlDbType.VarChar));
                    l_ht.Add("@PASS_NO", new StructureSQLParameter(UserInfo.PassNo(Session), SqlDbType.VarChar));
                    l_dbc.DbExecuteNonQuery(insert_read_news_sql, l_ht);
                }



                a_dr.Add("Result", "OK");
                //回傳DataSet
                return new OkObjectResult(a_dr);
            }
                //回傳DataSet
                return this.doQuOther();
        }
        #endregion

        #region ImpMasterXls Excel匯入
        [System.Web.Http.HttpPost]
        public IActionResult ImpMasterXls([FromBody] SearchClass a_Search)
        {
            bool l_Succ = false; string l_Msg = "";
            List<Dictionary<string, object>> a_dic = new List<Dictionary<string, object>>();
            Dictionary<string, object> l_dic = new Dictionary<string, object>();
            String l_Filename = a_Search.FILE_NAME;
            //批次存檔用
            List<DeltaRow> listDetail = new List<DeltaRow>();

            string l_root = Path.GetFullPath("zTmpUp");

            string l_data_na = '\\' + l_Filename;
            string l_userid = "";
            string ErrMsg = "";//紀錄錯誤訊息

            l_userid = UserInfo.PassNo(Session);

            using (FileStream fs = new FileStream(l_root + l_data_na, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                //成功開啟excel
                //載入Excel檔案
                using (ExcelPackage ep = new ExcelPackage(fs))
                {
                    ExcelWorksheet sheet = ep.Workbook.Worksheets[0];//取得Sheet1
                    int startRowNumber = sheet.Dimension.Start.Row;//起始列編號，從1算起
                    int endRowNumber = sheet.Dimension.End.Row;//結束列編號，從1算起
                    int startColumn = sheet.Dimension.Start.Column;//開始欄編號，從1算起
                    int endColumn = sheet.Dimension.End.Column;//結束欄編號，從1算起
                    startRowNumber = 2;//第一列標題 
                }
            }

            return doImportOKResult(l_Succ, l_Msg, l_dic);
        }
        #endregion
    }
}
