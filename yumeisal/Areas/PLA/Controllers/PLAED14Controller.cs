using KSIKernel_Core;
using KSIKernel_Core.CryptoHelper;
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
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED14Controller : Controller
    {
        //private IConfiguration _config;
        private IConfiguration _config;

        public PLAED14Controller(IConfiguration config)
        {
            _config = config;
        }
        //
        // GET: /PLA/PLAED14/
        public ActionResult Index()
        {
            #region 檢查使用者使用程式的權限
            string l_viewName = "";
            if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
                return Redirect(l_viewName);
            #endregion
            #region 定義本程式使用到的按鍵
            //Button加入User權限控管
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: false, delete: false, save: false, search: false, copy: false, expXls: false);
            UserPermissions.AddUserPri(Request, navBtns, HttpContext.Session);
            ViewBag.NavBtns = navBtns;
            #endregion
            #region 從選單帶過來本程式Title
            //若是由點選Menu執行的程式
            if (UserPermissions.IsFromMenu(Request, HttpContext.Session))
                ViewBag.Title2 = UserPermissions.userPri(HttpContext.Session).Prog_Na;
            #endregion
            //回應controller名稱相同的網頁，例MKCMNUMI.cshtml，附檔名.cshtml可以省略
            var l_ctr = HttpContext.Request.RouteValues["controller"].ToString();

            ViewBag.PASS_NO = UserInfo.getUserInfo(HttpContext.Session).PASS_NO;
            return View(l_ctr);
        }
    }

    public class apiPLAED14Controller : MasterApiController, IApiController.MD
    {
        /// <summary>
        /// ----初始化 initializing ----------------------------------------------
        /// GET: /api/apiSYSPAS010/Init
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
           
        }

        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@" SELECT *, (CASE M.STATUS WHEN '1' THEN '啟用' ELSE '停用' END) AS C_STATUS 
                            FROM GM_SAL_PRODUCT_TYPE M 
                            WHERE 1=1 AND M.TYPE_ID = 1
                            ORDER BY  cast (SORT as int)");

            //回傳Master Object 
            return new MasterClass()
            {
                tableName = "GM_SAL_PRODUCT_TYPE",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[] { "PRODUCT_TYPE_ID" },
                notNullField = new string[] {  },//不可空白欄位
                noEditButInsertField = new string[] {  },//不可編輯,但可新增欄位
                noEditField = new string[] {  }, //不可編輯欄位 
                noCopyField = null,//不複製欄位
                searchData = new SearchClass() { PRODUCT_TYPE_NAME="",TYPE_ID=1},//查詢條件預設值
                //updateSQL = l_UpdateSQL.ToString()
            };
        }
        /// <summary>
        /// ----新增Insert ----------------------------------------------
        /// Post: /api/api程式名稱/Insert
        /// </summary>
        /// <returns>return TransDataClass</returns>
        [System.Web.Http.HttpPost]
        public IActionResult Insert([FromBody] DeltaMD a_dr)
        {
            this.Posting += l_Master_Posting;
            this.RefreshMasterData += l_Master_RefreshMasterData;
            return this.doPostResult(enStatus.Insert, a_dr);
        }
        /// <summary>
        /// ----修改Edit ----------------------------------------------
        /// Post: /api/api程式名稱/Edit
        /// </summary>
        /// <returns>return TransDataClass</returns>
        [System.Web.Http.HttpPost]
        public IActionResult Edit([FromBody] DeltaMD a_dr)
        {
            this.Posting += l_Master_Posting;
            this.RefreshMasterData += l_Master_RefreshMasterData;
            return this.doPostResult(enStatus.Edit, a_dr);
        }

        /// <summary>
        /// ----刪除 Delete ----------------------------------------------
        /// Post: /api/api程式名稱/Delete
        /// </summary>
        /// <returns>return TransDataClass</returns>
        [System.Web.Http.HttpPost]
        public IActionResult Delete([FromBody] DeltaMD a_dr)
        {
            return this.doPostResult(enStatus.Delete, a_dr);
        }

        void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            DBController l_dbc = new DBController();
            Hashtable l_ht = new Hashtable();

            if (e.status == enStatus.Insert)
            {
                e.newRow["TYPE_ID"] = 1;
                e.newRow["STATUS"] = 1;
            }
            else if (e.status == enStatus.Edit)
            {
               
            }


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
        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {
           //分類名稱
           public string PRODUCT_TYPE_NAME { get; set; }
           //大分類1 中分類2 小分類3
           public int TYPE_ID { get; set; }
        }

        //查詢事件，組SQL
        void l_Master_Searching(object sender, SearchingEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            string l_SQL = "";
            //分類名稱
            if (!string.IsNullOrEmpty(l_Search.PRODUCT_TYPE_NAME))
            {
                l_SQL = l_SQL + "  AND (IsNull(m.PRODUCT_TYPE_NAME,'') like '%'+@PRODUCT_TYPE_NAME+'%')";
                e.ht.Add("@PRODUCT_TYPE_NAME", new StructureSQLParameter(l_Search.PRODUCT_TYPE_NAME, SqlDbType.NVarChar));
            }
            if (l_Search.TYPE_ID > 0)
            {
                l_SQL = l_SQL + "  AND (IsNull(m.TYPE_ID,'') = @TYPE_ID)";
                e.ht.Add("@TYPE_ID", new StructureSQLParameter(l_Search.TYPE_ID, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            //string l_SQL = @"
            //    AND M.PASS_NO = @PASS_NO ";
            //e.ht.Add("@PASS_NO", new StructureSQLParameter(e.newRow["PASS_NO"].ToString(), SqlDbType.NVarChar));
            //e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }
        /// <summary>
        /// ----明細 Detail ----------------------------------------------
        /// Post: /api/api程式名稱/Detail
        /// </summary>
        /// <returns>return DataSet</returns>
        [System.Web.Http.HttpPost]
        public IActionResult Detail([FromBody] DeltaMD a_dr)
        {
            return this.doGetDetailResult(a_dr);
        }
        //回傳Details的定義
        public DetailClass[] getDetails()
        {
            //Detail1 SQL
            StringBuilder l_SQL_D = new StringBuilder();
            l_SQL_D.Append(@"   SELECT P.PRODUCT_NO,P.PRODUCT_NAME,M.* FROM GM_SAL_PRODUCT_TYPE_DETAIL M
                                JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = M.PRODUCT_ID
                                WHERE 1=1 AND M.PRODUCT_TYPE_ID = @PRODUCT_TYPE_ID
                                ORDER BY M.PRODUCT_ID");

            //回傳Detail Object
            return new DetailClass[]
            {
		            //Detail 1
		            new DetailClass()
                    {
                        tableName = "GM_SAL_PRODUCT_TYPE_DETAIL",
                        sQL = l_SQL_D.ToString(),
                        keyField = new string[] { "PRODUCT_TYPE_ID", "PRODUCT_ID"},
                        linkKey_M = new string[1] { "PRODUCT_TYPE_ID" },
                        linkKey = new string[1] { "PRODUCT_TYPE_ID"},
                        notNullField = new string[] {  },//不可空白欄位
			            noEditButInsertField = null,//不可編輯,但可新增欄位
			            noEditField = new string[] {  },//不可編輯欄位
			            noCopyField = null,//不可複製欄位
		            }
            };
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

        /// <summary>
        /// ----查詢特定資料 ----------------------------------------------
        /// Post: /api/api程式名稱/QuOther
        /// </summary>
        /// <returns>return DataSet</returns>
        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {
            MasterClass l_Master = getMaster(HttpContext.Session);
            //檢查參數
            Dictionary<string, object> l_searchData = a_delta.oldRow;
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
            Dictionary<string, object> result = new Dictionary<string, object>();

            if (a_delta.name == "STOP")
            {
                string productType_ID = l_searchData["PRODUCT_TYPE_ID"].ToString();
                string STOP_STATUS_SQL_PRODUCT_TYPE = @"
                    UPDATE GM_SAL_PRODUCT_TYPE SET STATUS = 0 WHERE PRODUCT_TYPE_ID = @productType_ID
                ";

                ht.Clear();
                ht.Add("@productType_ID", new StructureSQLParameter(productType_ID, SqlDbType.NVarChar));
                dbc.DbExecuteNonQuery(STOP_STATUS_SQL_PRODUCT_TYPE, ht);
            }
            else if (a_delta.name == "START")
            {
                string productType_ID = l_searchData["PRODUCT_TYPE_ID"].ToString();
                string STOP_STATUS_SQL_PRODUCT_TYPE = @"
                    UPDATE GM_SAL_PRODUCT_TYPE SET STATUS = 1 WHERE PRODUCT_TYPE_ID = @productType_ID
                ";

                ht.Clear();
                ht.Add("@productType_ID", new StructureSQLParameter(productType_ID, SqlDbType.NVarChar));
                dbc.DbExecuteNonQuery(STOP_STATUS_SQL_PRODUCT_TYPE, ht);
            }
            else if(a_delta.name == "DELETE")
            {
                string productType_ID = l_searchData["PRODUCT_TYPE_ID"].ToString();
                string DELETE_SQL = @"
                    DELETE GM_SAL_PRODUCT_TYPE WHERE PRODUCT_TYPE_ID = @productType_ID
                ";

                ht.Clear();
                ht.Add("@productType_ID", new StructureSQLParameter(productType_ID, SqlDbType.NVarChar));
                dbc.DbExecuteNonQuery(DELETE_SQL, ht);
                string DELETE_DETAIL_SQL = @"
                    DELETE GM_SAL_PRODUCT_TYPE_DETAIL WHERE PRODUCT_TYPE_ID = @productType_ID
                ";
                dbc.DbExecuteNonQuery(DELETE_DETAIL_SQL, ht);
            }
            return new OkObjectResult(result);
        }

        //匯出Excel
        [System.Web.Http.HttpPost]
        public IActionResult ExpXls(SearchClass a_Search)
        {
            this.Searching += l_Master_Searching; //加入查詢條件
            //加入欄位定義
            List<XlsColumn> l_cols = new List<XlsColumn>();
            l_cols.Add(new XlsColumn("PASS_NO", "使用者代碼"));
            l_cols.Add(new XlsColumn("PASS_NA", "使用者姓名"));
            l_cols.Add(new XlsColumn("PASS_ENG", "英文名稱"));
            l_cols.Add(new XlsColumn("PASS_WD", "使用者密碼"));
            l_cols.Add(new XlsColumn("PASS_CODE", "使用者區分"));
            l_cols.Add(new XlsColumn("DPD_NO", "部門代碼"));
            l_cols.Add(new XlsColumn("ROS_NO", "店別群組代碼"));
            l_cols.Add(new XlsColumn("ROB_NO", "採購群組代碼"));
            l_cols.Add(new XlsColumn("EMP_NO", "員工代碼"));
            l_cols.Add(new XlsColumn("PASS_TYPE", "使用者等級"));
            l_cols.Add(new XlsColumn("SPE_CODE", "特殊控制碼"));
            l_cols.Add(new XlsColumn("E_MAIL", "E_MAIL"));
            l_cols.Add(new XlsColumn("START_DATE", "生效日期"));
            l_cols.Add(new XlsColumn("END_DATE", "停用日期"));
            l_cols.Add(new XlsColumn("UPD_NO", "異動者代碼"));
            l_cols.Add(new XlsColumn("UPD_DATE", "異動日期"));
            l_cols.Add(new XlsColumn("CRT_NO", "建檔者代碼"));
            l_cols.Add(new XlsColumn("CRT_DATE", "建檔日期"));
            l_cols.Add(new XlsColumn("PWD_RESET_DATE", "密碼重置日"));
            l_cols.Add(new XlsColumn("PWD_CHG_DATE", "密碼修改日"));
            l_cols.Add(new XlsColumn("DPD_NA", "部門"));
            l_cols.Add(new XlsColumn("TEL_M", "手機號碼"));
            return this.doExpXlsResult(a_Search, l_cols);
        }
    }
}
