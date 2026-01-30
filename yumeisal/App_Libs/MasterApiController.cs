using KSIKernel_Core;
using KSIKernel_Core.Report;
using yumeisal.Extensions;
using yumeisal.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace yumeisal.App_Libs
{
    public abstract class MasterApiController : MasterApiControllerBase
    {
        protected MyLogger apiLogger = new MyLogger(LoggerType.SYSTEM, "MasterApiController");
        public MasterApiController()
        {
        }

        public override string getPassNo(ISession session)
        {
            return UserInfo.PassNo(session);
        }

        /// <summary>
        /// 覆寫查詢記錄log
        /// </summary>
        /// <returns></returns>
        protected override IActionResult doSearchResult(object a_Search)
        {
            apiLogger.WriteLog(LogType.Info, RecordLogString.Search + JsonConvert.SerializeObject(a_Search));
            return base.doSearchResult(a_Search);
        }

        /// <summary>
        /// 覆寫新增、修改、刪除記錄log
        /// </summary>
        /// <returns></returns>
        protected override IActionResult doPostResult(enStatus a_status, DeltaMD a_delta)
        {
            string message = "";
            switch (a_status)
            {
                case enStatus.Insert:
                    message = RecordLogString.Insert + JsonConvert.SerializeObject(a_delta.masterRow.newRow);
                    apiLogger.WriteLog(LogType.Info, message);
                    break;
                case enStatus.Edit:
                    message = RecordLogString.Update + JsonConvert.SerializeObject(a_delta.masterRow.newRow);
                    apiLogger.WriteLog(LogType.Info, message);
                    break;
                case enStatus.Delete:
                    message = RecordLogString.Delete + JsonConvert.SerializeObject(a_delta.masterRow.oldRow);
                    apiLogger.WriteLog(LogType.Info, message);
                    break;
                case enStatus.BatchSave:
                    message = RecordLogString.BatchSave + JsonConvert.SerializeObject(a_delta.masterRow.newRow);
                    apiLogger.WriteLog(LogType.Info, RecordLogString.BatchSave);
                    break;
            }
            return base.doPostResult(a_status, a_delta);
        }

        /// <summary>
        /// 覆寫批次處理log
        /// </summary>
        /// <returns></returns>
        protected override IActionResult doBatchOKResult(bool Succ, string Msg, Dictionary<string, object> dic)
        {

            apiLogger.WriteLog(LogType.Info, RecordLogString.BatchOK + JsonConvert.SerializeObject(dic));
            return base.doBatchOKResult(Succ, Msg, dic);
        }

        /// <summary>
        /// 覆寫列印事件log
        /// </summary>
        /// <returns></returns>
        protected override IActionResult DoPrintResult(FastReportTool reportTool, ReportKind reportKind = ReportKind.PDF)
        {
            string message = "";

            if (reportKind == ReportKind.PDF || reportKind == ReportKind.PREVIEW)
            {
                if (reportTool._TaskPackage.ReportContents.Count() == 1)
                {
                    message = RecordLogString.ExpPdf + JsonConvert.SerializeObject(reportTool._TaskPackage.ReportContents[0].Parameters);
                }
                else
                {
                    message = RecordLogString.ExpPdf;
                    foreach (var content in reportTool._TaskPackage.ReportContents)
                    {
                        message += JsonConvert.SerializeObject(content.Parameters);
                    }
                }
                apiLogger.WriteLog(LogType.Info, message);
            }
            if (reportKind == ReportKind.DOC)
            {
                if (reportTool._TaskPackage.ReportContents.Count() == 1)
                {
                    message = RecordLogString.ExpDoc + JsonConvert.SerializeObject(reportTool._TaskPackage.ReportContents[0].Parameters);
                }
                else
                {
                    message = RecordLogString.ExpDoc;
                    foreach (var content in reportTool._TaskPackage.ReportContents)
                    {
                        message += JsonConvert.SerializeObject(content.Parameters);
                    }
                }
                apiLogger.WriteLog(LogType.Info, message);
            }
            return base.DoPrintResult(reportTool, reportKind);
        }

        /// <summary>
        /// 覆寫匯出excl、ods事件log
        /// </summary>
        /// <returns></returns>
        protected override IActionResult doExpXlsResult(XlsTool l_xlsTool, ReportKind reportKind = ReportKind.XLS)
        {
            //string message = "";
            //var parameterDescriptor = this.ControllerContext.ActionDescriptor.Parameters.Where(t => t.Name.Equals("a_delta")).FirstOrDefault();
            //var parameter = Activator.CreateInstance(parameterDescriptor.ParameterType);
            //string jsonStr = JsonConvert.SerializeObject(parameter);
            //if (reportKind == ReportKind.XLS)
            //{
            //    message = RecordLogString.ExpXls + jsonStr;
            //    apiLogger.WriteLog(LogType.Info, message);
            //}
            //if (reportKind == ReportKind.ODS)
            //{
            //    message = RecordLogString.ExpOds + jsonStr;
            //    apiLogger.WriteLog(LogType.Info, message);
            //}
            return base.doExpXlsResult(l_xlsTool, reportKind);
        }
    }
}
