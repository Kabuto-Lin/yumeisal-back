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

namespace yumeisal.Areas.DEMO
{
    [Area(nameof(DEMO))]
    public class MSController : Controller
    {
        // GET: DEMO/MS
        public ActionResult Index()
        {
            #region 檢查使用者使用程式的權限
            string l_viewName = "";
            if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
                return Redirect(l_viewName);
            #endregion
            #region 定義本程式使用到的[瀏覽按鍵](請將用不到按鍵mark起來)
            //Button加入User權限控管
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: true, delete: true, save: true, search: true, copy: true, expXls: true, print: true);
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

    public class apiMSController : MasterApiController, IApiController.M
    {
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
            public string NAME { get; set; }
            public string SEX { get; set; }
        }

        [System.Web.Http.HttpPost]
        public IActionResult Search(SearchClass a_Search)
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

        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            this.Initialing += demo_initialing;
            return doInitResult();
        }

        private void demo_initialing(object sender, EventArgs e)
        {
            addOpDataWithCom("COMTEST", "TEST");
        }

        [System.Web.Http.HttpPost]
        public IActionResult Insert([FromBody] DeltaMD a_dr)
        {
            RefreshMasterData += l_Master_RefreshMasterData;
            return doPostResult(enStatus.Insert, a_dr);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            string l_SQL = @" AND M.ID = @ID ";
            e.ht.Add("@ID", new StructureSQLParameter(e.newRow["ID"].ToString(), SqlDbType.Int));
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }
    }
}
