
/* 
  程式名稱: 商品代碼查詢程式
  系統代號: PLAED15M
  作    者: 廖才智
  日    期: 2022/07/23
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

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED15MController : Controller
	{
		public IActionResult Index()
		{
            #region 檢查使用者使用程式的權限
            string l_viewName = "";
            if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
                return Redirect(l_viewName);
            #endregion
            #region 定義本程式使用到的按鍵
            //Button加入User權限控管
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: false, delete: false, save: false, search: true, copy: false, expXls: false);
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

    public class apiPLAED15MController : MasterApiController, IApiController.Q
    {
        /// <summary>
        /// ----初始化 initializing ----------------------------------------------
        /// GET: /api/apiSYSPAS010Q2/Init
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
            this.addOpData("PRODUCT_TYPE", @"SELECT CONVERT(nvarchar,A.PRODUCT_TYPE_ID) as [KEY],A.PRODUCT_TYPE_NAME as [DESC]
FROM GM_SAL_PRODUCT_TYPE A
WHERE 1 = 1
AND STATUS = '1'
ORDER BY PRODUCT_TYPE_NAME ");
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


        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"SELECT M.PRODUCT_ID,PRODUCT_NO,ISNULL(M.PRODUCT_NAME,M.MIS_PRODUCT_NAME) AS PRODUCT_NAME,M.SPEC,M.UNIT,ISNULL(M.PRICE,M.UNITPRICE) AS PRICE,
                (CASE M.IS_ON WHEN '1' THEN 'Y' ELSE 'N' END) IS_ON,
                (CASE M.IS_SPECIAL WHEN '1' THEN 'Y' ELSE 'N' END) IS_SPEC,
                M.QUANTITY,M2.PRODUCT_TYPE_NAME 
                FROM GM_SAL_PRODUCT M 
				LEFT JOIN GM_SAL_PRODUCT_TYPE M2 ON M.PRODUCT_TYPE = M2.PRODUCT_TYPE_ID
				WHERE 1=1 AND M.IS_ON = '1'   
				AND ISNULL(M.DEL_CD,0) <> 1
				ORDER BY M.PRODUCT_NO");
            //回傳Master Object 
            return new MasterClass()
            {
                tableName = "GM_SAL_PRODUCT",
                isNoDataFirstLoad = true, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[1] { "PRODUCT_ID" },
                notNullField = null,//new string[2] { "COMM_NO", "COMM_NA" },//不可空白欄位
                noEditButInsertField = null,//new string[1] { "COMM_NO" },//不可編輯,但可新增欄位
                noEditField = null,//new string[3] { "UPD_NO", "CRT_NO", "CRT_DATE" }, //不可編輯欄位 
                noCopyField = null,//不複製欄位
                searchData = new SearchClass() { PRODUCT_NO_Q = "", PRODUCT_NAME_Q = "" }//查詢條件預設值
            };
        }


        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {
            //程式代碼
            public string PRODUCT_NO_Q { get; set; }
            //程式名稱
            public string PRODUCT_NAME_Q { get; set; }
            public string PRODUCT_TYPE_Q { get; set; }

        }

        //查詢事件，組SQL
        void l_Master_Searching(object sender, SearchingEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            string l_SQL = "";
            //程式代碼
            if (!string.IsNullOrEmpty(l_Search.PRODUCT_NO_Q))
            {
                l_SQL = l_SQL + " AND (IsNull(m.PRODUCT_NO,'') like '%'+@PRODUCT_NO_Q+'%')";
                e.ht.Add("@PRODUCT_NO_Q", new StructureSQLParameter(l_Search.PRODUCT_NO_Q, SqlDbType.NVarChar));
            }
            //名稱名稱
            if (!string.IsNullOrEmpty(l_Search.PRODUCT_NAME_Q))
            {
                l_SQL = l_SQL + " AND (IsNull(m.PRODUCT_NAME,'') like '%'+@PRODUCT_NAME_Q+'%'  )";
                e.ht.Add("@PRODUCT_NAME_Q", new StructureSQLParameter(l_Search.PRODUCT_NAME_Q, SqlDbType.NVarChar));
            }
            if (!string.IsNullOrEmpty(l_Search.PRODUCT_TYPE_Q))
            {
                l_SQL = l_SQL + " AND (IsNull(m.PRODUCT_TYPE,'') like '%'+@PRODUCT_TYPE_Q+'%'  )";
                e.ht.Add("@PRODUCT_TYPE_Q", new StructureSQLParameter(l_Search.PRODUCT_TYPE_Q, SqlDbType.NVarChar));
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

            return this.doRefreshOpData();
        }
    }
}
