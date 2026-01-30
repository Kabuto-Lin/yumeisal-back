/* 
  程式名稱: 最新消息維護
  系統代號: PLAED03
  作    者: 侯建鴻
  日    期: 2021/11/
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
UPDATE PG/DATE: 家弘/2026.02.28
    UPD_DESC: 處理多張圖片上傳邏輯、新增/編輯/刪除時的圖片處理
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
using System.IO;
using Microsoft.AspNetCore.Hosting;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED03Controller : Controller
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
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: false, delete: false, save: false, search: false, copy: false, expXls: false);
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

    public class apiPLAED03Controller : MasterApiController, IApiController.MD
    {

        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;

        public apiPLAED03Controller(IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory, IWebHostEnvironment webHostEnvironment)
        {
            this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
            this._actionContextAccessor = actionContextAccessor;
            this._config = config;
            this._webHostEnvironment = webHostEnvironment;
            this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
        }

        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Initialing += l_Master_Initialing; //加入下拉元件在init
            Searching += l_Master_Searching;
            return doInitResult();
        }

        [System.Web.Http.HttpPost]
        public IActionResult Insert([FromBody] DeltaMD a_dr)
        {
            Posting += l_Master_Posting;

            RefreshMasterData += l_Master_RefreshMasterData;
            Posted += l_Master_Posted;
            return doPostResult(enStatus.Insert, a_dr);
        }

        [System.Web.Http.HttpPost]
        public IActionResult Delete([FromBody] DeltaMD a_dr)
        {
            Posted += l_Master_Posted;
            return doPostResult(enStatus.Delete, a_dr);
        }

        [System.Web.Http.HttpPost]
        public IActionResult Edit([FromBody] DeltaMD a_dr)
        {
            Posting += l_Master_Posting;

            RefreshMasterData += l_Master_RefreshMasterData;
            Posted += l_Master_Posted;
            return doPostResult(enStatus.Edit, a_dr);
        }

        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"select M.* , CONVERT(varchar, M.CRT_DATE, 111) AS CRT_DATE1 , CONVERT(varchar, M.UPD_DATE, 111) AS UPD_DATE1 , C.CODE_TXT AS IS_ON_2 ,D.CODE_TXT AS NEWS_KIND_2 ,DATEDIFF(day,GETDATE(),NEWS_EDATE) as DATE1 , (Case When  (DATEDIFF(day,GETDATE(),NEWS_EDATE))>=0 Then '' When  (DATEDIFF(day,GETDATE(),NEWS_EDATE))<0 Then '已過期'  End) As IS_EXPIRED " +
                "from GM_PLA_NEWS M " +
                "left join SYSCOMMI C on C.COMM_NO = 'IS_ON' and C.CODE_NO = M.IS_ON " +
                "left join SYSCOMMI D on D.COMM_NO = 'NEWS_KIND' and D.CODE_NO = M.NEWS_KIND " +
                "where 1=1 " +
                "order by M.CRT_DATE DESC");
            return new MasterClass()
            {
                tableName = "GM_PLA_NEWS",
                isNoDataFirstLoad = false, //程式第一次載入時是否有資料
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[] { "NEWS_ID" },
                notNullField = new string[] { "NEWS_ID", "NEWS_DATE", "NEWS_KIND", "NEWS_TITLE", "NEWS_CONTENT", "NEWS_BDATE", "NEWS_IMG", "IS_ON", "NEWS_EDATE" },//不可空白欄位
                noEditButInsertField = new string[1] { "NEWS_ID" },//不可編輯,但可新增欄位
                noEditField = new string[] { "CRT_NO", "CRT_DATE", "UPD_NO", "UPD_DATE" }, //不可編輯欄位 
                noCopyField = null,
                searchData = new SearchClass() { NEWS_DATE = "", NEWS_TITLE = "", IS_ON = "" }//查詢條件預設值
            };
        }

        public class SearchClass : ISearchClass
        {
            //發佈日期
            public string NEWS_DATE { get; set; }
            //標題
            public string NEWS_TITLE { get; set; }
            //狀態
            public string IS_ON { get; set; }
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
            //發佈日期
            if (!string.IsNullOrEmpty(l_Search.NEWS_DATE))
            {
                l_SQL = l_SQL + "  AND(IsNull(M.NEWS_DATE,'') = @NEWS_DATE)";
                e.ht.Add("@NEWS_DATE", new StructureSQLParameter(l_Search.NEWS_DATE, SqlDbType.DateTime));
            }
            //標題
            if (!string.IsNullOrEmpty(l_Search.NEWS_TITLE))
            {
                l_SQL = l_SQL + " AND(IsNull(M.NEWS_TITLE,'') like '%'+@NEWS_TITLE+'%')"; //關鍵字搜尋
                                                                                          // l_SQL = l_SQL + " AND(IsNull(M.NEWS_TITLE,'') = @NEWS_TITLE)"; //一模一樣才會顯示

                e.ht.Add("@NEWS_TITLE", new StructureSQLParameter(l_Search.NEWS_TITLE, SqlDbType.NVarChar));
            }
            //狀態
            if (!string.IsNullOrEmpty(l_Search.IS_ON))
            {
                l_SQL = l_SQL + " AND (IsNull(M.IS_ON,'') = @IS_ON)";
                e.ht.Add("@IS_ON", new StructureSQLParameter(l_Search.IS_ON, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1" + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            string l_SQL = @" AND NEWS_ID = @NEWS_ID";
            e.ht.Add("@NEWS_ID", new StructureSQLParameter(e.newRow["NEWS_ID"].ToString(), SqlDbType.Int));
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        void l_Master_Initialing(object sender, EventArgs e)
        {
            addOpData("N_ID", " select D.CODE_NO as [KEY], D.CODE_TXT as [DESC] from SYSCOMMI D where 1=1 and D.COMM_NO = 'NEWS_KIND' order by D.CODE_NO");
            addOpData("N_ISON", " select N.CODE_NO as [KEY], N.CODE_TXT as [DESC] from SYSCOMMI N where 1=1 and N.COMM_NO = 'IS_ON' order by N.CODE_NO");
        }

        private void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            DBController dbController = new DBController(); //呼叫資料庫
            Hashtable ht = new Hashtable();
            //Dictionary<string, object> l_searchData = e.oldRow;
            //l_searchData = e.oldRow;

            if (e.status == enStatus.Insert)
            {
                DateTime date_B = Convert.ToDateTime(e.newRow["NEWS_BDATE"]); //起始時間
                DateTime date_E = Convert.ToDateTime(e.newRow["NEWS_EDATE"]); //結束時間
                TimeSpan Diff_dates = date_E.Subtract(date_B);
                int df_day = Diff_dates.Days;
                if (df_day < 0)
                {
                    e.cancel = true;    //true取消存取
                    e.message = "起始日期不可大於結束日期"; //回傳錯誤訊息
                    return; //返回
                }
                else
                {
                    Hashtable l_ht = new Hashtable(); //創建一個Hashtable
                    string sqlInsert = @"  select ident_current('GM_PLA_NEWS') ";
                    //取得流水編號
                    decimal id = dbController.DbExecuteScalar_Dec(sqlInsert, ht);
                    id++;
                    e.newRow["NEWS_ID_TMP"] = id.ToString(); //找尋當前圖片流水編號
                }
            }
            else if (e.status == enStatus.Edit)
            {
                DateTime date_B = Convert.ToDateTime(e.newRow["NEWS_BDATE"]); //起始時間
                DateTime date_E = Convert.ToDateTime(e.newRow["NEWS_EDATE"]); //結束時間
                TimeSpan Diff_dates = date_E.Subtract(date_B);
                int df_day = Diff_dates.Days;
                if (df_day < 0)
                {
                    e.cancel = true;    //true取消存取
                    e.message = "起始日期不可大於結束日期"; //回傳錯誤訊息
                    return; //返回
                }
            }
            else if (e.status == enStatus.Delete)
            {
                Hashtable l_ht = new Hashtable(); //創建一個Hashtable
                string sql_delete_detail = @" DELETE FROM GM_PLA_NEWS WHERE NEWS_ID = @NEWS_ID ";
                l_ht.Clear();
                l_ht.Add("@NEWS_ID", new StructureSQLParameter(e.oldRow["NEWS_ID"], SqlDbType.NVarChar));
                decimal DelResult = dbController.DbExecuteNonQuery(sql_delete_detail, l_ht, e.dbConnection, e.dbTransaction); //回傳影響筆數
            }
        }

        #region 自定義_圖片上傳
        private void l_Master_Posted(object sender, PostedMsgEventArgs e)
        {
            string contentRootPath = _webHostEnvironment.ContentRootPath;
            string FileOldpath = Path.Combine(contentRootPath, "zTmpUp");/*暫存虛擬路徑*/
            string path1 = _config.GetValue<string>("imagesUrl:URL");
            string type = _config.GetValue<string>("ProgramPrj:Type");
            if (type == "3")
            {
                path1 = @"wwwroot\\images";
            }
            string path = Path.Combine(contentRootPath, path1 + @"\\PLAED03\\");/*實際上傳路徑*/
            DBController dbController = new DBController();
            Hashtable ht = new Hashtable();

            #region 新增
            if (e.status == enStatus.Insert)
            {

                if (e.newRow != null)
                {
                    path += e.newRow["NEWS_ID_TMP"].ToString();/*創建PKey資料夾 NEWS_ID_TMP在l_Master_Posting建立*/
                }
                else
                {
                    path += e.newRow["NEWS_ID_TMP"].ToString();/*創建PKey資料夾*/
                }
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                    if (e.newRow["TMP"] != null)
                    {
                        var newName = "IMG_PLAED03PIC_" + e.newRow["Fname"].ToString();/*定義檔案名稱*/
                        System.IO.File.Move(FileOldpath + @"\" + e.newRow["TMP"], path + @"\" + newName);
                    }

                }
                else
                {
                    string[] files = Directory.GetFiles(path);
                    foreach (string file in files)
                    {
                        System.IO.File.Delete(file);
                    }
                    if (e.newRow["TMP"] != null)
                    {
                        var newName = e.newRow["NEWS_ID"].ToString() + "_" + e.newRow["Fname"].ToString();/*定義檔案名稱*/
                        System.IO.File.Move(FileOldpath + @"\" + e.newRow["TMP"], path + @"\" + newName);
                    }

                }


            }
            #endregion

            #region 編輯
            else if (e.status == enStatus.Edit)
            {
                if (e.newRow != null)
                {
                    path += e.newRow["NEWS_ID"].ToString();/*創建PKey資料夾*/
                }
                else
                {
                    path += e.newRow["NEWS_ID"].ToString();/*創建PKey資料夾*/
                }
                if (Directory.Exists(path))
                {
                    #region 主檔上傳
                    if (e.newRow["TMP"] != null)
                    {
                        //判斷檔案有沒有重新上傳  檔名
                        if (System.IO.File.Exists(FileOldpath + @"\" + e.newRow["TMP"]))
                        {
                            //Directory.Delete(path);
                            //Directory.CreateDirectory(path);
                            if (e.newRow["TMP"] != null)
                            {

                                if (e.oldRow != null)
                                {
                                    #region 重新上傳主檔圖片→刪除主檔舊圖片
                                    if (e.oldRow["NEWS_IMG"] != null)
                                    {
                                        var old_Name = e.oldRow["NEWS_IMG"].ToString().Split('_');
                                        for (int i = 0; i < 1; i++)
                                        {
                                            string[] files = Directory.GetFiles(path);
                                            if (files.Length > 0)
                                            {
                                                var getName_file = files[i].Split('\\');
                                                var getName_final_file = getName_file[getName_file.Length - 1].Split('_');
                                                if (old_Name[1].ToString() == getName_final_file[1])
                                                {
                                                    System.IO.File.Delete(files[i]);
                                                }
                                            }
                                        }
                                    }
                                }
                                #endregion
                                var newName = "IMG_PLAED03PIC_" + e.newRow["Fname"].ToString();/*定義檔案名稱*/
                                System.IO.File.Move(FileOldpath + @"\" + e.newRow["TMP"], path + @"\" + newName);
                            }
                        }
                    }
                    #endregion
                }
                else
                {
                    Directory.CreateDirectory(path);
                    if (e.newRow["TMP"] != null)
                    {

                        var newName = "IMG_PLAED03PIC_" + e.newRow["Fname"].ToString();/*定義檔案名稱*/
                        System.IO.File.Move(FileOldpath + @"\" + e.newRow["TMP"], path + @"\" + newName);
                    }

                }
            }
            #endregion

            #region 刪除
            if (e.status == enStatus.Delete)
            {
                try
                {
                    if (e.oldRow != null)
                    {
                        path += e.oldRow["NEWS_ID"].ToString();/*創建PKey資料夾*/
                    }
                    else
                    {
                        path += e.oldRow["NEWS_ID"].ToString();/*創建PKey資料夾*/
                    }
                    string[] files = Directory.GetFiles(path);
                    foreach (string file in files)
                    {
                        System.IO.File.Delete(file);
                    }
                    Directory.Delete(path);
                }
                catch (Exception ex)
                {
                }
                //  Directory.Delete(path);
            }
            #endregion
        }
        #endregion
        public DetailClass[] getDetails()
        {
            //Detail1 SQL
            StringBuilder l_SQL_D = new StringBuilder();
            l_SQL_D.Append(@"   SELECT D.NEWS_ID,D.SHOP_ID,S.SHOP_NO,S.SHOP_NAME,S.SHOP_MAIL FROM 
GM_PLA_NEWS M
                                LEFT JOIN GM_PLA_NEWS_DETAIL D ON M.NEWS_ID = D.NEWS_ID
                                LEFT JOIN GM_PUR_SHOP S ON S.SHOP_ID = D.SHOP_ID
                                WHERE 1=1 AND D.NEWS_ID = @NEWS_ID
                                ORDER BY D.SHOP_ID");

            return new DetailClass[1]
            {
		            //Detail 1
		            new DetailClass()
                    {
                        tableName = "GM_PLA_NEWS_DETAIL",
                        sQL = l_SQL_D.ToString(),
                        keyField = new string[] { "NEWS_ID","SHOP_ID"},
                        linkKey_M = new string[1] { "NEWS_ID" },
                        linkKey = new string[1] { "NEWS_ID"},
                        notNullField = new string[] {  },//不可空白欄位
			            noEditButInsertField = null,//不可編輯,但可新增欄位
			            noEditField = new string[0] {  },//不可編輯欄位
			            noCopyField = null,//不可複製欄位
		            }
            };
        }

        public IActionResult Detail([FromBody] DeltaMD a_dr)
        {
            return this.doGetDetailResult(a_dr);
        }



    }
}
