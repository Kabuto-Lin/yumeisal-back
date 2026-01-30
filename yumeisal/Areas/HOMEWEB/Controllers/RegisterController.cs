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
using System.Web.Http.Results;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Data.SqlClient;
using yumeisal.Services;
namespace yumeisal.Areas.HOMEWEB.Controllers
{
    [Area(nameof(HOMEWEB))]
    public class RegisterController : Controller
    {
        MyLogger myUserlogger = new MyLogger(LoggerType.USER, "RegisterController");
        DBController db = new DBController();
        Hashtable l_ht = new Hashtable(); //創建一個Hashtable
        public IActionResult Index()
        {
            //註冊頁
            return View();
        }

        public IActionResult Privacy()
        {
            //隱私權條款
            return View();
        }

        public IActionResult BasicData(string SHOP_ID)
        {
            ViewBag.PASS_NO = UserInfo_fronted.PassNo(HttpContext.Session);
            ViewBag.SHOP_ID = UserInfo_fronted.getUserInfo(HttpContext.Session).SHOP_ID;
            //ViewBag.GM_CITY = Get_GM_CITY();
            //ViewBag.GM_COUNTRY = Get_GM_COUNTRY();
            //基本資料
            return View();
        }

        public IActionResult ContactData()
        {
            //ViewBag.GM_CITY = Get_GM_CITY();
            //ViewBag.GM_COUNTRY = Get_GM_COUNTRY();
            //聯絡人資料
            return View();
        }

        public IActionResult ServiceCheck()
        {
            //服務條款
            return View();
        }

        public IActionResult ApplyFinish()
        {
            //申請完成
            return View();
        }


        private string newValidateCode()
        {
            ValidateCode l_vCode = new ValidateCode();
            string l_code = l_vCode.CreateValidateCode(4);
            return l_code;
        }

        //回傳驗証碼圖片
        public ActionResult GetValidateCode()
        {
            string l_code = CreateValidateCode(4);
            ValidateCode l_vCode = new ValidateCode();
            //改成大寫圖示
            byte[] l_bytes = l_vCode.CreateValidateGraphic(l_code.ToUpper());
            HttpContext.Session.SetString("CODE", l_code);
            return File(l_bytes, @"image/jpeg");
        }

        public string CreateValidateCode(int length)
        {
            int number;
            char code;
            string checkCode = String.Empty;

            Random random = new Random();

            for (int i = 0; i < length; i++)
            {
                number = random.Next();
                code = (char)('0' + (char)(number % 10));
                checkCode += code.ToString();
            }

            return checkCode;
        }

        //取得縣市
        //        public List<GM_CITY> Get_GM_CITY()
        //        {
        //            string _sql = @"SELECT C.* 
        //FROM GM_SYS_CITY C 
        //ORDER BY C.SORT";

        //            l_ht.Clear();
        //            var result = db.FillToList<GM_CITY>(_sql, l_ht);
        //            return result;
        //        }

        //        //取得地區
        //        public List<GM_COUNTRY> Get_GM_COUNTRY()
        //        {
        //            string _sql = @"SELECT C.* 
        //FROM GM_SYS_COUNTRY C 
        //ORDER BY C.CITY_ID, C.COUNTRY_ID";

        //            l_ht.Clear();
        //            var result = db.FillToList<GM_COUNTRY>(_sql, l_ht);
        //            return result;
        //        }

        //        public class GM_CITY
        //        {
        //            public string CITY_ID { get; set; }
        //            public string CITY_NAME { get; set; }
        //            public int SORT { get; set; }
        //        }
        //        public class GM_COUNTRY
        //        {
        //            public string CITY_ID { get; set; }
        //            public string COUNTRY_ID { get; set; }
        //            public string COUNTRY_NAME { get; set; }
        //            public string ZIP { get; set; }
        //        }


        public ActionResult Logout()
        {
            //TODO: 改用ILogger
            myUserlogger.userId = UserInfo_fronted.PassNo(HttpContext.Session);
            myUserlogger.WriteLog(LogType.Info, "[Logout]");

            HttpContext.Session.Clear();
            //不要 reuse the session ID
            // To guarantee that a new session ID is used
            Response.Cookies.Delete("ASP.NET_SessionId");
            return RedirectToAction("Login", "Login", new { Area = "HOMEWEB" });
        }

    }

    public class RegisterAccountController : ControllerBase
    {
        MyLogger myUserlogger = new MyLogger(LoggerType.USER, "RegisterController");
      
