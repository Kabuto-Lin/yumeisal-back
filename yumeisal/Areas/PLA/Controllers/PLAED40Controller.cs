/* 
  程式名稱: 通路群組維護(新版)
  系統代號: PLAED40
  作    者: 廖才智
  日    期: 2022/07/23
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
UPDATE PG/DATE: 家弘/2026.01.13
    UPD_DESC: 修改匯入邏輯，將售價欄位的"-"視為0處理，避免轉型錯誤，
              同時將售價的轉型由ToInt64改為ToDecimal，以支援小數點價格。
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
using Newtonsoft.Json;
using System.Drawing;
using System.IO;
using OfficeOpenXml;
using System.Data.Common;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED40Controller : Controller
    {

        public IActionResult Index()
        {
            #region 檢查使用者使用程式的權限
            string l_viewName = "";
            if(!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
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
            if(UserPermissions.IsFromMenu(Request, HttpContext.Session))
                ViewBag.Title2 = UserPermissions.userPri(HttpContext.Session).Prog_Na;
            #endregion
            var l_ctr = HttpContext.Request.RouteValues["controller"].ToString();
            //回應controller名稱相同的網頁，例MKCMNUMI.cshtml，附檔名.cshtml可以省略
            return View(l_ctr);
        }
    }

    public class apiPLAED40Controller : MasterApiController, IApiController.MD
    {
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
            this.addOpData("PRODUCT_LIST", @"
                SELECT M.PRODUCT_ID,PRODUCT_NO,ISNULL(M.PRODUCT_NAME,M.MIS_PRODUCT_NAME) AS PRODUCT_NAME,M.SPEC,M.UNIT,ISNULL(M.PRICE,M.UNITPRICE) AS PRICE,
                (CASE M.IS_ON WHEN '1' THEN 'Y' ELSE 'N' END) IS_ON,
                (CASE M.IS_SPECIAL WHEN '1' THEN 'Y' ELSE 'N' END) IS_SPEC,
                M.QUANTITY 
                FROM GM_SAL_PRODUCT M 
				WHERE 1=1 --AND M.IS_ON = '1'   
				AND ISNULL(M.DEL_CD,0) <> 1
				ORDER BY M.PRODUCT_NO"

            );//商品剩餘庫存
            this.addOpData("PRODUCT_GROUP_M", @"SELECT PRODUCT_GROUP_ID AS [KEY], PRODUCT_GROUP_NAME AS [DESC] FROM GM_SAL_PRODUCT_GROUP WHERE GROUP_TYPE = 'M' AND DEL_CD IS NULL ");
            //this.addOpData("", @""); //通路群組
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

        [System.Web.Http.HttpPost]
        public IActionResult Detail([FromBody] DeltaMD a_dr)
        {
            return this.doGetDetailResult(a_dr);
        }

        public override MasterClass getMaster(ISession session)
        {
            //SQL必須加入1=1條件
            StringBuilder l_SQL = new StringBuilder();
            l_SQL.Append(@"SELECT M.PRODUCT_GROUP_ID,M.PRODUCT_GROUP_NO
,M.PRODUCT_GROUP_NAME,M.DEL_CD
,ISNULL(M.IS_PRESET,'0')IS_PRESET
,ISNULL(M.IS_ON,'1')IS_ON
,(CASE M.IS_PRESET WHEN '1' THEN '是' ELSE '否'END)IS_PRESET_NA
,(CASE ISNULL(M.IS_ON,'1') WHEN '1' THEN '是' ELSE '否'END)IS_ON_NA
,M.UPD_DATE
,M.CRT_NO
,M.CRT_DATE
,M.UPD_NO
,M.FATHER_ID
,M.GROUP_TYPE
FROM GM_SAL_PRODUCT_GROUP M
WHERE 1=1 AND ISNULL(M.DEL_CD,0) <> 1 
AND GROUP_TYPE ='M'
ORDER BY ISNULL(M.PRODUCT_GROUP_NO,999999) asc");
            return new MasterClass()
            {
                tableName = "GM_SAL_PRODUCT_GROUP",
                isNoDataFirstLoad = false,
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[1] { "PRODUCT_GROUP_ID" },
                notNullField = new string[] { "PRODUCT_GROUP_NAME", "GROUP_TYPE" },
                noEditButInsertField = new string[3] { "PRODUCT_GROUP_ID", "GROUP_TYPE", "FATHER_ID" },
                noEditField = new string[] { },
                noCopyField = null,
                searchData = new SearchClass() { }
            };
        }

        //回傳Details的定義
        public DetailClass[] getDetails()
        {
            //Detail1 SQL
            StringBuilder l_SQL_D = new StringBuilder();
            l_SQL_D.Append(@" SELECT  M.PRODUCT_GROUP_ID
                            ,M.PRODUCT_GROUP_D_ID
                            ,M.PRODUCT_ID
                            ,M.QUANTITY,M.ULIMIT_QTY,M.DLIMIT_QTY
                            ,M.PRICE
                            ,M.SORT
                            ,M.ON_SALE_DATE
                            ,M.ON_SALE_DATE_B
                            ,M.ON_SALE_DATE_E
                            ,M.ORIGIN_QUANTITY
                            ,ISNULL(M.IS_SPEC,'N')IS_SPEC
                            ,CASE ISNULL(M.IS_ON,'N') WHEN 'N' THEN 'N' WHEN '0' THEN 'N' ELSE 'Y' END AS IS_ON
                            ,M.UPD_DATE
                            ,M.CRT_NO
                            ,M.CRT_DATE
                            ,M.UPD_NO
							,M1.PRODUCT_NAME,M1.DISPLAY_NAME,M1.PRODUCT_NO,M1.UNIT,M1.SPEC,M2.PRODUCT_TYPE_NAME
                            FROM GM_SAL_PRODUCT_GROUP_DETAIL M
                            --JOIN GM_SAL_PRODUCT_GROUP M3 ON M3.FATHER_ID = @PRODUCT_GROUP_ID
							JOIN GM_SAL_PRODUCT M1 ON M.PRODUCT_ID = M1.PRODUCT_ID
							LEFT JOIN GM_SAL_PRODUCT_TYPE M2 ON M1.PRODUCT_TYPE = M2.PRODUCT_TYPE_ID
                            WHERE 1=1 AND ISNULL(M1.DEL_CD,0) <> 1
                            AND M.PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID
                            ORDER BY ISNULL(M.SORT,-999) ");


            //回傳Detail Object
            return new DetailClass[1]
            {
		            //Detail 1
		            new DetailClass()
                    {
                        tableName = "GM_SAL_PRODUCT_GROUP_DETAIL",
                        sQL = l_SQL_D.ToString(),
                        keyField = new string[] { "PRODUCT_GROUP_D_ID", "PRODUCT_GROUP_ID"},
                        linkKey_M = new string[1] { "PRODUCT_GROUP_ID" },
                        linkKey = new string[1] { "PRODUCT_GROUP_ID"},
                        notNullField = new string[] { "QUANTITY", "PRICE" },//不可空白欄位
			            noEditButInsertField = null,//不可編輯,但可新增欄位
			            noEditField = new string[0] { },//不可編輯欄位
			            noCopyField = null,//不可複製欄位
		            }
            };
        }
        public class SearchClass : ISearchClass
        {
            public string FILE_NAME { get; set; }
            public string PRODUCT_GROUP_NAME { get; set; }
            public int PRODUCT_GROUP_ID { get; set; }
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
            if(!string.IsNullOrEmpty(l_Search.PRODUCT_GROUP_NAME))
            {
                l_SQL = l_SQL + " AND (IsNull( M.PRODUCT_GROUP_NAME,'') LIKE '%'+@PRODUCT_GROUP_NAME+'%')";
                e.ht.Add("@PRODUCT_GROUP_NAME", new StructureSQLParameter(l_Search.PRODUCT_GROUP_NAME, SqlDbType.NVarChar));

            }

            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1" + l_SQL);
        }

        void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
        {
            string l_SQL = @" AND PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID";
            e.ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(e.newRow["PRODUCT_GROUP_ID"].ToString(), SqlDbType.Int));
            e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1" + l_SQL);
        }
        private void l_Master_Posting(object sender, CancelMsgEventArgs e)
        {
            DBController l_dbc = new DBController(); //呼叫資料庫
            Hashtable ht = new Hashtable();
            //Dictionary<string, object> l_searchData = e.oldRow;
            //l_searchData = e.oldRow;




            if(e.status == enStatus.Insert)
            {
                if(e.newRow["GROUP_TYPE"] == null)
                {
                    e.cancel = true;
                    e.message += "請選擇要新增的類型\n";
                }
                if(e.newRow["GROUP_TYPE"].ToString() == "P")
                {
                    if(e.newRow["PRODUCT_GROUP_NAME"] == null)
                    {
                        e.cancel = true;
                        e.message += "請輸入報價單名稱\n";
                    }
                    if(e.newRow["FATHER_ID"] != null)
                    {
                        for(var i = 0; i < e.details[0].rows.Length; i++)
                        {

                            if(Convert.ToInt64(e.details[0].rows[i].newRow["QUANTITY"]) < 0)
                            {
                                e.cancel = true;
                                e.message += "商品編號：" + e.details[0].rows[i].newRow["PRODUCT_NO"] + "的庫存量設定要大於0\n";
                            }
                            // 將 ToInt64 改為 ToDecimal
                            if (Convert.ToDecimal(e.details[0].rows[i].newRow["PRICE"]) <= 0)
                            {
                                e.cancel = true;
                                e.message += "商品編號：" + e.details[0].rows[i].newRow["PRODUCT_NO"] + "的售價要大於0\n";
                            }
                            if (e.details[0].rows[i].newRow["ON_SALE_DATE_E"].ToString() == "")
                            {
                                e.details[0].rows[i].newRow["ON_SALE_DATE_E"] = null;
                            }
                            //                 
                        }
                    }
                    else
                    {
                        e.cancel = true;
                        e.message += "請選擇要新增到哪個分類之下\n";
                    }

                }
                if(e.newRow["GROUP_TYPE"].ToString() == "M")
                {
                    e.newRow["FATHER_ID"] = null;
                    if(e.details[0].rows.Length > 0)
                    {
                        for(var i = 0; i < e.details[0].rows.Length; i++)
                        {
                            if(e.details[0].rows[i].newRow != null)
                            {
                                e.details[0].rows[i].newRow = null;
                            }
                        }
                    }

                    e.newRow["IS_NO"] = 0;
                    if(e.newRow["PRODUCT_GROUP_NAME"] == null)
                    {
                        e.cancel = true;
                        e.message += "請輸入分類名稱\n";
                    }
                }
            }
            else if(e.status == enStatus.Edit)
            {
                if(e.newRow["GROUP_TYPE"].ToString() == "M")
                {
                    e.newRow["FATHER_ID"] = null;
                    if(e.details[0].rows.Length > 0)
                    {
                        for(var i = 0; i < e.details[0].rows.Length; i++)
                        {
                            if(e.details[0].rows[i].newRow != null)
                            {
                                e.details[0].rows[i].newRow = null;
                            }
                        }
                    }

                    e.newRow["IS_NO"] = 0;
                    if(e.newRow["PRODUCT_GROUP_NAME"] == null)
                    {
                        e.cancel = true;
                        e.message += "請輸入分類名稱\n";
                    }
                }
            }
        }

        void l_Master_Posted(object sender, PostedMsgEventArgs e)
        {
            Hashtable l_ht = new Hashtable();
            DBController l_dbc = new DBController();
            DataTable dt = new DataTable();

            if(e.status == enStatus.Insert)
            {
                if(e.newRow["IS_PRESET"].ToString() == "1")
                {
                    try
                    {
                        string _strSql = @"UPDATE GM_SAL_PRODUCT_GROUP
                                    SET IS_PRESET = '0'
                                    WHERE 1=1
                                    AND PRODUCT_GROUP_ID != @PRODUCT_GROUP_ID";

                        l_ht.Clear();
                        l_ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(e.newRow["PRODUCT_GROUP_ID"], SqlDbType.NVarChar));


                        l_dbc.DbExecuteNonQuery(_strSql, l_ht);
                    }
                    catch(Exception ex)
                    {
                    }
                }
            }
            if(e.status == enStatus.Edit)
            {
                if(e.newRow["IS_PRESET"].ToString() == "1")
                {
                    try
                    {
                        string _strSql = @"UPDATE GM_SAL_PRODUCT_GROUP
                                    SET IS_PRESET = '0'
                                    WHERE 1=1
                                    AND PRODUCT_GROUP_ID != @PRODUCT_GROUP_ID";

                        l_ht.Clear();
                        l_ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(e.newRow["PRODUCT_GROUP_ID"], SqlDbType.NVarChar));


                        l_dbc.DbExecuteNonQuery(_strSql, l_ht);
                    }
                    catch(Exception ex)
                    {
                    }
                }
            }

            if(e.status == enStatus.Delete)
            {
            }

            //e.newRow["NEWS_CONTENT"] = HttpUtility.HtmlDecode(e.newRow["NEWS_CONTENT"].ToString());
        }

        #region 匯入xlsx
        public class Data_used
        {
            public int PRODUCT_ID { get; set; }
            public int PRODUCT_GROUP_ID { get; set; }
        }

        [System.Web.Http.HttpPost]
        public IActionResult ImpMasterXls([FromBody] SearchClass a_Search)
        {
            bool l_Succ = false;
            string l_Msg = "";
            DBController db = new DBController();
            Hashtable l_ht = new Hashtable();
            DataSet ds = new DataSet();
            List<Dictionary<string, object>> a_dic = new List<Dictionary<string, object>>();
            Dictionary<string, object> l_dic = new Dictionary<string, object>();
            String l_Filename = a_Search.FILE_NAME;
            //批次存檔用
            List<DeltaRow> listDetail = new List<DeltaRow>();

            string l_root = Path.GetFullPath("zTmpUp");
            string l_data_na = '\\' + l_Filename;
            string ErrMsg = "";//紀錄錯誤訊息

            using(FileStream fs = new FileStream(l_root + l_data_na, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                //成功開啟excel
                //載入Excel檔案
                using(ExcelPackage ep = new ExcelPackage(fs))
                {
                    ExcelWorksheet sheet = ep.Workbook.Worksheets[0];//取得Sheet1
                    int startRowNumber = sheet.Dimension.Start.Row;//起始列編號，從1算起
                    int endRowNumber = sheet.Dimension.End.Row;//結束列編號，從1算起
                    int startColumn = sheet.Dimension.Start.Column;//開始欄編號，從1算起
                    int endColumn = sheet.Dimension.End.Column;//結束欄編號，從1算起

                    startRowNumber = 1;//第一列標題

                    //讀取資料
                    #region 定義欄位
                    string col_na = "";
                    int invnchk_SORT = -1;//排序
                    int invnchk_PRODUCT_NO = -1;//商品編號
                    int invnchk_PRODUCT_TYPE_NAME = -1;//商品分類
                    int invnchk_PRODUCT_NAME = -1;//商品名稱
                    int invnchk_SPEC = -1;//規格
                    int invnchk_QUANTITY = -1;//庫存量
                    int invnchk_PRICE = -1;//售價
                    int invnchk_ULIMIT_QTY = -1;//上限購買量
                    int invnchk_DLIMIT_QTY = -1;//最低購買量
                    int invnchk_ON_SALE_DATE_B = -1;//銷售起日
                    int invnchk_ON_SALE_DATE_E = -1;//銷售迄日
                    int invnchk_IS_SPEC = -1;//是否特殊商品
                    int invnchk_IS_ON = -1;//是否上架
                    #endregion

                    #region 判斷標題欄位位置
                    for(int i = 1; i >= startColumn && i <= endColumn; i++)
                    {
                        col_na = sheet.Cells[1, i].Value.ToString();
                        switch(col_na)
                        {
                            case "排序":
                                invnchk_SORT = i;
                                break;
                            case "商品編號":
                                invnchk_PRODUCT_NO = i;
                                break;
                            case "商品分類":
                                invnchk_PRODUCT_TYPE_NAME = i;
                                break;
                            case "商品名稱":
                                invnchk_PRODUCT_NAME = i;
                                break;
                            case "規格":
                                invnchk_SPEC = i;
                                break;
                            case "庫存量":
                                invnchk_QUANTITY = i;
                                break;
                            case "售價":
                                invnchk_PRICE = i;
                                break;
                            case "上限購買量":
                                invnchk_ULIMIT_QTY = i;
                                break;
                            case "最低購買量":
                                invnchk_DLIMIT_QTY = i;
                                break;
                            case "銷售起日":
                                invnchk_ON_SALE_DATE_B = i;
                                break;
                            case "銷售迄日":
                                invnchk_ON_SALE_DATE_E = i;
                                break;
                            case "是否特殊商品":
                                invnchk_IS_SPEC = i;
                                break;
                            case "是否上架":
                                invnchk_IS_ON = i;
                                break;
                            default:
                                break;
                        }
                    }
                    #endregion

                    #region 判斷null/空白 及 匯入資料
                    string cellValue_SORT = "";//排序
                    string cellValue_PRODUCT_NO = "";//商品編號
                    string cellValue_PRODUCT_TYPE_NAME = "";//商品分類
                    string cellValue_PRODUCT_NAME = "";//商品名稱
                    string cellValue_SPEC = "";//規格
                    string cellValue_QUANTITY = "";//庫存量
                    string cellValue_PRICE = "";//售價
                    string cellValue_ULIMIT_QTY = "";//上限購買量
                    string cellValue_DLIMIT_QTY = "";//最低購買量
                    string cellValue_ON_SALE_DATE_B = "";//銷售起日
                    string cellValue_ON_SALE_DATE_E = "";//銷售迄日
                    string cellValue_IS_SPEC = "";//是否特殊商品
                    string cellValue_IS_ON = "";//是否上架


                    for(int currentRow = 2; currentRow <= endRowNumber; currentRow++)
                    {
                        ExcelRange range = sheet.Cells[currentRow, startColumn, currentRow, endColumn];//抓出目前的Excel列
                        if(range.Any(c => !string.IsNullOrEmpty(c.Text)) == false)//這是一個完全空白列(使用者用Delete鍵刪除動作)
                        {
                            continue;//略過此列
                        }

                        //取得欄位資料
                        #region null判斷及空白清除
                        if(invnchk_SORT != -1)//排序
                        {
                            cellValue_SORT = sheet.Cells[currentRow, invnchk_SORT] == null ? "" : sheet.Cells[currentRow, invnchk_SORT].Text;
                            cellValue_SORT = cellValue_SORT.Trim(); // 清除左右空白 
                        }
                        if(invnchk_PRODUCT_NO != -1)//商品編號
                        {
                            cellValue_PRODUCT_NO = sheet.Cells[currentRow, invnchk_PRODUCT_NO] == null ? "" : sheet.Cells[currentRow, invnchk_PRODUCT_NO].Text;
                            cellValue_PRODUCT_NO = cellValue_PRODUCT_NO.Trim(); // 清除左右空白 
                        }
                        if(invnchk_PRODUCT_TYPE_NAME != -1)//商品分類
                        {
                            cellValue_PRODUCT_TYPE_NAME = sheet.Cells[currentRow, invnchk_PRODUCT_TYPE_NAME] == null ? "" : sheet.Cells[currentRow, invnchk_PRODUCT_TYPE_NAME].Text;
                            cellValue_PRODUCT_TYPE_NAME = cellValue_PRODUCT_TYPE_NAME.Trim(); // 清除左右空白 
                        }
                        if(invnchk_PRODUCT_NAME != -1)//商品名稱
                        {
                            cellValue_PRODUCT_NAME = sheet.Cells[currentRow, invnchk_PRODUCT_NAME] == null ? "" : sheet.Cells[currentRow, invnchk_PRODUCT_NAME].Text;
                            cellValue_PRODUCT_NAME = cellValue_PRODUCT_NAME.Trim(); // 清除左右空白 
                        }
                        if(invnchk_SPEC != -1)//規格
                        {
                            cellValue_SPEC = sheet.Cells[currentRow, invnchk_SPEC] == null ? "" : sheet.Cells[currentRow, invnchk_SPEC].Text;
                            cellValue_SPEC = cellValue_SPEC.Trim(); // 清除左右空白 
                        }
                        if(invnchk_QUANTITY != -1)//庫存量
                        {
                            cellValue_QUANTITY = sheet.Cells[currentRow, invnchk_QUANTITY] == null ? "" : sheet.Cells[currentRow, invnchk_QUANTITY].Text;
                            cellValue_QUANTITY = cellValue_QUANTITY.Trim(); // 清除左右空白 
                        }
                        if(invnchk_PRICE != -1)//售價
                        {
                            cellValue_PRICE = sheet.Cells[currentRow, invnchk_PRICE] == null ? "" : sheet.Cells[currentRow, invnchk_PRICE].Text;
                            cellValue_PRICE = cellValue_PRICE.Trim(); // 清除左右空白
                            cellValue_PRICE = (cellValue_PRICE == "-") ? "0" : cellValue_PRICE;
                        }
                        if(invnchk_ULIMIT_QTY != -1)//上限購買量
                        {
                            cellValue_ULIMIT_QTY = sheet.Cells[currentRow, invnchk_ULIMIT_QTY] == null ? "" : sheet.Cells[currentRow, invnchk_ULIMIT_QTY].Text;
                            cellValue_ULIMIT_QTY = cellValue_ULIMIT_QTY.Trim(); // 清除左右空白 
                        }
                        if(invnchk_DLIMIT_QTY != -1)//最低購買量
                        {
                            cellValue_DLIMIT_QTY = sheet.Cells[currentRow, invnchk_DLIMIT_QTY] == null ? "" : sheet.Cells[currentRow, invnchk_DLIMIT_QTY].Text;
                            cellValue_DLIMIT_QTY = cellValue_DLIMIT_QTY.Trim(); // 清除左右空白 
                        }
                        if(invnchk_ON_SALE_DATE_B != -1)//銷售起日
                        {
                            cellValue_ON_SALE_DATE_B = sheet.Cells[currentRow, invnchk_ON_SALE_DATE_B] == null ? "" : sheet.Cells[currentRow, invnchk_ON_SALE_DATE_B].Text;
                            cellValue_ON_SALE_DATE_B = cellValue_ON_SALE_DATE_B.Trim(); // 清除左右空白 
                        }
                        if(invnchk_ON_SALE_DATE_E != -1)//銷售迄日
                        {
                            cellValue_ON_SALE_DATE_E = sheet.Cells[currentRow, invnchk_ON_SALE_DATE_E] == null ? "" : sheet.Cells[currentRow, invnchk_ON_SALE_DATE_E].Text;
                            cellValue_ON_SALE_DATE_E = cellValue_ON_SALE_DATE_E.Trim(); // 清除左右空白 
                        }
                        if(invnchk_IS_SPEC != -1)//是否特殊商品
                        {
                            cellValue_IS_SPEC = sheet.Cells[currentRow, invnchk_IS_SPEC] == null ? "" : sheet.Cells[currentRow, invnchk_IS_SPEC].Text;
                            cellValue_IS_SPEC = cellValue_IS_SPEC.Trim(); // 清除左右空白 
                        }
                        if(invnchk_IS_ON != -1)//是否上架
                        {
                            cellValue_IS_ON = sheet.Cells[currentRow, invnchk_IS_ON] == null ? "" : sheet.Cells[currentRow, invnchk_IS_ON].Text;
                            cellValue_IS_ON = cellValue_IS_ON.Trim(); // 清除左右空白 
                        }
                        #endregion

                        #region 欄位驗證
                        //商品名稱
                        //if (cellValue_SORT == "")
                        //{
                        //    ErrMsg += "列號" + currentRow + "[排序]不可空白 <br>";
                        //}
                        #endregion

                        #region 存檔用欄位
                        DeltaRow temp_md = new DeltaRow
                        {
                            newRow = new Dictionary<string, object>()
                        };

                        temp_md.newRow.Add("SORT", cellValue_SORT);//排序
                        temp_md.newRow.Add("PRODUCT_NO", cellValue_PRODUCT_NO);//商品編號
                        temp_md.newRow.Add("PRODUCT_TYPE_NAME", cellValue_PRODUCT_TYPE_NAME);//商品分類
                        temp_md.newRow.Add("PRODUCT_NAME", cellValue_PRODUCT_NAME);//商品名稱
                        temp_md.newRow.Add("SPEC", cellValue_SPEC);//規格
                        temp_md.newRow.Add("QUANTITY", cellValue_QUANTITY);//庫存量
                        temp_md.newRow.Add("PRICE", cellValue_PRICE);//售價
                        temp_md.newRow.Add("ULIMIT_QTY", cellValue_ULIMIT_QTY); //上限購買量
                        temp_md.newRow.Add("DLIMIT_QTY", cellValue_DLIMIT_QTY); //最低購買量
                        temp_md.newRow.Add("ON_SALE_DATE_B", cellValue_ON_SALE_DATE_B); //銷售起日
                        temp_md.newRow.Add("ON_SALE_DATE_E", cellValue_ON_SALE_DATE_E); //銷售迄日
                        temp_md.newRow.Add("IS_SPEC", cellValue_IS_SPEC); //是否特殊商品
                        temp_md.newRow.Add("IS_ON", cellValue_IS_ON); //是否上架


                        listDetail.Add(temp_md);
                        #endregion

                        l_Msg = ErrMsg;
                        l_Succ = (ErrMsg != "") ? false : true;
                    }
                    #endregion

                    l_dic.Add("listDetail", listDetail);
                    #region 存入DB
                    //if (ErrMsg == "")
                    //{
                    //    using (DbConnection conn = db.NewConnection())
                    //    {
                    //        //建立連線
                    //        DbTransaction trans;
                    //        //建立交易序
                    //        if (db.dataBaseType == DBController.DataBaseType.SQLServer)
                    //        {
                    //            trans = conn.BeginTransaction(IsolationLevel.ReadUncommitted);
                    //        }
                    //        else
                    //        {
                    //            trans = conn.BeginTransaction();
                    //        }

                    //        try
                    //        {
                    //            for (int i = 0; i < listDetail.Count; i++)
                    //            {
                    //                Dictionary<string, object> detailRow = listDetail[i].newRow;

                    //                string sql_id = @"SELECT PRODUCT_ID
                    //                                  FROM GM_SAL_PRODUCT
                    //                                  WHERE PRODUCT_NO = @PRODUCT_NO";

                    //                l_ht.Clear();
                    //                l_ht.Add("@PRODUCT_NO", new StructureSQLParameter(detailRow["PRODUCT_NO"], SqlDbType.NVarChar));
                    //                var product_id = db.FillToList<Data_used>(sql_id, l_ht)[0].PRODUCT_ID;

                    //                var group_id = a_Search.PRODUCT_GROUP_ID;

                    //                string sql1 = @"UPDATE GM_SAL_PRODUCT_GROUP_DETAIL SET
                    //                                QUANTITY = @QUANTITY, --庫存量
                    //                                ULIMIT_QTY = @ULIMIT_QTY, --上限購買量
                    //                                DLIMIT_QTY = @DLIMIT_QTY, --最低購買量
                    //                                PRICE = @PRICE, --售價
                    //                                SORT = @SORT, --排序
                    //                                ON_SALE_DATE_B = @ON_SALE_DATE_B, --銷售起日
                    //                                ON_SALE_DATE_E = @ON_SALE_DATE_E, --銷售迄日
                    //                                IS_SPEC = @IS_SPEC, --是否特殊商品
                    //                                IS_ON = @IS_ON --是否上架
                    //                                WHERE PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID
                    //                                AND PRODUCT_ID = @PRODUCT_ID";
                    //                l_ht.Clear();
                    //                l_ht.Add("@QUANTITY", new StructureSQLParameter(detailRow["QUANTITY"], SqlDbType.NVarChar));
                    //                l_ht.Add("@ULIMIT_QTY", new StructureSQLParameter(detailRow["ULIMIT_QTY"], SqlDbType.NVarChar));
                    //                l_ht.Add("@DLIMIT_QTY", new StructureSQLParameter(detailRow["DLIMIT_QTY"], SqlDbType.NVarChar));
                    //                l_ht.Add("@PRICE", new StructureSQLParameter(detailRow["PRICE"], SqlDbType.NVarChar));
                    //                l_ht.Add("@SORT", new StructureSQLParameter(detailRow["SORT"], SqlDbType.NVarChar));
                    //                l_ht.Add("@ON_SALE_DATE_B", new StructureSQLParameter(detailRow["ON_SALE_DATE_B"], SqlDbType.NVarChar));
                    //                l_ht.Add("@ON_SALE_DATE_E", new StructureSQLParameter(detailRow["ON_SALE_DATE_E"], SqlDbType.NVarChar));
                    //                l_ht.Add("@IS_SPEC", new StructureSQLParameter(detailRow["IS_SPEC"], SqlDbType.NVarChar));
                    //                l_ht.Add("@IS_ON", new StructureSQLParameter(detailRow["IS_ON"], SqlDbType.NVarChar));
                    //                l_ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(group_id, SqlDbType.NVarChar));
                    //                l_ht.Add("@PRODUCT_ID", new StructureSQLParameter(product_id, SqlDbType.NVarChar));
                    //                db.DbExecuteNonQuery(sql1, l_ht);

                    //                string sql2 = @"UPDATE GM_SAL_PRODUCT SET
                    //                                PRODUCT_NAME = @PRODUCT_NAME, --產品名稱
                    //                                SPEC = @SPEC --規格
                    //                                WHERE PRODUCT_NO = @PRODUCT_NO";
                    //                l_ht.Clear();
                    //                l_ht.Add("@PRODUCT_NAME", new StructureSQLParameter(detailRow["PRODUCT_NAME"], SqlDbType.NVarChar));
                    //                l_ht.Add("@SPEC", new StructureSQLParameter(detailRow["SPEC"], SqlDbType.NVarChar));
                    //                l_ht.Add("@PRODUCT_NO", new StructureSQLParameter(detailRow["PRODUCT_NO"], SqlDbType.NVarChar));
                    //                db.DbExecuteNonQuery(sql2, l_ht);
                    //            }
                    //        }
                    //        catch(Exception ex)
                    //        {
                    //            try { if (trans.Connection != null) trans.Rollback(); } catch (Exception) { }
                    //            l_Msg = ex.Message ?? "NullException";
                    //            //l_Msg = ex.Message == null ? "NullException" : ex.Message;
                    //            l_Succ = false;
                    //        }
                    //        finally
                    //        {
                    //            trans.Dispose();//釋放資源
                    //        }
                    //    }
                    //}
                    #endregion
                }
            }

            return doImportOKResult(l_Succ, l_Msg, l_dic);
        }
        #endregion


        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {

            Dictionary<string, object> l_searchData = a_delta.oldRow;
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
            Dictionary<string, object> dictResult = a_delta.oldRow;
            if(a_delta.name == "opData")
            {
                //明細SQL
                String l_SQL_D2 = @"SELECT M.PRODUCT_ID,PRODUCT_NO,ISNULL(M.DISPLAY_NAME,M.PRODUCT_NAME) AS PRODUCT_NAME,M.SPEC,M.UNIT,ISNULL(M.PRICE,M.UNITPRICE) AS PRICE,
                (CASE M.IS_ON WHEN '1' THEN 'Y' ELSE 'N' END) IS_ON,
                (CASE M.IS_SPECIAL WHEN '1' THEN 'Y' ELSE 'N' END) IS_SPEC,
                Q.QUANTITY AS OTHER_GROUP_QUANTITY,
				M.QUANTITY - ISNULL(Q.QUANTITY,0) AS QUANTITY2
                FROM GM_SAL_PRODUCT M 
				LEFT JOIN ( SELECT P.PRODUCT_ID,SUM(D.QUANTITY) AS QUANTITY FROM GM_SAL_PRODUCT_GROUP_DETAIL D 
                            LEFT JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = D.PRODUCT_ID
                            LEFT JOIN GM_SAL_PRODUCT_GROUP G ON G.PRODUCT_GROUP_ID = D.PRODUCT_GROUP_ID
							WHERE ISNULL(G.DEL_CD,0) <> 1 
                            GROUP BY P.PRODUCT_ID,P.QUANTITY
							HAVING SUM(D.QUANTITY) > 0
							) Q ON Q.PRODUCT_ID = M.PRODUCT_ID

				WHERE 1=1 AND M.IS_ON = '1'   
				AND ISNULL(M.DEL_CD,0) <> 1
				AND M.QUANTITY - ISNULL(Q.QUANTITY,0) > 0  
				ORDER BY M.PRODUCT_NO";

                ht.Clear();

                DataTable dt2 = dbc.FillDataTable(l_SQL_D2, ht);

                dictResult.Add("Result", "true");
                dictResult.Add("dt2", dt2);

                return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
            }

            if(a_delta.name == "customDelete")
            {
                try
                {
                    string PRODUCT_GROUP_ID = l_searchData["PRODUCT_GROUP_ID"].ToString();
                    ht.Clear();
                    ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(PRODUCT_GROUP_ID, SqlDbType.NVarChar));

                    string UPDATE_PRODUCT_GROUP = "UPDATE GM_SAL_PRODUCT_GROUP SET DEL_CD = 1 WHERE  PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID";

                    var update_result = dbc.DbExecuteNonQuery(UPDATE_PRODUCT_GROUP, ht);
                    if(update_result > 0)
                    {
                        dictResult.Add("Result", "true");
                    }
                    return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
                }
                catch(Exception ex)
                {
                    dictResult.Add("Result", "false");
                    dictResult.Add("Msg", ex.ToString());
                    return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
                }
            }

            if(a_delta.name == "getGroupP")
            {
                string PRODUCT_GROUP_ID = l_searchData["PRODUCT_GROUP_ID"].ToString();
                String l_SQL_D1 = @" SELECT PRODUCT_GROUP_ID AS [KEY], PRODUCT_GROUP_NAME AS [DESC] FROM GM_SAL_PRODUCT_GROUP WHERE GROUP_TYPE = 'P' AND ISNULL(DEL_CD,'0') <> 1 AND FATHER_ID = @PRODUCT_GROUP_ID  ORDER BY [DESC] ";

                ht.Clear();
                ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(PRODUCT_GROUP_ID, SqlDbType.NVarChar));
                DataTable dt1 = dbc.FillDataTable(l_SQL_D1, ht);

                dictResult.Add("Result", "true");
                dictResult.Add("dt1", dt1);

                return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
            }

            if(a_delta.name == "getGroupDetail")
            {
                string PRODUCT_GROUP_ID = l_searchData["PRODUCT_GROUP_ID"].ToString();
                String l_SQL_D1 = @" 
                            SELECT  M.PRODUCT_GROUP_ID
                            ,M.PRODUCT_GROUP_D_ID
                            ,M.PRODUCT_ID
                            ,M.QUANTITY,M.ULIMIT_QTY,M.DLIMIT_QTY
                            ,M.PRICE
                            ,M.SORT
                            ,M.ON_SALE_DATE
                            ,M.ON_SALE_DATE_B
                            ,M.ON_SALE_DATE_E
                            ,M.ORIGIN_QUANTITY
                            ,ISNULL(M.IS_SPEC,'N')IS_SPEC
                            ,CASE ISNULL(M.IS_ON,'N') WHEN 'N' THEN 'N' WHEN '0' THEN 'N' ELSE 'Y' END AS IS_ON
                            ,M.UPD_DATE
                            ,M.CRT_NO
                            ,M.CRT_DATE
                            ,M.UPD_NO
							,M1.PRODUCT_NAME,M1.DISPLAY_NAME,M1.PRODUCT_NO,M1.UNIT,M1.SPEC,M2.PRODUCT_TYPE_NAME
                            FROM GM_SAL_PRODUCT_GROUP_DETAIL M
                            
							JOIN GM_SAL_PRODUCT M1 ON M.PRODUCT_ID = M1.PRODUCT_ID
							LEFT JOIN GM_SAL_PRODUCT_TYPE M2 ON M1.PRODUCT_TYPE = M2.PRODUCT_TYPE_ID
                            WHERE 1=1 AND ISNULL(M1.DEL_CD,0) <> 1
                            AND M.PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID
                            ORDER BY ISNULL(M.SORT,-999)
";

                ht.Clear();
                ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(PRODUCT_GROUP_ID, SqlDbType.NVarChar));
                DataTable dt1 = dbc.FillDataTable(l_SQL_D1, ht);
                addRowIdColumn(dt1);


                String l_SQL_D2 = @" 
                              SELECT M.PRODUCT_GROUP_ID,M.PRODUCT_GROUP_NO
,M.PRODUCT_GROUP_NAME AS PRODUCT_GROUP_NAME2
,(SELECT M2.PRODUCT_GROUP_NAME  FROM GM_SAL_PRODUCT_GROUP M2 WHERE M2.PRODUCT_GROUP_ID = M.FATHER_ID) AS PRODUCT_GROUP_NAME
,M.DEL_CD
,ISNULL(M.IS_PRESET, '0')IS_PRESET
,ISNULL(M.IS_ON, '1')IS_ON
,(CASE M.IS_PRESET WHEN '1' THEN '是' ELSE '否'END)IS_PRESET_NA
,(CASE ISNULL(M.IS_ON, '1') WHEN '1' THEN '是' ELSE '否'END)IS_ON_NA
,M.UPD_DATE
,M.CRT_NO
,M.CRT_DATE
,M.UPD_NO
,M.FATHER_ID 
,M.GROUP_TYPE
FROM GM_SAL_PRODUCT_GROUP M
WHERE 1 = 1 AND ISNULL(M.DEL_CD,0) <> 1
AND M.GROUP_TYPE = 'P' AND M.PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID
ORDER BY M.PRODUCT_GROUP_NO
";

                ht.Clear();
                ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(PRODUCT_GROUP_ID, SqlDbType.NVarChar));
                DataTable dt2 = dbc.FillDataTable(l_SQL_D2, ht);
                addRowIdColumn(dt2);
                dictResult.Add("Result", "true");
                dictResult.Add("dt1", dt1);
                dictResult.Add("dt2", dt2);

                return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
            }

            if(a_delta.name == "doSaveDetail")
            {
                try
                {
                    JArray Detail = (JArray)DeserializeInJson(l_searchData["Detail"]);
                    string ID = l_searchData["ID"].ToString();
                    string IS_ON = l_searchData["IS_ON"].ToString();
                    //JArray DetailOld = (JArray)DeserializeInJson(l_searchData["DetailOld"]);
                    //string select_detail_sql = @"SELECT * FROM GM_SAL_PRODUCT_GROUP_DETAIL WHERE 1=1 AND PRODUCT_GROUP_ID =@PRODUCT_GROUP_ID";
                    //ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(ID, SqlDbType.NVarChar));
                    //DataTable dt1 = dbc.FillDataTable(select_detail_sql, ht);
                    //if(dt1.Rows.Count > 0)
                    //{
                    if(!string.IsNullOrEmpty(ID))
                    {
                        string UPDATE_MASTER_SQL = @" UPDATE GM_SAL_PRODUCT_GROUP SET IS_ON=@IS_ON  WHERE PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID";
                        string deleteSQL = @"DELETE FROM GM_SAL_PRODUCT_GROUP_DETAIL WHERE PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID";
                        ht.Clear();
                        ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(ID, SqlDbType.NVarChar));
                        ht.Add("@IS_ON", new StructureSQLParameter(IS_ON, SqlDbType.NVarChar));
                        dbc.DbExecuteNonQuery(UPDATE_MASTER_SQL, ht);
                        dbc.DbExecuteNonQuery(deleteSQL, ht);
                        var DetailLength = Detail.Count;
                        foreach(var item in Detail)
                        {
                            string checkProductSQL = @"SELECT PRODUCT_ID FROM GM_SAL_PRODUCT_GROUP_DETAIL WHERE PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID AND PRODUCT_ID = @PRODUCT_ID";
                            ht.Clear();
                            ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(ID, SqlDbType.NVarChar));
                            ht.Add("@PRODUCT_ID", new StructureSQLParameter(item["PRODUCT_ID"], SqlDbType.NVarChar));
                            string Product = dbc.DbExecuteScalar_Str(checkProductSQL, ht);
                            if(string.IsNullOrEmpty(Product))
                            {
                                var a = item["PRODUCT_GROUP_ID"].ToString();
                                var b = Convert.ToDateTime(item["ON_SALE_DATE_B"]);
                                var date_b = "";
                                var date_e = "";
                                string insertSQL = @"INSERT INTO GM_SAL_PRODUCT_GROUP_DETAIL(PRODUCT_GROUP_ID,PRODUCT_ID,QUANTITY,ULIMIT_QTY,DLIMIT_QTY,PRICE,ON_SALE_DATE_B,ON_SALE_DATE_E,SORT,IS_SPEC,IS_ON,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
                                                        VALUES(@PRODUCT_GROUP_ID,@PRODUCT_ID,@QUANTITY,@ULIMIT_QTY,@DLIMIT_QTY,@PRICE,@ON_SALE_DATE_B,@ON_SALE_DATE_E,@SORT,@IS_SPEC,@IS_ON,GETDATE(),@UPD_NO,GETDATE(),@CRT_NO)";
                                if(item["ON_SALE_DATE_B"] == null)
                                {
                                    date_b = "";
                                }
                                else
                                {
                                    date_b = item["ON_SALE_DATE_B"].ToString();
                                }
                                if(item["ON_SALE_DATE_E"] == null)
                                {
                                    date_e = "";
                                }
                                else
                                {
                                    date_e = item["ON_SALE_DATE_E"].ToString();
                                }
                                ht.Clear();
                                ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(ID, SqlDbType.NVarChar));
                                ht.Add("@PRODUCT_ID", new StructureSQLParameter(item["PRODUCT_ID"], SqlDbType.NVarChar));
                                ht.Add("@QUANTITY", new StructureSQLParameter(item["QUANTITY"], SqlDbType.NVarChar));
                                
                                ht.Add("@ULIMIT_QTY", new StructureSQLParameter(item["ULIMIT_QTY"], SqlDbType.NVarChar));
                                ht.Add("@DLIMIT_QTY", new StructureSQLParameter(item["DLIMIT_QTY"], SqlDbType.NVarChar));

                                ht.Add("@PRICE", new StructureSQLParameter(item["PRICE"], SqlDbType.NVarChar));
                                ht.Add("@ON_SALE_DATE_B", new StructureSQLParameter(date_b != "" ? Convert.ToDateTime(date_b) : null, SqlDbType.DateTime));
                                ht.Add("@ON_SALE_DATE_E", new StructureSQLParameter(date_e != "" ? Convert.ToDateTime(date_e) : null, SqlDbType.DateTime));
                                ht.Add("@SORT", new StructureSQLParameter(item["SORT"], SqlDbType.NVarChar));
                                ht.Add("@IS_SPEC", new StructureSQLParameter(item["IS_SPEC"], SqlDbType.NVarChar));
                                ht.Add("@IS_ON", new StructureSQLParameter(item["IS_ON"], SqlDbType.NVarChar));
                                ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NO, SqlDbType.NVarChar));
                                ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NO, SqlDbType.NVarChar));
                                dbc.DbExecuteNonQuery(insertSQL, ht);
                            }
                        }
                    }
                    else
                    {
                        dictResult.Add("Result", "false");
                        dictResult.Add("Msg", "請選擇報價單");
                        return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
                    }
                       
                    //}
                    dictResult.Add("Result", "true");
                    return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
                }
                catch(Exception ex)
                {
                    dictResult.Add("Result", "false");
                    dictResult.Add("Msg", ex.ToString());
                    return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
                }
            }

            //刪除明細
            if(a_delta.name == "customDeleteForDetail")
            {
                try
                {
                    var ID = l_searchData["ProductGroupId"].ToString();
                    string delSql = @"UPDATE GM_SAL_PRODUCT_GROUP SET DEL_CD = 1 WHERE PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID";
                    ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(ID, SqlDbType.NVarChar));
                    dbc.DbExecuteNonQuery(delSql, ht);
                    dictResult.Add("Result", "true");
                    return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
                }
                catch(Exception ex)
                {
                    dictResult.Add("Result", "false");
                    dictResult.Add("Msg", ex.ToString());
                    return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
                }
            }
            #region 匯出當前商品資料
            if(a_delta.name == "Export")
            {
                string PRODUCT_GROUP_ID = l_searchData["PRODUCT_GROUP_ID"].ToString();
                string detail_sql = @"SELECT  M.PRODUCT_GROUP_ID
                            ,M.PRODUCT_GROUP_D_ID
                            ,M.PRODUCT_ID
                            ,M.QUANTITY,M.ULIMIT_QTY,M.DLIMIT_QTY
                            ,M.PRICE
                            ,M.SORT
                            ,M.ON_SALE_DATE
                            ,CONVERT(NVARCHAR,M.ON_SALE_DATE_B,111) AS ON_SALE_DATE_B
                            ,CONVERT(NVARCHAR,M.ON_SALE_DATE_E,111) AS ON_SALE_DATE_E
                            ,M.ORIGIN_QUANTITY
                            ,ISNULL(M.IS_SPEC,'N')IS_SPEC
                            ,CASE ISNULL(M.IS_ON,'N') WHEN 'N' THEN 'N' WHEN '0' THEN 'N' ELSE 'Y' END AS IS_ON
							,M1.PRODUCT_NAME,M1.DISPLAY_NAME,M1.PRODUCT_NO,M1.UNIT,M1.SPEC,M2.PRODUCT_TYPE_NAME
                            FROM GM_SAL_PRODUCT_GROUP_DETAIL M
							JOIN GM_SAL_PRODUCT M1 ON M.PRODUCT_ID = M1.PRODUCT_ID
							LEFT JOIN GM_SAL_PRODUCT_TYPE M2 ON M1.PRODUCT_TYPE = M2.PRODUCT_TYPE_ID
                            WHERE 1=1 AND ISNULL(M1.DEL_CD,0) <> 1
                            AND M.PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID
                            ORDER BY ISNULL(M.SORT,-999)";
                ht.Clear();
                ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(PRODUCT_GROUP_ID, SqlDbType.NVarChar));
                DataTable dt = dbc.FillDataTable(detail_sql, ht);

                XlsTool l_xlsTool = new XlsTool();
                l_xlsTool.DataSource = dt;
                l_xlsTool.isUseTemplate = true;
                l_xlsTool.TemplateFileName = "群組商品清單.xlsx";
                l_xlsTool.SaveFileName = "群組商品清單";
                l_xlsTool.isXlsColumns = false;

                List<XlsColumn> l_cols = new List<XlsColumn>();
                l_cols.Add(new XlsColumn("SORT", "排序"));
                l_cols.Add(new XlsColumn("PRODUCT_NO", "商品編號"));
                l_cols.Add(new XlsColumn("PRODUCT_TYPE_NAME", "商品分類"));
                l_cols.Add(new XlsColumn("PRODUCT_NAME", "商品名稱"));
                l_cols.Add(new XlsColumn("SPEC", "規格"));
                l_cols.Add(new XlsColumn("QUANTITY", "庫存量"));
                l_cols.Add(new XlsColumn("PRICE", "售價"));
                l_cols.Add(new XlsColumn("ULIMIT_QTY", "上限購買量"));
                l_cols.Add(new XlsColumn("DLIMIT_QTY", "最低購買量"));
                l_cols.Add(new XlsColumn("ON_SALE_DATE_B", "銷售起日"));
                l_cols.Add(new XlsColumn("ON_SALE_DATE_E", "銷售迄日"));
                l_cols.Add(new XlsColumn("IS_SPEC", "是否特殊商品"));
                l_cols.Add(new XlsColumn("IS_ON", "是否上架"));

                #region 自訂欄位值
                List<XlsCustomCell> l_cells = new List<XlsCustomCell>();

                #endregion

                #region Sheet 設定
                string l_SheetName1 = "群組商品清單";
                l_xlsTool.XlsSheets.Add(new XlsSheet()
                {
                    SheetName = l_SheetName1,
                    isCreateHeader = false,
                    XlsColumns = l_cols,
                    XlsCustomCells = l_cells,
                    StartPoint = new Point(1, 2)
                });
                #endregion

                dt.TableName = l_SheetName1;
                try
                {
                    dictResult.Add("MSG", doExpXlsResult(l_xlsTool, ReportKind.XLS));
                    dictResult.Add("OK", "TRUE");

                    //return doExpXlsResult(l_xlsTool, ReportKind.XLS);

                }
                catch(Exception ex)
                {
                    dictResult.Add("FALSE", "TRUE");
                    dictResult.Add("MSG", ex.ToString());
                    //myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
                }

                return new OkObjectResult(dictResult);
            }
            #endregion
            return this.doQuOther();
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
        public static object DeserializeInJson(object obj)
        {
            var SerObj = JsonConvert.SerializeObject(obj);
            var DesObj = JsonConvert.DeserializeObject(SerObj);

            return DesObj;
        }

    }
}
