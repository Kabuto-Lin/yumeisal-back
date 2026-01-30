
/* 
  程式名稱: 商品分類設定
  系統代號: BAS
  作    者: 沈舜鴻
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
*/
using KSIKernel_Core;
using KSIKernel_Core.Database;
using yumeisal.App_Libs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace yumeisal.Areas.BAS.Controllers
{
    [Area(nameof(BAS))]
    public class BAS02Controller : Controller
    {
        // GET: /SYS/SYSCOMMI/
        public ActionResult Index()
        {
            #region 檢查使用者使用程式的權限
            string l_viewName = "";
            if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
                return Redirect(l_viewName);
            #endregion
            #region 定義本程式使用到的[瀏覽按鍵](請將用不到按鍵mark起來)
            HashSet<NavBtn> l_NavBtns = new HashSet<NavBtn>();
            //Browse
            l_NavBtns.Add(NavBtn.GoBack); l_NavBtns.Add(NavBtn.First); l_NavBtns.Add(NavBtn.Prior); l_NavBtns.Add(NavBtn.Next); l_NavBtns.Add(NavBtn.Last);
            //Insert
            l_NavBtns.Add(NavBtn.Ins); l_NavBtns.Add(NavBtn.Copy);
            //Edit
            l_NavBtns.Add(NavBtn.Save);
            //Delete
            l_NavBtns.Add(NavBtn.Del);
            //Search
            l_NavBtns.Add(NavBtn.Search);
            //匯出Excel
            l_NavBtns.Add(NavBtn.ExpXls);
            //預覽及PDF
            //l_NavBtns.Add(NavBtn.Print);
            //XLS
            //l_NavBtns.Add(NavBtn.Xls);
            //Button加入User權限控管
            UserPermissions.AddUserPri(Request, l_NavBtns, HttpContext.Session);
            ViewBag.NavBtns = l_NavBtns;
            #endregion
            var l_ctr = HttpContext.Request.RouteValues["controller"].ToString();
            //回應controller名稱相同的網頁，例MKCMNUMI.cshtml，附檔名.cshtml可以省略
            return View(l_ctr);
        }
    }

    public class apiBAS02Controller : MasterApiController, IApiController.MD
    {       /// <summary>
            /// ----初始化 initializing ----------------------------------------------
            /// GET: /api/api程式名稱/Init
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
            //加入來自SYSCOMMI COMM_NO='SYS_ID'的下拉，命名為COMSYS_ID
            this.addOpDataWithCom("COMSYS_ID", "SYS_ID");
            this.addOpDataWithCom("COMPARA_CODE", "SYSPARA_CODE");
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

        #region 主檔
        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"  SELECT M.* FROM GM_SAL_PRODUCT_TYPE M
                             WHERE 1=1 AND M.TYPE_ID = 1
                             ORDER BY M.PRODUCT_TYPE_ID");
            //回傳Master Object 
            return new MasterClass()
            {
                tableName = "GM_SAL_PRODUCT_TYPE",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[1] { "PRODUCT_TYPE_ID" },
                notNullField = new string[] { "PRODUCT_TYPE_NAME" },//不可空白欄位
                noEditButInsertField = new string[] { "" },//不可編輯,但可新增欄位
                noEditField = new string[] { }, //不可編輯欄位 
                noCopyField = null,//不複製欄位
                searchData = new SearchClass() { },//查詢條件預設值
            };
        }

        void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            if (e.status == enStatus.Insert)
            {
                //主檔新增時為大類別 TYPE_ID設為1
                e.newRow["TYPE_ID"] = 1;
            }
            else if (e.status == enStatus.Edit)
            {

            }
            else if (e.status == enStatus.Delete)
            {

            }
        }
        #endregion


        #region 搜尋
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
            //類別代碼
            public string COMM_NO { get; set; }
            //類別中文
            public string COMM_NA { get; set; }
            //系統代碼
            public string SYS_ID { get; set; }

        }

        //查詢事件，組SQL
        void l_Master_Searching(object sender, SearchingEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            string l_SQL = "";
            //類別代碼
            if (!string.IsNullOrEmpty(l_Search.COMM_NO))
            {
                l_SQL = l_SQL + " AND (IsNull(m.COMM_NO,'') like '%'+@COMM_NO+'%')";
                e.ht.Add("@COMM_NO", new StructureSQLParameter(l_Search.COMM_NO, SqlDbType.NVarChar));
            }
            //類別中文
            if (!string.IsNullOrEmpty(l_Search.COMM_NA))
            {
                l_SQL = l_SQL + " AND (IsNull(m.COMM_NA,'') like '%'+@COMM_NA+'%'  )";
                e.ht.Add("@COMM_NA", new StructureSQLParameter(l_Search.COMM_NA, SqlDbType.NVarChar));
            }
            //系統代碼
            if (!string.IsNullOrEmpty(l_Search.SYS_ID))
            {
                l_SQL = l_SQL + " AND (IsNull(m.SYS_ID,'') = @SYS_ID )";
                e.ht.Add("@SYS_ID", new StructureSQLParameter(l_Search.SYS_ID, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        #endregion

        #region 明細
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
            //Detail SQL
            StringBuilder l_SQL_D = new StringBuilder();
            l_SQL_D.Append(@"   SELECT M.* FROM GM_SAL_PRODUCT_TYPE M
                                WHERE 1=1 AND M.TYPE_ID <> 1 AND PARENTID = @PARENTID
                                ORDER BY M.PRODUCT_TYPE_ID");

            //回傳Detail Object
            return new DetailClass[1]
            {
                //Detail 1
                new DetailClass()
                {
                tableName = "GM_SAL_PRODUCT_TYPE",
                sQL = l_SQL_D.ToString(),
                keyField = new string[1] {"PRODUCT_TYPE_ID"},
                linkKey_M = new string[1] { "PRODUCT_TYPE_ID" },
                linkKey = new string[1] { "PARENTID"},
                notNullField = new string[2] { "PRODUCT_TYPE_NAME","TYPE_ID" },//不可空白欄位
                noEditButInsertField = new string[] { "PARENTID" },//不可編輯,但可新增欄位
                noEditField = new string[] {  },//不可編輯欄位
                noCopyField = null,//不可複製欄位
                }
            };
        }

        #endregion


        /// <summary>
        /// ----刷新下拉OpData資料 ----------------------------------------------
        /// Post: /api/api程式名稱/RefreshOpData
        /// </summary>
        /// <returns>return MasterClass</returns>
        [System.Web.Http.HttpPost]
        public IActionResult RefreshOpData(string[] a_opNames)
        {
            foreach (var l_opName in a_opNames)
            {
                if (l_opName == "COMSYS_ID")
                    //加入來自SYSCOMMI COMM_NO='SYS_ID'的下拉，命名為COMSYS_ID
                    this.addOpDataWithCom("COMSYS_ID", "SYS_ID");
            }
            return this.doRefreshOpData();
        }

        //匯出Excel
        [System.Web.Http.HttpPost]
        public IActionResult ExpXls(SearchClass a_Search)
        {
            this.Searching += l_Master_Searching; //加入查詢條件
            //加入欄位定義
            List<XlsColumn> l_cols = new List<XlsColumn>();
            l_cols.Add(new XlsColumn("COMM_NO", "類別代碼"));
            l_cols.Add(new XlsColumn("CODE_NO", "代號名稱"));
            l_cols.Add(new XlsColumn("CODE_TXT", "代號內容"));
            l_cols.Add(new XlsColumn("PARA_CODE", "參數屬性"));
            l_cols.Add(new XlsColumn("PARA_CHR1", "文字參數1"));
            l_cols.Add(new XlsColumn("PARA_CHR2", "文字參數2"));
            l_cols.Add(new XlsColumn("PARA_CHR3", "文字參數3"));
            l_cols.Add(new XlsColumn("PARA_NUM1", "數字參數1"));
            l_cols.Add(new XlsColumn("PARA_NUM2", "數字參數2"));
            l_cols.Add(new XlsColumn("PARA_NUM3", "數字參數3"));
            l_cols.Add(new XlsColumn("PARA_DATE1", "日期參數1"));
            l_cols.Add(new XlsColumn("PARA_DATE2", "日期參數2"));
            l_cols.Add(new XlsColumn("PARA_DATE3", "日期參數3"));
            l_cols.Add(new XlsColumn("DEL_YN", "刪除碼"));
            l_cols.Add(new XlsColumn("MEMO", "備註"));
            l_cols.Add(new XlsColumn("UPD_NO", "異動人員"));
            l_cols.Add(new XlsColumn("UPD_DATE", "異動日期"));
            l_cols.Add(new XlsColumn("CRT_NO", "建檔人員"));
            l_cols.Add(new XlsColumn("CRT_DATE", "建檔日期"));
            return this.doExpXlsResult(a_Search, l_cols);
        }

    }
}