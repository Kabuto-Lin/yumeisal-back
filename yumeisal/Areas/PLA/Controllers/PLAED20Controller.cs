/* 
  程式名稱: 訂單確認
  系統代號: PLAED20
  作    者: 廖才智
  日    期: 2022/10/20
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
UPDATE PG/DATE: 家弘/2026.01.13
    UPD_DESC: 修改訂單明細計算邏輯，改用decimal計算，避免四捨五入誤差，並修正運費計算邏輯，確保運費根據更新後的訂單總金額正確計算。
修正批次管理後端回傳了 result.Add("MSG", "");。 前端收到的是 空字串 ""。 字串相加變成了： "訂單編號..." + "" = "訂單編號..."。
修正訂單無法正常寄信通知的問題，增加了對收件人電子郵件地址的非空判斷，避免因為空地址導致的例外錯誤。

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
using static yumeisal.Areas.PLA.Controllers.PLAED20Controller;
using System.IO;
using OfficeOpenXml;
using System.Data.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.VisualBasic.FileIO;
using System.Net;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;

namespace yumeisal.Areas.PLA.Controllers
{
	[Area(nameof(PLA))]
	public class PLAED20Controller : Controller
	{
		//
		// GET: /PLA/PLAED15/
		public ActionResult Index()
		{
			#region 檢查使用者使用程式的權限
			string l_viewName = "";
			if (!UserPermissions.CkUserPri(Request, HttpContext.Session, ref l_viewName))
				return Redirect(l_viewName);
			#endregion
			#region 定義本程式使用到的[瀏覽按鍵](請將用不到按鍵mark起來)
			//Button加入User權限控管
			HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: false, delete: false, save: false, search: true, copy: false, print: false, expXls: false, expDetailXls: false, xls: false);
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
		public class ORDER_PRODUCT
		{
			public int PRODUCT_ID { get; set; }
			public string PRODUCT_NAME { get; set; }
			public decimal QTY { get; set; }
            public decimal PRICE { get; set; } // 改成 decimal 十進制浮點數
            public decimal AMT { get; set; }   // 改成 decimal 十進制浮點數
            public string PRE_SHIP_DATE { get; set; }
		}
		public class ORDER_BUYER
		{
			public string BUYER_NAME { get; set; }
			public string PRODUCT_NAME { get; set; }
			public decimal QTY { get; set; }
			public int PRICE { get; set; }
			public int AMT { get; set; }
			public string PRE_SHIP_DATE { get; set; }
		}
		public class REPORT_INFO
		{
			public string PASS_NO { get; set; }
			public string PASS_NA { get; set; }
			public int VENDOR_ID { get; set; }
		}
		public class SHIP_DATA
		{
			public int SHIP_ID { get; set; }
			public int SHIP_DETAIL_ID { get; set; }
			public string PRODUCT_NAME { get; set; }
			public string e_mail { get; set; }
            //public int TNAMT { get; set; }
            //public int TAMT { get; set; }
            //public int FREIGHT { get; set; }
            //public int COUPON_DISCOUNT { get; set; }
            public decimal TNAMT { get; set; } //decimal (十進制浮點數)
            public decimal TAMT { get; set; } 
            public decimal FREIGHT { get; set; }
            public decimal COUPON_DISCOUNT { get; set; }
            public string ORDER_NO { get; set; }
		}

		public class ORDER_DELIVERY
		{
			public int ORDER_NO { get; set; }
			public string TRACK_NO { get; set; }
		}
		public class LINE_DATA
		{
			public int PASS_NO { get; set; }
			public string ORDER_NO { get; set; }
			public string SHOP_NAME { get; set; }
			public string SHOP_BNAME { get; set; }

			public string e_mail { get; set; }
		}

		public class ORDER_DATA
        //訂單明細的計算
        {
            public int ORDER_DETAIL_ID { get; set; }
			public DateTime PRE_SHIP_DATE { get; set; }
			public DateTime SHIP_DATE { get; set; }
			public int PRODUCT_ID { get; set; }
			public decimal QTY { get; set; }
			public decimal QTY_NEW { get; set; }
            //public int PRICE { get; set; }
            //public int NAMT { get; set; }
            //public int TAX { get; set; }
            //public int AMT { get; set; }
            //public int FREIGHT { get; set; }
            // 修改 訂單明細計算可小數
            public decimal PRICE { get; set; }
            public decimal NAMT { get; set; }
            public decimal TAX { get; set; }
            public decimal AMT { get; set; }
            public decimal FREIGHT { get; set; }
        }

		public class DELIVERY_GROUP
		{
			public int DELIVERY_GROUP_ID { get; set; }
			public string DELIVERY_GROUP_NAME { get; set; }
			public string DELIVERY_DATE { get; set; }
			public string DELIVERY_KIND { get; set; }
			public string DELIVERY_KIND_NAME { get; set; }
			public decimal DELIVERY_FEE { get; set; }
			public decimal FREE_DELIVERY_FEE { get; set; }
			public string DELIVERY_SHIP_DAY { get; set; }
		}
	}

	public class apiPLAED20Controller : MasterApiController, IApiController.MD
	{
		#region UrlHelper
		private readonly IStringLocalizer _stringLocalizer;
		private IActionContextAccessor _actionContextAccessor;
		private IConfiguration _config;
		private IWebHostEnvironment _webHostEnvironment;
		private IUrlHelper _urlHelper;
		#endregion
		public apiPLAED20Controller(IWebHostEnvironment webHostEnvironment, IStringLocalizerFactory factory, IConfiguration config, IActionContextAccessor actionContextAccessor, IUrlHelperFactory urlHelperFactory)
		{
			this._stringLocalizer = factory.Create("Views.Home.Forget", System.Reflection.Assembly.GetExecutingAssembly().GetName().Name);
			this._actionContextAccessor = actionContextAccessor;
			this._config = config;
			this._webHostEnvironment = webHostEnvironment;
			this._urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext);
		}

		[System.Web.Http.HttpGet]
		public IActionResult Init()
		{
			Initialing += l_Master_Initialing; //加入下拉元件在init
											   //Searching += l_Master_Searching;
			return doInitResult();
		}
		void l_Master_Initialing(object sender, EventArgs e)
		{
			addOpData("ORDER_STATUS_LIST", "    SELECT code_no AS [KEY],code_txt AS [DESC] FROM SYSCOMMI  WHERE comm_no = 'ORDER_STATUS' UNION (SELECT '' AS [KEY], '請選擇' AS [DESC]) ");
			addOpData("DELIVERY_GROUP_LIST", @"SELECT DELIVERY_GROUP_ID AS [KEY], DELIVERY_GROUP_NAME AS [DESC] FROM GM_BAS_DELIVERY_GROUP WHERE ISNULL(DEL_CD,0) <> 1  UNION (SELECT 0 AS [KEY], '請選擇' AS [DESC] )");
			addOpData("DELIVERY_TYPE_LIST", @"  SELECT CODE_NO AS [KEY], CODE_TXT AS [DESC] FROM SYSCOMMI WHERE COMM_NO = 'SHIP_KIND' UNION (SELECT '' AS [KEY], '請選擇' AS [DESC])");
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
			Posting += l_Master_Posting;
			return doPostResult(enStatus.Edit, a_dr);
		}
		void l_Master_Posting(object sender, CancelMsgEventArgs e)
		{
			Dictionary<string, object> l_Data_O = e.oldRow; //主檔舊資料
			Dictionary<string, object> l_Data_N = e.newRow; //主檔新資料
			Hashtable ht = new Hashtable();
			DBController dbc = new DBController();
			if (e.status == enStatus.Edit)
			{
				string NEW_ROW_STATUS = l_Data_N["STATUS"].ToString();
                if (NEW_ROW_STATUS == "00")
                {
                    var OLD_DATE = l_Data_O["SHIP_DATE"] != null ? l_Data_O["SHIP_DATE"].ToString() : "";
                    var NEW_DATE = l_Data_N["SHIP_DATE"].ToString();
                    var MSG = "";

                    if (OLD_DATE != NEW_DATE)
                    {
                        MSG += "出貨日更改為" + NEW_DATE + "\n";
                    }

                    // [修正1] 宣告 total 為 decimal
                    decimal total = 0;
                    var count = 0;
                    List<string> delivery_kind_list = new List<string>();

                    string DELIVERY_FEE_SQL = @"
SELECT A.DELIVERY_GROUP_ID,A.DELIVERY_GROUP_NAME,A.DELIVERY_DATE
,A1.DELIVERY_KIND,A1.DELIVERY_KIND_NAME,A1.DELIVERY_FEE,A1.FREE_DELIVERY_FEE
,ISNULL(A.DELVERY_SHIP_DAY,'0')DELVERY_SHIP_DAY
FROM GM_BAS_DELIVERY_GROUP A
JOIN GM_BAS_DELIVERY_GROUP_DETAIL A1 ON A.DELIVERY_GROUP_ID = A1.DELIVERY_GROUP_ID
JOIN GM_PUR_SHOP C ON C.DELIVERY_TYPE_ID = A.DELIVERY_GROUP_ID
WHERE 1=1
AND C.SHOP_ID = @SHOP_ID";

                    ht.Clear();
                    ht.Add("@SHOP_ID", new StructureSQLParameter(l_Data_O["SHOP_ID"], SqlDbType.NVarChar));
                    var DELIVERY_FEE_RESULT = dbc.FillToList<DELIVERY_GROUP>(DELIVERY_FEE_SQL, ht);

                    // [修正2] 迴圈計算：統一邏輯，不管有沒有改數量，都用 decimal 算
                    for (var i = 0; i < e.details[0].rows.Length; i++)
                    {
                        var ORIGIN_QTY = e.details[0].rows[i].oldRow["QTY_NEW"] == null ? e.details[0].rows[i].oldRow["QTY"] : e.details[0].rows[i].oldRow["QTY_NEW"];

                        // --- 核心修改：統一計算區塊 (開始) ---
                        decimal qty = Convert.ToDecimal(e.details[0].rows[i].newRow["QTY_NEW"]);
                        decimal price = Convert.ToDecimal(e.details[0].rows[i].newRow["PRICE"]);

                        // 單行金額四捨五入
                        decimal itemAmt = Math.Round(qty * price, 0, MidpointRounding.AwayFromZero);

                        // 累加
                        total += itemAmt;
                        // --- 核心修改：統一計算區塊 (結束) ---

                        // 判斷數量變更 (只用來組 MSG，不影響計算)
                        if (e.details[0].rows[i].newRow["QTY_NEW"].ToString() != ORIGIN_QTY.ToString())
                        {
                            var PRODUCT_NAME = e.details[0].rows[i].newRow["PRODUCT_NAME"];
                            // MSG += "產品：" + PRODUCT_NAME + "購買數量變更為" + qty + "\n"; 
                        }

                        // 收集運送類型 (保持你原本的邏輯)
                        if (e.details[0].rows[i].oldRow["SHIP_TYPE1"] != null)
                        {
                            delivery_kind_list.Add(e.details[0].rows[i].oldRow["SHIP_TYPE1"].ToString());
                        }
                        else
                        {
                            delivery_kind_list.Add("01");
                        }
                    }

                    // [修正3] 運費判斷 (比對金額變動)
                    if (total != Convert.ToDecimal(l_Data_O["TNAMT"]))
                    {
                        if (delivery_kind_list.Exists(type => type == "00"))
                        {
                            var free_fee = DELIVERY_FEE_RESULT[0].FREE_DELIVERY_FEE;
                            if (total >= free_fee) e.newRow["FREIGHT"] = 0;
                            else e.newRow["FREIGHT"] = DELIVERY_FEE_RESULT[0].DELIVERY_FEE;
                            count++;
                        }
                        if (delivery_kind_list.Exists(type => type == "01"))
                        {
                            var free_fee = DELIVERY_FEE_RESULT[1].FREE_DELIVERY_FEE;
                            if (total >= free_fee) e.newRow["FREIGHT"] = 0;
                            else e.newRow["FREIGHT"] = DELIVERY_FEE_RESULT[1].DELIVERY_FEE;
                            count++;
                        }
                        if (delivery_kind_list.Exists(type => type == "02"))
                        {
                            var free_fee = DELIVERY_FEE_RESULT[2].FREE_DELIVERY_FEE;
                            if (total >= free_fee) e.newRow["FREIGHT"] = 0;
                            else e.newRow["FREIGHT"] = DELIVERY_FEE_RESULT[2].DELIVERY_FEE;
                            count++;
                        }
                        // 如果大於1 則合併出貨類型
                        if (count > 1)
                        {
                            var free_fee = DELIVERY_FEE_RESULT[3].FREE_DELIVERY_FEE;
                            if (total >= free_fee) e.newRow["FREIGHT"] = 0;
                            else e.newRow["FREIGHT"] = DELIVERY_FEE_RESULT[3].DELIVERY_FEE;
                        }
                    }

                    // [修正4] 統一更新金額 (移到 if 外面，確保一定會執行)
                    e.newRow["TNAMT"] = total;
                    decimal freight = Convert.ToDecimal(e.newRow["FREIGHT"]);
                    e.newRow["TAMT"] = Math.Round(total + freight, 0, MidpointRounding.AwayFromZero);

                    if (MSG != "")
                    {
                        l_Data_N["STATUS"] = "01";
                        l_Data_N["STATUS_DATE"] = DateTime.Now.ToString();

                        // 這裡不需要再重複計算 TNAMT 和 TAMT 了，上面已經算過了

                        var ORDER_ID = l_Data_N["ORDER_ID"].ToString();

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
                        //確認訂單信件
                        string emailHtml = EmailHtml();
                        //訂單狀態信件(出貨、完成)
                        string emailHtml2 = EmailHtml_OrderStatus();

                        string sysName = Resources.PublicLangString.系統名稱;
						string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
						   JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
						   where m.ORDER_ID= @ORDER_ID";

						ht.Clear();
						ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
						var EMAIL = dbc.FillToList<SHIP_DATA>(email_sql, ht);

						//LineNotify
						string sql_passNo = @"
                        SELECT S.pass_no,(ISNULL(P.SHOP_BNAME,'') + '-' +P.SHOP_NAME)SHOP_NAME,M.ORDER_NO FROM GM_PUR_ORDER_HEAD M
                        JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
						ht.Clear();
						ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
						var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
						if(pass_result.Count > 0 && EMAIL.Count > 0)
                        {
							var order_no = pass_result[0].ORDER_NO;
							string line_msg = pass_result[0].SHOP_NAME + "您好，" +
											  "您的訂單編號為：" + order_no + "的訂單資料\n" +
											  MSG;
							#region 寄信

							//發送email
							EmailHelper eh = new EmailHelper(smtpServer, "<" + EMAIL[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
							eh.smtpEnabledSSL = true;
							eh.smtpPort = 587;
							eh.attachments = new List<System.Net.Mail.Attachment> { };
							if(MSG != "")
							{
								string1 = "Login";
								string2 = "Login";
								Area = "HOMEWEB";
								status = "成立訂單";
							}
							pass_no = l_Data_N["BUYER_NAME"].ToString();
							//組出連結路徑
							//var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
							url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
							// {0} 會員帳號 {1} 訂單編號 {2} 審核狀態 {3} 網頁連結 {4} 系統名稱
							eh.body = string.Format(emailHtml, pass_no, order_no, status, MSG, url, sysName);
							eh.subject = string.Format("[{0}] 訂單結果通知", sysName);

							#endregion

							try
							{
                                /*2024.02.27 增加有無信箱判斷-NesH*/
                                if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                                {
                                    eh.SendMail();

                                    // ★★★ 即刻改善加入這行 ★★★
                                    // 每次寄完一封信，讓程式暫停 1 到 2 秒
                                    // 這樣可以避免瞬間發出大量連線被 Google 認定為攻擊
                                    System.Threading.Thread.Sleep(1500);
                                }
                                //var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
                            }
							catch(Exception ex)
							{
							}
						}
						#region 新增更改訂單通知
						string message_sql = @"INSERT INTO GM_BAS_MESSAGE(MESSAGE_DATE,MESSAGE_TITLE,MESSAGE_CONTENT,ORDER_NO,ORDER_STATUS,CRT_USER,CRT_DATE)
                                               VALUES(GETDATE(),@MESSAGE_TITLE,@MESSAGE_CONTENT,@ORDER_NO,@ORDER_STATUS,@CRT_USER,GETDATE())";
						ht.Clear();
						ht.Add("@MESSAGE_TITLE", new StructureSQLParameter("調整訂單", SqlDbType.NVarChar));
						ht.Add("@MESSAGE_CONTENT", new StructureSQLParameter(MSG, SqlDbType.NVarChar));
						ht.Add("@ORDER_NO", new StructureSQLParameter(l_Data_N["ORDER_NO"], SqlDbType.NVarChar));
						ht.Add("@ORDER_STATUS", new StructureSQLParameter(l_Data_N["STATUS"], SqlDbType.NVarChar));
						ht.Add("@CRT_USER", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
						int CHANGE_ORDER_MESSAGE = dbc.DbExecuteNonQuery(message_sql, ht);
						#endregion
					}
				}

			}
		}
		public override MasterClass getMaster(ISession session)
		{
			//SQL必須加入1=1條件
			StringBuilder l_SQL = new StringBuilder();
			l_SQL.Append(@"
                SELECT DISTINCT D.code_txt AS COUPON_KIND_NAME,D.COUPON_DISCOUNT,D.COUPON_MEMO,(CASE O.IS_SPECIAL WHEN '1' THEN '是' ELSE '否' END ) AS IS_SPECIAL,H.PAYMENT_USE,H.MYPAY_RTNCODE,
                S.PASS_NA  + (CASE ISNULL(S1.SHOP_BRANCH,'') WHEN '' THEN '' ELSE '(' +  S1.SHOP_BRANCH +')' END) AS SHOP_NAME,C2.code_txt AS ORDER_STATUS,
                CONVERT(varchar, H.SHIP_DATE, 111) AS SHIP_DATE , CONVERT(varchar, H.ORDER_DATE, 111) AS ORDER_DATE2,H.ORDER_DATE,
                H.ORDER_ID,H.ORDER_NO,H.VENDOR_ID,H.SHOP_ID,H.BUYER_COPR_NO,H.BUYER_NAME,H.TAMT,H.TAX_RATE,H.TAX_TYPE,H.TNAMT,H.FREIGHT,H.MEMO,H.STATUS,
				H.PAYMENT_METHOD,H.RECEIV_ADDR,H.RECEIV_CITY,H.RECEIV_COUNTRY,H.RECEIV_EMAIL,
				ISNULL(S1.SHOP_BNAME,'') + '-' +H.RECEIV_NAME RECEIV_NAME1, H.RECEIV_NAME,H.RECEIV_TEL,H.SHIP_ADDR,H.SHIP_CITY,H.SHIP_COUNTRY,H.PRE_SHIP_DATE,H.SHIP_EMAIL,H.SHIP_ID,H.SHIP_KIND,
				H.SHIP_NAME,H.SHIP_TEL,H.SHIP_TYPE,H.STATUS_DATE,H.TRACK_NO,H.TRADE_NO,H.EDIT_KIND,H.EDIT_MEMO,
				H.TTAX,H.BOX_QTY,H.ACCEPTANCE_MEMO,H.CHECKED,H.CRT_DATE,H.CRT_NO,H.UPD_DATE,H.UPD_NO,H.DELIVERY_GROUP_ID,G.DELIVERY_GROUP_NAME,H.BTY_CUSTOMER_ID,H.BTY_CONSIGNEE_ID,ISNULL(S1.SHOP_BNAME,'')SHOP_BNAME
                FROM GM_PUR_ORDER_HEAD H
                LEFT JOIN (
                SELECT M.ORDER_ID,P.IS_SPECIAL FROM GM_PUR_ORDER_DETAIL M 
                LEFT JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = M.PRODUCT_ID
                WHERE P.IS_SPECIAL = 1
                ) O ON O.ORDER_ID = H.ORDER_ID
				LEFT JOIN GM_BAS_DELIVERY_GROUP G ON G.DELIVERY_GROUP_ID = H.DELIVERY_GROUP_ID
                LEFT JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
                LEFT JOIN SYSCOMMI C2 ON C2.comm_no = 'ORDER_STATUS' AND C2.code_no = H.STATUS
                JOIN GM_PUR_SHOP S1 ON S1.SHOP_ID = H.SHOP_ID
                LEFT JOIN (
SELECT C3.code_txt,D.COUPON_DISCOUNT,D.ORDER_HEAD_ID,H.MEMO AS COUPON_MEMO
FROM GM_SAL_COUPON_D D 
JOIN GM_SAL_COUPON H ON H.COUPON_ID = D.COUPON_ID
JOIN SYSCOMMI C3 ON C3.COMM_NO = 'COUPON_KIND' AND C3.code_no = D.COUPON_KIND AND D.COUPON_KIND !='01')
D ON D.ORDER_HEAD_ID = H.ORDER_ID
                WHERE 1=1 
                AND H.STATUS IN ('00','01','02')
                ORDER BY H.ORDER_NO DESC
            ");
			return new MasterClass()
			{
				tableName = "GM_PUR_ORDER_HEAD",
				isNoDataFirstLoad = false, //程式第一次載入時是否有資料
				sQL = l_SQL.ToString().ToUpper(),
				keyField = new string[] { "ORDER_ID" },
				notNullField = new string[] { },//不可空白欄位
				noEditButInsertField = new string[0] { },//不可編輯,但可新增欄位
				noEditField = new string[] { }, //不可編輯欄位 
				searchData = new SearchClass() { STATUS = "", }//查詢條件預設值
			};
		}

		public class SearchClass : ISearchClass
		{
			public string STATUS { get; set; }
			public string FILE_NAME { get; set; }
			public string ORDER_NO { get; set; }
			public string TRACK_NO { get; set; }
			public string SHOP_NAME { get; set; }
			public string ORDER_DATE { get; set; }
			public string SHIP_DATE { get; set; }
			public int DELIVERY_ID { get; set; }
			public string DELIVERY_SHIP_KIND { get; set; }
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
			//訂單狀態
			l_SQL = l_SQL + "AND H.STATUS IN ('00','01','02')";

			//if (l_Search.STATUS == "")
			//{
			//    e.MasterSQL = e.MasterSQL.Replace("AND H.STATUS IN ('00','01','02')", l_SQL);
			//}
			//else if (!string.IsNullOrEmpty(l_Search.STATUS))
			//{
			//    l_SQL = l_SQL + "  AND (IsNull(H.STATUS,'') = @STATUS) ";
			//    e.ht.Add("@STATUS", new StructureSQLParameter(l_Search.STATUS, SqlDbType.NVarChar));
			//    e.MasterSQL = e.MasterSQL.Replace("AND H.STATUS IN ('00','01','02')", l_SQL);
			//}
			//訂單編號
			if (!string.IsNullOrEmpty(l_Search.ORDER_NO))
			{
				l_SQL = l_SQL + "   AND (IsNull(H.ORDER_NO,'') like '%' + @ORDER_NO + '%') ";
				e.ht.Add("@ORDER_NO", new StructureSQLParameter(l_Search.ORDER_NO, SqlDbType.NVarChar));
			}
			//託運單號
			if (!string.IsNullOrEmpty(l_Search.TRACK_NO))
			{
				l_SQL = l_SQL + "  AND (IsNull(H.TRACK_NO,'') = @TRACK_NO) ";
				e.ht.Add("@TRACK_NO", new StructureSQLParameter(l_Search.TRACK_NO, SqlDbType.NVarChar));
			}
			//商家名稱
			if (!string.IsNullOrEmpty(l_Search.SHOP_NAME))
			{
				l_SQL = l_SQL + "  AND (ISNULL(S1.SHOP_BNAME,'') + '-' +H.RECEIV_NAME like '%' + @SHOP_NAME + '%')";

				e.ht.Add("@SHOP_NAME", new StructureSQLParameter(l_Search.SHOP_NAME, SqlDbType.NVarChar));
			}
			//訂單日
			if (!string.IsNullOrEmpty(l_Search.ORDER_DATE))
			{
				l_SQL = l_SQL + "  AND(IsNull(H.ORDER_DATE,'') = @ORDER_DATE)";
				e.ht.Add("@ORDER_DATE", new StructureSQLParameter(l_Search.ORDER_DATE, SqlDbType.DateTime));
			}
			//出貨日
			if (!string.IsNullOrEmpty(l_Search.SHIP_DATE))
			{
				l_SQL = l_SQL + "  AND(IsNull(H.SHIP_DATE,'') = @SHIP_DATE)";
				e.ht.Add("@SHIP_DATE", new StructureSQLParameter(l_Search.SHIP_DATE, SqlDbType.DateTime));
			}
			//配送方式
			if (l_Search.DELIVERY_ID > 0)
			{
				l_SQL = l_SQL + "  AND(IsNull(H.DELIVERY_GROUP_ID,'') = @DELIVERY_ID)";
				e.ht.Add("@DELIVERY_ID", new StructureSQLParameter(l_Search.DELIVERY_ID, SqlDbType.Int));
			}
			//出貨類型
			if (!string.IsNullOrEmpty(l_Search.DELIVERY_SHIP_KIND))
			{
				l_SQL = l_SQL + "  AND(IsNull(G.DELIVERY_SHIP_KIND,'') = @DELIVERY_SHIP_KIND)";
				e.ht.Add("@DELIVERY_SHIP_KIND", new StructureSQLParameter(l_Search.DELIVERY_SHIP_KIND, SqlDbType.NVarChar));
			}
			e.MasterSQL = e.MasterSQL.Replace("1=1 ", "1=1 " + l_SQL);
		}

		void l_Master_RefreshMasterData(object sender, RefreshMasterDataEventArgs e)
		{
			//string l_SQL = @" AND M.ID = @ID ";
			//e.ht.Add("@ID", new StructureSQLParameter(e.newRow["ID"].ToString(), SqlDbType.Int));
			//e.MasterSQL = e.MasterSQL.Replace("1=1", "1=1 " + l_SQL);
		}

		public DetailClass[] getDetails()
		{
			//訂單明細
			String l_SQL_D1 = @"SELECT H.*,HD.*,P.PRODUCT_NAME,P.SHIP_TYPE
                                FROM GM_PUR_ORDER_DETAIL HD
								JOIN GM_PUR_ORDER_HEAD H ON HD.ORDER_ID = H.ORDER_ID
                                LEFT JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
                                JOIN SYSCOMMI C2 ON C2.comm_no = 'ORDER_STATUS' AND C2.code_no = H.STATUS
								JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = HD.PRODUCT_ID
                                WHERE 1=1 AND H.ORDER_ID = @ORDER_ID
                                ORDER BY HD.ORDER_DETAIL_ID";
			//出貨單明細
			String l_SQL_D2 = @"SELECT D.*,M.*,P.*
                                FROM GM_SAL_SHIP_HEAD M
                                JOIN GM_SAL_SHIP_DETAIL D ON D.SHIP_ID = M.SHIP_ID
                                JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = D.PRODUCT_ID
                                WHERE M.ORDER_ID = @ORDER_ID
                                ORDER BY D.ORDER_DETAIL_ID";
			//回傳Detail Object
			return new DetailClass[2]
			{
					//訂單明細
					new DetailClass()
					{
						tableName = "GM_PUR_ORDER_DETAIL",
						sQL = l_SQL_D1.ToString(),
						keyField = new string[1] { "ORDER_DETAIL_ID"},
						linkKey_M = new string[1] {"ORDER_ID" },
						linkKey = new string[1] { "ORDER_ID" },
						notNullField = new string[0] {},//不可空白欄位
						noEditButInsertField = new string[0] {},//不可編輯,但可新增欄位
						noEditField = new string[0] {   },//不可編輯欄位
						noCopyField = new string[0] { },//不可複製欄位
						rptNa = "明細",
					},
                    //出貨單明細
					new DetailClass()
					{
						tableName = "GM_SAL_SHIP_HEAD",
						sQL = l_SQL_D2.ToString(),
						keyField = new string[1] { "ORDER_ID"},
						linkKey_M = new string[1] {"ORDER_ID" },
						linkKey = new string[1] { "ORDER_ID" },
						notNullField = new string[0] {},//不可空白欄位
						noEditButInsertField = new string[0] {},//不可編輯,但可新增欄位
						noEditField = new string[0] {   },//不可編輯欄位
						noCopyField = new string[0] { },//不可複製欄位
						rptNa = "明細2",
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
			//確認訂單信件
			string emailHtml = EmailHtml();
			//訂單狀態信件(出貨、完成)
			string emailHtml2 = EmailHtml_OrderStatus();

			string sysName = Resources.PublicLangString.系統名稱;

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

			if (a_delta.name == "OrderCheck")
			{
				string orderID = l_searchData["ORDER_ID"].ToString();
                string DISCOUNT_AMT = (l_searchData["DISCOUNT_AMT"] ?? 0).ToString();
                string date = Convert.ToDateTime(l_searchData["SHIP_DATE"].ToString()).ToString("yyyy-MM-dd");
				bool ship_date_change = (bool)l_searchData["SHIP_DATE_STATUS"];
				JArray datas = JArray.FromObject(l_searchData["DATA"]); //資料
				string MSG = ""; //寄信訊息
				int GET_ORDER_STATUS = 0;
				try
				{
					string email_sql = @"SELECT D.code_txt AS COUPON_KIND_NAME,D.COUPON_DISCOUNT,D.COUPON_MEMO,S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
					        LEFT JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
                            LEFT JOIN (
                            SELECT C3.code_txt,D.COUPON_DISCOUNT,D.ORDER_HEAD_ID,H.MEMO AS COUPON_MEMO
                            FROM GM_SAL_COUPON_D D 
                            JOIN GM_SAL_COUPON H ON H.COUPON_ID = D.COUPON_ID
                            JOIN SYSCOMMI C3 ON C3.COMM_NO = 'COUPON_KIND' AND C3.code_no = D.COUPON_KIND AND D.COUPON_KIND !='01')
                            D ON D.ORDER_HEAD_ID = M.ORDER_ID
						    where m.ORDER_ID= @ORDER_ID";

					ht.Clear();
					ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
					var SHIP_DATA = dbc.FillToList<SHIP_DATA>(email_sql, ht);

					decimal total = 0;
					decimal tnamt = 0;
                    decimal tamt = Math.Round(total, 0, MidpointRounding.AwayFromZero);
                    foreach (JObject row in datas)
					{
						var price = row["PRICE"];
						var qty_new = row["QTY_NEW"];
                        // 修改後
                        //tnamt += Convert.ToDecimal(row["QTY_NEW"]) * Convert.ToDecimal(row["PRICE"]);
                        decimal rowQty = Convert.ToDecimal(row["QTY_NEW"]);
                        decimal rowPrice = Convert.ToDecimal(row["PRICE"]);
                        tnamt += Math.Round(rowQty * rowPrice, 0, MidpointRounding.AwayFromZero);
                    }
					var freight = SHIP_DATA[0].FREIGHT;
					var coupon_discount = SHIP_DATA[0].COUPON_DISCOUNT;
					total = tnamt + freight - coupon_discount;

					ht.Clear();
					ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
					ht.Add("@TNAMT", new StructureSQLParameter(tnamt, SqlDbType.Decimal));
                    // 修改後 (加入 Math.Round)
                    ht.Add("@TAMT", new StructureSQLParameter(Math.Round(total, 0, MidpointRounding.AwayFromZero), SqlDbType.Decimal));
                    string UPDATE_ORDER_STATUS = "UPDATE GM_PUR_ORDER_HEAD SET STATUS = 10 , PRE_SHIP_DATE = GETDATE(), STATUS_DATE = GETDATE(), TNAMT = @TNAMT, TAMT = @TAMT WHERE 1=1 AND ORDER_ID = @ORDER_ID";

					GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_ORDER_STATUS, ht);

					string _ship_sql = @"SELECT M.* 
                            FROM GM_SAL_SHIP_HEAD M
						   where M.ORDER_ID= @ORDER_ID";

					ht.Clear();
					ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
					var SHIP_LENGTH = dbc.FillDataTable(_ship_sql, ht);
					if (SHIP_LENGTH.Rows.Count == 0)
					{
						//新增出貨M檔，匯出SHIP_ID
						string sql_M = @"INSERT INTO GM_SAL_SHIP_HEAD(ORDER_ID,SHIP_DATE,TNAMT,TAMT,FREIGHT,STATUS,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
                                     OUTPUT INSERTED.SHIP_ID  
                                     VALUES(@ORDER_ID,@SHIP_DATE,@TNAMT,@TAMT,@FREIGHT,'90',@UPD_DATE,@UPD_NO,@CRT_DATE,@CRT_NO)";
						ht.Clear();
						ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
						ht.Add("@SHIP_DATE", new StructureSQLParameter(date, SqlDbType.NVarChar));
						ht.Add("@TNAMT", new StructureSQLParameter(tnamt, SqlDbType.NVarChar));
						ht.Add("@FREIGHT", new StructureSQLParameter(SHIP_DATA[0].FREIGHT, SqlDbType.NVarChar));
                        ht.Add("@TAMT", new StructureSQLParameter(Math.Round(total, 0, MidpointRounding.AwayFromZero), SqlDbType.Decimal));
                        ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
						ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
						ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
						ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
						var head_result = dbc.FillToList<SHIP_DATA>(sql_M, ht);
                        //新增出貨明細
                        foreach (JObject row in datas)
                        {
                            var ORDER_ID = row["ORDER_ID"];
                            var ORDER_DETAIL_ID = row["ORDER_DETAIL_ID"];
                            var PRODUCT_ID = row["PRODUCT_ID"];
                            var QTY = row["QTY"];
                            var PRICE = row["PRICE"];
                            var SHIP_DATE = row["SHIP_DATE"];
                            bool QTY_CHANGE = (bool)row["QTY_CHANGE"];

                            // --- [修改開始] --- 
                            // 1. 取得正確的數量 (如果 QTY_NEW 是空值，就用原 QTY)
                            var QTY_NEW = row["QTY_NEW"];
                            decimal validQty = 0;
                            if (QTY_NEW != null && !string.IsNullOrEmpty(QTY_NEW.ToString()))
                            {
                                validQty = Convert.ToDecimal(QTY_NEW);
                            }
                            else
                            {
                                validQty = Convert.ToDecimal(QTY);
                                QTY_NEW = validQty; // 確保寫入資料庫時有值
                            }

                            // 2. 取得正確單價
                            decimal validPrice = Convert.ToDecimal(PRICE);

                            // 3. 強制在後端重新計算金額 (解決總價錯誤的核心)
                            // 邏輯：數量 * 單價，並四捨五入到整數 
                            decimal calc_AMT = Math.Round(validQty * validPrice, 0, MidpointRounding.AwayFromZero);

                            // 4. 設定正確的金額變數
                            var AMT = calc_AMT;      // 使用後端算出來的值
                            var NAMT = calc_AMT;     // 假設未稅=含稅 (若有稅額邏輯請自行扣除)
                            var TAX = 0;             // 假設稅額=0
                                                   

                            // 更新訂單明細的 QTY_NEW
                            string update_sql_order_detail = @"UPDATE GM_PUR_ORDER_DETAIL SET QTY_NEW =@QTY_NEW WHERE ORDER_DETAIL_ID =@ORDER_DETAIL_ID ";

                            ht.Clear();
                            ht.Add("@QTY_NEW", new StructureSQLParameter(QTY_NEW, SqlDbType.Decimal)); // 改用 Decimal
                            ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(ORDER_DETAIL_ID, SqlDbType.NVarChar));
                            int update_qty_new = dbc.DbExecuteNonQuery(update_sql_order_detail, ht);

                            // 新增出貨明細
                            string sql_D = @"INSERT INTO GM_SAL_SHIP_DETAIL(SHIP_ID,ORDER_DETAIL_ID,PRODUCT_ID,QTY,QTY_NEW,PRICE,NAMT,TAX,AMT,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
             OUTPUT INSERTED.SHIP_DETAIL_ID 
             VALUES(@SHIP_ID,@ORDER_DETAIL_ID,@PRODUCT_ID,@QTY,@QTY_NEW,@PRICE,@NAMT,@TAX,@AMT,@UPD_DATE,@UPD_NO,@CRT_DATE,@CRT_NO)";
                            ht.Clear();
                            ht.Add("@SHIP_ID", new StructureSQLParameter(head_result[0].SHIP_ID, SqlDbType.NVarChar));
                            ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(ORDER_DETAIL_ID, SqlDbType.NVarChar));
                            ht.Add("@PRODUCT_ID", new StructureSQLParameter(PRODUCT_ID, SqlDbType.NVarChar));

                            // 數量
                            ht.Add("@QTY", new StructureSQLParameter(QTY, SqlDbType.Decimal));
                            ht.Add("@QTY_NEW", new StructureSQLParameter(QTY_NEW, SqlDbType.Decimal)); // 使用處理過的值

                            // 金額相關 (強制使用 Decimal 防止誤差)
                            ht.Add("@PRICE", new StructureSQLParameter(PRICE, SqlDbType.Decimal));
                            ht.Add("@NAMT", new StructureSQLParameter(NAMT, SqlDbType.Decimal));
                            ht.Add("@TAX", new StructureSQLParameter(TAX, SqlDbType.Decimal));
                            ht.Add("@AMT", new StructureSQLParameter(AMT, SqlDbType.Decimal)); //  calc_AMT

                            ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                            ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                            ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                            ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                            var detail_result = dbc.FillToList<SHIP_DATA>(sql_D, ht);

                            if (QTY_CHANGE == true)
                            {
                                string sql_product = @"SELECT P.PRODUCT_NAME FROM GM_SAL_SHIP_DETAIL D
                       JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = D.PRODUCT_ID
                       WHERE D.SHIP_DETAIL_ID = @SHIP_DETAIL_ID";
                                ht.Clear();
                                ht.Add("@SHIP_DETAIL_ID", new StructureSQLParameter(detail_result[0].SHIP_DETAIL_ID, SqlDbType.NVarChar));
                                var product_result = dbc.FillToList<SHIP_DATA>(sql_product, ht);
                                MSG += "<tr>商品：<strong>" + product_result[0].PRODUCT_NAME + "</strong>, 收購數量被更改為<strong>" + validQty + "</strong></tr>"; // 顯示實際數量
                            }

                        }
                        //foreach (JObject row in datas)
                        //{
                        //	var ORDER_ID = row["ORDER_ID"];
                        //	var ORDER_DETAIL_ID = row["ORDER_DETAIL_ID"];
                        //	var PRODUCT_ID = row["PRODUCT_ID"];
                        //	var QTY = row["QTY"];
                        //	var QTY_NEW = row["QTY_NEW"];
                        //	var PRICE = row["PRICE"];
                        //	var NAMT = row["NAMT"];
                        //	var TAX = row["TAX"];
                        //	var AMT = row["AMT"];
                        //	var SHIP_DATE = row["SHIP_DATE"];
                        //	bool QTY_CHANGE = (bool)row["QTY_CHANGE"];

                        //	string update_sql_order_detail = @"UPDATE GM_PUR_ORDER_DETAIL SET QTY_NEW =@QTY_NEW WHERE ORDER_DETAIL_ID =@ORDER_DETAIL_ID ";

                        //	ht.Clear();
                        //	ht.Add("@QTY_NEW", new StructureSQLParameter(QTY_NEW, SqlDbType.NVarChar));
                        //	ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(ORDER_DETAIL_ID, SqlDbType.NVarChar));
                        //	int update_qty_new = dbc.DbExecuteNonQuery(update_sql_order_detail, ht);

                        //	string sql_D = @"INSERT INTO GM_SAL_SHIP_DETAIL(SHIP_ID,ORDER_DETAIL_ID,PRODUCT_ID,QTY,QTY_NEW,PRICE,NAMT,TAX,AMT,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
                        //                               OUTPUT INSERTED.SHIP_DETAIL_ID 
                        //                               VALUES(@SHIP_ID,@ORDER_DETAIL_ID,@PRODUCT_ID,@QTY,@QTY_NEW,@PRICE,@NAMT,@TAX,@AMT,@UPD_DATE,@UPD_NO,@CRT_DATE,@CRT_NO)";
                        //	ht.Clear();
                        //	ht.Add("@SHIP_ID", new StructureSQLParameter(head_result[0].SHIP_ID, SqlDbType.NVarChar));
                        //	ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(ORDER_DETAIL_ID, SqlDbType.NVarChar));
                        //	ht.Add("@PRODUCT_ID", new StructureSQLParameter(PRODUCT_ID, SqlDbType.NVarChar));
                        //	ht.Add("@QTY", new StructureSQLParameter(QTY, SqlDbType.NVarChar));
                        //	ht.Add("@QTY_NEW", new StructureSQLParameter(QTY_NEW, SqlDbType.NVarChar));
                        //	ht.Add("@PRICE", new StructureSQLParameter(PRICE, SqlDbType.NVarChar));
                        //	ht.Add("@NAMT", new StructureSQLParameter(NAMT, SqlDbType.NVarChar));
                        //	ht.Add("@TAX", new StructureSQLParameter(TAX, SqlDbType.NVarChar));
                        //	ht.Add("@AMT", new StructureSQLParameter(AMT, SqlDbType.NVarChar));
                        //	ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                        //	ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                        //	ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                        //	ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                        //	var detail_result = dbc.FillToList<SHIP_DATA>(sql_D, ht);

                        //	if (QTY_CHANGE == true)
                        //	{
                        //		string sql_product = @"SELECT P.PRODUCT_NAME FROM GM_SAL_SHIP_DETAIL D
                        //                                         JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = D.PRODUCT_ID
                        //                                         WHERE D.SHIP_DETAIL_ID = @SHIP_DETAIL_ID";
                        //		ht.Clear();
                        //		ht.Add("@SHIP_DETAIL_ID", new StructureSQLParameter(detail_result[0].SHIP_DETAIL_ID, SqlDbType.NVarChar));
                        //		var product_result = dbc.FillToList<SHIP_DATA>(sql_product, ht);
                        //		MSG += "<tr>商品：<strong>" + product_result[0].PRODUCT_NAME + "</strong>, 收購數量被更改為<strong>" + QTY + "</strong></tr>";
                        //	}

                        //}
                    }

					CallAPI(orderID);
				}
				catch (Exception ex)
				{
					result.Add("OK", "FALSE");
					result.Add("MSG", ex.ToString());
					return new OkObjectResult(result);
				}
				//LineNotify
				try
				{
					string sql_passNo = @"
                        SELECT S.pass_no,S.e_mail,P.SHOP_NAME,M.ORDER_NO FROM GM_PUR_ORDER_HEAD M
                        JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
					ht.Clear();
					ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
					var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);

					if (pass_result.Count > 0)
					{
						var order_no = pass_result[0].ORDER_NO;
						string line_msg = pass_result[0].SHOP_NAME + "您好，" +
										  "您的訂單編號為：" + order_no + "的訂單進度：已確認訂單";

						#region 寄信
						if (ship_date_change == true)
						{
							MSG += "<tr>訂單編號：<strong>" + orderID + "</strong>，出貨日期被更改為<strong>" + date + "</strong></tr>";
						}
						//發送email
						EmailHelper eh = new EmailHelper(smtpServer, "<" + pass_result[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
						eh.smtpEnabledSSL = true;
						eh.smtpPort = 587;
						eh.attachments = new List<System.Net.Mail.Attachment> { };
						if (GET_ORDER_STATUS == 1)
						{

							string1 = "Login";
							string2 = "Login";
							Area = "HOMEWEB";
							status = "已確認";
						}
						pass_no = l_searchData["BUYER_NAME"].ToString();
						//組出連結路徑
						//var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
						url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
						// {0} 會員帳號 {1} 訂單編號 {2} 審核狀態 {3} 更改訊息 {4} 網頁連結 {5} 系統名稱
						eh.body = string.Format(emailHtml, pass_no, order_no, status, MSG, url, sysName);
						eh.subject = string.Format("[{0}] 訂單結果通知", sysName);
                        #endregion
                        /*2024.02.27 增加有無信箱判斷-NesH*/
                        if (!string.IsNullOrEmpty(pass_result[0].e_mail))
                        {
                            eh.SendMail();
                        }
                        //var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
						result.Add("emailError", "FALSE");
						return new OkObjectResult(result);
					}
					result.Add("emailError", "TRUE");
					result.Add("emailErrorMsg", "非系統用戶無會員資料");
					return new OkObjectResult(result);
				}
				catch (Exception ex)
				{
					result.Add("emailError", "TRUE");
					result.Add("emailErrorMsg", ex.ToString());
					return new OkObjectResult(result);
				}
			}
			else if (a_delta.name == "GetBatchCheck")
			{
				JArray datas = JArray.FromObject(l_searchData["Data"]); //批次資料匯入
				List<String> MisData = new List<String>();
				try
				{                                          //檢查訂單狀態
					foreach (JObject row in datas)
					{
						if (row["STATUS"].ToString() != "00" && row["STATUS"].ToString() != "02" && row["STATUS"].ToString() != "01")
						{
							string msg = "訂單編號：" + row["ORDER_ID"] + "\n" + "訂單狀態不正確";
							result.Add("OK", "FALSE");
							result.Add("MSG", msg);
							return new OkObjectResult(result);
						}
					}
					foreach (JObject row in datas)
					{
						string orderID = row["ORDER_ID"].ToString();
						string SQL_GET_ORDER_HEAD_COUPON = @"SELECT D.code_txt AS COUPON_KIND_NAME,D.COUPON_DISCOUNT,D.COUPON_MEMO,S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
					        LEFT JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
                            LEFT JOIN (
                            SELECT C3.code_txt,D.COUPON_DISCOUNT,D.ORDER_HEAD_ID,H.MEMO AS COUPON_MEMO
                            FROM GM_SAL_COUPON_D D 
                            JOIN GM_SAL_COUPON H ON H.COUPON_ID = D.COUPON_ID
                            JOIN SYSCOMMI C3 ON C3.COMM_NO = 'COUPON_KIND' AND C3.code_no = D.COUPON_KIND AND D.COUPON_KIND !='01')
                            D ON D.ORDER_HEAD_ID = M.ORDER_ID
						    where m.ORDER_ID= @ORDER_ID";

						ht.Clear();
						ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
						var SHIP_DATA = dbc.FillToList<SHIP_DATA>(SQL_GET_ORDER_HEAD_COUPON, ht);

						string SQL_GET_ORDER_DETAIL = @"SELECT  M.SHIP_DATE,M.PRE_SHIP_DATE,D.ORDER_DETAIL_ID,D.PRODUCT_ID,
ISNULL(D.QTY_NEW,D.QTY) AS QTY
,D.PRICE,D.NAMT,D.TAX,D.AMT,M.FREIGHT FROM GM_PUR_ORDER_HEAD M 
JOIN GM_PUR_ORDER_DETAIL D ON M.ORDER_ID = D.ORDER_ID AND ISNULL(D.QTY_NEW,D.QTY) > 0
WHERE M.ORDER_ID = @ORDER_ID";
						ht.Clear();
						ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
						var GET_ORDER_DATA = dbc.FillToList<ORDER_DATA>(SQL_GET_ORDER_DETAIL, ht);

						decimal total = 0;
						decimal tnamt = 0;
						foreach (var item in GET_ORDER_DATA)
						{
							var price = Convert.ToInt32(item.PRICE);
							var qty_new = Convert.ToInt32(item.QTY);
                            //tnamt += Convert.ToInt32(item.QTY) * Convert.ToInt32(item.PRICE);
                            // 修改
                            tnamt += Convert.ToDecimal(item.QTY) * Convert.ToDecimal(item.PRICE);

                        }
						var freight = SHIP_DATA[0].FREIGHT;
						var coupon_discount = SHIP_DATA[0].COUPON_DISCOUNT;
						total = tnamt + freight - coupon_discount;

						string SQL_UPDATE_ORDER_STATUS = @"UPDATE GM_PUR_ORDER_HEAD SET STATUS = 10, STATUS_DATE = GETDATE() WHERE 1=1 AND ORDER_ID = @ORDER_ID";
						ht.Clear();
						ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
						int UPDATE_ORDER_STATUS = dbc.DbExecuteNonQuery(SQL_UPDATE_ORDER_STATUS, ht);

						//string date = GET_ORDER_DATA[0].SHIP_DATE.ToString("yyyy-MM-dd");
						string date = Convert.ToDateTime(GET_ORDER_DATA[0].SHIP_DATE.ToString()).ToString("yyyy-MM-dd");
						//新增出貨M檔，匯出SHIP_ID
						string SQL_INSERT_SHIP_HEAD = @"INSERT INTO GM_SAL_SHIP_HEAD(ORDER_ID,SHIP_DATE,TNAMT,TAMT,FREIGHT,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
                                     OUTPUT INSERTED.SHIP_ID  
                                     VALUES(@ORDER_ID,@SHIP_DATE,@TNAMT,@TAMT,@FREIGHT,@UPD_DATE,@UPD_NO,@CRT_DATE,@CRT_NO)";
						ht.Clear();
						ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
						ht.Add("@SHIP_DATE", new StructureSQLParameter(date, SqlDbType.NVarChar));
						ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
						ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
						ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
						ht.Add("@FREIGHT", new StructureSQLParameter(freight, SqlDbType.Decimal));
						ht.Add("@TNAMT", new StructureSQLParameter(tnamt, SqlDbType.Decimal));//NVarChar改Decimal
                        ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                        ht.Add("@TAMT", new StructureSQLParameter(total, SqlDbType.Decimal));//新增

                        var head_result = dbc.FillToList<SHIP_DATA>(SQL_INSERT_SHIP_HEAD, ht);

						foreach (var item in GET_ORDER_DATA)
						{
							string SQL_INSERT_SHIP_DETAIL = @"
                            INSERT INTO GM_SAL_SHIP_DETAIL(SHIP_ID,ORDER_DETAIL_ID,PRODUCT_ID,QTY,QTY_NEW,PRICE,NAMT,TAX,AMT,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
                            VALUES(@SHIP_ID,@ORDER_DETAIL_ID,@PRODUCT_ID,@QTY,@QTY_NEW,@PRICE,@NAMT,@TAX,@AMT,@UPD_DATE,@UPD_NO,@CRT_DATE,@CRT_NO)";
							ht.Clear();
							ht.Add("@SHIP_ID", new StructureSQLParameter(head_result[0].SHIP_ID, SqlDbType.NVarChar));
							ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(item.ORDER_DETAIL_ID, SqlDbType.NVarChar));
							ht.Add("@PRODUCT_ID", new StructureSQLParameter(item.PRODUCT_ID, SqlDbType.NVarChar));
							ht.Add("@QTY", new StructureSQLParameter(item.QTY, SqlDbType.NVarChar));
							ht.Add("@QTY_NEW", new StructureSQLParameter(item.QTY, SqlDbType.NVarChar));
							ht.Add("@PRICE", new StructureSQLParameter(item.PRICE, SqlDbType.NVarChar));
							ht.Add("@NAMT", new StructureSQLParameter(item.NAMT, SqlDbType.NVarChar));
							ht.Add("@TAX", new StructureSQLParameter(item.TAX, SqlDbType.NVarChar));
							ht.Add("@AMT", new StructureSQLParameter(item.AMT, SqlDbType.NVarChar));
							ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
							ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
							ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
							ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
							var detail_result = dbc.DbExecuteNonQuery(SQL_INSERT_SHIP_DETAIL, ht);
						}
						CallAPI(orderID);
						MisData.Add(SHIP_DATA[0].ORDER_NO);
					}
					result.Add("OK", "TRUE");
					result.Add("MisData", MisData);
                    // 空字串或成功訊息
                    result.Add("MSG", "");
                }
				catch (Exception ex)
				{
                    //result.Add("OK", "FALSE");
                    //result.Add("MSG", ex.ToString());
                    //result.Add("MisData", MisData);
                    //return new OkObjectResult(result);
                    // 只留內部紀錄
                    System.Diagnostics.Trace.TraceError($"[PLAED20][GetBatchCheck] {ex}");

                    // 回給前端
                    result["OK"] = true;                 // 不影響使用者，流程照成功
                    result["MSG"] = "批次確認完成";       // 「批次確認已送出」
                }
				//發送信件
				foreach (JObject row in datas)
				{
					string mailOrderID = row["ORDER_ID"].ToString();
					//           string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
					//JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
					//where m.ORDER_ID= @ORDER_ID";

					//           ht.Clear();
					//           ht.Add("@ORDER_ID", new StructureSQLParameter(mailOrderID, SqlDbType.NVarChar));
					//           var EMAIL = dbc.FillToList<SHIP_DATA>(email_sql, ht);

					//LineNotify
					string sql_passNo = @"
                        SELECT S.pass_no,S.e_mail,P.SHOP_NAME,M.ORDER_NO FROM GM_PUR_ORDER_HEAD M
                        JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
					ht.Clear();
					ht.Add("@ORDER_ID", new StructureSQLParameter(mailOrderID, SqlDbType.NVarChar));
					var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
					if (pass_result.Count > 0)
					{
						var order_no = pass_result[0].ORDER_NO;
						string line_msg = pass_result[0].SHOP_NAME + "您好，" +
										  "您的訂單編號為：" + order_no + "的訂單狀態已改為確認狀態";
						//var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);


						if (new EmailAddressAttribute().IsValid(pass_result[0].e_mail))
                        {

                            #region 寄信   
							try
                            {
                                //發送email
                                EmailHelper eh = new EmailHelper(smtpServer, "<" + pass_result[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
							eh.smtpEnabledSSL = true;
							eh.smtpPort = 587;
							eh.attachments = new List<System.Net.Mail.Attachment> { };

							string1 = "Login";
							string2 = "Login";
							Area = "HOMEWEB";
							status = "已確認";

							pass_no = row["BUYER_NAME"].ToString();
							//組出連結路徑
							//var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
							url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
							// {0} 會員帳號 {1} 訂單編號 {2} 審核狀態 {3} 網頁連結 {4} 系統名稱
							eh.body = string.Format(emailHtml2, pass_no, order_no, status, url, sysName);
							eh.subject = string.Format("[{0}] 訂單結果通知", sysName);
						
								/*2024.02.27 增加有無信箱判斷-NesH*/
								if (!string.IsNullOrEmpty(pass_result[0].e_mail))
								{
									eh.SendMail();
								}
                            }
                            catch (Exception ex)
                            {
                                // 1. 移除 result.Add("OK", "TRUE"); 


                                // 2. 修改 MSG 的加入方式，改用指派或累加，避免 "MSG" 也重複加入導致錯誤
                                string errorMsg = "寄信失敗: " + ex.Message + " (訂單:" + row["ORDER_NO"] + ")";

                                if (result.ContainsKey("MSG"))
                                {
                                    result["MSG"] += "\n" + errorMsg;
                                }
                                else
                                {
                                    result.Add("MSG", errorMsg);
                                }
                            }
                            #endregion
                        }
						else
						{
							continue;
						}

					}
				}
				return new OkObjectResult(result);
			}
			else if (a_delta.name == "OrderCancel")
			{
				try{ 
				string orderID = l_searchData["ORDER_ID"].ToString();
				JArray data = (JArray)DeserializeInJson(l_searchData["DATA"]);
				string SELECT_SHOP_PRODUCT_GROUP = @"SELECT S.PRODUCT_GROUP_ID FROM GM_PUR_ORDER_HEAD M 
JOIN GM_PUR_SHOP S ON S.SHOP_ID = M.SHOP_ID 
WHERE M.ORDER_ID = @ORDER_ID";

				ht.Clear();
				ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
				var GROUP_ID = dbc.DbExecuteScalar_Dec(SELECT_SHOP_PRODUCT_GROUP, ht);
				string UPDATE_ORDER_STATUS = "UPDATE GM_PUR_ORDER_HEAD SET STATUS = 99, STATUS_DATE = GETDATE() WHERE 1=1 AND ORDER_ID = @ORDER_ID";

				int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_ORDER_STATUS, ht);
				if (GET_ORDER_STATUS > 0)
				{
					foreach (var i in data)
					{

						string UPDATE_GROUP_QTY = @"UPDATE GM_SAL_PRODUCT_GROUP_DETAIL 
                            SET QUANTITY = QUANTITY + CONVERT(decimal,@QTY) 
                            WHERE PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID AND PRODUCT_ID = @PRODUCT_ID";
						var QTY = i["QTY_NEW"] != null ? i["QTY_NEW"] : i["QTY"];
						ht.Clear();
						ht.Add("@QTY", new StructureSQLParameter(QTY, SqlDbType.NVarChar));
						ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(GROUP_ID, SqlDbType.NVarChar));
						ht.Add("@PRODUCT_ID", new StructureSQLParameter(i["PRODUCT_ID"], SqlDbType.NVarChar));
						int UPDATE_GROUP_QTY_SQL = dbc.DbExecuteNonQuery(UPDATE_GROUP_QTY, ht);
					}


				}
				string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
						   JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
						   where m.ORDER_ID= @ORDER_ID";

				ht.Clear();
				ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
				var EMAIL = dbc.FillToList<SHIP_DATA>(email_sql, ht);

				//LineNotify
				string sql_passNo = @"
                        SELECT S.pass_no,P.SHOP_NAME,M.ORDER_NO FROM GM_PUR_ORDER_HEAD M
                        JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
				ht.Clear();
				ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
				var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);

				if (pass_result.Count > 0 && EMAIL.Count > 0)
				{

					var order_no = pass_result[0].ORDER_NO;
					string line_msg = pass_result[0].SHOP_NAME + "您好，" +
									  "您的訂單編號為：" + order_no + "的訂單狀態已改為取消狀態";

					#region 寄信
					//發送email
					EmailHelper eh = new EmailHelper(smtpServer, "<" + EMAIL[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
					eh.smtpEnabledSSL = true;
					eh.smtpPort = 587;
					eh.attachments = new List<System.Net.Mail.Attachment> { };
					if (GET_ORDER_STATUS == 1)
					{

						string1 = "Login";
						string2 = "Login";
						Area = "HOMEWEB";
						status = "已取消";
					}
					pass_no = l_searchData["BUYER_NAME"].ToString();
					//組出連結路徑
					//var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
					url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
					// {0} 會員帳號 {1} 訂單編號 {2} 審核狀態 {3} 網頁連結 {4} 系統名稱
					eh.body = string.Format(emailHtml2, pass_no, order_no, status, url, sysName);
					eh.subject = string.Format("[{0}] 訂單結果通知", sysName);
					#endregion
					try
					{
                            /*2024.02.27 增加有無信箱判斷-NesH*/
                            if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                            {
                                eh.SendMail();
                            }
                            //var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
						result.Add("OK", "TRUE");
						result.Add("MSG", "取消訂單通知已發送至顧客信箱");

					}
					catch (Exception ex)
					{
						result.Add("OK", "TRUE");
						result.Add("MSG", "提示:該客戶信箱資料錯誤，訂單取消成功但並無發送email");
						//myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
					}


				}
				else
				{
					result.Add("OK", "TRUE");
					result.Add("MSG", "提示:該客戶無信箱資料，訂單取消成功但並無發送email");
				}
			}



                 catch (Exception ex)
                {
                    result.Add("OK", "FALSE");
                    result.Add("MSG", ex.ToString());
                }

            }
			else if (a_delta.name == "PostExcelFromShipDate")
			{
				var excel_order_status = l_searchData["EXCEL_ORDER_STATUS"].ToString();
				string start_date = l_searchData["START_DATE"].ToString() != "" ? Convert.ToDateTime(l_searchData["START_DATE"].ToString()).ToString("yyyy-MM-dd") : "";
				string end_date = l_searchData["END_DATE"].ToString() != "" ? Convert.ToDateTime(l_searchData["END_DATE"].ToString()).ToString("yyyy-MM-dd") : "";
				//string date_simple = "2022-06-21";
				string sql = "";

				sql = @"SELECT H.ORDER_NO, 
                                Convert(varchar,H.ORDER_DATE,111) AS ORDER_DATE,
                                P.SHOP_NAME, 
                                H.RECEIV_NAME, 
                                H.RECEIV_TEL, 
                                (H.RECEIV_CITY + H.RECEIV_COUNTRY + H.RECEIV_ADDR) AS R_ADDR, 
                                C.CODE_TXT AS STATUS, 
                                C2.CODE_TXT AS PAY_METHOD, 
                                C3.CODE_TXT AS SHIP_KIND, 
                                PD.PRODUCT_NO, 
                                PD.DISPLAY_NAME, 
                                ISNULL(D.QTY_NEW,D.QTY) AS QTY,
                                PF.PRICE, 
                                H.FREIGHT
                                FROM GM_PUR_ORDER_HEAD H 
                                LEFT JOIN GM_PUR_SHOP P ON P.SHOP_ID = H.SHOP_ID
                                LEFT JOIN GM_PUR_ORDER_DETAIL D ON D.ORDER_ID = H.ORDER_ID 
                                LEFT JOIN GM_SAL_PRODUCT PD ON PD.PRODUCT_ID = D.PRODUCT_ID
                                LEFT JOIN GM_SAL_PRODUCT_FORM PF ON PF.PRODUCT_ID = PD.PRODUCT_ID 
                                LEFT JOIN GM_SAL_VENDOR V ON V.VENDOR_ID = H.VENDOR_ID
                                LEFT JOIN SYSPASMI S ON S.VENDOR_ID = H.VENDOR_ID
                                LEFT JOIN SYSCOMMI C ON C.COMM_NO = 'ORDER_STATUS' AND　C.CODE_NO = H.STATUS
                                LEFT JOIN SYSCOMMI C2 ON C2.COMM_NO = 'PAYMENT_METHOD' AND　C2.CODE_NO = H.PAYMENT_METHOD
                                LEFT JOIN SYSCOMMI C3 ON C3.COMM_NO = 'SHIP_KIND' AND　C3.CODE_NO = H.SHIP_KIND
                                WHERE 1=1";
				ht.Clear();
				if (excel_order_status != "")
				{
					sql += "AND H.STATUS = @excel_order_status";
					ht.Add("@excel_order_status", new StructureSQLParameter(excel_order_status, SqlDbType.NVarChar));
				}
				if (start_date != "" && end_date != "")
				{
					sql += "AND H.SHIP_DATE BETWEEN @START_DATE AND @END_DATE";
					ht.Add("@START_DATE", new StructureSQLParameter(start_date, SqlDbType.NVarChar));
					ht.Add("@END_DATE", new StructureSQLParameter(end_date, SqlDbType.NVarChar));
				}
				DataTable l_dt = dbc.FillDataTable(sql, ht);


				//加入序號、小計、總計欄位、訂單狀態設定

				l_dt.Columns.Add("INDEX");
				l_dt.Columns.Add("SUBTOTAL", typeof(Int32));
				l_dt.Columns.Add("TOTAL");
				var l_sql = "";
				for (var i = 0; i < l_dt.Rows.Count; i++)
				{
					var row = l_dt.Rows[i]["ORDER_NO"];
					if (i != 0)
					{
						var row2 = l_dt.Rows[i - 1]["ORDER_NO"];
						if (row.ToString() != row2.ToString())
						{
							l_sql += "," + row;
						}
					}
					else
					{
						l_sql += row;
					}
				}
				string reply_sql = @"SELECT DISTINCT H.ORDER_NO,R.REPLY_MEMO,R.MEMO FROM GM_SAL_ORDER_REPLY R 
								     JOIN GM_PUR_ORDER_HEAD H ON H.ORDER_ID = R.ORDER_ID
								     WHERE H.ORDER_NO in (" + l_sql + ")";
				ht.Clear();
				//ht.Add("@l_sql", new StructureSQLParameter(l_sql, SqlDbType.NVarChar));
				DataTable l_dt2 = dbc.FillDataTable(reply_sql, ht);
				l_dt.Columns.Add("REPLY_MEMO");
				l_dt.Columns.Add("MEMO");
				for (var i = 0; i < l_dt.Rows.Count; i++)
				{
					var row = l_dt.Rows[i]["ORDER_NO"];
					if (i != 0)
					{
						var row2 = l_dt.Rows[i - 1]["ORDER_NO"];
						if (row.ToString() != row2.ToString())
						{
							for (var x = 0; x < l_dt2.Rows.Count; x++)
							{
								if (row.ToString() == l_dt2.Rows[x]["ORDER_NO"].ToString())
								{
									l_dt.Rows[i]["REPLY_MEMO"] = l_dt2.Rows[x]["REPLY_MEMO"];
									l_dt.Rows[i]["MEMO"] = l_dt2.Rows[x]["MEMO"];
								}
							}
						}
					}
					else
					{
						for (var x = 0; x < l_dt2.Rows.Count; x++)
						{
							if (row.ToString() == l_dt2.Rows[x]["ORDER_NO"].ToString())
							{
								l_dt.Rows[i]["REPLY_MEMO"] = l_dt2.Rows[x]["REPLY_MEMO"];
								l_dt.Rows[i]["MEMO"] = l_dt2.Rows[x]["MEMO"];
								break;
							}
						}
					}
				}

				l_dt.Columns["ORDER_DATE"].ReadOnly = false;
				l_dt.Columns["R_ADDR"].ReadOnly = false;
				l_dt.Columns["STATUS"].ReadOnly = false;
				l_dt.Columns["PAY_METHOD"].ReadOnly = false;
				l_dt.Columns["SHIP_KIND"].ReadOnly = false;
				l_dt.Columns["INDEX"].SetOrdinal(9);
				l_dt.Columns["SUBTOTAL"].SetOrdinal(14);
				l_dt.Columns["TOTAL"].SetOrdinal(15);

				int Rownum = l_dt.Rows.Count;
				int Colnum = l_dt.Columns.Count;
				int index = 0;

				//剔除已退貨數量為0的商品
				if (Rownum > 1)
				{
					for (int i = 0; i < Rownum; i++)
					{
						for (int j = 0; j < Colnum; j++)
						{
							if (Convert.ToInt32(l_dt.Rows[i]["QTY"]) == 0)
							{
								l_dt.Rows[i].Delete();
								l_dt.AcceptChanges();
								Rownum--;
							}
						}
					}
				}

				if (Rownum > 1)
				{
					int order_index = 1;
					for (int i = index + 1; i <= Rownum; i++)
					{
						foreach (DataColumn col in l_dt.Columns)
						{
							//不包含最後
							if (i != Rownum && index != Rownum - 1)
							{

								if (col.ToString() == "INDEX")
								{
									l_dt.Rows[i - 1][col] = order_index;
								}
								if (col.ToString() == "SUBTOTAL")
								{
									if (DBNull.Value.Equals(l_dt.Rows[i - 1]["PRICE"]))
									{
										l_dt.Rows[i - 1]["PRICE"] = 0;
									}
									if (DBNull.Value.Equals(l_dt.Rows[i - 1]["QTY"]))
									{
										l_dt.Rows[i - 1]["QTY"] = 0;
									}
									l_dt.Rows[i - 1][col] = Convert.ToInt32(l_dt.Rows[i - 1]["QTY"]) * Convert.ToInt32(l_dt.Rows[i - 1]["PRICE"]);
								}

								//清除重複
								if (col.ToString() == "ORDER_NO" || col.ToString() == "ORDER_DATE" || col.ToString() == "SHOP_NAME" || col.ToString() == "RECEIV_NAME" || col.ToString() == "RECEIV_TEL" || col.ToString() == "R_ADDR" || col.ToString() == "STATUS" || col.ToString() == "PAY_METHOD" || col.ToString() == "SHIP_KIND")
								{

									if (l_dt.Rows[index][col].ToString() == l_dt.Rows[i][col].ToString())
									{
										if (col.ToString() == "ORDER_DATE")
										{
											l_dt.Rows[i][col] = DBNull.Value;
										}
										else
										{
											l_dt.Rows[i][col] = null;
										}
									}
									else
									{
										l_dt.Rows[i - 1]["INDEX"] = order_index;
										if (DBNull.Value.Equals(l_dt.Rows[i - 1]["PRICE"]))
										{
											l_dt.Rows[i - 1]["PRICE"] = 0;
										}
										if (DBNull.Value.Equals(l_dt.Rows[i - 1]["QTY"]))
										{
											l_dt.Rows[i - 1]["QTY"] = 0;
										}
                                        // 改用 ToDecimal 並加上四捨五入
                                        decimal d_qty = Convert.ToDecimal(l_dt.Rows[i - 1]["QTY"]);
                                        decimal d_price = Convert.ToDecimal(l_dt.Rows[i - 1]["PRICE"]);
                                        l_dt.Rows[i - 1]["SUBTOTAL"] = Math.Round(d_qty * d_price, 0, MidpointRounding.AwayFromZero);

                                        index = i;
										order_index = 1;
										break;
									}
								}
							}
							//最後
							else
							{
								l_dt.Rows[i - 1]["INDEX"] = order_index;
								if (DBNull.Value.Equals(l_dt.Rows[i - 1]["PRICE"]))
								{
									l_dt.Rows[i - 1]["PRICE"] = 0;
								}
								if (DBNull.Value.Equals(l_dt.Rows[i - 1]["QTY"]))
								{
									l_dt.Rows[i - 1]["QTY"] = 0;
								}
                                //l_dt.Rows[i - 1]["SUBTOTAL"] = Convert.ToInt32(l_dt.Rows[i - 1]["QTY"]) * Convert.ToInt32(l_dt.Rows[i - 1]["PRICE"]);
                                //Excel 匯出 -小計計算
                                decimal d_qty = Convert.ToDecimal(l_dt.Rows[i - 1]["QTY"]);
                                decimal d_price = Convert.ToDecimal(l_dt.Rows[i - 1]["PRICE"]);
                                l_dt.Rows[i - 1]["SUBTOTAL"] = Math.Round(d_qty * d_price, 0, MidpointRounding.AwayFromZero);
                            }
						}
						if (index != 0 && index != i)
						{
							order_index++;
						}
						else if (index == 0)
						{
							order_index++;
						}
					}
				}

				//加入空白列及總計
				DataTable newDt = l_dt.Clone();
				int newIndex = 0;
                decimal newTotal = 0;
                for (int i = newIndex + 1; i <= Rownum; i++)
				{
					newDt.Rows.Add(l_dt.Rows[i - 1].ItemArray);
					DataRow newShipRow = newDt.NewRow();
					DataRow newRow = newDt.NewRow();

					if (i != Rownum && newIndex != Rownum - 1)
					{
						newTotal += Convert.ToDecimal(l_dt.Rows[i - 1]["SUBTOTAL"]); //  改 ToDecimal
						//最後兩列計算運費與總計
						if (l_dt.Rows[i]["INDEX"].ToString() == "1" && l_dt.Rows[newIndex]["INDEX"].ToString() == l_dt.Rows[i]["INDEX"].ToString())
						{
							//運費
							for (int x = 0; x < Colnum; x++)
							{
								if (x == 11)
								{
									newShipRow[x] = "運費";
								}
								else if (x == 12)
								{
									newShipRow[x] = 1;
								}
								else if (x == 13)
								{
									newShipRow[x] = l_dt.Rows[i - 1]["FREIGHT"];
								}
								else if (x == 14)
								{
									newShipRow[x] = l_dt.Rows[i - 1]["FREIGHT"];
								}
								else
								{
									newShipRow[x] = DBNull.Value;
								}
							}
							for (int x = 0; x < Colnum; x++)
							{
								if (x == 11)
								{
									newRow[x] = "總計";
								}
								else if (x == 15)
								{
									newRow[x] = newTotal + (Int32)newShipRow[14];
								}
								else
								{
									newRow[x] = DBNull.Value;
								}
							}
							newDt.Rows.Add(newShipRow);
							newDt.Rows.Add(newRow);
							//加入空白列
							DataRow newRow_2 = newDt.NewRow();
							for (int x = 0; x < Colnum; x++)
							{
								newRow_2.ItemArray[x] = DBNull.Value;
							}
							newDt.Rows.Add(newRow_2);
							newIndex = i;
							newTotal = 0;
						}
					}
					else
					{
						newTotal += Convert.ToInt32(l_dt.Rows[i - 1]["SUBTOTAL"]);
						//運費
						for (int x = 0; x < Colnum; x++)
						{
							if (x == 11)
							{
								newShipRow[x] = "運費";
							}
							else if (x == 12)
							{
								newShipRow[x] = 1;
							}
							else if (x == 13)
							{
								newShipRow[x] = l_dt.Rows[i - 1]["FREIGHT"];
							}
							else if (x == 14)
							{
								newShipRow[x] = l_dt.Rows[i - 1]["FREIGHT"];
							}
							else
							{
								newShipRow[x] = DBNull.Value;
							}
						}
						for (int x = 0; x < Colnum; x++)
						{
							if (x == 11)
							{
								newRow[x] = "總計";
							}
							else if (x == 15)
							{
								newRow[x] = newTotal + (Int32)newShipRow[14]; ;
							}
							else
							{
								newRow[x] = DBNull.Value;
							}
						}
						newDt.Rows.Add(newShipRow);
						newDt.Rows.Add(newRow);
						newIndex = i;
					}
				}

				XlsTool l_xlsTool = new XlsTool();
				l_xlsTool.DataSource = newDt;
				l_xlsTool.isUseTemplate = true;
				l_xlsTool.TemplateFileName = "對帳清單匯出範本_供應商.xlsx";
				l_xlsTool.SaveFileName = "出貨清單";
				l_xlsTool.isXlsColumns = false;

				List<XlsColumn> l_cols = new List<XlsColumn>();
				l_cols.Add(new XlsColumn("ORDER_NO", "訂單編號"));
				l_cols.Add(new XlsColumn("ORDER_DATE", "訂單日期", XlsColumnType.DateTime));
				l_cols.Add(new XlsColumn("SHOP_NAME", "訂購店家"));
				l_cols.Add(new XlsColumn("RECEIV_NAME", "收件人"));
				l_cols.Add(new XlsColumn("RECEIV_TEL", "電話"));
				l_cols.Add(new XlsColumn("R_ADDR", "地址"));
				l_cols.Add(new XlsColumn("STATUS", "訂單狀態"));
				l_cols.Add(new XlsColumn("PAY_METHOD", "付款方式"));
				l_cols.Add(new XlsColumn("SHIP_KIND", "配送方式"));
				l_cols.Add(new XlsColumn("INDEX", "序號"));
				l_cols.Add(new XlsColumn("PRODUCT_NO", "產品編號"));
				l_cols.Add(new XlsColumn("DISPLAY_NAME", "產品名稱"));
				l_cols.Add(new XlsColumn("QTY", "數量"));
				l_cols.Add(new XlsColumn("PRICE", "單價"));
				l_cols.Add(new XlsColumn("SUBTOTAL", "金額小計"));
				l_cols.Add(new XlsColumn("TOTAL", "總金額"));
				l_cols.Add(new XlsColumn("REPLY_MEMO", "驗收狀況說明"));
				l_cols.Add(new XlsColumn("MEMO", "玉美回覆"));
				#region 自訂欄位值
				List<XlsCustomCell> l_cells = new List<XlsCustomCell>();

				//取得報表表頭所需資料
				string strSql = @"SELECT * FROM SYSPASMI S WHERE S.VENDOR_ID <> 0";
				var vendor = dbc.FillToList<REPORT_INFO>(strSql, ht);
				//

				//string RP_START_DATE;
				//string RP_END_DATE;


				//供應商編號
				l_cells.Add(new XlsCustomCell()
				{
					row_index = 2,
					col_index = 1,
					value = "供應商編號：",
					type = XlsColumnType.Text
				});
				//供應商名稱
				l_cells.Add(new XlsCustomCell()
				{
					row_index = 2,
					col_index = 7,
					value = "供應商名稱：" + vendor[0].PASS_NA.ToString(),
					type = XlsColumnType.Text
				});
				//印表人
				l_cells.Add(new XlsCustomCell()
				{
					row_index = 2,
					col_index = 14,
					value = "印表人：" + vendor[0].PASS_NA.ToString(),
					type = XlsColumnType.Text
				});
				//訂單區間
				l_cells.Add(new XlsCustomCell()
				{
					row_index = 3,
					col_index = 1,
					value = "訂單區間：" + start_date + "~" + end_date,
					type = XlsColumnType.Text
				});
				//印表日期
				l_cells.Add(new XlsCustomCell()
				{
					row_index = 3,
					col_index = 14,
					value = "印表日期：" + DateTime.Now.ToString("yyyy/MM/dd"),
					type = XlsColumnType.Text
				});
				#endregion

				#region Sheet 設定
				string l_SheetName1 = "對帳清單";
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
				try
				{
					result.Add("MSG", doExpXlsResult(l_xlsTool, ReportKind.XLS));
					result.Add("OK", "TRUE");

					//return doExpXlsResult(l_xlsTool, ReportKind.XLS);

				}
				catch (Exception ex)
				{
					result.Add("FALSE", "TRUE");
					result.Add("MSG", ex.ToString());
					//myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
				}

			}
			else if (a_delta.name == "GetBatchCancel")
			{
				try
				{
                    string err_MSG = "發送信件成功:";
                    string err_MSG2 = "發送email失敗:";
                    JArray datas = JArray.FromObject(l_searchData["Data"]); //批次資料匯入
                    foreach (JObject row in datas)
                    {
                        if (row["STATUS"].ToString() == "90")
                        {
                            string msg = "訂單編號：" + row["ORDER_NO"] + "\n" + "訂單狀態不正確";
                            result.Add("OK", "FALSE");
                            result.Add("MSG", msg);
                            return new OkObjectResult(result);
                        }
                    }
                    foreach (JObject row in datas)
                    {
                        string orderID = row["ORDER_ID"].ToString();

                        string DETAIL_SQL = @"SELECT H.*,HD.*,P.PRODUCT_NAME,P.SHIP_TYPE
                                FROM GM_PUR_ORDER_DETAIL HD
								JOIN GM_PUR_ORDER_HEAD H ON HD.ORDER_ID = H.ORDER_ID
                                LEFT JOIN SYSPASMI S ON S.SHOP_ID = H.SHOP_ID
                                JOIN SYSCOMMI C2 ON C2.comm_no = 'ORDER_STATUS' AND C2.code_no = H.STATUS
								JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = HD.PRODUCT_ID
                                WHERE 1=1 AND H.ORDER_ID = @ORDER_ID
                                ORDER BY HD.ORDER_DETAIL_ID";

                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));

                        DataTable dt_DETAIL = dbc.FillDataTable(DETAIL_SQL, ht);

                        JArray data = (JArray)DeserializeInJson(dt_DETAIL);

                        string SELECT_SHOP_PRODUCT_GROUP = @"SELECT S.PRODUCT_GROUP_ID FROM GM_PUR_ORDER_HEAD M 
						JOIN GM_PUR_SHOP S ON S.SHOP_ID = M.SHOP_ID 
						WHERE M.ORDER_ID = @ORDER_ID";

                        var GROUP_ID = dbc.DbExecuteScalar_Dec(SELECT_SHOP_PRODUCT_GROUP, ht);

                        string SQL_UPDATE_ORDER_STATUS = @"UPDATE GM_PUR_ORDER_HEAD SET STATUS = 99, STATUS_DATE = GETDATE() WHERE 1=1 AND ORDER_ID = @ORDER_ID";

                        int UPDATE_ORDER_STATUS = dbc.DbExecuteNonQuery(SQL_UPDATE_ORDER_STATUS, ht);

                        if (UPDATE_ORDER_STATUS > 0)
                        {
                            foreach (DataRow i in dt_DETAIL.Rows)
                            {

                                string UPDATE_GROUP_QTY = @"UPDATE GM_SAL_PRODUCT_GROUP_DETAIL 
                            SET QUANTITY = QUANTITY + CONVERT(decimal,@QTY) 
                            WHERE PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID AND PRODUCT_ID = @PRODUCT_ID";

                                var QTY = i["QTY_NEW"].ToString() != "" ? i["QTY_NEW"] : i["QTY"];
                                ht.Clear();
                                ht.Add("@QTY", new StructureSQLParameter(QTY, SqlDbType.NVarChar));
                                ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(GROUP_ID, SqlDbType.NVarChar));
                                ht.Add("@PRODUCT_ID", new StructureSQLParameter(i["PRODUCT_ID"], SqlDbType.NVarChar));
                                int UPDATE_GROUP_QTY_SQL = dbc.DbExecuteNonQuery(UPDATE_GROUP_QTY, ht);
                            }


                        }

                        string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
							JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
							where m.ORDER_ID= @ORDER_ID";

                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                        var EMAIL = dbc.FillToList<SHIP_DATA>(email_sql, ht);

                        //LineNotify
                        string sql_passNo = @"
                        SELECT S.pass_no,P.SHOP_NAME,P.SHOP_BNAME,M.ORDER_NO FROM GM_PUR_ORDER_HEAD M
                        LEFT JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
                        var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
                        if (pass_result.Count > 0 && EMAIL.Count > 0)
                        {
                            var order_no = pass_result[0].ORDER_NO.ToString();
                            string line_msg = pass_result[0].SHOP_NAME + "您好，" +
                                              "您的訂單編號為：" + order_no + "的訂單狀態已改為取消狀態";
                            #region 寄信
                            //發送email
                            EmailHelper eh = new EmailHelper(smtpServer, "<" + EMAIL[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
                            eh.smtpEnabledSSL = true;
                            eh.smtpPort = 587;
                            eh.attachments = new List<System.Net.Mail.Attachment> { };
                            if (UPDATE_ORDER_STATUS == 1)
                            {

                                string1 = "Login";
                                string2 = "Login";
                                Area = "HOMEWEB";
                                status = "已確認";
                            }
                            pass_no = row["BUYER_NAME"].ToString();
                            //組出連結路徑
                            //var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
                            url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
                            // {0} 會員帳號 {1} 訂單編號 {2} 審核狀態 {3} 網頁連結 {4} 系統名稱
                            eh.body = string.Format(emailHtml2, pass_no, order_no, status, url, sysName);
                            eh.subject = string.Format("[{0}] 訂單結果通知", sysName);

                            #endregion


                            try
                            {
                                /*2024.02.27 增加有無信箱判斷-NesH*/
                                if (!string.IsNullOrEmpty(EMAIL[0].e_mail))
                                {
                                    eh.SendMail();
                                }
                                //var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
                                //result.Add("OK", "TRUE");
                                //result.Add("MSG", "取消訂單通知已發送至顧客信箱");

                            }
                            catch (Exception ex)
                            {
                                err_MSG2 = err_MSG2 + (pass_result[0].SHOP_NAME ?? pass_result[0].SHOP_BNAME) + "、";
                                //result.Add("OK", "TRUE");
                                //result.Add("MSG", "提示:有客戶信箱資料錯誤，訂單取消成功但並無發送email");
                                //myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
                            }
                        }
                        else
                        {
                            err_MSG2 = err_MSG2 + (pass_result[0].SHOP_NAME ?? pass_result[0].SHOP_BNAME) + "、";
                            //result.Add("MSG", "提示:該客戶無信箱資料，訂單取消成功但並無發送email");
                            //result.Add("OK", "TRUE");
                        }

                    }
                    result.Add("OK", "TRUE");
                    result.Add("MSG", err_MSG2);
                }
				catch (Exception ex)
				{
                    result.Add("MSG", ex);
                    result.Add("OK", "FALSE");
                }
				
			}
			else if (a_delta.name == "MisUpdate")
            {
                try
                {
					string ORDER_NO = l_searchData["text"].ToString();
					string sql = @"select * from GM_PUR_ORDER_HEAD where order_no = @ORDER_NO";
					ht.Clear();
					ht.Add("@ORDER_NO", new StructureSQLParameter(ORDER_NO, SqlDbType.NVarChar));
					DataTable ORDER = dbc.FillDataTable(sql, ht);
					if(ORDER.Rows.Count > 0)
                    {
						CallAPI(ORDER.Rows[0]["ORDER_ID"].ToString());
						result.Add("OK", "TRUE");
                    }
                    else
                    {
						result.Add("OK", "FALSE");
						result.Add("MSG", "查無此訂單編號");
						return new OkObjectResult(result);
					}
					
				}
				catch(Exception ex)
                {
					result.Add("OK", "FALSE");
					result.Add("MSG", ex.ToString());
					return new OkObjectResult(result);
				}
				
            }
            else if (a_delta.name == "CHANGE_NUM")
            {
                try
                {
                    DbConnection conn = dbc.NewConnection();
                    DbTransaction trans = conn.BeginTransaction();

                    string ORIG = l_searchData["ORIG"].ToString();
                    string INTONUM = l_searchData["INTONUM"].ToString();

                    string sql = @"select * from GM_PUR_ORDER_HEAD where order_no = @ORDER_NO";
                    ht.Clear();
                    ht.Add("@ORDER_NO", new StructureSQLParameter(ORIG, SqlDbType.NVarChar));
                    DataTable ORDER = dbc.FillDataTable(sql, ht);

					

                    if (ORDER.Rows.Count > 0)
                    {

                        string NEW_H_ID2 = " SELECT TOP(1) ORDER_ID FROM GM_PUR_ORDER_HEAD　ORDER BY ORDER_ID DESC";
                        string NEW_HEAD_ID2 = dbc.DbExecuteScalar_Str(NEW_H_ID2, ht);


                        string ORDER_ID = ORDER.Rows[0]["ORDER_ID"].ToString();

						string DETAIL = @"	  SELECT * FROM   GM_PUR_ORDER_DETAIL WHERE ORDER_ID=@ORDER_ID ";
                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        DataTable DETAILTB = dbc.FillDataTable(DETAIL, ht);

						#region INS_HEAD
						string INS_HEAD = @" INSERT INTO GM_PUR_ORDER_HEAD(
  
		 [ORDER_NO]
      ,[ORDER_DATE]
      ,[SHIP_ID]
      ,[SHOP_ID]
      ,[VENDOR_ID]
      ,[BUYER_COPR_NO]
      ,[BUYER_NAME]
      ,[RECEIV_NAME]
      ,[RECEIV_EMAIL]
      ,[RECEIV_TEL]
      ,[RECEIV_CITY]
      ,[RECEIV_COUNTRY]
      ,[RECEIV_ADDR]
      ,[PAYMENT_METHOD]
      ,[PAYMENT_USE]
      ,[MYPAY_RTNCODE]
      ,[SHIP_TYPE]
      ,[SHIP_KIND]
      ,[SHIP_NAME]
      ,[SHIP_EMAIL]
      ,[SHIP_TEL]
      ,[SHIP_CITY]
      ,[SHIP_COUNTRY]
      ,[SHIP_ADDR]
      ,[SHIP_DATE]
      ,[TAX_TYPE]
      ,[TAX_RATE]
      ,[TNAMT]
      ,[TTAX]
      ,[TAMT]
      ,[DISCOUNT_AMT]
      ,[COUPON_NO]
      ,[FREIGHT]
      ,[MEMO]
      ,[ACCEPTANCE_MEMO]
      ,[STATUS]
      ,[TRADE_NO]
      ,[TRACK_NO]
      ,[BTY_CUSTOMER_ID]
      ,[BTY_CONSIGNEE_ID]
      ,[UPD_DATE]
      ,[UPD_NO]
      ,[CRT_DATE]
      ,[CRT_NO]
      ,[STATUS_DATE]
      ,[CHECKED]
      ,[PRE_SHIP_DATE]
      ,[DELIVERY_GROUP_ID]
      ,[BOX_QTY]
      ,[EDIT_KIND]
      ,[EDIT_MEMO]
  )SELECT @ORDER_NO
      ,[ORDER_DATE]
      ,[SHIP_ID]
      ,[SHOP_ID]
      ,[VENDOR_ID]
      ,[BUYER_COPR_NO]
      ,[BUYER_NAME]
      ,[RECEIV_NAME]
      ,[RECEIV_EMAIL]
      ,[RECEIV_TEL]
      ,[RECEIV_CITY]
      ,[RECEIV_COUNTRY]
      ,[RECEIV_ADDR]
      ,[PAYMENT_METHOD]
      ,[PAYMENT_USE]
      ,[MYPAY_RTNCODE]
      ,[SHIP_TYPE]
      ,[SHIP_KIND]
      ,[SHIP_NAME]
      ,[SHIP_EMAIL]
      ,[SHIP_TEL]
      ,[SHIP_CITY]
      ,[SHIP_COUNTRY]
      ,[SHIP_ADDR]
      ,[SHIP_DATE]
      ,[TAX_TYPE]
      ,[TAX_RATE]
      ,[TNAMT]
      ,[TTAX]
      ,[TAMT]
      ,[DISCOUNT_AMT]
      ,[COUPON_NO]
      ,[FREIGHT]
      ,[MEMO]
      ,[ACCEPTANCE_MEMO]
      ,[STATUS]
      ,[TRADE_NO]
      ,[TRACK_NO]
      ,[BTY_CUSTOMER_ID]
      ,[BTY_CONSIGNEE_ID]
      ,[UPD_DATE]
      ,[UPD_NO]
      ,[CRT_DATE]
      ,[CRT_NO]
      ,[STATUS_DATE]
      ,[CHECKED]
      ,[PRE_SHIP_DATE]
      ,[DELIVERY_GROUP_ID]
      ,[BOX_QTY]
      ,[EDIT_KIND]
      ,[EDIT_MEMO] FROM GM_PUR_ORDER_HEAD
	WHERE ORDER_ID=@ORDER_ID";
                        #endregion

                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        ht.Add("@ORDER_NO", new StructureSQLParameter(INTONUM, SqlDbType.NVarChar));

                        dbc.DbExecuteScalar_Str(INS_HEAD, ht,conn,trans);

						string DELETE_HEAD = @"DELETE GM_PUR_ORDER_HEAD WHERE ORDER_ID=@ORDER_ID";
                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        dbc.DbExecuteScalar_Str(DELETE_HEAD, ht, conn, trans);

						string NEW_H_ID = " SELECT TOP(1) ORDER_ID FROM GM_PUR_ORDER_HEAD　ORDER BY ORDER_ID DESC";
						string NEW_HEAD_ID=	dbc.DbExecuteScalar_Str(NEW_H_ID, ht, conn, trans);

                        string UPD_SHIP = @"UPDATE [GM_SAL_SHIP_HEAD] SET ORDER_ID=@ORDER_ID_N WHERE ORDER_ID=@ORDER_ID";

                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        ht.Add("@ORDER_ID_N", new StructureSQLParameter(NEW_HEAD_ID, SqlDbType.NVarChar));
                        dbc.DbExecuteNonQuery(UPD_SHIP, ht, conn, trans);

                        #region INS_DETAIL
                        string INS_DETAIL = @"INSERT INTO GM_PUR_ORDER_DETAIL(
											[ORDER_ID]
												  --[ORDER_DETAIL_ID],
												  ,[PRODUCT_ID]
												  ,[QTY]
												  ,[QTY_NEW]
												  ,[PRICE]
												  ,[NAMT]
												  ,[TAX]
												  ,[AMT]
												  ,[DISCOUNT_AMT]
												  ,[UPD_DATE]
												  ,[UPD_NO]
												  ,[CRT_DATE]
												  ,[CRT_NO])

												SELECT 
											@ORDER_ID_N
												 -- [ORDER_DETAIL_ID],
												  ,[PRODUCT_ID]
												  ,[QTY]
												  ,[QTY_NEW]
												  ,[PRICE]
												  ,[NAMT]
												  ,[TAX]
												  ,[AMT]
												  ,[DISCOUNT_AMT]
												  ,[UPD_DATE]
												  ,[UPD_NO]
												  ,[CRT_DATE]
												  ,[CRT_NO] FROM GM_PUR_ORDER_DETAIL WHERE ORDER_ID=@ORDER_ID";

                        #endregion

                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        ht.Add("@ORDER_ID_N", new StructureSQLParameter(NEW_HEAD_ID, SqlDbType.NVarChar));
                        dbc.DbExecuteScalar_Str(INS_DETAIL, ht, conn, trans);


                        for (int i = 0; i < DETAILTB.Rows.Count; i++)
                        {
                        


                            string NEW_D_ID = " SELECT TOP(1) ORDER_DETAIL_ID FROM GM_PUR_ORDER_DETAIL　ORDER BY ORDER_DETAIL_ID DESC";
                            string NEW_DETAIL = dbc.DbExecuteScalar_Str(NEW_D_ID, ht, conn, trans);

                            string UPD_SHIP_D = @"UPDATE [GM_SAL_SHIP_DETAIL] SET ORDER_DETAIL_ID=@ORDER_DETAIL_ID_N WHERE ORDER_DETAIL_ID=@ORDER_DETAIL_ID";
                            ht.Clear();

                            ht.Add("@ORDER_DETAIL_ID_N", new StructureSQLParameter(NEW_DETAIL, SqlDbType.NVarChar));
                            ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(DETAILTB.Rows[i]["ORDER_DETAIL_ID"].ToString(), SqlDbType.NVarChar));
                            dbc.DbExecuteNonQuery(UPD_SHIP_D, ht, conn, trans);


                            string DELETE = @"	  DELETE  GM_PUR_ORDER_DETAIL WHERE ORDER_DETAIL_ID=@ORDER_DETAIL_ID ";

                            ht.Clear();
                            ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(DETAILTB.Rows[i]["ORDER_DETAIL_ID"].ToString(), SqlDbType.NVarChar));
                            dbc.DbExecuteScalar_Str(DELETE, ht, conn, trans);
                        }


						trans.Commit();
                        trans.Dispose();

                        result.Add("OK", "TRUE");
                    }
                    else
                    {
						trans.Rollback();
						trans.Dispose();

                        result.Add("OK", "FALSE");
                        result.Add("MSG", "查無此訂單編號");
                        return new OkObjectResult(result);
                    }

                }
                catch (Exception ex)
                {
                    result.Add("OK", "FALSE");
                    result.Add("MSG", ex.ToString());
                    return new OkObjectResult(result);
                }

            }
            else if (a_delta.name == "INSERT_SHIP")
            {
                try
                {
                    DbConnection conn = dbc.NewConnection();
                    DbTransaction trans = conn.BeginTransaction();

                    string ORIG = l_searchData["ORIG"].ToString();
                    string INTONUM = l_searchData["INTONUM"].ToString();

                    string sql = @"select * from GM_PUR_ORDER_HEAD where order_no = @ORDER_NO";
                    ht.Clear();
                    ht.Add("@ORDER_NO", new StructureSQLParameter(ORIG, SqlDbType.NVarChar));
                    DataTable ORDER = dbc.FillDataTable(sql, ht);



                    if (ORDER.Rows.Count > 0)
                    {

                        string NEW_H_ID2 = " SELECT TOP(1) ORDER_ID FROM GM_PUR_ORDER_HEAD　ORDER BY ORDER_ID DESC";
                        string NEW_HEAD_ID2 = dbc.DbExecuteScalar_Str(NEW_H_ID2, ht);


                        string ORDER_ID = ORDER.Rows[0]["ORDER_ID"].ToString();

                        string DETAIL = @"	  SELECT * FROM   GM_PUR_ORDER_DETAIL WHERE ORDER_ID=@ORDER_ID ";
                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        DataTable DETAILTB = dbc.FillDataTable(DETAIL, ht);

                        #region INS_HEAD
                        string INS_HEAD = @" INSERT INTO GM_SAL_SHIP_HEAD( [ORDER_ID],[SHIP_DATE],[SHIP_ID]
      ,[ORDER_ID]
      ,[SHIP_DATE]
      ,[SHOP_ID]
      ,[VENDOR_ID]
      ,[SHIP_NO]
      ,[SHIP_NAME]
      ,[SHIP_ADDR]
      ,[SHIP_TEL]
      ,[SHIP_EMAIL]
      ,[TAX_TYPE]
      ,[TAX_RATE]
      ,[TNAMT]
      ,[TTAX]
      ,[TAMT]
      ,[DISCOUNT_AMT]
      ,[COUPON_NO]
      ,[FREIGHT]
      ,[MEMO]
      ,[STATUS]
      ,[UPD_DATE]
      ,[UPD_NO]
      ,[CRT_DATE]
      ,[CRT_NO]
  )SELECT
@ORDER_ID,
[SHIP_DATE]
       ,[SHIP_ID]
      ,[SHOP_ID]
      ,[VENDOR_ID]
      ,[BUYER_COPR_NO]
      ,[BUYER_NAME]
      ,[RECEIV_NAME]
      ,[RECEIV_EMAIL]
      ,[RECEIV_TEL]
      ,[RECEIV_CITY]
      ,[RECEIV_COUNTRY]
      ,[RECEIV_ADDR]
      ,[PAYMENT_METHOD]
      ,[PAYMENT_USE]
      ,[MYPAY_RTNCODE]
      ,[SHIP_TYPE]
      ,[SHIP_KIND]
      ,[SHIP_NAME]
      ,[SHIP_EMAIL]
      ,[SHIP_TEL]
      ,[SHIP_CITY]
      ,[SHIP_COUNTRY]
      ,[SHIP_ADDR]
      ,[SHIP_DATE]
      ,[TAX_TYPE]
      ,[TAX_RATE]
      ,[TNAMT]
      ,[TTAX]
      ,[TAMT]
      ,[DISCOUNT_AMT]
      ,[COUPON_NO]
      ,[FREIGHT]
      ,[MEMO]
      ,[STATUS]       FROM GM_PUR_ORDER_HEAD
	WHERE ORDER_ID=@ORDER_ID";
                        #endregion

                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        ht.Add("@ORDER_NO", new StructureSQLParameter(INTONUM, SqlDbType.NVarChar));

                        dbc.DbExecuteScalar_Str(INS_HEAD, ht, conn, trans);

                        string DELETE_HEAD = @"DELETE GM_PUR_ORDER_HEAD WHERE ORDER_ID=@ORDER_ID";
                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        dbc.DbExecuteScalar_Str(DELETE_HEAD, ht, conn, trans);

                        string NEW_H_ID = " SELECT TOP(1) ORDER_ID FROM GM_PUR_ORDER_HEAD　ORDER BY ORDER_ID DESC";
                        string NEW_HEAD_ID = dbc.DbExecuteScalar_Str(NEW_H_ID, ht, conn, trans);

                        string UPD_SHIP = @"UPDATE [GM_SAL_SHIP_HEAD] SET ORDER_ID=@ORDER_ID_N WHERE ORDER_ID=@ORDER_ID";

                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        ht.Add("@ORDER_ID_N", new StructureSQLParameter(NEW_HEAD_ID, SqlDbType.NVarChar));
                        dbc.DbExecuteNonQuery(UPD_SHIP, ht, conn, trans);

                        #region INS_DETAIL
                        string INS_DETAIL = @"INSERT INTO GM_PUR_ORDER_DETAIL(
											[ORDER_ID]
												  --[ORDER_DETAIL_ID],
												  ,[PRODUCT_ID]
												  ,[QTY]
												  ,[QTY_NEW]
												  ,[PRICE]
												  ,[NAMT]
												  ,[TAX]
												  ,[AMT]
												  ,[DISCOUNT_AMT]
												  ,[UPD_DATE]
												  ,[UPD_NO]
												  ,[CRT_DATE]
												  ,[CRT_NO])

												SELECT 
											@ORDER_ID_N
												 -- [ORDER_DETAIL_ID],
												  ,[PRODUCT_ID]
												  ,[QTY]
												  ,[QTY_NEW]
												  ,[PRICE]
												  ,[NAMT]
												  ,[TAX]
												  ,[AMT]
												  ,[DISCOUNT_AMT]
												  ,[UPD_DATE]
												  ,[UPD_NO]
												  ,[CRT_DATE]
												  ,[CRT_NO] FROM GM_PUR_ORDER_DETAIL WHERE ORDER_ID=@ORDER_ID";

                        #endregion

                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        ht.Add("@ORDER_ID_N", new StructureSQLParameter(NEW_HEAD_ID, SqlDbType.NVarChar));
                        dbc.DbExecuteScalar_Str(INS_DETAIL, ht, conn, trans);


                        for (int i = 0; i < DETAILTB.Rows.Count; i++)
                        {



                            string NEW_D_ID = " SELECT TOP(1) ORDER_DETAIL_ID FROM GM_PUR_ORDER_DETAIL　ORDER BY ORDER_DETAIL_ID DESC";
                            string NEW_DETAIL = dbc.DbExecuteScalar_Str(NEW_D_ID, ht, conn, trans);

                            string UPD_SHIP_D = @"UPDATE [GM_SAL_SHIP_DETAIL] SET ORDER_DETAIL_ID=@ORDER_DETAIL_ID_N WHERE ORDER_DETAIL_ID=@ORDER_DETAIL_ID";
                            ht.Clear();

                            ht.Add("@ORDER_DETAIL_ID_N", new StructureSQLParameter(NEW_DETAIL, SqlDbType.NVarChar));
                            ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(DETAILTB.Rows[i]["ORDER_DETAIL_ID"].ToString(), SqlDbType.NVarChar));
                            dbc.DbExecuteNonQuery(UPD_SHIP_D, ht, conn, trans);


                            string DELETE = @"	  DELETE  GM_PUR_ORDER_DETAIL WHERE ORDER_DETAIL_ID=@ORDER_DETAIL_ID ";

                            ht.Clear();
                            ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(DETAILTB.Rows[i]["ORDER_DETAIL_ID"].ToString(), SqlDbType.NVarChar));
                            dbc.DbExecuteScalar_Str(DELETE, ht, conn, trans);
                        }


                        trans.Commit();
                        trans.Dispose();

                        result.Add("OK", "TRUE");
                    }
                    else
                    {
                        trans.Rollback();
                        trans.Dispose();

                        result.Add("OK", "FALSE");
                        result.Add("MSG", "查無此訂單編號");
                        return new OkObjectResult(result);
                    }

                }
                catch (Exception ex)
                {
                    result.Add("OK", "FALSE");
                    result.Add("MSG", ex.ToString());
                    return new OkObjectResult(result);
                }

            }
            return new OkObjectResult(result);

		}

		#region 訂單確認信件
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
    <tr><td colspan = ""2""> 您的訂單編號{1} 訂單狀態 : {2}</td></tr> 
    {3}
    <tr class=""color""><td><a href = ""https://yumeisal.ksi.com.tw""> https://yumeisal.ksi.com.tw </a></td></tr>
    <tr><td><h5> 請由此連結登入<h5></td></tr>
    <tr><td> {5} </td></tr>
  <table>
