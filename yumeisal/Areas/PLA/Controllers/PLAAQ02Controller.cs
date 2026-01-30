/* 
  程式名稱: 客訴排行(報表)
  系統代號: PLAAQ02
  作    者: 陳慧倫
  日    期: 2023/05/15
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
UPDATE PG/DATE: 家弘/2026.01.26
    UPD_DESC: 修正匯出時Exception序列化錯誤，並優化SQL數值轉換邏輯(處理空字串轉型失敗)
*/
using KSIKernel_Core;
using KSIKernel_Core.Database;
using KSIKernel_Core.Report;
using yumeisal.App_Libs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using System.Security;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using static yumeisal.Areas.PLA.Controllers.PLAED16Controller;
using System.IO;
using OfficeOpenXml;
using System.Data.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.VisualBasic.FileIO;
using Newtonsoft.Json;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Http.Results;
using System.Globalization;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]

    public class PLAAQ02Controller : Controller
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

    public class apiPLAAQ02Controller : MasterApiController, IApiController.MD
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

            this.addOpData("YEAR_LIST", @"
                DECLARE @YYYY_MAX  INT
DECLARE @YYYY_MIN  INT

SELECT @YYYY_MAX= MAX(DATEPART(YEAR,CRT_DATE))  FROM GM_SAL_ORDER_REPLY_DETAIL

SELECT @YYYY_MIN= MIN(DATEPART(YEAR,CRT_DATE))  FROM GM_SAL_ORDER_REPLY_DETAIL

SELECT '' AS [KEY],'請選擇'AS [DESC]
UNION ALL

SELECT DISTINCT  CONVERT(varchar, DATEPART(YEAR,CRT_DATE)) AS [KEY], 
CONVERT(varchar, DATEPART(YEAR,CRT_DATE)) AS [DESC] FROM GM_SAL_ORDER_REPLY_DETAIL
WHERE DATEPART(YEAR,CRT_DATE) between @YYYY_MIN+1 AND @YYYY_MAX


"
       );//年分
            this.addOpData("SHOP_LIST", @"
                SELECT SHOP_ID [KEY], ISNULL(SHOP_BNAME,SHOP_NAME) [SHOP_NAME] FROM GM_PUR_SHOP WHERE SHOP_KIND = '02' ORDER BY SHOP_ID"
            );//商店列表

            this.addOpData("SHOP_CLASS_LIST", @"
                select code_no as [KEY],code_txt as [DESC] from SYSCOMMI 
				where comm_no = 'SHOP_CLASS' and code_no in ('01','02','03','04','05','06')
				order by code_no asc "
            );//商店列表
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
FROM GM_SAL_PRODUCT_GROUP M
WHERE 1=1 AND ISNULL(M.DEL_CD,0) <> 1
ORDER BY M.PRODUCT_GROUP_NO");
            return new MasterClass()
            {
                tableName = "GM_SAL_PRODUCT_GROUP",
                isNoDataFirstLoad = false,
                sQL = l_SQL.ToString().ToUpper(),
                keyField = new string[1] { "PRODUCT_GROUP_ID" },
                notNullField = new string[] { "PRODUCT_GROUP_ID", "PRODUCT_GROUP_NAME" },
                noEditButInsertField = new string[1] { "PRODUCT_GROUP_ID" },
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
                            ,M.QUANTITY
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
            public string PRODUCT_GROUP_NAME { get; set; }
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

        }

        void l_Master_Posted(object sender, PostedMsgEventArgs e)
        {
            Hashtable l_ht = new Hashtable();
            DBController l_dbc = new DBController();
            DataTable dt = new DataTable();
        }


        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {

            Dictionary<string, object> l_searchData = a_delta.oldRow;
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
            Dictionary<string, object> result = new Dictionary<string, object>();


            var YEAR = l_searchData["YEAR"].ToString() != "" ? l_searchData["YEAR"].ToString() : "";
            var STATUS = l_searchData["STATUS"].ToString() != "" ? l_searchData["STATUS"].ToString() : "";

            var MONTH_B = l_searchData["MONTH_B"].ToString() != "" ? l_searchData["MONTH_B"].ToString() : "";
            var MONTH_E = l_searchData["MONTH_E"].ToString() != "" ? l_searchData["MONTH_E"].ToString() : "";
            var DATE_B = l_searchData["DATE_B"].ToString() != "" ? DateTime.ParseExact(l_searchData["DATE_B"].ToString(), "ddd MMM dd yyyy", CultureInfo.InvariantCulture).ToString("yyyy-MM-dd") : "";
            var DATE_E = l_searchData["DATE_E"].ToString() != "" ? DateTime.ParseExact(l_searchData["DATE_E"].ToString(), "ddd MMM dd yyyy", CultureInfo.InvariantCulture).ToString("yyyy-MM-dd") : "";




            if(a_delta.name == "EXPORTDATA")
            {
                try
                {
                    string SQL = @"";

                    //依商品
                    if (STATUS == "1")
                    {
                        SQL = @"
    --依商品
    SELECT 
        PRODUCT_ID,
        PRODUCT_TYPE_NAME,
        PRODUCT_NAME,
        SUM(BAD_QTY) AS BAD_QTY,
        SUM(BAD_PRICE) AS BAD_PRICE
    FROM (
        SELECT 
            D.PRODUCT_ID,
            T.PRODUCT_TYPE_NAME,
            C.PRODUCT_NAME,
            -- 修改：直接使用 TRY_CAST，它能自動處理空字串和 NULL，避免數字與字串比較的錯誤
            ISNULL(TRY_CAST(BAD_QTY AS DECIMAL(18,2)), 0) AS BAD_QTY,
            ISNULL(TRY_CAST(BAD_PRICE AS DECIMAL(18,2)), 0) AS BAD_PRICE
        FROM GM_SAL_ORDER_REPLY_DETAIL D
        JOIN GM_SAL_ORDER_REPLY M ON D.ORDER_REPLY_ID = M.ORDER_REPLY_ID AND M.BAD_TYPE IS NOT NULL
        LEFT JOIN GM_SAL_PRODUCT C ON D.PRODUCT_ID = C.PRODUCT_ID  
        LEFT JOIN GM_SAL_PRODUCT_TYPE T ON T.PRODUCT_TYPE_ID = C.PRODUCT_TYPE
        LEFT JOIN GM_PUR_SHOP S ON M.SHOP_ID = S.SHOP_ID 
        WHERE S.SHOP_CLASS IN('01','02','03','04','05','06') 
          AND ISNULL(S.SHOP_NOT_ANALYZE,0) <> 1 
          AND 1=1  
    ) as a
    GROUP BY a.PRODUCT_ID, a.PRODUCT_NAME, a.PRODUCT_TYPE_NAME
    ORDER BY a.PRODUCT_ID ";
                    }
                    else if(STATUS == "0")//依訂單
                    {
                        SQL = @"
                          --依訂單
                    SELECT   BAD_TYPE AS BAD_TYPE,code_txt AS code_txt,count(*) AS COUNT
                     FROM 
                    GM_SAL_ORDER_REPLY M 
                     --JOIN GM_SAL_ORDER_REPLY M ON D.ORDER_REPLY_ID=M.ORDER_REPLY_ID AND M.BAD_TYPE IS NOT NULL
                     LEFT JOIN SYSCOMMI C ON M.BAD_TYPE=C.code_no  AND comm_no ='BAD_TYPE'
                     LEFT JOIN  GM_PUR_SHOP S ON M.SHOP_ID=S.SHOP_ID 
                     WHERE   S.SHOP_CLASS IN('01','02','03','04','05','06') AND ISNULL(S.SHOP_NOT_ANALYZE,0) <> 1 AND  1=1   
                     GROUP BY BAD_TYPE,code_txt
                     ORDER BY BAD_TYPE,code_txt ";
                    }


                    ht.Clear();

                    #region 查詢條件
                    string searchSQL = @"";
                    var dateYEAR = "";
                    if(YEAR != "")
                    {
                        //長度為4 表示為年
                        searchSQL += " AND (DATEPART(YEAR,M.CRT_DATE)) = @YEAR ";
                        dateYEAR = YEAR;
                        ht.Add("@YEAR", new StructureSQLParameter(YEAR, SqlDbType.NVarChar));
                    }
                    if(MONTH_B != "" && MONTH_E != "")
                    {
                        searchSQL += " AND M.CRT_DATE BETWEEN DATEADD(DAY,1-DAY(@MONTH_B),@MONTH_B) AND DATEADD(DAY, -1, DATEADD(MONTH, DATEDIFF(MONTH, 0, @MONTH_E) + 1, 0))";
                        dateYEAR = Convert.ToDateTime(MONTH_B).ToString("yyyy");
                        ht.Add("@MONTH_B", new StructureSQLParameter(MONTH_B, SqlDbType.DateTime));
                        ht.Add("@MONTH_E", new StructureSQLParameter(MONTH_E, SqlDbType.DateTime));
                    }
                    else if(MONTH_B != "")
                    {
                        searchSQL += " AND DATEADD(DAY,1-DAY(@MONTH_B),@MONTH_B) <= M.CRT_DATE";
                        dateYEAR = Convert.ToDateTime(MONTH_B).ToString("yyyy");
                        ht.Add("@MONTH_B", new StructureSQLParameter(MONTH_B, SqlDbType.DateTime));
                    }
                    else if(MONTH_E != "")
                    {
                        searchSQL += " AND DATEADD(DAY, -1, DATEADD(MONTH, DATEDIFF(MONTH, 0, @MONTH_E) + 1, 0)) >= M.CRT_DATE";
                        dateYEAR = Convert.ToDateTime(MONTH_E).ToString("yyyy");
                        ht.Add("@MONTH_E", new StructureSQLParameter(MONTH_E, SqlDbType.DateTime));
                    }
                    if(DATE_B != "")
                    {
                        searchSQL += " AND M.CRT_DATE >= @DATE_B";
                        dateYEAR = Convert.ToDateTime(DATE_B).ToString("yyyy");
                        ht.Add("@DATE_B", new StructureSQLParameter(DATE_B, SqlDbType.DateTime));
                    }
                    if(DATE_E != "")
                    {
                        searchSQL += " AND M.CRT_DATE <= @DATE_E";
                        dateYEAR = Convert.ToDateTime(DATE_E).ToString("yyyy");
                        ht.Add("@DATE_E", new StructureSQLParameter(DATE_E, SqlDbType.DateTime));
                    }


                    SQL = SQL.Replace("1=1", "1=1 " + searchSQL);
                    #endregion


                    DataTable l_dt = dbc.FillDataTable(SQL, ht);


                    XlsTool l_xlsTool = new XlsTool();
                    l_xlsTool.DataSource = l_dt;
                    l_xlsTool.isUseTemplate = true;
                    l_xlsTool.TemplateFileName = STATUS == "1" ? "客訴排行匯出範本(依商品).xlsx" : "客訴排行匯出範本(依訂單).xlsx";
                    l_xlsTool.SaveFileName = STATUS == "1" ? "客訴排行(依商品)" : "客訴排行(依訂單)";
                    l_xlsTool.isXlsColumns = false;
                    List<XlsColumn> l_cols = new List<XlsColumn>();

                    //依商品
                    if(STATUS == "1")
                    {
                        l_cols.Add(new XlsColumn("PRODUCT_TYPE_NAME", "商品分類"));
                        l_cols.Add(new XlsColumn("PRODUCT_NAME", "商品名稱"));
                        l_cols.Add(new XlsColumn("BAD_QTY", "總損壞重量(g)"));
                        l_cols.Add(new XlsColumn("BAD_PRICE", "總損壞金額"));
                    }
                    else
                    {
                        l_cols.Add(new XlsColumn("BAD_TYPE", "損壞類型代號"));
                        l_cols.Add(new XlsColumn("code_txt", "損壞類型名稱"));
                        l_cols.Add(new XlsColumn("COUNT", "訂單筆數"));
                    }



                    #region 自訂欄位值
                    List<XlsCustomCell> l_cells = new List<XlsCustomCell>();
                    //供應商名稱
                    if (YEAR != "")
                    {
                        l_cells.Add(new XlsCustomCell()
                        {
                            row_index = 2,
                            col_index = 1,
                            value = "搜尋區間：" + YEAR,
                            type = XlsColumnType.Text
                        });
                    }
                    else if (MONTH_B != "" && MONTH_E != "")
                    {
                        l_cells.Add(new XlsCustomCell()
                        {
                            row_index = 2,
                            col_index = 1,
                            value = "搜尋區間：" + MONTH_B + "~" + MONTH_E,
                            type = XlsColumnType.Text
                        });
                    }
                    else if (DATE_B != "" && DATE_E != "")
                    {
                        l_cells.Add(new XlsCustomCell()
                        {
                            row_index = 2,
                            col_index = 1,
                            value = "搜尋區間：" + DATE_B + "~" + DATE_E,
                            type = XlsColumnType.Text
                        });
                    }
                    //印表人
                    l_cells.Add(new XlsCustomCell()
                    {
                        row_index = 3,
                        col_index = 1,
                        value = "印表人：" + UserInfo.getUserInfo(HttpContext.Session).PASS_NO,
                        type = XlsColumnType.Text
                    });


                    //印表日期
                    l_cells.Add(new XlsCustomCell()
                    {
                        row_index = 3,
                        col_index = 3,
                        value = "印表日期：" + DateTime.Now.ToString("yyyy/MM/dd"),
                        type = XlsColumnType.Text
                    });
                    #endregion
                    #region Sheet 設定
                    string l_SheetName1 = "客訴排行";
                    l_xlsTool.XlsSheets.Add(new XlsSheet()
                    {
                        SheetName = l_SheetName1,
                        isCreateHeader = false,
                        XlsColumns = l_cols,
                        XlsCustomCells = l_cells,
                        StartPoint = new Point(1, 5)
                    });
                    #endregion
                    l_dt.TableName = l_SheetName1;
                    result.Add("MSG", doExpXlsResult(l_xlsTool, ReportKind.XLS));
                    result.Add("OK", "TRUE");
                    return new OkObjectResult(result);

                }
                catch(Exception ex)
                {
                    result.Add("FALSE", "TRUE");
                    //result.Add("MSG", ex);
                    result.Add("MSG", ex.ToString());
                    return new OkObjectResult(result);

                }
            }

            return this.doQuOther();
        }

    }
}
