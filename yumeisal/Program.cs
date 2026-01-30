/* 
 ---------   ---------  -------------------------
UPDATE PG/DATE: 家弘/2026.01.27
    UPD_DESC: 「檢查並建立資料夾」的邏輯，就能讓您的網站每次啟動時自動修復環境。
*/


using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection; // 新增這行：為了使用 CreateScope
using System;
using System.Collections.Generic;
using System.IO; // 新增這行：為了使用 Directory 和 Path
using System.Linq;
using System.Threading.Tasks;

namespace yumeisal
{
    public class Program
    {
        public static void Main(string[] args)
        {
            // 1. 先建立 Host，但還不要 Run
            var host = CreateHostBuilder(args).Build();

            // 2. 在網站正式跑起來之前，先做「環境檢查」
            using (var scope = host.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                var env = services.GetRequiredService<IWebHostEnvironment>();

                // 定義您所有需要自動產生的資料夾
                string[] foldersToCreate = new string[]
                {
                    "zTmp",
                    "zTmpUp",
                    Path.Combine("wwwroot", "images", "PLAED03") // 這會自動建立 wwwroot/images/PLAED03
                };

                foreach (var folder in foldersToCreate)
                {
                    var path = Path.Combine(env.ContentRootPath, folder);
                    if (!Directory.Exists(path))
                    {
                        Directory.CreateDirectory(path);
                    }
                }
            }

            // 3. 檢查完畢，正式啟動網站
            host.Run();
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureLogging(logginBuilder =>
                {
                    logginBuilder.AddLog4Net("CfgFile/log4net.Config");
                })
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                });
    }
}
