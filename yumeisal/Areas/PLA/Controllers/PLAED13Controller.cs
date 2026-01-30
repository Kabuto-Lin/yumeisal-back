/* 
  程式名稱: 商品資料匯入
  系統代號: PLAED13
  作    者: 施育霖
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
using System.Text;
using System.Collections;

using static yumeisal.Areas.PLA.Controllers.PLAED12Controller;
using System.IO;
using OfficeOpenXml;
using System.Linq;
using System.Data.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Localization;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED13Controller : Controller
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
        
        
    }

    public class apiPLAED13Controller : MasterApiController, IApiController.M
    {

        [System.Web.Http.HttpGet]
        public IActionResult Init()
        {
            Searching += l_Master_Searching;
            Initialing += l_Master_Initialing;
            return doInitResult();
        }
        void l_Master_Initialing(object sender, EventArgs e)
        {
            //下拉
            addOpData("S_TYPES", "select S.CODE_NO as [KEY], S.CODE_TXT as [DESC]  from SYSCOMMI S where 1=1 and S.COMM_NO = 'SHOP_TYPE' order by S.CODE_NO");
            addOpData("S_KINDS", "select S.CODE_NO as [KEY], S.CODE_TXT as [DESC]  from SYSCOMMI S where 1=1 and S.COMM_NO = 'SHOP_KIND' order by S.CODE_NO");
        }
        [System.Web.Http.HttpPost]
        public IActionResult Insert([FromBody] DeltaMD a_dr)
        {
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
           
            RefreshMasterData += l_Master_RefreshMasterData;
            return doPostResult(enStatus.Edit, a_dr);
        }
        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            string l_SQL = @" AND PRODUCT_ID = @PRODUCT_ID";
            e.ht.Add("@PRODUCT_ID", new StructureSQLParameter(e.newRow["PRODUCT_ID"].ToString(), SqlDbType.Int));
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1" + l_SQL);
        }
        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"  select A.* , C.VENDOR_NAME , D.code_txt AS TAX_TYPE_1 , E.code_txt AS SHIP_TYPE_1
                             from GM_SAL_PRODUCT A 
                             left join GM_SAL_PRODUCT_FORM B on (B.PRODUCT_ID = A.PRODUCT_ID)
                             left join GM_SAL_VENDOR C on (C.VENDOR_ID = A.VENDOR_ID)
                             left join SYSCOMMI D on (D.comm_no = 'TAX_TYPE' AND A.TAX_TYPE = D.code_no) 
                             left join SYSCOMMI E on (E.comm_no = 'SHIPMENT_FEE_TYPE'AND B.SHIP_TYPE = E.code_no )
                             WHERE 1=1 
                             order by PRODUCT_ID ");
            return new MasterClass()
            {
                tableName = "GM_SAL_PRODUCT",
                isNoDataFirstLoad = false,
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[1] { "PRODUCT_ID" },
                notNullField = new string[2] { "PRODUCT_NAME", "DISPLAY_NAME" },
                noEditButInsertField = new string[0] { },
                noEditField = new string[0] { },
                noCopyField = null,
                searchData = new SearchClass() { }
            };
        }

        public class SearchClass : ISearchClass
        {
            public string file_name { get; set; }
            public string PRODUCT_NO { get; set; }
            public string PRODUCT_NAME { get; set; }
            public string VENDOR_NAME { get; set; }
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
            //商品編號
            if (!string.IsNullOrEmpty(l_Search.PRODUCT_NO))
            {
                l_SQL = l_SQL + "  AND A.PRODUCT_NO like '%' + @PRODUCT_NO + '%' ";
                e.ht.Add("@PRODUCT_NO", new StructureSQLParameter(l_Search.PRODUCT_NO, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
            //商品名稱
            if (!string.IsNullOrEmpty(l_Search.PRODUCT_NAME))
            {
                l_SQL = l_SQL + "  AND A.PRODUCT_NAME like '%' + @PRODUCT_NAME + '%' ";
                e.ht.Add("@PRODUCT_NAME", new StructureSQLParameter(l_Search.PRODUCT_NAME, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
            //供應商名稱
            if (!string.IsNullOrEmpty(l_Search.VENDOR_NAME))
            {
                l_SQL = l_SQL + "  AND C.VENDOR_NAME like '%' + @VENDOR_NAME + '%' ";
                e.ht.Add("@VENDOR_NAME", new StructureSQLParameter(l_Search.VENDOR_NAME, SqlDbType.NVarChar));
            }
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
        }

        #region EXCEL匯入功能
        public class Data_Used
        {
            public int PRODUCT_ID { get; set; }

            public int VENDOR_ID { get; set; }
        }
        //private readonly IStringLocalizer _stringLocalizer;
        //private IActionContextAccessor _actionContextAccessor;
        private IConfiguration _config;
        private IWebHostEnvironment _webHostEnvironment;
        //private IUrlHelper _urlHelper;

        public apiPLAED13Controller(
            //IStringLocalizerFactory factory, 
            IConfiguration config, 
            //IActionContextAccessor actionContextAccessor,
            IWebHostEnvironment webHostEnvironment)
        {
            //this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
            //this._actionContextAccessor = actionContextAccessor;
            this._config = config;
            this._webHostEnvironment = webHostEnvironment;
            //this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
        }
        [System.Web.Http.HttpPost]
        public IActionResult ImpMasterXls(SearchClass a_Search)
        {
            DBController db = new DBController();
            Hashtable l_ht = new Hashtable();
            DataSet ds = new DataSet();
            StringBuilder l_SQL = new StringBuilder();

            MasterClass l_Master = this.getMaster(null);
            String l_Filename = a_Search.file_name;
            bool l_Succ = false;
            string l_Msg = "";
            List<Dictionary<string, object>> a_dic = new List<Dictionary<string, object>>();
            Dictionary<string, object> l_dic = new Dictionary<string, object>();

            //批次存檔用
            List<DeltaRow> listDetail = new List<DeltaRow>();
            string contentRootPath = _webHostEnvironment.ContentRootPath;
            string l_root = Path.Combine(contentRootPath, "zTmpUp");

            string l_data_na = '\\' + l_Filename;
            string l_userid = "";
            string ErrMsg = "";//紀錄錯誤訊息

            //取得檔案路徑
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

                    //讀取資料
                    #region 欄位初始化定義
                    string col_na = "";
                    int invnchk_product_name = -1;//商品名稱
                    int invnchk_display_name = -1;//展示名稱
                    int invnchk_tax_type = -1;//稅別
                    int invnchk_place_name = -1;//產地
                    int invnchk_unit = -1;//單位
                    int invnchk_spec = -1;//規格
                    int invnchk_unitprice = -1;//訂價
                    int invnchk_ship_type = -1;//運送方式
                    int invnchk_vendor_no = -1;//供應商編號
                    int invnchk_vendor_num = -1;//供應商編碼代號

                    #endregion

                    //3.匯入資料
                    #region 判斷標題欄位位置
                    for (int i = 1; i >= startColumn && i <= endColumn; i++)
                    {
                        col_na = sheet.Cells[1, i].Value.ToString();
                        switch (col_na)
                        {
                            case "商品名稱":
                                invnchk_product_name = i;
                                break;
                            case "展示名稱":
                                invnchk_display_name = i;
                                break;
                            case "稅別":
                                invnchk_tax_type = i;
                                break;
                            case "產地":
                                invnchk_place_name = i;
                                break;
                            case "單位":
                                invnchk_unit = i;
                                break;
                            case "規格":
                                invnchk_spec = i;
                                break;
                            case "定價":
                                invnchk_unitprice = i;
                                break;
                            case "運送方式":
                                invnchk_ship_type = i;
                                break;
                            case "供應商編號":
                                invnchk_vendor_no = i;
                                break;
                            case "供應商編碼代號":
                                invnchk_vendor_num = i;
                                break;
                            default:
                                break;
                        }
                    }
                    #endregion

                    #region 判斷null/空白 及 匯入資料
                    string cellValue_product_name = "";//商品名稱
                    string cellValue_display_name = "";//展示名稱
                    string cellValue_tax_type = "";//稅別
                    string cellValue_place_name = "";//產地
                    string cellValue_unit = "";//單位
                    string cellValue_spec = "0";//規格
                    string cellValue_unitprice = "";//訂價
                    string cellValue_ship_type = "";//運送方式
                    string cellValue_vendor_no = "";//供應商編號
                    string cellValue_vendor_num = "";//供應商編碼代號


                    for (int currentRow = 2; currentRow <= endRowNumber; currentRow++)
                    {
                        ExcelRange range = sheet.Cells[currentRow, startColumn, currentRow, endColumn];//抓出目前的Excel列
                        if (range.Any(c => !string.IsNullOrEmpty(c.Text)) == false)//這是一個完全空白列(使用者用Delete鍵刪除動作)
                        {
                            continue;//略過此列
                        }

                        //取得欄位資料
                        #region null判斷及空白清除
                        if (invnchk_product_name != -1)//商品名稱
                        {
                            cellValue_product_name = sheet.Cells[currentRow, invnchk_product_name] == null ? "" : sheet.Cells[currentRow, invnchk_product_name].Text;
                            cellValue_product_name = cellValue_product_name.Trim(); // 清除左右空白 
                        }
                        if (invnchk_display_name != -1)//展示名稱
                        {
                            cellValue_display_name = sheet.Cells[currentRow, invnchk_display_name] == null ? "" : sheet.Cells[currentRow, invnchk_display_name].Text;
                            cellValue_display_name = cellValue_display_name.Trim(); // 清除左右空白 
                        }
                        if (invnchk_tax_type != -1)//稅別
                        {
                            cellValue_tax_type = sheet.Cells[currentRow, invnchk_tax_type] == null ? "" : sheet.Cells[currentRow, invnchk_tax_type].Text;
                            cellValue_tax_type = cellValue_tax_type.Trim(); // 清除左右空白 
                        }
                        if (invnchk_place_name != -1)//產地
                        {
                            cellValue_place_name = sheet.Cells[currentRow, invnchk_place_name] == null ? "" : sheet.Cells[currentRow, invnchk_place_name].Text;
                            cellValue_place_name = cellValue_place_name.Trim(); // 清除左右空白 
                        }
                        if (invnchk_unit != -1)//單位
                        {
                            cellValue_unit = sheet.Cells[currentRow, invnchk_unit] == null ? "" : sheet.Cells[currentRow, invnchk_unit].Text;
                            cellValue_unit = cellValue_unit.Trim(); // 清除左右空白 
                        }
                        if (invnchk_spec != -1)//規格
                        {
                            cellValue_spec = sheet.Cells[currentRow, invnchk_spec] == null ? "" : sheet.Cells[currentRow, invnchk_spec].Text;
                            cellValue_spec = cellValue_spec.Trim(); // 清除左右空白 
                        }
                        if (invnchk_unitprice != -1)//訂價
                        {
                            cellValue_unitprice = sheet.Cells[currentRow, invnchk_unitprice] == null ? "" : sheet.Cells[currentRow, invnchk_unitprice].Text;
                            cellValue_unitprice = cellValue_unitprice.Trim(); // 清除左右空白
                            cellValue_unitprice = (cellValue_unitprice == "-") ? "0" : cellValue_unitprice;
                        }
                        if (invnchk_ship_type != -1)//運送方式
                        {
                            cellValue_ship_type = sheet.Cells[currentRow, invnchk_ship_type] == null ? "" : sheet.Cells[currentRow, invnchk_ship_type].Text;
                            cellValue_ship_type = cellValue_ship_type.Trim(); // 清除左右空白 
                        }
                        if (invnchk_vendor_no != -1)//供應商編號
                        {
                            cellValue_vendor_no = sheet.Cells[currentRow, invnchk_vendor_no] == null ? "" : sheet.Cells[currentRow, invnchk_vendor_no].Text;
                            cellValue_vendor_no = cellValue_vendor_no.Trim(); // 清除左右空白 
                        }
                        if (invnchk_vendor_num != -1)//供應商編碼代號
                        {
                            cellValue_vendor_num = sheet.Cells[currentRow, invnchk_vendor_num] == null ? "" : sheet.Cells[currentRow, invnchk_vendor_num].Text;
                            cellValue_vendor_num = cellValue_vendor_num.Trim(); // 清除左右空白 
                        }
                        #endregion

                        #region 欄位驗證
                        //商品名稱
                        if (cellValue_product_name == "")
                        {
                            ErrMsg += "列號" + currentRow + "[商品名稱]不可空白 <br>";
                        }
                        //展示名稱
                        if (cellValue_display_name == "")
                        {
                            ErrMsg += "列號" + currentRow + "[展示名稱]不可空白 <br>";
                        }
                        //稅別
                        if (cellValue_tax_type == "")
                        {
                            ErrMsg += "列號" + currentRow + "[稅別]不可空白 <br>";
                        }
                        //產地
                        if (cellValue_place_name == "")
                        {
                            ErrMsg += "列號" + currentRow + "[產地]不可空白 <br>";
                        }
                        //單位
                        if (cellValue_unit == "")
                        {
                            ErrMsg += "列號" + currentRow + "[單位]不可空白 <br>";
                        }
                        //規格
                        if (cellValue_spec == "")
                        {
                            ErrMsg += "列號" + currentRow + "[規格]不可空白 <br>";
                        }
                        //訂價
                        if (cellValue_unitprice == "")
                        {
                            ErrMsg += "列號" + currentRow + "[訂價]不可空白 <br>";
                        }
                        if (cellValue_unitprice.Length > 14)
                        {
                            ErrMsg += "列號" + currentRow + "[訂價]長度不可超過14碼 <br>";
                        }
                        //運送方式
                        if (cellValue_ship_type == "")
                        {
                            ErrMsg += "列號" + currentRow + "[運送方式]不可空白 <br>";
                        }
                        //供應商編號
                        if (cellValue_vendor_no == "")
                        {
                            ErrMsg += "列號" + currentRow + "[供應商編號]不可空白 <br>";
                        }
                        //供應商編號代碼
                        if (cellValue_vendor_num == "")
                        {
                            ErrMsg += "列號" + currentRow + "[供應商編號代碼]不可空白 <br>";
                        }
                        #endregion

                        #region 存檔用欄位
                        DeltaRow temp_md = new DeltaRow
                        {
                            newRow = new Dictionary<string, object>()
                        };

                        temp_md.newRow.Add("PRODUCT_NAME", cellValue_product_name);//商品名稱
                        temp_md.newRow.Add("DISPLAY_NAME", cellValue_display_name);//商品名稱
                        temp_md.newRow.Add("TAX_TYPE", cellValue_tax_type);//稅別
                        temp_md.newRow.Add("PLACE_NAME", cellValue_place_name);//產地
                        temp_md.newRow.Add("UNIT", cellValue_unit);//單位
                        temp_md.newRow.Add("SPEC", cellValue_spec);//規格
                        temp_md.newRow.Add("UNITPRICE", cellValue_unitprice);//訂價
                        temp_md.newRow.Add("SHIP_TYPE", cellValue_ship_type); //運送方式
                        temp_md.newRow.Add("VENDOR_NO", cellValue_vendor_no); //供應商編號方式
                        temp_md.newRow.Add("VENDOR_NUM", cellValue_vendor_num); //供應商編碼代號


                        listDetail.Add(temp_md);
                        #endregion
                    }
                    #endregion

                    l_Msg = ErrMsg;
                    l_Succ = (ErrMsg != "") ? false : true;
                }

                //批次存檔
                if (ErrMsg == "")
                {
                    using (DbConnection conn = db.NewConnection())
                    {
                        //建立連線
                        DbTransaction trans;
                        //建立交易序
                        if (db.dataBaseType == DBController.DataBaseType.SQLServer)
                        {
                            trans = conn.BeginTransaction(IsolationLevel.ReadUncommitted);
                        }
                        else
                        {
                            trans = conn.BeginTransaction();
                        }

                        try
                        {
                            #region 取得此供應商目前最後一個產品編號
                            //取得供應商ID
                            string get_vendor_id = @"SELECT VENDOR_ID
                                                   FROM GM_SAL_VENDOR 
                                                   WHERE VENDOR_NO = @VENDOR_NO";
                            l_ht.Clear();
                            l_ht.Add("@VENDOR_NO", new StructureSQLParameter(listDetail[0].newRow["VENDOR_NO"], SqlDbType.NVarChar));
                            string get_vendorid = db.DbExecuteScalar_Str(get_vendor_id, l_ht);


                            //取得最後一筆編號
                            string final_no_sql = @"SELECT PRODUCT_NO ,CRT_DATE
                                                   FROM GM_SAL_PRODUCT
                                                   WHERE VENDOR_ID = @VENDOR_ID 
                                                   ORDER BY CRT_DATE DESC";
                            l_ht.Clear();
                            l_ht.Add("@VENDOR_ID", new StructureSQLParameter(get_vendorid, SqlDbType.NVarChar));
                            string result = db.DbExecuteScalar_Str(final_no_sql, l_ht);
                            //流水號
                            int rightnum = 0;
                            //有流水編號
                            if (!string.IsNullOrEmpty(result))
                            {
                                //判斷原有流水編號第一碼是否為EXCEL提供的代碼 **供應商代號+商品編碼(代碼+日期+流水號)** -2022/04/01提供的編碼方式
                                if (result.Substring(0, 1) != listDetail[0].newRow["VENDOR_NUM"].ToString())
                                {
                                    rightnum = 0;
                                }
                                else
                                {
                                    //取得最後流水號(右邊三碼)
                                    rightnum = Int32.Parse(result.Substring(result.Length - 3, 3));
                                }

                            }
                            #endregion

                            for (int i = 0; i < listDetail.Count; i++)
                            {
                                Dictionary<string, object> detailRow = listDetail[i].newRow;

                                #region 賦予產品編號
                                //string date = DateTime.Now.ToString("yyyyMMdd");
                                //int product_no = Int32.Parse(date + "01");

                                ////抓最後一筆商品編號
                                //string final_no_sql = @"SELECT PRODUCT_NO
                                //                   FROM GM_SAL_PRODUCT
                                //                   ORDER BY PRODUCT_NO DESC";
                                //l_ht.Clear();
                                //string result = db.FillToList<SearchClass>(final_no_sql,l_ht)[0].PRODUCT_NO;

                                ////檢查商品編號是否存在，存在則+1
                                //if(result == product_no.ToString())
                                //{
                                //    product_no += 1;
                                //}
                                #endregion


                                #region 供應商代號+商品編碼(代碼+日期+流水號)
                                string date = DateTime.Now.ToString("yyyyMMdd");
                                rightnum = rightnum + 1;
                                string num = Convert.ToString(rightnum).PadLeft(3, '0');
                                string product_no = detailRow["VENDOR_NUM"].ToString() + date + num;

                                #endregion

                                #region 資料存入DB

                                #region 透過供應商編號取得VENDOR_ID
                                string vendor_id_sql = @"SELECT VENDOR_ID
                                                         FROM GM_SAL_VENDOR
                                                         WHERE VENDOR_NO = @VENDOR_NO";
                                l_ht.Clear();
                                l_ht.Add("@VENDOR_NO", new StructureSQLParameter(detailRow["VENDOR_NO"], SqlDbType.NVarChar));
                                var vendor_id_result = db.FillToList<Data_Used>(vendor_id_sql, l_ht)[0].VENDOR_ID;
                                #endregion

                                #region 存入商品資料表
                                //稅別轉換成共通代碼
                                string tax_type = "";
                                if (detailRow["TAX_TYPE"].ToString() == "零稅")
                                {
                                    tax_type = "0";
                                }
                                else if (detailRow["TAX_TYPE"].ToString() == "免稅")
                                {
                                    tax_type = "N";
                                }
                                else
                                {
                                    tax_type = "Y";
                                }

                                //運送方式轉換成共通代碼
                                string ship_type = "";
                                if (detailRow["SHIP_TYPE"].ToString() == "常溫")
                                {
                                    ship_type = "00";
                                }
                                else if (detailRow["SHIP_TYPE"].ToString() == "冷藏")
                                {
                                    ship_type = "01";
                                }
                                else if (detailRow["SHIP_TYPE"].ToString() == "冷凍")
                                {
                                    ship_type = "02";
                                }

                                string product_sql = @"INSERT INTO GM_SAL_PRODUCT
                                           (PRODUCT_NO , PRODUCT_NAME , DISPLAY_NAME, VENDOR_ID , TAX_TYPE , SPEC , UNIT, UNITPRICE, PLACE_NAME , SHIP_TYPE, IS_ON , PRODUCT_AUDIT , PRODUCT_AUDIT_DATE , UPD_DATE , UPD_NO , CRT_DATE , CRT_NO)
                                           VALUES
                                           (@PRODUCT_NO , @PRODUCT_NAME , @DISPLAY_NAME, @VENDOR_ID , @TAX_TYPE ,@SPEC ,@UNIT ,@UNITPRICE, @PLACE_NAME , @SHIP_TYPE, @IS_ON , @PRODUCT_AUDIT , @PRODUCT_AUDIT_DATE, @UPD_DATE , @UPD_NO , @CRT_DATE , @CRT_NO )";
                                l_ht.Clear();
                                l_ht.Add("@PRODUCT_NO", new StructureSQLParameter(product_no, SqlDbType.NVarChar));
                                l_ht.Add("@PRODUCT_NAME", new StructureSQLParameter(detailRow["PRODUCT_NAME"], SqlDbType.NVarChar));
                                l_ht.Add("@DISPLAY_NAME", new StructureSQLParameter(detailRow["DISPLAY_NAME"], SqlDbType.NVarChar));
                                l_ht.Add("@VENDOR_ID", new StructureSQLParameter(vendor_id_result, SqlDbType.NVarChar));
                                l_ht.Add("@TAX_TYPE", new StructureSQLParameter(tax_type, SqlDbType.NVarChar));
                                l_ht.Add("@SPEC", new StructureSQLParameter(detailRow["SPEC"], SqlDbType.NVarChar));
                                l_ht.Add("@UNIT", new StructureSQLParameter(detailRow["UNIT"], SqlDbType.NVarChar));
                                l_ht.Add("@UNITPRICE", new StructureSQLParameter(detailRow["UNITPRICE"], SqlDbType.NVarChar));
                                l_ht.Add("@SHIP_TYPE", new StructureSQLParameter(ship_type, SqlDbType.NVarChar));

                                l_ht.Add("@PLACE_NAME", new StructureSQLParameter(detailRow["PLACE_NAME"], SqlDbType.NVarChar));
                                l_ht.Add("@IS_ON", new StructureSQLParameter("1", SqlDbType.NVarChar));
                                l_ht.Add("@PRODUCT_AUDIT", new StructureSQLParameter("90", SqlDbType.NVarChar));
                                l_ht.Add("@PRODUCT_AUDIT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                                l_ht.Add("@UPD_NO", new StructureSQLParameter(l_userid, SqlDbType.NVarChar));
                                l_ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                                l_ht.Add("@CRT_NO", new StructureSQLParameter(l_userid, SqlDbType.NVarChar));
                                l_ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                                db.DbExecuteNonQuery(product_sql, l_ht);
                                #endregion

                                #region 取得剛存入DB的資料PRODUCT_ID
                                string product_id_sql = @"SELECT PRODUCT_ID
                                                          FROM GM_SAL_PRODUCT
                                                          ORDER BY PRODUCT_ID DESC";
                                l_ht.Clear();
                                var product_id_result = db.FillToList<Data_Used>(product_id_sql, l_ht)[0].PRODUCT_ID;
                                #endregion

                                #region 存入商品審核表
                                string audit_sql = @"INSERT INTO GM_PLA_AUDIT_PRODUCT
                                                     (PRODUCT_ID , PRODUCT_NA , AUDIT_STATUS)
                                                     VALUES
                                                     (@PRODUCT_ID , @PRODUCT_NA , @AUDIT_STATUS)";
                                l_ht.Clear();
                                l_ht.Add("@PRODUCT_ID", new StructureSQLParameter(product_id_result, SqlDbType.NVarChar));
                                l_ht.Add("@PRODUCT_NA", new StructureSQLParameter(detailRow["PRODUCT_NAME"], SqlDbType.NVarChar));
                                l_ht.Add("@AUDIT_STATUS", new StructureSQLParameter("90", SqlDbType.NVarChar));
                                db.DbExecuteNonQuery(audit_sql, l_ht);
                                #endregion

                                #region 存入商品上架資料表

                                //string product_form_sql = @"INSERT INTO GM_SAL_PRODUCT_FORM
                                //                            (VENDOR_ID , PRODUCT_ID , DISPLAY_NAME , SPEC , UNIT , UNITPRICE ,PRICE,QUANTITY, SHIP_TYPE , IS_ON)
                                //                            VALUES
                                //                            (@VENDOR_ID , @PRODUCT_ID , @DISPLAY_NAME , @SPEC , @UNIT , @UNITPRICE , @PRICE, @QUANTITY, @SHIP_TYPE , @IS_ON)";
                                //l_ht.Clear();
                                //l_ht.Add("@VENDOR_ID", new StructureSQLParameter(vendor_id_result, SqlDbType.NVarChar));
                                //l_ht.Add("@PRODUCT_ID", new StructureSQLParameter(product_id_result, SqlDbType.NVarChar));
                                //l_ht.Add("@DISPLAY_NAME", new StructureSQLParameter(detailRow["DISPLAY_NAME"], SqlDbType.NVarChar));
                                //l_ht.Add("@SPEC", new StructureSQLParameter(detailRow["SPEC"], SqlDbType.NVarChar));
                                //l_ht.Add("@UNIT", new StructureSQLParameter(detailRow["UNIT"], SqlDbType.NVarChar));
                                //l_ht.Add("@UNITPRICE", new StructureSQLParameter(detailRow["UNITPRICE"], SqlDbType.NVarChar));
                                //l_ht.Add("@PRICE", new StructureSQLParameter(detailRow["UNITPRICE"], SqlDbType.NVarChar));
                                //l_ht.Add("@QUANTITY", new StructureSQLParameter("50", SqlDbType.NVarChar));

                                //l_ht.Add("@SHIP_TYPE", new StructureSQLParameter(ship_type, SqlDbType.NVarChar));
                                //l_ht.Add("@IS_ON", new StructureSQLParameter("1", SqlDbType.NVarChar));
                                //db.DbExecuteNonQuery(product_form_sql, l_ht);
                                #endregion

                                #endregion 資料存入DB

                            }


                        }
                        catch (Exception ex)
                        {
                            try { if (trans.Connection != null) trans.Rollback(); } catch (Exception) { }
                            l_Msg = ex.Message ?? "NullException";
                            //l_Msg = ex.Message == null ? "NullException" : ex.Message;
                            l_Succ = false;
                        }
                        finally
                        {
                            trans.Dispose();//釋放資源
                        }
                    }
                }
            }

            //回傳結果
            return doImportOKResult(l_Succ, l_Msg, l_dic);
        }
        #endregion

    }
}
