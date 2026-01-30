/* 
  程式名稱: 商品分析(報表)
  系統代號: PLAAQ03
  作    者: 廖才智
  日    期: 2023/02/18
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

	public class PLAAQ03Controller : Controller
	{
		public IActionResult Index()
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

	public class apiPLAAQ03Controller : MasterApiController, IApiController.MD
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
			
			this.addOpData("SHOP_LIST", @"SELECT '' AS [KEY],'請選擇' AS  [SHOP_NAME]
UNION ALL
SELECT CONVERT(varchar, SHOP_ID) [KEY], ISNULL(SHOP_BNAME,SHOP_NAME) [SHOP_NAME] FROM GM_PUR_SHOP 
WHERE (SHOP_KIND = '01' OR (SHOP_KIND ='02' AND SHOP_TYPE = '01'))AND SHOP_CLASS NOT IN ('07') "
);//商店列表
			this.addOpData("SHOP_TYPE_LIST", @"
                select code_no as [KEY],code_txt as [DESC] from SYSCOMMI 
				where comm_no = 'SHOP_CLASS' and code_no in ('01','02','03','04','05','06')
				order by code_no asc"
			);//店家分類列表
			this.addOpData("YEAR_LIST", @"
                select year(SHIP_DATE) as [key], year(SHIP_DATE) as [desc] from GM_PUR_ORDER_HEAD
					WHERE  year(SHIP_DATE) IS NOT NULL
					group by year(SHIP_DATE)"
            );//年分列表(有訂單的年份)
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
			if (!string.IsNullOrEmpty(l_Search.PRODUCT_GROUP_NAME))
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


		//審核功能
		[System.Web.Http.HttpPost]
		public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
		{

			Dictionary<string, object> l_searchData = a_delta.oldRow;
			Hashtable ht = new Hashtable();
			DBController dbc = new DBController();
			DBController dbc2 = new DBController();
			Dictionary<string, object> result = new Dictionary<string, object>();

			var YEAR = l_searchData["YEAR"] != null || l_searchData["YEAR"].ToString() != ""? l_searchData["YEAR"].ToString() : "";
			var MONTH_B = l_searchData["MONTH_B"].ToString() != "" ? l_searchData["MONTH_B"].ToString() : "";
			var MONTH_E = l_searchData["MONTH_E"].ToString() != "" ? l_searchData["MONTH_E"].ToString() : "";
			var DATE_B = l_searchData["DATE_B"].ToString() != "" ? DateTime.ParseExact(l_searchData["DATE_B"].ToString(), "ddd MMM dd yyyy", CultureInfo.InvariantCulture).ToString("yyyy-MM-dd") : "";
			var DATE_E = l_searchData["DATE_E"].ToString() != "" ? DateTime.ParseExact(l_searchData["DATE_E"].ToString(), "ddd MMM dd yyyy", CultureInfo.InvariantCulture).ToString("yyyy-MM-dd") : "";
			var SHOP_ID = l_searchData["SHOP_ID"].ToString() != "" ? l_searchData["SHOP_ID"].ToString() : "";
			var SHOP_TYPE = l_searchData["SHOP_TYPE"].ToString() != "" ? l_searchData["SHOP_TYPE"].ToString() : "";
			if(a_delta.name == "ShowProductChart")
			{
				string searchSQL = @"";
				string lastYearSearchSQL = @"";
				var dateYEAR = "";
				var lastdateYear = "";
				if(YEAR != "")
				{
					//長度為4 表示為年
					searchSQL += " AND (DATEPART(YEAR,OH.SHIP_DATE)) = @YEAR";
					lastYearSearchSQL += " AND (DATEPART(YEAR,OH.SHIP_DATE)) = (@YEAR-1)";
					dateYEAR = YEAR;
					lastdateYear = (Convert.ToInt16(YEAR) - 1).ToString();
					ht.Add("@YEAR", new StructureSQLParameter(YEAR, SqlDbType.NVarChar));
				}
				if(MONTH_B != "" && MONTH_E != "")
				{
					MONTH_B += "-01";
					MONTH_E += "-01";
					searchSQL += " AND OH.SHIP_DATE BETWEEN DATEFROMPARTS(YEAR(@MONTH_B),MONTH(@MONTH_B),1) AND DATEADD(DAY,0,EOMONTH(@MONTH_E))";
					lastYearSearchSQL += " AND OH.SHIP_DATE BETWEEN DATEADD(YEAR,-1,DATEFROMPARTS(YEAR(@MONTH_B),MONTH(@MONTH_B),1)) AND DATEADD(YEAR,-1,DATEADD(DAY,0,EOMONTH(@MONTH_E)))";
					dateYEAR = Convert.ToDateTime(MONTH_B).ToString("yyyy");
					lastdateYear = Convert.ToDateTime(MONTH_B).AddYears(-1).ToString("yyyy");
					ht.Add("@MONTH_B", new StructureSQLParameter(MONTH_B, SqlDbType.DateTime));
					ht.Add("@MONTH_E", new StructureSQLParameter(MONTH_E, SqlDbType.DateTime));
				}
				if(DATE_B != "")
				{
					searchSQL += " AND OH.SHIP_DATE >= @DATE_B";
					lastYearSearchSQL += " AND OH.SHIP_DATE >= DATEADD(YEAR,-1,@DATE_B)";
					dateYEAR = Convert.ToDateTime(DATE_B).ToString("yyyy");
					lastdateYear = Convert.ToDateTime(DATE_B).AddYears(-1).ToString("yyyy");
					ht.Add("@DATE_B", new StructureSQLParameter(DATE_B, SqlDbType.DateTime));
				}
				if(DATE_E != "")
				{
					searchSQL += " AND OH.SHIP_DATE <= @DATE_E";
					lastYearSearchSQL += " AND OH.SHIP_DATE >= DATEADD(YEAR,-1,@DATE_E)";
					dateYEAR = Convert.ToDateTime(DATE_E).ToString("yyyy");
					lastdateYear = Convert.ToDateTime(DATE_E).AddYears(-1).ToString("yyyy");
					ht.Add("@DATE_E", new StructureSQLParameter(DATE_E, SqlDbType.DateTime));
				}
				if(SHOP_ID != "")
				{
					searchSQL += " AND (OH.SHOP_ID = @SHOP_ID  OR FARTHER_ID = @SHOP_ID)";
					lastYearSearchSQL += "AND (OH.SHOP_ID = @SHOP_ID OR FARTHER_ID = @SHOP_ID)";
					ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));
				}
				if(SHOP_TYPE != "")
				{
					searchSQL += " AND SHOP.SHOP_CLASS = @SHOP_TYPE";
					lastYearSearchSQL += "AND SHOP.SHOP_CLASS = @SHOP_TYPE";
					ht.Add("@SHOP_TYPE", new StructureSQLParameter(SHOP_TYPE, SqlDbType.NVarChar));
				}
				string PRODUCT_SELL_SQL = @"
					SELECT OD.PRODUCT_ID,ISNULL(P.DISPLAY_NAME,P.PRODUCT_NAME) AS PRODUCT_NAME,SUM(ISNULL(OD.QTY_NEW,OD.QTY)) AS QTY FROM GM_PUR_ORDER_DETAIL OD
					JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = OD.PRODUCT_ID
					JOIN GM_PUR_ORDER_HEAD OH ON OH.ORDER_ID = OD.ORDER_ID
					JOIN GM_PUR_SHOP SHOP ON SHOP.SHOP_ID = OH.SHOP_ID
					WHERE 1=1 AND OH.STATUS IN ('20','90')
					AND SHOP.SHOP_CLASS NOT IN ('07')
					AND ISNULL(SHOP.SHOP_NOT_ANALYZE,0) <> 1
					GROUP BY OD.PRODUCT_ID,ISNULL(P.DISPLAY_NAME,P.PRODUCT_NAME)
					ORDER BY QTY DESC";
				//狀態： 已出貨、完成訂單
				PRODUCT_SELL_SQL = PRODUCT_SELL_SQL.Replace("1=1", "1=1" + searchSQL);
				DataTable PRODCUT_SELL = dbc.FillDataTable(PRODUCT_SELL_SQL, ht);

				string LASTYEAR_PRODUCT_SELL_SQL = @"
					SELECT OD.PRODUCT_ID,ISNULL(P.DISPLAY_NAME,P.PRODUCT_NAME) AS PRODUCT_NAME,SUM(ISNULL(OD.QTY_NEW,OD.QTY)) AS QTY FROM GM_PUR_ORDER_DETAIL OD
					JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = OD.PRODUCT_ID
					JOIN GM_PUR_ORDER_HEAD OH ON OH.ORDER_ID = OD.ORDER_ID
					JOIN GM_PUR_SHOP SHOP ON SHOP.SHOP_ID = OH.SHOP_ID
					WHERE 1=1 AND OH.STATUS IN ('20','90')
					AND SHOP.SHOP_CLASS NOT IN ('07')
					AND ISNULL(SHOP.SHOP_NOT_ANALYZE,0) <> 1
					GROUP BY OD.PRODUCT_ID,ISNULL(P.DISPLAY_NAME,P.PRODUCT_NAME)
					ORDER BY QTY DESC
";
				LASTYEAR_PRODUCT_SELL_SQL = LASTYEAR_PRODUCT_SELL_SQL.Replace("1=1", "1=1" + lastYearSearchSQL);
				DataTable LASTYEAR_PRODUCT_SELL = dbc2.FillDataTable(LASTYEAR_PRODUCT_SELL_SQL, ht);
				result.Add("PRODUCT_SELL", PRODCUT_SELL);
				result.Add("LASTYEAR_PRODUCT_SELL", LASTYEAR_PRODUCT_SELL);
				result.Add("YEAR", dateYEAR);
				result.Add("LASTYEAR", lastdateYear);
				return new OkObjectResult(JsonConvert.SerializeObject(result));
			}
			return this.doQuOther();
		}

	}
}
