
/* 
  程式名稱: 系統使用說明
  系統代號: SYS
  作    者: 哲瑋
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

namespace yumeisal.Areas.SYS.Controllers
{
    [Area(nameof(SYS))]
    public class SYSDESC010Controller : Controller
    {
        //
        // GET: /SYS/SYSDESC010/
        public ActionResult Index()
        {
            #region 檢查使用者使用程式的權限
            //string l_viewName = "";
            //if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
            //    return Redirect(l_viewName);
            #endregion
            #region 定義本程式使用到的[瀏覽按鍵](請將用不到按鍵mark起來)
            //Button加入User權限控管
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: true, delete: true, save: true, search: true, copy: true, expXls: true, expDetailXls: true, manual: true);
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

    public class apiSYSDESC010Controller : MasterApiController, IApiController.MD
    {
        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Initialing += ApiSYSDESC010Controller_Initialing;
            return doInitResult();
        }

        private void ApiSYSDESC010Controller_Initialing(object sender, EventArgs e)
        {
            this.addOpData("PARENTID", @" SELECT  * FROM(
SELECT 0 [KEY], ' 根目錄' [DESC]
UNION ALL
SELECT ID AS [KEY],TITLE AS [DESC] FROM [SYSDESCMI] WHERE TYPE=0
)T ORDER BY [DESC] ");

            this.addOpData("MENU", @" SELECT ID AS [KEY], PROG_NA AS [DESC] FROM SYSMNUMI WHERE MNU_TYPE = 'P' ORDER BY PARENTID,SORTNO ");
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
            l_SQL.Append(@" Select M.* From SYSDESCMI M Where 1=1 order by m.ParentId,m.Sort,m.Id ");
            return new MasterClass()
            {
                tableName = "SYSDESCMI",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[] { "ID" },
                notNullField = new string[] { "PARENTID", "TYPE", "TITLE" },//不可空白欄位
                noEditButInsertField = new string[] { "TYPE" },//不可編輯,但可新增欄位
                noEditField = new string[] { "ID" }, //不可編輯欄位 
                searchData = new SearchClass() { TITLE = "", PARENTID = -1, TYPE = "" }//查詢條件預設值
            };
        }

        public class SearchClass : ISearchClass
        {
            public string TITLE { get; set; }
            public int PARENTID { get; set; }
            public string TYPE { get; set; }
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
            //標題
            if (!string.IsNullOrEmpty(l_Search.TITLE))
            {
                l_SQL = l_SQL + " AND (IsNull(m.TITLE,'') like '%'+@TITLE+'%')";
                e.ht.Add("@TITLE", new StructureSQLParameter(l_Search.TITLE, SqlDbType.NVarChar));
            }
            //目錄
            if (l_Search.PARENTID != -1)
            {
                l_SQL = l_SQL + " AND m.PARENTID = @PARENTID ";
                e.ht.Add("@PARENTID", new StructureSQLParameter(l_Search.PARENTID, SqlDbType.Int));
            }
            //類型 0:目錄 1:說明
            if (!string.IsNullOrEmpty(l_Search.TYPE))
            {
                l_SQL = l_SQL + " AND m.TYPE = @TYPE ";
                e.ht.Add("@TYPE", new StructureSQLParameter(l_Search.TYPE, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            string l_SQL = @" AND M.ID = @ID ";
            e.ht.Add("@ID", new StructureSQLParameter(e.newRow["ID"].ToString(), SqlDbType.Int));
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        public DetailClass[] getDetails()
        {
            //請購科目明細
            String l_SQL_D1 = @" SELECT MP.ID,MP.MNUID,MNU.PROG_NA FROM SYSDESCMP MP
  JOIN SYSMNUMI MNU ON MP.MNUID = MNU.ID
  WHERE 1=1 AND MP.ID = @ID
  ORDER BY MP.ID,MP.MNUID ";
            //回傳Detail Object
            return new DetailClass[1]
            {
					//請購科目明細
					new DetailClass()
                    {
                        tableName = "SYSDESCMP",
                        sQL = l_SQL_D1.ToString(),
                        keyField = new string[2] { "ID", "MNUID"},
                        linkKey_M = new string[1] {"ID" },
                        linkKey = new string[1] { "ID" },
                        notNullField = new string[] { "MNUID" },//不可空白欄位
						noEditButInsertField = new string[0] {},//不可編輯,但可新增欄位
						noEditField = new string[0] {   },//不可編輯欄位
						noCopyField = new string[0] { },//不可複製欄位
						rptNa = "明細",
                    }
            };
        }

        [System.Web.Http.HttpPost]
        public IActionResult Detail([FromBody] DeltaMD a_dr)
        {
            return doGetDetailResult(a_dr);
        }


        //列印事件
        [System.Web.Http.HttpPost]
        public IActionResult Print(SearchClass a_Search)
        {
            throw new NotImplementedException();
        }

        void l_Master_PrintingEx(object sender, PrintCancelMsgEventArgs e)
        {

        }
    }
}
