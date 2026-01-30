using KSIKernel_Core;
using KSIKernel_Core.CryptoHelper;
using KSIKernel_Core.Database;
using yumeisal.App_Libs;
using yumeisal.Extensions;
using yumeisal.Resources.Views.Home;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Net.Mail;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Threading.Tasks;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Web;

namespace yumeisal.Controllers
{
	public class HomeController : Controller
	{
		MyLogger myUserlogger = new MyLogger(LoggerType.USER, "HomeController");
		private readonly IStringLocalizer _stringLocalizer;
		private IActionContextAccessor _actionContextAccessor;
		private IConfiguration _config;
		private IUrlHelper _urlHelper;
		private const string revokeUri = "https://notify-api.line.me/api/revoke";

		public HomeController(IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
		{
			this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
			this._actionContextAccessor = actionContextAccessor;
			this._config = config;
			this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
		}
		public IActionResult HomeWeb()
        {
			string _clientid = _config.GetValue<string>("ProgramPrj:Type");
			if (_clientid == "1")
			{
				return Redirect("/HOMEWEB/LOGIN/LOGIN");

			}
			if (_clientid == "2")
			{
				return Redirect("/HOME/LOGIN");

			}

			return Redirect("/HOMEWEB/LOGIN/LOGIN");
<<<<<<< .mine

		}
||||||| .r288
        }
=======
		}
>>>>>>> .r314
		public IActionResult Index(string mnuId)
		{
			string _clientid = _config.GetValue<string>("ProgramPrj:Type");


			if (_clientid == "1")
			{
				if (HttpContext.Session.GetObject<UserInfo_fronted>("FRONTED_USERINFO") == null && HttpContext.Session.GetObject<UserInfo>("_USERINFO") == null)
				{
					return Redirect("/HOMEWEB/LOGIN/LOGIN");
				}
				else if (HttpContext.Session.GetObject<UserInfo_fronted>("FRONTED_USERINFO") != null && HttpContext.Session.GetObject<UserInfo>("_USERINFO") == null)
				{
					return Redirect("/HOMEWEB/LOGIN/LOGIN");
				}
			}


<<<<<<< .mine
			if (HttpContext.Session.GetObject<UserInfo>("FRONTED_USERINFO") == null && HttpContext.Session.GetObject<UserInfo>("_USERINFO") == null)
			{
				return Redirect("/HOME/LOGIN");
			}


||||||| .r288
=======



>>>>>>> .r314
			//return View("Login");
			ViewBag.Title = "Home Page";
			ViewBag.PASS_NA = UserInfo.getUserInfo(HttpContext.Session).PASS_NA;
			ViewBag.defaultPage = true;
			ViewBag.defaultMnuId = "11";

			if (!string.IsNullOrWhiteSpace(mnuId))
			{
				//檢查首頁是否有權限
				var l_userInfo = UserInfo.getUserInfo(HttpContext.Session);

				UserPermissions l_pri = new UserPermissions(l_userInfo.PASS_NO, mnuId, l_userInfo.IsSupUser);
				if (l_pri.CanUse)
				{
					ViewBag.defaultMnuId = mnuId;
				}
			}

			//if (_clientid == "1")
			//{
			//	return Redirect("/HOMEWEB/Login/Login");
			//}


			//if (_clientid == "2")
			//{
			//	return Redirect("/HOME/Login");
			//}

			return View();
		}

