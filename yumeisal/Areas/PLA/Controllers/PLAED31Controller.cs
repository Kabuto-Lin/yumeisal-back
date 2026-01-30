/* 
  程式名稱: 手動產生訂單
  系統代號: PLAED31
  作    者: 廖才智
  日    期: 2023/03/01
  異動記錄:
  Date        PG         Memo
  ---------   ---------  -------------------------
UPDATE PG/DATE: 家弘/2026.01.13
    UPD_DESC: 增修配送方式為多選，並修改運費計算邏輯，新增合併出貨運費計算，修改訂單總金額計算邏輯，
			  調整相關SQL資料型態為decimal以符合金額計算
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
using System.Data.SqlClient;
using yumeisal.Services;
using FastReport.Data;
using static iTextSharp.text.pdf.AcroFields;
using OfficeOpenXml.FormulaParsing.Excel.Functions.Database;

namespace yumeisal.Areas.PLA.Controllers
{
	[Area(nameof(PLA))]
	public class PLAED31Controller : Controller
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
			HashSet<NavBtn> navBtns = UserPermissions.SetButtons(insert: false, delete: false, save: false, search: false, copy: false, print: false, expXls: false, expDetailXls: false, xls: false);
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

	public class apiPLAED31Controller : MasterApiController, IApiController.MD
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
				WHERE 1=1 AND M.IS_ON = '1'   
				AND ISNULL(M.DEL_CD,0) <> 1
				ORDER BY M.PRODUCT_NO"

			);//商品剩餘庫存

			this.addOpData("PRODUCT_TYPE_LIST", @"
                select M.PRODUCT_TYPE_ID [KEY],M.PRODUCT_TYPE_NAME [DESC]
from GM_SAL_PRODUCT_TYPE M"

);//商品剩餘庫存

			this.addOpData("PRODUCT_GROUP_LIST", @"
                SELECT M.PRODUCT_GROUP_ID [KEY]
,M.PRODUCT_GROUP_NAME [DESC]
FROM GM_SAL_PRODUCT_GROUP M
WHERE 1=1 
AND ISNULL(M.DEL_CD,0) <> 1
ORDER BY M.PRODUCT_GROUP_NO");

			this.addOpData("SHOP_ID", "SELECT S4.SHOP_ID AS [KEY] , S4.SHOP_BNAME AS [DESC] ,S4.PRODUCT_GROUP_ID FROM GM_PUR_SHOP S4 WHERE 1=1 AND CRT_NO = '手打單' AND( S4.STATUS <> '0' OR S4.STATUS IS NULL) ORDER BY S4.SHOP_ID");
			this.addOpData("COUPON_LIST", @" SELECT '--請選擇--' AS [DESC], '' AS [KEY] ,0 AS DISCOUNT,0 AS DAYS UNION
SELECT CONCAT(SUBSTRING(S1.CODE_TXT,1,1),'_',M.COUPON_NAME,'_',M.COUPON_DISCOUNT) AS[DESC],

  CAST(M.COUPON_ID AS NVARCHAR) AS [KEY],
  M.COUPON_DISCOUNT AS DISCOUNT,
 DATEDIFF(DAY,M.COUPON_DATE+M.COUPON_DAYS,GETDATE()) DAYS
                --M.*,
                --S1.CODE_TXT AS COUPON_KIND_TXT,
				--S2.CODE_TXT AS COUPON_TYPE_TXT,
                --S3.CODE_TXT AS STATUS_TXT,
				--CONVERT(NVARCHAR,M.COUPON_DATE,111) AS COUPON_DATE_111,
				--CONVERT(NVARCHAR,M.COUPON_BDATE,111) AS COUPON_BDATE_111,
				--CONVERT(NVARCHAR,M.COUPON_EDATE,111) AS COUPON_EDATE_111
                FROM GM_SAL_COUPON M
				LEFT JOIN SYSCOMMI S1 ON S1.CODE_NO = M.COUPON_KIND AND S1.COMM_NO = 'COUPON_KIND'
				LEFT JOIN SYSCOMMI S2 ON S2.CODE_NO = M.COUPON_TYPE AND S2.COMM_NO = 'COUPON_TYPE'
                LEFT JOIN SYSCOMMI S3 ON S3.CODE_NO = M.STATUS AND S3.COMM_NO = 'COUPON_STATUS'
                WHERE 1=1
                AND M.DEL_CD = '1' 
				 AND M.DEL_CD = '1' AND DATEDIFF(DAY,M.COUPON_DATE,GETDATE()) <= 7
				AND ( (COUPON_DAYS is null   AND DATEDIFF(DAY,M.COUPON_EDATE,GETDATE()) <=0) 
				OR(COUPON_DAYS is not null AND DATEDIFF(DAY,M.COUPON_DATE+M.COUPON_DAYS,GETDATE())<=0))
				AND (COUPON_KIND='02' OR COUPON_KIND='03')
                ORDER BY [KEY] ");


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
			Dictionary<string, object> result = new Dictionary<string, object>();

			SeqNumService SeqNumService = new SeqNumService();

			if (a_delta.name == "GetTable")
			{
				var PRODUCT_GROUP_ID = l_searchData["PRODUCT_GROUP_ID"].ToString();
				//string date_simple = "2022-06-21";
				string sql = "";

				sql = @"SELECT  M.PRODUCT_GROUP_ID
                            ,M.PRODUCT_GROUP_D_ID
                            ,M.PRODUCT_ID
                            ,M.QUANTITY
                            ,M.PRICE
                            ,M.SORT
                            ,M.ON_SALE_DATE
                            ,M.ON_SALE_DATE_B
                            ,M.ON_SALE_DATE_E
                            ,M.ORIGIN_QUANTITY,M1.SHIP_TYPE
                            ,ISNULL(M.IS_SPEC,'N')IS_SPEC
                            ,CASE ISNULL(M.IS_ON,'N') WHEN 'N' THEN 'N' WHEN '0' THEN 'N' ELSE 'Y' END AS IS_ON
                            ,M.UPD_DATE
                            ,M.CRT_NO
                            ,M.CRT_DATE
                            ,M.UPD_NO
							,M1.PRODUCT_NAME,M1.DISPLAY_NAME,M1.PRODUCT_NO,M1.UNIT,M1.SPEC,M2.PRODUCT_TYPE_NAME
                            ,M1.PRODUCT_TYPE,0 QTY
                            FROM GM_SAL_PRODUCT_GROUP_DETAIL M
							JOIN GM_SAL_PRODUCT M1 ON M.PRODUCT_ID = M1.PRODUCT_ID
							LEFT JOIN GM_SAL_PRODUCT_TYPE M2 ON M1.PRODUCT_TYPE = M2.PRODUCT_TYPE_ID
                            WHERE 1=1 AND ISNULL(M1.DEL_CD,0) <> 1
                            AND M.PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID
                            ORDER BY ISNULL(CAST(M.SORT AS INT),-999) ";
				ht.Clear();
				ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(PRODUCT_GROUP_ID, SqlDbType.NVarChar));

				DataTable l_dt = dbc.FillDataTable(sql, ht);


				result.Add("result", l_dt);

				return new OkObjectResult(JsonConvert.SerializeObject(result));
			}

			if (a_delta.name == "doExportGrid2")
			{
				SqlConnection conn = new SqlConnection();
				conn.ConnectionString = dbc.ConnStr;
				SqlCommand Sql_cmd = conn.CreateCommand();
				conn.Open();
				SqlTransaction trans;
				trans = conn.BeginTransaction();
				Sql_cmd.Connection = conn;
				Sql_cmd.Transaction = trans;

                // 1. 變數定義改為 decimal
                decimal TNAMT = 0;
                decimal FREIGHT = 0; 
                decimal TAMT = 0;
                string SHOP_ID = a_delta.oldRow["SHOP_ID"].ToString();
                string MEMO = a_delta.oldRow["MEMO"].ToString();

                Newtonsoft.Json.JsonSerializerSettings settings = new Newtonsoft.Json.JsonSerializerSettings
				{
					TypeNameHandling = TypeNameHandling.All //Any value except TypeNameHandling.None isvulnerable
				};

                #region 發送優惠券
                //string coupon_name = l_searchData["COUPON_NAME"].ToString();
                //string coupon_id = l_searchData["COUPON_ID"].ToString();
                //string coupon_kind = l_searchData["COUPON_KIND"].ToString();
                //string coupon_type = l_searchData["COUPON_TYPE"].ToString();
                //string shop_id = l_searchData["SHOP_ID"].ToString();
                //string send_date = l_searchData["SEND_DATE"].ToString();
                //string coupon_bdate = l_searchData["COUPON_BDATE"].ToString();
                //string coupon_edate = l_searchData["COUPON_EDATE"].ToString();
                //string coupon_discount = "0";

                //var coupon_no = SeqNumService.getSeqNum("SP_SYS_SEQ", "ksi", "PLA", "GM_SAL_COUPON_D", "COUPON_NO").FirstOrDefault().Value;

                //    string send_sql = @"INSERT INTO GM_SAL_COUPON_D
                //                             (COUPON_ID , COUPON_NO , SHOP_ID , SEND_DATE , COUPON_KIND , COUPON_TYPE , COUPON_BDATE , COUPON_EDATE , COUPON_DISCOUNT , STATUS , FLAG , UPD_DATE , UPD_NO , CRT_DATE , CRT_NO)
                //                            VALUES
                //                             (@COUPON_ID , @COUPON_NO , @SHOP_ID , @SEND_DATE , @COUPON_KIND , @COUPON_TYPE , @COUPON_BDATE , @COUPON_EDATE , @COUPON_DISCOUNT , @STATUS , @FLAG , @UPD_DATE , @UPD_NO , @CRT_DATE , @CRT_NO)";
                //    ht.Clear();
                //    ht.Add("@COUPON_ID", new StructureSQLParameter(coupon_id, SqlDbType.Int));
                //    ht.Add("@COUPON_NO", new StructureSQLParameter(coupon_no, SqlDbType.NVarChar));
                //    ht.Add("@SHOP_ID", new StructureSQLParameter(shop_id, SqlDbType.Int));
                //    ht.Add("@SEND_DATE", new StructureSQLParameter(send_date, SqlDbType.NVarChar));
                //    ht.Add("@COUPON_KIND", new StructureSQLParameter(coupon_kind, SqlDbType.NVarChar));
                //    ht.Add("@COUPON_TYPE", new StructureSQLParameter(coupon_type, SqlDbType.NVarChar));
                //    ht.Add("@COUPON_BDATE", new StructureSQLParameter(coupon_bdate, SqlDbType.NVarChar));
                //    ht.Add("@COUPON_EDATE", new StructureSQLParameter(coupon_edate, SqlDbType.NVarChar));
                //    ht.Add("@COUPON_DISCOUNT", new StructureSQLParameter(coupon_discount, SqlDbType.Int));
                //    ht.Add("@STATUS", new StructureSQLParameter("00", SqlDbType.NVarChar));
                //    ht.Add("@FLAG", new StructureSQLParameter("", SqlDbType.NVarChar));
                //    ht.Add("@UPD_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                //    ht.Add("@UPD_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));
                //    ht.Add("@CRT_DATE", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                //    ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NA, SqlDbType.NVarChar));

                //    int send = dbc.DbExecuteNonQuery(send_sql, ht);
				
                //var MSG = "發送給您" + "1" + "張" + coupon_name + "折價卷";
                //#region 新增更改訂單通知
                //string message_sql = @"INSERT INTO GM_BAS_MESSAGE(MESSAGE_DATE,MESSAGE_TITLE,MESSAGE_CONTENT,SHOP_ID,CRT_USER,CRT_DATE)
                //                               VALUES(GETDATE(),@MESSAGE_TITLE,@MESSAGE_CONTENT,@SHOP_ID,@CRT_USER,GETDATE())";
                //ht.Clear();
                //ht.Add("@MESSAGE_TITLE", new StructureSQLParameter("發送折價卷", SqlDbType.NVarChar));
                //ht.Add("@MESSAGE_CONTENT", new StructureSQLParameter(MSG, SqlDbType.NVarChar));
                //ht.Add("@SHOP_ID", new StructureSQLParameter(shop_id, SqlDbType.NVarChar));
                //ht.Add("@CRT_USER", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NO, SqlDbType.NVarChar));
                //int CHANGE_ORDER_MESSAGE = dbc.DbExecuteNonQuery(message_sql, ht);
                //#endregion



#endregion

                DataTable dt = (DataTable)JsonConvert.DeserializeObject(a_delta.oldRow["masterData"].ToString(), (typeof(DataTable)), settings);
				List<string> delivery_kind_list = new List<string>();
				if (dt.Rows.Count > 0)
				{
					for (var i = 0; i < dt.Rows.Count; i++)
					{
                        // 改用 ToDecimal，系統才能讀懂小數點
                        TNAMT = TNAMT + Convert.ToDecimal(dt.Rows[i]["PRICE"].ToString()) * Convert.ToDecimal(dt.Rows[i]["QTY"].ToString());
                        delivery_kind_list.Add(dt.Rows[i]["SHIP_TYPE"].ToString());
					}
				}
				else
				{
					result.Add("FALSE", "TRUE");
					return new OkObjectResult(result);
				}

				string DELIVERY_FEE_SQL = @"
SELECT A.DELIVERY_GROUP_ID,A.DELIVERY_GROUP_NAME,A.DELIVERY_DATE
,A1.DELIVERY_KIND,A1.DELIVERY_KIND_NAME,convert(int,A1.DELIVERY_FEE)DELIVERY_FEE,A1.FREE_DELIVERY_FEE
,ISNULL(A.DELVERY_SHIP_DAY,'0')DELVERY_SHIP_DAY
FROM GM_BAS_DELIVERY_GROUP A
JOIN GM_BAS_DELIVERY_GROUP_DETAIL A1 ON A.DELIVERY_GROUP_ID = A1.DELIVERY_GROUP_ID
JOIN GM_PUR_SHOP C ON C.DELIVERY_TYPE_ID = A.DELIVERY_GROUP_ID
WHERE 1=1
AND C.SHOP_ID = @SHOP_ID";
				ht.Clear();
				ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));
				var DELIVERY_FEE_RESULT = dbc.FillToList<DELIVERY_GROUP>(DELIVERY_FEE_SQL, ht);
				if(DELIVERY_FEE_RESULT.Count <= 0)
                {
					result.Add("FALSE", "TRUE");
					result.Add("MSG", "配送方法有誤");
					return new OkObjectResult(result);
				}
				var total = TNAMT;
				var count = 0;
				if (delivery_kind_list.Exists(type => type == "00"))
				{
					var free_fee = DELIVERY_FEE_RESULT[0].FREE_DELIVERY_FEE;
					if (total >= free_fee)
					{
						FREIGHT = 0;
					}
					else
					{
						FREIGHT = Convert.ToInt32(DELIVERY_FEE_RESULT[0].DELIVERY_FEE.ToString());
					}
					count++;
				}
				if (delivery_kind_list.Exists(type => type == "01"))
				{
					var free_fee = DELIVERY_FEE_RESULT[1].FREE_DELIVERY_FEE;
					if (total >= free_fee)
					{
						FREIGHT = 0;
					}
					else
					{
						var a = Convert.ToInt32(DELIVERY_FEE_RESULT[1].DELIVERY_FEE.ToString());
						FREIGHT = a;
					}
					count++;
				}
				if (delivery_kind_list.Exists(type => type == "02"))
				{
					var free_fee = DELIVERY_FEE_RESULT[2].FREE_DELIVERY_FEE;
					if (total >= free_fee)
					{
						FREIGHT = 0;
					}
					else
					{
						FREIGHT = Convert.ToInt32(DELIVERY_FEE_RESULT[2].DELIVERY_FEE.ToString());
					}
					count++;
				}
				//如果大於1 則合併出貨類型
				if (count > 1)
				{
					var free_fee = DELIVERY_FEE_RESULT[3].FREE_DELIVERY_FEE;
					if (total >= free_fee)
					{
						FREIGHT = 0;
					}
					else
					{
						FREIGHT = Convert.ToInt32(DELIVERY_FEE_RESULT[3].DELIVERY_FEE.ToString());
					}
				}

				TAMT = TNAMT + FREIGHT;

				string sql = "";

				sql = @"select m.shop_id,m.PAYMENT_METHOD
,ISNULL(m.SHOP_CORP_NO,'')SHOP_CORP_NO,ISNULL(m.SHOP_BUYER_NA,'')SHOP_BUYER_NA,m.SHOP_CONTACT,m.SHOP_CONTACT_TEL,m.SHIP_CITY,m.SHIP_COUNTRY,m.SHIP_ADDR
,m.BTY_CUSTOMER_ID,m.BTY_CONSIGNEE_ID,m.DELIVERY_TYPE_ID
from GM_PUR_SHOP M
where 1=1
and M.SHOP_ID=@SHOP_ID ";
				ht.Clear();
				ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));

				DataTable l_dt = dbc.FillDataTable(sql, ht);

				try
				{


					if (l_dt.Rows.Count > 0)
					{
						var ORDER_NO = SeqNumService.getSeqNum("SP_SYS_SEQ", "ksi", "ORDER", "GM_PUR_ORDER_HEAD", "ORDER_NO").FirstOrDefault().Value;

						String _SQL = @"INSERT INTO GM_PUR_ORDER_HEAD
								(ORDER_NO,ORDER_DATE,SHOP_ID,BUYER_COPR_NO,BUYER_NAME,RECEIV_NAME,RECEIV_TEL
								,RECEIV_CITY,RECEIV_COUNTRY,RECEIV_ADDR,SHIP_DATE
								,TNAMT,TAMT,FREIGHT,MEMO,DELIVERY_GROUP_ID,PAYMENT_METHOD, PAYMENT_USE, STATUS,BTY_CUSTOMER_ID,BTY_CONSIGNEE_ID
								,CRT_DATE,CRT_NO)
								VALUES
								(@ORDER_NO,@ORDER_DATE,@SHOP_ID,@BUYER_COPR_NO,@BUYER_NAME,@RECEIV_NAME,@RECEIV_TEL
								,@RECEIV_CITY,@RECEIV_COUNTRY,@RECEIV_ADDR,@SHIP_DATE
								,@TNAMT,@TAMT,@FREIGHT
								,@MEMO,@DELIVERY_GROUP_ID,@PAYMENT_METHOD, @PAYMENT_USE,'00',@BTY_CUSTOMER_ID,@BTY_CONSIGNEE_ID,GETDATE(),@CRT_NO)
								SELECT CONVERT(INT, SCOPE_IDENTITY());";

						Sql_cmd.CommandText = _SQL;
						Sql_cmd.Parameters.Clear();
						Sql_cmd.Parameters.Add("@ORDER_NO", SqlDbType.NVarChar).Value = ORDER_NO;
						Sql_cmd.Parameters.Add("@SHOP_ID", SqlDbType.NVarChar).Value = SHOP_ID;
						Sql_cmd.Parameters.Add("@SHIP_DATE", SqlDbType.NVarChar).Value = a_delta.oldRow["SHIP_DATE"].ToString();
						Sql_cmd.Parameters.Add("@BUYER_COPR_NO", SqlDbType.NVarChar).Value = l_dt.Rows[0]["SHOP_CORP_NO"].ToString();
						Sql_cmd.Parameters.Add("@BUYER_NAME", SqlDbType.NVarChar).Value = l_dt.Rows[0]["SHOP_BUYER_NA"].ToString();
						Sql_cmd.Parameters.Add("@RECEIV_NAME", SqlDbType.NVarChar).Value = l_dt.Rows[0]["SHOP_CONTACT"].ToString();
						Sql_cmd.Parameters.Add("@RECEIV_TEL", SqlDbType.NVarChar).Value = l_dt.Rows[0]["SHOP_CONTACT_TEL"].ToString();
						Sql_cmd.Parameters.Add("@RECEIV_CITY", SqlDbType.NVarChar).Value = l_dt.Rows[0]["SHIP_CITY"].ToString();
						Sql_cmd.Parameters.Add("@RECEIV_COUNTRY", SqlDbType.NVarChar).Value = l_dt.Rows[0]["SHIP_COUNTRY"].ToString();
						Sql_cmd.Parameters.Add("@RECEIV_ADDR", SqlDbType.NVarChar).Value = l_dt.Rows[0]["SHIP_ADDR"].ToString();
						Sql_cmd.Parameters.Add("@MEMO", SqlDbType.NVarChar).Value = MEMO;
						Sql_cmd.Parameters.Add("@PAYMENT_METHOD", SqlDbType.NVarChar).Value = l_dt.Rows[0]["PAYMENT_METHOD"].ToString();
						Sql_cmd.Parameters.Add("@PAYMENT_USE", SqlDbType.NVarChar).Value = "00";
						Sql_cmd.Parameters.Add("@DELIVERY_GROUP_ID", SqlDbType.NVarChar).Value = l_dt.Rows[0]["DELIVERY_TYPE_ID"].ToString();
                        // 改用 SqlDbType.Decimal 確保精確度
                        Sql_cmd.Parameters.Add("@TNAMT", SqlDbType.Decimal).Value = TNAMT;
                        Sql_cmd.Parameters.Add("@FREIGHT", SqlDbType.Decimal).Value = FREIGHT;
                        Sql_cmd.Parameters.Add("@TAMT", SqlDbType.Decimal).Value = TAMT;
                        Sql_cmd.Parameters.Add("@ORDER_DATE", SqlDbType.NVarChar).Value = DateTime.Now.ToString("yyyy/MM/dd");
						Sql_cmd.Parameters.Add("@CRT_NO", SqlDbType.NVarChar).Value = UserInfo.getUserInfo(HttpContext.Session).PASS_NO;
						Sql_cmd.Parameters.Add("@BTY_CUSTOMER_ID", SqlDbType.NVarChar).Value = l_dt.Rows[0]["BTY_CUSTOMER_ID"].ToString();
						Sql_cmd.Parameters.Add("@BTY_CONSIGNEE_ID", SqlDbType.NVarChar).Value = l_dt.Rows[0]["BTY_CONSIGNEE_ID"].ToString();

                        int pkid = (Int32)Sql_cmd.ExecuteScalar();
                        for (var i = 0; i < dt.Rows.Count; i++)
						{
							string _strSql = @"insert into GM_PUR_ORDER_DETAIL (ORDER_ID, PRODUCT_ID, QTY, PRICE, NAMT, TAX, AMT, CRT_DATE, CRT_NO)values
(@ORDER_ID, @PRODUCT_ID, @QTY, @PRICE, @NAMT, @TAX, @AMT,  GETDATE(), @CRT_NO)";

							ht.Clear();
                            ht.Add("@ORDER_ID", new StructureSQLParameter(pkid, SqlDbType.Int));
                            ht.Add("@PRODUCT_ID", new StructureSQLParameter(dt.Rows[i]["PRODUCT_ID"].ToString(), SqlDbType.Int));
							ht.Add("@QTY", new StructureSQLParameter(dt.Rows[i]["QTY"].ToString(), SqlDbType.Decimal));
                            // 1. PRICE 改成 Decimal
                            ht.Add("@PRICE", new StructureSQLParameter(dt.Rows[i]["PRICE"].ToString(), SqlDbType.Decimal));
                            ht.Add("@NAMT", new StructureSQLParameter(null, SqlDbType.Decimal));
                            ht.Add("@TAX", new StructureSQLParameter(null, SqlDbType.Decimal));

                            // 改用 ToDecimal，並將 SqlDbType 改為 Decimal
                            ht.Add("@AMT", new StructureSQLParameter(Convert.ToDecimal(dt.Rows[i]["PRICE"].ToString()) * Convert.ToDecimal(dt.Rows[i]["QTY"].ToString()), SqlDbType.Decimal));
                            ht.Add("@CRT_NO", new StructureSQLParameter(UserInfo.getUserInfo(HttpContext.Session).PASS_NO, SqlDbType.NVarChar));

                            dbc.DbExecuteNonQuery(_strSql, ht, conn, trans);
                            #region 庫存處理
                            string _updqtySql = @"UPDATE GM_SAL_PRODUCT_GROUP_DETAIL
											SET QUANTITY = QUANTITY-CONVERT(decimal,@QTY)
											WHERE 1=1
											and PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID
											and PRODUCT_ID = @PRODUCT_ID";

							ht.Clear();
							ht.Add("@PRODUCT_ID", new StructureSQLParameter(dt.Rows[i]["PRODUCT_ID"], SqlDbType.NVarChar));
							ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(dt.Rows[i]["PRODUCT_GROUP_ID"], SqlDbType.NVarChar));

							ht.Add("@QTY", new StructureSQLParameter(dt.Rows[i]["QTY"], SqlDbType.Decimal));

                            dbc.DbExecuteNonQuery(_updqtySql, ht, conn, trans);

                            #endregion
                        }

					}
					else
					{
						trans.Rollback();
						trans.Dispose();
						result.Add("FALSE", "TRUE");
						return new OkObjectResult(result);
					}
					trans.Commit();
					trans.Dispose();
					result.Add("OK", "TRUE");

					//return doExpXlsResult(l_xlsTool, ReportKind.XLS);

				}
				catch (Exception ex)
				{
					trans.Rollback();
					trans.Dispose();
					result.Add("FALSE", "TRUE");
					result.Add("MSG", ex.ToString());
					//myUserlogger.WriteLog(LogType.Error, "[Forget Success]" + ex.ToString());
				}

				return new OkObjectResult(result);

			}

			return this.doQuOther();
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

		public class PRODUCT_LIST
		{
			public string PRODUCT_ID { get; set; }
			public string PRODUCT_NO { get; set; }
			public string PRODUCT_NAME { get; set; }
			public string PRODUCT_IMG { get; set; }
			public string SHIP_TYPE { get; set; }
			public string UNIT { get; set; }
			public string UNITPRICE { get; set; }
			public string SPEC { get; set; }
			public decimal? PRICE { get; set; }
			public string QUANTITY { get; set; }
			public string SHIP_TYPE_NA { get; set; }
			public decimal? QTY { get; set; }
			public string PRODUCT_GROUP_ID { get; set; }
			public string IS_SPEC { get; set; }
		}

	}
}
