using Microsoft.AspNetCore.Mvc;
using KSIKernel_Core;
using KSIKernel_Core.CryptoHelper;
using KSIKernel_Core.Database;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;

using System.Linq;
using System.Threading.Tasks;

namespace yumeisal.App_Libs
{
	public class Utility
	{
		public static bool InsNews(string title, string message)
		{
			DBController l_dbc = new DBController();
			Hashtable l_ht = new Hashtable();


			try
			{
				string sql = @"INSERT INTO SYSNEWSMI
(news_no,news_date,news_title,news_content,news_isover,news_weight,crt_user,crt_dte)
VALUES
(isnull((select max(news_no)from SYSNEWSMI),0)+1,convert(varchar,GETDATE(),111),@title,@message,'0','100','sys',convert(varchar,GETDATE(),111)) ";

				l_ht.Clear();
				l_ht.Add("@title", new StructureSQLParameter(title, SqlDbType.NVarChar));
				l_ht.Add("@message", new StructureSQLParameter(message, SqlDbType.NVarChar));

				l_dbc.DbExecuteNonQuery(sql, l_ht);

				return true;
			}
			catch (Exception ex)
			{
				return false;
			}
		}
	}
	//public class Utility : UtilityBase
	//{

	//}
}
