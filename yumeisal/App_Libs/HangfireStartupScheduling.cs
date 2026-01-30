using Hangfire;
using KSIKernel_Core;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace yumeisal.App_Libs
{
    public class HangfireStartupScheduling
    {
        private static IConfiguration _config;
        public static void Run()
        {
            _config = new ConfigurationBuilder().AddJsonFile("appsettings.json").Build();
            bool isEnabled = _config.GetValue<bool>("appSettings:EnabledSchedule");
            if (isEnabled)
            {
                //加入欲執行排程
                RecurringJob.AddOrUpdate("SampleTask", () => SampleTask(), Cron.Minutely);
            }
        }

        public static void SampleTask()
        {
            MyLogger myLogger = new MyLogger(LoggerType.SYSTEM, "SampleTask");
            try
            {
                myLogger.WriteLog(LogType.Info, "啟動排程:SampleTask");
            }
            catch(Exception ex)
            {
                myLogger.WriteLog(LogType.Error, "SampleTask發生錯誤：" + ex.Message);
            }
        }
    }
}
