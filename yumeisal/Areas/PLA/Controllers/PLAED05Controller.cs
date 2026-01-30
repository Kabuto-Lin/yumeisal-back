/* 
  程式名稱: 商品資料維護
  系統代號: PLAED05
  作    者: 侯建鴻
  日    期: 2021/12/
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
 UPDATE PG/DATE: 家弘/2026.01.13
    UPD_DESC: 商品上架維護:修正定價改成可輸入小數點，並新增同步更新群組價格功能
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
using System.Drawing;
using System.Drawing.Imaging;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED05Controller : Controller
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

    public class apiPLAED05Controller : MasterApiController, IApiController.M
    {

        private readonly IStringLocalizer _stringLocalizer;
        private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        private IUrlHelper _urlHelper;

        public apiPLAED05Controller(IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory, IWebHostEnvironment webHostEnvironment)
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
            this.addOpDataWithCom("SHIP_TYPE", "SHIPMENT_FEE_TYPE", '1');
            this.addOpData("PRODUCT_TYPE", @"SELECT A.PRODUCT_TYPE_ID as [KEY],A.PRODUCT_TYPE_NAME as [DESC]
FROM GM_SAL_PRODUCT_TYPE A
WHERE 1 = 1
AND STATUS = '1'
ORDER BY PRODUCT_TYPE_NAME ");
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
            l_SQL.Append(@"select M.* 
, D.CODE_TXT AS STATUS_2 , isnull(P.UNITPRICE,M.UNITPRICE)UNITPRICE2 , P.STORAGE_METHOD , E.code_txt AS SHIP_TYPE2 
,(CASE M.IS_ON WHEN '1' THEN '是' ELSE '否' END)IS_ON_NA,'' TMP
,(CASE M.IS_SPECIAL WHEN '1' THEN '是' ELSE '否' END) IS_SPECIAL_ON
,T.PRODUCT_TYPE_NAME
from GM_SAL_PRODUCT M 
left join GM_SAL_PRODUCT_TYPE T on M.PRODUCT_TYPE = T.PRODUCT_TYPE_ID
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
            string l_SQL = @" AND M.PRODUCT_ID = @PRODUCT_ID";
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
                //  [新增] 同步更新群組價格

                // 檢查本次修改是否有包含「售價 (UNITPRICE)」
                if (e.newRow.ContainsKey("UNITPRICE") && e.newRow["UNITPRICE"] != null)
                {
                    string l_unitPrice = e.newRow["UNITPRICE"].ToString();
                    string l_productId = e.newRow["PRODUCT_ID"].ToString();
                    string l_updNo = UserInfo.getUserInfo(HttpContext.Session).PASS_NA; // 取得當前登入者

                    // 執行額外的 SQL：強制把群組明細檔的 PRICE 更新為這個新的 UNITPRICE
                    string l_sqlGroup = @"
                        UPDATE GM_SAL_PRODUCT_GROUP_DETAIL
                        SET PRICE = @PRICE
                          , UPD_DATE = GETDATE()
                          , UPD_NO = @UPD_NO
                        WHERE PRODUCT_ID = @PRODUCT_ID
                    ";

                    Hashtable l_htGroup = new Hashtable();
                    l_htGroup.Add("@PRICE", new StructureSQLParameter(l_unitPrice, SqlDbType.Decimal));
                    l_htGroup.Add("@PRODUCT_ID", new StructureSQLParameter(l_productId, SqlDbType.Int));
                    l_htGroup.Add("@UPD_NO", new StructureSQLParameter(l_updNo, SqlDbType.NVarChar));

                    // 執行 SQL
                    dbController.DbExecuteNonQuery(l_sqlGroup, l_htGroup);
                }
                //  [新增] 同步更新群組價格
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
                    // 改成：只有當 "TMP" (暫存檔) 不為空時，代表有上傳新圖，這時候才建立資料夾
                    if (e.newRow["TMP"] != null)
                    {
                        Directory.CreateDirectory(path); 

                        var newName = "IMG_PLAED05PIC_" + e.newRow["Fname"].ToString();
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
                                string imgSourceFilePath = path + @"\" + newName;
                            }
                        }
                    }
                    #endregion
                }
                else // 如果資料夾不存在
                {
                    // 修改點：只有當 TMP 不為空 (有上傳圖) 時，才建立資料夾
                    if (e.newRow["TMP"] != null)
                    {
                        Directory.CreateDirectory(path); 

                        var newName = "IMG_PLAED05PIC_" + e.newRow["Fname"].ToString();
                        System.IO.File.Move(FileOldpath + @"\" + e.newRow["TMP"], path + @"\" + newName);
                        string imgSourceFilePath = path + @"\" + newName;
                        FileInfo imgFile = new FileInfo(imgSourceFilePath);
                        string outJpgFilePath = System.IO.Path.GetFileNameWithoutExtension(imgSourceFilePath) + "." + newName.Split(".")[1];
                        string dir = path;
                        VaryQualityLevel(imgSourceFilePath, System.IO.Path.Combine(dir, outJpgFilePath), 10L);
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

           
            if (a_delta.name == "AddMISProduct")
            {
                var data = DeserializeInJson(l_searchData["data"]).ToString();
                PRODUCT_DATA data1 = JsonConvert.DeserializeObject<PRODUCT_DATA>(data);
                var PRODUCT_NO = data1.PRODUCT_NO;
                var ORIGIN_PRODUCT_ID = data1.PRODUCT_ID; //MIS原始商品id
                var PRODUCT_NAME = data1.PRODUCT_NAME; //DISPLAY_NAME一樣
                string sql = @"select count(*)
from GM_SAL_PRODUCT
where 1=1
and ORIGIN_PRODUCT_ID = @ORIGIN_PRODUCT_ID
and isnull(DEL_CD,'0') != '1'";

                ht.Clear();
                ht.Add("@ORIGIN_PRODUCT_ID", new StructureSQLParameter(ORIGIN_PRODUCT_ID, SqlDbType.NVarChar));
                string count = dbc.DbExecuteScalar_Str(sql, ht);

                if (Convert.ToInt16(count) == 0)
                {
                    string INSERT_MIS_PRODUCT_SQL = @"
                    INSERT INTO GM_SAL_PRODUCT
                    (PRODUCT_NO,ORIGIN_PRODUCT_ID,MIS_PRODUCT_NAME,PRODUCT_NAME,DISPLAY_NAME,VENDOR_ID,QUANTITY,SHIP_TYPE,IS_ON,PRODUCT_AUDIT,PRODUCT_AUDIT_DATE,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
                    VALUES(@PRODUCT_NO,@ORIGIN_PRODUCT_ID,@PRODUCT_NAME,@PRODUCT_NAME,@PRODUCT_NAME,'67','999.00','01','1','90',GETDATE(),@UPD_DATE,@UPD_NO,@CRT_DATE,@CRT_NO)
                ";

                    ht.Clear();
                    //ht.Add("@PRODUCT_ID", new StructureSQLParameter(ORIGIN_PRODUCT_ID, SqlDbType.NVarChar));
                    ht.Add("@PRODUCT_NO", new StructureSQLParameter(PRODUCT_NO, SqlDbType.NVarChar));
                    ht.Add("@ORIGIN_PRODUCT_ID", new StructureSQLParameter(ORIGIN_PRODUCT_ID, SqlDbType.NVarChar));
                    ht.Add("@PRODUCT_NAME", new StructureSQLParameter(PRODUCT_NAME, SqlDbType.NVarChar));
                    ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                    ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                    ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                    ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                    int INSERT_MIS_PRODUCT = dbc.DbExecuteNonQuery(INSERT_MIS_PRODUCT_SQL, ht);
                }


                l_searchData["INSERT_PRODUCT_RESULT"] = "90";


                return new OkObjectResult(l_searchData);
            }
            if(a_delta.name == "CustomDelete")
            {
                var PRODUCT_ID = l_searchData["PRODUCT_ID"];

                string DELETE_PRODUCT_SQL = @"
                   UPDATE GM_SAL_PRODUCT SET DEL_CD = 1 WHERE PRODUCT_ID = @PRODUCT_ID
";
                ht.Clear();
                ht.Add("@PRODUCT_ID", new StructureSQLParameter(PRODUCT_ID, SqlDbType.NVarChar));
                int INSERT_MIS_PRODUCT = dbc.DbExecuteNonQuery(DELETE_PRODUCT_SQL, ht);
             
                l_searchData["DELETE_PRODUCT_RESULT"] = "90";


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

        /// <summary>
        /// 
        /// </summary>
        /// <param name="imgSourceFilePath"></param>
        /// <param name="outJpgFilePath"></param>
        /// <param name="qualityLevel">數字愈低，破壞性壓縮愈大</param>
        private static void VaryQualityLevel(string imgSourceFilePath, string outJpgFilePath, long qualityLevel = 90L)
        {

            using (Bitmap bmp1 = new Bitmap(imgSourceFilePath))
            {
                ImageCodecInfo jpgEncoder = GetEncoder(ImageFormat.Jpeg);

                System.Drawing.Imaging.Encoder myEncoder = System.Drawing.Imaging.Encoder.Quality;//給Compression無效

                EncoderParameters myEncoderParameters = new EncoderParameters(1);
                myEncoderParameters.Param[0] = new EncoderParameter(myEncoder, qualityLevel);
                bmp1.Save(outJpgFilePath, jpgEncoder, myEncoderParameters);
            }//end using

        }
        private static ImageCodecInfo GetEncoder(ImageFormat format)
        {
            ImageCodecInfo codec = ImageCodecInfo.GetImageDecoders().Where(m => m.FormatID == format.Guid).FirstOrDefault();
            if (codec == null)
            {
                return null;
            }
            return codec;

        }
    }
}
