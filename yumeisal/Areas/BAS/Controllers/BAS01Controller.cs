
/*
  程式名稱: 出貨分類設定
  系統代號: BAS
  作    者: 沈舜鴻
  異動記錄:
  Date PG         Memo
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
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using System.Web;
using System.Collections;

namespace yumeisal.Areas.BAS.Controllers
{
    [Area(nameof(BAS))]
    public class BAS01Controller : Controller
    {
        //
        // GET: /Bas/BAS01/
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
            //l_NavBtns.Add(NavBtn.Ins); //l_NavBtns.Add(NavBtn.Copy);
            ////Edit
            //l_NavBtns.Add(NavBtn.Save);
            ////Delete
            //l_NavBtns.Add(NavBtn.Del);
            ////Search
            //l_NavBtns.Add(NavBtn.Search);
            //匯出Excel
            //l_NavBtns.Add(NavBtn.ExpXls);
            //預覽及PDF
            //l_NavBtns.Add(NavBtn.Print);
            //XLS
            //l_NavBtns.Add(NavBtn.Xls);
            //Button加入User權限控管
            UserPermissions.AddUserPri(Request, l_NavBtns, HttpContext.Session);
            ViewBag.NavBtns = l_NavBtns;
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
    public class apiBAS01Controller : MasterApiController, IApiController.MD
    {   
        
        /// <summary>
            /// ----初始化 initializing ----------------------------------------------
            /// GET: /api/api程式名稱/Init
            /// </summary>
            /// <returns>Return MasterClass</returns>
        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            this.Searching += l_Master_Searching; //加入查詢條件
            this.Searched += l_Master_Searched; //加入查詢條件
            this.Initialing += l_Master_Initialing; //加入下拉元件
            return this.doInitResult();
        }
        void l_Master_Initialing(object sender, EventArgs e)
        {
            //日期CHECKBOX
            this.addOpData("DATE_CHECKBOX",
                @"  SELECT  code_no AS [KEY] , code_txt AS [DESC]
                    FROM SYSCOMMI
                    WHERE COMM_NO = 'SHIPMENT_DATE_TYPE'");
            this.addOpData("DELIVERY_KIND_SELECT", @"SELECT code_no AS [KEY], code_txt AS [DESC] FROM SYSCOMMI S WHERE S.comm_no = 'SHIPMENT_FEE_TYPE'");
            this.addOpData("DELIVERY_SHIP_KIND_LIST", @"SELECT code_no AS [KEY], code_txt AS [DESC] FROM SYSCOMMI S WHERE S.comm_no = 'SHIP_KIND'");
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
            this.Posted += l_Master_Posted;
            //l_Master.RefreshMasterData += l_Master_RefreshMasterData;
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
            this.Posted += l_Master_Posted;
            //l_Master.RefreshMasterData += l_Master_RefreshMasterData;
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
            this.Posting += l_Master_Posting;
            return this.doPostResult(enStatus.Delete, a_dr);
        }
       

        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"SELECT M.DELIVERY_GROUP_ID,M.DELIVERY_GROUP_NAME,M.DELIVERY_DATE,M.DEL_CD,M.DELIVERY_SHIP_KIND,
                           CASE M.IS_ON WHEN 1 THEN '是' WHEN 0 THEN '否' END AS IS_ON1,
                           CASE M.IS_PRESET WHEN 1 THEN '是' WHEN 0 THEN '否' END AS IS_PRESET1,
                           IS_ON,IS_PRESET,M.DELVERY_SHIP_DAY
						   ,M.CRT_NO,CRT_DATE,UPD_DATE,UPD_NO
                           FROM GM_BAS_DELIVERY_GROUP M 
                           WHERE 1=1 AND ISNULL(DEL_CD,0) <> 1
                           ORDER BY M.DELIVERY_GROUP_ID");
            //回傳Master Object 
            return new MasterClass()
            {
                tableName = "GM_BAS_DELIVERY_GROUP",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[1] { "DELIVERY_GROUP_ID" },
                keyField_C = new string[] {  },//主鍵值欄位中文
                notNullField = new string[] {},//不可空白欄位
                noEditButInsertField = new string[0] { },//不可編輯,但可新增欄位
                noEditField = new string[] {  }, //不可編輯欄位
                noCopyField = null,//不複製欄位
                searchData = new SearchClass() { },//查詢條件預設值
                //rptNa = "報表"
            };
        }

        //定義查詢欄位內容（欄位請一律用大寫）
        //定義查詢欄位內容（欄位請一律用大寫）
        public class SearchClass : ISearchClass
        {   
            //出貨種類
            public string DELIVERY_GROUP_NAME { get; set; }
            public string SHIP_KIND { get; set; }
        }

        //查詢事件，組SQL
        void l_Master_Searching(object sender, SearchingEventArgs e)
        {
            SearchClass l_Search = (SearchClass)e.SearchData;
            string l_SQL = "";
            //出貨種類
            if (!string.IsNullOrEmpty(l_Search.DELIVERY_GROUP_NAME))
            {
                l_SQL = l_SQL + " AND (IsNull(m.DELIVERY_GROUP_NAME,'') like '%'+@DELIVERY_GROUP_NAME+'%')";
                e.ht.Add("@DELIVERY_GROUP_NAME", new StructureSQLParameter(l_Search.DELIVERY_GROUP_NAME, SqlDbType.NVarChar));
            }
            if (!string.IsNullOrEmpty(l_Search.SHIP_KIND))
            {
                l_SQL = l_SQL + " AND (IsNull(m.DELIVERY_SHIP_KIND,'') like '%'+@DELIVERY_SHIP_KIND+'%')";
                e.ht.Add("@DELIVERY_SHIP_KIND", new StructureSQLParameter(l_Search.SHIP_KIND, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        //查詢事件，組SQL
        void l_Master_Searched(object sender, SearchedEventArgs e)
        {
            //e.masterData.Columns["NEWS_CONTENT"].ReadOnly = false;
            //foreach (DataRow dtRow in e.masterData.Rows)
            //{
            //    dtRow["NEWS_CONTENT"] = HttpUtility.HtmlDecode(dtRow["NEWS_CONTENT"].ToString());
            //}
        }

        /// <summary>
        /// ----查詢doSearch ----------------------------------------------
        /// Post: /api/api程式名稱/Search
        /// </summary>
        /// <returns>return TransDataClass</returns>
        [System.Web.Http.HttpPost]
        public IActionResult Search([FromBody] SearchClass a_Search)
        {
            this.Searching += l_Master_Searching; //加入查詢條件
            this.Searched += l_Master_Searched;
            return this.doSearchResult(a_Search);
        }

        /// <summary>`
        /// Posting事件
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
             if (e.status == enStatus.Insert)
            {
              
                #region 出貨日(按星期)
                string[] delivery_date;
            
                object obj_delivery = (e.newRow["DELIVERY_DATE"] == null ? null : e.newRow["DELIVERY_DATE"]);
                if (obj_delivery != null)
                {
                    delivery_date = ConvertToArray(obj_delivery); //將物件轉換為陣列
                    e.newRow["DELIVERY_DATE"] = "";
                    for (var i = 0; i < delivery_date.Length; i++)
                    {
                        //將出貨日以,的方式隔開放入資料庫
                        if (i + 1 == delivery_date.Length)
                        {
                            e.newRow["DELIVERY_DATE"] += delivery_date[i];
                        }
                        else
                        {
                            e.newRow["DELIVERY_DATE"] += delivery_date[i] + ',';
                        }
                    }
                }
                #endregion
                #region 是否預設(如果是，將其他資料的IS_PRESET設為0)
                string PRESET = e.newRow["IS_PRESET"] == null ? "0" : e.newRow["IS_PRESET"].ToString();
                if(PRESET == "1")
                {
                    string preset_sql = @"  update GM_BAS_DELIVERY_GROUP set IS_PRESET = 0 ";
                    ht.Clear();
                    int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(preset_sql, ht);
                }
                else
                {
                    e.newRow["IS_PRESET"] = 0;
                }
                #endregion
                #region 明細新增
                for(var i = 0; i < e.details[0].rows.Length; i++)
                {
                    string kind_name = e.details[0].rows[i].newRow["DELIVERY_KIND"].ToString();
                    if (kind_name == "00")
                    {
                        e.details[0].rows[i].newRow["DELIVERY_KIND_NAME"] = "常溫";
                    }
                    if (kind_name == "01")
                    {
                        e.details[0].rows[i].newRow["DELIVERY_KIND_NAME"] = "冷藏";
                    }
                    if (kind_name == "02")
                    {
                        e.details[0].rows[i].newRow["DELIVERY_KIND_NAME"] = "冷凍";
                    }
                    if (kind_name == "03")
                    {
                        e.details[0].rows[i].newRow["DELIVERY_KIND_NAME"] = "溫層合併";
                    }
                }
               
                #endregion
            }
            if (e.status == enStatus.Edit)
            {
                #region 出貨日(按星期)
                string[] delivery_date;

                object obj_delivery = (e.newRow["DELIVERY_DATE"] == null ? null : e.newRow["DELIVERY_DATE"]);
                if (obj_delivery != null)
                {
                    delivery_date = ConvertToArray(obj_delivery); //將物件轉換為陣列
                    e.newRow["DELIVERY_DATE"] = "";
                    for (var i = 0; i < delivery_date.Length; i++)
                    {
                        //將出貨日以,的方式隔開放入資料庫
                        if (i + 1 == delivery_date.Length)
                        {
                            e.newRow["DELIVERY_DATE"] += delivery_date[i];
                        }
                        else
                        {
                            e.newRow["DELIVERY_DATE"] += delivery_date[i] + ',';
                        }
                    }
                }
                #endregion
                #region 是否預設(如果是，將其他資料的IS_PRESET設為0)
                string PRESET = (string)e.newRow["IS_PRESET"];
                if (PRESET == "1")
                {
                    string preset_sql = @"  update GM_BAS_DELIVERY_GROUP set IS_PRESET = 0 ";
                    ht.Clear();
                    int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(preset_sql, ht);
                }
                else
                {
                    e.newRow["IS_PRESET"] = 0;
                }
                #endregion
                #region 明細新增
                for (var i = 0; i < e.details[0].rows.Length; i++)
                {
                    string kind_name = e.details[0].rows[i].newRow["DELIVERY_KIND"].ToString();
                    if (kind_name == "00")
                    {
                        e.details[0].rows[i].newRow["DELIVERY_KIND_NAME"] = "常溫";
                    }
                    if (kind_name == "01")
                    {
                        e.details[0].rows[i].newRow["DELIVERY_KIND_NAME"] = "冷藏";
                    }
                    if (kind_name == "02")
                    {
                        e.details[0].rows[i].newRow["DELIVERY_KIND_NAME"] = "冷凍";
                    }
                    if (kind_name == "03")
                    {
                        e.details[0].rows[i].newRow["DELIVERY_KIND_NAME"] = "溫層合併";
                    }
                }

                #endregion
            }

            if (e.status == enStatus.Delete)
            {

            }

        }

        /// <summary>
        /// Posted事件
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        void l_Master_Posted(object sender, PostedMsgEventArgs e)
        {
            if (e.status == enStatus.Insert)
            {

            }
            if (e.status == enStatus.Edit)
            {
            }

            if (e.status == enStatus.Delete)
            {
            }

            //e.newRow["NEWS_CONTENT"] = HttpUtility.HtmlDecode(e.newRow["NEWS_CONTENT"].ToString());
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            string l_SQL = @"";

            //e.ht.Add("@SYS_ID", new StructureSQLParameter(e.newRow["NEWS_NO"].ToString(), SqlDbType.NVarChar));
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        public DetailClass[] getDetails()
        {
            //出貨方式明細
            String l_SQL_D1 = @"SELECT M.DELIVERY_GROUP_ID,D.* FROM GM_BAS_DELIVERY_GROUP M 
                                JOIN GM_BAS_DELIVERY_GROUP_DETAIL D ON M.DELIVERY_GROUP_ID = D.DELIVERY_GROUP_ID
                                WHERE 1=1 AND D.DELIVERY_GROUP_ID = @DELIVERY_GROUP_ID
                                ORDER BY D.DELIVERY_GROUP_DETAIL_ID";
           
            //回傳Detail Object
            return new DetailClass[]
            {
					//訂單明細
					new DetailClass()
                    {
                        tableName = "GM_BAS_DELIVERY_GROUP_DETAIL",
                        sQL = l_SQL_D1.ToString(),
                        keyField = new string[1] { "DELIVERY_GROUP_DETAIL_ID"},
                        linkKey_M = new string[1] {"DELIVERY_GROUP_ID" },
                        linkKey = new string[1] { "DELIVERY_GROUP_ID" },
                        notNullField = new string[0] {},//不可空白欄位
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

        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {
            Dictionary<string, object> l_searchData = a_delta.oldRow;
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
            Dictionary<string, object> result = new Dictionary<string, object>();
            
            if(a_delta.name == "customDelete")
            {
                string DELIVERY_GROUP_ID = l_searchData["DELIVERY_GROUP_ID"].ToString();
                ht.Clear();
                ht.Add("@DELIVERY_GROUP_ID", new StructureSQLParameter(DELIVERY_GROUP_ID, SqlDbType.NVarChar));

                string UPDATE_DELIVERY_GROUP = "UPDATE GM_BAS_DELIVERY_GROUP SET DEL_CD = 1 WHERE  DELIVERY_GROUP_ID = @DELIVERY_GROUP_ID";

                var update_result = dbc.DbExecuteNonQuery(UPDATE_DELIVERY_GROUP, ht);
                if(update_result > 0)
                {
                    result.Add("OK", true);
                }
                return new OkObjectResult(result);
            }
            return new OkObjectResult(result);
        }
            #region 物件轉陣列
            public static string[] ConvertToArray(object obj_temp)
        {
            //if (obj_temp == null) return null;
            var var_temp = obj_temp as System.Collections.IEnumerable;
            string[] arr_temp = var_temp.Cast<object>().Select(x => x.ToString()).ToArray();

            return arr_temp;
        }
        #endregion
    }
}
