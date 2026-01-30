/* 
  程式名稱: 餐廳審核資料維護
  系統代號: PLAED06
  作    者: 侯建鴻
  日    期: 2021/12/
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
using System.Collections;
using System.Security;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Newtonsoft.Json.Linq;
using System.Web.Http.Results;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Configuration;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED06Controller : Controller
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
    }

    public class apiPLAED06Controller : MasterApiController, IApiController.M
    {
        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Searching += l_Master_Searching;
            this.Initialing += l_Master_Initialing; //加入下拉元件
            return doInitResult();
        }
        void l_Master_Initialing(object sender, EventArgs e)
        {
            MasterClass l_Master = (MasterClass)sender;
            //加入來自SYSCOMMI COMM_NO='SYS_ID'的下拉，命名為COMSYS_ID
            //this.addOpDataWithCom("COMSYS_ID", "SYS_ID");
            //加入來自SQL的下拉，命名為BUYER
            //   this.addOpData("BUYER", "Select BUY_NO as [KEY], BUY_NA as [DESC] from SYSBUYMI M order by M.BUY_NO ");//命名為COMSYS_ID
        }
        [System.Web.Http.HttpPost]
        public IActionResult Insert([FromBody] DeltaMD a_dr)
        {
            Posting += l_Master_Posting;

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
            Posting += l_Master_Posting;

            RefreshMasterData += l_Master_RefreshMasterData;
            return doPostResult(enStatus.Edit, a_dr);
        }

        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"select M.*,F.PASS_NO,D.CODE_TXT AS AUDIT_STATUS_2 ,CONVERT(varchar, SHOP_AUDIT_DATE, 111) AS AUDIT_DATE1" +
                " ,(SELECT STUFF((SELECT  ',' + C.CODE_TXT  FROM GM_SAL_SHOP_KIND K  LEFT JOIN SYSCOMMI C ON C.COMM_NO = 'SHOP_KIND'  WHERE 1 = 1 AND M.SHOP_ID = K.SHOP_ID AND C.code_no = K.KIND_ID FOR XML PATH('')),1,1,'')) AS KIND1" +
                " ,(SELECT STUFF((SELECT  ',' + C.CODE_TXT FROM GM_SAL_SHOP_TYPE K  LEFT JOIN SYSCOMMI C ON C.COMM_NO = 'SHOP_TYPE'  WHERE 1 = 1 AND M.SHOP_ID = K.SHOP_ID AND C.code_no = K.TYPE_ID  FOR XML PATH('')),1,1,'')) AS TYPE1 " +
                " from GM_PUR_SHOP M " +
                " left join SYSPASMI F on  M.SHOP_ID = F.SHOP_ID" +
                " left join SYSCOMMI D on (D.comm_no = 'FLOWFLAG' and M.SHOP_AUDIT = D.code_no)" +
                " where 1=1  order by M.SHOP_ID");
            return new MasterClass()
            {
                tableName = "GM_PUR_SHOP",
                isNoDataFirstLoad = false,
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[1] { "SHOP_ID" },
                notNullField = new string[] { "SHOP_ID" },
                noEditButInsertField = new string[1] { "SHOP_ID" },
                noEditField = new string[] { "IS_ON" },
                noCopyField = null,
                searchData = new SearchClass() { SHOP_NAME = "" }
            };
        }

        public class SearchClass : ISearchClass
        {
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

            // 店家名稱 自己定義NAME名稱
            if (!string.IsNullOrEmpty(l_Search.SHOP_NAME))
            {

                // l_SQL = l_SQL + " AND (IsNull(V.VENDOR_NAME,S.SHOP_NAME) LIKE '%'+@NAME1+'%')";
                l_SQL = l_SQL + " AND (IsNull(M.SHOP_NAME,'') LIKE '%'+@SHOP_NAME+'%')";

                e.ht.Add("@SHOP_NAME", new StructureSQLParameter(l_Search.SHOP_NAME, SqlDbType.NVarChar));
            }

            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1" + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            string l_SQL = @" AND SHOP_ID = @SHOP_ID ";
            e.ht.Add("@SHOP_ID", new StructureSQLParameter(e.newRow["SHOP_ID"].ToString(), SqlDbType.Int));
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1" + l_SQL);
        }
        private void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            DBController dbController = new DBController(); //呼叫資料庫
            Hashtable ht = new Hashtable();
            //Dictionary<string, object> l_searchData = e.oldRow;
            //l_searchData = e.oldRow;

            if (e.status == enStatus.Insert)
            {

            }
            else if (e.status == enStatus.Edit)
            {
                if (e.oldRow["SHOP_NO"] != null)
                {
                    if (e.newRow["SHOP_NO"].ToString() != e.oldRow["SHOP_NO"].ToString())
                    {
                        ht.Clear();
                        ht.Add("@SHOP_NO", new StructureSQLParameter(e.newRow["SHOP_NO"], SqlDbType.NVarChar));
                        ht.Add("@SHOP_ID", new StructureSQLParameter(e.newRow["SHOP_ID"], SqlDbType.NVarChar));

                        string strSql_Shop = "SELECT * FROM GM_PUR_SHOP WHERE SHOP_NO = @SHOP_NO";
                        string strSql_Vendor = "SELECT * FROM GM_SAL_VENDOR WHERE VENDOR_NO = @SHOP_NO";

                        string resultShop = dbController.DbExecuteScalar_Str(strSql_Shop, ht);
                        string resultVendor = dbController.DbExecuteScalar_Str(strSql_Vendor, ht);

                        if (resultVendor != null && resultVendor != "" || resultShop != null && resultShop != "")
                        {
                            e.cancel = true;    //true取消存取
                            e.message = "公司編碼不可以重複"; //回傳錯誤訊息
                            return; //返回
                        }
                    }
                }
                else if (e.oldRow["SHOP_NO"] == null)
                {
                    ht.Clear();
                    ht.Add("@SHOP_NO", new StructureSQLParameter(e.newRow["SHOP_NO"], SqlDbType.NVarChar));
                    ht.Add("@SHOP_ID", new StructureSQLParameter(e.newRow["SHOP_ID"], SqlDbType.NVarChar));

                    string strSql_Shop = "SELECT * FROM GM_PUR_SHOP WHERE SHOP_NO = @SHOP_NO";
                    string strSql_Vendor = "SELECT * FROM GM_SAL_VENDOR WHERE VENDOR_NO = @SHOP_NO";

                    string resultShop = dbController.DbExecuteScalar_Str(strSql_Shop, ht);
                    string resultVendor = dbController.DbExecuteScalar_Str(strSql_Vendor, ht);

                    if (resultVendor != null && resultVendor != "" || resultShop != null && resultShop != "")
                    {
                        e.cancel = true;    //true取消存取
                        e.message = "公司編碼不可以重複"; //回傳錯誤訊息
                        return; //返回
                    }

                }

            }
        }

    }
}
