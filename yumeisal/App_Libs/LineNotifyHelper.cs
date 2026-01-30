using Microsoft.AspNetCore.Mvc;
using KSIKernel_Core;
using KSIKernel_Core.CryptoHelper;
using KSIKernel_Core.Database;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Web;

namespace yumeisal.App_Libs
{
	public class LineNotifyHelper 
	{
		private const string notifyUri = "https://notify-api.line.me/api/notify";
		private const string revokeUri = "https://notify-api.line.me/api/revoke";
		private const string statusUri = "https://notify-api.line.me/api/status";

        public static async Task<bool> SendMessageAsync(string PASS_NO, string message)
        {
            DBController l_dbc = new DBController();
            Hashtable l_ht = new Hashtable();
            string sql = @"SELECT LINE_NOTIFY_TOKEN FROM SYSPASMI WHERE PASS_NO=@PASS_NO ";

            l_ht.Add("@PASS_NO", new StructureSQLParameter(PASS_NO, SqlDbType.NVarChar));

            var token = l_dbc.DbExecuteScalar_Str(sql, l_ht);

            if (string.IsNullOrEmpty(token))
            {
                throw new Exception("此用戶尚未綁定Line Notify");
            }

            if (!await IsTokenAvailableAsync(token))
            {
                throw new Exception("綁定已失效");
            }

            try
            {
                using (HttpClient httpClient = new HttpClient())
                {
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

                    var form = new FormUrlEncodedContent(new[]
                    {
                        new KeyValuePair<string, string>("message", message)
                    });

                    var respond = await httpClient.PostAsync(new Uri(notifyUri), form);

                    if (respond.IsSuccessStatusCode)
                    {
                        var result = JsonConvert.DeserializeObject<JObject>(await respond.Content.ReadAsStringAsync());

                        if (result["status"].Value<string>() == "200")
                        {
                            return true;
                        }
                        else
                        {
                            throw new Exception($"發送訊息時發生錯誤:{result["message"].Value<string>()}");
                        }
                    }
                    else
                    {
                        throw new Exception($"發送訊息時發生錯誤，Http code:{respond.StatusCode} {respond.Content.ReadAsStringAsync().Result}");
                    }
                }
            }
            catch (Exception ex)
            {

                throw;
            }
        }

        private static async Task<bool> IsTokenAvailableAsync(string token)
        {
            try
            {
                using (HttpClient httpClient = new HttpClient())
                {
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

                    var respond = await httpClient.GetAsync(new Uri(statusUri));

                    if (respond.IsSuccessStatusCode)
                    {
                        var result = JsonConvert.DeserializeObject<JObject>(await respond.Content.ReadAsStringAsync());

                        if (result["status"].Value<string>() == "200")
                        {
                            return true;
                        }
                        else
                        {
                            return false;
                        }
                    }
                    else
                    {
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {

                throw;
            }
        }
    }
}
