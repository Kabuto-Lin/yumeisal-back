/* 
  程式名稱: 營業額比較圖(報表)
  系統代號: PLAAQ01
  作    者: 陳慧倫
  日    期: 2023/05/08
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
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

    public class PLAAQ01Controller : Controller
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

    public class apiPLAAQ01Controller : MasterApiController, IApiController.MD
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

SELECT @YYYY_MAX= MAX(DATEPART(YEAR,SHIP_DATE))  FROM GM_PUR_ORDER_HEAD

SELECT @YYYY_MIN= MIN(DATEPART(YEAR,SHIP_DATE))  FROM GM_PUR_ORDER_HEAD

SELECT '' AS [KEY],'請選擇'AS [DESC]
UNION ALL

SELECT DISTINCT  CONVERT(varchar, DATEPART(YEAR,SHIP_DATE)) AS [KEY], 
CONVERT(varchar, DATEPART(YEAR,SHIP_DATE)) AS [DESC] FROM GM_PUR_ORDER_HEAD
WHERE DATEPART(YEAR,SHIP_DATE) between @YYYY_MIN+1 AND @YYYY_MAX

"
        );//年分

            this.addOpData("SHOP_LIST", @" SELECT '' AS [KEY],'請選擇' AS  [SHOP_NAME]
UNION ALL
SELECT CONVERT(varchar, SHOP_ID) [KEY], ISNULL(SHOP_BNAME,SHOP_NAME) [SHOP_NAME] FROM GM_PUR_SHOP 
WHERE (SHOP_KIND = '01' OR (SHOP_KIND ='02' AND SHOP_TYPE = '01'))AND SHOP_CLASS NOT IN ('07') "
            );//商店列表

            this.addOpData("SHOP_CLASS_LIST", @"
               	SELECT '' AS[KEY] ,'請選擇' AS[DESC] 
				UNION ALL
				 select code_no as [KEY],code_txt as [DESC] from SYSCOMMI 
				where comm_no = 'SHOP_CLASS' and code_no in ('01','02','03','04','05','06')
				order by [KEY] asc "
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
            var MONTH_B = l_searchData["MONTH_B"].ToString() != "" ? l_searchData["MONTH_B"].ToString() : "";
            var MONTH_E = l_searchData["MONTH_E"].ToString() != "" ? l_searchData["MONTH_E"].ToString() : "";
            var DATE_B = l_searchData["DATE_B"].ToString() != "" ? DateTime.ParseExact(l_searchData["DATE_B"].ToString(), "ddd MMM dd yyyy", CultureInfo.InvariantCulture).ToString("yyyy-MM-dd") : "";
            var DATE_E = l_searchData["DATE_E"].ToString() != "" ? DateTime.ParseExact(l_searchData["DATE_E"].ToString(), "ddd MMM dd yyyy", CultureInfo.InvariantCulture).ToString("yyyy-MM-dd") : "";

            var SHOP_ID = l_searchData["SHOP_ID"].ToString() != "" ? l_searchData["SHOP_ID"].ToString() : "";
            var SHOP_CLASS = l_searchData["SHOP_CLASS"].ToString() != "" ? l_searchData["SHOP_CLASS"].ToString() : "";

            //銷售額圖表
            if(a_delta.name == "ShowProductChart")
            {
                string searchSQL = @"";
                var dateYEAR = "";
                if(YEAR != "")
                {
                    //長度為4 表示為年
                    searchSQL += " AND (DATEPART(YEAR,M.SHIP_DATE)) = @YEAR";
                    dateYEAR = YEAR;
                    ht.Add("@YEAR", new StructureSQLParameter(YEAR, SqlDbType.NVarChar));
                }
                if(MONTH_B != "" && MONTH_E != "")
                {
                    searchSQL += " AND M.SHIP_DATE BETWEEN DATEADD(DAY,1-DAY(@MONTH_B),@MONTH_B) AND DATEADD(DAY, -1, DATEADD(MONTH, DATEDIFF(MONTH, 0, @MONTH_E) + 1, 0))";
                    dateYEAR = Convert.ToDateTime(MONTH_B).ToString("yyyy");
                    ht.Add("@MONTH_B", new StructureSQLParameter(MONTH_B, SqlDbType.DateTime));
                    ht.Add("@MONTH_E", new StructureSQLParameter(MONTH_E, SqlDbType.DateTime));
                }
                else if(MONTH_B != "")
                {
                    searchSQL += " AND DATEADD(DAY,1-DAY(@MONTH_B),@MONTH_B) <= M.SHIP_DATE";
                    dateYEAR = Convert.ToDateTime(MONTH_B).ToString("yyyy");
                    ht.Add("@MONTH_B", new StructureSQLParameter(MONTH_B, SqlDbType.DateTime));
                }
                else if(MONTH_E != "")
                {
                    searchSQL += " AND DATEADD(DAY, -1, DATEADD(MONTH, DATEDIFF(MONTH, 0, @MONTH_E) + 1, 0)) >= M.SHIP_DATE";
                    dateYEAR = Convert.ToDateTime(MONTH_E).ToString("yyyy");
                    ht.Add("@MONTH_E", new StructureSQLParameter(MONTH_E, SqlDbType.DateTime));
                }
                if(DATE_B != "")
                {
                    searchSQL += " AND M.SHIP_DATE >= @DATE_B";
                    dateYEAR = Convert.ToDateTime(DATE_B).ToString("yyyy");
                    ht.Add("@DATE_B", new StructureSQLParameter(DATE_B, SqlDbType.DateTime));
                }
                if(DATE_E != "")
                {
                    searchSQL += " AND M.SHIP_DATE <= @DATE_E";
                    dateYEAR = Convert.ToDateTime(DATE_E).ToString("yyyy");
                    ht.Add("@DATE_E", new StructureSQLParameter(DATE_E, SqlDbType.DateTime));
                }
                if(SHOP_ID != "")
                {
                    searchSQL += " AND (M.SHOP_ID = @SHOP_ID  OR FARTHER_ID = @SHOP_ID) ";
                    ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));
                }
                if(SHOP_CLASS != "")
                {
                    searchSQL += " AND D.SHOP_CLASS = @SHOP_CLASS";
                    ht.Add("@SHOP_CLASS", new StructureSQLParameter(SHOP_CLASS, SqlDbType.NVarChar));
                }
                string PRODUCT_SELL_SQL = @"
					   	select SHOP_CLASS AS SP, 
		                case SHOP_CLASS when '01' then '零售' when '02' then '經銷' when '03' then '連鎖餐廳' 
		                when '04' then '個人餐廳' when '05' then '飯店'  when '0' then '其他' end AS SHOP_CLASS,
		                sum(TAMT) AS TAMT
					  from(
					select SHOP_CLASS, M.TAMT/*,M.SHIP_DATE AS YEAR*/ from [GM_PUR_ORDER_HEAD] M 
					LEFT JOIN GM_PUR_SHOP D ON M.SHOP_ID=D.SHOP_ID
					WHERE D.SHOP_CLASS IN('01','02','03','04','05') AND  (M.STATUS='20' OR  M.STATUS='90') AND ISNULL(D.SHOP_NOT_ANALYZE,0) <> 1 AND 1=1
					UNION ALL SELECT '01' AS SHOP_CLASS,0 AS TAMT 
					  UNION ALL SELECT '02' AS SHOP_CLASS,0 AS TAMT 
					  UNION ALL SELECT '03' AS SHOP_CLASS,0 AS TAMT 
					  UNION ALL SELECT '04' AS SHOP_CLASS,0 AS TAMT 
					  UNION ALL SELECT '05' AS SHOP_CLASS,0 AS TAMT 
                      UNION ALL SELECT '06' AS SHOP_CLASS,0 AS TAMT 
					)as a
					group by SHOP_CLASS
					 ORDER BY SP,TAMT  ";
                //狀態： 已出貨、完成訂單
                PRODUCT_SELL_SQL = PRODUCT_SELL_SQL.Replace("AND 1=1", "AND 1=1" + searchSQL);
                DataTable PRODCUT_SELL = dbc.FillDataTable(PRODUCT_SELL_SQL, ht);

                result.Add("PRODUCT_SELL", PRODCUT_SELL);

                result.Add("YEAR", dateYEAR);


                //上一年度
                #region 上一年度查詢條件
                ht.Clear();
                if(YEAR != "")
                {
                    //長度為4 表示為年
                    searchSQL += " AND (DATEPART(YEAR,M.SHIP_DATE)) = @YEAR";
                    dateYEAR = YEAR;
                    ht.Add("@YEAR", new StructureSQLParameter(Int16.Parse(YEAR) - 1, SqlDbType.NVarChar));
                }
                if(MONTH_B != "" && MONTH_E != "")
                {
                    string[] sArray = MONTH_B.Split('-');
                    sArray[0] = (Int16.Parse(sArray[0]) - 1).ToString();
                    MONTH_B = sArray[0] + "-" + sArray[1];

                    string[] sArray2 = MONTH_E.Split('-');
                    sArray2[0] = (Int16.Parse(sArray2[0]) - 1).ToString();
                    MONTH_E = sArray2[0] + "-" + sArray2[1];

                    searchSQL += " AND M.SHIP_DATE BETWEEN DATEADD(DAY,1-DAY(@MONTH_B),@MONTH_B) AND DATEADD(DAY, -1, DATEADD(MONTH, DATEDIFF(MONTH, 0, @MONTH_E) + 1, 0))";
                    dateYEAR = Convert.ToDateTime(MONTH_B).ToString("yyyy");
                    ht.Add("@MONTH_B", new StructureSQLParameter(MONTH_B, SqlDbType.DateTime));
                    ht.Add("@MONTH_E", new StructureSQLParameter(MONTH_E, SqlDbType.DateTime));
                }
                else if(MONTH_B != "")
                {
                    string[] sArray = MONTH_B.Split('-');
                    sArray[0] = (Int16.Parse(sArray[0]) - 1).ToString();
                    MONTH_B = sArray[0] + "-" + sArray[1];

                    searchSQL += " AND DATEADD(DAY,1-DAY(@MONTH_B),@MONTH_B) <= M.SHIP_DATE";
                    dateYEAR = Convert.ToDateTime(MONTH_B).ToString("yyyy");
                    ht.Add("@MONTH_B", new StructureSQLParameter(MONTH_B, SqlDbType.DateTime));
                }
                else if(MONTH_E != "")
                {
                    string[] sArray2 = MONTH_E.Split('-');
                    sArray2[0] = (Int16.Parse(sArray2[0]) - 1).ToString();
                    MONTH_E = sArray2[0] + "-" + sArray2[1];

                    searchSQL += " AND DATEADD(DAY, -1, DATEADD(MONTH, DATEDIFF(MONTH, 0, @MONTH_E) + 1, 0)) >= M.SHIP_DATE";
                    dateYEAR = Convert.ToDateTime(MONTH_E).ToString("yyyy");
                    ht.Add("@MONTH_E", new StructureSQLParameter(MONTH_E, SqlDbType.DateTime));
                }
                if(DATE_B != "")
                {
                    string[] sArray = DATE_B.Split('-');
                    sArray[0] = (Int16.Parse(sArray[0]) - 1).ToString();
                    DATE_B = sArray[0] + "-" + sArray[1] + "-" + sArray[2];

                    searchSQL += " AND M.SHIP_DATE >= @DATE_B";
                    dateYEAR = Convert.ToDateTime(DATE_B).ToString("yyyy");
                    ht.Add("@DATE_B", new StructureSQLParameter(DATE_B, SqlDbType.DateTime));
                }
                if(DATE_E != "")
                {
                    string[] sArray = DATE_E.Split('-');
                    sArray[0] = (Int16.Parse(sArray[0]) - 1).ToString();
                    DATE_E = sArray[0] + "-" + sArray[1] + "-" + sArray[2];

                    searchSQL += " AND M.SHIP_DATE <= @DATE_E";
                    dateYEAR = Convert.ToDateTime(DATE_E).ToString("yyyy");
                    ht.Add("@DATE_E", new StructureSQLParameter(DATE_E, SqlDbType.DateTime));
                }
                if(SHOP_ID != "")
                {
                    searchSQL += " AND (M.SHOP_ID = @SHOP_ID OR FARTHER_ID = @SHOP_ID) ";
                    ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));
                }
                if(SHOP_CLASS != "")
                {
                    searchSQL += " AND D.SHOP_CLASS = @SHOP_CLASS";
                    ht.Add("@SHOP_CLASS", new StructureSQLParameter(SHOP_CLASS, SqlDbType.NVarChar));
                }
                #endregion
                DataTable PRODCUT_SELL2 = dbc.FillDataTable(PRODUCT_SELL_SQL, ht);
                result.Add("PRODUCT_SELL_OLD", PRODCUT_SELL2);


                return new OkObjectResult(JsonConvert.SerializeObject(result));
            }


            if(a_delta.name == "EXPORTDATA")
            {
                try
                {

                    string SQL = @"
                     SELECT LAST_YEAR.ALL_SHOP_NAME,ALL_BNAME, LAST_YEAR.TAMT  AS OLD_YEAR,NOW_YEAR.TAMT AS NOW_YEAR
                    FROM (SELECT 
					O.ALL_SHOP_NAME,O.ALL_BNAME,sum(TAMT) AS TAMT 
					from [GM_PUR_ORDER_HEAD] M 
					LEFT JOIN GM_PUR_SHOP D ON M.SHOP_ID=D.SHOP_ID
					LEFT JOIN (
					SELECT C.SHOP_ID,C.SHOP_NAME,C.FATHER_ID,C.ALL_SHOP_NAME,C.ALL_BNAME FROM(
					SELECT A.SHOP_ID,A.SHOP_NAME,A.FATHER_ID,B.ALL_SHOP_NAME,B.ALL_BNAME FROM(
					SELECT SHOP_ID,SHOP_NAME,FARTHER_ID ,
					case isnull(FARTHER_ID,'000') when '000' then SHOP_ID  else FARTHER_ID end AS FATHER_ID
					FROM GM_PUR_SHOP
					 ) A
					 LEFT JOIN (SELECT SHOP_ID,SHOP_NAME AS ALL_SHOP_NAME,SHOP_BNAME AS ALL_BNAME FROM GM_PUR_SHOP ) B ON B.SHOP_ID=A.FATHER_ID) C
                ) O　 ON O.SHOP_ID = M.SHOP_ID
				WHERE D.SHOP_CLASS IN('01','02','03','04','05','06') AND  (M.STATUS='20' OR  M.STATUS='90') 
					AND ISNULL(D.SHOP_NOT_ANALYZE,0) <> 1 AND 2=2
					GROUP BY ALL_SHOP_NAME,ALL_BNAME
					) LAST_YEAR, 
					
					(SELECT 
					O.ALL_SHOP_NAME,sum(TAMT) AS TAMT 
					from [GM_PUR_ORDER_HEAD] M 
					LEFT JOIN GM_PUR_SHOP D ON M.SHOP_ID=D.SHOP_ID
					LEFT JOIN (
					SELECT C.SHOP_ID,C.SHOP_NAME,C.FATHER_ID,C.ALL_SHOP_NAME,C.ALL_BNAME FROM(
					SELECT A.SHOP_ID,A.SHOP_NAME,A.FATHER_ID,B.ALL_SHOP_NAME,B.ALL_BNAME FROM(
					SELECT SHOP_ID,SHOP_NAME,FARTHER_ID ,
					case isnull(FARTHER_ID,'000') when '000' then SHOP_ID  else FARTHER_ID end AS FATHER_ID
					FROM GM_PUR_SHOP
					 ) A
					 LEFT JOIN (SELECT SHOP_ID,SHOP_NAME AS ALL_SHOP_NAME,SHOP_BNAME AS ALL_BNAME FROM GM_PUR_SHOP ) B ON B.SHOP_ID=A.FATHER_ID) C
                ) O　 ON O.SHOP_ID = M.SHOP_ID
				WHERE D.SHOP_CLASS IN('01','02','03','04','05','06') AND  (M.STATUS='20' OR  M.STATUS='90') 
					AND ISNULL(D.SHOP_NOT_ANALYZE,0) <> 1 AND 1=1
					GROUP BY ALL_SHOP_NAME,ALL_BNAME
					) NOW_YEAR
                    WHERE NOW_YEAR.ALL_SHOP_NAME = LAST_YEAR.ALL_SHOP_NAME
                    --AND S2.year = S1.year -1
                    ORDER BY NOW_YEAR DESC
                      ";
                    ht.Clear();
                    string searchSQL = @"";
                    var dateYEAR = "";


                    #region 查詢條件


                    if(YEAR != "")
                    {
                        //長度為4 表示為年
                        searchSQL += " AND (DATEPART(YEAR,M.SHIP_DATE)) = @YEAR";
                        dateYEAR = YEAR;
                        ht.Add("@YEAR", new StructureSQLParameter(YEAR, SqlDbType.NVarChar));
                    }
                    if(MONTH_B != "" && MONTH_E != "")
                    {
                        searchSQL += " AND M.SHIP_DATE BETWEEN DATEADD(DAY,1-DAY(@MONTH_B),@MONTH_B) AND DATEADD(DAY, -1, DATEADD(MONTH, DATEDIFF(MONTH, 0, @MONTH_E) + 1, 0))";
                        dateYEAR = Convert.ToDateTime(MONTH_B).ToString("yyyy");
                        ht.Add("@MONTH_B", new StructureSQLParameter(MONTH_B, SqlDbType.DateTime));
                        ht.Add("@MONTH_E", new StructureSQLParameter(MONTH_E, SqlDbType.DateTime));
                    }
                    else if(MONTH_B != "")
                    {
                        searchSQL += " AND DATEADD(DAY,1-DAY(@MONTH_B),@MONTH_B) <= M.SHIP_DATE";
                        dateYEAR = Convert.ToDateTime(MONTH_B).ToString("yyyy");
                        ht.Add("@MONTH_B", new StructureSQLParameter(MONTH_B, SqlDbType.DateTime));
                    }
                    else if(MONTH_E != "")
                    {
                        searchSQL += " AND DATEADD(DAY, -1, DATEADD(MONTH, DATEDIFF(MONTH, 0, @MONTH_E) + 1, 0)) >= M.SHIP_DATE";
                        dateYEAR = Convert.ToDateTime(MONTH_E).ToString("yyyy");
                        ht.Add("@MONTH_E", new StructureSQLParameter(MONTH_E, SqlDbType.DateTime));
                    }
                    if(DATE_B != "")
                    {
                        searchSQL += " AND M.SHIP_DATE >= @DATE_B";
                        dateYEAR = Convert.ToDateTime(DATE_B).ToString("yyyy");
                        ht.Add("@DATE_B", new StructureSQLParameter(DATE_B, SqlDbType.DateTime));
                    }
                    if(DATE_E != "")
                    {
                        searchSQL += " AND M.SHIP_DATE <= @DATE_E";
                        dateYEAR = Convert.ToDateTime(DATE_E).ToString("yyyy");
                        ht.Add("@DATE_E", new StructureSQLParameter(DATE_E, SqlDbType.DateTime));
                    }
                    if(SHOP_ID != "")
                    {
                        searchSQL += " AND (M.SHOP_ID = @SHOP_ID OR FARTHER_ID = @SHOP_ID) ";
                        ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));
                    }
                    if(SHOP_CLASS != "")
                    {
                        searchSQL += " AND D.SHOP_CLASS = @SHOP_CLASS";
                        ht.Add("@SHOP_CLASS", new StructureSQLParameter(SHOP_CLASS, SqlDbType.NVarChar));
                    }
                    #endregion
                    SQL = SQL.Replace("1=1", "1=1 " + searchSQL);

                    XlsTool l_xlsTool = new XlsTool();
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
                        col_index = 4,
                        value = "印表日期：" + DateTime.Now.ToString("yyyy/MM/dd"),
                        type = XlsColumnType.Text
                    });
                    #endregion

                    searchSQL = @"";
                    #region 查詢條件OLD_LAST YEAR
                    if(YEAR != "")
                    {
                        //長度為4 表示為年
                        searchSQL += " AND (DATEPART(YEAR,M.SHIP_DATE)) = @YEAR2";
                        dateYEAR = YEAR;
                        ht.Add("@YEAR2", new StructureSQLParameter(Int16.Parse(YEAR) - 1, SqlDbType.NVarChar));
                    }
                    if(MONTH_B != "" && MONTH_E != "")
                    {
                        string[] sArray = MONTH_B.Split('-');
                        sArray[0] = (Int16.Parse(sArray[0]) - 1).ToString();
                        MONTH_B = sArray[0] + "-" + sArray[1];

                        string[] sArray2 = MONTH_E.Split('-');
                        sArray2[0] = (Int16.Parse(sArray2[0]) - 1).ToString();
                        MONTH_E = sArray2[0] + "-" + sArray2[1];

                        searchSQL += " AND M.SHIP_DATE BETWEEN DATEADD(DAY,1-DAY(@MONTH_B2),@MONTH_B2) AND DATEADD(DAY, -1, DATEADD(MONTH, DATEDIFF(MONTH, 0, @MONTH_E2) + 1, 0))";
                        dateYEAR = Convert.ToDateTime(MONTH_B).ToString("yyyy");
                        ht.Add("@MONTH_B2", new StructureSQLParameter(MONTH_B, SqlDbType.DateTime));
                        ht.Add("@MONTH_E2", new StructureSQLParameter(MONTH_E, SqlDbType.DateTime));
                    }
                    else if(MONTH_B != "")
                    {
                        string[] sArray = MONTH_B.Split('-');
                        sArray[0] = (Int16.Parse(sArray[0]) - 1).ToString();
                        MONTH_B = sArray[0] + "-" + sArray[1];

                        searchSQL += " AND DATEADD(DAY,1-DAY(@MONTH_B2),@MONTH_B2) <= M.SHIP_DATE";
                        dateYEAR = Convert.ToDateTime(MONTH_B).ToString("yyyy");
                        ht.Add("@MONTH_B2", new StructureSQLParameter(MONTH_B, SqlDbType.DateTime));
                    }
                    else if(MONTH_E != "")
                    {
                        string[] sArray2 = MONTH_E.Split('-');
                        sArray2[0] = (Int16.Parse(sArray2[0]) - 1).ToString();
                        MONTH_E = sArray2[0] + "-" + sArray2[1];

                        searchSQL += " AND DATEADD(DAY, -1, DATEADD(MONTH, DATEDIFF(MONTH, 0, @MONTH_E2) + 1, 0)) >= M.SHIP_DATE";
                        dateYEAR = Convert.ToDateTime(MONTH_E).ToString("yyyy");
                        ht.Add("@MONTH_E2", new StructureSQLParameter(MONTH_E, SqlDbType.DateTime));
                    }
                    if(DATE_B != "")
                    {
                        string[] sArray = DATE_B.Split('-');
                        sArray[0] = (Int16.Parse(sArray[0]) - 1).ToString();
                        DATE_B = sArray[0] + "-" + sArray[1] + "-" + sArray[2];

                        searchSQL += " AND M.SHIP_DATE >= @DATE_B2";
                        dateYEAR = Convert.ToDateTime(DATE_B).ToString("yyyy");
                        ht.Add("@DATE_B2", new StructureSQLParameter(DATE_B, SqlDbType.DateTime));
                    }
                    if(DATE_E != "")
                    {
                        string[] sArray = DATE_E.Split('-');
                        sArray[0] = (Int16.Parse(sArray[0]) - 1).ToString();
                        DATE_E = sArray[0] + "-" + sArray[1] + "-" + sArray[2];

                        searchSQL += " AND M.SHIP_DATE <= @DATE_E2";
                        dateYEAR = Convert.ToDateTime(DATE_E).ToString("yyyy");
                        ht.Add("@DATE_E2", new StructureSQLParameter(DATE_E, SqlDbType.DateTime));
                    }
                    if(SHOP_ID != "")
                    {
                        searchSQL += " AND (M.SHOP_ID = @SHOP_ID2 OR FARTHER_ID = @SHOP_ID2) ";
                        ht.Add("@SHOP_ID2", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));
                    }
                    if(SHOP_CLASS != "")
                    {
                        searchSQL += " AND D.SHOP_CLASS = @SHOP_CLASS2";
                        ht.Add("@SHOP_CLASS2", new StructureSQLParameter(SHOP_CLASS, SqlDbType.NVarChar));
                    }
                    #endregion
                    SQL = SQL.Replace("2=2", "2=2 " + searchSQL);


                    DataTable l_dt = dbc.FillDataTable(SQL, ht);

                    l_xlsTool.DataSource = l_dt;
                    l_xlsTool.isUseTemplate = true;
                    l_xlsTool.TemplateFileName = "營業額比較表匯出範本.xlsx";
                    l_xlsTool.SaveFileName = "營業額比較表";
                    l_xlsTool.isXlsColumns = false;

                    List<XlsColumn> l_cols = new List<XlsColumn>();
                    l_cols.Add(new XlsColumn("ALL_SHOP_NAME", "客戶名稱"));
                    l_cols.Add(new XlsColumn("ALL_BNAME", "餐廳名稱"));
                    l_cols.Add(new XlsColumn("OLD_YEAR", "上年度營業額"));
                    l_cols.Add(new XlsColumn("NOW_YEAR", "本年度營業額"));


                    #region Sheet 設定
                    string l_SheetName1 = "營業額比較表";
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
                    result.Add("FALSE", "FALSE");
                    result.Add("MSG", ex);
                    return new OkObjectResult(result);

                }
            }

            return this.doQuOther();
        }

    }
}
