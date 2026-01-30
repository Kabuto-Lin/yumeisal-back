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

namespace yumeisal.Areas.DEMO.Controllers
{
    [Area(nameof(DEMO))]
    public class MDController : Controller
    {
        //
        // GET: /Demo/MD/
        public ActionResult Index()
        {
            #region 檢查使用者使用程式的權限
            string l_viewName = "";
            if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
                return Redirect(l_viewName);
            #endregion
            #region 定義本程式使用到的[瀏覽按鍵](請將用不到按鍵mark起來)
            //Button加入User權限控管
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: true, delete: true, save: true, search: true, copy: true, print: true, expXls: true, expDetailXls: true);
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

    public class apiMDController : MasterApiController, IApiController.MD
    {
        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            return doInitResult();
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
            return doPostResult(enStatus.Edit, a_dr);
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

        public class SearchClass : ISearchClass
        {
            public int ID { get; set; }
            public string NAME { get; set; }
            public string SEX { get; set; }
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

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            string l_SQL = @" AND M.ID = @ID ";
            e.ht.Add("@ID", new StructureSQLParameter(e.newRow["ID"].ToString(), SqlDbType.Int));
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        public DetailClass[] getDetails()
        {
            //請購科目明細
            String l_SQL_D1 = @" select D.* from DEMOTI D where 1=1 and  ID = @ID order by DID ";
            //回傳Detail Object
            return new DetailClass[1]
            {
					//請購科目明細
					new DetailClass()
                    {
                        tableName = "DEMOTI",
                        sQL = l_SQL_D1.ToString(),
                        keyField = new string[2] { "ID", "DID"},
                        linkKey_M = new string[1] {"ID" },
                        linkKey = new string[1] { "ID" },
                        notNullField = new string[0] {},//不可空白欄位
						noEditButInsertField = new string[0] {},//不可編輯,但可新增欄位
						noEditField = new string[0] {   },//不可編輯欄位
						noCopyField = new string[0] { },//不可複製欄位
						rptNa = "明細",
                    }
            };
        }

        [System.Web.Http.HttpPost]
        public IActionResult Detail([FromBody] DeltaMD a_dr)
        {
            return doGetDetailResult(a_dr);
        }


        //列印事件
        [System.Web.Http.HttpPost]
        public IActionResult Print([FromBody] SearchClass a_Search)
        {
            DBController dbc = new DBController();
            string l_UseDB = _config.GetValue<string>("appSettings:UseDB");
            string connectionString = _config.GetConnectionString(l_UseDB);
            Dictionary<string, string> parameters = new Dictionary<string, string>();

            parameters.Add("id", a_Search.ID.ToString());

            //設定報表
            List<FastReportContent> fastReportContents = new List<FastReportContent>
            {
                //報表名稱,參數,起始頁碼,資料
                new FastReportContent("DEMO.frx", "Table", parameters, 0, connectionString)
            };

            FastReportTool fastReportTool = new FastReportTool(fastReportContents, "fastReportDEMO");
            return DoPrintResult(fastReportTool, a_Search.reportKind);
        }

        //匯出Excel
        [System.Web.Http.HttpPost]
        public IActionResult ExpXls([FromBody] SearchClass a_Search)
        {
            XlsTool l_xlsTool = new XlsTool();

            DBController l_dbc = new DBController();
            Hashtable l_ht = new Hashtable();
            string sql = " select * from demoti where id = @id ";
            l_ht.Add("@id", new StructureSQLParameter(a_Search.ID, SqlDbType.Int));
            DataTable l_dt = l_dbc.FillDataTable(sql, l_ht);
            l_xlsTool.DataSource = l_dt;

            l_xlsTool.isUseTemplate = true;
            l_xlsTool.TemplateFileName = "DEMO.xlsx";
            l_xlsTool.SaveFileName = "列印範例";
            l_xlsTool.isXlsColumns = false;//不印出欄位標題
                                           //加入Detail 1 欄位定義
            List<XlsColumn> l_cols = new List<XlsColumn>();
            l_cols.Add(new XlsColumn("ID", "ID"));
            l_cols.Add(new XlsColumn("DID", "DID"));
            l_cols.Add(new XlsColumn("CONTENT", "CONTENT"));

            #region 固定欄位值設定
            List<XlsCustomCell> l_cells1 = new List<XlsCustomCell>();
            l_cells1.Add(new XlsCustomCell()
            {
                row_index = 1,
                col_index = 1,
                value = "DEMO",
                type = XlsColumnType.Text
            });
            l_cells1.Add(new XlsCustomCell()
            {
                row_index = 2,
                col_index = 1,
                value = "編號",
                type = XlsColumnType.Text
            });
            l_cells1.Add(new XlsCustomCell()
            {
                row_index = 2,
                col_index = 2,
                value = "序號",
                type = XlsColumnType.Text
            });
            l_cells1.Add(new XlsCustomCell()
            {
                row_index = 2,
                col_index = 3,
                value = "內容",
                type = XlsColumnType.Text
            });
            #endregion


            #region Sheet 1設定
            string l_SheetName1 = "DEMO";
            l_xlsTool.XlsSheets.Add(new XlsSheet()
            {
                SheetName = l_SheetName1,
                isCreateHeader = false,
                XlsColumns = l_cols,
                StartPoint = new Point(1, 3),
                XlsCustomCells = l_cells1
            });
            //l_ds.Tables.Add(l_dt1);
            l_dt.TableName = l_SheetName1;
            #endregion


            return doExpXlsResult(l_xlsTool, ReportKind.XLS);
        }

    }
}
