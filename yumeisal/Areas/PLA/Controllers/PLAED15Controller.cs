/* 
  程式名稱: 通路群組維護(舊版)
  系統代號: PLAED15
  作    者: 廖才智
  日    期: 2022/07/23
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
using Newtonsoft.Json;

namespace yumeisal.Areas.PLA.Controllers
{
    [Area(nameof(PLA))]
    public class PLAED15Controller : Controller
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

    public class apiPLAED15Controller : MasterApiController, IApiController.MD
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
            //                SELECT M.PRODUCT_ID,PRODUCT_NO,ISNULL(M.PRODUCT_NAME,M.MIS_PRODUCT_NAME) AS PRODUCT_NAME,M.SPEC,M.UNIT,ISNULL(M.PRICE,M.UNITPRICE) AS PRICE,
            //            (CASE M.IS_ON WHEN '1' THEN 'Y' ELSE 'N' END) IS_ON,
            //            (CASE M.IS_SPECIAL WHEN '1' THEN 'Y' ELSE 'N' END) IS_SPEC,
            //            Q.QUANTITY AS OTHER_GROUP_QUANTITY,
            //M.QUANTITY - ISNULL(Q.QUANTITY,0) AS QUANTITY2
            //            FROM GM_SAL_PRODUCT M 
            //LEFT JOIN ( SELECT P.PRODUCT_ID,SUM(D.QUANTITY) AS QUANTITY FROM GM_SAL_PRODUCT_GROUP_DETAIL D 
            //                        LEFT JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = D.PRODUCT_ID
            //                        LEFT JOIN GM_SAL_PRODUCT_GROUP M ON M.PRODUCT_GROUP_ID = D.PRODUCT_GROUP_ID
            //			WHERE ISNULL(M.DEL_CD,0) <> 1 
            //                        GROUP BY P.PRODUCT_ID,P.QUANTITY
            //			HAVING SUM(D.QUANTITY) > 0
            //			) Q ON Q.PRODUCT_ID = M.PRODUCT_ID

            //WHERE 1=1 AND M.IS_ON = '1'   
            //AND ISNULL(M.DEL_CD,0) <> 1
            //AND M.QUANTITY - ISNULL(Q.QUANTITY,0) > 0  
            //ORDER BY M.PRODUCT_NO
            );//商品剩餘庫存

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
                notNullField = new string[] { "PRODUCT_GROUP_NAME" },
                noEditButInsertField = new string[1] { "PRODUCT_GROUP_ID" },
                noEditField = new string[] {  },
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
                            ,M.QUANTITY,M.ULIMIT_QTY,M.DLIMIT_QTY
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




            if (e.status == enStatus.Insert)
            {
                if(e.newRow["GROUP_TYPE"] == null)
                {
                    e.cancel = true;
                    e.message += "請選擇要新增的類型\n";
                }
                if(e.newRow["GROUP_TYPE"].ToString() == "P")
                {
                    if(e.newRow["PRODUCT_GROUP_NAME"] == null)
                    {
                        e.cancel = true;
                        e.message += "請輸入報價單名稱\n";
                    }
                    if(e.newRow["FATHER_ID"] != null)
                    {
                        for(var i = 0; i < e.details[0].rows.Length; i++)
                        {

                            if(Convert.ToInt64(e.details[0].rows[i].newRow["QUANTITY"]) < 0)
                            {
                                e.cancel = true;
                                e.message += "商品編號：" + e.details[0].rows[i].newRow["PRODUCT_NO"] + "的庫存量設定要大於0\n";
                            }
                            if(Convert.ToInt64(e.details[0].rows[i].newRow["PRICE"]) <= 0)
                            {
                                e.cancel = true;
                                e.message += "商品編號：" + e.details[0].rows[i].newRow["PRODUCT_NO"] + "的售價要大於0\n";
                            }
                            if(e.details[0].rows[i].newRow["ON_SALE_DATE_E"].ToString() == "")
                            {
                                e.details[0].rows[i].newRow["ON_SALE_DATE_E"] = null;
                            }
                            //                 
                        }
                    }
                    else
                    {
                        e.cancel = true;
                        e.message += "請選擇要新增到哪個分類之下\n";
                    }

                }
                if(e.newRow["GROUP_TYPE"].ToString() == "M")
                {
                    e.newRow["FATHER_ID"] = null;
                    if(e.details[0].rows.Length > 0)
                    {
                        for(var i = 0; i < e.details[0].rows.Length; i++)
                        {
                            if(e.details[0].rows[i].newRow != null)
                            {
                                e.details[0].rows[i].newRow = null;
                            }
                        }
                    }

                    e.newRow["IS_NO"] = 0;
                    if(e.newRow["PRODUCT_GROUP_NAME"] == null)
                    {
                        e.cancel = true;
                        e.message += "請輸入分類名稱\n";
                    }
                }

            }
            else if (e.status == enStatus.Edit)
            {
                if(e.newRow["GROUP_TYPE"].ToString() == "M")
                {
                    e.newRow["FATHER_ID"] = null;
                    if(e.details[0].rows.Length > 0)
                    {
                        for(var i = 0; i < e.details[0].rows.Length; i++)
                        {
                            if(e.details[0].rows[i].newRow != null)
                            {
                                e.details[0].rows[i].newRow = null;
                            }
                        }
                    }

                    e.newRow["IS_NO"] = 0;
                    if(e.newRow["PRODUCT_GROUP_NAME"] == null)
                    {
                        e.cancel = true;
                        e.message += "請輸入分類名稱\n";
                    }
                }
            }
        }

        void l_Master_Posted(object sender, PostedMsgEventArgs e)
        {
            Hashtable l_ht = new Hashtable();
            DBController l_dbc = new DBController();
            DataTable dt = new DataTable();

            if (e.status == enStatus.Insert)
            {
                if (e.newRow["IS_PRESET"].ToString() == "1")
                {
                    try
                    {
                        string _strSql = @"UPDATE GM_SAL_PRODUCT_GROUP
                                    SET IS_PRESET = '0'
                                    WHERE 1=1
                                    AND PRODUCT_GROUP_ID != @PRODUCT_GROUP_ID";

                        l_ht.Clear();
                        l_ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(e.newRow["PRODUCT_GROUP_ID"], SqlDbType.NVarChar));


                        l_dbc.DbExecuteNonQuery(_strSql, l_ht);
                    }
                    catch (Exception ex)
                    {
                    }
                }
            }
            if (e.status == enStatus.Edit)
            {
                if (e.newRow["IS_PRESET"].ToString() == "1")
                {
                    try
                    {
                        string _strSql = @"UPDATE GM_SAL_PRODUCT_GROUP
                                    SET IS_PRESET = '0'
                                    WHERE 1=1
                                    AND PRODUCT_GROUP_ID != @PRODUCT_GROUP_ID";

                        l_ht.Clear();
                        l_ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(e.newRow["PRODUCT_GROUP_ID"], SqlDbType.NVarChar));


                        l_dbc.DbExecuteNonQuery(_strSql, l_ht);
                    }
                    catch (Exception ex)
                    {
                    }
                }
            }

            if (e.status == enStatus.Delete)
            {
            }

            //e.newRow["NEWS_CONTENT"] = HttpUtility.HtmlDecode(e.newRow["NEWS_CONTENT"].ToString());
        }


        //審核功能
        [System.Web.Http.HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther a_delta)
        {

            Dictionary<string, object> l_searchData = a_delta.oldRow;
            Hashtable ht = new Hashtable();
            DBController dbc = new DBController();
            Dictionary<string, object> dictResult = a_delta.oldRow;
            if (a_delta.name == "opData")
            {
                //明細SQL
                String l_SQL_D2 = @"SELECT M.PRODUCT_ID,PRODUCT_NO,ISNULL(M.DISPLAY_NAME,M.PRODUCT_NAME) AS PRODUCT_NAME,M.SPEC,M.UNIT,ISNULL(M.PRICE,M.UNITPRICE) AS PRICE,
                (CASE M.IS_ON WHEN '1' THEN 'Y' ELSE 'N' END) IS_ON,
                (CASE M.IS_SPECIAL WHEN '1' THEN 'Y' ELSE 'N' END) IS_SPEC,
                Q.QUANTITY AS OTHER_GROUP_QUANTITY,
				M.QUANTITY - ISNULL(Q.QUANTITY,0) AS QUANTITY2
                FROM GM_SAL_PRODUCT M 
				LEFT JOIN ( SELECT P.PRODUCT_ID,SUM(D.QUANTITY) AS QUANTITY FROM GM_SAL_PRODUCT_GROUP_DETAIL D 
                            LEFT JOIN GM_SAL_PRODUCT P ON P.PRODUCT_ID = D.PRODUCT_ID
                            LEFT JOIN GM_SAL_PRODUCT_GROUP G ON G.PRODUCT_GROUP_ID = D.PRODUCT_GROUP_ID
							WHERE ISNULL(G.DEL_CD,0) <> 1 
                            GROUP BY P.PRODUCT_ID,P.QUANTITY
							HAVING SUM(D.QUANTITY) > 0
							) Q ON Q.PRODUCT_ID = M.PRODUCT_ID

				WHERE 1=1 AND M.IS_ON = '1'   
				AND ISNULL(M.DEL_CD,0) <> 1
				AND M.QUANTITY - ISNULL(Q.QUANTITY,0) > 0  
				ORDER BY M.PRODUCT_NO";

                ht.Clear();

                DataTable dt2 = dbc.FillDataTable(l_SQL_D2, ht);

                dictResult.Add("Result", "true");
                dictResult.Add("dt2", dt2);

                return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
            }
            if (a_delta.name == "customDelete")
            {
                string PRODUCT_GROUP_ID = l_searchData["PRODUCT_GROUP_ID"].ToString();
                ht.Clear();
                ht.Add("@PRODUCT_GROUP_ID", new StructureSQLParameter(PRODUCT_GROUP_ID, SqlDbType.NVarChar));

                string UPDATE_PRODUCT_GROUP = "UPDATE GM_SAL_PRODUCT_GROUP SET DEL_CD = 1 WHERE  PRODUCT_GROUP_ID = @PRODUCT_GROUP_ID";

                var update_result = dbc.DbExecuteNonQuery(UPDATE_PRODUCT_GROUP, ht);
                if (update_result > 0)
                {
                    dictResult.Add("OK", true);
                }
                return new OkObjectResult(dictResult);
            }
            if (a_delta.name == "Export")
            {

            }
            
            return this.doQuOther();
        }

    }
}
