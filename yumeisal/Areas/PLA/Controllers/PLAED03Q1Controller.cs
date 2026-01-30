
/* 
  程式名稱: 最新消息維護-廠商設定
  系統代號: PLAED03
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
    public class PLAED03Q1Controller : Controller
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

    public class apiPLAED03Q1Controller : MasterApiController, IApiController.Q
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
            l_SQL.Append(@"  SELECT * FROM GM_PUR_SHOP M
                            WHERE 1=1 AND M.SHOP_AUDIT = '90' AND SHOP_NO <> ''
                            ORDER BY M.SHOP_ID");
            //回傳Master Object 
            return new MasterClass()
            {
                tableName = "GM_PUR_SHOP",
                isNoDataFirstLoad = true, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[1] { "SHOP_ID" },
                notNullField = null,//new string[2] { "COMM_NO", "COMM_NA" },//不可空白欄位
                noEditButInsertField = null,//new string[1] { "COMM_NO" },//不可編輯,但可新增欄位
                noEditField = null,//new string[3] { "UPD_NO", "CRT_NO", "CRT_DATE" }, //不可編輯欄位 
                noCopyField = null,//不複製欄位
                searchData = new SearchClass() { SHOP_NAME = "", SHOP_MAIL = "",SHOP_NO="" }//查詢條件預設值
            };
        }


        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {
            //廠商名稱
            public string SHOP_NAME { get; set; }
            //廠商MAIL
            public string SHOP_MAIL { get; set; }
            //廠商NO
            public string SHOP_NO { get; set; }

        }

        //查詢事件，組SQL
        void l_Master_Searching(object sender, SearchingEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            string l_SQL = "";

            //廠商名稱
            if (!string.IsNullOrEmpty(l_Search.SHOP_NAME))
            {
                l_SQL = l_SQL + " AND (IsNull(M.SHOP_NAME,'') like '%'+@SHOP_NAME+'%') ";
                e.ht.Add("@SHOP_NAME", new StructureSQLParameter(l_Search.SHOP_NAME, SqlDbType.NVarChar));
            }
            //廠商MAIL
            if (!string.IsNullOrEmpty(l_Search.SHOP_MAIL))
            {
                l_SQL = l_SQL + " AND (IsNull(M.SHOP_MAIL,'') like '%'+@SHOP_MAIL+'%')";
                e.ht.Add("@SHOP_MAIL", new StructureSQLParameter(l_Search.SHOP_MAIL, SqlDbType.NVarChar));
            }
            //廠商NO
            if (!string.IsNullOrEmpty(l_Search.SHOP_NO))
            {
                l_SQL = l_SQL + " AND (IsNull(M.SHOP_NO,'') like '%'+@SHOP_NO+'%'  )";
                e.ht.Add("@SHOP_NO", new StructureSQLParameter(l_Search.SHOP_NO, SqlDbType.NVarChar));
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
            //foreach (var l_opName in a_opNames)
            //{
            //    if (l_opName == "COMSYS_ID")
            //        //加入來自SYSCOMMI COMM_NO='SYS_ID'的下拉，命名為COMSYS_ID
            //        this.addOpDataWithCom("COMSYS_ID", "SYS_ID");
            //    //if (l_opName == "BUYER")
            //    //加入來自SQL的下拉，命名為BUYER
            //    //    l_Master.addOpData("BUYER", "Select BUY_NO as [KEY], BUY_NA as [DESC] from SYSBUYMI M order by M.BUY_NO ");//命名為COMSYS_ID
            //    if (l_opName == "MNU_NO")
            //        //加入來自SQL的下拉，命名為BUYER
            //        this.addOpData("MNU_NO", "Select distinct prog_no as [KEY],prog_no +' '+ prog_na as [DESC] from SYSMNUMI where mnu_type='M' order by prog_no   ");//命名為COMSYS_ID

            //}
            return this.doRefreshOpData();
        }
    }
}