        [System.Web.Http.HttpPost]
        public IActionResult QuOther([Microsoft.AspNetCore.Mvc.FromBody] DeltaQuOther dqo)
        {
            string strSql = "";
            string strSql_SHOP = "";
            string strSql_AUDIT = "";
            string strSql_AUDIT_2 = "";
            string strSalt = "", strSha256PassWd = "";
            string strUserName = "", strAccount = "", strPassword = "", strEmail = "", strCode = "";
            DataTable dt = new DataTable();
            DBController dbc = new DBController();
            SqlConnection conn = new SqlConnection();
            conn.ConnectionString = dbc.ConnStr;
            SqlTransaction trans;
            conn.Open();
            trans = conn.BeginTransaction();
            Hashtable ht = new Hashtable();
            Dictionary<string, object> dict = dqo.oldRow;
            Dictionary<string, object> dictResult = dqo.oldRow;

            if (dqo.name == "RegisterAccount")
            {
                strUserName = dict["Name"].ToString();
                strAccount = dict["Number"].ToString();
                strEmail = dict["Email"] == null ? "" : dict["Email"].ToString();
                strPassword = dict["Password"].ToString();
                strCode = dict["CODE"].ToString();
                strSalt = Guid.NewGuid().ToString("N");

                var l_Session = HttpContext.Session;
                if (l_Session.GetObject<string>("CODE").ToUpper() != strCode.ToUpper())
                {
                    dictResult.Add("Result", "ValidError");
                    return new OkObjectResult(dictResult);
                }

                //密碼規範
                //Regex regex = new Regex(@"^.*(?=.{8,})(?=.*\d)(?=.[a-zA-z]).*$");

                //if (!regex.IsMatch(strPassword))
                //{
                //    dictResult.Add("Result", "PasswordError");
                //    return new OkNegotiatedContentResult<Dictionary<string, object>>(dictResult, this);
                //}

                try
                {
                    strSha256PassWd = SHACryptoHelper.EncryptSHA256(strSalt + strPassword);

                    string strSql_R = "SELECT PASS_NO FROM SYSPASMI WHERE PASS_NO = @strPassNo";

                    ht.Clear();
                    ht.Add("@strPassNo", new StructureSQLParameter(strAccount, SqlDbType.NVarChar));

                    string result = dbc.DbExecuteScalar_Str(strSql_R, ht, conn, trans);
                    if (result != null && result != "")
                    {
                        dictResult.Add("Msg", "此帳號已經註冊過");
                        trans.Rollback();
                        dictResult.Add("Result", "account_exists");
                    }
                    else
                    {
                        string mail_sql = "SELECT E_MAIL FROM SYSPASMI WHERE E_MAIL = @strEmail";

                        ht.Clear();
                        ht.Add("@strEmail", new StructureSQLParameter(strEmail, SqlDbType.NVarChar));

                        string mail_result = dbc.DbExecuteScalar_Str(mail_sql, ht, conn, trans);
                        if (mail_result != null && mail_result != "")
                        {
                            dictResult.Add("Msg", "此信箱已經註冊過");
                            trans.Rollback();
                            dictResult.Add("Result", "mail_exists");
                        }
                        else
                        {
                            string PRODUCT_GROUP_ID = "0";
                            string DELIVERY_TYPE_ID = "0";

                            string _shop_group_SQL = @"SELECT top 1 M.PRODUCT_GROUP_ID
FROM GM_SAL_PRODUCT_GROUP M
WHERE 1=1
AND M.IS_PRESET = '1'
ORDER BY M.CRT_DATE";
                            ht.Clear();
                            string PRODUCT_GROUP_ID_RESULT = dbc.DbExecuteScalar_Str(_shop_group_SQL, ht, conn, trans);

                            string _shop_delivery_group_SQL = @"SELECT top 1 M.DELIVERY_GROUP_ID
FROM GM_BAS_DELIVERY_GROUP M 
WHERE 1=1
AND M.IS_PRESET = '1'
ORDER BY M.DELIVERY_GROUP_ID";
                            ht.Clear();
                            string DELIVERY_GROUP_ID_RESULT = dbc.DbExecuteScalar_Str(_shop_delivery_group_SQL, ht, conn, trans);

                            if (PRODUCT_GROUP_ID_RESULT != null && PRODUCT_GROUP_ID_RESULT != "")
                            {
                                PRODUCT_GROUP_ID = PRODUCT_GROUP_ID_RESULT;
                            }

                            if (DELIVERY_GROUP_ID_RESULT != null && DELIVERY_GROUP_ID_RESULT != "")
                            {
                                DELIVERY_TYPE_ID = DELIVERY_GROUP_ID_RESULT;
                            }


                            strSql = @"insert into [SYSPASMI] 
                            ([pass_no], [pass_na], [pass_eng], [pass_wd], [pass_salt], [pass_code],
                            [pass_id], [dpd_no], [ros_no], [rob_no], [emp_no], [pass_type],[spe_code],
                            [e_mail], [SHOP_ID], [VENDOR_ID],[FLOWFLAG],[str_no],[start_date],[end_date],
                            [crt_no],[crt_date],[pwd_reset_date],[pwd_chg_date],[rol_no],[tel_m],[f_cnt],
                            [del_cd],[ldate],[fdate],[upd_no],[upd_date])
                            values(@strPassNo , @strPassNa , @strPassEng , @strPassWd , @strPassSalt , @strPassCode,
                                    @strPassId , @strDpdNo , @strRosNo , @strRobNo , @strEmpNo , @strPassType, @strSpeCode , 
                                    @strEmail , @strShopId , @strVendorId , @strFlowFlag , @strStrNo, @strStartDate , @strEndDate , 
                                    @strCrtNo , @strCrtDate , @strPwdResetDate , @strPwdChgDate, @strRolNo , @strTelM , @strFcnt , 
                                    @strDelCd , @strLDate , @strFDate , @strUpdNo , @strUpdDate)";

                            strSql_SHOP = @"insert into [GM_PUR_SHOP] 
                             ([SHOP_NAME],[SHOP_MAIL],SHOP_CORP_NO,PRODUCT_GROUP_ID,DELIVERY_TYPE_ID,PAYMENT_METHOD,[IS_ON],[SHOP_AUDIT],[UPD_DATE],[UPD_NO],[CRT_DATE],[CRT_NO])
                            OUTPUT INSERTED.*
                             values(@strPassNa,@strEmail,@SHOP_CORP_NO,@strPRODUCT_GROUP_ID,@strDELIVERY_TYPE_ID ,'4','1','00',@strUpdDate,@strUpdNo,@strCrtDate,@strCrtNo)";

                            strSql_AUDIT = @"insert into [GM_PLA_AUDIT] 
                             ([ORIGIN_TYPE],[ORIGIN_ID],[ORIGIN_NA],[AUDIT_STATUS],[UPD_DATE],[UPD_NO],[CRT_DATE],[CRT_NO])
                             values('2',@id ,@strPassNa,'00',@strUpdDate,@strUpdNo,@strCrtDate,@strCrtNo)";

                            strSql_AUDIT_2 = @"UPDATE [SYSPASMI] SET  [SHOP_ID]=@id WHERE PASS_NO=@strPassNo";

                            ht.Clear();
                            ht.Add("@strPRODUCT_GROUP_ID", new StructureSQLParameter("", SqlDbType.NVarChar));
                            ht.Add("@strDELIVERY_TYPE_ID", new StructureSQLParameter(DELIVERY_TYPE_ID, SqlDbType.NVarChar));
                            ht.Add("@SHOP_CORP_NO", new StructureSQLParameter("", SqlDbType.NVarChar));

                            ht.Add("@strPassNo", new StructureSQLParameter(strAccount, SqlDbType.NVarChar));
                            ht.Add("@strPassNa", new StructureSQLParameter(strUserName, SqlDbType.NVarChar));
                            ht.Add("@strPassEng", new StructureSQLParameter("", SqlDbType.NVarChar));
                            ht.Add("@strPassWd", new StructureSQLParameter(strSha256PassWd, SqlDbType.NVarChar));
                            ht.Add("@strPassSalt", new StructureSQLParameter(strSalt, SqlDbType.NVarChar));
                            ht.Add("@strPassCode", new StructureSQLParameter("0", SqlDbType.NVarChar));
                            ht.Add("@strPassId", new StructureSQLParameter("", SqlDbType.NVarChar));
                            ht.Add("@strDpdNo", new StructureSQLParameter("", SqlDbType.NVarChar));
                            ht.Add("@strRosNo", new StructureSQLParameter("", SqlDbType.NVarChar));
                            ht.Add("@strRobNo", new StructureSQLParameter("", SqlDbType.NVarChar));
                            ht.Add("@strEmpNo", new StructureSQLParameter("", SqlDbType.NVarChar));
                            ht.Add("@strPassType", new StructureSQLParameter("M", SqlDbType.NVarChar));
                            ht.Add("@strSpeCode", new StructureSQLParameter("", SqlDbType.NVarChar));
                            ht.Add("@strEmail", new StructureSQLParameter(strEmail, SqlDbType.NVarChar));
                            ht.Add("@strShopId", new StructureSQLParameter("", SqlDbType.NVarChar));
                            ht.Add("@strVendorId", new StructureSQLParameter("", SqlDbType.NVarChar));
                            ht.Add("@strFlowFlag", new StructureSQLParameter("0", SqlDbType.NVarChar));
                            ht.Add("@strStrNo", new StructureSQLParameter("", SqlDbType.NVarChar));
                            ht.Add("@strStartDate", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                            ht.Add("@strEndDate", new StructureSQLParameter("2099-12-31 12:00:00.000", SqlDbType.NVarChar));
                            ht.Add("@strCrtNo", new StructureSQLParameter(strUserName, SqlDbType.NVarChar));
                            ht.Add("@strCrtDate", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                            ht.Add("@strPwdResetDate", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                            ht.Add("@strPwdChgDate", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                            ht.Add("@strRolNo", new StructureSQLParameter("", SqlDbType.NVarChar));
                            ht.Add("@strTelM", new StructureSQLParameter("", SqlDbType.NVarChar));
                            ht.Add("@strFcnt", new StructureSQLParameter("0", SqlDbType.NVarChar));
                            ht.Add("@strLDate", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                            ht.Add("@strFDate", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                            ht.Add("@strDelCd", new StructureSQLParameter("0", SqlDbType.NVarChar));
                            ht.Add("@strUpdNo", new StructureSQLParameter(strUserName, SqlDbType.NVarChar));
                            ht.Add("@strUpdDate", new StructureSQLParameter(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"), SqlDbType.NVarChar));
                            dbc.DbExecuteNonQuery(strSql, ht, conn, trans);

                            DataTable dt1 =  dbc.FillDataTable(conn,trans,strSql_SHOP, ht);
                            ht.Add("@id", new StructureSQLParameter(dt1.Rows[0]["SHOP_ID"].ToString(), SqlDbType.NVarChar));
                            dbc.DbExecuteNonQuery(strSql_AUDIT, ht, conn, trans);
                            dbc.DbExecuteNonQuery(strSql_AUDIT_2, ht, conn, trans);

                            trans.Commit();
                            dictResult.Add("Result", "true");
                            string l_Msg = "";

                            UserInfo_fronted l_user = new UserInfo_fronted(strAccount, strPassword, l_Session, ref l_Msg);
                        }
                    };
                }
                catch (Exception e)
                {
                    dictResult.Add("Result", "false");
                    dictResult.Add("Msg", e.Message + "--" + e.InnerException + "--" + e.StackTrace);
                    trans.Rollback();
                }
                trans.Dispose();
            }

            

            return new OkObjectResult(dictResult);
        }
 
    }

    public class BasicData_SubmitController : ControllerBase
    {
        SeqNumService SeqNumService = new SeqNumService();
        [HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther dqo)
        {
            string strSql = "";

            DataTable dt = new DataTable();
            DBController dbc = new DBController();
            Hashtable ht = new Hashtable();
            SqlConnection conn = new SqlConnection();
            conn.ConnectionString = dbc.ConnStr;
            SqlCommand Sql_cmd = conn.CreateCommand();
            conn.Open();
            SqlTransaction trans;
            trans = conn.BeginTransaction();


            Dictionary<string, object> dict = dqo.oldRow;
            Dictionary<string, object> dictResult = dqo.oldRow;

            Sql_cmd.Connection = conn;
            Sql_cmd.Transaction = trans;
            var l_Session = HttpContext.Session;

            string l_name = dqo.name.ToUpper();

            //     if (dqo.name == "BasicData_Start")
            //     {
            //         string strPassno = dict["Name"] == null ? "" : dict["Name"].ToString();
            //         string strId = l_Session.GetString("SHOP_ID");
            //         string strName = l_Session.GetString("SHOP_NAME");
            //         string strSname = dict["SHOP_SNAME"] == null ? "" : dict["SHOP_SNAME"].ToString();
            //         string strPrincipal = dict["SHOP_PRINCIPAL"] == null ? "" : dict["SHOP_PRINCIPAL"].ToString();
            //         string strTel = dict["SHOP_TEL"] == null ? "" : dict["SHOP_TEL"].ToString();
            //         string strSHOP_CITY = dict["SHOP_CITY"] == null ? "" : dict["SHOP_CITY"].ToString();  //縣市
            //         string strSHOP_COUNTRY = dict["SHOP_COUNTRY"] == null ? "" : dict["SHOP_COUNTRY"].ToString();  //地區
            //         string strAddr = dict["SHOP_ADDR"] == null ? "" : dict["SHOP_ADDR"].ToString();

            //         string test = UserInfo.getUserInfo(l_Session).SHOP_ID;

            //         strSql = @"SELECT * FROM GM_PUR_SHOP
            //WHERE SHOP_ID = @SHOP_ID;";

            //         Sql_cmd.CommandText = strSql;

            //     }

            if (dqo.name == "getShop")
            {
                //明細SQL
                String l_SQL_D1 = @"SELECT A.SHOP_ID,A.SHOP_NO,A.SHOP_NAME,A.SHOP_SNAME,A.SHOP_TYPE,A.SHOP_KIND
,A.IS_ON_CORP,A.CORP_NO_URL,A.CORP_NO_TYPE,A.SHOP_CORP_NO,A.TAX_ID,A.BANK_ACCOUNT
,A.SHOP_BUYER_NA,A.SHOP_PRINCIPAL,A.SHOP_PRINCIPAL_TEL,A.SHOP_PRINCIPAL_URL,A.SHOP_CONTACT
,A.SHOP_CONTACT_TEL,A.SHOP_TEL,A.SHOP_CITY,A.SHOP_COUNTRY,A.SHOP_ADDR
,A.SHIP_CITY,A.SHIP_COUNTRY,A.SHIP_ADDR,A.SHOP_MAIL,A.SHOP_MEMO,A.SHOP_IMG
,A.INTRODUCTION,A.PRODUCT_GROUP_ID,A.DELIVERY_TYPE_ID,'' MEMO,S1.CODE_TXT PAYMENT_METHOD_NA
,D.DELIVERY_GROUP_NAME
FROM GM_PUR_SHOP A
JOIN SYSPASMI C1 ON A.SHOP_ID = C1.SHOP_ID
LEFT JOIN SYSCOMMI S1 ON S1.COMM_NO = 'PAYMENT_METHOD' AND S1.CODE_NO = A.PAYMENT_METHOD
LEFT JOIN GM_BAS_DELIVERY_GROUP D ON D.DELIVERY_GROUP_ID = A.DELIVERY_TYPE_ID
WHERE 1=1
AND C1.pass_no = @PASS_NO";

                ht.Clear();
                ht.Add("@PASS_NO", new StructureSQLParameter(UserInfo_fronted.getUserInfo(HttpContext.Session).PASS_NO, SqlDbType.NVarChar));

                DataTable dt1 = dbc.FillDataTable(l_SQL_D1, ht);


                dictResult.Add("Result", "true");
                dictResult.Add("dt1", dt1);

                return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
            }

            if (dqo.name == "BasicData_Submit")
            {

                string strPassno = dict["Name"] == null ? "" : dict["Name"].ToString();
                string strId = l_Session.GetString("SHOP_ID");
                string strName = dict["SHOP_SNAME"] == null ? "" : dict["SHOP_SNAME"].ToString();
                string strSname = dict["SHOP_SNAME"] == null ? "" : dict["SHOP_SNAME"].ToString();
                string strPrincipal = dict["SHOP_PRINCIPAL"] == null ? "" : dict["SHOP_PRINCIPAL"].ToString();
                string strTel = dict["SHOP_TEL"] == null ? "" : dict["SHOP_TEL"].ToString();
                string strSHOP_CITY = dict["SHOP_CITY"] == null ? "" : dict["SHOP_CITY"].ToString();  //縣市
                string strSHOP_COUNTRY = dict["SHOP_COUNTRY"] == null ? "" : dict["SHOP_COUNTRY"].ToString();  //地區
                string strAddr = dict["SHOP_ADDR"] == null ? "" : dict["SHOP_ADDR"].ToString();
                string strShopcorpno = dict["SHOP_CORP_NO"] == null ? "" : dict["SHOP_CORP_NO"].ToString();

                try
                {

                    string test = UserInfo_fronted.getUserInfo(l_Session).SHOP_ID;

                    strSql = @"UPDATE GM_PUR_SHOP SET
      SHOP_SNAME  =@strSName
        ,SHOP_BNAME = @strSHOP_BNAME
      ,SHOP_PRINCIPAL =@strPrincipal
      ,SHOP_TEL =@strTel
      ,SHOP_BUYER_NA = @strBuyerName
      ,SHOP_CITY = @strSHOP_CITY
      ,SHOP_COUNTRY = @strSHOP_COUNTRY
      ,SHOP_ADDR = @strAddr
        ,SHOP_CORP_NO = @strShopcorpno
      ,UPD_DATE = @strUpdDate
      ,UPD_NO = @strUpdNo
      ,CRT_DATE = @strCrtDate
      ,CRT_NO = @strCrtNo
       WHERE SHOP_ID = @SHOP_ID;";

                    Sql_cmd.CommandText = strSql;

                    Sql_cmd.Parameters.Clear();
                    Sql_cmd.Parameters.Add("@SHOP_ID", SqlDbType.NVarChar).Value = test;
                    Sql_cmd.Parameters.Add("@strSName", SqlDbType.NVarChar).Value = strSname;
                    Sql_cmd.Parameters.Add("@strBuyerName", SqlDbType.NVarChar).Value = strName;
                    Sql_cmd.Parameters.Add("@strPrincipal", SqlDbType.NVarChar).Value = strPrincipal;
                    Sql_cmd.Parameters.Add("@strTel", SqlDbType.NVarChar).Value = strTel;
                    Sql_cmd.Parameters.Add("@strSHOP_CITY", SqlDbType.NVarChar).Value = strSHOP_CITY;
                    Sql_cmd.Parameters.Add("@strSHOP_COUNTRY", SqlDbType.NVarChar).Value = strSHOP_COUNTRY;
                    Sql_cmd.Parameters.Add("@strAddr", SqlDbType.NVarChar).Value = strAddr;
                    Sql_cmd.Parameters.Add("@strCrtNo", SqlDbType.NVarChar).Value = UserInfo_fronted.getUserInfo(HttpContext.Session).PASS_NO;
                    Sql_cmd.Parameters.Add("@strCrtDate", SqlDbType.NVarChar).Value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    Sql_cmd.Parameters.Add("@strUpdNo", SqlDbType.NVarChar).Value = UserInfo_fronted.getUserInfo(HttpContext.Session).PASS_NO;
                    Sql_cmd.Parameters.Add("@strUpdDate", SqlDbType.NVarChar).Value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    Sql_cmd.Parameters.Add("@strShopcorpno", SqlDbType.NVarChar).Value = strShopcorpno;
                    Sql_cmd.Parameters.Add("@strSHOP_BNAME", SqlDbType.NVarChar).Value = strSname;

                    
                    Sql_cmd.ExecuteNonQuery();
                    trans.Commit();

                    dictResult.Add("Result", "true");

                }
                catch (Exception e)
                {
                    dictResult.Add("Result", "false");
                    dictResult.Add("Msg", e.Message + "--" + e.InnerException + "--" + e.StackTrace);
                    trans.Rollback();
                }
                trans.Dispose();
            }


            if (l_name == "getADDR".ToUpper())
            {
                //明細SQL
                String l_SQL_D1 = @"SELECT A.CITY_ID [KEY]
									,A.CITY_NAME [DESC]
									,A.SORT
									FROM GM_SYS_CITY A
									ORDER BY A.SORT";

                ht.Clear();
                 
                DataTable dt1 = dbc.FillDataTable(l_SQL_D1, ht);

                //明細SQL
                String l_SQL_D2 = @"SELECT A.CITY_ID,A.COUNTRY_ID [KEY]
									,A.COUNTRY_NAME [DESC],A.ZIP
									FROM GM_SYS_COUNTRY A
									ORDER BY A.ZIP";

                ht.Clear();

                DataTable dt2 = dbc.FillDataTable(l_SQL_D2, ht);

                dictResult.Add("Result", "true");
                dictResult.Add("dt1", dt1);
                dictResult.Add("dt2", dt2);

                return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
            }


            return new OkObjectResult(dictResult);
        }


    }

    public class ContactData_SubmitController : ControllerBase
    {
        SeqNumService SeqNumService = new SeqNumService();
        [HttpPost]
        public IActionResult QuOther([FromBody] DeltaQuOther dqo)
        {
            string strSql = "";

            DataTable dt = new DataTable();
            DBController dbc = new DBController();
            Hashtable ht = new Hashtable();
            SqlConnection conn = new SqlConnection();
            conn.ConnectionString = dbc.ConnStr;
            SqlCommand Sql_cmd = conn.CreateCommand();
            conn.Open();
            SqlTransaction trans;
            trans = conn.BeginTransaction();


            Dictionary<string, object> dict = dqo.oldRow;
            Dictionary<string, object> dictResult = dqo.oldRow;

            Sql_cmd.Connection = conn;
            Sql_cmd.Transaction = trans;
            var l_Session = HttpContext.Session;

            string l_name = dqo.name.ToUpper();

       //     if (dqo.name == "ContactData_Start")
       //     {
       //         string strPassno = dict["Name"] == null ? "" : dict["Name"].ToString();
       //         string strId = l_Session.GetString("SHOP_ID");
       //         string strName = l_Session.GetString("SHOP_NAME");
       //         string strSname = dict["SHOP_SNAME"] == null ? "" : dict["SHOP_SNAME"].ToString();
       //         string strPrincipal = dict["SHOP_PRINCIPAL"] == null ? "" : dict["SHOP_PRINCIPAL"].ToString();
       //         string strTel = dict["SHOP_TEL"] == null ? "" : dict["SHOP_TEL"].ToString();
       //         string strSHOP_CITY = dict["SHOP_CITY"] == null ? "" : dict["SHOP_CITY"].ToString();  //縣市
       //         string strSHOP_COUNTRY = dict["SHOP_COUNTRY"] == null ? "" : dict["SHOP_COUNTRY"].ToString();  //地區
       //         string strAddr = dict["SHOP_ADDR"] == null ? "" : dict["SHOP_ADDR"].ToString();

       //         string test = UserInfo.getUserInfo(l_Session).SHOP_ID;

       //         strSql = @"SELECT * FROM GM_PUR_SHOP
       //WHERE SHOP_ID = @SHOP_ID;";

       //         Sql_cmd.CommandText = strSql;

       //     }

            if (dqo.name == "ContactData_Submit")
            {

                //string strId = l_Session.GetString("SHOP_ID");
                //string strName = l_Session.GetString("SHOP_NAME");
                string strCname = dict["SHOP_CONTACT"] == null ? "" : dict["SHOP_CONTACT"].ToString();
                string strCTel = dict["SHOP_CONTACT_TEL"] == null ? "" : dict["SHOP_CONTACT_TEL"].ToString();
                string strPTel = dict["SHOP_PRINCIPAL_TEL"] == null ? "" : dict["SHOP_PRINCIPAL_TEL"].ToString();
                string strSHOP_MAIL = dict["SHOP_MAIL"] == null ? "" : dict["SHOP_MAIL"].ToString();  //縣市
                string strSHIP_CITY = dict["SHIP_CITY"] == null ? "" : dict["SHIP_CITY"].ToString();  //縣市
                string strSHIP_COUNTRY = dict["SHIP_COUNTRY"] == null ? "" : dict["SHIP_COUNTRY"].ToString();  //地區
                string strAddr = dict["SHIP_ADDR"] == null ? "" : dict["SHIP_ADDR"].ToString();
                try
                {

                    string test = UserInfo_fronted.getUserInfo(l_Session).SHOP_ID;

                    strSql = @"UPDATE GM_PUR_SHOP SET
      SHOP_CONTACT  =@strCname
      ,SHOP_CONTACT_TEL =@strCTel
      ,SHOP_PRINCIPAL_TEL =@strPTel
      ,SHOP_MAIL =@strSHOP_MAIL
      ,SHIP_CITY = @strSHIP_CITY
      ,SHIP_COUNTRY = @strSHIP_COUNTRY
      ,SHIP_ADDR = @strAddr
      ,UPD_DATE = @strUpdDate
      ,UPD_NO = @strUpdNo
      ,CRT_DATE = @strCrtDate
      ,CRT_NO = @strCrtNo
       WHERE SHOP_ID = @SHOP_ID;";

                    Sql_cmd.CommandText = strSql;

                    Sql_cmd.Parameters.Clear();
                    Sql_cmd.Parameters.Add("@SHOP_ID", SqlDbType.NVarChar).Value = test;
                    Sql_cmd.Parameters.Add("@strCname", SqlDbType.NVarChar).Value = strCname;
                    Sql_cmd.Parameters.Add("@strCTel", SqlDbType.NVarChar).Value = strCTel;
                    Sql_cmd.Parameters.Add("@strPTel", SqlDbType.NVarChar).Value = strPTel;
                    Sql_cmd.Parameters.Add("@strSHOP_MAIL", SqlDbType.NVarChar).Value = strSHOP_MAIL;
                    Sql_cmd.Parameters.Add("@strSHIP_CITY", SqlDbType.NVarChar).Value = strSHIP_CITY;
                    Sql_cmd.Parameters.Add("@strSHIP_COUNTRY", SqlDbType.NVarChar).Value = strSHIP_COUNTRY;
                    Sql_cmd.Parameters.Add("@strAddr", SqlDbType.NVarChar).Value = strAddr;
                    Sql_cmd.Parameters.Add("@strCrtNo", SqlDbType.NVarChar).Value = UserInfo_fronted.getUserInfo(HttpContext.Session).PASS_NO;
                    Sql_cmd.Parameters.Add("@strCrtDate", SqlDbType.NVarChar).Value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    Sql_cmd.Parameters.Add("@strUpdNo", SqlDbType.NVarChar).Value = UserInfo_fronted.getUserInfo(HttpContext.Session).PASS_NO;
                    Sql_cmd.Parameters.Add("@strUpdDate", SqlDbType.NVarChar).Value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");


                    Sql_cmd.ExecuteNonQuery();
                    trans.Commit();

                    dictResult.Add("Result", "true");

                }
                catch (Exception e)
                {
                    dictResult.Add("Result", "false");
                    dictResult.Add("Msg", e.Message + "--" + e.InnerException + "--" + e.StackTrace);
                    trans.Rollback();
                }
                trans.Dispose();
            }

            if (dqo.name == "SendFlow")
            {

                try
                {

                    string SHOP_ID = UserInfo_fronted.getUserInfo(l_Session).SHOP_ID;

                    strSql = @"UPDATE GM_PLA_AUDIT
SET AUDIT_STATUS = '10'
,AUDIT_DATE = GETDATE()
 WHERE 1=1
 and ORIGIN_ID = @SHOP_ID
 and ORIGIN_TYPE = '2'";

                    Sql_cmd.CommandText = strSql;

                    Sql_cmd.Parameters.Clear();
                    Sql_cmd.Parameters.Add("@SHOP_ID", SqlDbType.NVarChar).Value = SHOP_ID;


                    Sql_cmd.ExecuteNonQuery();

                    strSql = @"UPDATE SYSPASMI
SET FLOWFLAG = '1'
 WHERE 1=1
 and SHOP_ID = @SHOP_ID";

                    Sql_cmd.CommandText = strSql;

                    Sql_cmd.Parameters.Clear();
                    Sql_cmd.Parameters.Add("@SHOP_ID", SqlDbType.NVarChar).Value = SHOP_ID;


                    Sql_cmd.ExecuteNonQuery();

                    trans.Commit();

                    dictResult.Add("Result", "true");

                    #region linenotify處理
                    try
                    {
                        Hashtable l_ht = new Hashtable();
                        DBController l_dbc = new DBController();



                        string SHOP_NAME = "";

                        String l_SQL_D1 = @"SELECT A.SHOP_ID,A.SHOP_NO,A.SHOP_NAME,A.FARTHER_ID
											FROM GM_PUR_SHOP A
											WHERE 1=1
											AND A.SHOP_ID = @SHOP_ID";

                        l_ht.Clear();
                        l_ht.Add("@SHOP_ID", new StructureSQLParameter(SHOP_ID, SqlDbType.NVarChar));

                        DataTable dt1 = l_dbc.FillDataTable(l_SQL_D1, l_ht);

                        if (dt1.Rows.Count > 0)
                        {
                            DataRow pRow = dt1.Rows[0];
                            SHOP_NAME = pRow["SHOP_NAME"].ToString();


                            string PUSH_MSG_V = "店家:" + SHOP_NAME +
        " \n送出資料審核，請確認資料後審核";

                            string L_SQL_D2 = @"SELECT A.PASS_NO,A.PASS_NA,A.LINE_NOTIFY_TOKEN
FROM SYSPASMI A
WHERE 1=1
AND  A.VENDOR_ID = '67'";

                            l_ht.Clear();

                            DataTable dt2 = l_dbc.FillDataTable(L_SQL_D2, l_ht);

                            //for (var i = 0; i < dt2.Rows.Count; i++)
                            //{
                            //    var line_msg = LineNotifyHelper.SendMessageAsync(dt2.Rows[i]["PASS_NO"].ToString(), PUSH_MSG_V);

                            //}

                        }


                    }
                    catch (Exception e)
                    {
                    }
                    #endregion

                }
                catch (Exception e)
                {
                    dictResult.Add("Result", "false");
                    dictResult.Add("Msg", e.Message + "--" + e.InnerException + "--" + e.StackTrace);
                    trans.Rollback();
                }
                trans.Dispose();
            }

            if (l_name == "getADDR".ToUpper())
            {
                //明細SQL
                String l_SQL_D1 = @"SELECT A.CITY_ID [KEY]
									,A.CITY_NAME [DESC]
									,A.SORT
									FROM GM_SYS_CITY A
									ORDER BY A.SORT";

                ht.Clear();

                DataTable dt1 = dbc.FillDataTable(l_SQL_D1, ht);

                //明細SQL
                String l_SQL_D2 = @"SELECT A.CITY_ID,A.COUNTRY_ID [KEY]
									,A.COUNTRY_NAME [DESC],A.ZIP
									FROM GM_SYS_COUNTRY A
									ORDER BY A.ZIP";

                ht.Clear();

                DataTable dt2 = dbc.FillDataTable(l_SQL_D2, ht);

                dictResult.Add("Result", "true");
                dictResult.Add("dt1", dt1);
                dictResult.Add("dt2", dt2);

                return new OkObjectResult(JsonConvert.SerializeObject(dictResult));
            }


            return new OkObjectResult(dictResult);
        }


    }

}


