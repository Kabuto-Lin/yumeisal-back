/* 
  程式名稱: 餐廳身分新增
  系統代號: PLAED08
  作    者: 許家銓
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
using System.Security;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Newtonsoft.Json.Linq;
using System.Web.Http.Results;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Configuration;
using Microsoft.Reporting.Map.WebForms.BingMaps;
using static yumeisal.Areas.PLA.Controllers.PLAED08Controller;
using System.IO;
using Microsoft.AspNetCore.Hosting;
using OfficeOpenXml;
using System.Data.Common;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED08Controller : Controller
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
        public class GM_COUNTRY
        {
            public string CITY_ID { get; set; }
            public string COUNTRY_ID { get; set; }
            public string COUNTRY_NAME { get; set; }
            public string ZIP { get; set; }
        }

        public class GM_S_TYPE
        {
            public int SHOP_ID { get; set; }
            public int SHOP_TYPE_ID { get; set; }
            public string TYPE_ID { get; set; }
            public DateTime UPD_DATE { get; set; }
            public string UPD_NO { get; set; }
            public DateTime CRT_DATE { get; set; }
            public string CRT_NO { get; set; }
        }

        public class GM_S_KIND
        {
            public int SHOP_ID { get; set; }
            public int SHOP_KIND_ID { get; set; }
            public string KIND_ID { get; set; }
            public DateTime UPD_DATE { get; set; }
            public string UPD_NO { get; set; }
            public DateTime CRT_DATE { get; set; }
            public string CRT_NO { get; set; }
        }
    }

    public class apiPLAED08Controller : MasterApiController, IApiController.M
    {

        //private readonly IStringLocalizer _stringLocalizer;
        //private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        //private IUrlHelper _urlHelper;

        public apiPLAED08Controller(
            //IStringLocalizerFactory factory,
            IConfiguration config,
            //IActionContextAccessor actionContextAccessor,
            //IUrlHelperFactory urlHelperFactory,
            IWebHostEnvironment webHostEnvironment)
        {
            //this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
            //this._actionContextAccessor = actionContextAccessor;
            this._config = config;
            this._webHostEnvironment = webHostEnvironment;
            //this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
        }

        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Searching += l_Master_Searching;
            Initialing += l_Master_Initialing;
            return doInitResult();
        }
        
        [System.Web.Http.HttpPost]
        public IActionResult Insert([FromBody] DeltaMD a_dr)
        {
            Posting += l_Master_Posting;

            RefreshMasterData += l_Master_RefreshMasterData;
            Initialing += l_Master_Initialing;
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
            Initialing += l_Master_Initialing;
            return doPostResult(enStatus.Edit, a_dr);
        }
        void l_Master_Initialing(object sender, EventArgs e)
        {
            addOpData("S_CORP_NO_TYPE", "select S.CODE_NO as [KEY], S.CODE_TXT as [DESC] from SYSCOMMI S where 1=1 and S.COMM_NO = 'CORP_NO_TYPE' order by S.CODE_NO");
            addOpData("S_IS_ON", "select S.CODE_NO as [KEY], S.CODE_TXT as [DESC] from SYSCOMMI S where 1=1 and S.COMM_NO = 'IS_ON' order by S.CODE_NO DESC");
            addOpData("CITYS", "select C.CITY_NAME as [DESC] from GM_SYS_CITY C ORDER BY C.SORT");
            addOpData("S_TYPES", "select S.CODE_NO as [KEY], S.CODE_TXT as [DESC]  from SYSCOMMI S where 1=1 and S.COMM_NO = 'SHOP_TYPE' order by S.CODE_NO");
            addOpData("S_KINDS", "select S.CODE_NO as [KEY], S.CODE_TXT as [DESC]  from SYSCOMMI S where 1=1 and S.COMM_NO = 'SHOP_KIND' order by S.CODE_NO");
        }
        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@" SELECT " +
                "STUFF((SELECT ',' + S2.CODE_TXT  FROM GM_SAL_SHOP_TYPE ST2" +
                "  LEFT JOIN SYSCOMMI S2 ON S2.CODE_NO = ST2.TYPE_ID AND S2.COMM_NO = 'SHOP_TYPE'" +
                "  WHERE M.SHOP_ID = ST2.SHOP_ID FOR XML PATH('')), 1, 1, '') AS TYPE_C," +
                "  STUFF((SELECT ',' + S3.CODE_TXT FROM GM_SAL_SHOP_KIND SK3" +
                "  LEFT JOIN SYSCOMMI S3 ON S3.CODE_NO = SK3.KIND_ID AND S3.COMM_NO = 'SHOP_KIND'" +
                "  WHERE M.SHOP_ID = SK3.SHOP_ID FOR XML PATH('')),1,1,'') AS KIND_C," +
                "  S.CODE_TXT as IS_ON_CO, S4.CODE_TXT as IS_ON_C, S1.CODE_TXT as CORP_NO_TYPE_C, M.*" +
                "  FROM GM_PUR_SHOP M" +
                "  LEFT JOIN SYSCOMMI S on S.CODE_NO = M.IS_ON_CORP AND S.COMM_NO = 'IS_ON'" +
                "  LEFT JOIN SYSCOMMI S1 on S1.CODE_NO = M.CORP_NO_TYPE AND S1.COMM_NO = 'CORP_NO_TYPE'" +
                "  LEFT JOIN SYSCOMMI S4 on S4.CODE_NO = M.IS_ON AND S4.COMM_NO = 'IS_ON'" +
                "  WHERE 1=1 ORDER BY M.SHOP_ID");
            return new MasterClass()
            {
                tableName = "GM_PUR_SHOP",
                isNoDataFirstLoad = false,
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[1] { "SHOP_ID" },
                keyField_C = new string[1] { "餐廳流水號" },
                notNullField = new string[] { "SHOP_ID", "SHOP_NO", "SHOP_NAME", "CORP_NO_TYPE", "SHOP_CORP_NO", "SHOP_PRINCIPAL", "SHOP_PRINCIPAL_TEL", "SHOP_CONTACT", "SHOP_CONTACT_TEL", "SHOP_MAIL", "SHOP_CITY", "SHOP_COUNTRY", "SHOP_ADDR", "SHOP_TEL", "IS_ON" },
                noEditButInsertField = new string[1] { "SHOP_ID" },
                noEditField = new string[4] { "UPD_NO", "UPD_DATE", "CRT_NO", "CRT_DATE" },
                noCopyField = null,
                searchData = new SearchClass() { SHOP_NO = "", SHOP_NAME = "", IS_ON = "" }
            };
        }

        public class SearchClass : ISearchClass
        {
            public string SHOP_NO { get; set; }

            public string SHOP_NAME { get; set; }

            public string IS_ON { get; set; }

            //檔名
            public string FILE_NAME { get; set; }
        }

        [System.Web.Http.HttpPost]
        public IActionResult Search([FromBody] SearchClass a_Search)
        {
            Searching += l_Master_Searching;
            return doSearchResult(a_Search);
        }

        void l_Master_Searching(object sender, SearchingEventArgs e)
        {
            SearchClass l_Seach = (SearchClass)e.SearchData;
            string l_SQL = "";

            //餐廳編號
            if (!string.IsNullOrEmpty(l_Seach.SHOP_NO))
            {
                l_SQL = l_SQL + " AND (IsNull(M.SHOP_NO,'') like '%'+@SHOP_NO+'%' )";
                e.ht.Add("@SHOP_NO", new StructureSQLParameter(l_Seach.SHOP_NO, SqlDbType.NVarChar));
            }

            //餐廳名稱
            if (!string.IsNullOrEmpty(l_Seach.SHOP_NAME))
            {
                l_SQL = l_SQL + " AND (IsNull(M.SHOP_NAME,'') like '%'+@SHOP_NAME+'%' )";
                e.ht.Add("@SHOP_NAME", new StructureSQLParameter(l_Seach.SHOP_NAME, SqlDbType.NVarChar));
            }

            //是否上架
            if (!string.IsNullOrEmpty(l_Seach.IS_ON))
            {
                l_SQL = l_SQL + " AND (IsNull(M.IS_ON,'') = @IS_ON)";
                e.ht.Add("@IS_ON", new StructureSQLParameter(l_Seach.IS_ON, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            string l_SQL = @" AND SHOP_ID = @SHOP_ID";
            e.ht.Add("@SHOP_ID", new StructureSQLParameter(e.newRow["SHOP_ID"].ToString(), SqlDbType.Int));
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }
        
        //審核功能
        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {
            Dictionary<string, object> l_searchData = a_delta.oldRow;
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();

            if (a_delta.name == "CountryUpdate")
            {
                
                ht.Clear();
                ht.Add("@CITY_NAME", new StructureSQLParameter(l_searchData["SHOP_CITY"], SqlDbType.NVarChar));

                string Get_Country_Name = "SELECT S.* FROM GM_SYS_COUNTRY S WHERE 1=1 AND S.CITY_ID = (SELECT C.CITY_ID FROM GM_SYS_CITY C WHERE 1=1 AND C.CITY_NAME = @CITY_NAME)";
                var Get_CountryName = dbc.FillToList<GM_COUNTRY>(Get_Country_Name, ht);
                l_searchData["SHOP_COUNTRY"] = Get_CountryName;
                return new OkObjectResult(l_searchData);
            }

            if (a_delta.name == "GetCheckedType")
            {
                ht.Clear();
                ht.Add("@SHOP_ID", new StructureSQLParameter(l_searchData["SHOP_ID"], SqlDbType.Int));

                string Get_Checked_Types = "select T.* FROM GM_SAL_SHOP_TYPE T where 1=1 and T.SHOP_ID = @SHOP_ID";
                var Get_CheckedTypes = dbc.FillToList<GM_S_TYPE>(Get_Checked_Types, ht);
                l_searchData["CheckedTypes"] = Get_CheckedTypes;
                return new OkObjectResult(l_searchData);
            }

            if (a_delta.name == "GetCheckedKind")
            {
                ht.Clear();
                ht.Add("@SHOP_ID", new StructureSQLParameter(l_searchData["SHOP_ID"], SqlDbType.Int));

                string Get_Checked_Types = "select K.* FROM GM_SAL_SHOP_KIND K where 1=1 and K.SHOP_ID = @SHOP_ID";
                var Get_CheckedKinds = dbc.FillToList<GM_S_KIND>(Get_Checked_Types, ht);
                l_searchData["CheckedKinds"] = Get_CheckedKinds;
                return new OkObjectResult(l_searchData);
            }

            if (a_delta.name == "typeInsert")
            {
                ht.Clear();
                ht.Add("@SHOP_ID", new StructureSQLParameter(l_searchData["SHOP_ID"], SqlDbType.Int));

                string delete_TypeInsert = "DELETE FROM GM_SAL_SHOP_TYPE WHERE 1=1 AND SHOP_ID = @SHOP_ID";
                int deleteType = dbc.DbExecuteNonQuery(delete_TypeInsert, ht);


                JArray types = (JArray)l_searchData["TYPE"];
                ht.Clear();
                foreach (var type in types)
                {
                    string insert_Type = @"insert into GM_SAL_SHOP_TYPE (
                                SHOP_ID                                
                                ,TYPE_ID
                                ,UPD_DATE
                                ,UPD_NO
                                ,CRT_DATE
                                ,CRT_NO)values(@SHOP_ID, @TYPE_ID, @UPD_DATE, @UPD_NO, @CRT_DATE, @CRT_NO)";

                    ht.Clear();
                    ht.Add("@SHOP_ID", new StructureSQLParameter(l_searchData["SHOP_ID"], SqlDbType.Int));
                    ht.Add("@TYPE_ID", new StructureSQLParameter(type["STYPE_ID"], SqlDbType.NVarChar));
                    ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                    ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.PassNo(Session), SqlDbType.NVarChar));
                    ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                    ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.PassNo(Session), SqlDbType.NVarChar));

                    int insertType = dbc.DbExecuteNonQuery(insert_Type, ht);
                }

                if (a_delta.name == "kindInsert")
                {
                    ht.Clear();
                    ht.Add("@SHOP_ID", new StructureSQLParameter(l_searchData["SHOP_ID"], SqlDbType.Int));

                    string delete_Kind = "DELETE FROM GM_SAL_SHOP_KIND WHERE 1=1 AND SHOP_ID = @SHOP_ID";
                    int deleteKind = dbc.DbExecuteNonQuery(delete_Kind, ht);


                    JArray kinds = (JArray)l_searchData["KIND"];
                    ht.Clear();
                    foreach (var kind in kinds)
                    {
                        string insert_Kind = @"insert into GM_SAL_SHOP_KIND (
                                SHOP_ID                                
                                ,KIND_ID
                                ,UPD_DATE
                                ,UPD_NO
                                ,CRT_DATE
                                ,CRT_NO)values(@SHOP_ID, @KIND_ID, @UPD_DATE, @UPD_NO, @CRT_DATE, @CRT_NO)";

                        ht.Clear();
                        ht.Add("@SHOP_ID", new StructureSQLParameter(l_searchData["SHOP_ID"], SqlDbType.Int));
                        ht.Add("@KIND_ID", new StructureSQLParameter(kind["SKIND_ID"], SqlDbType.NVarChar));
                        ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                        ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.PassNo(Session), SqlDbType.NVarChar));
                        ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                        ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.PassNo(Session), SqlDbType.NVarChar));

                        int insertKind = dbc.DbExecuteNonQuery(insert_Kind, ht);
                    }

                }

                if (a_delta.name == "deleteTypeKind")
                {
                    ht.Clear();
                    ht.Add("@SHOP_ID", new StructureSQLParameter(l_searchData["SHOP_ID"], SqlDbType.Int));

                    string delete_TypeKind = "DELETE FROM GM_SAL_SHOP_TYPE WHERE 1=1 AND SHOP_ID = @SHOP_ID";
                    int deleteTypeKind = dbc.DbExecuteNonQuery(delete_TypeKind, ht);

                    ht.Clear();
                    ht.Add("@SHOP_ID", new StructureSQLParameter(l_searchData["SHOP_ID"], SqlDbType.Int));

                    string delete_Kind = "DELETE FROM GM_SAL_SHOP_KIND WHERE 1=1 AND SHOP_ID = @SHOP_ID";
                    int deleteKind = dbc.DbExecuteNonQuery(delete_Kind, ht);

                }

            }
            return this.doQuOther();
            //return new OkObjectResult(l_searchData);
        }

        #region 自定義
        private void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            DBController dbController = new DBController();
            Hashtable ht = new Hashtable();

            if (e.status == enStatus.Insert)
            {

                ht.Clear();
                ht.Add("@SHOP_NO", new StructureSQLParameter(e.newRow["SHOP_NO"], SqlDbType.NVarChar));

                string strSql_Shop = "SELECT * FROM GM_PUR_SHOP WHERE SHOP_NO = @SHOP_NO";
                string strSql_Vendor = "SELECT * FROM GM_SAL_VENDOR WHERE VENDOR_NO = @SHOP_NO";

                string resultShop = dbController.DbExecuteScalar_Str(strSql_Shop, ht);
                string resultVendor = dbController.DbExecuteScalar_Str(strSql_Vendor, ht);

                if (!string.IsNullOrEmpty(resultVendor) || !string.IsNullOrEmpty(resultShop))
                {
                    e.cancel = true;    //true取消存取
                    e.message = "公司編碼不可以重複"; //回傳錯誤訊息
                    return; //返回
                }

                Hashtable l_ht = new Hashtable(); //創建一個Hashtable
                string sqlInsert = @"  select ident_current('GM_PUR_SHOP') ";
                //取得流水編號
                decimal id = dbController.DbExecuteScalar_Dec(sqlInsert, ht);
                id++;
                e.newRow["SHOP_ID_TMP"] = id.ToString();
            }
            else if (e.status == enStatus.Edit)
            {

                if (e.oldRow["SHOP_NO"] != null)
                {
                    if (e.newRow["SHOP_NO"].ToString() != e.oldRow["SHOP_NO"].ToString())
                    {
                        ht.Clear();
                        ht.Add("@SHOP_NO", new StructureSQLParameter(e.newRow["SHOP_NO"], SqlDbType.NVarChar));

                        string strSql_Shop = "SELECT * FROM GM_PUR_SHOP WHERE SHOP_NO = @SHOP_NO";
                        string strSql_Vendor = "SELECT * FROM GM_SAL_VENDOR WHERE VENDOR_NO = @SHOP_NO";

                        string resultShop = dbController.DbExecuteScalar_Str(strSql_Shop, ht);
                        string resultVendor = dbController.DbExecuteScalar_Str(strSql_Vendor, ht);

                        if (!string.IsNullOrEmpty(resultVendor) || !string.IsNullOrEmpty(resultShop))
                        {
                            e.cancel = true;    //true取消存取
                            e.message = "公司編碼不可以重複"; //回傳錯誤訊息
                            return; //返回
                        }
                    }
                }
                else if (e.oldRow["SHOP_NO"] == null)
                {
                    ht.Clear();
                    ht.Add("@SHOP_NO", new StructureSQLParameter(e.newRow["SHOP_NO"], SqlDbType.NVarChar));
                    ht.Add("@SHOP_ID", new StructureSQLParameter(e.newRow["SHOP_ID"], SqlDbType.NVarChar));

                    string strSql_Shop = "SELECT * FROM GM_PUR_SHOP WHERE SHOP_NO = @SHOP_NO";
                    string strSql_Vendor = "SELECT * FROM GM_SAL_VENDOR WHERE VENDOR_NO = @SHOP_NO";

                    string resultShop = dbController.DbExecuteScalar_Str(strSql_Shop, ht);
                    string resultVendor = dbController.DbExecuteScalar_Str(strSql_Vendor, ht);

                    if (!string.IsNullOrEmpty(resultVendor) || !string.IsNullOrEmpty(resultShop))
                    {
                        e.cancel = true;    //true取消存取
                        e.message = "公司編碼不可以重複"; //回傳錯誤訊息
                        return; //返回
                    }

                }


            }
            else if (e.status == enStatus.Delete)
            {
                Hashtable l_ht = new Hashtable(); //創建一個Hashtable
                string sql_delete_detail = @" DELETE FROM GM_PUR_SHOP WHERE SHOP_ID = @SHOP_ID ";
                l_ht.Clear();
                l_ht.Add("@SHOP_ID", new StructureSQLParameter(e.oldRow["SHOP_ID"], SqlDbType.NVarChar));
                decimal DelResult = dbController.DbExecuteNonQuery(sql_delete_detail, l_ht, e.dbConnection, e.dbTransaction); //回傳影響筆數
            }
        }
        #endregion

        #region 自定義_檔案上傳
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

            if (e.newRow != null)
            {
                JArray Imgs = JArray.FromObject(e.newRow["ImgData"]);
                JArray Docs = JArray.FromObject(e.newRow["FileDate"]);

                #region 新增
                if (e.status == enStatus.Insert)
                {
                    if (Imgs.Count() != 0 || Docs.Count() != 0)
                    {
                        path += e.newRow["SHOP_ID_TMP"].ToString();/*創建PKey資料夾*/

                        if (!Directory.Exists(path))
                        {
                            Directory.CreateDirectory(path);

                            foreach (var img in Imgs)
                            {
                                if (img != null)
                                {
                                    var newName = "PIC_SHOP_" + img["NAME"].ToString();/*定義檔案名稱*/
                                    System.IO.File.Move(FileOldpath + img["TMP"], path + @"\" + newName);
                                }
                            }

                            foreach (var doc in Docs)
                            {
                                if (doc != null)
                                {
                                    var newName = "DOC_SHOP_AUDIT_" + doc["NAME"].ToString();/*定義檔案名稱*/
                                    System.IO.File.Move(FileOldpath + doc["TMP"], path + @"\" + newName);
                                }
                            }
                        }
                        ////////
                        else
                        {
                            string[] files = Directory.GetFiles(path);
                            foreach (string file in files)
                            {
                                System.IO.File.Delete(file);
                            }
                            if (e.newRow["TMP"] != null)
                            {
                                var newName = e.newRow["SHOP_ID"].ToString() + "_" + e.newRow["Fname"].ToString();/*定義檔案名稱*/
                                System.IO.File.Move(FileOldpath + e.newRow["TMP"], path + @"\" + newName);
                            }

                        }
                    }





                }
                #endregion

                #region 編輯
                else if (e.status == enStatus.Edit)
                {
                    if (e.newRow != null)
                    {
                        path += e.newRow["SHOP_ID"].ToString();/*創建PKey資料夾*/
                    }
                    else
                    {
                        path += e.newRow["SHOP_ID"].ToString();/*創建PKey資料夾*/
                    }
                    if (Directory.Exists(path))
                    {
                        foreach (var img in Imgs)
                        {
                            if (img != null)
                            {
                                if (img["TMP"] != null)
                                {
                                    if (System.IO.File.Exists(FileOldpath + img["TMP"]))
                                    {
                                        if (img["OldName"] != null)
                                        {
                                            if (img["OldName"].ToString() != img["NAME"].ToString())
                                            {
                                                if (System.IO.File.Exists(path + @"\" + img["OldName"].ToString()))
                                                {
                                                    System.IO.File.Delete(path + @"\" + img["OldName"].ToString());

                                                }
                                            }
                                        }
                                        if (img["TMP"] != null)
                                        {
                                            var newName = "PIC_SHOP_" + img["NAME"].ToString();
                                            System.IO.File.Move(FileOldpath + img["TMP"], path + @"\" + newName);
                                            System.IO.File.Delete(FileOldpath + img["TMP"]);
                                            img["TMP"] = null;
                                        }
                                    }
                                }
                            }
                        }

                        foreach (var doc in Docs)
                        {
                            if (doc != null)
                            {
                                if (doc["TMP"] != null)
                                {
                                    if (System.IO.File.Exists(FileOldpath + doc["TMP"]))
                                    {
                                        if (doc["OldName"] != null)
                                        {
                                            if (doc["OldName"].ToString() != doc["NAME"].ToString())
                                            {
                                                if (System.IO.File.Exists(path + @"\" + doc["OldName"].ToString()))
                                                {
                                                    System.IO.File.Delete(path + @"\" + doc["OldName"].ToString());

                                                }
                                            }
                                        }
                                        if (doc["TMP"] != null)
                                        {
                                            var newName = "DOC_SHOP_AUDIT_" + doc["NAME"].ToString();
                                            System.IO.File.Move(FileOldpath + doc["TMP"], path + @"\" + newName);
                                            System.IO.File.Delete(FileOldpath + doc["TMP"]);
                                            doc["TMP"] = null;
                                        }
                                    }
                                }
                            }
                        }

                    }
                    else
                    {
                        Directory.CreateDirectory(path);

                        foreach (var img in Imgs)
                        {
                            if (img != null)
                            {
                                if (img["TMP"] != null)
                                {
                                    var newName = "PIC_SHOP_" + img["NAME"].ToString();
                                    System.IO.File.Move(FileOldpath + img["TMP"], path + @"\" + newName);
                                    System.IO.File.Delete(FileOldpath + img["TMP"]);
                                    img["TMP"] = null;
                                }
                            }
                        }

                        foreach (var doc in Docs)
                        {
                            if (doc != null)
                            {
                                if (doc["TMP"] != null)
                                {
                                    var newName = "DOC_SHOP_AUDIT_" + doc["NAME"].ToString();
                                    System.IO.File.Move(FileOldpath + doc["TMP"], path + @"\" + newName);
                                    System.IO.File.Delete(FileOldpath + doc["TMP"]);
                                    doc["TMP"] = null;
                                }
                            }
                        }


                    }
                }
                #endregion
            }

            #region 刪除
            if (e.status == enStatus.Delete)
            {
                if (e.oldRow != null)
                {
                    path += e.oldRow["SHOP_ID"].ToString();/*創建PKey資料夾*/
                }
                else
                {
                    path += e.oldRow["SHOP_ID"].ToString();/*創建PKey資料夾*/
                }

                if (Directory.Exists(path))
                {
                    string[] files = Directory.GetFiles(path);
                    foreach (string file in files)
                    {
                        System.IO.File.Delete(file);
                    }
                    Directory.Delete(path);
                }



            }
            #endregion

        }
        #endregion

        //匯入Excel
        [System.Web.Http.HttpPost]
        public IActionResult ImpMasterXls(SearchClass a_Search)
        {
            DBController l_dbc = new DBController("UseDB");
            DataSet ds = new DataSet();
            Hashtable l_ht = new Hashtable();
            Hashtable l_ht_1 = new Hashtable();
            StringBuilder l_SQL = new StringBuilder();
            StringBuilder exist_result = new StringBuilder();

            MasterClass l_Master = this.getMaster(null);
            String l_Filename = a_Search.FILE_NAME;
            bool l_Succ = false; string l_Msg = "";
            string exist_Msg = "";
            List<Dictionary<string, object>> a_dic = new List<Dictionary<string, object>>();
            Dictionary<string, object> l_dic = new Dictionary<string, object>();

            //批次存檔用
            List<DeltaRow> listDetail = new List<DeltaRow>();
            string contentRootPath = _webHostEnvironment.ContentRootPath;
            string l_root = Path.Combine(contentRootPath, "zTmpUp");

            string l_data_na = '\\' + l_Filename;
            string l_userid = "";
            string ErrMsg = "";//紀錄錯誤訊息

            //string user_b_dept = ShareModel.GET_USER_BDEPT(udp_no);
            l_userid = UserInfo.PassNo(Session);



            using (FileStream fs = new FileStream(l_root + l_data_na, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                //成功開啟excel
                //載入Excel檔案
                using (ExcelPackage ep = new ExcelPackage(fs))
                {
                    ExcelWorksheet sheet = ep.Workbook.Worksheets[1];//取得Sheet1
                    int startRowNumber = sheet.Dimension.Start.Row;//起始列編號，從1算起
                    int endRowNumber = sheet.Dimension.End.Row;//結束列編號，從1算起
                    int startColumn = sheet.Dimension.Start.Column;//開始欄編號，從1算起
                    int endColumn = sheet.Dimension.End.Column;//結束欄編號，從1算起
                    startRowNumber = 1;//第一列標題 

                    #region 欄位初始化定義
                    string col_na = "";
                    int invnchk_SHOP_NAME = -1;//餐廳名稱
                    int invnchk_SHOP_NO = -1;//公司編號
                    int invnchk_CORP_NO_TYPE = -1;//編號類別
                    int invnchk_SHOP_CORP_NO = -1;//統編/稅編
                    int invnchk_SHOP_PRINCIPAL = -1;//負責人
                    int invnchk_SHOP_PRINCIPAL_TEL = -1;//負責人電話
                    int invnchk_SHOP_CONTACT = -1;//聯絡人
                    int invnchk_SHOP_CONTACT_TEL = -1;//聯絡人電話
                    int invnchk_SHOP_MAIL = -1;//聯絡人Email
                    int invnchk_SHOP_CITY = -1;//營業縣市
                    int invnchk_SHOP_COUNTRY = -1;//營業地址
                    int invnchk_SHOP_ADDR = -1;//詳細地址
                    int invnchk_SHOP_TEL = -1;//營業電話
                    int invnchk_IS_ON = -1;//是否上架


                    #region  判斷標題欄位位置

                    for (int i = 1; i >= startColumn && i <= endColumn; i++)
                    {
                        col_na = (sheet.Cells[1, i].Value).ToString();

                        switch (col_na)
                        {
                            case "餐廳名稱":
                                invnchk_SHOP_NAME = i;
                                break;
                            case "公司編號":
                                invnchk_SHOP_NO = i;
                                break;
                            case "編號類別":
                                invnchk_CORP_NO_TYPE = i;
                                break;
                            case "統一編號/稅籍編號":
                                invnchk_SHOP_CORP_NO = i;
                                break;
                            case "負責人":
                                invnchk_SHOP_PRINCIPAL = i;
                                break;
                            case "負責人手機":
                                invnchk_SHOP_PRINCIPAL_TEL = i;
                                break;
                            case "聯絡人":
                                invnchk_SHOP_CONTACT = i;
                                break;
                            case "聯絡人手機":
                                invnchk_SHOP_CONTACT_TEL = i;
                                break;
                            case "聯絡人Email":
                                invnchk_SHOP_MAIL = i;
                                break;
                            case "營業縣市":
                                invnchk_SHOP_CITY = i;
                                break;
                            case "營業地區":
                                invnchk_SHOP_COUNTRY = i;
                                break;
                            case "詳細地址":
                                invnchk_SHOP_ADDR = i;
                                break;
                            case "營業電話":
                                invnchk_SHOP_TEL = i;
                                break;
                            case "是否上架":
                                invnchk_IS_ON = i;
                                break;
                            default:
                                break;
                        }
                    }
                    #endregion //判斷欄位end

                    string cellValue_SHOP_NAME = "";//餐廳名稱
                    string cellValue_SHOP_NO = "";//公司編號
                    string cellValue_CORP_NO_TYPE = "";//編號類別  
                    string cellValue_SHOP_CORP_NO = "";//統編/稅編
                    string cellValue_SHOP_PRINCIPAL = "";//負責人
                    string cellValue_SHOP_PRINCIPAL_TEL = "";//負責人電話
                    string cellValue_SHOP_CONTACT = "";//聯絡人
                    string cellValue_SHOP_CONTACT_TEL = "";//聯絡人電話
                    string cellValue_SHOP_MAIL = "";//聯絡人Email
                    string cellValue_SHOP_CITY = "";//營業縣市
                    string cellValue_SHOP_COUNTRY = "";//營業地區
                    string cellValue_SHOP_ADDR = "";//詳細地址
                    string cellValue_SHOP_TEL = "";//營業電話
                    string cellValue_IS_ON = "";//營業電話

                    #endregion

                    for (int currentRow = 2; currentRow <= endRowNumber; currentRow++)
                    {
                        ExcelRange range = sheet.Cells[currentRow, startColumn, currentRow, endColumn];//抓出目前的Excel列
                        if (range.Any(c => !string.IsNullOrEmpty(c.Text)) == false)//這是一個完全空白列(使用者用Delete鍵刪除動作)
                        {
                            continue;//略過此列
                        }
                        //取得欄位資料

                        #region null判斷及空白清除                        

                        if (invnchk_SHOP_NAME != -1)//餐廳名稱
                        {
                            cellValue_SHOP_NAME = sheet.Cells[currentRow, invnchk_SHOP_NAME] == null ? "" : sheet.Cells[currentRow, invnchk_SHOP_NAME].Text;
                            cellValue_SHOP_NAME = cellValue_SHOP_NAME.Trim(); // 清除左右空白 
                        }
                        if (invnchk_SHOP_NO != -1)//公司編號
                        {
                            cellValue_SHOP_NO = sheet.Cells[currentRow, invnchk_SHOP_NO] == null ? "" : sheet.Cells[currentRow, invnchk_SHOP_NO].Text;
                            cellValue_SHOP_NO = cellValue_SHOP_NO.Trim(); // 清除左右空白 
                        }
                        if (invnchk_CORP_NO_TYPE != -1)//編號類別
                        {
                            cellValue_CORP_NO_TYPE = sheet.Cells[currentRow, invnchk_CORP_NO_TYPE] == null ? "" : sheet.Cells[currentRow, invnchk_CORP_NO_TYPE].Text;
                            cellValue_CORP_NO_TYPE = cellValue_CORP_NO_TYPE.Trim();
                        }

                        if (invnchk_SHOP_CORP_NO != -1)//統編/稅編
                        {
                            cellValue_SHOP_CORP_NO = sheet.Cells[currentRow, invnchk_SHOP_CORP_NO] == null ? "" : sheet.Cells[currentRow, invnchk_SHOP_CORP_NO].Text;
                            cellValue_SHOP_CORP_NO = cellValue_SHOP_CORP_NO.Trim(); // 清除左右空白 
                        }
                        if (invnchk_SHOP_PRINCIPAL != -1)//負責人
                        {
                            cellValue_SHOP_PRINCIPAL = sheet.Cells[currentRow, invnchk_SHOP_PRINCIPAL] == null ? "" : sheet.Cells[currentRow, invnchk_SHOP_PRINCIPAL].Text;
                            cellValue_SHOP_PRINCIPAL = cellValue_SHOP_PRINCIPAL.Trim(); // 清除左右空白 
                        }
                        if (invnchk_SHOP_PRINCIPAL_TEL != -1)//負責人電話
                        {
                            cellValue_SHOP_PRINCIPAL_TEL = sheet.Cells[currentRow, invnchk_SHOP_PRINCIPAL_TEL] == null ? "" : sheet.Cells[currentRow, invnchk_SHOP_PRINCIPAL_TEL].Text;
                            cellValue_SHOP_PRINCIPAL_TEL = cellValue_SHOP_PRINCIPAL_TEL.Trim(); // 清除左右空白 
                        }
                        if (invnchk_SHOP_CONTACT != -1)//聯絡人
                        {
                            cellValue_SHOP_CONTACT = sheet.Cells[currentRow, invnchk_SHOP_CONTACT] == null ? "" : sheet.Cells[currentRow, invnchk_SHOP_CONTACT].Text;
                            cellValue_SHOP_CONTACT = cellValue_SHOP_CONTACT.Trim(); // 清除左右空白 
                        }
                        if (invnchk_SHOP_CONTACT_TEL != -1)//聯絡人電話
                        {
                            cellValue_SHOP_CONTACT_TEL = sheet.Cells[currentRow, invnchk_SHOP_CONTACT_TEL] == null ? "" : sheet.Cells[currentRow, invnchk_SHOP_CONTACT_TEL].Text;
                            cellValue_SHOP_CONTACT_TEL = cellValue_SHOP_CONTACT_TEL.Trim(); // 清除左右空白 
                        }
                        if (invnchk_SHOP_MAIL != -1)//聯絡人Email
                        {
                            cellValue_SHOP_MAIL = sheet.Cells[currentRow, invnchk_SHOP_MAIL] == null ? "" : sheet.Cells[currentRow, invnchk_SHOP_MAIL].Text;
                            cellValue_SHOP_MAIL = cellValue_SHOP_MAIL.Trim(); // 清除左右空白 
                        }
                        if (invnchk_SHOP_CITY != -1)//營業縣市
                        {
                            cellValue_SHOP_CITY = sheet.Cells[currentRow, invnchk_SHOP_CITY] == null ? "" : sheet.Cells[currentRow, invnchk_SHOP_CITY].Text;
                            cellValue_SHOP_CITY = cellValue_SHOP_CITY.Trim(); // 清除左右空白 
                        }
                        if (invnchk_SHOP_COUNTRY != -1)//營業地區
                        {
                            cellValue_SHOP_COUNTRY = sheet.Cells[currentRow, invnchk_SHOP_COUNTRY] == null ? "" : sheet.Cells[currentRow, invnchk_SHOP_COUNTRY].Text;
                            cellValue_SHOP_COUNTRY = cellValue_SHOP_COUNTRY.Trim(); // 清除左右空白 
                        }
                        if (invnchk_SHOP_ADDR != -1)//詳細地址
                        {
                            cellValue_SHOP_ADDR = sheet.Cells[currentRow, invnchk_SHOP_ADDR] == null ? "" : sheet.Cells[currentRow, invnchk_SHOP_ADDR].Text;
                            cellValue_SHOP_ADDR = cellValue_SHOP_ADDR.Trim(); // 清除左右空白 
                        }
                        if (invnchk_SHOP_TEL != -1)//營業電話
                        {
                            cellValue_SHOP_TEL = sheet.Cells[currentRow, invnchk_SHOP_TEL] == null ? "" : sheet.Cells[currentRow, invnchk_SHOP_TEL].Text;
                            cellValue_SHOP_TEL = cellValue_SHOP_TEL.Trim(); // 清除左右空白 
                        }
                        if (invnchk_IS_ON != -1)//營業電話
                        {
                            cellValue_IS_ON = sheet.Cells[currentRow, invnchk_IS_ON] == null ? "" : sheet.Cells[currentRow, invnchk_IS_ON].Text;
                            cellValue_IS_ON = cellValue_IS_ON.Trim(); // 清除左右空白 
                        }
                        #endregion

                        #region 欄位驗證
                        //餐廳名稱
                        if (cellValue_SHOP_NAME == "")
                        {
                            ErrMsg += "列號" + currentRow + "[餐廳名稱]不可空白 <br>";
                        }

                        //公司編號
                        if (cellValue_SHOP_NO == "")
                        {
                            ErrMsg += "列號" + currentRow + "[公司編號]不可空白 <br>";
                        }
                        else if (cellValue_SHOP_NO.Length > 10)
                        {
                            ErrMsg += "列號" + currentRow + "[公司編號]不可超過10字元 <br>";

                        }

                        //編號類別  
                        if (cellValue_CORP_NO_TYPE == "")
                        {
                            ErrMsg += "列號" + currentRow + "[編號類別]不可空白 <br>";
                        }

                        //統編/稅編 
                        if (cellValue_SHOP_CORP_NO == "")
                        {
                            ErrMsg += "列號" + currentRow + "[統編/稅編]不可空白 <br>";
                        }
                        else if (cellValue_SHOP_CORP_NO.Length > 10)
                        {
                            ErrMsg += "列號" + currentRow + "[統編/稅編]不可超過10字元 <br>";
                        }

                        //負責人
                        if (cellValue_SHOP_PRINCIPAL == "")
                        {
                            ErrMsg += "列號" + currentRow + "[負責人]不可空白 <br>";
                        }

                        //負責人手機
                        if (cellValue_SHOP_PRINCIPAL_TEL == "")
                        {
                            ErrMsg += "列號" + currentRow + "[負責人手機]不可空白 <br>";
                        }
                        //聯絡人
                        if (cellValue_SHOP_CONTACT == "")
                        {
                            ErrMsg += "列號" + currentRow + "[聯絡人]不可空白 <br>";
                        }
                        //聯絡人手機
                        if (cellValue_SHOP_CONTACT_TEL == "")
                        {
                            ErrMsg += "列號" + currentRow + "[聯絡人手機]不可空白 <br>";
                        }
                        //聯絡人Email
                        if (cellValue_SHOP_MAIL == "")
                        {
                            ErrMsg += "列號" + currentRow + "[聯絡人Email]不可空白 <br>";
                        }
                        //營業縣市
                        if (cellValue_SHOP_CITY == "")
                        {
                            ErrMsg += "列號" + currentRow + "[營業縣市]不可空白 <br>";
                        }
                        //營業地區
                        if (cellValue_SHOP_COUNTRY == "")
                        {
                            ErrMsg += "列號" + currentRow + "[營業地區]不可空白 <br>";
                        }
                        //詳細地址
                        if (cellValue_SHOP_ADDR == "")
                        {
                            ErrMsg += "列號" + currentRow + "[詳細地址]不可空白 <br>";
                        }
                        //營業電話
                        if (cellValue_SHOP_TEL == "")
                        {
                            ErrMsg += "列號" + currentRow + "[營業電話]不可空白 <br>";
                        }
                        //是否上架
                        if (cellValue_IS_ON == "")
                        {
                            ErrMsg += "列號" + currentRow + "[是否上架]不可空白 <br>";
                        }

                        #endregion

                        #region 存檔用 欄位

                        DeltaRow temp_md = new DeltaRow();
                        temp_md.newRow = new Dictionary<string, object>();

                        temp_md.newRow.Add("SHOP_NAME", cellValue_SHOP_NAME);//餐廳名稱
                        temp_md.newRow.Add("SHOP_NO", cellValue_SHOP_NO);//公司編號
                        temp_md.newRow.Add("CORP_NO_TYPE", cellValue_CORP_NO_TYPE);//編號類別  
                        temp_md.newRow.Add("SHOP_CORP_NO", cellValue_SHOP_CORP_NO);//統編/稅編
                        temp_md.newRow.Add("SHOP_PRINCIPAL", cellValue_SHOP_PRINCIPAL);//負責人  
                        temp_md.newRow.Add("SHOP_PRINCIPAL_TEL", cellValue_SHOP_PRINCIPAL_TEL);//負責人電話
                        temp_md.newRow.Add("SHOP_CONTACT", cellValue_SHOP_CONTACT);//聯絡人
                        temp_md.newRow.Add("SHOP_CONTACT_TEL", cellValue_SHOP_CONTACT_TEL);//聯絡人電話
                        temp_md.newRow.Add("SHOP_MAIL", cellValue_SHOP_MAIL);//聯絡人Email
                        temp_md.newRow.Add("SHOP_CITY", cellValue_SHOP_CITY);//營業縣市
                        temp_md.newRow.Add("SHOP_COUNTRY", cellValue_SHOP_COUNTRY);//營業地區
                        temp_md.newRow.Add("SHOP_ADDR", cellValue_SHOP_ADDR);//詳細地址
                        temp_md.newRow.Add("SHOP_TEL", cellValue_SHOP_TEL);//營業電話
                        temp_md.newRow.Add("IS_ON", cellValue_IS_ON);//是否上架

                        listDetail.Add(temp_md);

                        #endregion


                        l_Succ = (ErrMsg != "") ? false : true;
                    }
                    // end for                    
                }
                if (ErrMsg == "")
                {

                    using (DbConnection conn = l_dbc.NewConnection())
                    {
                        //建立連線
                        DbTransaction trans;
                        //建立交易序
                        if (l_dbc.dataBaseType == DBController.DataBaseType.SQLServer)
                            trans = conn.BeginTransaction(IsolationLevel.ReadUncommitted);
                        else
                            trans = conn.BeginTransaction();
                        try
                        {
                            List<Hashtable> batchHt = new List<Hashtable>();
                            List<string> batchSQL = new List<string>();


                            #region 新增主檔(BWORKR)
                            //檢查主檔是否存在
                            for (int i = 0; i < listDetail.Count; i++)
                            {
                                Dictionary<string, object> detailRow = listDetail[i].newRow;

                                string existSHOP = @"IF EXISTS( SELECT S.SHOP_NO AS RESULT FROM GM_PUR_SHOP S WHERE S.SHOP_NO = {0} UNION ALL SELECT V.VENDOR_NO AS RESULT FROM GM_SAL_VENDOR V WHERE V.VENDOR_NO = {0})SELECT S.SHOP_NO AS RESULT FROM GM_PUR_SHOP S WHERE S.SHOP_NO = {0} UNION ALL SELECT V.VENDOR_NO AS RESULT FROM GM_SAL_VENDOR V WHERE V.VENDOR_NO = {0}";

                                string S_NO = "@S_NO_" + i;

                                l_SQL.AppendLine(string.Format(existSHOP, S_NO));
                                l_ht.Add(S_NO, new StructureSQLParameter(detailRow["SHOP_NO"], SqlDbType.NVarChar));

                            }


                            //避免參數過多造成例外錯誤發生
                            if (l_ht.Count > 1800)
                            {
                                //加入批次執行List
                                batchHt.Add(new Hashtable(l_ht));
                                batchSQL.Add(l_SQL.ToString());
                                //清空此階段的Hashtable與StringBuilder
                                l_ht.Clear();
                                l_SQL.Clear();
                            }

                            //結束新增主檔的參數設定
                            if (l_ht.Count > 0)
                            {
                                batchHt.Add(new Hashtable(l_ht));
                                batchSQL.Add(l_SQL.ToString());
                                l_ht.Clear();
                                l_SQL.Clear();
                            }
                            #endregion

                            //------批次執行List SQL------

                            string message = "";
                            string exist = "";
                            int length = l_SQL.Length;
                            try
                            {
                                for (var i = 0; i < batchSQL.Count; i++)
                                {
                                    exist = l_dbc.DbExecuteScalar_Str(batchSQL[i], batchHt[i], conn, trans);

                                    if (!string.IsNullOrEmpty(exist))
                                    {
                                        exist_result.AppendLine("公司編號" + exist + "已存在");
                                    }
                                }
                                trans.Commit();
                            }
                            catch (Exception ex)
                            {
                                trans.Rollback();
                                message = ex.ToString();
                            }
                            finally
                            {
                                trans.Dispose();

                            }
                            if (message != "" || exist_result != null)
                            {
                                //順應匯入相關return調整訊息
                                l_Msg = message;
                                exist_Msg = exist_result.ToString();
                                l_Succ = (l_Msg != "" || exist_Msg != "") ? false : true;
                            }



                            if (l_Msg == "" && exist_Msg == "")
                            {
                                //建立交易序
                                if (l_dbc.dataBaseType == DBController.DataBaseType.SQLServer)
                                    trans = conn.BeginTransaction(IsolationLevel.ReadUncommitted);
                                else
                                    trans = conn.BeginTransaction();
                                #region 新增主檔(BWORKR)
                                //檢查主檔是否存在
                                for (int i = 0; i < listDetail.Count; i++)
                                {
                                    Dictionary<string, object> detailRow = listDetail[i].newRow;

                                    if (detailRow["CORP_NO_TYPE"].ToString() == "統一編號")
                                    {
                                        detailRow["CORP_NO_TYPE"] = 1;
                                    }
                                    else if (detailRow["CORP_NO_TYPE"].ToString() == "稅籍編號")
                                    {
                                        detailRow["CORP_NO_TYPE"] = 2;
                                    }

                                    if (detailRow["IS_ON"].ToString() == "是")
                                    {
                                        detailRow["IS_ON"] = 1;
                                    }
                                    else if (detailRow["IS_ON"].ToString() == "否")
                                    {
                                        detailRow["IS_ON"] = 0;
                                    }

                                    string BWORKR = @"INSERT INTO GM_PUR_SHOP (SHOP_NAME, SHOP_NO, CORP_NO_TYPE, SHOP_CORP_NO, SHOP_PRINCIPAL, SHOP_PRINCIPAL_TEL, SHOP_CONTACT, SHOP_CONTACT_TEL, SHOP_MAIL, SHOP_CITY, SHOP_COUNTRY, SHOP_ADDR, SHOP_TEL, IS_ON, SHOP_AUDIT, SHOP_AUDIT_DATE, UPD_DATE, UPD_NO, CRT_DATE, CRT_NO) VALUES({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8}, {9}, {10}, {11}, {12}, {13}, {14}, {15}, {16},{17},{18},{19})";

                                    string SHOP_NAME = "@SHOP_NAME_" + i; //姓名 1
                                    string SHOP_NO = "@SHOP_NO_" + i; //顯示名稱 2
                                    string CORP_NO_TYPE = "@CORP_NO_TYPE_" + i; //狀態 3
                                    string SHOP_CORP_NO = "@SHOP_CORP_NO_" + i; //生日 4
                                    string SHOP_PRINCIPAL = "@SHOP_PRINCIPAL_" + i; //地址 5
                                    string SHOP_PRINCIPAL_TEL = "@SHOP_PRINCIPAL_TEL_" + i; //手機 6
                                    string SHOP_CONTACT = "@SHOP_CONTACT_" + i; //電話 7
                                    string SHOP_CONTACT_TEL = "@SHOP_CONTACT_TEL_" + i; //E-Mail 8
                                    string SHOP_MAIL = "@SHOP_MAIL_" + i; //Line使用者ID 7
                                    string SHOP_CITY = "@SHOP_CITY_" + i; //Line使用者註冊時間 8
                                    string SHOP_COUNTRY = "@SHOP_COUNTRY_" + i; //備註 8                               
                                    string SHOP_ADDR = "@SHOP_ADDR" + i; //更新者 9
                                    string SHOP_TEL = "@SHOP_TEL" + i; //更新時間 10   
                                    string IS_ON = "@IS_ON" + i;
                                    string SHOP_AUDIT = "@SHOP_AUDIT" + i;
                                    string SHOP_AUDIT_DATE = "@SHOP_AUDIT_DATE" + i;
                                    string UPD_DATE = "@UPD_DATE" + i; //更新者 9
                                    string UPD_NO = "@UPD_NO" + i; //更新時間 10  
                                    string CRT_DATE = "@CRT_DATE" + i; //更新者 9
                                    string CRT_NO = "@CRT_NO" + i; //更新時間 10  

                                    //將參數名稱帶入SQL中
                                    l_SQL.AppendLine(string.Format(BWORKR, SHOP_NAME, SHOP_NO, CORP_NO_TYPE, SHOP_CORP_NO, SHOP_PRINCIPAL, SHOP_PRINCIPAL_TEL, SHOP_CONTACT, SHOP_CONTACT_TEL, SHOP_MAIL, SHOP_CITY, SHOP_COUNTRY, SHOP_ADDR, SHOP_TEL, IS_ON, SHOP_AUDIT, SHOP_AUDIT_DATE, UPD_DATE, UPD_NO, CRT_DATE, CRT_NO));
                                    l_ht.Add(SHOP_NAME, new StructureSQLParameter(detailRow["SHOP_NAME"], SqlDbType.NVarChar));
                                    l_ht.Add(SHOP_NO, new StructureSQLParameter(detailRow["SHOP_NO"], SqlDbType.NVarChar));
                                    l_ht.Add(CORP_NO_TYPE, new StructureSQLParameter(detailRow["CORP_NO_TYPE"], SqlDbType.NVarChar));
                                    l_ht.Add(SHOP_CORP_NO, new StructureSQLParameter(detailRow["SHOP_CORP_NO"], SqlDbType.NVarChar));
                                    l_ht.Add(SHOP_PRINCIPAL, new StructureSQLParameter(detailRow["SHOP_PRINCIPAL"], SqlDbType.NVarChar));
                                    l_ht.Add(SHOP_PRINCIPAL_TEL, new StructureSQLParameter(detailRow["SHOP_PRINCIPAL_TEL"], SqlDbType.NVarChar));
                                    l_ht.Add(SHOP_CONTACT, new StructureSQLParameter(detailRow["SHOP_CONTACT"], SqlDbType.NVarChar));
                                    l_ht.Add(SHOP_CONTACT_TEL, new StructureSQLParameter(detailRow["SHOP_CONTACT_TEL"], SqlDbType.NVarChar));
                                    l_ht.Add(SHOP_MAIL, new StructureSQLParameter(detailRow["SHOP_MAIL"], SqlDbType.NVarChar));
                                    l_ht.Add(SHOP_CITY, new StructureSQLParameter(detailRow["SHOP_CITY"], SqlDbType.NVarChar));
                                    l_ht.Add(SHOP_COUNTRY, new StructureSQLParameter(detailRow["SHOP_COUNTRY"], SqlDbType.NVarChar));
                                    l_ht.Add(SHOP_ADDR, new StructureSQLParameter(detailRow["SHOP_ADDR"], SqlDbType.NVarChar));
                                    l_ht.Add(SHOP_TEL, new StructureSQLParameter(detailRow["SHOP_TEL"], SqlDbType.NVarChar));
                                    l_ht.Add(IS_ON, new StructureSQLParameter(detailRow["IS_ON"], SqlDbType.NVarChar));
                                    l_ht.Add(SHOP_AUDIT, new StructureSQLParameter("90", SqlDbType.NVarChar));
                                    l_ht.Add(SHOP_AUDIT_DATE, new StructureSQLParameter(DateTime.Now, SqlDbType.DateTime));

                                    l_ht.Add(UPD_DATE, new StructureSQLParameter(DateTime.Now, SqlDbType.DateTime));
                                    l_ht.Add(UPD_NO, new StructureSQLParameter(UserInfo.PassNo(Session), SqlDbType.NVarChar));
                                    l_ht.Add(CRT_DATE, new StructureSQLParameter(DateTime.Now, SqlDbType.DateTime));
                                    l_ht.Add(CRT_NO, new StructureSQLParameter(UserInfo.PassNo(Session), SqlDbType.NVarChar));

                                }


                                //避免參數過多造成例外錯誤發生
                                if (l_ht.Count > 1800)
                                {
                                    //加入批次執行List
                                    batchHt.Add(new Hashtable(l_ht));
                                    batchSQL.Add(l_SQL.ToString());
                                    //清空此階段的Hashtable與StringBuilder
                                    l_ht.Clear();
                                    l_SQL.Clear();
                                }

                                //結束新增主檔的參數設定
                                if (l_ht.Count > 0)
                                {
                                    batchHt.Add(new Hashtable(l_ht));
                                    batchSQL.Add(l_SQL.ToString());
                                    l_ht.Clear();
                                    l_SQL.Clear();
                                }
                                #endregion

                                #region 執行批次
                                //------批次執行List SQL------

                                message = "";
                                int cnt = 0;
                                length = l_SQL.Length;
                                try
                                {
                                    for (var i = 0; i < batchSQL.Count; i++)
                                    {
                                        cnt = l_dbc.DbExecuteNonQuery(batchSQL[i], batchHt[i], conn, trans);
                                    }
                                    trans.Commit();
                                }
                                catch (Exception ex)
                                {
                                    trans.Rollback();
                                    message = ex.ToString();
                                }
                                finally
                                {
                                    trans.Dispose();
                                    conn.Close();
                                }
                                if (message != "")
                                {
                                    //順應匯入相關return調整訊息
                                    l_Msg = message;
                                    l_Succ = (l_Msg != "") ? false : true;
                                }
                                #endregion
                            }
                        }
                        catch (Exception ex)
                        {
                            try { if (trans.Connection != null) trans.Rollback(); } catch (Exception ex2) { }
                            l_Msg = "錯誤代碼:004";
                            l_Succ = false;
                            //ShareModel.INS_LOG("B004F", "錯誤", ex.Message);
                        }
                        finally
                        {
                            trans.Dispose();//釋放資源
                        }
                    }
                }

                if (!string.IsNullOrEmpty(exist_Msg))
                {
                    l_Msg = exist_Msg;
                }
                else if (!string.IsNullOrEmpty(ErrMsg))
                {
                    l_Msg = ErrMsg;
                }


                //l_Msg = !string.IsNullOrEmpty(ErrMsg) ? ErrMsg : l_Msg;
            }
            //回傳結果
            return doImportOKResult(l_Succ, l_Msg, l_dic);
        }
    }
}
