using KSIKernel_Core;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Hosting;

namespace yumeisal.Controllers
{
    public class SystemController : Controller
    {
        //
        // GET: /Sys/
        public ActionResult Error_TimeLock()
        {
            ViewBag.Title = "Home Page";
            return View();
        }


        //public ActionResult crViewer()
        //{
        //    //Response.Redirect("~/Reports/crViewerMVC.aspx" + Request.Url.Query.ToString());
        //    //Response.Redirect("~/Reports/crViewerMVC.aspx?" + Request.QueryString.ToString());
        //    return Redirect("~/Reports/crViewerMVC.aspx" + Request.Url.Query.ToString());
        //}

        //public ActionResult ReportViewer(string RptTitle, string RptFileName)
        //{
        //    HttpResponse _Response = HttpContext.Response;
        //    string l_PdfFolder_Disk = Path.GetFullPath("zTmp");
        //    if (l_PdfFolder_Disk[l_PdfFolder_Disk.Length - 1] != '\\')
        //        l_PdfFolder_Disk = l_PdfFolder_Disk + "\\";

        //    string fileUrl = l_PdfFolder_Disk + RptFileName;

        //    General.OpenFile_PDF(_Response, RptTitle, fileUrl);
        //    return View();
        //    //  return File(RptTitle, "application/pdf", Server.UrlEncode(fileUrl));
        //}

        public IActionResult ReportViewer(string RptTitle, string RptFileName)
        {
            string l_PdfFolder_Disk = Path.GetFullPath("zTmp");
            if (l_PdfFolder_Disk[l_PdfFolder_Disk.Length - 1] != '\\')
                l_PdfFolder_Disk = l_PdfFolder_Disk + "\\";

            string fileUrl = l_PdfFolder_Disk + RptFileName.Replace("/", "").Replace("..", "");

            Regex regex = new Regex(@"^([a-zA-Z]:\\)?[^\/\:\*\?\""\<\>\|\,]*$");
            bool isCorrespond = regex.IsMatch(RptFileName);
            
            if (!isCorrespond)
                return NotFound();

            var fileStream = new FileStream(fileUrl, FileMode.Open, FileAccess.Read);

            return File(fileStream, "application/pdf");
        }

        //public void GetReport(string RptTitle, string RptFileName)
        //{
        //    HttpResponse _Response = HttpContext.Response;
        //    string l_PdfFolder_Disk = Path.GetFullPath("zTmp");
        //    if (l_PdfFolder_Disk[l_PdfFolder_Disk.Length - 1] != '\\')
        //        l_PdfFolder_Disk = l_PdfFolder_Disk + "\\";

        //    string fileUrl = l_PdfFolder_Disk + RptFileName;

        //    General.DownloadFile(_Response, RptTitle, fileUrl);
        //}

        [System.Web.Http.HttpGet]
        public IActionResult GetReport(string RptTitle, string RptFileName)
        {
            // System.Net.Http.Formatting.HttpValueCollection collection = new Uri("http://api/something?catId=3&catId=4&dogId=1,2").ParseQueryString();
            var l_serverPath = Path.GetFullPath("zTmp/");
            string l_fileNameWithPath = Path.Combine(l_serverPath, RptFileName.Replace("/", "").Replace("..", ""));
            var l_fileInfo = new FileInfo(l_fileNameWithPath);

            if (!l_fileInfo.FullName.Contains(l_serverPath))
            {
                return (IActionResult)NotFound();
            }

            Regex regex = new Regex(@"^([a-zA-Z]:\\)?[^\/\:\*\?\""\<\>\|\,]*$");
            bool isCorrespond = regex.IsMatch(RptFileName);
            return !l_fileInfo.Exists || !isCorrespond
                ? (IActionResult)NotFound()
                : new FileActionResult(l_fileInfo.FullName, RptTitle);
        }

        //public void Print()
        //{
        //    HttpResponse _Response = System.Web.HttpContext.Current.Response;
        //    HttpSessionStateBase _Session = Session;
        //    //取得要解querystring，所使用的Key, 用Session["strUsrID"]來當解密的Key
        //    string l_myKey = UserInfo.PassNo(_Session);
        //    if (string.IsNullOrEmpty(l_myKey))
        //    {
        //        l_myKey = "";
        //    }
        //    string l_rptQS = Request.QueryString.ToString();
        //    ReportHelper l_report = new ReportHelper(_Response);
        //    l_report.getReport(l_rptQS, l_myKey);
        //}

    }

    public class apiSysController : ApiController
    {
        private IHttpContextAccessor _httpContextAccessor;
        public apiSysController(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }
        //下載檔案
        [System.Web.Http.HttpGet]
        public IActionResult GetFile()
        {
            // System.Net.Http.Formatting.HttpValueCollection collection = new Uri("http://api/something?catId=3&catId=4&dogId=1,2").ParseQueryString();
            NameValueCollection l_col = HttpUtility.ParseQueryString(_httpContextAccessor.HttpContext.Request.QueryString.Value, System.Text.Encoding.UTF8);
            string l_fileName = l_col["FileName"];
            string l_SaveName = l_col["SaveName"];
            var l_serverPath = Path.GetFullPath("zTmp/");
            string l_fileNameWithPath = Path.Combine(l_serverPath, l_fileName);
            var l_fileInfo = new FileInfo(l_fileNameWithPath);

            if (!l_fileInfo.FullName.Contains(l_serverPath))
            {
                return (IActionResult)NotFound();
            }

            Regex regex = new Regex(@"^([a-zA-Z]:\\)?[^\/\:\*\?\""\<\>\|\,]*$");
            bool isCorrespond = regex.IsMatch(l_fileName);
            return !l_fileInfo.Exists || !isCorrespond
                ? (IActionResult)NotFound()
                : new FileActionResult(l_fileInfo.FullName, l_SaveName);
        }
    }
}
