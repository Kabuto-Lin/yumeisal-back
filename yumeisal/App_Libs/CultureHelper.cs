using KSIKernel_Core;
using Microsoft.AspNetCore.Html;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace yumeisal.App_Libs
{
    public static class CultureHelper
    {

        /// <summary>
        /// 取得合法語系名稱
        /// </summary>
        /// <param name="name">語系名稱 (e.g. en-US)</param>
        public static string getImplementedCulture(string name)
        {
            // give a default culture just in case
            string cultureName = getDefaultCulture();

            //check if it's implemented
            if (EnumHelper.TryGetValueFromDescription<LanguageEnum>(name))
                cultureName = name;

            return cultureName;
        }

        /// <summary>
        /// 取得預設 語系名稱
        /// </summary>
        /// <returns></returns>
        public static string getDefaultCulture()
        {
            return LanguageEnum.TChinese.GetDescription();
        }

        /// <summary>
        /// 取得目前 語系
        /// </summary>
        /// <returns></returns>
        public static LanguageEnum getCurrentLanguage()
        {
            var currentCulture = Thread.CurrentThread.CurrentCulture.Name;

            // get implemented culture name
            currentCulture = getImplementedCulture(currentCulture);

            // get language by implemented culture name
            return EnumHelper.GetValueFromDescription<LanguageEnum>(currentCulture);
        }

        public static DataTable getCultureOpData(string tableName = "Culture")
        {
            DataTable opData = new DataTable(tableName);
            opData.Columns.Add("KEY", typeof(int));
            opData.Columns.Add("DESC", typeof(string));

            foreach (var lang in Enum.GetValues(typeof(LanguageEnum)).Cast<LanguageEnum>())
            {
                DataRow dr = opData.NewRow();
                dr["KEY"] = (int)lang;
                dr["DESC"] = lang.ToString();
                opData.Rows.Add(dr);
            }

            return opData;
        }

        /// <summary>  
        /// Localized JavaScript bundle   
        /// </summary>  
        /// <param name="fileName"></param>  
        /// <returns></returns>  
//        public static HtmlString LocalizedJsBundle(string fileName)
//        {
//            string localized = getCurrentLanguage().GetDescription();
//            if (localized != "")
//            {
//                fileName = string.Concat(fileName, "_", localized);
//            }

//#if DEBUG
//            fileName = fileName.Replace("~", "");
//            var output = new HtmlString(String.Format("<script src=\"{0}\">test</script>", fileName));
//#else
//                        var output = (HtmlString)System.Web.Optimization.Scripts
//                            .Render(fileName);
//#endif

//            return output;
//        }
    }
}