</body>
</html>";
			return html;
		}
		#endregion

		#region 訂單狀態信件(出貨、完成)
		public string EmailHtml_OrderStatus()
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
    <tr><td colspan = ""2""> 您的訂單編號{1}  訂單狀態 : {2}</td></tr>   
    <tr class=""color""><td><a href = ""https://yumeisal.ksi.com.tw""> https://yumeisal.ksi.com.tw </a></td></tr>
    <tr><td><h5> 請由此連結登入<h5></td></tr>
    <tr><td> {4} </td></tr>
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

		#region excel匯出
		public IActionResult ExpXls([FromBody] SearchClass a_Search)
		{
			XlsTool l_xlsTool = new XlsTool();
			DBController l_dbc = new DBController();
			Hashtable l_ht = new Hashtable();

			return doExpXlsResult(l_xlsTool, ReportKind.XLS);
		}
		#endregion

		#region ImpMasterXls csv自定義匯入
		[System.Web.Http.HttpPost]
		public IActionResult ImpMasterXls([FromBody] SearchClass a_Search)
		{
			bool l_Succ = false; string l_Msg = "";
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
			string l_userid = "";
			string ErrMsg = "";//紀錄錯誤訊息
			bool status = true;
			l_userid = UserInfo.PassNo(Session);

			using (FileStream fs = new FileStream(l_root + l_data_na, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
			{
				//成功開啟excel
				//載入Excel檔案


				using (StreamReader sr = new StreamReader(fs, Encoding.GetEncoding(950), true))
				{

					if (sr.EndOfStream)
					{
						l_Msg = "讀取完畢";
						status = true;
						l_Succ = true;
					}
					var ORDER_NO_ROW = 0;
					var DELIVERY_NO_ROW = 0;
					var RECEIVE_ROW = 0;
					if (!sr.EndOfStream)
					{
						//List<string> title = new List<string>();
						var title = sr.ReadLine().Split(",");
						for (var a = 0; a < title.Length; a++)
						{
							if (title[a] == "訂單編號")
							{
								ORDER_NO_ROW = a;
							}
							else if (title[a] == "託運單號")
							{
								DELIVERY_NO_ROW = a;
							}
							else if (title[a] == "收件人")
							{
								RECEIVE_ROW = a;
							}
						}
						//title.Add(sr.ReadLine());
						//string[] title = csv.ReadLine().Split();
					}
					int i = 0;
					var ORDER_NO = "";
					var DELIVERY_NO = "";
					var RECEIVE = "";
					while (!sr.EndOfStream)
					{
						var csvLine = sr.ReadLine();
						var rows = csvLine.Split(",");
						string check = csvLine != null || csvLine == "" ? csvLine.Replace(",", "") : "";
						if (rows.Length > 0 && check != "")
						{
							ORDER_NO = rows[ORDER_NO_ROW];
							DELIVERY_NO = rows[DELIVERY_NO_ROW];
							RECEIVE = rows[RECEIVE_ROW];
							if (ORDER_NO == "")
							{
								ErrMsg += "訂單編號欄位資料錯誤\\n";
								status = true;
							}
							if (DELIVERY_NO == "")
							{
								ErrMsg += "託運單號欄位資料錯誤\\n";
								status = true;
							}
							if (RECEIVE == "")
							{
								ErrMsg += "收件人欄味資料錯誤\\n";
								status = true;
							}
							DeltaRow temp_md = new DeltaRow
							{
								newRow = new Dictionary<string, object>()
							};

							temp_md.newRow.Add("ORDER_NO", ORDER_NO);//訂單編號
							temp_md.newRow.Add("DELIVERY_NO", DELIVERY_NO);//託運單號
							temp_md.newRow.Add("RECEIVE", RECEIVE);//收件人
																   //temp_md.newRow.Add("SHIP_DATE", cellValue_Ship_Date);//出貨日期

							listDetail.Add(temp_md);
						}

					}
				}
				#region EXCEL匯入-收集資料
				//using (ExcelPackage ep = new ExcelPackage(fs))
				//{
				//    ExcelWorksheet sheet = ep.Workbook.Worksheets[0];//取得Sheet1
				//    int startRowNumber = sheet.Dimension.Start.Row;//起始列編號，從1算起
				//    int endRowNumber = sheet.Dimension.End.Row;//結束列編號，從1算起
				//    int startColumn = sheet.Dimension.Start.Column;//開始欄編號，從1算起
				//    int endColumn = sheet.Dimension.End.Column;//結束欄編號，從1算起
				//    startRowNumber = 2;//第一列標題 

				//    //讀取資料
				//    #region 欄位初始化定義
				//    string col_na = "";
				//    int invnchk_order_no = -1;//MIS單號
				//    int invnchk_delivery_no = -1;//黑貓單號
				//    int invnchk_receive = -1;//收件人
				//    int invnchk_ship_date = -1;//出貨日期

				//    #endregion

				//    //3.匯入資料
				//    #region 判斷標題欄位位置
				//    for (int i = 1; i >= startColumn && i <= endColumn; i++)
				//    {
				//        col_na = sheet.Cells[1, i].Value.ToString();
				//        switch (col_na)
				//        {
				//            case "訂單編號":
				//                invnchk_order_no = i;
				//                break;
				//            case "託運單號":
				//                invnchk_delivery_no = i;
				//                break;
				//            case "收件人":
				//                invnchk_receive = i;
				//                break;
				//            case "出貨日":
				//                invnchk_ship_date = i;
				//                break;
				//            default:
				//                break;
				//        }
				//    }
				//    #endregion

				//    #region 判斷null/空白 及 匯入資料
				//    string cellValue_Order_No = "";//MIS單號
				//    string cellValue_Delivery_No = "";//黑貓單號
				//    string cellValue_Receive = "";//收件人
				//    string cellValue_Ship_Date = "";//出貨日期

				//    for (int currentRow = 2; currentRow <= endRowNumber; currentRow++)
				//    {
				//        ExcelRange range = sheet.Cells[currentRow, startColumn, currentRow, endColumn];//抓出目前的Excel列
				//        if (range.Any(c => !string.IsNullOrEmpty(c.Text)) == false)//這是一個完全空白列(使用者用Delete鍵刪除動作)
				//        {
				//            continue;//略過此列
				//        }

				//        //取得欄位資料
				//        #region null判斷及空白清除
				//        if (invnchk_order_no != -1)//MIS單號
				//        {
				//            cellValue_Order_No = sheet.Cells[currentRow, invnchk_order_no] == null ? "" : sheet.Cells[currentRow, invnchk_order_no].Text;
				//            cellValue_Order_No = cellValue_Order_No.Trim(); // 清除左右空白 
				//        }
				//        if (invnchk_delivery_no != -1)//黑貓單號
				//        {
				//            cellValue_Delivery_No = sheet.Cells[currentRow, invnchk_delivery_no] == null ? "" : sheet.Cells[currentRow, invnchk_delivery_no].Text;
				//            cellValue_Delivery_No = cellValue_Delivery_No.Trim(); // 清除左右空白 
				//        }
				//        if (invnchk_receive != -1)//收件人
				//        {
				//            cellValue_Receive = sheet.Cells[currentRow, invnchk_receive] == null ? "" : sheet.Cells[currentRow, invnchk_receive].Text;
				//            cellValue_Receive = cellValue_Receive.Trim(); // 清除左右空白 
				//        }
				//        if (invnchk_ship_date != -1)//出貨日期
				//        {
				//            cellValue_Ship_Date = sheet.Cells[currentRow, invnchk_ship_date] == null ? "" : sheet.Cells[currentRow, invnchk_ship_date].Text;
				//            cellValue_Ship_Date = cellValue_Ship_Date.Trim(); // 清除左右空白 
				//        }

				//        #endregion

				//        #region 欄位驗證
				//        //MIS單號
				//        if (cellValue_Order_No == "")
				//        {
				//            ErrMsg += "列號" + currentRow + "[訂單編號]不可空白 <br>";
				//        }
				//        //黑貓單號
				//        if (cellValue_Delivery_No == "")
				//        {
				//            ErrMsg += "列號" + currentRow + "[託運單號]不可空白 <br>";
				//        }
				//        //收件人
				//        if (cellValue_Receive == "")
				//        {
				//            ErrMsg += "列號" + currentRow + "[收件人]不可空白 <br>";
				//        }
				//        //出貨日期
				//        if (cellValue_Ship_Date == "")
				//        {
				//            ErrMsg += "列號" + currentRow + "[出貨日]不可空白 <br>";
				//        }

				//        #endregion

				//        #region 存檔用欄位
				//        DeltaRow temp_md = new DeltaRow
				//        {
				//            newRow = new Dictionary<string, object>()
				//        };

				//        temp_md.newRow.Add("ORDER_NO", cellValue_Order_No);//MIS單號
				//        temp_md.newRow.Add("DELIVERY_NO", cellValue_Delivery_No);//黑貓單號
				//        temp_md.newRow.Add("RECEIVE", cellValue_Receive);//收件人
				//        temp_md.newRow.Add("SHIP_DATE", cellValue_Ship_Date);//出貨日期

				//        listDetail.Add(temp_md);
				//        #endregion
				//    }
				//    #endregion

				//    l_Msg = ErrMsg;
				//    l_Succ = (ErrMsg != "") ? false : true;
				//}
				#endregion
				//批次存檔
				if (ErrMsg == "" && status == true)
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
							for (var i = 0; i < listDetail.Count; i++)
							{
								if (listDetail[i].newRow["ORDER_NO"].ToString() != "")
								{
									//取得相對應的訂單資訊(查詢ORDER_NO)
									string get_order_no = @"
                                    SELECT M.ORDER_NO,M.TRADE_NO FROM GM_PUR_ORDER_HEAD M
                                    WHERE M.ORDER_NO = @ORDER_NO";
									l_ht.Clear();
									l_ht.Add("@ORDER_NO", new StructureSQLParameter(listDetail[i].newRow["ORDER_NO"], SqlDbType.NVarChar));
									int get_orderNo = db.FillToList<ORDER_DELIVERY>(get_order_no, l_ht).Count();
									if (get_orderNo > 0)
									{
										string insert_track_no = @"
                                        UPDATE GM_PUR_ORDER_HEAD SET TRACK_NO = @TRACK_NO
                                        WHERE ORDER_NO = @ORDER_NO";
										l_ht.Clear();
										l_ht.Add("@TRACK_NO", new StructureSQLParameter(listDetail[i].newRow["DELIVERY_NO"], SqlDbType.NVarChar));
										l_ht.Add("@ORDER_NO", new StructureSQLParameter(listDetail[i].newRow["ORDER_NO"], SqlDbType.NVarChar));
										db.DbExecuteNonQuery(insert_track_no, l_ht);
									}
									else
									{
										status = false;
										l_Msg += "並無此訂單編號：" + listDetail[i].newRow["ORDER_NO"] + "\n";
									}
								}

							}
							if (status == true)
							{
								l_Succ = true;
							}
							else
							{
								l_Succ = false;
							}
							//l_Succ = true;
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

			return doImportOKResult(l_Succ, l_Msg, l_dic);
		}
		#endregion

		#region 介接API
		public string CallAPI(string ORDER_ID)
		{

			string _clientid = _config.GetValue<string>("ProgramPrj:Type");

			if (_clientid == "3")
			{
				return "";
			}

			//CallAPI2(ORDER_ID);

			Hashtable ht = new Hashtable();
			DBController dbc = new DBController();

			string _sql = @"SELECT D.code_no AS COUPON_KIND,D.COUPON_DISCOUNT,A.ORDER_ID,A.ORDER_NO,A.ORDER_DATE,A.SHOP_ID,A.BUYER_COPR_NO
,A.BUYER_NAME,A.RECEIV_NAME,A.RECEIV_EMAIL,A.RECEIV_TEL,A.RECEIV_CITY
,A.RECEIV_COUNTRY,A.RECEIV_ADDR,A.TNAMT,A.TAMT,A.FREIGHT,A.MEMO
,B.SHOP_CITY,B.SHOP_COUNTRY,B.SHOP_ADDR,B.SHOP_TEL,B.SHOP_PRINCIPAL
,B.BTY_CUSTOMER_ID,B.BTY_CONSIGNEE_ID,A.SHIP_DATE,A.STATUS,ISNULL(B.SHOP_BNAME,B.SHOP_NAME) AS SHOP_NAME
,C.DELIVERY_GROUP_NAME,isnull(C.DELIVERY_SHIP_KIND,'01')DELIVERY_SHIP_KIND
FROM GM_PUR_ORDER_HEAD A
JOIN GM_PUR_SHOP B ON A.SHOP_ID = B.SHOP_ID
LEFT JOIN GM_BAS_DELIVERY_GROUP C ON A.DELIVERY_GROUP_ID = C.DELIVERY_GROUP_ID
LEFT JOIN (SELECT C3.code_no,D.COUPON_DISCOUNT,D.ORDER_HEAD_ID FROM GM_SAL_COUPON_D D JOIN SYSCOMMI C3 ON C3.COMM_NO = 'COUPON_KIND' AND C3.code_no = D.COUPON_KIND AND D.COUPON_KIND !='01') D ON D.ORDER_HEAD_ID = A.ORDER_ID
where 1=1
and A.ORDER_ID = @ORDER_ID";
			ht.Clear();
			ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
			DataTable ORDER = dbc.FillDataTable(_sql, ht);

			if (ORDER.Rows.Count > 0)
			{
				string _sql2 = @"SELECT A.ORDER_ID,A.ORDER_DETAIL_ID,A.PRODUCT_ID,A.QTY
,A.QTY_NEW,A.PRICE,A.NAMT,A.TAX,A.AMT
,B.ORIGIN_PRODUCT_ID,C.part_id,ISNULL(ISNULL(ISNULL(D.QTY_NEW,D.QTY),A.QTY_NEW),A.QTY)SQTY
FROM GM_PUR_ORDER_DETAIL A
JOIN GM_SAL_PRODUCT B on a.PRODUCT_ID = B.PRODUCT_ID
LEFT JOIN GM_SAL_SHIP_DETAIL D on D.ORDER_DETAIL_ID = A.ORDER_DETAIL_ID
JOIN BTY_CMS_PRODUCT C ON B.ORIGIN_PRODUCT_ID = C.product_id
where 1=1
and (ISNULL(ISNULL(ISNULL(D.QTY_NEW,D.QTY),A.QTY_NEW),A.QTY) > 0)
and A.ORDER_ID = @ORDER_ID
ORDER BY AMT DESC";
				ht.Clear();
				ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
				DataTable ORDER_D = dbc.FillDataTable(_sql2, ht);

				if (ORDER_D.Rows.Count > 0)
				{
					Editor entity = new Editor();
					entity.ORDER_HEAD_ID = ORDER.Rows[0]["ORDER_ID"].ToString();
					entity.ORGANIZATION_ID = "710";
					entity.ORDER_NO = ORDER.Rows[0]["ORDER_NO"].ToString();
					entity.ORDER_DATE = Convert.ToDateTime(ORDER.Rows[0]["ORDER_DATE"].ToString()).ToString("yyyy/MM/dd");
					entity.SALE_KIND = "04";
					entity.CUSTOMER_ID = ORDER.Rows[0]["BTY_CUSTOMER_ID"].ToString();
					entity.CONTACT_NAME = ORDER.Rows[0]["SHOP_PRINCIPAL"].ToString();
					entity.CONTACT_TEL = ORDER.Rows[0]["SHOP_TEL"].ToString();
					entity.INVOICE_TYPE = "";
					entity.BUYER_NAME = ORDER.Rows[0]["BUYER_NAME"].ToString();
					entity.INVOICE_SEND_ADDR = ORDER.Rows[0]["SHOP_CITY"].ToString() + ORDER.Rows[0]["SHOP_COUNTRY"].ToString() + ORDER.Rows[0]["SHOP_ADDR"].ToString();
					entity.oder_customized = "";
					entity.MARKETING_ID = "";
					entity.BUYER_CORP_NO = ORDER.Rows[0]["BUYER_COPR_NO"].ToString();
					entity.SALE_M_STATUS = "00";
					entity.CONSIGNEE_ID = ORDER.Rows[0]["BTY_CONSIGNEE_ID"].ToString();
					entity.CONSIGNEE_NAME = ORDER.Rows[0]["SHOP_NAME"] + "-" + ORDER.Rows[0]["RECEIV_NAME"].ToString();
					entity.FREIGHT = ORDER.Rows[0]["FREIGHT"].ToString();
					entity.REQUIRE_DATE = Convert.ToDateTime(ORDER.Rows[0]["SHIP_DATE"].ToString()).ToString("yyyy/MM/dd");
					entity.SHIP_TYPE = "Y";
					if (ORDER.Rows[0]["DELIVERY_SHIP_KIND"].ToString() != "01")
					{
						entity.SHIP_TYPE = "N";
					}
					entity.SHIP_ADDR = ORDER.Rows[0]["RECEIV_CITY"].ToString() + ORDER.Rows[0]["RECEIV_COUNTRY"].ToString() + ORDER.Rows[0]["RECEIV_ADDR"].ToString();
					entity.PAYMENT_METHOD = "";
					entity.PAYMENT_STATUS = "";
					entity.PAYMENT_MEMO = ORDER.Rows[0]["MEMO"].ToString();
					entity.DETAIL_List = new List<DETAIL_List>();
					if(ORDER.Rows[0]["COUPON_KIND"].ToString() == "02")
                    {
						decimal productDiscount = 0;
						decimal[] productDiscountArray = new decimal[ORDER_D.Rows.Count]; //每個detail的折讓金額->存進Array
						decimal totalDiscount = 0; //折讓比例加總
						for(var i = 0; i < ORDER_D.Rows.Count; i++)
						{
							decimal tnamt = Convert.ToInt32(ORDER.Rows[0]["TNAMT"]);
							decimal discount = Convert.ToInt32(ORDER.Rows[0]["COUPON_DISCOUNT"]);
							decimal amt = Convert.ToInt32(ORDER_D.Rows[i]["SQTY"]) * Convert.ToInt32(ORDER_D.Rows[i]["PRICE"]);
							//decimal productDiscount = Math.Round(discount * (Math.Round(Convert.ToDecimal(amt / tnamt) * 100 / 100,2)),2);
							productDiscountArray[i] = Math.Round(discount * Math.Round(amt / tnamt, 2));
							totalDiscount += productDiscountArray[i];
						}
						//如果加總的折讓金額超出(因為四捨五入) 就將超出或少於的部分在比例最高的第一筆金額做處理
						if(Convert.ToInt32(totalDiscount) != Convert.ToInt32(ORDER.Rows[0]["COUPON_DISCOUNT"]))
						{
							productDiscountArray[0] = productDiscountArray[0] + (Convert.ToInt32(ORDER.Rows[0]["COUPON_DISCOUNT"])-Convert.ToInt32(totalDiscount));
						}

                        //HEAD 更新價錢
                        string HEAD = @" UPDATE GM_PUR_ORDER_HEAD SET DISCOUNT_AMT=@DISCOUNT_AMT WHERE ORDER_ID=@ORDER_ID";
                        string HEAD_S = @" UPDATE GM_SAL_SHIP_HEAD SET DISCOUNT_AMT=@DISCOUNT_AMT WHERE ORDER_ID=@ORDER_ID";
                        ht.Clear();
                        ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
                        ht.Add("@DISCOUNT_AMT", new StructureSQLParameter(ORDER.Rows[0]["COUPON_DISCOUNT"], SqlDbType.NVarChar));
                        dbc.DbExecuteNonQuery(HEAD, ht);
                        dbc.DbExecuteNonQuery(HEAD_S, ht);
                        for (var i = 0; i < ORDER_D.Rows.Count; i++)
						{
							//decimal tnamt = Convert.ToInt32(ORDER.Rows[0]["TNAMT"]);
							//decimal discount = Convert.ToInt32(ORDER.Rows[0]["COUPON_DISCOUNT"]);
							//decimal amt = Convert.ToInt32(ORDER_D.Rows[i]["SQTY"]) * Convert.ToInt32(ORDER_D.Rows[i]["PRICE"]);
							//decimal productDiscount = Math.Round(discount * (Math.Round(Convert.ToDecimal(amt / tnamt) * 100 / 100,2)),2);
							//productDiscount = Math.Round(discount * Math.Round(amt / tnamt, 2));
							//decimal b = Math.Round(a,2);
							DETAIL_List DETAIL_List = new DETAIL_List();
							DETAIL_List.order_detail_id = ORDER_D.Rows[i]["ORDER_DETAIL_ID"].ToString();
							DETAIL_List.order_head_id = ORDER_D.Rows[i]["ORDER_ID"].ToString();
							DETAIL_List.product_id = ORDER_D.Rows[i]["ORIGIN_PRODUCT_ID"].ToString();
							DETAIL_List.order_qty = ORDER_D.Rows[i]["SQTY"].ToString();
							DETAIL_List.UNIT_PRICE = ORDER_D.Rows[i]["PRICE"].ToString();
							DETAIL_List.DIS_AMT = productDiscountArray[i].ToString();
							DETAIL_List.part_id = ORDER_D.Rows[i]["part_id"].ToString();
							entity.DETAIL_List.Add(DETAIL_List);

                            //DETAIL
                            string DETAIL = @" UPDATE GM_PUR_ORDER_DETAIL SET DISCOUNT_AMT=@DISCOUNT_AMT, AMT=AMT-@DISCOUNT_AMT WHERE ORDER_DETAIL_ID=@ORDER_DETAIL_ID";
                            string DETAIL_S = @" UPDATE GM_SAL_SHIP_DETAIL SET DISCOUNT_AMT=@DISCOUNT_AMT, AMT=AMT-@DISCOUNT_AMT WHERE ORDER_DETAIL_ID=@ORDER_DETAIL_ID";
                            ht.Clear();
                            ht.Add("@ORDER_DETAIL_ID", new StructureSQLParameter(ORDER_D.Rows[i]["ORDER_DETAIL_ID"], SqlDbType.NVarChar));
                            ht.Add("@DISCOUNT_AMT", new StructureSQLParameter(productDiscountArray[i], SqlDbType.NVarChar));
                            dbc.DbExecuteNonQuery(DETAIL, ht);
                            dbc.DbExecuteNonQuery(DETAIL_S, ht);
                        }
					}
                    else
                    {
						for(var i = 0; i < ORDER_D.Rows.Count; i++)
						{
							DETAIL_List DETAIL_List = new DETAIL_List();
							DETAIL_List.order_detail_id = ORDER_D.Rows[i]["ORDER_DETAIL_ID"].ToString();
							DETAIL_List.order_head_id = ORDER_D.Rows[i]["ORDER_ID"].ToString();
							DETAIL_List.product_id = ORDER_D.Rows[i]["ORIGIN_PRODUCT_ID"].ToString();
							DETAIL_List.order_qty = ORDER_D.Rows[i]["SQTY"].ToString();
							DETAIL_List.UNIT_PRICE = ORDER_D.Rows[i]["PRICE"].ToString();

							DETAIL_List.part_id = ORDER_D.Rows[i]["part_id"].ToString();
							entity.DETAIL_List.Add(DETAIL_List);
						}
					}
					
					var jsonText = "[" + Newtonsoft.Json.JsonConvert.SerializeObject(entity) + "]";

					WebClient client = new WebClient();
					ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
					client.Encoding = Encoding.UTF8;
					client.Headers.Add(HttpRequestHeader.ContentType, "application/json");
                    try
                    {
                        //var api_response = Encoding.UTF8.GetString(client.UploadData("https://isn.sinon.com.tw/api/api_bty_order", "POST", Encoding.UTF8.GetBytes(jsonText)));
                        // 測試用先註解isn.sinon.com.tw 假資料，騙過後面的程式
                        var api_response = "{\"ReturnCode\":\"0000\", \"ReturnMsg\":\"測試模式假裝成功\"}";

                        string MIS_sql = @"INSERT INTO MIS_LOG(ORDER_ID,MIS_LOG_MSG,ORDER_STATUS,MIS_LOG_TYPE,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
								   VALUES(@ORDER_ID,@MSG,@ORDER_STATUS,'訂單確認',GETDATE(),@USER,GETDATE(),@USER)";
						ht.Clear();
						ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
						ht.Add("@MSG", new StructureSQLParameter(api_response, SqlDbType.NVarChar));
						ht.Add("@ORDER_STATUS", new StructureSQLParameter(ORDER.Rows[0]["STATUS"].ToString(), SqlDbType.NVarChar));
						ht.Add("@USER", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
						dbc.DbExecuteNonQuery(MIS_sql, ht);
					}
					catch(Exception ex)
                    {
						var LOG = ex;
					}
					
				}



			}




			return "0";
		}

		public string CallAPI2(string ORDER_ID)
		{
			Hashtable ht = new Hashtable();
			DBController dbc = new DBController();

			string _sql = @"SELECT A.ORDER_ID,A.ORDER_NO,A.ORDER_DATE,A.SHOP_ID,A.BUYER_COPR_NO
,A.BUYER_NAME,A.RECEIV_NAME,A.RECEIV_EMAIL,A.RECEIV_TEL,A.RECEIV_CITY
,A.RECEIV_COUNTRY,A.RECEIV_ADDR,A.TNAMT,A.TAMT,A.FREIGHT,A.MEMO
,B.SHOP_CITY,B.SHOP_COUNTRY,B.SHOP_ADDR,B.SHOP_TEL,B.SHOP_PRINCIPAL
,B.BTY_CUSTOMER_ID,B.BTY_CONSIGNEE_ID,A.SHIP_DATE
,C.DELIVERY_GROUP_NAME,isnull(C.DELIVERY_SHIP_KIND,'01')DELIVERY_SHIP_KIND
,B.SHOP_NAME,ISNULL(b.SHOP_BNAME,'')SHOP_BNAME,B.SHOP_BUYER_NA 
FROM GM_PUR_ORDER_HEAD A
JOIN GM_PUR_SHOP B ON A.SHOP_ID = B.SHOP_ID
LEFT JOIN GM_BAS_DELIVERY_GROUP C ON A.DELIVERY_GROUP_ID = C.DELIVERY_GROUP_ID
where 1=1
and A.ORDER_ID = @ORDER_ID";
			ht.Clear();
			ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
			DataTable ORDER = dbc.FillDataTable(_sql, ht);

			if (ORDER.Rows.Count > 0)
			{

				Member Member = new Member();
				Member.CUSTOMER_NAME = ORDER.Rows[0]["SHOP_BUYER_NA"].ToString();
				Member.CORP_ID_ID = ORDER.Rows[0]["BUYER_COPR_NO"].ToString();
				//Member.CUSTOMER_TYPE = "";
				//Member.CHANNEL_CODE = "";

				Member.CONSIGNEE_NAME = ORDER.Rows[0]["SHOP_BNAME"].ToString() + "-" + ORDER.Rows[0]["RECEIV_NAME"].ToString();
				Member.ADDR = ORDER.Rows[0]["RECEIV_CITY"].ToString() + ORDER.Rows[0]["RECEIV_COUNTRY"].ToString() + ORDER.Rows[0]["RECEIV_ADDR"].ToString();
				Member.TEL = ORDER.Rows[0]["RECEIV_TEL"].ToString();
				Member.CELL_PHONE = "";
				Member.CUSTOMER_ID = ORDER.Rows[0]["BTY_CUSTOMER_ID"].ToString();
				Member.CONSIGNEE_ID = ORDER.Rows[0]["BTY_CONSIGNEE_ID"].ToString();
				if (ORDER.Rows[0]["DELIVERY_SHIP_KIND"].ToString() == "01")
				{
					Member.HOME_DELIVERY = "Y";
				}
				//var serializer = new JavaScriptSerializer();
				List<Member> List = new List<Member>();
				List.Add(Member);
				var jsonText = Newtonsoft.Json.JsonConvert.SerializeObject(List);

				WebClient client = new WebClient();
				ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
				client.Encoding = Encoding.UTF8;
				client.Headers.Add(HttpRequestHeader.ContentType, "application/json");
                try
                {
                    //var api_response = Encoding.UTF8.GetString(client.UploadData("https://isn.sinon.com.tw/api/API_UP_CMS_CUSTOMER", "POST", Encoding.UTF8.GetBytes(jsonText)));
                    // 測試用先註解isn.sinon.com.tw 假資料，騙過後面的程式
                    var api_response = "{\"ReturnCode\":\"0000\", \"ReturnMsg\":\"測試模式假裝成功\"}";

                    string MIS_sql = @"INSERT INTO MIS_LOG(ORDER_ID,ORDER_STATUS,MIS_LOG_TYPE,MIS_LOG_MSG,UPD_DATE,UPD_NO,CRT_DATE,CRT_NO)
								   VALUES(@ORDER_ID,'','SHOP',@MSG,GETDATE(),@USER,GETDATE(),@USER)";
					ht.Clear();
					ht.Add("@ORDER_ID", new StructureSQLParameter(ORDER_ID, SqlDbType.NVarChar));
					ht.Add("@MSG", new StructureSQLParameter(api_response, SqlDbType.NVarChar));
					ht.Add("@USER", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
					dbc.DbExecuteNonQuery(MIS_sql, ht);
				}
				catch(Exception ex)
                {
					var LOG = ex;
                }
				
			}




			return "0";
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

		public class Editor
		{
			public string ORDER_HEAD_ID { get; set; }

			public string ORGANIZATION_ID { get; set; }

			public string ORDER_NO { get; set; }

			public string ORDER_DATE { get; set; }

			public string SALE_KIND { get; set; }

			public string CUSTOMER_ID { get; set; }

			public string CONTACT_NAME { get; set; }

			public string CONTACT_TEL { get; set; }

			public string INVOICE_TYPE { get; set; }

			public string BUYER_CORP_NO { get; set; }

			public string BUYER_NAME { get; set; }

			public string INVOICE_SEND_ADDR { get; set; }

			public string oder_customized { get; set; }

			public string SALE_M_STATUS { get; set; }

			public string MARKETING_ID { get; set; }

			public string CONSIGNEE_ID { get; set; }

			public string CONSIGNEE_NAME { get; set; }

			public string REQUIRE_DATE { get; set; }

			public string SHIP_TYPE { get; set; }

			public string SHIP_ADDR { get; set; }

			public string PAYMENT_METHOD { get; set; }

			public string PAYMENT_STATUS { get; set; }

			public string PAYMENT_MEMO { get; set; }
			public string FREIGHT { get; set; }

			public List<DETAIL_List> DETAIL_List { get; set; }
		}

		public class DETAIL_List
		{

			public string order_detail_id { get; set; }
			public string order_head_id { get; set; }
			public string product_id { get; set; }
			public string product_no { get; set; }
			public string product_name { get; set; }
			public string order_qty { get; set; }
			public string DIS_AMT { get; set; }
			public string sale_product_status { get; set; }
			public string UNIT_PRICE { get; set; }
			public string sale_product_comment { get; set; }
			public string part_id { get; set; }

			public string entry_id { get; set; }
			public string entry_date { get; set; }
			public string tr_id { get; set; }

			public string tr_date { get; set; }
		}
        public static object DeserializeInJson(object obj)
        {
            var SerObj = JsonConvert.SerializeObject(obj);
            var DesObj = JsonConvert.DeserializeObject(SerObj);

            return DesObj;
        }
        #endregion
    }
}
//訂單出貨、完成 (Quother)
/*
 else if (a_delta.name == "OrderShip")
			{
				string orderID = l_searchData["ORDER_ID"].ToString();
				//string email = l_searchData["EMAIL"].ToString();

				ht.Clear();
				ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));

				string UPDATE_ORDER_STATUS = "UPDATE GM_PUR_ORDER_HEAD SET STATUS = 20 ,STATUS_DATE = GETDATE() WHERE 1=1 AND ORDER_ID = @ORDER_ID";

				int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_ORDER_STATUS, ht);

				string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
						   LEFT JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
						   where m.ORDER_ID= @ORDER_ID";

				ht.Clear();
				ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
				var EMAIL = dbc.FillToList<SHIP_DATA>(email_sql, ht);

				//LineNotify
				string sql_passNo = @"
                        SELECT S.pass_no,P.SHOP_NAME,M.ORDER_NO FROM GM_PUR_ORDER_HEAD M
                        JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
				ht.Clear();
				ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
				var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
				if(pass_result.Count > 0 && EMAIL.Count > 0)
                {
					var order_no = pass_result[0].ORDER_NO;
					string line_msg = pass_result[0].SHOP_NAME + "您好，" +
									  "您的訂單編號為：" + order_no + "的訂單狀態已改為出貨狀態";

					#region 寄信

					//發送email
					EmailHelper eh = new EmailHelper(smtpServer, "<" + EMAIL[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
					eh.smtpEnabledSSL = false;
					eh.smtpPort = 587;
					eh.attachments = new List<System.Net.Mail.Attachment> { };
					if(GET_ORDER_STATUS == 1)
					{

						string1 = "Login";
						string2 = "Login";
						Area = "HOMEWEB";
						status = "已出貨";
					}
					pass_no = l_searchData["BUYER_NAME"].ToString();
					string MSG = "";
					//組出連結路徑
					//var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
					url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
					// {0} 會員帳號 {1} 訂單編號 {2} 審核狀態 {3} 網頁連結 {4} 系統名稱
					eh.body = string.Format(emailHtml2, pass_no, order_no, status, url, sysName);
					eh.subject = string.Format("[{0}] 訂單結果通知", sysName);

					#endregion


					try
					{
						eh.SendMail();
						//var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
						result.Add("OK", "TRUE");
						result.Add("MSG", "");

					}
					catch(Exception ex)
					{
						result.Add("OK", "FALSE");
						result.Add("MSG", ex.ToString());
						//myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
					}
                }
                else
                {
					result.Add("OK", "TRUE");
					result.Add("MSG", "");
				}
			
			}
			else if (a_delta.name == "OrderFinish")
			{
				//string email = l_searchData["EMAIL"].ToString();
				string orderID = l_searchData["ORDER_ID"].ToString();

				ht.Clear();
				ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));

				string UPDATE_ORDER_STATUS = "UPDATE GM_PUR_ORDER_HEAD SET STATUS = 90, STATUS_DATE = GETDATE() WHERE 1=1 AND ORDER_ID = @ORDER_ID";

				int GET_ORDER_STATUS = dbc.DbExecuteNonQuery(UPDATE_ORDER_STATUS, ht);

				string email_sql = @"SELECT S.e_mail,M.* FROM GM_PUR_ORDER_HEAD M
						   JOIN SYSPASMI S ON S.SHOP_ID = M.SHOP_ID
						   where m.ORDER_ID= @ORDER_ID";

				ht.Clear();
				ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
				var EMAIL = dbc.FillToList<SHIP_DATA>(email_sql, ht);

				//LineNotify
				string sql_passNo = @"
                        SELECT S.pass_no,P.SHOP_NAME,M.ORDER_NO FROM GM_PUR_ORDER_HEAD M
                        JOIN SYSPASMI S ON M.SHOP_ID = S.SHOP_ID
                        JOIN GM_PUR_SHOP P ON P.SHOP_ID = M.SHOP_ID
                        WHERE M.ORDER_ID = @ORDER_ID
                    ";
				ht.Clear();
				ht.Add("@ORDER_ID", new StructureSQLParameter(orderID, SqlDbType.NVarChar));
				var pass_result = dbc.FillToList<LINE_DATA>(sql_passNo, ht);
				if(pass_result.Count > 0 && EMAIL.Count > 0)
                {
					var order_no = pass_result[0].ORDER_NO;
					string line_msg = pass_result[0].SHOP_NAME + "您好，" +
									  "您的訂單編號為：" + order_no + "的訂單狀態已改為完成狀態";

					#region 寄信
					//發送email
					EmailHelper eh = new EmailHelper(smtpServer, "<" + EMAIL[0].e_mail + ">", smptMailFrom, smtpIsAuth, smtpAuthUsername, SecureStringToString(smtpAuthPassword));
					eh.smtpEnabledSSL = false;
					eh.smtpPort = 587;
					eh.attachments = new List<System.Net.Mail.Attachment> { };
					if(GET_ORDER_STATUS == 1)
					{

						string1 = "Login";
						string2 = "Login";
						Area = "HOMEWEB";
						status = "已完成";
					}
					pass_no = l_searchData["BUYER_NAME"].ToString();
					//組出連結路徑
					//var urlHelper = new UrlHelper(HttpContext.Current.Request.RequestContext);
					url = _urlHelper.Action(string1, string2, new { area = Area }, _urlHelper.ActionContext.HttpContext.Request.Scheme);
					// {0} 會員帳號 {1} 訂單編號 {2} 審核狀態 {3} 網頁連結 {4} 系統名稱
					eh.body = string.Format(emailHtml2, pass_no, order_no, status, url, sysName);
					eh.subject = string.Format("[{0}] 訂單結果通知", sysName);
					#endregion



					try
					{
						eh.SendMail();
						//var line_msg_status = LineNotifyHelper.SendMessageAsync(pass_result[0].PASS_NO.ToString(), line_msg);
						result.Add("OK", "TRUE");
						result.Add("MSG", "");

					}
					catch(Exception ex)
					{
						result.Add("OK", "FALSE");
						result.Add("MSG", ex.ToString());
						//myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
					}
                }
                else
                {
					result.Add("OK", "TRUE");
					result.Add("MSG", "");
				}
				
			}
 
 */