		public ActionResult Goto()
		{
			var l_area = Request.Query.Where(o => o.Key == "area").Select(o => o.Value.FirstOrDefault()).FirstOrDefault();//+"_default";
			var l_controller = Request.Query.Where(o => o.Key == "controller").Select(o => o.Value.FirstOrDefault()).FirstOrDefault();
			var l_prog_id = Request.Query.Where(o => o.Key == "prog_id").Select(o => o.Value.FirstOrDefault()).FirstOrDefault();
			var id = Request.Query.Where(o => o.Key == "id").Select(o => o.Value.FirstOrDefault()).FirstOrDefault();

			var l_userInfo = UserInfo.getUserInfo(HttpContext.Session);
			var l_fronted_userInfo = UserInfo_fronted.getUserInfo(HttpContext.Session);
			
			if (l_userInfo == null)
			{
				return Redirect("/Home/Login");
			}


			#region 判斷是否使用預設密碼登入

			if (UserInfo.getUserInfo(HttpContext.Session).PASS_NO.ToUpper() != "KSI" && isDefault(UserInfo.getUserInfo(HttpContext.Session).PASS_NO, UserInfo.getUserInfo(HttpContext.Session).PASS_WD))
			{
				l_area = "SYS";
				l_controller = "SYSPAS020";
				l_prog_id = "0";
				id = "7";
			}

			#endregion

			#region 判斷密碼是否到期

			if (UserInfo.getUserInfo(HttpContext.Session).PASS_NO.ToUpper() != "KSI" && isDateline(UserInfo.getUserInfo(HttpContext.Session).PASS_NO))
			{
				l_area = "SYS";
				l_controller = "SYSPAS020";
				l_prog_id = "0";
				id = "6";
			}

			#endregion

			HttpContext.Session.SetString("_ID", id);
			HttpContext.Session.SetString("_PROG_NO", l_controller.ToUpper());
			HttpContext.Session.SetString("_PROG_ID", l_prog_id.ToUpper());

			UserPermissions l_pri = new UserPermissions(l_userInfo.PASS_NO, id, l_userInfo.IsSupUser);
			if (!l_pri.CanUse)
			{
				ViewBag.Area = l_area;
				ViewBag.Prog_No = l_controller;
				ViewBag.Prog_Id = l_prog_id;
				return View("AccessDenied");
			}
			else
			{
				if (!l_pri.IsAvailable)
				{
					ViewBag.Area = l_area;
					ViewBag.Prog_No = l_controller;
					ViewBag.Prog_Id = l_prog_id;
					ViewBag.Run_day = l_pri.Run_day;
					ViewBag.Run_wday = l_pri.Run_wday;
					ViewBag.Run_time_b = l_pri.Run_time_b;
					ViewBag.Run_time_e = l_pri.Run_time_e;
					return View("NotAvailable");
				}
				else
				{
					UserPermissions.clearUserPri(HttpContext.Session);
					UserPermissions.saveUserPri(l_pri, HttpContext.Session);

					return RedirectToAction("Index", l_controller, new { area = l_area, id = id, prog_id = l_prog_id });

				}
			}
		}

		public IActionResult Login()
		{
			


			string _clientid = _config.GetValue<string>("ProgramPrj:Type");

			if (_clientid == "1")
			{
				return Redirect("/HOMEWEB/Login/Login");
			}

			if (HttpContext.Session.GetObject<UserInfo>("_USERINFO") != null)
			{
				return RedirectToAction("INDEX");
			}

			return View();
		}

		//忘記密碼
		public IActionResult Forget()
		{
			return View();
		}

