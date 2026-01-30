/* 
  程式名稱: 店家帳號管理
  系統代號: PLAED12
  作    者: 施育霖
  日    期: 2021/01/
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
using System.Text;
using System.Collections;

using static yumeisal.Areas.PLA.Controllers.PLAED12Controller;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED12Controller : Controller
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
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: true, delete: true, save: true, search: true, copy: true, expXls: true);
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
        
        public class GM_S_TYPE
        {
            public int SHOP_ID { get; set; }
            public int SHOP_TYPE_ID { get; set; }
            public string TYPE_ID { get; set; }
            public DateTime UPD_DATE { get; set; }
            public string UPD_NO { get; set; }
            public DateTime CRT_DATE { get; set; }
            public string CRT_NO { get; set; }
        }

        public class GM_S_KIND
        {
            public int SHOP_ID { get; set; }
            public int SHOP_KIND_ID { get; set; }
            public string KIND_ID { get; set; }
            public DateTime UPD_DATE { get; set; }
            public string UPD_NO { get; set; }
            public DateTime CRT_DATE { get; set; }
            public string CRT_NO { get; set; }
        }
    }

    public class apiPLAED12Controller : MasterApiController, IApiController.M
    {

        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Searching += l_Master_Searching;
            Initialing += l_Master_Initialing;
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
        void l_Master_Initialing(object sender, EventArgs e)
        {
            //下拉
            addOpData("S_TYPES", "select S.CODE_NO as [KEY], S.CODE_TXT as [DESC]  from SYSCOMMI S where 1=1 and S.COMM_NO = 'SHOP_TYPE' order by S.CODE_NO");
            addOpData("S_KINDS", "select S.CODE_NO as [KEY], S.CODE_TXT as [DESC]  from SYSCOMMI S where 1=1 and S.COMM_NO = 'SHOP_KIND' order by S.CODE_NO");
        }
        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"  select B.PASS_NO, A.* 
                             from GM_PUR_SHOP A
                             left join SYSPASMI B on (A.SHOP_ID = B.SHOP_ID)
                             WHERE 1=1 
                             ORDER BY SHOP_ID");
            return new MasterClass()
            {
                tableName = "GM_PUR_SHOP",
                isNoDataFirstLoad = false,
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[1] { "SHOP_ID" },
                notNullField = new string[0] { },
                noEditButInsertField = new string[0] { },
                noEditField = new string[0] { },
                noCopyField = null,
                searchData = new SearchClass() { }
            };
        }

        public class SearchClass : ISearchClass
        {
            //店家帳號
            public string PASS_NO { get; set; }
            //店家名稱
            public string SHOP_NAME { get; set; }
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
            //店家帳號
            if (!string.IsNullOrEmpty(l_Search.PASS_NO))
            {
                l_SQL = l_SQL + "  AND B.PASS_NO like '%' + @PASS_NO + '%' ";
                e.ht.Add("@PASS_NO", new StructureSQLParameter(l_Search.PASS_NO, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
            //店家名稱
            if (!string.IsNullOrEmpty(l_Search.SHOP_NAME))
            {
                l_SQL = l_SQL + "  AND A.SHOP_NAME like '%' + @SHOP_NAME + '%' ";
                e.ht.Add("@SHOP_NAME", new StructureSQLParameter(l_Search.SHOP_NAME, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            
        }
        
        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {
            Dictionary<string, object> l_searchData = a_delta.oldRow;
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
            if (a_delta.name == "GetCheckedType")
            {
                ht.Clear();
                ht.Add("@SHOP_ID", new StructureSQLParameter(l_searchData["SHOP_ID"], SqlDbType.Int));

                string Get_Checked_Types = "select T.* FROM GM_SAL_SHOP_TYPE T where 1=1 and T.SHOP_ID = @SHOP_ID";
                var Get_CheckedTypes = dbc.FillToList<GM_S_TYPE>(Get_Checked_Types, ht);
                l_searchData["CheckedTypes"] = Get_CheckedTypes;
                return new OkObjectResult(l_searchData);
            }

            if (a_delta.name == "GetCheckedKind")
            {
                ht.Clear();
                ht.Add("@SHOP_ID", new StructureSQLParameter(l_searchData["SHOP_ID"], SqlDbType.Int));

                string Get_Checked_Types = "select K.* FROM GM_SAL_SHOP_KIND K where 1=1 and K.SHOP_ID = @SHOP_ID";
                var Get_CheckedKinds = dbc.FillToList<GM_S_KIND>(Get_Checked_Types, ht);
                l_searchData["CheckedKinds"] = Get_CheckedKinds;
                return new OkObjectResult(l_searchData);
            }

            return this.doQuOther();
        }

    }
}
