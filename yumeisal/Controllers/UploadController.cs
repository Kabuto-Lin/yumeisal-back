using KSIKernel_Core;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace yumeisal.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UploadController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;

        public UploadController(IWebHostEnvironment env)
        {
            _env = env;
        }

        // 對應前端: POST /api/Upload/UploadFile
        // ksijs/masteruploading 會一次丟多張，所以要收 List<IFormFile>
        [HttpPost("UploadFile")]
        public async Task<IActionResult> UploadFile()
        {
            MyLogger myLogger = new MyLogger(LoggerType.SYSTEM, "Upload");

            try
            {
                // ✅ 直接抓 Request.Form.Files，避免 key 名稱不一致導致綁不到
                var files = Request.Form?.Files;
                if (files == null || files.Count == 0)
                    return BadRequest("No files.");

                var tmpRoot = Path.Combine(_env.ContentRootPath, "zTmpUp");
                if (!Directory.Exists(tmpRoot))
                    Directory.CreateDirectory(tmpRoot);

                List<string> l_result = new List<string>();

                foreach (var file in files)
                {
                    if (file == null || file.Length == 0) continue;

                    var ext = Path.GetExtension(file.FileName);
                    var tempFileName = $"{Guid.NewGuid():N}{ext}";
                    var filePath = Path.Combine(tmpRoot, tempFileName);

                    using (var stream = System.IO.File.Create(filePath))
                    {
                        await file.CopyToAsync(stream);
                    }

                    myLogger.WriteLog(LogType.Info,
                        $"[UploadFile][原始名稱:{file.FileName}][存檔名稱:{tempFileName}][Path:{filePath}]");

                    l_result.Add(tempFileName);
                }

                return Ok(l_result);
            }
            catch (Exception ex)
            {
                myLogger.WriteLog(LogType.Error, $"[UploadFile] Exception: {ex}");
                return BadRequest();
            }
        }
    }
}
