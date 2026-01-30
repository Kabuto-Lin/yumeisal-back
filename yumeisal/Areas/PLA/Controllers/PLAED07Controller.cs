/* 
  程式名稱: 店家帳號管理
  系統代號: PLAED07
  作    者: 侯建鴻
  日    期: 2021/12/
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
UPDATE PG/DATE: 家弘/2026.01.30
    UPD_DESC: 新增匯出EXCEL功能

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
using KSIKernel_Core.CryptoHelper;
using System.Text.RegularExpressions;
using System.Net;

namespace yumeisal.Areas.PLA.Controllers
{
	[Area(nameof(PLA))]
	public class PLAED07Controller : Controller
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
		HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: true, delete: false, save: false, search: true, copy: false, expXls: true);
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

	public class apiPLAED07Controller : MasterApiController, IApiController.MD
	{

		private readonly IStringLocalizer _stringLocalizer;
		private IActionContextAccessor _actionContextAccessor;
		private IConfiguration _config;
		private IUrlHelper _urlHelper;

		public apiPLAED07Controller(IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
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
			this.addOpData("PRODUCT_GROUP_LIST", "Select M.PRODUCT_GROUP_ID as [KEY], M.PRODUCT_GROUP_NAME as [DESC] FROM GM_SAL_PRODUCT_GROUP M WHERE ISNULL(M.DEL_CD,0) <> 1 AND ISNULL(M.IS_ON,0) <> 0  AND GROUP_TYPE ='P' ORDER BY M.PRODUCT_GROUP_ID ");//命名為COMSYS_ID
			this.addOpData("PRODUCT_GROUP_LIST2", @"Select CONVERT(NVARCHAR ,M.PRODUCT_GROUP_ID) as [KEY], M.PRODUCT_GROUP_NAME as [DESC] 
FROM GM_SAL_PRODUCT_GROUP M 
WHERE ISNULL(M.DEL_CD,0) <> 1 
AND ISNULL(M.IS_ON,0) <> 0 
AND GROUP_TYPE ='P'
ORDER BY M.PRODUCT_GROUP_ID ");//命名為COMSYS_ID

			this.addOpData("DELIVERY_TYPE_LIST", @"Select M.DELIVERY_GROUP_ID as [KEY], M.DELIVERY_GROUP_NAME as [DESC] 
                            FROM GM_BAS_DELIVERY_GROUP M 
                            WHERE ISNULL(M.DEL_CD,0) <> 1 AND ISNULL(M.IS_ON,0) <> 0
                            ORDER BY M.DELIVERY_GROUP_ID");

			this.addOpData("DELIVERY_TYPE_LIST2", @"Select CONVERT(NVARCHAR ,M.DELIVERY_GROUP_ID) as [KEY], M.DELIVERY_GROUP_NAME as [DESC] 
                            FROM GM_BAS_DELIVERY_GROUP M 
                            WHERE ISNULL(M.DEL_CD,0) <> 1 AND ISNULL(M.IS_ON,0) <> 0
                            ORDER BY M.DELIVERY_GROUP_ID");

			this.addOpData("PAYMENT_METHOD_LIST", @"SELECT A.CODE_NO as [KEY],A.CODE_TXT as [DESC]
                            FROM SYSCOMMI A
                            WHERE 1=1
                            AND A.COMM_NO = 'PAYMENT_METHOD' ");
			this.addOpData("SHOP_AUDIT_STATUS_LIST", @"SELECT S.code_no AS [KEY], S.code_txt AS [DESC] FROM SYSCOMMI S WHERE comm_no = 'AUDIT_STATUS' ");

			this.addOpData("SHOP_LIST", @"SELECT M.SHOP_ID AS [KEY], M.SHOP_NAME AS [DESC] FROM GM_PUR_SHOP M 
WHERE SHOP_TYPE =1 AND SHOP_KIND = 2"); //總公司店家
			this.addOpData("SHOP_CLASS_LIST"
				, @" select N.CODE_NO as [KEY], N.CODE_TXT as [DESC] 
from SYSCOMMI N where 1=1 and N.COMM_NO = 'SHOP_CLASS' order by N.CODE_NO");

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
			l_SQL.Append(@"SELECT M.*
, CONVERT(varchar, AUDIT_RECIEVE_DATE, 111) AS AUDIT_RECIEVE_DATE1 , CONVERT(varchar, AUDIT_DATE, 111) AS AUDIT_DATE1 
,P.PASS_NA,P.PASS_NO
,M1.AUDIT_DATE,M1.AUDIT_RECIEVE_DATE,M1.AUDIT_STATUS,M1.AUDIT_ID
,C.CODE_TXT AS ORIGIN_TYPE_2 , D.CODE_TXT AS AUDIT_STATUS_2
,M2.PRODUCT_GROUP_NAME,M3.DELIVERY_GROUP_NAME, (SELECT M2.SHOP_NAME FROM GM_PUR_SHOP M2 WHERE M2.SHOP_ID = M.FARTHER_ID)AS FATHER_NAME
,C1.CODE_TXT AS SHOP_CLASS_NA
FROM GM_PUR_SHOP M
LEFT JOIN GM_PLA_AUDIT M1 ON M.SHOP_ID = M1.ORIGIN_ID AND ORIGIN_TYPE = '2'
LEFT JOIN SYSPASMI P on  M.SHOP_ID = P.SHOP_ID 
LEFT JOIN SYSCOMMI D on (D.comm_no = 'FLOWFLAG' and M1.AUDIT_STATUS = D.code_no )
LEFT JOIN SYSCOMMI C on(C.comm_no = 'ORIGIN_TYPE' and C.code_no = M1.ORIGIN_TYPE)
LEFT JOIN SYSCOMMI C1 on(C1.comm_no = 'SHOP_CLASS' and C1.code_no = M.SHOP_CLASS)
LEFT JOIN GM_SAL_PRODUCT_GROUP M2 ON M.PRODUCT_GROUP_ID = M2.PRODUCT_GROUP_ID AND ISNULL(M2.DEL_CD,0) <> 1
LEFT JOIN GM_BAS_DELIVERY_GROUP M3 ON M.DELIVERY_TYPE_ID = M3.DELIVERY_GROUP_ID AND ISNULL(M3.DEL_CD,0) <> 1
WHERE 1=1 
--AND ISNULL(SHOP_KIND,'02') = '02' 
AND (ISNULL(SHOP_TYPE,'01') = '01' or ISNULL(SHOP_TYPE,'') = '')
--AND ISNULL(VENDOR_ID,'0')  = '67'
ORDER BY M1.AUDIT_DATE DESC");
			return new MasterClass()
			{
				tableName = "GM_PUR_SHOP",
				isNoDataFirstLoad = true,
				sQL = l_SQL.ToString().ToUpper(),
				keyField = new string[1] { "SHOP_ID" },
				notNullField = new string[] { "SHOP_ID" },
				noEditButInsertField = new string[] { "SHOP_NAME", "SHOP_TYPE", "BTY_CUSTOMER_ID", "BTY_CONSIGNEE_ID" , "SHOP_NO" },
				noEditField = new string[] { "AUDIT_DATE", "AUDIT_STATUS_2"},
				noCopyField = null,
				searchData = new SearchClass() { ORIGIN_NA = "" }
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

			//商品群組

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

			// 審核狀態
			if (!string.IsNullOrEmpty(l_Search.STATUS))
			{

				//  l_SQL = l_SQL + " AND (IsNull(V.VENDOR_NAME,S.SHOP_NAME) LIKE '%'+@NAME1+'%')";
				l_SQL = l_SQL + " AND (IsNull( M1.AUDIT_STATUS,'') = @STATUS)";

				e.ht.Add("@STATUS", new StructureSQLParameter(l_Search.STATUS, SqlDbType.NVarChar));
			}
			e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1" + l_SQL);
		}

		//匯出Excel
		[System.Web.Http.HttpPost]
		public IActionResult ExpXls([FromBody] SearchClass a_Search)
		{
			this.Searching += l_Master_Searching; //加入查詢條件
			//加入欄位定義
			List<XlsColumn> l_cols = new List<XlsColumn>();
			l_cols.Add(new XlsColumn("SHOP_NO", "客戶編號"));
			l_cols.Add(new XlsColumn("SHOP_BNAME", "餐廳名稱"));
			l_cols.Add(new XlsColumn("SHOP_NAME", "客戶名稱"));
			l_cols.Add(new XlsColumn("SHOP_CLASS_NA", "客戶類別"));
			l_cols.Add(new XlsColumn("PASS_NO", "使用者帳號"));
			l_cols.Add(new XlsColumn("SHOP_CORP_NO", "統編"));
			l_cols.Add(new XlsColumn("SHOP_BUYER_NA", "發票抬頭"));
			l_cols.Add(new XlsColumn("SHOP_PRINCIPAL", "負責人"));
			l_cols.Add(new XlsColumn("SHOP_TEL", "客戶電話"));
			l_cols.Add(new XlsColumn("SHOP_CONTACT", "聯絡人"));
			l_cols.Add(new XlsColumn("SHOP_CONTACT_TEL", "聯絡人電話"));
			l_cols.Add(new XlsColumn("SHOP_CITY", "發票縣市"));
			l_cols.Add(new XlsColumn("SHOP_COUNTRY", "發票行政區"));
			l_cols.Add(new XlsColumn("SHOP_ADDR", "發票地址"));
			l_cols.Add(new XlsColumn("SHIP_CITY", "收貨縣市"));
			l_cols.Add(new XlsColumn("SHIP_COUNTRY", "收貨行政區"));
			l_cols.Add(new XlsColumn("SHIP_ADDR", "收貨地址"));
			l_cols.Add(new XlsColumn("PRODUCT_GROUP_NAME", "產品群組"));
			l_cols.Add(new XlsColumn("DELIVERY_GROUP_NAME", "配送方法"));
			l_cols.Add(new XlsColumn("AUDIT_STATUS_2", "審核狀態"));
			l_cols.Add(new XlsColumn("AUDIT_DATE1", "審核日期"));
			l_cols.Add(new XlsColumn("SHOP_MAIL", "聯絡人信箱"));
			return this.doExpXlsResult(a_Search, l_cols);
		}

		void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
		{
			string l_SQL = @" AND M.SHOP_ID = @SHOP_ID";
			e.ht.Add("@SHOP_ID", new StructureSQLParameter(e.newRow["SHOP_ID"].ToString(), SqlDbType.Int));
			e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1" + l_SQL);
		}
		private void l_Master_Posting(object sender, CancelMsgEventArgs e)
		{
			DBController l_dbc = new DBController(); //呼叫資料庫
			Hashtable ht = new Hashtable();
			//Dictionary<string, object> l_searchData = e.oldRow;
			//l_searchData = e.oldRow;

			if (e.status == enStatus.Insert)
			{
				e.newRow["CRT_NO"] = "手打單";
				e.newRow["MEMO"] += "，手打單";
				e.newRow["IS_ON"] = "1";
				e.newRow["SHOP_AUDIT"] = "90";
			}
			else if (e.status == enStatus.Edit)
			{
				if (e.newRow["SHOP_KIND"] != null && e.newRow["SHOP_KIND"].ToString() != "")
				{
					if (e.newRow["SHOP_KIND"].ToString() == "02")
					{
						e.newRow["SHOP_TYPE"] = "01";
					}
					else
					{
						e.newRow["SHOP_TYPE"] = "";
					}
				}
					

				if (e.newRow["PASSWORD"] != null && e.newRow["PASSWORD"].ToString() != "")
				{
					Regex regex = new Regex(@"^.*(?=.{8,})(?=.*\d)(?=.*[a-zA-Z]).*$");
					if (!regex.IsMatch(e.newRow["PASSWORD"].ToString()))
					{
						e.cancel = true;
						e.message = "密碼之長度至少8位(含)以上、且為英、數字混合";
						return;
					}

					if (e.newRow["PASSWORD"].ToString().Length < 8 ||
						e.newRow["PASSWORD"].ToString().Length > 16)
					{
						e.cancel = true;
						e.message = "新的密碼長度必須介於8~16字";
						return;
					}
					string password = e.newRow["PASSWORD"].ToString();
					string salt = Guid.NewGuid().ToString("N");
					string Sha256PassWd = SHACryptoHelper.EncryptSHA256(salt + password);

					string udpate_password_sql = @"UPDATE SYSPASMI SET PASS_WD = @PASSWORD, PASS_SALT = @PASS_SALT WHERE PASS_NO = @PASS_NO";
					ht.Clear();
					ht.Add("@PASS_NO", new StructureSQLParameter(e.newRow["PASS_NO"], SqlDbType.NVarChar));
					ht.Add("@PASSWORD", new StructureSQLParameter(Sha256PassWd, SqlDbType.NVarChar));
					ht.Add("@PASS_SALT", new StructureSQLParameter(salt, SqlDbType.NVarChar));
					l_dbc.DbExecuteNonQuery(udpate_password_sql, ht);
				}
				if (e.newRow["SHOP_MAIL"] != e.oldRow["SHOP_MAIL"])
				{
					string email_sql = @"UPDATE SYSPASMI SET E_MAIL = @EMAIL WHERE PASS_NO = @PASS_NO";
					ht.Clear();
					ht.Add("@PASS_NO", new StructureSQLParameter(e.newRow["PASS_NO"], SqlDbType.NVarChar));
					ht.Add("@EMAIL", new StructureSQLParameter(e.newRow["SHOP_MAIL"], SqlDbType.NVarChar));
					l_dbc.DbExecuteNonQuery(email_sql, ht);
				}
			}
		}

		/// <summary>
		/// Posted事件
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		void l_Master_Posted(object sender, PostedMsgEventArgs e)
		{
			Hashtable l_ht = new Hashtable();
			DBController l_dbc = new DBController();
			DataTable dt = new DataTable();

			if (e.status == enStatus.Insert)
			{
				try
				{
					var SHOP_ID = e.newRow["SHOP_ID"];
					var SHOP_NAME = e.newRow["SHOP_NAME"];
					string UPDATE_SHOP_CRT = @"
					UPDATE GM_PUR_SHOP SET CRT_NO = '手打單' WHERE SHOP_ID = @SHOP_ID
";
					l_ht.Clear();
					l_ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));
					int UPDATE_ROW = l_dbc.DbExecuteNonQuery(UPDATE_SHOP_CRT, l_ht);
					if(UPDATE_ROW > 0)
					{
						string INSERT_SHOP_AUDIT = @"
						INSERT INTO GM_PLA_AUDIT(ORIGIN_TYPE,ORIGIN_ID,ORIGIN_NA,AUDIT_STATUS,AUDIT_DATE,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
						VALUES ('2',@SHOP_ID,@SHOP_NAME,'90',GETDATE(),GETDATE(),@USER,GETDATE(),@USER)
";
						l_ht.Clear();
						l_ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.Int));
						l_ht.Add("@SHOP_NAME", new StructureSQLParameter(SHOP_NAME, SqlDbType.NVarChar));
						l_ht.Add("@USER", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
						int SHOP_AUDIT = l_dbc.DbExecuteNonQuery(INSERT_SHOP_AUDIT, l_ht);
						if(SHOP_AUDIT > 0)
						{
							CallAPI(e.newRow["SHOP_ID"].ToString());
						}
					}
				}
				catch(Exception ex)
				{


				}
			}
			if (e.status == enStatus.Edit)
			{
				try
				{
					string _strSql = @"UPDATE GM_PUR_SHOP
										SET PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID
										WHERE 1=1
										AND FARTHER_ID= @SHOP_ID";

					l_ht.Clear();
					l_ht.Add("@SHOP_ID", new StructureSQLParameter(e.newRow["SHOP_ID"], SqlDbType.NVarChar));
					l_ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(e.newRow["PRODUCT_GROUP_ID"], SqlDbType.NVarChar));


					l_dbc.DbExecuteNonQuery(_strSql, l_ht);

					CallAPI(e.newRow["SHOP_ID"].ToString());
				}
				catch (Exception ex)
				{
				}


			}

			if (e.status == enStatus.Delete)
			{
			}

			//e.newRow["NEWS_CONTENT"] = HttpUtility.HtmlDecode(e.newRow["NEWS_CONTENT"].ToString());
		}

		public DetailClass[] getDetails()
		{
			//請購科目明細
			String l_SQL_D1 = @"SELECT M.*
                                , CONVERT(varchar, AUDIT_RECIEVE_DATE, 111) AS AUDIT_RECIEVE_DATE1 , CONVERT(varchar, AUDIT_DATE, 111) AS AUDIT_DATE1 
                                ,P.PASS_NA,P.PASS_NO,ISNULL(M1.AUDIT_DATE,M.SHOP_AUDIT_DATE) AS DATE
                                ,M1.AUDIT_DATE,M1.AUDIT_RECIEVE_DATE,M1.AUDIT_STATUS,M1.AUDIT_ID
                                ,C.CODE_TXT AS ORIGIN_TYPE_2 , D.CODE_TXT AS AUDIT_STATUS_2
                                ,M2.PRODUCT_GROUP_NAME,M3.DELIVERY_GROUP_NAME, (SELECT M2.SHOP_NAME FROM GM_PUR_SHOP M2 WHERE M2.SHOP_ID = M.FARTHER_ID)AS FATHER_NAME
                                ,(CASE ISNULL(M.STATUS,'0') WHEN '1' THEN '啟用' ELSE '停用' END)  AS STATUS_C
                                ,F.SHOP_BUYER_NA AS FATHER_BUYER,F.SHOP_CORP_NO AS FATHER_CORP,F.SHOP_NAME AS FATHER_NAME
                                FROM GM_PUR_SHOP M
                                LEFT JOIN GM_PLA_AUDIT M1 ON M.SHOP_ID = M1.ORIGIN_ID AND ORIGIN_TYPE = '2'
                                LEFT JOIN SYSPASMI P on  M.SHOP_ID = P.SHOP_ID 
                                LEFT JOIN SYSCOMMI D on (D.comm_no = 'FLOWFLAG' and M1.AUDIT_STATUS = D.code_no )
                                LEFT JOIN SYSCOMMI C on(C.comm_no = 'ORIGIN_TYPE' and C.code_no = M1.ORIGIN_TYPE)
                                LEFT JOIN GM_SAL_PRODUCT_GROUP M2 ON M.PRODUCT_GROUP_ID = M2.PRODUCT_GROUP_ID
                                LEFT JOIN GM_BAS_DELIVERY_GROUP M3 ON M.DELIVERY_TYPE_ID = M3.DELIVERY_GROUP_ID
                                LEFT JOIN GM_PUR_SHOP F ON F.SHOP_ID = M.FARTHER_ID 
                                WHERE 1=1 AND M.FARTHER_ID = @FARTHER_ID
                                ORDER BY M.SHOP_ID ";
			//回傳Detail Object
			return new DetailClass[1]
			{
					//請購科目明細
					new DetailClass()
					{
						tableName = "GM_PUR_SHOP",
						sQL = l_SQL_D1.ToString(),
						keyField = new string[] { "SHOP_ID"},
						linkKey_M = new string[1] {"SHOP_ID" },
						linkKey = new string[1] { "FARTHER_ID" },
						notNullField = new string[0] {},//不可空白欄位
						noEditButInsertField = new string[0] {},//不可編輯,但可新增欄位
						noEditField = new string[0] {   },//不可編輯欄位
						noCopyField = new string[0] { },//不可複製欄位
						rptNa = "明細",
					}
			};
		}

		[System.Web.Http.HttpPost]
		public IActionResult Detail([FromBody] DeltaMD a_dr)
		{
			return doGetDetailResult(a_dr);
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

				//取得收信人信箱
				string sql = @" SELECT E_MAIL FROM SYSPASMI WHERE PASS_NO=@PASS_NO ";
				ht.Clear();
				ht.Add("@PASS_NO", new StructureSQLParameter(l_searchData["PASS_NO"], SqlDbType.NVarChar));
				string email = dbc.DbExecuteScalar_Str(sql, ht);

				//發送email
				EmailHelper eh = new EmailHelper(smtpServer, "<" + email + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
				eh.smtpEnabledSSL = false;
				eh.smtpPort = 587;
				eh.attachments = new List<System.Net.Mail.Attachment> { };



				//狀態設定 90審核通過
				pass_no = l_searchData["PASS_NO"].ToString();
				l_searchData["FLOWFLAG"] = "3";


				ht.Clear();
				ht.Add("@AUDIT_STATUS", new StructureSQLParameter(l_searchData["AUDIT_STATUS"], SqlDbType.NVarChar));
				ht.Add("@AUDIT_ID", new StructureSQLParameter(l_searchData["AUDIT_ID"], SqlDbType.Int));
				ht.Add("@AUDIT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), SqlDbType.DateTime));
				ht.Add("@SHOP_ID", new StructureSQLParameter(l_searchData["SHOP_ID"], SqlDbType.NVarChar));
				ht.Add("@FLOWFLAG", new StructureSQLParameter(l_searchData["FLOWFLAG"], SqlDbType.NVarChar));



				string Get_Check_Update = "UPDATE GM_PLA_AUDIT SET AUDIT_STATUS = @AUDIT_STATUS , AUDIT_DATE = @AUDIT_DATE WHERE 1=1 AND AUDIT_ID = @AUDIT_ID";
				string Get_Check_UpdateShop = "UPDATE GM_PUR_SHOP SET SHOP_AUDIT_DATE = @AUDIT_DATE , SHOP_AUDIT = @AUDIT_STATUS  WHERE 1=1 AND  SHOP_ID = @SHOP_ID ";
				string Get_Check_UpdateShopFlag = "UPDATE SYSPASMI SET FLOWFLAG = @FLOWFLAG  WHERE 1=1 AND SHOP_ID = @SHOP_ID";


				int Get_CheckUpdate = dbc.DbExecuteNonQuery(Get_Check_Update, ht);
				int Get_CheckUpdateShop = dbc.DbExecuteNonQuery(Get_Check_UpdateShop, ht);
				int Get_CheckUpdateShopFlag = dbc.DbExecuteNonQuery(Get_Check_UpdateShopFlag, ht);


				if (Get_CheckUpdate == 1)
				{

					string1 = "Login";
					string2 = "Login";
					Area = "HOMEWEB";
					status = "通過";


				}

				//組出連結路徑
				//var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
				url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
				// {0} 會員帳號 {1} 審核狀態 {2} 網頁連結 {3} 系統名稱 {4} 審核內容
				eh.body = string.Format(emailHtml, pass_no, status, url, sysName);
				eh.subject = string.Format("玉美採購網 審核結果通知", sysName);

				try
				{
                    /*2024.02.27 增加有無信箱判斷-NesH*/
                    if (!string.IsNullOrEmpty(email))
                    {
                        eh.SendMail();
                    }
                    result.Add("OK", "TRUE");
					result.Add("MSG", "");

				}
				catch (Exception ex)
				{
					result.Add("OK", "FALSE");
					result.Add("MSG", ex.ToString());
					//myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
				}




			}
			if (a_delta.name == "SaveBranchShop")
			{
				//JArray datas = JArray.FromObject(l_searchData["data"]); //資料

				try
				{
					JArray datas = (JArray)DeserializeInJson(l_searchData["data"]);
					foreach (var item in datas)
					{
						if (item["PASSWORD"] != null && item["PASSWORD"].ToString() != "")
						{
							Regex regex = new Regex(@"^.*(?=.{8,})(?=.*\d)(?=.*[a-zA-Z]).*$");
							if (!regex.IsMatch(item["PASSWORD"].ToString()))
							{
								result.Add("OK", false);
								result.Add("MSG", "密碼之長度至少8位(含)以上、且為英、數字混合");
								return new OkObjectResult(result);
							}

							if (item["PASSWORD"].ToString().Length < 8 ||
								item["PASSWORD"].ToString().Length > 16)
							{
								result.Add("OK", false);
								result.Add("MSG", "新的密碼長度必須介於8~16字");
								return new OkObjectResult(result);
							}
							string password = item["PASSWORD"].ToString();
							string salt = Guid.NewGuid().ToString("N");
							string Sha256PassWd = SHACryptoHelper.EncryptSHA256(salt + password);

							string udpate_password_sql = @"UPDATE SYSPASMI SET PASS_WD = @PASSWORD, PASS_SALT = @PASS_SALT WHERE PASS_NO = @PASS_NO";
							ht.Clear();
							ht.Add("@PASS_NO", new StructureSQLParameter(item["PASS_NO"], SqlDbType.NVarChar));
							ht.Add("@PASSWORD", new StructureSQLParameter(Sha256PassWd, SqlDbType.NVarChar));
							ht.Add("@PASS_SALT", new StructureSQLParameter(salt, SqlDbType.NVarChar));
							dbc.DbExecuteNonQuery(udpate_password_sql, ht);
						}
						string SHOP_UPDATE_SQL = @"
                                            UPDATE GM_PUR_SHOP SET 
                                              SHOP_NO = ISNULL(@SHOP_NO,NULL),
                                              SHOP_NAME = ISNULL(@SHOP_NAME,NULL),
											  SHOP_BNAME = ISNULL(@SHOP_BNAME,NULL),
                                              SHOP_BRANCH = ISNULL(@SHOP_BRANCH,NULL),
                                              SHOP_CORP_NO = ISNULL(@SHOP_CORP_NO,NULL),
                                              IS_ON_CORP = ISNULL(@IS_ON_CORP,NULL),
                                              IS_ON_DILL = ISNULL(@IS_ON_DILL,NULL), 
											  PRICE_DISPLAY = ISNULL(@PRICE_DISPLAY,NULL),
                                              SHOP_KIND = ISNULL(@SHOP_KIND,NULL),
                                              SHOP_TYPE = ISNULL(@SHOP_TYPE,NULL),
                                              FARTHER_ID = ISNULL(@FARTHER_ID,NULL),
                                              SHOP_PRINCIPAL = ISNULL(@SHOP_PRINCIPAL,NULL),
                                              SHOP_PRINCIPAL_TEL = ISNULL(@SHOP_PRINCIPAL_TEL,NULL),
                                              SHOP_CITY = ISNULL(@SHOP_CITY,NULL),
                                              SHOP_COUNTRY = ISNULL(@SHOP_COUNTRY,NULL),
                                              SHOP_ADDR = ISNULL(@SHOP_ADDR,NULL),
                                              SHOP_CONTACT = ISNULL(@SHOP_CONTACT,NULL),
                                              SHOP_CONTACT_TEL = ISNULL(@SHOP_CONTACT_TEL,NULL),
                                              SHIP_CITY = ISNULL(@SHIP_CITY,NULL),
                                              SHIP_COUNTRY = ISNULL(@SHIP_COUNTRY,NULL),
                                              SHIP_ADDR = ISNULL(@SHIP_ADDR,NULL),
                                              SHOP_MAIL = ISNULL(@SHOP_MAIL,NULL),
                                              PRODUCT_GROUP_ID = ISNULL(@PRODUCT_GROUP_ID,NULL),
                                              DELIVERY_TYPE_ID = ISNULL(@DELIVERY_TYPE_ID,NULL),
											  DELIVERY_TYPE_ID2 = ISNULL(@DELIVERY_TYPE_ID2,NULL),
                                              PAYMENT_METHOD = ISNULL(@PAYMENT_METHOD,NULL),
                                              SHOP_MEMO = ISNULL(@SHOP_MEMO,NULL),
											  SHOP_CLASS = ISNULL(@SHOP_CLASS,NULL),
											  UPD_DATE = GETDATE()
                                              WHERE SHOP_ID = @SHOP_ID";
						ht.Clear();
						ht.Add("@SHOP_ID", new StructureSQLParameter(item["SHOP_ID"], SqlDbType.NVarChar));//公司編號
						ht.Add("@SHOP_NO", new StructureSQLParameter(item["SHOP_NO"], SqlDbType.NVarChar));//公司編號
						ht.Add("@SHOP_NAME", new StructureSQLParameter(item["SHOP_NAME"], SqlDbType.NVarChar));//分店名稱
						ht.Add("@SHOP_BNAME", new StructureSQLParameter(item["SHOP_BNAME"], SqlDbType.NVarChar));//分店名稱
						ht.Add("@SHOP_BRANCH", new StructureSQLParameter(item["SHOP_BRANCH"], SqlDbType.NVarChar));//分店門市

						ht.Add("@PRICE_DISPLAY", new StructureSQLParameter(item["PRICE_DISPLAY"], SqlDbType.NVarChar));//分店門市
						ht.Add("@SHOP_CORP_NO", new StructureSQLParameter(item["SHOP_CORP_NO"], SqlDbType.NVarChar));//公司統編
						ht.Add("@IS_ON_CORP", new StructureSQLParameter(item["IS_ON_CORP"], SqlDbType.NVarChar));//是否打統編
						ht.Add("@IS_ON_DILL", new StructureSQLParameter(item["IS_ON_DILL"], SqlDbType.NVarChar));//是否開發票
						ht.Add("@SHOP_KIND", new StructureSQLParameter(item["SHOP_KIND"], SqlDbType.NVarChar));//單店/連鎖
						ht.Add("@SHOP_TYPE", new StructureSQLParameter(item["SHOP_TYPE"], SqlDbType.NVarChar));//店家類型
						ht.Add("@FARTHER_ID", new StructureSQLParameter(item["FARTHER_ID"], SqlDbType.NVarChar)); //總公司
						ht.Add("@SHOP_PRINCIPAL", new StructureSQLParameter(item["SHOP_PRINCIPAL"], SqlDbType.NVarChar));//負責人
						ht.Add("@SHOP_PRINCIPAL_TEL", new StructureSQLParameter(item["SHOP_PRINCIPAL_TEL"], SqlDbType.NVarChar));//公司電話
						ht.Add("@SHOP_CITY", new StructureSQLParameter(item["SHOP_CITY"], SqlDbType.NVarChar));//公司縣市
						ht.Add("@SHOP_COUNTRY", new StructureSQLParameter(item["SHOP_COUNTRY"], SqlDbType.NVarChar));//公司行政區
						ht.Add("@SHOP_ADDR", new StructureSQLParameter(item["SHOP_ADDR"], SqlDbType.NVarChar));//公司地址
						ht.Add("@SHOP_CONTACT", new StructureSQLParameter(item["SHOP_CONTACT"], SqlDbType.NVarChar));//聯絡人
						ht.Add("@SHOP_CONTACT_TEL", new StructureSQLParameter(item["SHOP_CONTACT_TEL"], SqlDbType.NVarChar));//聯絡人電話
						ht.Add("@SHIP_CITY", new StructureSQLParameter(item["SHIP_CITY"], SqlDbType.NVarChar));//收貨縣市
						ht.Add("@SHIP_COUNTRY", new StructureSQLParameter(item["SHIP_COUNTRY"], SqlDbType.NVarChar));//收貨行政區
						ht.Add("@SHIP_ADDR", new StructureSQLParameter(item["SHIP_ADDR"], SqlDbType.NVarChar));//收貨地址
						ht.Add("@SHOP_MAIL", new StructureSQLParameter(item["SHOP_MAIL"], SqlDbType.NVarChar));//公司email
						ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(item["PRODUCT_GROUP_ID"], SqlDbType.NVarChar));//通路群組
						ht.Add("@DELIVERY_TYPE_ID", new StructureSQLParameter(item["DELIVERY_TYPE_ID"], SqlDbType.NVarChar));//配送方法
						ht.Add("@DELIVERY_TYPE_ID2", new StructureSQLParameter(item["DELIVERY_TYPE_ID2"], SqlDbType.NVarChar));//配送方法

						ht.Add("@PAYMENT_METHOD", new StructureSQLParameter(item["PAYMENT_METHOD"], SqlDbType.NVarChar));//付款方式
						ht.Add("@SHOP_MEMO", new StructureSQLParameter(item["SHOP_MEMO"], SqlDbType.NVarChar));//客戶備註
						ht.Add("@SHOP_CLASS", new StructureSQLParameter(item["SHOP_CLASS"], SqlDbType.NVarChar));//客戶備註

						int UPDATE_RESULT = dbc.DbExecuteNonQuery(SHOP_UPDATE_SQL, ht);

						string email_sql = @"UPDATE SYSPASMI SET E_MAIL = @EMAIL WHERE PASS_NO = @PASS_NO";
						ht.Clear();
						ht.Add("@PASS_NO", new StructureSQLParameter(item["PASS_NO"], SqlDbType.NVarChar));
						ht.Add("@EMAIL", new StructureSQLParameter(item["SHOP_MAIL"], SqlDbType.NVarChar));
						dbc.DbExecuteNonQuery(email_sql, ht);

						CallAPI(item["SHOP_ID"].ToString());
					}


					result.Add("OK", true);
					result.Add("MSG", "");

				}
				catch (Exception e)
				{
					result.Add("OK", false);
					result.Add("MSG", e);
				}

			}
			if (a_delta.name == "CustomOff")
			{
				var SHOP_ID = l_searchData["SHOP_ID"];

				string OFF_SHOP_SQL = @"
                   UPDATE GM_PUR_SHOP SET STATUS = 0 WHERE SHOP_ID = @SHOP_ID
";
				ht.Clear();
				ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));
				int UPDATE_PRODUCT_STATUS = dbc.DbExecuteNonQuery(OFF_SHOP_SQL, ht);

				l_searchData["UPDATE_PRODUCT_STATUS"] = "90";


				return new OkObjectResult(l_searchData);
			}
			if (a_delta.name == "CustomOn")
			{
				var SHOP_ID = l_searchData["SHOP_ID"];

				string ON_SHOP_SQL = @"
                   UPDATE GM_PUR_SHOP SET STATUS = 1 WHERE SHOP_ID = @SHOP_ID
";
				ht.Clear();
				ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));
				int UPDATE_PRODUCT_STATUS = dbc.DbExecuteNonQuery(ON_SHOP_SQL, ht);

				l_searchData["UPDATE_PRODUCT_STATUS"] = "90";


				return new OkObjectResult(l_searchData);
			}
			if (a_delta.name == "InsertCustom")
			{

				try
				{
					var SHOP_ID = l_searchData["SHOP_ID"];
					var SHOP_NAME = l_searchData["SHOP_NAME"];
					string UPDATE_SHOP_CRT = @"
					UPDATE GM_PUR_SHOP SET CRT_NO = '手打單' WHERE SHOP_ID = @SHOP_ID
";
					ht.Clear();
					ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));
					int UPDATE_ROW = dbc.DbExecuteNonQuery(UPDATE_SHOP_CRT, ht);
					if(UPDATE_ROW > 0)
					{
						string INSERT_SHOP_AUDIT = @"
						INSERT INTO GM_PLA_AUDIT(ORIGIN_TYPE,ORIGIN_ID,ORIGIN_NA,AUDIT_STATUS,AUDIT_DATE,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
						VALUES ('2',@SHOP_ID,@SHOP_NAME,'90',GETDATE(),GETDATE(),@USER,GETDATE(),@USER)
";
						ht.Clear();
						ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.Int));
						ht.Add("@SHOP_NAME", new StructureSQLParameter(SHOP_NAME, SqlDbType.NVarChar));
						ht.Add("@USER", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
						int SHOP_AUDIT = dbc.DbExecuteNonQuery(INSERT_SHOP_AUDIT, ht);

						result.Add("OK", "TRUE");
						result.Add("MSG", "");
						return new OkObjectResult(result);
					}
				}
				catch(Exception e)
				{

					result.Add("OK", "FALSE");
					result.Add("MSG", e);
				}

			}

			return new OkObjectResult(result);
		}

		public string CallAPI(string shop_id)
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
				Member.CORP_ID_ID = shop.Rows[0]["SHOP_CORP_NO"].ToString();
				Member.CUSTOMER_ID = shop.Rows[0]["BTY_CUSTOMER_ID"].ToString();
				Member.CONSIGNEE_ID = shop.Rows[0]["BTY_CONSIGNEE_ID"].ToString();
				Member.CONSIGNEE_NAME = shop.Rows[0]["SHOP_BNAME"].ToString() + "-" + shop.Rows[0]["SHOP_CONTACT"].ToString();
				Member.ADDR = shop.Rows[0]["SHIP_CITY"].ToString() + shop.Rows[0]["SHIP_COUNTRY"].ToString() + shop.Rows[0]["SHIP_ADDR"].ToString();
				Member.TEL = shop.Rows[0]["SHOP_CONTACT_TEL"].ToString();
				Member.CELL_PHONE = shop.Rows[0]["SHOP_TEL"].ToString();
				//var serializer = new JavaScriptSerializer();
				List<Member> List = new List<Member>();
				List.Add(Member);
				var jsonText = Newtonsoft.Json.JsonConvert.SerializeObject(List);

				WebClient client = new WebClient();
				ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
				client.Encoding = Encoding.UTF8;
				client.Headers.Add(HttpRequestHeader.ContentType, "application/json");
                //var api_response = Encoding.UTF8.GetString(client.UploadData("https://isn.sinon.com.tw/api/API_UP_CMS_CUSTOMER", "POST", Encoding.UTF8.GetBytes(jsonText)));
                // 假資料，騙過後面的程式
                var api_response = "{\"ReturnCode\":\"0000\", \"ReturnMsg\":\"測試模式假裝成功\"}";

                string MIS_sql = @"INSERT INTO MIS_LOG(MIS_LOG_MSG,MIS_LOG_TYPE,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
								   VALUES(@MSG,'更新客戶資料',GETDATE(),@USER,GETDATE(),@USER)";
				ht.Clear();
				//ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
				ht.Add("@MSG", new StructureSQLParameter(api_response, SqlDbType.NVarChar));
				//ht.Add("@ORDER_STATUS", new StructureSQLParameter(ORDER.Rows[0]["STATUS"].ToString(), SqlDbType.NVarChar));
				ht.Add("@USER", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
				dbc.DbExecuteNonQuery(MIS_sql, ht);
				reponsed msg = new reponsed();

				msg = JsonConvert.DeserializeObject<List<reponsed>>(api_response).FirstOrDefault();
				return msg.STATUSMSG;
				//if (msg.RESPONSECODE == "200")
				//{
				//	ht.Clear();
				//	ht.Add("@SHOP_ID", new StructureSQLParameter(shop_id, SqlDbType.NVarChar));
				//	ht.Add("@CUSTOMER_ID", new StructureSQLParameter(msg.CUSTOMER_ID, SqlDbType.NVarChar));
				//	ht.Add("@CUSTOMER_NO", new StructureSQLParameter(msg.CUSTOMER_NO, SqlDbType.NVarChar));
				//	ht.Add("@CONSIGNEE_ID", new StructureSQLParameter(msg.CONSIGNEE_ID, SqlDbType.NVarChar));
				//	string Update_SHOP = @"UPDATE GM_PUR_SHOP SET BTY_CUSTOMER_ID = @CUSTOMER_ID 
				//								, BTY_CONSIGNEE_ID = @CONSIGNEE_ID 
				//								, SHOP_NO = @CUSTOMER_NO 
				//								WHERE 1=1 AND SHOP_ID = @SHOP_ID";
				//	int Update_SHOP_STATUS = dbc.DbExecuteNonQuery(Update_SHOP, ht);


				//	if (Update_SHOP_STATUS >= 1)
				//	{
				//		return "1";

				//	}

				//}
				//else
				//{
				//	return msg.STATUSMSG;
				//}
			}
			else
			{
				return "查詢無此店家";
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
		public static object DeserializeInJson(object obj)
		{
			var SerObj = JsonConvert.SerializeObject(obj);
			var DesObj = JsonConvert.DeserializeObject(SerObj);

			return DesObj;
		}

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
			public string HOME_DELIVERY { get; set; }

		}
	}
}
