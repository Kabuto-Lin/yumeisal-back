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
    public class SYSLOGController : Controller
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
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(search: true);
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
            //ViewBag.isAdmin = new UserInfo(Session).
            return View(l_ctr);
        }
    }

    public class apiSYSLOGController : MasterApiController, IApiController.Q
    {       /// <summary>
            /// ----初始化 initializing ----------------------------------------------
            /// GET: /api/apiMKQPAS010/Init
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
            MasterClass l_Master = (MasterClass)sender;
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


        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append("Select id,CONVERT(char(19), Date, 120 ) as date,thread,level,logger,message,exception,userid,ipaddress ");
            l_SQL.Append(" from syslog ");
            l_SQL.Append(" where  1=1 ");
            l_SQL.Append(" Order by date desc ");
            //回傳Master Object 
            return new MasterClass()
            {
                tableName = "SYSLOG",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = null,
                notNullField = null,//new string[2] { "COMM_NO", "COMM_NA" },//不可空白欄位
                noEditButInsertField = null,//new string[1] { "COMM_NO" },//不可編輯,但可新增欄位
                noEditField = null,//new string[3] { "UPD_NO", "CRT_NO", "CRT_DATE" }, //不可編輯欄位 
                noCopyField = null,//不複製欄位
                searchData = new SearchClass() { S_DATE = "", E_DATE = "", PASS_NO = UserInfo.getUserInfo(session).PASS_NO, TYPE = "0" }//查詢條件預設值
            };
        }


        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {
            //日期
            public string S_DATE { get; set; }

            public string E_DATE { get; set; }

            public string PASS_NO { get; set; }

            public string TYPE { get; set; }
        }

        //查詢事件，組SQL
        void l_Master_Searching(object sender, SearchingEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            string l_SQL = "";
            //日期(起)
            if (!string.IsNullOrEmpty(l_Search.S_DATE))
            {
                l_Search.S_DATE += " 00:00:00";
                l_SQL = l_SQL + " AND (ISNULL(DATE,'')) >= @S_DATE ";
                e.ht.Add("@S_DATE", new StructureSQLParameter(l_Search.S_DATE, SqlDbType.DateTime));
            }

            //日期(迄)
            if (!string.IsNullOrEmpty(l_Search.E_DATE))
            {

                l_Search.E_DATE += " 23:59:59";
                l_SQL = l_SQL + " AND (ISNULL(DATE,'')) <= @E_DATE ";
                e.ht.Add("@E_DATE", new StructureSQLParameter(l_Search.E_DATE, SqlDbType.DateTime));
            }

            //使用者帳號
            var Session = HttpContext.Session;
            l_Search.PASS_NO = UserInfo.getUserInfo(Session).PASS_NO;
            if (!string.IsNullOrEmpty(l_Search.PASS_NO))
            {
                l_SQL = l_SQL + " AND (IsNull(USERID,'') like '%'+@PASS_NO+'%'  )";
                e.ht.Add("@PASS_NO", new StructureSQLParameter(l_Search.PASS_NO, SqlDbType.NVarChar));
            }

            //訊息分類
            if (!string.IsNullOrEmpty(l_Search.TYPE))
            {
                if (l_Search.TYPE == "0")
                {
                    l_SQL = l_SQL + " AND( CONVERT(varchar(17), message) =  '[Login Successes]' OR CONVERT(varchar(8), message) = '[Logout]') ";
                }
                if (l_Search.TYPE == "1")
                {
                    l_SQL = l_SQL + " AND CONVERT(varchar(17), message) =  '[Login Successes]' ";
                }
                if (l_Search.TYPE == "2")
                {
                    l_SQL = l_SQL + " AND CONVERT(varchar(8), message) = '[Logout]' ";
                }
            }

            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }
    }
}
