using KSIKernel_Core;
using KSIKernel_Core.CryptoHelper;
using KSIKernel_Core.Database;
using yumeisal.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace yumeisal.App_Libs
{
    /// <summary>
    /// 登入機制、記錄使用者登入資訊的類別
    /// </summary>
    [Serializable]
    public class UserInfo_fronted
    {
        //帳號
        private string _PASS_NO;
        public string PASS_NO
        {
            get { return this._PASS_NO; }
        }
        //使用者中文
        private string _PASS_NA;
        public string PASS_NA
        {
            get { return this._PASS_NA; }
        }
        //密碼
        private string _PASS_WD;
        public string PASS_WD
        {
            get { return this._PASS_WD; }
        }
        public void setPASS_WD(string a_Value)
        {
            this._PASS_WD = a_Value;
        }
        //使用者身分證
        private string _PASS_ID;
        public string PASS_ID
        {
            get { return this._PASS_ID; }
        }

        //密碼加鹽
        private string _PASS_SALT;
        public string PASS_SALT
        {
            get { return this._PASS_SALT; }
        }
        public void setPASS_SALT(string a_Value)
        {
            this._PASS_SALT = a_Value;
        }

        //使用者身分證
        private string _MANNO;
        public string MANNO
        {
            get { return this._MANNO; }
        }

        //店號
        private string _SHOP_ID;
        public string SHOP_ID
        {
            get { return this._SHOP_ID; }
        }

        private string _PRICE_DISPLAY;
        public string PRICE_DISPLAY
        {
            get { return this._PRICE_DISPLAY; }
        }

        private string _SHOP_KIND;
        public string SHOP_KIND
        {
            get { return this._SHOP_KIND; }
        }

        private string _SHOP_TYPE;
        public string SHOP_TYPE
        {
            get { return this._SHOP_TYPE; }
        }

        #region 詳細資料

        //使用者等級
        private string _PASS_TYPE;
        public string PASS_TYPE
        {
            get { return this._PASS_TYPE; }
        }

        //特殊控制碼
        private string _SPE_CODE;
        public string SPE_CODE
        {
            get { return this._SPE_CODE; }
        }

        //部門
        private string _DPD_NO;
        public string DPD_NO
        {
            get { return this._DPD_NO; }
        }

        //部門中文
        private string _DPD_NA;
        public string DPD_NA
        {
            get { return this._DPD_NA; }
        }

        private string _SHOP_AUDIT;
        public string SHOP_AUDIT
        {
            get { return this._SHOP_AUDIT; }
        }

        //是否為第一次登入
        private Boolean _First_Login;
        public Boolean First_Login
        {
            get { return _First_Login; }
            set { _First_Login = value; }
        }

        #endregion


        // public string SUPERVISOR { get; set; }
        private bool _IsSupUser;
        public bool IsSupUser { get { return _IsSupUser; } set { _IsSupUser = value; } }
        public void SetIsSupUser(bool a_Value) { _IsSupUser = a_Value; }
        //會計室單位人員
        // private bool _IsAccUser;
        // public bool IsAccUser { get { return _IsAccUser; } }
        // public void SetIsAccUser(bool a_Value) { _IsAccUser = a_Value;  }
        // public void SetIsAccUser(bool a_Value) { _IsAccUser = a_Value;  }
        public UserInfo_fronted(string argPASS_NO, string argPASS_WD, ISession a_Session, ref string argMessage)
        {
            argMessage = "";
            //string strSQL;
            DBController l_dbc = new DBController();
            DataSet ds = new DataSet();
            DataSet dsPPASS_WD = new DataSet();
            Hashtable l_ht = new Hashtable();
            StructureSQLParameter ssp;
            StringBuilder l_SQL = new StringBuilder();
            if (l_dbc.dataBaseType == DBController.DataBaseType.SQLServer)
            {
                l_SQL.Append(" SELECT UPPER(M.PASS_NO) AS PASS_NO, M.PASS_NA,M.PASS_ID, M.PASS_WD, M.PASS_SALT, M.DPD_NO, M.START_DATE,M.FLOWFLAG,  ");
                l_SQL.Append("       M.PASS_TYPE AS PASS_TYPE,M.SPE_CODE AS SPE_CODE, ");
                l_SQL.Append("       M.END_DATE,  isnull(M.f_cnt,0) cnt, M.del_cd, ");
                l_SQL.Append("      DPD.DPD_NA DPD_NA ");
                l_SQL.Append("     ,M.SHOP_ID,ISNULL(PS.SHOP_KIND,'')SHOP_KIND,ISNULL(PS.SHOP_TYPE,'')SHOP_TYPE,ISNULL(PS.PRICE_DISPLAY,'0')PRICE_DISPLAY ");
                //l_SQL.Append("      UCD.RIGHTD1,UCD.RIGHTD2,UCD.RIGHTD3,UCD.RIGHTB1,UCD.RIGHTB2,UCD.RIGHT3,UCD.RIGHT4,UCD.RIGHT5,UCD.PURDECI,UCD.DEPPJRIGHT,UCD.ACCPRRIGHT, ");
                //l_SQL.Append("      BMN.MANNO MANNO ");
                l_SQL.Append("  FROM SYSPASMI M  ");
                l_SQL.Append("  LEFT OUTER JOIN SYSDPDMI DPD ON DPD.DPD_NO=M.DPD_NO  ");
                l_SQL.Append("  LEFT OUTER JOIN GM_PUR_SHOP PS ON PS.SHOP_ID = M.SHOP_ID  ");
                //l_SQL.Append("  LEFT OUTER JOIN USECOD UCD ON UCD.USERNO=M.PASS_NO  ");
                //l_SQL.Append("  LEFT OUTER JOIN BOKERDB.DBO.BASEMAN BMN ON BMN.MANIDNO=M.PASS_NO ");
                l_SQL.Append(" WHERE 1=1     ");
                l_SQL.Append("  AND UPPER(PASS_NO) = UPPER(@pass_no) and PASS_CODE = '0'   ");
            }
            else
            {
                #region //串SQL
                l_SQL.Append("SELECT  ");
                l_SQL.Append("      ,    UPPER(pass_no) pass_no  ");
                l_SQL.Append("      ,    pass_na   ");
                l_SQL.Append("      ,    pass_wd   ");
                l_SQL.Append("      ,    pass_id   ");
                l_SQL.Append("      ,    del_cd   ");
                l_SQL.Append("   ,    start_date   ");
                l_SQL.Append("   ,    end_date   ");
                l_SQL.Append("      ,nvl(f_cnt,0) cnt ");
                l_SQL.Append("	 , '' comp_no, '' comp_na, '' dept_id, '' rol_no, '' rol_na    ");
                l_SQL.Append("FROM SYSPASMI      ");
                l_SQL.Append("WHERE 1=1     ");
                l_SQL.Append("  AND UPPER(PASS_NO) = UPPER(:PASS_NO)   ");
                #endregion
            }
            StructureSQLParameter l_SSP = new StructureSQLParameter(argPASS_NO, SqlDbType.NVarChar);
            l_ht.Add("@pass_no", l_SSP);
            l_dbc.FillDataSet(l_SQL.ToString(), "", ref ds, l_ht);

            //a_Session.SetObject("_USERINFO", null);
            if (ds.Tables[0].Rows.Count == 0)
            {
                argMessage = "帳號或密碼錯誤！";
                return;
            }

            //要上面成立這裡才有效(count>0).
            DataRow l_Row = ds.Tables[0].Rows[0];
            // this.UserType = Convert.ToString(l_Row["UserType"]).Equals("E");

            //注意!! 這裡跟pass_wd的檢查順序不能對調,  不然一直輸入錯誤db欄位會溢位.
            if (Convert.ToInt16(l_Row["cnt"]) >= 5)
            {
                //歸零並加上停用註記
                string l_StrSql = "";
                if (l_dbc.dataBaseType == DBController.DataBaseType.SQLServer)
                {
                    l_StrSql = "update SYSPASMI set f_cnt = 0, del_cd = 1, fdate = GETDATE() where UPPER(pass_no) = @pass_no ";
                }
                else
                {
                    l_StrSql = "update SYSPASMI set f_cnt = 0, del_cd = 1  where UPPER(pass_no) = @pass_no ";
                }
                StructureSQLParameter l_ssp = new StructureSQLParameter(argPASS_NO, SqlDbType.VarChar);
                l_ht.Clear();
                l_ht.Add("@pass_no", l_ssp);
                l_dbc.ExeSQLWithSQLCommand(l_StrSql, l_ht);
                argMessage = "帳號已被鎖定並停用，請洽系統管理員!";
                return;
            }

            if (l_Row["del_cd"].ToString() == "1")
            {
                argMessage = "該帳號已經停用，請洽系統管理員!";
                return;
            }

            if (l_Row["del_cd"].ToString() == "2")
            {
                argMessage = "該帳號已經刪除，請洽系統管理員!";
                return;
            }

            bool isPowerfulPASS_WD = false;
            //            try
            //            {
            //                string sqlPPwd = @"
            //select PASS_WD,PASS_SALT from SYSPASMI
            //where PASS_NO = 'SYS_Powerful' ";
            //                l_dbc.FillDataSet(sqlPPwd, "", ref dsPPASS_WD, new Hashtable());

            //                if (dsPPASS_WD.Tables[0].Rows.Count == 1)
            //                {
            //                    DataRow pRow = dsPPASS_WD.Tables[0].Rows[0];
            //                    string SHA_PPassWd = "";
            //                    SHA_PPassWd = SHACryptoHelper.EncryptSHA256(pRow["PASS_SALT"] + argPASS_WD);
            //                    if (pRow["PASS_WD"].Equals(SHA_PPassWd))
            //                    {
            //                        isPowerfulPASS_WD = true;
            //                    }
            //                }
            //            }
            //            catch (Exception ex)
            //            {
            //            }

            //SALT+密碼 進行SHA256加密
            string SHA_PassWd = "";
            SHA_PassWd = SHACryptoHelper.EncryptSHA256(l_Row["pass_salt"] + argPASS_WD);

            if (!l_Row["pass_wd"].Equals(SHA_PassWd) && !isPowerfulPASS_WD)
            {
                int lastcnt = 4 - Convert.ToInt16(l_Row["cnt"]);
                var strsql = "";
                if (l_dbc.dataBaseType == DBController.DataBaseType.SQLServer)
                {
                    strsql = "update SYSPASMI set f_cnt = isnull(f_cnt,0) + 1,fdate = GETDATE() where UPPER(pass_no) = @pass_no ";
                }
                else
                {
                    strsql = "update SYSPASMI set f_cnt = nvl(f_cnt,0) + 1 ,fdate=sysdate  where UPPER(pass_no) = @pass_no ";
                }
                ssp = new StructureSQLParameter(argPASS_NO, SqlDbType.VarChar);
                l_ht.Clear();
                l_ht.Add("@pass_no", ssp);
                //l_dbc.ExeSQLWithSQLCommand(strsql, l_ht);

                if (lastcnt != 0)
                    argMessage = "密碼錯誤！";
                //argMessage = "密碼錯誤！ 還剩下" + lastcnt + "次登入次數";
                else
                    argMessage = "密碼錯誤！ 帳號已鎖定";

                return;
            }

            if (argPASS_NO.ToUpper() == "KSI")
            {
                SetIsSupUser(true);
            }

            //===生效日期===.
            if (l_Row["start_date"] == DBNull.Value)
            {
                argMessage = "帳號尚未生效！";
                return;
            }
            if (l_Row["start_date"] != DBNull.Value)
            {
                DateTime l_dt = Convert.ToDateTime(l_Row["start_date"]); //My_Lib.StrToDate(l_Row["start_date"].ToString());
                if (l_dt >= DateTime.Now)
                {
                    argMessage = "帳號尚未生效，請洽系統管理員!";
                    return;
                }
            }
            //===停用日期===.
            if ((l_Row["end_date"] != DBNull.Value) && (!string.IsNullOrEmpty(l_Row["end_date"].ToString())))
            {
                DateTime l_dt = Convert.ToDateTime(l_Row["end_date"]);//My_Lib.StrToDate(l_Row["end_date"].ToString());
                if (l_dt <= DateTime.Now)
                {
                    argMessage = "帳號已停用，請洽系統管理員! ";
                    return;
                }
            }

            //登入成功.        
            var l_strsql = "update SYSPASMI set f_cnt=0, ldate = GETDATE() where UPPER(pass_no) = @pass_no ";
            if (l_dbc.dataBaseType == DBController.DataBaseType.SQLServer)
            {
                l_strsql = "update SYSPASMI set f_cnt=0, ldate =  GETDATE() where UPPER(pass_no) = @pass_no ";
            }
            else
            {
                l_strsql = "update SYSPASMI set f_cnt=0 , ldate=sysdate  where UPPER(pass_no) = @pass_no ";
            }
            ssp = new StructureSQLParameter(argPASS_NO, SqlDbType.VarChar);
            l_ht.Clear();
            l_ht.Add("@pass_no", ssp);
            l_dbc.ExeSQLWithSQLCommand(l_strsql, l_ht);

            #region 欄位
            //使用者等級
            this._PASS_TYPE = l_Row["PASS_TYPE"].ToString().Trim();
            //特殊控制碼
            this._SPE_CODE = l_Row["SPE_CODE"].ToString().Trim();

            //部門編號
            this._DPD_NO = l_Row["DPD_NO"].ToString().Trim();
            //部門名稱
            this._DPD_NA = l_Row["DPD_NA"].ToString().Trim();

            this._SHOP_ID = l_Row["SHOP_ID"].ToString().Trim();
            this._SHOP_KIND = l_Row["SHOP_KIND"].ToString().Trim();
            this._SHOP_TYPE = l_Row["SHOP_TYPE"].ToString().Trim();
            this._PRICE_DISPLAY = l_Row["PRICE_DISPLAY"].ToString().Trim();

            
            //工號
            //this._MANNO = l_Row["MANNO"].ToString().Trim();

            //是否為第一次登錄 
            //this.First_Login = l_Row["pass_wd"].ToString().Trim().Equals("0000");
            #endregion

            #region 判斷是否使用預設密碼登入
            this.First_Login = argPASS_NO.ToUpper() != "KSI" ? isDefault(argPASS_NO, SHA_PassWd) : false;
            #endregion

            if (!First_Login)
            {
                Regex regex = new Regex(@"^.*(?=.{8,})(?=.*\d)(?=.*[a-zA-Z]).*$");

                //當帳號不是KSI時，檢驗密碼原則
                if (argPASS_NO.ToUpper() != "KSI")
                {
                    if (argPASS_WD.Equals(argPASS_NO))
                    {
                        argMessage = "密碼不可與帳號相同";
                    }

                    if (!regex.IsMatch(argPASS_WD))
                    {
                        argMessage = "密碼之長度至少8位(含)以上、且為英、數字混合";
                    }
                }

            }

            if (!string.IsNullOrEmpty(argMessage)) return;
            //這裡放要回傳的值.
            this._PASS_NO = l_Row["pass_no"].ToString();
            this._PASS_NA = l_Row["pass_na"].ToString();
            this._PASS_WD = l_Row["pass_wd"].ToString();
            this._PASS_ID = l_Row["pass_id"].ToString();

            a_Session.SetObject("FRONTED_USERINFO", this);
            argMessage = "";
        }

        #region 從Session讀取

        public static UserInfoData getUserInfo(ISession a_Session)
        {            
            return a_Session.GetObject<UserInfoData>("FRONTED_USERINFO");
        }

        //public static UserInfo getUserInfo(System.Web.SessionState.HttpSessionState a_Session)
        //{
        //    if (a_Session["_USERINFO"] == null)
        //        return null;
        //    return (a_Session["_USERINFO"] as UserInfo);
        //}

        public static string PassNo(ISession a_Session)
        {
            if (getUserInfo(a_Session) == null)
                return "";
            return getUserInfo(a_Session).PASS_NO;
        }

        public static string ShopID(ISession a_Session)
        {
            if (getUserInfo(a_Session) == null)
                return "";
            return getUserInfo(a_Session).SHOP_ID;
        }

        public static string PassNa(ISession a_Session)
        {
            if (getUserInfo(a_Session) == null)
                return "";
            return getUserInfo(a_Session).PASS_NA;
        }

        //public static string ProgNo(HttpSessionState a_Session)
        //{
        //    HttpSessionStateBase l_sessionBase = new HttpSessionStateWrapper(a_Session);
        //    return ProgNo(l_sessionBase);
        //}
        //public static string ProgId(HttpSessionState a_Session)
        //{
        //    HttpSessionStateBase l_sessionBase = new HttpSessionStateWrapper(a_Session);
        //    return ProgId(l_sessionBase);
        //}
        //public static string ProgNa(HttpSessionState a_Session)
        //{
        //    HttpSessionStateBase l_sessionBase = new HttpSessionStateWrapper(a_Session);
        //    return ProgNa(l_sessionBase);
        //}
        //HttpSessionStateBase
        public static string ProgNo(ISession a_Session)
        {
            return a_Session.GetString("_PROG_NO");
        }
        public static string ProgId(ISession a_Session)
        {
            return a_Session.GetString("_PROG_ID");
        }
        public static string ProgNa(ISession a_Session)
        {
            return a_Session.GetString("_PROG_NA");
        }

        #endregion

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
    }
}
