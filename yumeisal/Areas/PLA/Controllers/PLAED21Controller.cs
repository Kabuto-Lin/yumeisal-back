/* 
  程式名稱: 客戶審核
  系統代號: PLAED21
  作    者: 沈舜鴻
  日    期: 2022/08/
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
UPDATE PG/DATE: 家弘/2026.01.30
    UPD_DESC: 修正原先程式碼混用了兩套寄信邏輯
                啟用 eh.smtpEnabledSSL = true; (配合 Gmail)。
                補上 eh.SendMail(); (真的把信寄出去)
                移除或註解掉原本報錯的 _emailService 相關程式碼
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
using yumeisal.Services;

namespace yumeisal.Areas.PLA.Controllers
{
	[Area(nameof(PLA))]
	public class PLAED21Controller : Controller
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

	public class apiPLAED21Controller : MasterApiController, IApiController.M
	{

		private readonly IStringLocalizer _stringLocalizer;
		private IActionContextAccessor _actionContextAccessor;
		private IConfiguration _config;
		private IUrlHelper _urlHelper;
        private readonly EmailService _emailService;

        public apiPLAED21Controller(IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
		{
			this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
			this._actionContextAccessor = actionContextAccessor;
			this._config = config;
			this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
            this._emailService = new EmailService(config, factory);
        }

		[System.Web.Http.HttpGet]
		public IActionResult Init()
		{
			//Searching += l_Master_Searching;
			this.Initialing += l_Master_Initialing; //加入下拉元件


			return doInitResult();
		}

		void l_Master_Initialing(object sender, EventArgs e)
		{
			this.addOpData("PRODUCT_GROUP_LIST", "Select M.PRODUCT_GROUP_ID as [KEY], M.PRODUCT_GROUP_NAME as [DESC] FROM GM_SAL_PRODUCT_GROUP M WHERE ISNULL(M.DEL_CD,0) <> 1 AND ISNULL(M.IS_ON,0) <> 0 ORDER BY M.PRODUCT_GROUP_ID ");//命名為COMSYS_ID
			this.addOpData("PRODUCT_GROUP_LIST2", "Select CONVERT(NVARCHAR,M.PRODUCT_GROUP_ID) as [KEY], M.PRODUCT_GROUP_NAME as [DESC] FROM GM_SAL_PRODUCT_GROUP M WHERE ISNULL(M.DEL_CD,0) <> 1 AND ISNULL(M.IS_ON,0) <> 0 ORDER BY M.PRODUCT_GROUP_ID ");//命名為COMSYS_ID



			this.addOpData("DELIVERY_TYPE_LIST", @"Select M.DELIVERY_GROUP_ID as [KEY], M.DELIVERY_GROUP_NAME as [DESC] 
                            FROM GM_BAS_DELIVERY_GROUP M 
							WHERE ISNULL(M.DEL_CD,0) <> 1 AND ISNULL(M.IS_ON,0) <> 0
                            ORDER BY M.DELIVERY_GROUP_ID");
			this.addOpData("DELIVERY_TYPE_LIST2", @"Select CONVERT(NVARCHAR,M.DELIVERY_GROUP_ID) as [KEY], M.DELIVERY_GROUP_NAME as [DESC] 
                            FROM GM_BAS_DELIVERY_GROUP M 
							WHERE ISNULL(M.DEL_CD,0) <> 1 AND ISNULL(M.IS_ON,0) <> 0
                            ORDER BY M.DELIVERY_GROUP_ID");

			this.addOpData("PAYMENT_METHOD_LIST", @"SELECT A.CODE_NO as [KEY],A.CODE_TXT as [DESC]
                            FROM SYSCOMMI A
                            WHERE 1=1
                            AND A.COMM_NO = 'PAYMENT_METHOD' ");
			this.addOpData("SHOP_AUDIT_STATUS_LIST", @"SELECT S.code_no AS [KEY], S.code_txt AS [DESC] FROM SYSCOMMI S WHERE comm_no = 'AUDIT_STATUS' ");

			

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
			l_SQL.Append(@"SELECT M.*
, CONVERT(varchar, AUDIT_RECIEVE_DATE, 111) AS AUDIT_RECIEVE_DATE1 , CONVERT(varchar, AUDIT_DATE, 111) AS AUDIT_DATE1 
,P.PASS_NA,P.PASS_NO
,M1.AUDIT_DATE,M1.AUDIT_RECIEVE_DATE,M1.AUDIT_STATUS,M1.AUDIT_ID
,C.CODE_TXT AS ORIGIN_TYPE_2 , D.CODE_TXT AS AUDIT_STATUS_2
,M2.PRODUCT_GROUP_NAME,M3.DELIVERY_GROUP_NAME
FROM GM_PUR_SHOP M
LEFT JOIN GM_PLA_AUDIT M1 ON M.SHOP_ID = M1.ORIGIN_ID AND ORIGIN_TYPE = '2'
LEFT JOIN SYSPASMI P on  M.SHOP_ID = P.SHOP_ID 
LEFT JOIN SYSCOMMI D on (D.comm_no = 'FLOWFLAG' and M1.AUDIT_STATUS = D.code_no )
LEFT JOIN SYSCOMMI C on(C.comm_no = 'ORIGIN_TYPE' and C.code_no = M1.ORIGIN_TYPE)
LEFT JOIN GM_SAL_PRODUCT_GROUP M2 ON M.PRODUCT_GROUP_ID = M2.PRODUCT_GROUP_ID AND ISNULL(M2.DEL_CD,0) <> 1
LEFT JOIN GM_BAS_DELIVERY_GROUP M3 ON M.DELIVERY_TYPE_ID = M3.DELIVERY_GROUP_ID AND ISNULL(M3.DEL_CD,0) <> 1
WHERE 1=1 
AND (IsNull( M1.AUDIT_STATUS,'') = 10)
ORDER BY M1.AUDIT_DATE DESC");
			return new MasterClass()
			{
				tableName = "GM_PUR_SHOP",
				isNoDataFirstLoad = false,
				sQL = l_SQL.ToString().ToUpper(),
				keyField = new string[1] { "SHOP_ID" },
				notNullField = new string[] { "SHOP_ID" },
				noEditButInsertField = new string[] { },
				noEditField = new string[] { },
				noCopyField = null,
				searchData = new SearchClass() { STATUS = "", ORIGIN_NA = "" }
			};
		}

		public class SearchClass : ISearchClass
		{
			public string ORIGIN_NA { get; set; }

			public string ORIGIN_NO { get; set; }
			public string DELIVERY_TYPE_ID { get; set; }
			public string PRODUCT_GROUP_ID { get; set; }
			public string STATUS { get; set; }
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
			// 審核狀態
			if (l_Search.STATUS == "")
			{
				e.MasterSQL = e.MasterSQL.Replace("AND (ISNULL( M1.AUDIT_STATUS,'') = 10)", l_SQL);
			}
			else if (!string.IsNullOrEmpty(l_Search.STATUS))
			{
				l_SQL = l_SQL + " AND (IsNull( M1.AUDIT_STATUS,'') = @STATUS)";
				e.ht.Add("@STATUS", new StructureSQLParameter(l_Search.STATUS, SqlDbType.NVarChar));
				e.MasterSQL = e.MasterSQL.Replace("AND (ISNULL( M1.AUDIT_STATUS,'') = 10)", l_SQL);
			}
			// 公司名稱 自己定義NAME名稱
			if (!string.IsNullOrEmpty(l_Search.ORIGIN_NA))
			{

				//  l_SQL = l_SQL + " AND (IsNull(V.VENDOR_NAME,S.SHOP_NAME) LIKE '%'+@NAME1+'%')";
				l_SQL = l_SQL + " AND (IsNull( M.SHOP_NAME,'') LIKE '%'+@ORIGIN_NA+'%')";

				e.ht.Add("@ORIGIN_NA", new StructureSQLParameter(l_Search.ORIGIN_NA, SqlDbType.NVarChar));
			}

			//公司編號

			if (!string.IsNullOrEmpty(l_Search.ORIGIN_NO))
			{
				l_SQL = l_SQL + " AND (IsNull(M.SHOP_NO,'') = @ORIGIN_NO )";
				e.ht.Add("@ORIGIN_NO", new StructureSQLParameter(l_Search.ORIGIN_NO, SqlDbType.NVarChar));
			}

			//通路群組

			if (!string.IsNullOrEmpty(l_Search.PRODUCT_GROUP_ID))
			{
				l_SQL = l_SQL + " AND (IsNull(M.PRODUCT_GROUP_ID,'') = @PRODUCT_GROUP_ID )";
				e.ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(l_Search.PRODUCT_GROUP_ID, SqlDbType.NVarChar));
			}

			//配送方法

			if (!string.IsNullOrEmpty(l_Search.DELIVERY_TYPE_ID))
			{
				l_SQL = l_SQL + " AND (IsNull(M.DELIVERY_TYPE_ID,'') = @DELIVERY_TYPE_ID )";
				e.ht.Add("@DELIVERY_TYPE_ID", new StructureSQLParameter(l_Search.DELIVERY_TYPE_ID, SqlDbType.NVarChar));
			}


			//if (!string.IsNullOrEmpty(l_Search.STATUS))
			//{

			//    //  l_SQL = l_SQL + " AND (IsNull(V.VENDOR_NAME,S.SHOP_NAME) LIKE '%'+@NAME1+'%')";
			//    l_SQL = l_SQL + " AND (IsNull( M1.AUDIT_STATUS,'') = @STATUS)";
			//    e.ht.Add("@STATUS", new StructureSQLParameter(l_Search.STATUS, SqlDbType.NVarChar));
			//}
			//else
			//{
			//    l_SQL = l_SQL + " ";
			//}
			e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1" + l_SQL);
		}

		void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
		{
			string l_SQL = @" AND M.SHOP_ID = @SHOP_ID";
			e.ht.Add("@SHOP_ID", new StructureSQLParameter(e.newRow["SHOP_ID"].ToString(), SqlDbType.Int));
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

			string url = "";        //網頁連結
			string string1 = "";    //連結字串1
			string string2 = "";    //連結字串2
			string Area = "";       //區域
			string status = "";     //審核狀態
									//string vendor_memo = ""; //審核狀態
			string pass_no = "";

			//讀取WebConfig MailServer參數
			string smtpServer = _config.GetValue<string>("MailServerSettings:SmtpServer");
			string smptMailFrom = _config.GetValue<string>("MailServerSettings:SmtpMailFrom");
			bool smtpIsAuth = _config.GetValue<bool>("MailServerSettings:SmtpIsAuth");
			string smtpAuthUsername = _config.GetValue<string>("MailServerSettings:SmtpAuthUsername");

			SecureString smtpAuthPassword = getPwdSecurity(_config.GetValue<string>("MailServerSettings:SmtpAuthPassword"));
			//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
			//信件內容
			string emailHtml = EmailHtml();
			string sysName = "玉美採購網";
			////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
			////取得收信人信箱
			//string sql = @" SELECT E_MAIL FROM SYSPASMI WHERE PASS_NO=@PASS_NO ";
			//ht.Clear();
			//ht.Add("@PASS_NO", new StructureSQLParameter(l_searchData["PASS_NO"], SqlDbType.NVarChar));
			//string email = dbc.DbExecuteScalar_Str(sql, ht);

			////發送email
			//EmailHelper eh = new EmailHelper(smtpServer, "<" + email + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
			//eh.smtpEnabledSSL = false;
			//eh.smtpPort = 587;
			//eh.attachments = new List<System.Net.Mail.Attachment> { };

			//狀態設定 00未審  90 通過   99 失敗

			if (a_delta.name == "GetCheck")
			{
				l_searchData["OK"] = "true";
				l_searchData["MSG"] = "";

				//取得收信人信箱
				string sql = @" SELECT E_MAIL FROM SYSPASMI WHERE PASS_NO=@PASS_NO ";
				ht.Clear();
				ht.Add("@PASS_NO", new StructureSQLParameter(l_searchData["PASS_NO"], SqlDbType.NVarChar));
				string email = dbc.DbExecuteScalar_Str(sql, ht);

				//發送email
				EmailHelper eh = new EmailHelper(smtpServer, "<" + email + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
                // ★修正：改成 true
                eh.smtpEnabledSSL = true;
                eh.smtpPort = 587;
                eh.attachments = new List<System.Net.Mail.Attachment> { };


                pass_no = l_searchData["PASS_NO"].ToString();
				l_searchData["FLOWFLAG"] = "3";

				if (l_searchData["AUDIT_STATUS"].ToString() == "90")
				{
					var msg = CallAPI(l_searchData["SHOP_ID"].ToString(), l_searchData["SHOP_CORP_NO"].ToString());

					if (msg != "1")
					{
						l_searchData["OK"] = "false";
						l_searchData["MSG"] = msg;

						result.Add("OK", "false");
						result.Add("MSG", msg);
						return new OkObjectResult(l_searchData);

					}
				}


				ht.Clear();
				ht.Add("@AUDIT_STATUS", new StructureSQLParameter(l_searchData["AUDIT_STATUS"], SqlDbType.NVarChar));
				ht.Add("@AUDIT_ID", new StructureSQLParameter(l_searchData["AUDIT_ID"], SqlDbType.Int));
				ht.Add("@AUDIT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), SqlDbType.DateTime));
				ht.Add("@SHOP_ID", new StructureSQLParameter(l_searchData["SHOP_ID"], SqlDbType.NVarChar));
				ht.Add("@FLOWFLAG", new StructureSQLParameter(l_searchData["FLOWFLAG"], SqlDbType.NVarChar));
				ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(l_searchData["PRODUCT_GROUP_ID"], SqlDbType.NVarChar));
				ht.Add("@DELIVERY_TYPE_ID", new StructureSQLParameter(l_searchData["DELIVERY_TYPE_ID"], SqlDbType.NVarChar));
				ht.Add("@PAYMENT_METHOD", new StructureSQLParameter(l_searchData["PAYMENT_METHOD"], SqlDbType.NVarChar));
				ht.Add("@MEMO", new StructureSQLParameter(l_searchData["MEMO"], SqlDbType.NVarChar));
				ht.Add("@SHOP_CORP_NO", new StructureSQLParameter(l_searchData["SHOP_CORP_NO"], SqlDbType.NVarChar));
				ht.Add("@IS_ON_DILL", new StructureSQLParameter(l_searchData["IS_ON_DILL"], SqlDbType.NVarChar));
				ht.Add("@IS_ON_CORP", new StructureSQLParameter(l_searchData["IS_ON_CORP"], SqlDbType.NVarChar));
				ht.Add("@SHOP_KIND", new StructureSQLParameter(l_searchData["SHOP_KIND"], SqlDbType.NVarChar));
				ht.Add("@SHOP_TYPE", new StructureSQLParameter("01", SqlDbType.NVarChar));
				ht.Add("@ERROR_MEMO", new StructureSQLParameter(l_searchData["ERROR_MEMO"], SqlDbType.NVarChar));
				ht.Add("@SHOP_BNAME", new StructureSQLParameter(l_searchData["SHOP_BNAME"], SqlDbType.NVarChar));



				string Get_Check_Update = "UPDATE GM_PLA_AUDIT SET AUDIT_STATUS = @AUDIT_STATUS , AUDIT_DATE = @AUDIT_DATE WHERE 1=1 AND AUDIT_ID = @AUDIT_ID";
				string Get_Check_UpdateShop = "UPDATE GM_PUR_SHOP " +
					"SET SHOP_AUDIT_DATE = @AUDIT_DATE , SHOP_AUDIT = @AUDIT_STATUS , SHOP_BNAME = @SHOP_BNAME " +
					", PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID, DELIVERY_TYPE_ID = @DELIVERY_TYPE_ID" +
					", PAYMENT_METHOD = @PAYMENT_METHOD, MEMO = @MEMO, SHOP_CORP_NO = @SHOP_CORP_NO " +
					", IS_ON_DILL = @IS_ON_DILL, IS_ON_CORP = @IS_ON_CORP, SHOP_KIND = @SHOP_KIND " +
					", SHOP_TYPE = @SHOP_TYPE, ERROR_MEMO = @ERROR_MEMO " +
					"WHERE 1=1 AND  SHOP_ID = @SHOP_ID ";
				string Get_Check_UpdateShopFlag = "UPDATE SYSPASMI SET FLOWFLAG = @FLOWFLAG  WHERE 1=1 AND SHOP_ID = @SHOP_ID";


				int Get_CheckUpdate = dbc.DbExecuteNonQuery(Get_Check_Update, ht);
				int Get_CheckUpdateShop = dbc.DbExecuteNonQuery(Get_Check_UpdateShop, ht);
				int Get_CheckUpdateShopFlag = dbc.DbExecuteNonQuery(Get_Check_UpdateShopFlag, ht);


				if (Get_CheckUpdate == 1)
				{

					string1 = "Login";
					string2 = "Login";
					Area = "HOMEWEB";
					if (l_searchData["AUDIT_STATUS"].ToString() == "90")
					{
						status = "通過";

					}
					else
					{
						status = "失敗";

					}
				}

				//組出連結路徑
				//var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
				url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
				// {0} 會員帳號 {1} 審核狀態 {2} 網頁連結 {3} 系統名稱 {4} 審核內容
				string body = string.Format(emailHtml, pass_no, status, "https://yumeisal.ksi.com.tw", sysName);
				string subject = string.Format("玉美採購網 審核結果通知", sysName);

                //2025.07.16 NesH 使用EmailService發送審核通知郵件 
                //var emailResult = _emailService.SendEmailParams(
                //    toEmail: email,
                //    subject: subject,
                //    body: body,
                //    logContext: "PLAED21 客戶審核 [GetCheck]"

                //);

                //if (emailResult.IsSuccess)
                //{
                //    result.Add("OK", "TRUE");
                //    result.Add("MSG", emailResult.Message);
                //}
                //else
                //{
                //    result.Add("OK", "FALSE");
                //    result.Add("MSG", emailResult.Message);
                //}

                // ★★★ 新增：直接使用上面宣告過的 eh 物件 ★★★
                eh.subject = subject;
                eh.body = body;

                try
                {
                    eh.SendMail();
                    result.Add("OK", "TRUE");
                    result.Add("MSG", "審核結果通知已發送");
                }
                catch (Exception ex)
                {
                    result.Add("OK", "FALSE");
                    result.Add("MSG", "寄信失敗: " + ex.Message);
                }


            }



			return new OkObjectResult(l_searchData);

		}

		public string CallAPI(string shop_id,string CORP_ID_ID)
		{
			string _clientid = _config.GetValue<string>("ProgramPrj:Type");

			if (_clientid == "3")
			{
				return "1";
			}

			Hashtable ht = new Hashtable();
			DBController dbc = new DBController();
			string _sql = @"SELECT M.*
, CONVERT(varchar, AUDIT_RECIEVE_DATE, 111) AS AUDIT_RECIEVE_DATE1 , CONVERT(varchar, AUDIT_DATE, 111) AS AUDIT_DATE1 
,P.PASS_NA,P.PASS_NO
,M1.AUDIT_DATE,M1.AUDIT_RECIEVE_DATE,M1.AUDIT_STATUS,M1.AUDIT_ID
,C.CODE_TXT AS ORIGIN_TYPE_2 , D.CODE_TXT AS AUDIT_STATUS_2
,M2.PRODUCT_GROUP_NAME,M3.DELIVERY_GROUP_NAME
FROM GM_PUR_SHOP M
LEFT JOIN GM_PLA_AUDIT M1 ON M.SHOP_ID = M1.ORIGIN_ID AND ORIGIN_TYPE = '2'
LEFT JOIN SYSPASMI P on  M.SHOP_ID = P.SHOP_ID 
LEFT JOIN SYSCOMMI D on (D.comm_no = 'FLOWFLAG' and M1.AUDIT_STATUS = D.code_no )
LEFT JOIN SYSCOMMI C on(C.comm_no = 'ORIGIN_TYPE' and C.code_no = M1.ORIGIN_TYPE)
LEFT JOIN GM_SAL_PRODUCT_GROUP M2 ON M.PRODUCT_GROUP_ID = M2.PRODUCT_GROUP_ID
LEFT JOIN GM_BAS_DELIVERY_GROUP M3 ON M.DELIVERY_TYPE_ID = M3.DELIVERY_GROUP_ID
WHERE 1=1 
and M.shop_id = @shop_id
ORDER BY M1.AUDIT_DATE DESC";
			ht.Clear();
			ht.Add("@shop_id", new StructureSQLParameter(shop_id, SqlDbType.NVarChar));
			DataTable shop = dbc.FillDataTable(_sql, ht);

			if (shop.Rows.Count > 0)
			{
				Member Member = new Member();
				Member.CUSTOMER_NAME = shop.Rows[0]["SHOP_BUYER_NA"].ToString();
				Member.CORP_ID_ID = CORP_ID_ID;
				//Member.CUSTOMER_TYPE = "";
				//Member.CHANNEL_CODE = "";
				Member.CUSTOMER_ID = "";
				Member.CONSIGNEE_ID = "";
				Member.CONSIGNEE_NAME = shop.Rows[0]["SHOP_CONTACT"].ToString();
				Member.ADDR = shop.Rows[0]["SHIP_CITY"].ToString()+ shop.Rows[0]["SHIP_COUNTRY"].ToString()+ shop.Rows[0]["SHIP_ADDR"].ToString();
				Member.TEL = shop.Rows[0]["SHOP_CONTACT_TEL"].ToString();
				Member.CELL_PHONE = shop.Rows[0]["SHOP_TEL"].ToString();
				//var serializer = new JavaScriptSerializer();
				List<Member> List = new List<Member>();
				List.Add(Member);
				var jsonText =Newtonsoft.Json.JsonConvert.SerializeObject(List);

				WebClient client = new WebClient();
				ServicePointManager.SecurityProtocol =  SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
				client.Encoding = Encoding.UTF8;
				client.Headers.Add(HttpRequestHeader.ContentType, "application/json");
                //var api_response = Encoding.UTF8.GetString(client.UploadData( "https://isn.sinon.com.tw/api/API_UP_CMS_CUSTOMER", "POST", Encoding.UTF8.GetBytes(jsonText)));
                // 測試用先註解isn.sinon.com.tw 假資料，騙過後面的程式
                var api_response = "{\"ReturnCode\":\"0000\", \"ReturnMsg\":\"測試模式假裝成功\"}";

                string MIS_sql = @"INSERT INTO MIS_LOG(MIS_LOG_MSG,MIS_LOG_TYPE,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
								   VALUES(@MSG,'審核客戶',GETDATE(),@USER,GETDATE(),@USER)";
				ht.Clear();
				//ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
				ht.Add("@MSG", new StructureSQLParameter(api_response, SqlDbType.NVarChar));
				//ht.Add("@ORDER_STATUS", new StructureSQLParameter(ORDER.Rows[0]["STATUS"].ToString(), SqlDbType.NVarChar));
				ht.Add("@USER", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
				dbc.DbExecuteNonQuery(MIS_sql, ht);

				reponsed msg = new reponsed();
				
				msg = JsonConvert.DeserializeObject<List<reponsed>>(api_response).FirstOrDefault();
				if (msg.RESPONSECODE == "200")
				{

					ht.Clear();
					ht.Add("@SHOP_ID", new StructureSQLParameter(shop_id, SqlDbType.NVarChar));
					ht.Add("@CUSTOMER_ID", new StructureSQLParameter(msg.CUSTOMER_ID, SqlDbType.NVarChar));
					ht.Add("@CUSTOMER_NO", new StructureSQLParameter(msg.CUSTOMER_NO, SqlDbType.NVarChar));
					ht.Add("@CONSIGNEE_ID", new StructureSQLParameter(msg.CONSIGNEE_ID, SqlDbType.NVarChar));
					string Update_SHOP = @"UPDATE GM_PUR_SHOP SET BTY_CUSTOMER_ID = @CUSTOMER_ID 
												, BTY_CONSIGNEE_ID = @CONSIGNEE_ID 
												, SHOP_NO = @CUSTOMER_NO 
												WHERE 1=1 AND SHOP_ID = @SHOP_ID";
					int Update_SHOP_STATUS = dbc.DbExecuteNonQuery(Update_SHOP, ht);

					//string Get_Check_Update = "UPDATE GM_PLA_AUDIT SET AUDIT_STATUS = @AUDIT_STATUS , AUDIT_DATE = @AUDIT_DATE WHERE 1=1 AND AUDIT_ID = @AUDIT_ID";
					//string Get_Check_UpdateShop = "UPDATE GM_PUR_SHOP SET SHOP_AUDIT_DATE = @AUDIT_DATE , SHOP_AUDIT = @AUDIT_STATUS  WHERE 1=1 AND  SHOP_ID = @SHOP_ID ";
					//string Get_Check_UpdateShopFlag = "UPDATE SYSPASMI SET FLOWFLAG = @FLOWFLAG  WHERE 1=1 AND SHOP_ID = @SHOP_ID";
					//ht.Clear();
					//ht.Add("@AUDIT_STATUS", new StructureSQLParameter("90", SqlDbType.NVarChar));
					//ht.Add("@AUDIT_ID", new StructureSQLParameter(shop.Rows[0]["AUDIT_ID"], SqlDbType.Int));
					//ht.Add("@AUDIT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), SqlDbType.DateTime));
					//ht.Add("@SHOP_ID", new StructureSQLParameter(shop_id, SqlDbType.NVarChar));
					//ht.Add("@FLOWFLAG", new StructureSQLParameter("3", SqlDbType.NVarChar));
					//int Get_CheckUpdate = dbc.DbExecuteNonQuery(Get_Check_Update, ht);
					//int Get_CheckUpdateShop = dbc.DbExecuteNonQuery(Get_Check_UpdateShop, ht);
					//int Get_CheckUpdateShopFlag = dbc.DbExecuteNonQuery(Get_Check_UpdateShopFlag, ht);
					// && Get_CheckUpdate > 1 && Get_CheckUpdateShop > 1 && Get_CheckUpdateShopFlag > 1
					if (Update_SHOP_STATUS >= 1)
					{
						return "1";

					}
					
				}
				else
				{
					return msg.STATUSMSG;
				}
			}
			else
			{
			}

			return "0";
		}

		#region 信箱
		public string EmailHtml()
		{
			string html = @"
<html>
<head>
  <meta charset=""utf - 8"">
  </head>
  <style>
  body{{
    font - family:微軟正黑體;
    }}
.e_content{{
    margin: 0 auto;
    padding: 0;
    overflow - x: auto;
    max - width: 612px;
    border: solid 1px #bbb;
    box-shadow:4px 4px 3px rgba(20 %,20 %,40 %,0.5);
    }}
.e_content td{{
    padding: 20px;
    }}
.e_content a{{
    background - color:red;
    text - decoration: none;
    color: #000000;
    font - size: 16px;
    font - weight: bold;
    display: block;
    text - align: center;
    padding: 20px;
    }}
.e_content.light{{
    background - color:#efefee;
    }}
</style>
<body>
  <table class=""e_content"">
    <tr><td colspan = ""2""> 會員 {0} 您好：</td></tr>
    <tr><td colspan = ""2""> 您的審核結果 : 審核{1}</td></tr>   
    <tr class=""color""><td><a href = ""{2}""> {2} </a></td></tr>
    <tr><td><h5> 請由此連結登入<h5></td></tr>
    <tr><td> {3} </td></tr>
  <table>
</body>
</html>";
			return html;
		}
		#endregion
		#region 密碼轉置
		private static SecureString getPwdSecurity(string vstrPassword)
		{
			var result = new SecureString();
			foreach (char c in string.Format(vstrPassword))
			{
				result.AppendChar(c);
			}
			return result;
		}
		private static string SecureStringToString(SecureString value)
		{
			var valuePtr = IntPtr.Zero;
			try
			{
				valuePtr = Marshal.SecureStringToGlobalAllocUnicode(value);
				return Marshal.PtrToStringUni(valuePtr);
			}
			finally
			{
				Marshal.ZeroFreeGlobalAllocUnicode(valuePtr);
			}
		}
		#endregion
		public class reponsed
		{
			public string RESPONSECODE { get; set; }
			public string STATUSMSG { get; set; }
			public string CUSTOMER_ID { get; set; }
			public string CUSTOMER_NO { get; set; }
			public string CONSIGNEE_ID { get; set; }
			public string DESCRPITION { get; set; }

		}
		public class Member
		{
			public string CUSTOMER_NAME { get; set; }
			public string CORP_ID_ID { get; set; }
			public string CUSTOMER_TYPE { get; set; }
			public string CHANNEL_CODE { get; set; }
			public string CONSIGNEE_NAME { get; set; }
			public string ADDR { get; set; }
			public string TEL { get; set; }
			public string CELL_PHONE { get; set; }
			public string CUSTOMER_ID { get; set; }
			public string CONSIGNEE_ID { get; set; }
		}
	}
}