		//變更密碼
		public IActionResult ResetPassword(string passno, string token)
		{

			DBController dbc = new DBController();
			Hashtable ht = new Hashtable();
			string sql = @" /*[Home].[ResetPassword] 更改密碼驗證*/
select 'success'
from SYSPASFG m
where UPPER(m.pass_no) = UPPER(@PASS_NO) and m.token = @TOKEN and (DATEDIFF(DAY, m.apply_time,@NOWDATE) = 0) ";
			ht.Add("@PASS_NO", new StructureSQLParameter(passno, SqlDbType.NVarChar));
			ht.Add("@TOKEN", new StructureSQLParameter(token, SqlDbType.VarChar));
			ht.Add("@NOWDATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), SqlDbType.DateTime));

			string result = dbc.DbExecuteScalar_Str(sql, ht);

			if (result == "success")
			{
				ViewBag.passNo = passno;
				
				ViewBag.token = token;
				return View();
			}
			else
			{
				return View("ERROR");
			}
		}

		public IActionResult Logout()
		{
			//TODO: 改用ILogger
			myUserlogger.userId = UserInfo.PassNo(HttpContext.Session);
			myUserlogger.WriteLog(LogType.Info, "[Logout]");

			HttpContext.Session.Clear();
			//不要 reuse the session ID
			// To guarantee that a new session ID is used
			Response.Cookies.Delete("ASP.NET_SessionId");
			return View();
		}

		private string newValidateCode()
		{
			ValidateCode l_vCode = new ValidateCode();
			string l_code = l_vCode.CreateValidateCode(5);
			return l_code;
		}
		//回傳驗証碼圖片
		public IActionResult GetValidateCode()
		{
			string l_code = newValidateCode();
			ValidateCode l_vCode = new ValidateCode();
			//改成大寫圖示
			byte[] l_bytes = l_vCode.CreateValidateGraphic(l_code.ToUpper());
			HttpContext.Session.SetObject("CODE", l_code);
			return File(l_bytes, @"image/jpeg");
		}

		#region 判斷是否使用預設密碼
		private bool isDefault(string pass_no, string pass_wd)
		{
			bool isDefault = false;

			string _sql = @"SELECT * FROM SYSPASHISTORY WHERE PASS_NO = @PASS_NO";

			DBController dbc = new DBController();
			Hashtable ht = new Hashtable();
			DataTable dt = new DataTable();
			ht.Add("@pass_no", new StructureSQLParameter(pass_no, SqlDbType.NVarChar));
			dt = dbc.FillDataTable(_sql, ht);

			if (dt.Rows.Count == 0)
				return true;
			else
			{
				isDefault = pass_wd.Equals(General.nvl(dt.Rows[0]["pwd_org"], ""));
			}

			return isDefault;
		}

		#endregion

		#region 判斷是否需修改密碼
		private bool isDateline(string pass_no)
		{
			string _sql = @"SELECT * FROM SYSPASMI WHERE PASS_NO = @PASS_NO";

			DBController dbc = new DBController();
			Hashtable ht = new Hashtable();
			DataTable dt = new DataTable();
			ht.Add("@pass_no", new StructureSQLParameter(pass_no, SqlDbType.NVarChar));
			dt = dbc.FillDataTable(_sql, ht);

			if (dt.Rows.Count == 0)
				return true;
			else
			{
				return Convert.ToDateTime(General.nvl(dt.Rows[0]["pwd_reset_date"].ToString(), "1900-01-01 00:00:00.000")) <= DateTime.Now;
			}
		}

		#endregion

		public IActionResult Error()
		{
			return View("ERROR");
		}

		public IActionResult NotAvailable()
		{
			return View("NotAvailable");
		}

		public IActionResult SetCulture(string culture, string returnUrl)
		{
			// Validate input 
			culture = CultureHelper.getImplementedCulture(culture);

			if (Request.Cookies.ContainsKey("_culture"))
			{
				Response.Cookies.Append("_culture", culture);
			}
			else
			{
				Response.Cookies.Append("_culture", culture, new CookieOptions
				{
					Expires = DateTime.Now.AddYears(1)
				});
			}

			return Redirect(returnUrl);
		}

		public ActionResult AfterLineNotifyLogin(string state, string code, string error, string error_description)
		{
			#region line notify參數
			string _clientid = _config.GetValue<string>("LineNotifySettings:LineNotifyClientId");
			string _redirecturi = _config.GetValue<string>("LineNotifySettings:LineNotifyUrl");
			string _clientsecret = _config.GetValue<string>("LineNotifySettings:LineNotifyClientSecret");
			#endregion

			if (!string.IsNullOrEmpty(error))
			{//用戶沒授權你的LineApp
				ViewBag.error = error;
				ViewBag.error_description = error_description;
				return View();
			}

			if (TempData["state"] == null)
			{//可能使用者停留Line登入頁面太久

				return Content("頁面逾期");

			}

			if (Convert.ToString(TempData["state"]) != state)
			{//使用者原先Request QueryString的TempData["state"]和Line導頁回來夾帶的state Querystring不一樣，可能是parameter tampering或CSRF攻擊

				return Content("state驗證失敗");

			}

			if (Convert.ToString(TempData["state"]) == state)
			{
				//state字串驗證通過
				Dictionary<string, object> l_result = new Dictionary<string, object>();

				string Url = "https://notify-bot.line.me/oauth/token";

				ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };
				ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
				HttpWebRequest request = (HttpWebRequest)WebRequest.Create(Url);

				request.Method = "POST";
				request.KeepAlive = true; //是否保持連線
				request.ContentType = "application/x-www-form-urlencoded";
				string posturi = "";
				posturi += "grant_type=authorization_code";
				posturi += "&code=" + code; //Authorize code
				posturi += "&redirect_uri=" + _redirecturi;
				posturi += "&client_id=" + _clientid;
				posturi += "&client_secret=" + _clientsecret;

				byte[] bytes = Encoding.UTF8.GetBytes(posturi);//轉byte[]

				using (var stream = request.GetRequestStream())
				{
					stream.Write(bytes, 0, bytes.Length);
				}

				var response = (HttpWebResponse)request.GetResponse();

				var responseString = new StreamReader(response.GetResponseStream()).ReadToEnd();//回傳JSON
				responseString = "[" + responseString + "]";
				response.Close();

				var token = JsonConvert.DeserializeObject<JArray>(responseString)[0]["access_token"].ToString();
				var Status = JsonConvert.DeserializeObject<JArray>(responseString)[0]["status"].ToString();
				

				Hashtable l_ht = new Hashtable();
				DBController l_dbc = new DBController();

				string _strSql = @"UPDATE SYSPASMI
SET LINE_NOTIFY_TOKEN = @LineToken
,UPD_DATE = GETDATE()
,UPD_NO = @UPD_NO
WHERE 1=1
and PASS_NO = @PASS_NO";

				l_ht.Clear();
				l_ht.Add("@LineToken", new StructureSQLParameter(token, SqlDbType.NVarChar));
				// 1為後台使用者 2為前台使用者
				if(HttpContext.Session.GetString("user") == "1")
                {
					l_ht.Add("@PASS_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NO, SqlDbType.NVarChar));

					l_ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NO, SqlDbType.NVarChar));
				}
                else
                {
					l_ht.Add("@PASS_NO", new StructureSQLParameter(UserInfo_fronted.getUserInfo(HttpContext.Session).PASS_NO, SqlDbType.NVarChar));

					l_ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo_fronted.getUserInfo(HttpContext.Session).PASS_NO, SqlDbType.NVarChar));
				}
				
				try
				{
					l_dbc.DbExecuteNonQuery(_strSql, l_ht);
				}
				catch (Exception e)
				{
				}

				ViewBag.access_token = token;
				ViewBag.status = Status;
			}
			return View();
		}


	}

	public class apiLoginController : ControllerBase
	{
		MyLogger myUserlogger = new MyLogger(LoggerType.USER, "apiLoginController");

		[HttpPost]
		public IActionResult Login()
		{
			return Redirect("Home/Index");
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
		{
			Dictionary<string, object> l_oldRow = a_delta.oldRow;

			string l_PASS_NO = l_oldRow["PASS_NO"].ToString();
			string l_PASS_WD = l_oldRow["PASS_WD"].ToString();

			Regex regex = new Regex(@"^.*(?=.{8,})(?=.*\d)(?=.*[a-zA-Z]).*$");

			string l_CODE = l_oldRow["CODE"].ToString();
			string l_Msg = "";
			var l_Session = HttpContext.Session;

			//if (l_Session.GetString("CODE").ToUpper() != l_CODE.ToUpper())
			//{
			//   l_Msg = "驗証碼錯誤！";
			//}
			//else
			//{ 
			UserInfo l_user = new UserInfo(l_PASS_NO, l_PASS_WD, l_Session, ref l_Msg);
			//}
			Dictionary<string, object> l_dic = new Dictionary<string, object>();
			//通過
			if (string.IsNullOrEmpty(l_Msg))
			{
				l_dic.Add("OK", "TRUE");
				l_dic.Add("MSG", "");
				myUserlogger.userId = l_PASS_NO;
				myUserlogger.WriteLog(LogType.Info, "[Login Successes]");
				//HttpContext.Current.Application.Lock();
				//if (((List<String>)HttpContext.Current.Application["OnLineUserName"]).IndexOf(l_PASS_NO) == -1)
				//    ((List<String>)HttpContext.Current.Application["OnLineUserName"]).Add(l_PASS_NO);
				//HttpContext.Current.Application.UnLock();
				l_Session.SetObject("LOGOUTTIMER", DateTime.Now);
			}
			else
			{
				l_dic.Add("OK", "FALSE");
				l_dic.Add("MSG", l_Msg);
				myUserlogger.WriteLog(LogType.Info, "[Login Error]" + l_Msg + "[" + l_PASS_NO + "]");
			}

			return new OkObjectResult(l_dic);
		}
		/// <summary>
		/// ----查詢特定資料 ----------------------------------------------
		/// Post: /api/api程式名稱/QuOther
		/// </summary>
		/// <returns>return DataSet</returns>
		/*
        [System.Web.Http.HttpPost]
        public IActionResult QuOther(DeltaQuOther a_delta)
        {
            MasterClass l_Master = new MasterClass();
            //var Session = _httpContextAccessor.HttpContext.Session;
            //檢查參數
            string l_err = Utility.ckDelta(a_delta);
            if (!string.IsNullOrEmpty(l_err))
            {
                return new ExceptionResult(new Exception(l_err), this);
            }

            StringBuilder l_SQL = new StringBuilder();
            Hashtable l_ht = new Hashtable();
            Dictionary<string, object> l_oldRow = a_delta.oldRow;
            string l_name = a_delta.name.ToUpper();
            //欲查詢的資料
            if (l_name == "LOGIN".ToUpper())
            {
                l_SQL.Append("Select * ");
                l_SQL.Append(" from SYSPASMI M ");
                l_SQL.Append("where 1=1 ");
                l_SQL.Append("  and PASS_NO=@PASS_NO");
                l_SQL.Append("  and PASS_WD=@PASS_WD");
                //加入條件及參數值
                l_ht.Add("@PASS_NO", new StructureSQLParameter(l_oldRow["PASS_NO"], SqlDbType.NVarChar));
                l_ht.Add("@PASS_WD", new StructureSQLParameter(l_oldRow["PASS_WD"], SqlDbType.NVarChar));
                l_Master.addOpData(l_name, l_SQL.ToString(), l_ht);
            }
            //回傳DataSet
            return l_Master.doQuOther(this);
        }
         */

	}

	public class apiIndexController : MasterApiController, IApiController.Q
	{
		public override MasterClass getMaster(ISession session)
		{
			//SQL必須加入1=1條件
			StringBuilder l_SQL = new StringBuilder();

			if (UserInfo.getUserInfo(session) == null)
				return null;

			if (UserInfo.getUserInfo(session).IsSupUser)
			{
				l_SQL.Append(@"
WITH A    ( LEVEL,ID,parentId,PROG_NA ,PROG_NO, PROG_ID, ITEM_NO, MNU_TYPE, url_path, clt_ok )   
AS( SELECT  1,ID,parentId,PROG_NA ,PROG_NO, PROG_ID, SORTNO, MNU_TYPE , url_path, clt_ok    
FROM SYSMNUMI           
WHERE ParentId = 0    
UNION ALL            
SELECT  A.LEVEL + 1,M.ID,M.parentId,M.PROG_NA ,M.PROG_NO,       
M.PROG_ID, M.SORTNO, M.MNU_TYPE , M.url_path , M.clt_ok         
FROM SYSMNUMI M INNER JOIN A ON  A.ID = M.parentId  
)

select A.ID,A.parentId, A.prog_no,  case when L.name is null then A.prog_na else L.name end as text,   A.prog_id,    
case when A.mnu_type = 'P' then case when A.clt_ok ='Y' then A.mnu_type else 'N' end else A.mnu_type end as type,    
A.url_path   from A   left join sysmnulng L on ( A.ID = L.mnuId and @CULTURE_ID <> -1 and @CULTURE_ID = L.ID )   
where 1=1   ORDER BY A.parentId, A.ITEM_NO  ");
			}
			else
			{
				l_SQL.Append(@" WITH A ( LEVEL,ID,parentId,PROG_NA ,PROG_NO, PROG_ID, ITEM_NO, MNU_TYPE, url_path, clt_ok )   
     AS (SELECT 1, 
	 M.id,
	 M.parentId,
                M.PROG_NA, 
                M.PROG_NO, 
                M.PROG_ID, 
                M.SORTNO, 
                M.MNU_TYPE, 
                M.url_path, 
                M.clt_ok
         FROM SYSMNUMI M
              INNER JOIN SYSPASMV P ON P.PASS_NO = @PASS_NO
                                       AND (ISNULL(P.CAN_USE, 'N') <> 'N')
                                       AND P.ID = M.ID
                                       AND p.Display = 'Y'
UNION ALL            
SELECT  A.LEVEL + 1,M.ID,M.parentId,M.PROG_NA ,M.PROG_NO,       
M.PROG_ID, M.SORTNO, M.MNU_TYPE , M.url_path , M.clt_ok         
FROM SYSMNUMI M INNER JOIN A ON  A.parentId = M.ID )

select distinct A.ID,A.parentId, A.prog_no,  case when L.name is null then A.prog_na else L.name end as text,   A.prog_id,    
case when A.mnu_type = 'P' then case when A.clt_ok ='Y' then A.mnu_type else 'N' end else A.mnu_type end as type,    
A.url_path,A.ITEM_NO   from A   left join sysmnulng L on ( A.ID = L.mnuId and @CULTURE_ID <> -1 and @CULTURE_ID = L.ID )   
where 1=1   order by A.parentId,A.ITEM_NO ");
			}
			//回傳Master Object 
			return new MasterClass()
			{
				tableName = "SYSMNUMI",
				isNoDataFirstLoad = false, //程式第一次載入時是否有資料
				isPaging = false, //是否啟動分頁功能
				sQL = l_SQL.ToString(),
				keyField = new string[1] { "PROG_NO" },
				notNullField = new string[2] { "PROG_NO", "PROG_ID" },//不可空白欄位
				noEditButInsertField = new string[1] { "PROG_NO" },//不可編輯,但可新增欄位
				noEditField = new string[3] { "UPD_NO", "CRT_NO", "CRT_DATE" }, //不可編輯欄位 
				noCopyField = null,//不複製欄位
				searchData = new SearchClass() { },//查詢條件預設值
				isUpperCase = false
			};
		}

		public class SearchClass : ISearchClass
		{
			//系統代碼
			public string SYS_ID { get; set; }
		}

		/// <summary>
		/// ----初始化 initializing ----------------------------------------------
		/// GET: /api/api程式名稱/Init
		/// </summary>
		/// <returns>Return MasterClass</returns>
		[HttpGet]
		public IActionResult Init()
		{
			this.Searching += l_Master_Searching; //加入查詢條件
			this.Initialing += l_Master_Initialing; //加入下拉元件
			return this.doInitResult();
		}

		void l_Master_Initialing(object sender, EventArgs e)
		{
			//加入來自SQL的下拉，命名為BUYER
			//   this.addOpData("BUYER", "Select BUY_NO as [KEY], BUY_NA as [DESC] from MKFBUYMI M order by M.BUY_NO ");//命名為COMSYS_ID
		}
		/// <summary>
		/// ----查詢doSearch ----------------------------------------------
		/// Post: /api/api程式名稱/Search
		/// </summary>
		/// <returns>return TransDataClass</returns>
		[HttpPost]
		public IActionResult Search(SearchClass a_Search)
		{
			this.Searching += l_Master_Searching; //加入查詢條件
			return this.doSearchResult(a_Search);
		}

		//查詢事件，組SQL
		void l_Master_Searching(object sender, SearchingEventArgs e)
		{
			SearchClass l_Search = (SearchClass)e.SearchData;

			string l_SQL = "";
			UserInfoData l_userInfo = UserInfo.getUserInfo(HttpContext.Session);
			if (!l_userInfo.IsSupUser)
			{
				e.ht.Add("@PASS_NO", new StructureSQLParameter(l_userInfo.PASS_NO, SqlDbType.NVarChar));
			}

			int cultureCode = -1;
			try
			{
				cultureCode = (int)CultureHelper.getCurrentLanguage();
			}
			catch { }

			e.ht.Add("@CULTURE_ID", new StructureSQLParameter(cultureCode, SqlDbType.Int));

			//e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
		}

		/// <summary>
		/// ----公告訊息 LoadNews ----------------------------------------------
		/// Post: /api/api程式名稱/LoadNews
		/// </summary>
		/// <returns>return DataSet</returns>
		[System.Web.Http.HttpGet]
		public IActionResult LoadNews()
		{
			if (UserInfo.getUserInfo(HttpContext.Session) == null)
				return null;

			Hashtable ht = new Hashtable();

			StringBuilder l_SQL = new StringBuilder();
			l_SQL.Append(@"SELECT TOP 5 mi.news_no
,isNull(ti.isread,'') as isread
      ,mi.news_date
      ,mi.news_title
      ,mi.news_content
    ,pa.pass_na crt_userna
  FROM SYSNEWSMI mi
  Left Join SYSNEWSTI ti on (ti.news_no = mi.news_no and ti.pass_no = @PASS_NO) 
Left Join SYSPASMI pa on (pa.pass_no = mi.crt_user)
  where 1=1 
  and mi.news_isover = '0'
  and (MI.NEWS_BDATE is null or MI.NEWS_BDATE <= GETDATE())
  and (MI.NEWS_EDATE is null or MI.NEWS_EDATE >= GETDATE())
order by mi.news_date desc,mi.news_weight desc ");
			var Session = HttpContext.Session;
			ht.Add("@PASS_NO", new StructureSQLParameter(UserInfo.PassNo(Session), SqlDbType.VarChar));
			this.addOpData("LOADNEWS", l_SQL.ToString(), ht);
			//回傳DataSet
			return this.doQuOther();
		}


		/// <summary>
		/// 取得剩餘秒數
		/// </summary>
		/// <param name="a_delta"></param>
		/// <returns></returns>
		[System.Web.Http.HttpGet]
		public IActionResult getLogoutTimer()
		{
			var l_Session = HttpContext.Session;
			Dictionary<string, object> l_dic = new Dictionary<string, object>();

			if (UserInfo.getUserInfo(l_Session) == null || l_Session.GetObject<string>("LOGOUTTIMER") == null)
			{
				l_dic.Add("OK", "FALSE");
				l_dic.Add("MSG", "使用者連線已中斷，請重新登入系統！");
			}
			else
			{
				//TimeSpan tsp1 = new TimeSpan(DateTime.Parse(l_Session["LOGOUTTIMER"].ToString()).Ticks);
				//TimeSpan tsp2 = new TimeSpan(DateTime.Now.Ticks);

				//int sec = 0;
				//sec = (int)(tsp2.Subtract(tsp1).TotalSeconds);

				l_dic.Add("OK", "TRUE");
				//l_dic.Add("MSG", sec.ToString());
				l_dic.Add("PASS_NA", UserInfo.getUserInfo(l_Session).PASS_NA);
			}

			return new OkObjectResult(l_dic);
		}

		/// <summary>
		/// 更新倒數計時器
		/// </summary>
		/// <param name="a_delta"></param>
		/// <returns></returns>
		[System.Web.Http.HttpGet]
		public IActionResult setLogoutTimer()
		{
			var l_Session = HttpContext.Session;
			Dictionary<string, object> l_dic = new Dictionary<string, object>();

			l_Session.SetString("LOGOUTTIMER", DateTime.Now.ToString());
			l_dic.Add("OK", "TRUE");
			l_dic.Add("MSG", "");

			return new OkObjectResult(l_dic);
		}

		//public MasterClass getMaster()
		//{
		//    throw new NotImplementedException();
		//}
	}

	public class apiForgetController : ControllerBase
	{
		private readonly IStringLocalizer _stringLocalizer;
		private IActionContextAccessor _actionContextAccessor;
		private IConfiguration _config;
		private IUrlHelper _urlHelper;

		MyLogger myUserlogger = new MyLogger(LoggerType.USER, "apiForgetController");

		public apiForgetController(IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
		{
			this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
			this._actionContextAccessor = actionContextAccessor;
			this._config = config;
			this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
		{
			Dictionary<string, object> l_oldRow = a_delta.oldRow;
			string pass_No = l_oldRow["PASS_NO"].ToString();
			string email = l_oldRow["EMAIL"].ToString();
			//string l_CODE = l_oldRow["CODE"].ToString();
			//string l_Msg = "";
			var l_Session = HttpContext.Session;

			//驗證
			DBController dbc = new DBController();
			Hashtable ht = new Hashtable();
			string sql = @" /*[Forget].[QuOther] 忘記密碼驗證*/
select 'success'
from SYSPASMI m
where UPPER(m.pass_no) = UPPER(@PASS_NO) and m.e_mail = @E_MAIL  ";
			ht.Add("@PASS_NO", new StructureSQLParameter(pass_No, SqlDbType.NVarChar));
			ht.Add("@E_MAIL", new StructureSQLParameter(email, SqlDbType.NVarChar));
			string result = dbc.DbExecuteScalar_Str(sql, ht);

			Dictionary<string, object> l_dic = new Dictionary<string, object>();

			//驗證成功
			if (result == "success")
			{
				string code = pass_No + Guid.NewGuid().ToString("N");
				string sha = SHACryptoHelper.EncryptSHA512(code);

				Hashtable insertHt = new Hashtable();
				string insertSql = @" /*[Forget].[QuOther] insertSql*/
delete SYSPASFG where UPPER(pass_no) = UPPER(@PASS_NO)
INSERT INTO SYSPASFG (pass_no,e_mail,apply_time,token) VALUES (@PASS_NO,@E_MAIL,@APPLY_TIME,@TOKEN)";

				insertHt.Add("@PASS_NO", new StructureSQLParameter(pass_No, SqlDbType.NVarChar));
				insertHt.Add("@E_MAIL", new StructureSQLParameter(email, SqlDbType.NVarChar));
				insertHt.Add("@APPLY_TIME", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), SqlDbType.DateTime));
				insertHt.Add("@TOKEN", new StructureSQLParameter(sha, SqlDbType.VarChar));

				int insertResult = dbc.DbExecuteNonQuery(insertSql, insertHt);

				//讀取WebConfig MailServer參數
				string smtpServer = _config.GetValue<string>("MailServerSettings:SmtpServer");
				string smptMailFrom = _config.GetValue<string>("MailServerSettings:SmtpMailFrom");
				bool smtpIsAuth = _config.GetValue<bool>("MailServerSettings:SmtpIsAuth");
				string smtpAuthUsername = _config.GetValue<string>("MailServerSettings:SmtpAuthUsername");

				SecureString smtpAuthPassword = getPwdSecurity(_config.GetValue<string>("MailServerSettings:SmtpAuthPassword"));

				//發送email
				EmailHelper eh = new EmailHelper(smtpServer, "<" + email + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));

				//組出更改密碼路徑
				string url = _urlHelper.Action("ResetPassword", "Home", new { passno = pass_No, token = sha }, _urlHelper.ActionContext.HttpContext.Request.Scheme);

				// {0} 會員帳號  {1}變更密碼連結  {2}系統名稱
				string emailHtml = _stringLocalizer.GetString("EmailHtml");
				string sysName = _stringLocalizer.GetString("系統名稱");
				eh.body = string.Format(emailHtml, pass_No, url, sysName);
				eh.subject = string.Format(_stringLocalizer.GetString("EmailSubject"), sysName);

				try
				{
					eh.SendMail();
					l_dic.Add("OK", "TRUE");
					l_dic.Add("MSG", _stringLocalizer.GetString("驗證信已發送"));
					myUserlogger.WriteLog(LogType.Info, "[Forget Success]通過驗證，發送驗證信。");
				}
				catch (Exception ex)
				{
					l_dic.Add("OK", "FALSE");
					l_dic.Add("MSG", ex.ToString());
					myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
				}
			}
			else
			{
				l_dic.Add("OK", "FALSE");
				l_dic.Add("MSG", _stringLocalizer.GetString("驗證錯誤"));
				myUserlogger.WriteLog(LogType.Info, "[Forget Error]帳號或Email驗證錯誤。");
			}

			return new OkObjectResult(l_dic);
		}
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
	}

	public class apiResetPasswordController : ControllerBase
	{

		MyLogger myUserlogger = new MyLogger(LoggerType.USER, "apiResetPasswordController");

		[HttpPost]
		public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
		{
			Dictionary<string, object> l_oldRow = a_delta.oldRow;
			Dictionary<string, object> l_dic = new Dictionary<string, object>();

			string pass_No = l_oldRow["PASS_NO"].ToString();
			string pass_Wd = l_oldRow["PASS_WD"].ToString();
			string token = l_oldRow["TOKEN"].ToString();

			if (pass_Wd.Length < 4 || pass_Wd.Length > 16)
			{
				l_dic.Add("OK", "FALSE");
				l_dic.Add("MSG", RestPassword.密碼長度驗證錯誤);
				return new OkObjectResult(l_dic);
			}
			Regex regex = new Regex(@"^.*(?=.{8,})(?=.*\d)(?=.*[a-zA-Z]).*$");
			if (!regex.IsMatch(pass_Wd.ToString()))
			{
				l_dic.Add("OK", "FALSE");
				l_dic.Add("MSG", "密碼之長度至少8位(含)以上、且為英、數字混合");
				return new OkObjectResult(l_dic);
			}
			var l_Session = HttpContext.Session;


			DBController dbc = new DBController();
			Hashtable ht = new Hashtable();
			string sql = @" /*[Home].[ResetPassword] 更改密碼驗證*/
select 'success'
from SYSPASFG m
where UPPER(m.pass_no) = UPPER(@PASS_NO) and m.token = @TOKEN and (DATEDIFF(DAY, m.apply_time,@NOWDATE) = 0) 
delete SYSPASFG where UPPER(pass_no) = UPPER(@PASS_NO) and token = @TOKEN ";
			ht.Add("@PASS_NO", new StructureSQLParameter(pass_No, SqlDbType.NVarChar));
			ht.Add("@TOKEN", new StructureSQLParameter(HttpUtility.HtmlDecode(token), SqlDbType.VarChar));
			ht.Add("@NOWDATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), SqlDbType.DateTime));

			string result = dbc.DbExecuteScalar_Str(sql, ht);

			if (result == "success")
			{
				string sqlUpdate = @" /*[Home].[ResetPassword] 更新密碼*/
UPDATE SYSPASMI SET PASS_WD = @PASS_WD, PASS_SALT = @PASS_SALT, UPD_DATE = getdate() 
where UPPER(PASS_NO) = UPPER(@PASS_NO) ";
				Hashtable htUpdate = new Hashtable();

				string _salt = Guid.NewGuid().ToString("N");
				string sha256_PassWd = SHACryptoHelper.EncryptSHA256(_salt + pass_Wd);

				htUpdate.Add("@PASS_WD", new StructureSQLParameter(sha256_PassWd, SqlDbType.VarChar));
				htUpdate.Add("@PASS_SALT", new StructureSQLParameter(_salt, SqlDbType.VarChar));
				htUpdate.Add("@PASS_NO", new StructureSQLParameter(pass_No, SqlDbType.NVarChar));
				int count = dbc.DbExecuteNonQuery(sqlUpdate, htUpdate);
				
				if (count != 0)
				{
					//密碼更新成功。
					l_dic.Add("OK", "TRUE");
					l_dic.Add("MSG", RestPassword.密碼更新成功);
				}
				else
				{
					//密碼更新失敗，請重新執行忘記密碼，若問題持續發生請聯絡系統管理員。
					l_dic.Add("OK", "FALSE");
					l_dic.Add("MSG", RestPassword.密碼更新失敗);
				}
			}
			else
			{
				//密碼更新失敗，請重新執行忘記密碼，若問題持續發生請聯絡系統管理員。
				l_dic.Add("OK", "FALSE");
				l_dic.Add("MSG", RestPassword.密碼更新失敗);
			}

			return new OkObjectResult(l_dic);
		}
	}
}
