
/* 
  程式名稱: 商品分類維護-分類明細
  系統代號: PLAED14Q1
  作    者: 沈舜鴻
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
    public class PLAED05Q1Controller : Controller
    {
        //
        // GET: /PLA/PLAED03Q1/
        public ActionResult Index()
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

    public class apiPLAED05Q1Controller : MasterApiController, IApiController.Q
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
            //加入來自SYSCOMMI COMM_NO='SYS_ID'的下拉，命名為COMSYS_ID
            //this.addOpDataWithCom("COMSYS_ID", "SYS_ID");
            //加入來自SQL的下拉，命名為BUYER
            //   this.addOpData("BUYER", "Select BUY_NO as [KEY], BUY_NA as [DESC] from SYSBUYMI M order by M.BUY_NO ");//命名為COMSYS_ID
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
            l_SQL.Append(@"   SELECT M.PRODUCT_ID,M.PRODUCT_NO,ISNULL(M.DISPLAY_NAME,M.PRODUCT_NAME) AS PRODUCT_NAME FROM BTY_CMS_PRODUCT M 
							  WHERE 1=1 AND M.PRODUCT_TYPE = '05' AND M.PART_ID IS NOT NULL 
							  --AND M.PRODUCT_NO NOT IN (SELECT P.PRODUCT_NO FROM GM_SAL_PRODUCT P) 
							  ORDER BY M.PRODUCT_ID");
            //回傳Master Object 
            return new MasterClass()
            {
                tableName = "BTY_CMS_PRODUCT",
                isNoDataFirstLoad = true, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[] { "PRODUCT_ID" },
                notNullField = null,//new string[2] { "COMM_NO", "COMM_NA" },//不可空白欄位
                noEditButInsertField = null,//new string[1] { "COMM_NO" },//不可編輯,但可新增欄位
                noEditField = null,//new string[3] { "UPD_NO", "CRT_NO", "CRT_DATE" }, //不可編輯欄位 
                noCopyField = null,//不複製欄位
                searchData = new SearchClass() { PRODUCT_NAME="" }//查詢條件預設值
            };
        }


        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {
            //商品名稱
            public string PRODUCT_NAME { get; set; }
            //商品編號
            public string PRODUCT_ID { get; set; }
            //商品NO
            public string PRODUCT_NO { get; set; }
        }

        //查詢事件，組SQL
        void l_Master_Searching(object sender, SearchingEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            string l_SQL = "";
            
            //商品名稱
            if (!string.IsNullOrEmpty(l_Search.PRODUCT_NAME))
            {
                l_SQL = l_SQL + " AND (IsNull(M.PRODUCT_NAME,'') like '%'+@PRODUCT_NAME+'%') ";
                e.ht.Add("@PRODUCT_NAME", new StructureSQLParameter(l_Search.PRODUCT_NAME, SqlDbType.NVarChar));
            }
            //商品編號
            if (!string.IsNullOrEmpty(l_Search.PRODUCT_ID))
            {
                l_SQL = l_SQL + @" AND ISNULL(M.PRODUCT_ID,'') = @PRODUCT_ID ";
                e.ht.Add("@PRODUCT_ID", new StructureSQLParameter(l_Search.PRODUCT_ID, SqlDbType.NVarChar));
            }
            //商品NO
            if (!string.IsNullOrEmpty(l_Search.PRODUCT_NO))
            {
                l_SQL = l_SQL + " AND (IsNull(M.PRODUCT_NO,'') like '%'+@PRODUCT_NO+'%') ";
                e.ht.Add("@PRODUCT_NO", new StructureSQLParameter(l_Search.PRODUCT_NO, SqlDbType.NVarChar));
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
