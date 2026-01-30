/* 
  程式名稱: 訂單確認維護-商品明細
  系統代號: PLAED30Q1
  作    者: 廖才智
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
    public class PLAED32Q1Controller : Controller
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
    public class apiPLAED32Q1Controller : MasterApiController, IApiController.Q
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
            l_SQL.Append(@" SELECT  M.PRODUCT_GROUP_ID
                            ,M.PRODUCT_GROUP_D_ID
                            ,M.PRODUCT_ID
                            ,M.QUANTITY,M.ULIMIT_QTY,M.DLIMIT_QTY
                            ,M.PRICE
                            ,M.SORT
                            ,M.ON_SALE_DATE
                            ,M.ON_SALE_DATE_B
                            ,M.ON_SALE_DATE_E
                            ,M.ORIGIN_QUANTITY
                            ,ISNULL(M.IS_SPEC,'N')IS_SPEC
                            ,CASE ISNULL(M.IS_ON,'N') WHEN 'N' THEN 'N' WHEN '0' THEN 'N' ELSE 'Y' END AS IS_ON
                            ,M.UPD_DATE
                            ,M.CRT_NO
                            ,M.CRT_DATE
                            ,M.UPD_NO
							,M1.PRODUCT_NAME,M1.DISPLAY_NAME,M1.PRODUCT_NO,M1.UNIT,M1.SPEC,M2.PRODUCT_TYPE_NAME,M1.SHIP_TYPE
                            FROM GM_SAL_PRODUCT_GROUP_DETAIL M
							JOIN GM_SAL_PRODUCT M1 ON M.PRODUCT_ID = M1.PRODUCT_ID
							JOIN GM_SAL_PRODUCT_GROUP M3 ON M.PRODUCT_GROUP_ID = M3.PRODUCT_GROUP_ID
							JOIN GM_PUR_SHOP C ON M3.PRODUCT_GROUP_ID = C.PRODUCT_GROUP_ID
							LEFT JOIN GM_SAL_PRODUCT_TYPE M2 ON M1.PRODUCT_TYPE = M2.PRODUCT_TYPE_ID
                            WHERE 1=1 AND ISNULL(M1.DEL_CD,0) <> 1
                            --AND M.PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID
							AND C.SHOP_ID = @SHOP_ID
                            ORDER BY ISNULL(M.SORT,-999)");
            //回傳Master Object 
            return new MasterClass()
            {
                tableName = "GM_SAL_PRODUCT_GROUP_DETAIL",
                isNoDataFirstLoad = true, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[] { "PRODUCT_GROUP_D_ID" },
                notNullField = null,//new string[2] { "COMM_NO", "COMM_NA" },//不可空白欄位
                noEditButInsertField = null,//new string[1] { "COMM_NO" },//不可編輯,但可新增欄位
                noEditField = null,//new string[3] { "UPD_NO", "CRT_NO", "CRT_DATE" }, //不可編輯欄位 
                noCopyField = null,//不複製欄位
                searchData = new SearchClass() { PRODUCT_NAME = "" }//查詢條件預設值
            };
        }


        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {
            //商品名稱
            public string PRODUCT_NAME { get; set; }
            //明細ID
            public int SHOP_ID { get; set; }
        }

        //查詢事件，組SQL
        void l_Master_Searching(object sender, SearchingEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            string l_SQL = "";

            //商品名稱
            if (!string.IsNullOrEmpty(l_Search.PRODUCT_NAME))
            {
                l_SQL = l_SQL + " AND (IsNull(M1.PRODUCT_NAME,'') like '%'+@PRODUCT_NAME+'%') ";
                e.ht.Add("@PRODUCT_NAME", new StructureSQLParameter(l_Search.PRODUCT_NAME, SqlDbType.NVarChar));
            }
            e.ht.Add("@SHOP_ID", new StructureSQLParameter(l_Search.SHOP_ID, SqlDbType.Int));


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
