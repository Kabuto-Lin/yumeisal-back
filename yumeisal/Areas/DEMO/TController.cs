using KSIKernel_Core;
using yumeisal.App_Libs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace yumeisal.Areas.DEMO
{
    [Area(nameof(DEMO))]
    public class TController : Controller
    {
        //
        // GET: /Demo/T/
        public ActionResult Index()
        {
            #region 檢查使用者使用程式的權限
            string l_viewName = "";
            if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
                return Redirect(l_viewName);
            #endregion
            #region 定義本程式使用到的[瀏覽按鍵](請將用不到按鍵mark起來)
            //Button加入User權限控管
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons();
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

    public class apiTController : MasterApiController, IApiController.T
    {       /// <summary>
            /// ----初始化 initializing ----------------------------------------------
            /// GET: /api/api程式名稱/Init
            /// </summary>
            /// <returns>Return MasterClass</returns>
        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Initialing += l_Master_Initialing; //加入下拉元件
            return doInitResult();
        }

        void l_Master_Initialing(object sender, EventArgs e)
        {
            //加入來自MKFCOMMI COMM_NO='SYS_ID'的下拉，命名為COMSYS_ID
            addOpDataWithCom("COMSYS_ID", "SYS_ID");
        }

        /// <summary>
        /// ----批次處理BatchOK ----------------------------------------------
        /// Post: /api/api程式名稱/BatchOK
        /// </summary>
        /// <returns>return</returns>
        [System.Web.Http.HttpPost]
        public IActionResult BatchOK([FromBody] SearchClass a_Search)
        {
            bool l_Succ = false; string l_Msg = "";
            Dictionary<string, object> l_dic = new Dictionary<string, object>();
            //參數取值
            SearchClass l_Search = (SearchClass)a_Search;
            //執行procedure
            //Call Procedure 取單號
            string l_SeqNo = ""; string l_ErrMsg = "";
            //SqlHelper.P_MKPGETNO(DateTime.Now.Date, l_Search.COMM_NO, "01", myMvcObj.PASS_NO(HttpContext.Current.Session), out l_SeqNo, out l_ErrMsg);
            //回應訊息
            //成功
            if (string.IsNullOrEmpty(l_ErrMsg))
            {
                l_Succ = true;
                l_Msg = "";
                l_dic.Add("SEQNO", l_SeqNo);
            }
            //失敗
            else
            {
                l_Succ = false;
                l_Msg = l_ErrMsg;
            }
            return doBatchOKResult(l_Succ, l_Msg, l_dic);
        }


        public override MasterClass getMaster(ISession session)
        {
            //T及R類型的程式無須定義Master SQL
            //回傳Master Object 
            return new MasterClass()
            {
                searchData = new SearchClass() { },//查詢條件預設值
                rptNa = "報表"
            };
        }


        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {
        }


    }
}
