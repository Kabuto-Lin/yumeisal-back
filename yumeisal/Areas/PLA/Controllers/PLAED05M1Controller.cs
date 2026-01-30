/* 
  程式名稱: 商品資料維護-批次修改
  系統代號: PLAED05M1
  作    者: 沈舜鴻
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
using System.IO;
using Microsoft.AspNetCore.Hosting;
using Newtonsoft.Json;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED05M1Controller : Controller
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
            HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: false, delete: false, save: false, search: false, copy: false, expXls: false,goBack:false);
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

    public class apiPLAED05M1Controller : MasterApiController, IApiController.M
    {

        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;

        public apiPLAED05M1Controller(IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory, IWebHostEnvironment webHostEnvironment)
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
            Searching += l_Master_Searching;
            this.Initialing += l_Master_Initialing; //加入下拉元件

            return doInitResult();
        }

        void l_Master_Initialing(object sender, EventArgs e)
        {
            this.addOpDataWithCom("SHIP_TYPE", "SHIPMENT_FEE_TYPE");

        }

        [System.Web.Http.HttpPost]
        public IActionResult Insert([FromBody] DeltaMD a_dr)
        {
            Posting += l_Master_Posting;
            Posted += l_Master_Posted;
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
            Posted += l_Master_Posted;
            RefreshMasterData += l_Master_RefreshMasterData;
            return doPostResult(enStatus.Edit, a_dr);
        }

        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@" select M.* 
, D.CODE_TXT AS STATUS_2 , isnull(P.UNITPRICE,M.UNITPRICE)UNITPRICE2 , P.STORAGE_METHOD , E.code_txt AS SHIP_TYPE2 
--,(CASE M.IS_ON WHEN '1' THEN '是' ELSE '否' END)
--,(CASE M.IS_SPECIAL WHEN '1' THEN '是' ELSE '否' END) 
from GM_SAL_PRODUCT M 
left join GM_SAL_PRODUCT_FORM P on P.PRODUCT_ID = M.PRODUCT_ID 
left join SYSCOMMI D on (D.comm_no = 'AUDIT_STATUS' and M.PRODUCT_AUDIT = D.code_no )
left join SYSCOMMI E on (E.comm_no = 'SHIPMENT_FEE_TYPE' and M.SHIP_TYPE = E.code_no )
where 1=1 AND ISNULL(M.DEL_CD,'0') <> 1
order by M.PRODUCT_ID");
            return new MasterClass()
            {
                tableName = "GM_SAL_PRODUCT",
                isNoDataFirstLoad = false,
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[1] { "PRODUCT_ID" },
                notNullField = new string[] { "PRODUCT_ID" },
                noEditButInsertField = new string[1] { "PRODUCT_ID" },
                noEditField = new string[] { "IS_ON" },
                noCopyField = null,
                searchData = new SearchClass() { PRODUCT_NO = "", PRODUCT_NAME = "", IS_ON_Q = "2" }
            };
        }

        public class SearchClass : ISearchClass
        {
            public string PRODUCT_NO { get; set; }

            public string PRODUCT_NAME { get; set; }
            public string IS_ON_Q { get; set; }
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

            // 商品名稱
            if (!string.IsNullOrEmpty(l_Search.PRODUCT_NAME))
            {
                l_SQL = l_SQL + " AND (IsNull( M.PRODUCT_NAME,'') LIKE '%'+@PRODUCT_NAME+'%')";
                e.ht.Add("@PRODUCT_NAME", new StructureSQLParameter(l_Search.PRODUCT_NAME, SqlDbType.NVarChar));

            }

            // 商品代碼
            if (!string.IsNullOrEmpty(l_Search.PRODUCT_NO))
            {
                l_SQL = l_SQL + " AND (IsNull( M.PRODUCT_NO,'') LIKE '%'+@PRODUCT_NO+'%')";

                e.ht.Add("@PRODUCT_NO", new StructureSQLParameter(l_Search.PRODUCT_NO, SqlDbType.NVarChar));
            }

            //審核狀態 radio選單 

            if (!string.IsNullOrEmpty(l_Search.IS_ON_Q))
            {
                l_SQL = l_SQL + " AND (IsNull(M.IS_ON,'') = @IS_ON_Q or  @IS_ON_Q  = '2')";
                e.ht.Add("@IS_ON_Q", new StructureSQLParameter(l_Search.IS_ON_Q, SqlDbType.NVarChar));
            }

            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1" + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            string l_SQL = @" AND PRODUCT_ID = @PRODUCT_ID";
            e.ht.Add("@PRODUCT_ID", new StructureSQLParameter(e.newRow["PRODUCT_ID"].ToString(), SqlDbType.Int));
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
                Hashtable l_ht = new Hashtable(); //創建一個Hashtable
                string sqlInsert = @"  select ident_current('GM_PLA_BANNER') ";
                //取得流水編號
                decimal id = dbController.DbExecuteScalar_Dec(sqlInsert, ht);
                id++;
                e.newRow["PRODUCT_ID_TMP"] = id.ToString(); //找尋當前圖片流水編號
            }
            else if (e.status == enStatus.Edit)
            {
              
            }else if (e.status == enStatus.Delete)
            {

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
            string path = Path.Combine(contentRootPath, path1 + @"\\PLAED05\\");/*實際上傳路徑*/
            DBController dbController = new DBController();
            Hashtable ht = new Hashtable();

            #region 新增
            if (e.status == enStatus.Insert)
            {

                if (e.newRow != null)
                {
                    path += e.newRow["PRODUCT_ID_TMP"].ToString();/*創建PKey資料夾 NEWS_ID_TMP在l_Master_Posting建立*/
                }
                else
                {
                    path += e.newRow["PRODUCT_ID_TMP"].ToString();/*創建PKey資料夾*/
                }
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                    if (e.newRow["TMP"] != null)
                    {
                        var newName = "IMG_PLAED05PIC_" + e.newRow["Fname"].ToString();/*定義檔案名稱*/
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
                        var newName = e.newRow["PRODUCT_ID"].ToString() + "_" + e.newRow["Fname"].ToString();/*定義檔案名稱*/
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
                    path += e.newRow["PRODUCT_ID"].ToString();/*創建PKey資料夾*/
                }
                else
                {
                    path += e.newRow["PRODUCT_ID"].ToString();/*創建PKey資料夾*/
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
                                    if (e.oldRow["PRODUCT_IMG"] != null)
                                    {
                                        var old_Name = e.oldRow["PRODUCT_IMG"].ToString().Split('_');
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
                                var newName = "IMG_PLAED05PIC_" + e.newRow["Fname"].ToString();/*定義檔案名稱*/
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

                        var newName = "IMG_PLAED05PIC_" + e.newRow["Fname"].ToString();/*定義檔案名稱*/
                        System.IO.File.Move(FileOldpath + @"\" + e.newRow["TMP"], path + @"\" + newName);
                    }

                }
            }
            #endregion

            #region 刪除
            if (e.status == enStatus.Delete)
            {
                if (e.oldRow != null)
                {
                    path += e.oldRow["PRODUCT_ID"].ToString();/*創建PKey資料夾*/
                }
                else
                {
                    path += e.oldRow["PRODUCT_ID"].ToString();/*創建PKey資料夾*/
                }
                string[] files = Directory.GetFiles(path);
                foreach (string file in files)
                {
                    System.IO.File.Delete(file);
                }
                Directory.Delete(path);
                //  Directory.Delete(path);
            }
            #endregion
        }
        #endregion


        //審核功能
        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {
            
            Dictionary<string, object> l_searchData = a_delta.oldRow;
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
            Dictionary<string, object> result = new Dictionary<string, object>();
            if (a_delta.name == "BatchProduct")
            {
                try {

                    JArray datas = JArray.FromObject(l_searchData["Data"]); //批次資料匯入

                    //狀態設定 90

                    foreach (JObject row in datas)
                    {

                        ht.Clear();
                        //ht.Add("@PRODUCT_AUDIT", new StructureSQLParameter(l_searchData["PRODUCT_AUDIT"], SqlDbType.NVarChar));
                        ht.Add("@PRODUCT_ID", new StructureSQLParameter(row["PRODUCT_ID"], SqlDbType.Int));
                        ht.Add("@PRODUCT_NO", new StructureSQLParameter(row["PRODUCT_NO"], SqlDbType.NVarChar)); //商品編號
                        ht.Add("@PRODUCT_NAME", new StructureSQLParameter(row["PRODUCT_NAME"], SqlDbType.NVarChar)); //商品名稱
                        ht.Add("@UNIT", new StructureSQLParameter(row["UNIT"], SqlDbType.NVarChar)); //單位
                        ht.Add("@SPEC", new StructureSQLParameter(row["SPEC"], SqlDbType.NVarChar)); //規格
                        ht.Add("@UNITPRICE", new StructureSQLParameter(row["UNITPRICE"], SqlDbType.NVarChar)); //定價
                        ht.Add("@SHIP_TYPE", new StructureSQLParameter(row["SHIP_TYPE"], SqlDbType.NVarChar)); //運送方式
                        ht.Add("@IS_ON", new StructureSQLParameter(row["IS_ON"], SqlDbType.NVarChar)); //是否上架
                        ht.Add("@IS_SPECIAL", new StructureSQLParameter(row["IS_SPECIAL"], SqlDbType.NVarChar)); //是否為特殊品


                        string Get_Check_Update = "UPDATE GM_SAL_PRODUCT SET  " +
                            "UNITPRICE = @UNITPRICE, " +
                            "IS_ON = @IS_ON, " +
                            "SHIP_TYPE = @SHIP_TYPE, " +
                            "PRODUCT_NAME = @PRODUCT_NAME, " +
                            "UNIT = @UNIT, " +
                            "SPEC = @SPEC, " +
                            "IS_SPECIAL = @IS_SPECIAL " +
                            "WHERE 1=1 AND PRODUCT_ID = @PRODUCT_ID";

                        int Get_CheckUpdate = dbc.DbExecuteNonQuery(Get_Check_Update, ht);


                    }
                    result.Add("OK", true);
                    result.Add("MSG", "");
                }
                catch(Exception e)
                {
                    result.Add("OK", false);
                    result.Add("MSG", e);
                }
                return new OkObjectResult(result);
            }
            if (a_delta.name == "GetBatchCheck")
            {
                JArray datas = JArray.FromObject(l_searchData["Data"]); //批次資料匯入

                //狀態設定 90

                foreach (JObject row in datas)
                {

                    ht.Clear();
                    //ht.Add("@PRODUCT_AUDIT", new StructureSQLParameter(l_searchData["PRODUCT_AUDIT"], SqlDbType.NVarChar));
                    ht.Add("@PRODUCT_ID", new StructureSQLParameter(row["PRODUCT_ID"], SqlDbType.Int));
                    ht.Add("@PRODUCT_NO", new StructureSQLParameter(row["PRODUCT_NO"], SqlDbType.NVarChar)); //商品編號
                    ht.Add("@UNITPRICE", new StructureSQLParameter(row["UNITPRICE"], SqlDbType.NVarChar)); //商品編號
                    ht.Add("@SHIP_TYPE", new StructureSQLParameter(row["SHIP_TYPE"], SqlDbType.NVarChar)); //商品編號
                    ht.Add("@IS_ON", new StructureSQLParameter(l_searchData["is_on"], SqlDbType.NVarChar)); //商品編號



                    string Get_Check_Update = "UPDATE GM_SAL_PRODUCT SET  " +
                        "UNITPRICE = @UNITPRICE, " +
                        "IS_ON = @IS_ON, " +
                        "SHIP_TYPE = @SHIP_TYPE " +
                        "WHERE 1=1 AND PRODUCT_ID = @PRODUCT_ID";

                    int Get_CheckUpdate = dbc.DbExecuteNonQuery(Get_Check_Update, ht);


                }


                l_searchData["PRODUCT_AUDIT_RESULT"] = "90";


                return new OkObjectResult(l_searchData);


            }
            return this.doQuOther();


          
        }
        public static object DeserializeInJson(object obj)
        {
            var SerObj = JsonConvert.SerializeObject(obj);
            var DesObj = JsonConvert.DeserializeObject(SerObj);

            return DesObj;
        }
        public class PRODUCT_DATA
        {
            public int PRODUCT_ID { get; set; }
            public string PRODUCT_NAME { get; set; }
            public string PRODUCT_NO { get; set; }
        }
    }
}
