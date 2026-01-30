using KSIKernel_Core;
using KSIKernel_Core.Database;
using yumeisal.App_Libs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Reporting.NETCore;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using System.Web;

namespace yumeisal.Areas.SYS.Controllers
{
    public class TESTController : Controller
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
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(expXls: true, print: true, xls: true);
            UserPermissions.AddUserPri(Request, navBtns, HttpContext.Session);
            ViewBag.NavBtns = navBtns;
            #endregion
            #region 從選單帶過來本程式Title
            //若是由點選Menu執行的程式
            if (UserPermissions.IsFromMenu(Request, HttpContext.Session))
                ViewBag.Title2 = UserPermissions.userPri(HttpContext.Session).Prog_Na;
            #endregion
            var l_ctr = HttpContext.Request.RouteValues.GetValueOrDefault("controller").ToString();
            //回應controller名稱相同的網頁，例MKCMNUMI.cshtml，附檔名.cshtml可以省略
            return View(l_ctr);
        }
    }

    public class apiTESTController : MasterApiController, IApiController.R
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
            addOpDataWithCom("COMSYS_ID", "SYS_ID");
        }

        public override MasterClass getMaster(ISession session)
        {
            //T及R類型的程式無須定義Master SQL
            //回傳Master Object 
            return new MasterClass()
            {
                searchData = new SearchClass() { },//查詢條件預設值
                rptNa = "匯出範本"
            };
        }


        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {
            public string YY { get; set; }
            public string MM { get; set; }
            public string FUND { get; set; }
            public string PAGE { get; set; }
        }

        public List<KSIKernel_Core.ReportContent> getPrintReportContent(PrintCancelMsgEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            List<KSIKernel_Core.ReportContent> listReportContent = new List<KSIKernel_Core.ReportContent>();

            //報表樣式檔名
            String RptName = "";
            //報表輸出檔名
            String PdfName = "";
            ////設定報表
            //報表參數給值
            String Page = l_Search.PAGE;
            if (String.IsNullOrEmpty(l_Search.PAGE))
            {
                Page = "1";
            }
            string year = HttpUtility.HtmlEncode(l_Search.YY);
            string fund = HttpUtility.HtmlEncode(l_Search.FUND);
            string mm = HttpUtility.HtmlEncode(l_Search.MM);
            string LastDay = DateTime.DaysInMonth(int.Parse(year) + 1911, int.Parse(mm)).ToString();
            string RYMD = "中華民國" + year + "年1月1日至" + year + "年" + int.Parse(mm).ToString() + "月" + LastDay + "日";

            DBController DBC = new DBController();
            string sql = "";
            Hashtable ht = new Hashtable();
            ht.Add("@YEAR", new StructureSQLParameter(year, SqlDbType.NVarChar));
            ht.Add("@MM", new StructureSQLParameter(mm, SqlDbType.NVarChar));

            sql = " select * from SYSPASMI";
            DataTable result = DBC.FillDataTable(sql, ht, false);

            if (result.Rows.Count == 0)
            {
                throw new Exception("NoResult");
            }

            #region  報表資料Detail
            List<ReportDataSource> reportDataSources = new List<ReportDataSource>
            {
                //報表DataSet名稱,要塞入的資料(DataTable型態)
                new ReportDataSource("SYSCOMMI",result),
            };

            //報表名稱,參數,起始頁碼,資料
            Dictionary<string, string> paramter = new Dictionary<string, string>();
            paramter.Add("@YEAR", year);
            paramter.Add("@MM", mm);

            RptName = "TEST.frx";
            PdfName = "測試報表";
            #endregion

            //這裡加入報表物件
            KSIKernel_Core.ReportContent rptContent = new KSIKernel_Core.ReportContent();
            rptContent.rptFileName = RptName;
            rptContent.reportParameter = paramter;
            rptContent.rptType = UtilityBase.getReportType(l_Search.reportKind.ToString());
            rptContent.UseDB = "UseDB";
            listReportContent.Add(rptContent);

            return listReportContent;
        }
    }
}
