using KSIKernel_Core.Database;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace yumeisal.Areas.SYS.Controllers
{
    [Area(nameof(SYS))]
    public class SYSDESC020Controller : Controller
    {
        // GET: SYS/SYSDESC020
        public ActionResult Index(string mnuId)
        {
            DBController dBController = new DBController();
            List<SYSDESC020Controller.Desc> desc = dBController.FillToList<SYSDESC020Controller.Desc>(@"
SELECT M.[Id]
      ,M.[Type]
      ,M.[Title]
      ,M.[Content]
      ,P.pass_na as UpdateUserName
	  ,convert(varchar, M.upd_date, 120) as UpdateDateTime
  FROM [YumeiShop].[dbo].[SYSDESCMI] M
  join SYSDESCMP MP on MP.Id = M.Id
  left join SYSPASMI P on M.upd_no = P.pass_no 
  where MP.MnuId = @MnuId", new Hashtable() {
                {"@MnuId",new StructureSQLParameter(mnuId,System.Data.SqlDbType.Int)}
            });
            if (desc.Count > 0)
            {
                return View(desc[0]);
            }
            else
            {
                return new NoContentResult();
            }
        }

        public class Desc
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public string Content { get; set; }
            public string UpdateUserName { get; set; }
            public string UpdateDateTime { get; set; }
        }
    }
}
