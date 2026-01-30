/* 
  程式名稱: 訂單查詢
  系統代號: PLAED09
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
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED09Controller : Controller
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

    public class apiPLAED09Controller : MasterApiController, IApiController.MD
    {
        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Initialing += l_Master_Initialing; //加入下拉元件在init
            Searching += l_Master_Searching;
            return doInitResult();
        }
        void l_Master_Initialing(object sender, EventArgs e)
        {
            //下拉
            addOpData("ORDER_STATUS_Q", @"select '' as [KEY],'全部' as [DESC] union
select S.CODE_NO as [KEY], S.CODE_TXT as [DESC] from SYSCOMMI S where 1 = 1 and S.COMM_NO = 'ORDER_STATUS' order by[KEY] ");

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
            l_SQL.Append(@" select A.* ,CONVERT(varchar, A.ORDER_DATE, 111) AS ORDER_DATE_1,isnull(CONVERT(varchar, A.SHIP_DATE, 111),CONVERT(varchar, A.ORDER_DATE, 111)) AS SHIP_DATE_1,  B.SHOP_NAME , C.VENDOR_NAME , D.CODE_TXT AS ORDER_STATUS , D2.CODE_TXT AS SHIP_TYPE_1 , D3.CODE_TXT AS PAYMENT_METHOD_1 , D4.CODE_TXT AS SHIP_KIND_1 , convert(varchar,convert(int,E.AMONT))AMONT
                            from GM_PUR_ORDER_HEAD A
                            JOIN GM_PUR_SHOP B ON (B.SHOP_ID = A.SHOP_ID)
                            JOIN GM_SAL_VENDOR C ON (C.VENDOR_ID = A.VENDOR_ID)
                            LEFT JOIN SYSCOMMI D ON (D.COMM_NO = 'ORDER_STATUS') 
                            LEFT JOIN SYSCOMMI D2 ON (D2.COMM_NO = 'SHIPMENT_FEE_TYPE')
                            LEFT JOIN SYSCOMMI D3 ON (D3.COMM_NO = 'PAYMENT_METHOD')
                            LEFT JOIN SYSCOMMI D4 ON (D4.COMM_NO = 'SHIP_KIND')
                            LEFT JOIN (SELECT E1.ORDER_ID , SUM(E1.QTY * E1.PRICE) AMONT FROM GM_PUR_ORDER_DETAIL E1 GROUP BY ORDER_ID) E ON (E.ORDER_ID = A.ORDER_ID)
                            WHERE 1=1
                            AND D.CODE_NO = A.STATUS
                            AND D2.CODE_NO = A.SHIP_TYPE
                            AND D3.CODE_NO = A.PAYMENT_METHOD
                            AND D4.CODE_NO = A.SHIP_KIND
                            AND B.SHOP_NAME IS NOT NULL 
                            AND C.VENDOR_NAME IS NOT NULL 
                            ORDER BY ORDER_ID  ");
            return new MasterClass()
            {
                tableName = "GM_PUR_ORDER_HEAD",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[] { "ORDER_ID" },
                notNullField = new string[] { },//不可空白欄位
                noEditButInsertField = new string[] { },//不可編輯,但可新增欄位
                noEditField = new string[] { }, //不可編輯欄位 
                searchData = new SearchClass() { }//查詢條件預設值
            };
        }

        public class SearchClass : ISearchClass
        {
            //訂單編號
            public string ORDER_NO { get; set; }
            //訂單流水號
            public int ORDER_ID { get; set; }
            public string ORDER_STATUS_Q { get; set; }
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
            //訂單編號
            if (!string.IsNullOrEmpty(l_Search.ORDER_NO))
            {
                l_SQL = l_SQL + "  AND A.ORDER_NO like '%' + @ORDER_NO + '%' ";
                e.ht.Add("@ORDER_NO", new StructureSQLParameter(l_Search.ORDER_NO, SqlDbType.NVarChar));
            }

            if (!string.IsNullOrEmpty(l_Search.ORDER_STATUS_Q))
            {
                l_SQL = l_SQL + "  AND A.STATUS like '%' + @ORDER_STATUS + '%' ";
                e.ht.Add("@ORDER_STATUS", new StructureSQLParameter(l_Search.ORDER_STATUS_Q, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
        }
        private void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            if (e.status == enStatus.Insert)
            {

            }
            else if (e.status == enStatus.Edit)
            {

            }
        }

        public DetailClass[] getDetails()
        {
            String l_SQL_D1 = @" SELECT A.*, isnull( B.DISPLAY_NAME,B.PRODUCT_NAME)DISPLAY_NAME, B.UNIT, C.FREIGHT 
                                     FROM GM_PUR_ORDER_DETAIL A 
                                     LEFT JOIN GM_SAL_PRODUCT B ON B.PRODUCT_ID = A.PRODUCT_ID
                                     LEFT JOIN GM_PUR_ORDER_HEAD C ON C.ORDER_ID = A.ORDER_ID
                                     LEFT JOIN SYSPASMI D ON D.VENDOR_ID = C.VENDOR_ID 
                                     WHERE 1=1 AND A.ORDER_ID = @ORDER_ID
                                     ORDER BY ORDER_DETAIL_ID";

            return new DetailClass[1]
            {
                    new DetailClass()
                    {
                        tableName="GM_PUR_ORDER_DETAIL",
                        sQL=l_SQL_D1.ToUpper(),
                        keyField=new string[1]{"ORDER_DETAIL_ID"},
                        linkKey_M=new string[1]{"ORDER_ID"},
                        linkKey=new string[1]{ "ORDER_ID"},
                        notNullField=new string[0]{ },//不可空白欄位
                        noEditButInsertField=new string[0]{ },//不可編輯，但可新增欄位
                        noEditField=new string[0]{},//不可編輯欄位
                        noCopyField=new string[0]{},//不可複製欄位
                        rptNa="明細",
                    }
            };
        }

        public IActionResult Detail(DeltaMD a_dr)
        {
            return doGetDetailResult(a_dr);
        }
    }
}
