/* 
  程式名稱: 商品資料基本檔
  系統代號: PLAED22
  作    者: 沈舜鴻
  日    期: 202/08/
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
using Newtonsoft.Json;
using System.Net;

namespace yumeisal.Areas.PLA.Controllers
{
	[Area(nameof(PLA))]
	public class PLAED22Controller : Controller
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
			HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: false, delete: false, save: false, search: true, copy: false, expXls: false);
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

	public class apiPLAED22Controller : MasterApiController, IApiController.M
	{

		private readonly IStringLocalizer _stringLocalizer;
		private IActionContextAccessor _actionContextAccessor;
		private IConfiguration _config;
		private IUrlHelper _urlHelper;

		public apiPLAED22Controller(IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
		{
			this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
			this._actionContextAccessor = actionContextAccessor;
			this._config = config;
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

		}

		[System.Web.Http.HttpPost]
		public IActionResult Insert([FromBody] DeltaMD a_dr)
		{
			Posting += l_Master_Posting;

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

			RefreshMasterData += l_Master_RefreshMasterData;
			return doPostResult(enStatus.Edit, a_dr);
		}

		public override MasterClass getMaster(ISession session)
		{
			//SQL必須加入1=1條件
			StringBuilder l_SQL = new StringBuilder();
			l_SQL.Append(@"   SELECT M.PRODUCT_ID,M.PRODUCT_NO,ISNULL(M.DISPLAY_NAME,M.PRODUCT_NAME) AS DISPLAY_NAME,M.PRODUCT_NAME,M.PART_ID 
                              FROM BTY_CMS_PRODUCT M
                              WHERE 1=1 AND M.PRODUCT_TYPE = '05' AND M.PART_ID IS NOT NULL
                              ORDER BY M.PRODUCT_ID");
			return new MasterClass()
			{
				tableName = "BTY_CMS_PRODUCT",
				isNoDataFirstLoad = false,
				sQL = l_SQL.ToString().ToUpper(),
				keyField = new string[1] { "PRODUCT_ID" },
				notNullField = new string[] { "PRODUCT_ID" },
				noEditButInsertField = new string[] { },
				noEditField = new string[] { },
				noCopyField = null,
				searchData = new SearchClass() { }
			};
		}

		public class SearchClass : ISearchClass
		{
			public string PRODUCT_NO { get; set; }
			public string PRODUCT_NAME { get; set; }
			public string PART_ID { get; set; }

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

			// 商品編號
			if (!string.IsNullOrEmpty(l_Search.PRODUCT_NO))
			{

				//  l_SQL = l_SQL + " AND (IsNull(V.VENDOR_NAME,S.SHOP_NAME) LIKE '%'+@NAME1+'%')";
				l_SQL = l_SQL + " AND (IsNull( M.PRODUCT_NO,'') LIKE '%'+@PRODUCT_NO+'%')";

				e.ht.Add("@PRODUCT_NO", new StructureSQLParameter(l_Search.PRODUCT_NO, SqlDbType.NVarChar));
			}
			// 商品名稱
			if (!string.IsNullOrEmpty(l_Search.PRODUCT_NAME))
			{

				//  l_SQL = l_SQL + " AND (IsNull(V.VENDOR_NAME,S.SHOP_NAME) LIKE '%'+@NAME1+'%')";
				l_SQL = l_SQL + " AND (IsNull( M.PRODUCT_NAME,'') LIKE '%'+@PRODUCT_NAME+'%')";

				e.ht.Add("@PRODUCT_NAME", new StructureSQLParameter(l_Search.PRODUCT_NAME, SqlDbType.NVarChar));
			}
			// 料號
			if (!string.IsNullOrEmpty(l_Search.PART_ID))
			{

				//  l_SQL = l_SQL + " AND (IsNull(V.VENDOR_NAME,S.SHOP_NAME) LIKE '%'+@NAME1+'%')";
				l_SQL = l_SQL + " AND (IsNull( M.PART_ID,0) LIKE '%' + @PART_ID +'%')";

				e.ht.Add("@PART_ID", new StructureSQLParameter(l_Search.PART_ID, SqlDbType.NVarChar));
			}
			e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1" + l_SQL);
		}

		void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
		{

		}
		private void l_Master_Posting(object sender, CancelMsgEventArgs e)
		{
			DBController dbController = new DBController(); //呼叫資料庫
			Hashtable ht = new Hashtable();
			//Dictionary<string, object> l_searchData = e.oldRow;
			//l_searchData = e.oldRow;

			if (e.status == enStatus.Insert)
			{

			}
			else if (e.status == enStatus.Edit)
			{

			}
		}


		//審核功能
		[System.Web.Http.HttpPost]
		public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
		{
			Dictionary<string, object> l_searchData = a_delta.oldRow;
			Hashtable ht = new Hashtable();
			DBController dbc = new DBController();
			Dictionary<string, object> result = new Dictionary<string, object>();

			if (a_delta.name == "GetCheck")
			{
				var msg = CallAPI();
				result.Add("OK", "TRUE");
				result.Add("MSG", "");
			}

			return new OkObjectResult(l_searchData);

		}

		public string CallAPI()
		{
			string _clientid = _config.GetValue<string>("ProgramPrj:Type");

			if (_clientid == "3")
			{
				return "1";
			}

			Hashtable ht = new Hashtable();
			DBController dbc = new DBController();

			var jsonText = "{}";
			WebClient client = new WebClient();
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
			client.Encoding = Encoding.UTF8;
			client.Headers.Add(HttpRequestHeader.ContentType, "application/json");
            //var api_response = Encoding.UTF8.GetString(client.UploadData("https://isn.sinon.com.tw/api/API_BTY_PRODUCT", "POST", Encoding.UTF8.GetBytes(jsonText)));
            // 測試用先註解isn.sinon.com.tw 假資料，騙過後面的程式
            var api_response = "{\"ReturnCode\":\"0000\", \"ReturnMsg\":\"測試模式假裝成功\"}";
            List<reponsed> msg = new List<reponsed>();

			msg = JsonConvert.DeserializeObject<List<reponsed>>(api_response);
			if (msg.Count > 0)
			{
				foreach (var item in msg)
				{
					string sql = @"select count(*)
from BTY_CMS_PRODUCT
where 1=1
and product_id = @product_id";

					ht.Clear();
					ht.Add("@product_id", new StructureSQLParameter(item.product_id, SqlDbType.NVarChar));
					string count = dbc.DbExecuteScalar_Str(sql, ht);

					if (Convert.ToInt16(count) > 0)
					{
						string _sql = @"UPDATE BTY_CMS_PRODUCT
SET organization_id =　@organization_id
,product_type = @product_type
,product_no = @product_no
,product_name = @product_name
,display_name = @display_name
,english_product_name = @english_product_name
,english_display_name = @english_display_name
,part_id = @part_id
,national_bar_code = @national_bar_code
,local_bar_code = @local_bar_code
,tax_type = @tax_type
,product_status = @product_status
,product_remark = @product_remark
,tr_id = 'ksi'
,tr_date = GETDATE()
 WHERE 1=1
 and product_id = @product_id";

						ht.Clear();
						ht.Add("@product_id", new StructureSQLParameter(item.product_id, SqlDbType.NVarChar));
						ht.Add("@organization_id", new StructureSQLParameter(item.organization_id, SqlDbType.NVarChar));
						ht.Add("@product_type", new StructureSQLParameter(item.product_type, SqlDbType.NVarChar));
						ht.Add("@product_no", new StructureSQLParameter(item.product_no, SqlDbType.NVarChar));
						ht.Add("@product_name", new StructureSQLParameter(item.product_name, SqlDbType.NVarChar));
						ht.Add("@display_name", new StructureSQLParameter(item.display_name, SqlDbType.NVarChar));
						ht.Add("@english_product_name", new StructureSQLParameter(item.english_product_name, SqlDbType.NVarChar));
						ht.Add("@english_display_name", new StructureSQLParameter(item.english_display_name, SqlDbType.NVarChar));
						ht.Add("@part_id", new StructureSQLParameter(item.part_id, SqlDbType.NVarChar));
						ht.Add("@national_bar_code", new StructureSQLParameter(item.national_bar_code, SqlDbType.NVarChar));
						ht.Add("@local_bar_code", new StructureSQLParameter(item.local_bar_code, SqlDbType.NVarChar));
						ht.Add("@tax_type", new StructureSQLParameter(item.tax_type, SqlDbType.NVarChar));
						ht.Add("@product_status", new StructureSQLParameter(item.product_status, SqlDbType.NVarChar));
						ht.Add("@product_remark", new StructureSQLParameter("", SqlDbType.NVarChar));
						ht.Add("@out_of_stock", new StructureSQLParameter("", SqlDbType.NVarChar));

						var msg1 = dbc.DbExecuteNonQuery(_sql, ht);

					}
					else
					{
						string _sql = @"INSERT INTO BTY_CMS_PRODUCT
(product_id,organization_id,product_type,product_no
,product_name,display_name,english_product_name,english_display_name
,part_id,national_bar_code,local_bar_code,tax_type,product_status
,product_remark,entry_id,entry_date,tr_id,tr_date
,out_of_stock,org_id)
VALUES
(@product_id,@organization_id,@product_type,@product_no
,@product_name,@display_name,@english_product_name,@english_display_name
,@part_id,@national_bar_code,@local_bar_code,@tax_type,@product_status
,@product_remark,'ksi',GETDATE(),'ksi',GETDATE()
,@out_of_stock,@organization_id)";

						ht.Clear();
						ht.Add("@product_id", new StructureSQLParameter(item.product_id, SqlDbType.NVarChar));
						ht.Add("@organization_id", new StructureSQLParameter(item.organization_id, SqlDbType.NVarChar));
						ht.Add("@product_type", new StructureSQLParameter(item.product_type, SqlDbType.NVarChar));
						ht.Add("@product_no", new StructureSQLParameter(item.product_no, SqlDbType.NVarChar));
						ht.Add("@product_name", new StructureSQLParameter(item.product_name, SqlDbType.NVarChar));
						ht.Add("@display_name", new StructureSQLParameter(item.display_name, SqlDbType.NVarChar));
						ht.Add("@english_product_name", new StructureSQLParameter(item.english_product_name, SqlDbType.NVarChar));
						ht.Add("@english_display_name", new StructureSQLParameter(item.english_display_name, SqlDbType.NVarChar));
						ht.Add("@part_id", new StructureSQLParameter(item.part_id, SqlDbType.NVarChar));
						ht.Add("@national_bar_code", new StructureSQLParameter(item.national_bar_code, SqlDbType.NVarChar));
						ht.Add("@local_bar_code", new StructureSQLParameter(item.local_bar_code, SqlDbType.NVarChar));
						ht.Add("@tax_type", new StructureSQLParameter(item.tax_type, SqlDbType.NVarChar));
						ht.Add("@product_status", new StructureSQLParameter(item.product_status, SqlDbType.NVarChar));
						ht.Add("@product_remark", new StructureSQLParameter("", SqlDbType.NVarChar));
						ht.Add("@out_of_stock", new StructureSQLParameter("", SqlDbType.NVarChar));

						var msg1 = dbc.DbExecuteNonQuery(_sql, ht);

					}

					

				}
			}

			return "0";
		}

		public class reponsed
		{
			public string product_id { get; set; }
			public string organization_id { get; set; }
			public string product_type { get; set; }
			public string product_no { get; set; }
			public string product_name { get; set; }
			public string display_name { get; set; }
			public string english_product_name { get; set; }
			public string english_display_name { get; set; }
			public string part_id { get; set; }
			public string national_bar_code { get; set; }
			public string local_bar_code { get; set; }
			public string tax_type { get; set; }
			public string product_status { get; set; }

		}

	}
}
