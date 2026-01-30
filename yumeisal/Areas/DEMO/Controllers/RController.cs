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
using System.Threading.Tasks;

namespace yumeisal.Areas.DEMO.Controllers
{
    [Area(nameof(DEMO))]
    public class RController : Controller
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
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(expXls: true, exportOds: true, print: true, xls: true, ods: true, doc: true, odt: true);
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

    public class apiRController : MasterApiController, IApiController.R
    {       /// <summary>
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
            addOpDataWithCom("COMSYS_ID", "SYS_ID");
        }

        public override MasterClass getMaster(ISession session)
        {
            //T及R類型的程式無須定義Master SQL
            //回傳Master Object 
            return new MasterClass()
            {
                searchData = new SearchClass() { },//查詢條件預設值
                rptNa = "匯出範本"
            };
        }


        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {
            public int ID { get; set; }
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

        [System.Web.Http.HttpPost]
        public IActionResult ExpXls(SearchClass a_Search)
        {
            Searching += ApiRController_Searching;
            //加入欄位定義
            List<XlsColumn> l_cols = new List<XlsColumn>
            {
                new XlsColumn("ID", "代碼"),
                new XlsColumn("DID", "代碼"),
                new XlsColumn("CONTENT", "內容")
            };
            return this.doExpXlsResult(a_Search, l_cols);
        }

        private void ApiRController_Searching(object sender, SearchingEventArgs e)
        {
            e.MasterSQL = "select * from DEMOTI where ID = @ID";
            e.ht.Add("@ID", new StructureSQLParameter(((SearchClass)e.SearchData).ID, SqlDbType.Int));
        }
    }
}
