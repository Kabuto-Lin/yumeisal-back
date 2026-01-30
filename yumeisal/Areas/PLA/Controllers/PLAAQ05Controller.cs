/* 
  程式名稱: 無再使用店家查詢
  系統代號: PLAAQ05
  作    者: 家弘
  日    期: 2026/01/21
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

	public class PLAAQ05Controller : Controller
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
			HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: false, delete: false, save: false, search: false, copy: false, expXls: true);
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

	public class apiPLAAQ05Controller : MasterApiController, IApiController.MD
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
			this.addOpData("SHOP_CLASS_LIST", @"
                select code_no as [KEY],code_txt as [DESC] from SYSCOMMI 
				where comm_no = 'SHOP_CLASS' and code_no in ('01','02','03','04','05','06')
				order by code_no asc"
			);//店家分類列表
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


		//查詢無再使用店家
		[System.Web.Http.HttpPost]
		public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
		{

			Dictionary<string, object> l_searchData = a_delta.oldRow;
			Hashtable ht = new Hashtable();
			DBController dbc = new DBController();
			Dictionary<string, object> result = new Dictionary<string, object>();

			var SHOP_CLASS = l_searchData["SHOP_CLASS"].ToString() != "" ? l_searchData["SHOP_CLASS"].ToString() : "";

			if(a_delta.name == "ShowProductChart")
			{
				string searchSQL = @"";
				
				if(SHOP_CLASS != "")
				{
					searchSQL += " AND SHOP.SHOP_CLASS = @SHOP_CLASS";
					ht.Add("@SHOP_CLASS", new StructureSQLParameter(SHOP_CLASS, SqlDbType.NVarChar));
				}

				// 查詢最後下單日與今日差額大於90天的店家
				string SHOP_UNUSED_SQL = @"
					SELECT 
						SHOP.SHOP_ID,
						SHOP.SHOP_NO,
						SHOP.SHOP_NAME,
						SHOP.SHOP_TEL,
						SHOP.SHOP_CLASS,
						CASE SHOP.SHOP_CLASS 
							WHEN '01' THEN '零售' 
							WHEN '02' THEN '經銷' 
							WHEN '03' THEN '連鎖餐廳' 
							WHEN '04' THEN '個人餐廳' 
							WHEN '05' THEN '飯店' 
							WHEN '06' THEN '其他' 
							ELSE '未分類' 
						END AS SHOP_CLASS_NAME,
						MAX(OH.SHIP_DATE) AS LAST_ORDER_DATE,
						DATEDIFF(DAY, MAX(OH.SHIP_DATE), CAST(GETDATE() AS DATE)) AS DAYS_SINCE_ORDER
					FROM GM_PUR_SHOP SHOP
					LEFT JOIN GM_PUR_ORDER_HEAD OH ON SHOP.SHOP_ID = OH.SHOP_ID 
						AND (OH.STATUS = '20' OR OH.STATUS = '90')
					WHERE SHOP.SHOP_KIND IN ('01', '02') 
						AND SHOP.SHOP_CLASS NOT IN ('07')
						AND ISNULL(SHOP.SHOP_NOT_ANALYZE, 0) <> 1
						AND 1=1
					GROUP BY SHOP.SHOP_ID, SHOP.SHOP_NO, SHOP.SHOP_NAME, SHOP.SHOP_TEL, SHOP.SHOP_CLASS
					HAVING DATEDIFF(DAY, MAX(OH.SHIP_DATE), CAST(GETDATE() AS DATE)) > 90
					ORDER BY DAYS_SINCE_ORDER DESC, SHOP.SHOP_NAME";

				SHOP_UNUSED_SQL = SHOP_UNUSED_SQL.Replace("1=1", "1=1" + searchSQL);
				DataTable SHOP_UNUSED = dbc.FillDataTable(SHOP_UNUSED_SQL, ht);

				result.Add("SHOP_UNUSED", SHOP_UNUSED);

				return new OkObjectResult(JsonConvert.SerializeObject(result));
			}

			if(a_delta.name == "EXPORTDATA")
			{
				try
				{
					string searchSQL = @"";
					
					if(SHOP_CLASS != "")
					{
						searchSQL += " AND SHOP.SHOP_CLASS = @SHOP_CLASS";
						ht.Add("@SHOP_CLASS", new StructureSQLParameter(SHOP_CLASS, SqlDbType.NVarChar));
					}

					string SQL = @"
						SELECT 
							SHOP.SHOP_NO AS SHOP_NO,
							SHOP.SHOP_NAME AS SHOP_NAME,
							SHOP.SHOP_TEL AS SHOP_TEL,
							MAX(OH.SHIP_DATE) AS LAST_ORDER_DATE,
							DATEDIFF(DAY, MAX(OH.SHIP_DATE), CAST(GETDATE() AS DATE)) AS DAYS_SINCE_ORDER
						FROM GM_PUR_SHOP SHOP
						LEFT JOIN GM_PUR_ORDER_HEAD OH ON SHOP.SHOP_ID = OH.SHOP_ID 
							AND (OH.STATUS = '20' OR OH.STATUS = '90')
						WHERE SHOP.SHOP_KIND IN ('01', '02') 
							AND SHOP.SHOP_CLASS NOT IN ('07')
							AND ISNULL(SHOP.SHOP_NOT_ANALYZE, 0) <> 1
							AND 1=1
						GROUP BY SHOP.SHOP_ID, SHOP.SHOP_NO, SHOP.SHOP_NAME, SHOP.SHOP_TEL, SHOP.SHOP_CLASS
						HAVING DATEDIFF(DAY, MAX(OH.SHIP_DATE), CAST(GETDATE() AS DATE)) > 90
						ORDER BY DAYS_SINCE_ORDER DESC, SHOP.SHOP_NAME";

					SQL = SQL.Replace("1=1", "1=1" + searchSQL);

					XlsTool l_xlsTool = new XlsTool();
					#region 自訂欄位值
					List<XlsCustomCell> l_cells = new List<XlsCustomCell>();
					//印表人
					l_cells.Add(new XlsCustomCell()
					{
						row_index = 2,
						col_index = 1,
						value = "印表人：" + UserInfo.getUserInfo(HttpContext.Session).PASS_NO,
						type = XlsColumnType.Text
					});

					//印表日期
					l_cells.Add(new XlsCustomCell()
					{
						row_index = 2,
						col_index = 4,
						value = "印表日期：" + DateTime.Now.ToString("yyyy/MM/dd"),
						type = XlsColumnType.Text
					});
					#endregion

					DataTable l_dt = dbc.FillDataTable(SQL, ht);

					l_xlsTool.DataSource = l_dt;
					l_xlsTool.isUseTemplate = false;
					l_xlsTool.SaveFileName = "無再使用店家查詢";
					l_xlsTool.isXlsColumns = true;

					List<XlsColumn> l_cols = new List<XlsColumn>();
					l_cols.Add(new XlsColumn("SHOP_NO", "店家編號"));
					l_cols.Add(new XlsColumn("SHOP_NAME", "店家名稱"));
					l_cols.Add(new XlsColumn("SHOP_TEL", "店家電話"));
					l_cols.Add(new XlsColumn("LAST_ORDER_DATE", "最後訂購日"));
					l_cols.Add(new XlsColumn("DAYS_SINCE_ORDER", "距今日期天數"));

					#region Sheet 設定
					string l_SheetName1 = "無再使用店家";
					l_xlsTool.XlsSheets.Add(new XlsSheet()
					{
						SheetName = l_SheetName1,
						isCreateHeader = true,
						XlsColumns = l_cols,
						XlsCustomCells = l_cells,
						StartPoint = new Point(1, 4)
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
					result.Add("MSG", ex.Message);
					return new OkObjectResult(result);

				}
			}

			return this.doQuOther();
		}

	}
}
