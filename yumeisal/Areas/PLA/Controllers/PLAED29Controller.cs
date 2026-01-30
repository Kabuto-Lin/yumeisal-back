/* 
  程式名稱: 折價券維護
  系統代號: PLAED29
  作    者: 施育霖
  日    期: 2023/01/09
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
  2023/01/10  施育霖      刪除改為停用
  2023/01/10  施育霖      增加派送功能
 ---------   ---------  -------------------------
UPDATE PG/DATE: 家弘/2026.01.27
    UPD_DESC: 修正折扣卷異常，Transaction (交易機制)：保護了資料寫入的完整性。
*/

using KSIKernel_Core;
using KSIKernel_Core.Database;
using yumeisal.App_Libs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Hosting;
using yumeisal.Services;
using System.Data;
using System.Data.SqlClient;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED29Controller : Controller
    {
        public IActionResult Index()
        {
            #region 檢查使用者使用程式的權限
            string l_viewName = "";
            if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
                return Redirect(l_viewName);
            #endregion
            #region 定義本程式使用到的[瀏覽按鍵](請將用不到按鍵mark起來)
            //Button加入User權限控管
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: true, delete: false, save: true, search: true, copy: false, print: false, expXls: false, expDetailXls: false, xls: false);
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

    public class apiPLAED29Controller : MasterApiController, IApiController.M
    {
        #region UrlHelper
        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;
        #endregion
        public apiPLAED29Controller(IWebHostEnvironment webHostEnvironment, IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
        {
            this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
            this._actionContextAccessor = actionContextAccessor;
            this._config = config;
            this._webHostEnvironment = webHostEnvironment;
            this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
        }

        #region 初始化
        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Initialing += l_Master_Initialing; //加入下拉元件在init
            Searching += l_Master_Searching;
            return doInitResult();
        }
        void l_Master_Initialing(object sender, EventArgs e)
        {
            addOpData("COUPON_KIND", "SELECT S1.CODE_NO AS [KEY], S1.CODE_TXT AS [DESC] FROM SYSCOMMI S1 WHERE 1=1 AND S1.COMM_NO = 'COUPON_KIND' ORDER BY S1.CODE_NO");
            addOpData("COUPON_TYPE", "SELECT S2.CODE_NO AS [KEY], S2.CODE_TXT AS [DESC] FROM SYSCOMMI S2 WHERE 1=1 AND S2.COMM_NO = 'COUPON_TYPE' ORDER BY S2.CODE_NO");
            addOpData("STATUS", "SELECT S3.CODE_NO AS [KEY], S3.CODE_TXT AS [DESC] FROM SYSCOMMI S3 WHERE 1=1 AND S3.COMM_NO = 'COUPON_STATUS' ORDER BY S3.CODE_NO");
            addOpData("SHOP_ID", "SELECT S4.SHOP_ID AS [KEY] , ISNULL(S4.SHOP_BNAME,S4.SHOP_NAME) AS [DESC] FROM GM_PUR_SHOP S4 WHERE 1=1 ORDER BY S4.SHOP_ID");
            addOpData("PRODUCT_TYPE_ID", "SELECT PRODUCT_TYPE_ID  AS [KEY],PRODUCT_TYPE_NAME AS [DESC] FROM GM_SAL_PRODUCT_TYPE where 1=1 and STATUS = '1'");

        }
        #endregion

        #region CRUD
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

        void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            if (e.status == enStatus.Insert)
            {
                e.newRow["DEL_CD"] = "1";
                if (e.newRow["COUPON_KIND"].ToString() == "01")
                {
                    e.newRow["COUPON_DISCOUNT"] = null;
                }

                if (e.newRow["COUPON_TYPE"].ToString() == "01")
                {
                    e.newRow["COUPON_DAYS"] = null;
                }
                else if (e.newRow["COUPON_TYPE"].ToString() == "02")
                {
                    e.newRow["COUPON_BDATE"] = null;
                    e.newRow["COUPON_EDATE"] = null;
                }
                if (e.newRow["COUPON_KIND"].ToString() == "02")
                {
                    if (Convert.ToInt64(e.newRow["COUPON_DISCOUNT"]) > 500)
                    {
                        e.cancel = true;
                        e.message = "優惠卷金額不可超過500元";
                    }
                }
            }
            else if (e.status == enStatus.Edit)
            {
                if (e.newRow["COUPON_KIND"].ToString() == "01")
                {
                    e.newRow["COUPON_DISCOUNT"] = null;
                }

                if (e.newRow["COUPON_TYPE"].ToString() == "01")
                {
                    e.newRow["COUPON_DAYS"] = null;
                }
                else if (e.newRow["COUPON_TYPE"].ToString() == "02")
                {
                    e.newRow["COUPON_BDATE"] = null;
                    e.newRow["COUPON_EDATE"] = null;
                }
                if (e.newRow["COUPON_KIND"].ToString() == "02")
                {
                    if (Convert.ToInt64(e.newRow["COUPON_DISCOUNT"]) > 500)
                    {
                        e.cancel = true;
                        e.message = "優惠卷金額不可超過500元";
                    }
                }
            }

        }
        #endregion

        #region 主檔
        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"
                SELECT
                M.*,
                S1.CODE_TXT AS COUPON_KIND_TXT,
				S2.CODE_TXT AS COUPON_TYPE_TXT,
                S3.CODE_TXT AS STATUS_TXT,
				CONVERT(NVARCHAR,M.COUPON_DATE,111) AS COUPON_DATE_111,
				CONVERT(NVARCHAR,M.COUPON_BDATE,111) AS COUPON_BDATE_111,
				CONVERT(NVARCHAR,M.COUPON_EDATE,111) AS COUPON_EDATE_111
                FROM GM_SAL_COUPON M
				LEFT JOIN SYSCOMMI S1 ON S1.CODE_NO = M.COUPON_KIND AND S1.COMM_NO = 'COUPON_KIND'
				LEFT JOIN SYSCOMMI S2 ON S2.CODE_NO = M.COUPON_TYPE AND S2.COMM_NO = 'COUPON_TYPE'
                LEFT JOIN SYSCOMMI S3 ON S3.CODE_NO = M.STATUS AND S3.COMM_NO = 'COUPON_STATUS'
                WHERE 1=1
                AND M.DEL_CD = '1' AND DATEDIFF(DAY,M.COUPON_DATE,GETDATE()) <= 7
                ORDER BY M.COUPON_ID
            ");
            return new MasterClass()
            {
                tableName = "GM_SAL_COUPON",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[] { "COUPON_ID" },
                notNullField = new string[] { "COUPON_ID" },//不可空白欄位
                noEditButInsertField = new string[0] { },//不可編輯,但可新增欄位
                noEditField = new string[] { }, //不可編輯欄位 
                searchData = new SearchClass() { }//查詢條件預設值
            };
        }

        public class SearchClass : ISearchClass
        {
            public string COUPON_DATE { get; set; }
            public string COUPON_KIND { get; set; }
            public string COUPON_TYPE { get; set; }
            public string STATUS { get; set; }
            public int COUPON_DAYS { get; set; }
            public int COUPON_DISCOUNT { get; set; }
            public string COUPON_NAME { get; set; }
            public string COUPON_BDATE { get; set; }
            public string COUPON_EDATE { get; set; }
            public string COUPON_DATE_B { get; set; }
            public string COUPON_DATE_E { get; set; }
            public string MEMO { get; set; }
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
            //折價券名稱
            if (!string.IsNullOrEmpty(l_Search.COUPON_NAME))
            {
                l_SQL = l_SQL + "  AND (IsNull(M.COUPON_NAME,'') like '%' + @COUPON_NAME + '%') ";
                e.ht.Add("@COUPON_NAME", new StructureSQLParameter(l_Search.COUPON_NAME, SqlDbType.NVarChar));
            }
            //折價券種類
            if (!string.IsNullOrEmpty(l_Search.COUPON_KIND))
            {
                l_SQL = l_SQL + "  AND (IsNull(M.COUPON_KIND,'') = @COUPON_KIND) ";
                e.ht.Add("@COUPON_KIND", new StructureSQLParameter(l_Search.COUPON_KIND, SqlDbType.NVarChar));
            }
            //折價券類型
            if (!string.IsNullOrEmpty(l_Search.COUPON_TYPE))
            {
                l_SQL = l_SQL + "  AND (IsNull(M.COUPON_TYPE,'') = @COUPON_TYPE) ";
                e.ht.Add("@COUPON_TYPE", new StructureSQLParameter(l_Search.COUPON_TYPE, SqlDbType.NVarChar));
            }
            //折價券狀態
            if (!string.IsNullOrEmpty(l_Search.STATUS))
            {
                l_SQL = l_SQL + "  AND (IsNull(M.STATUS,'') = @STATUS) ";
                e.ht.Add("@STATUS", new StructureSQLParameter(l_Search.STATUS, SqlDbType.NVarChar));
            }
            //起始日期
            if (!string.IsNullOrEmpty(l_Search.COUPON_BDATE))
            {
                l_SQL = l_SQL + "  AND(IsNull(M.COUPON_BDATE,'') >= @COUPON_BDATE)";
                e.ht.Add("@COUPON_BDATE", new StructureSQLParameter(l_Search.COUPON_BDATE, SqlDbType.DateTime));
            }
            //結束日期
            if (!string.IsNullOrEmpty(l_Search.COUPON_EDATE))
            {
                l_SQL = l_SQL + "  AND(IsNull(M.COUPON_EDATE,'') <= @COUPON_EDATE)";
                e.ht.Add("@COUPON_EDATE", new StructureSQLParameter(l_Search.COUPON_EDATE, SqlDbType.DateTime));
            }
            //產生日期區間
            if (!string.IsNullOrEmpty(l_Search.COUPON_DATE_B))
            {
                l_SQL = l_SQL + "  AND(ISNULL(M.COUPON_DATE,'') >= @COUPON_DATE_B)";
                e.ht.Add("@COUPON_DATE_B", new StructureSQLParameter(l_Search.COUPON_DATE_B, SqlDbType.DateTime));
            }
            if (!string.IsNullOrEmpty(l_Search.COUPON_DATE_E))
            {
                l_SQL = l_SQL + "  AND(ISNULL(M.COUPON_DATE,'') <= @COUPON_DATE_E)";
                e.ht.Add("@COUPON_DATE_E", new StructureSQLParameter(l_Search.COUPON_DATE_E, SqlDbType.DateTime));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {

        }
        #endregion

        #region 功能
        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {
            Dictionary<string, object> l_searchData = a_delta.oldRow;
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
            Dictionary<string, object> result = new Dictionary<string, object>();
            SeqNumService SeqNumService = new SeqNumService();

            if (a_delta.name == "doStop")
            {
                string coupon_id = l_searchData["COUPON_ID"].ToString();
                try
                {
                    string stop_sql = @"UPDATE GM_SAL_COUPON
                               SET DEL_CD = '0'
                               WHERE COUPON_ID = @COUPON_ID";
                    ht.Clear();
                    ht.Add("@COUPON_ID", new StructureSQLParameter(coupon_id, SqlDbType.NVarChar));
                    int stop = dbc.DbExecuteNonQuery(stop_sql, ht);

                    result.Add("OK", "TRUE");
                }
                catch (Exception ex)
                {
                    result.Add("FALSE", "FALSE");
                    result.Add("MSG", ex);
                }
            }
            else if (a_delta.name == "doSend")
            {
                // 1. 接收與防呆資料
                int amount = 0;
                if (!int.TryParse(l_searchData["Amount"]?.ToString(), out amount))
                {
                    result.Add("FALSE", "FALSE");
                    result.Add("MSG", "張數格式錯誤");
                    return new OkObjectResult(result);
                }

                string coupon_name = l_searchData["COUPON_NAME"]?.ToString() ?? "";
                string coupon_id = l_searchData["COUPON_ID"]?.ToString() ?? "";
                string coupon_kind = l_searchData["COUPON_KIND"]?.ToString() ?? "";
                string coupon_type = l_searchData["COUPON_TYPE"]?.ToString() ?? "";

                // 取得原始字串 ID (為了寫入 GM_BAS_MESSAGE，您的資料庫是 nvarchar)
                string shop_id_str = l_searchData["SHOP_ID"]?.ToString() ?? "";

                // 取得數字 ID (為了寫入 GM_SAL_COUPON_D，明細表是用 int)
                int shop_id_int = 0;
                int.TryParse(shop_id_str, out shop_id_int);

                string send_date_str = l_searchData["SEND_DATE"]?.ToString();
                string coupon_bdate_str = l_searchData["COUPON_BDATE"]?.ToString();
                string coupon_edate_str = l_searchData["COUPON_EDATE"]?.ToString();

                int coupon_discount = 0;
                if (l_searchData.ContainsKey("COUPON_DISCOUNT") && !string.IsNullOrEmpty(l_searchData["COUPON_DISCOUNT"]?.ToString()))
                {
                    int.TryParse(l_searchData["COUPON_DISCOUNT"].ToString(), out coupon_discount);
                }

                // 2. 開始資料庫交易 (Transaction)
                // 修正點：使用 _config 讀取 appsettings.json 中的 "CString1" 連線字串
                string connStr = _config.GetConnectionString("CString1");

                using (System.Data.SqlClient.SqlConnection conn = new System.Data.SqlClient.SqlConnection(connStr))
                {
                    conn.Open();
                    using (System.Data.SqlClient.SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            // A. 迴圈寫入折價券明細
                            string send_sql = @"INSERT INTO GM_SAL_COUPON_D
                                                (COUPON_ID , COUPON_NO , SHOP_ID , SEND_DATE , COUPON_KIND , COUPON_TYPE , COUPON_BDATE , COUPON_EDATE , COUPON_DISCOUNT , STATUS , FLAG , UPD_DATE , UPD_NO , CRT_DATE , CRT_NO)
                                                VALUES
                                                (@COUPON_ID , @COUPON_NO , @SHOP_ID , @SEND_DATE , @COUPON_KIND , @COUPON_TYPE , @COUPON_BDATE , @COUPON_EDATE , @COUPON_DISCOUNT , @STATUS , @FLAG , @UPD_DATE , @UPD_NO , @CRT_DATE , @CRT_NO)";

                            for (int i = 0; i < amount; i++)
                            {
                                // 取得序號
                                var coupon_no = SeqNumService.getSeqNum("SP_SYS_SEQ", "ksi", "PLA", "GM_SAL_COUPON_D", "COUPON_NO").FirstOrDefault().Value;

                                using (System.Data.SqlClient.SqlCommand cmd = new System.Data.SqlClient.SqlCommand(send_sql, conn, trans))
                                {
                                    cmd.Parameters.Add("@COUPON_ID", SqlDbType.Int).Value = coupon_id;
                                    cmd.Parameters.Add("@COUPON_NO", SqlDbType.NVarChar).Value = coupon_no;
                                    cmd.Parameters.Add("@SHOP_ID", SqlDbType.Int).Value = shop_id_int; // 明細表用 Int
                                    cmd.Parameters.Add("@SEND_DATE", SqlDbType.NVarChar).Value = send_date_str;
                                    cmd.Parameters.Add("@COUPON_KIND", SqlDbType.NVarChar).Value = coupon_kind;
                                    cmd.Parameters.Add("@COUPON_TYPE", SqlDbType.NVarChar).Value = coupon_type;
                                    cmd.Parameters.Add("@COUPON_BDATE", SqlDbType.NVarChar).Value = coupon_bdate_str;
                                    cmd.Parameters.Add("@COUPON_EDATE", SqlDbType.NVarChar).Value = coupon_edate_str;
                                    cmd.Parameters.Add("@COUPON_DISCOUNT", SqlDbType.Int).Value = coupon_discount;
                                    cmd.Parameters.Add("@STATUS", SqlDbType.NVarChar).Value = "00";
                                    cmd.Parameters.Add("@FLAG", SqlDbType.NVarChar).Value = "";
                                    cmd.Parameters.Add("@UPD_DATE", SqlDbType.DateTime).Value = DateTime.Now;
                                    cmd.Parameters.Add("@UPD_NO", SqlDbType.NVarChar).Value = UserInfo.getUserInfo(HttpContext.Session).PASS_NA;
                                    cmd.Parameters.Add("@CRT_DATE", SqlDbType.DateTime).Value = DateTime.Now;
                                    cmd.Parameters.Add("@CRT_NO", SqlDbType.NVarChar).Value = UserInfo.getUserInfo(HttpContext.Session).PASS_NA;

                                    cmd.ExecuteNonQuery();
                                }
                            }

                            // B. 寫入通知訊息
                            var MSG = "發送給您" + amount + "張" + coupon_name + "折價券";
                            string message_sql = @"INSERT INTO GM_BAS_MESSAGE(MESSAGE_DATE,MESSAGE_TITLE,MESSAGE_CONTENT,SHOP_ID,CRT_USER,CRT_DATE)
                                                   VALUES(GETDATE(),@MESSAGE_TITLE,@MESSAGE_CONTENT,@SHOP_ID,@CRT_USER,GETDATE())";

                            using (System.Data.SqlClient.SqlCommand cmdMsg = new System.Data.SqlClient.SqlCommand(message_sql, conn, trans))
                            {
                                cmdMsg.Parameters.Add("@MESSAGE_TITLE", SqlDbType.NVarChar).Value = "發送折價券";
                                cmdMsg.Parameters.Add("@MESSAGE_CONTENT", SqlDbType.NVarChar).Value = MSG;
                                cmdMsg.Parameters.Add("@SHOP_ID", SqlDbType.NVarChar).Value = shop_id_str; // 通知表用 String
                                cmdMsg.Parameters.Add("@CRT_USER", SqlDbType.NVarChar).Value = UserInfo.getUserInfo(HttpContext.Session).PASS_NO;

                                cmdMsg.ExecuteNonQuery();
                            }

                            // C. 全部成功，提交交易
                            trans.Commit();
                            result.Add("OK", "TRUE");
                        }
                        catch (Exception ex)
                        {
                            // D. 發生錯誤，全部還原
                            trans.Rollback();
                            result.Add("FALSE", "FALSE");
                            result.Add("MSG", ex.Message);
                        }
                    }
                }
            }

            
            return new OkObjectResult(result);
        }
            #endregion
           
        }
    }
