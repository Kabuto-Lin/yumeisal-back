using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web;
using KSIKernel_Core;
using yumeisal.App_Libs;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;

namespace yumeisal.App_Libs
{
    public static class CustomHtmlHelper
    {
        /// <summary>
        /// 取得模組按鈕
        /// </summary>
        /// <param name="helper"></param>
        /// <param name="navBtn">按鈕類別</param>
        /// <param name="name">按鈕名稱</param>
        /// <param name="htmlAttributes">自訂義屬性</param>
        /// <returns></returns>
        public static IHtmlContent LayoutButton(this IHtmlHelper helper, NavBtn navBtn,string name,object htmlAttributes = null)
        {
            TagBuilder builder = new TagBuilder("button");
            
            string defaultId = "";
            string defaultClass = "";
            string defaultNgClick = "";
            string defaultNgDisabled = "";
            string defaultTitle = "";
            //string tagInnerHtml = "";
            var tagInnerHtml = new TagBuilder("i");
            var spanHtml = new TagBuilder("span");

            switch (navBtn) {
                case NavBtn.Ins:
                    defaultId = "btnIns";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doInsert($event)";
                    defaultNgDisabled = "!isBtnShow('insert')";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-plus\"></i><span class=\"d-none d-md-inline\">{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-plus");
                    spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.Save:
                    defaultId = "btnSave";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doSave()";
                    defaultNgDisabled = "!isBtnShow('save')";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-regular fa-floppy-disk\"></i><span class=\"d-none d-md-inline\">{name}</span>";
                    tagInnerHtml.AddCssClass("fa-regular fa-floppy-disk");
                    spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.Copy:
                    defaultId = "btnCopy";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doCopy($event)";
                    defaultNgDisabled = "!isBtnShow('copy')";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-regular fa-copy\"></i><span class=\"d-none d-md-inline\">{name}</span>";
                    tagInnerHtml.AddCssClass("fa-regular fa-copy");
                    spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.Del:
                    defaultId = "btnDel";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doDelete($event)";
                    defaultNgDisabled = "!isBtnShow('delete')";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-regular fa-trash-can\"></i><span class=\"d-none d-md-inline\">{name}</span>";
                    tagInnerHtml.AddCssClass("fa-regular fa-trash-can");
                    spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.Search:
                    defaultId = "btnSearch";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doShowSearchModal($event)";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-magnifying-glass\"></i><span class=\"d-none d-md-inline\">{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-magnifying-glass");
                    spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.PrintOption:
                    defaultId = "btnPrintOption";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doShowPrintOption($event)";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-print\"></i><span class=\"d-none d-md-inline\">{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-print");
                    spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.ExpXls:
                    defaultId = "btnExpXls";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doExpXLS()";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-file-excel\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-file-excel");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.ExportOds:
                    defaultId = "btnExpOds";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doExportODS()";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-file-excel\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-file-excel");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.ExpDetailXls:
                    defaultId = "btnExpDetailXls";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doExpDetailXLS()";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-file-excel\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-file-excel");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.Print:
                    defaultId = "btnPrintPdf";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doPrint('PDF',$event)";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-file-pdf\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-file-pdf");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.PreviewPdf:
                    defaultId = "btnPreviewPdf";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doPrint('PREVIEW',$event)";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-eye\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-eye");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.Xls:
                    defaultId = "btnXls";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doPrint('XLS',$event)";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-file-excel\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-file-excel");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.Ods:
                    defaultId = "btnOds";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doPrint('ODS',$event)";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-file-excel\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-file-excel");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.Doc:
                    defaultId = "btnDoc";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doPrint('DOC',$event)";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-file-word\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-file-word");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.Odt:
                    defaultId = "btnOdt";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doPrint('ODT',$event)";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-file-word\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-file-word");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.BatchPrintSetting:
                    defaultId = "btnBatchPrintSetting";
                    defaultClass = "btn btn-main";
                    defaultNgClick = "doQuModal('batchPrintSetting')";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-table-list\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-table-list");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    break;
                case NavBtn.GoBack:
                    defaultId = "btnGoBack";
                    defaultClass = "btn btn-function";
                    defaultNgClick = "goBack($event)";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-regular fa-circle-left\"></i><span class=\"d-none d-md-inline\">{name}</span>";
                    tagInnerHtml.AddCssClass("fa-regular fa-circle-left");
                    spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    builder.Attributes.Add("ng-show", "isBtnShow('goback')");
                    break;
                case NavBtn.Close:
                    defaultId = "btnClose";
                    defaultClass = "btn btn-function window_close";
                    defaultNgClick = "doModalClose($event)";
                    defaultNgDisabled = "isBtnShow('goback')";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-regular fa-circle-xmark\"></i><span class=\"d-none d-md-inline\">{name}</span>";
                    tagInnerHtml.AddCssClass("fa-regular fa-circle-xmark");
                    spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    builder.Attributes.Add("ng-show", "isQuModal && !isBtnShow('goback')");
                    builder.Attributes.Add("data-dismiss", "modal");
                    break;
                case NavBtn.First:
                    defaultId = "btnFirst";
                    defaultClass = "btn btn-function";
                    defaultNgClick = "doGoFirst($event)";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-backward-step\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-backward-step");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    builder.Attributes.Add("ng-show", "isBtnShow('first')");
                    break;
                case NavBtn.Prior:
                    defaultId = "btnPrior";
                    defaultClass = "btn btn-function";
                    defaultNgClick = "doGoPrior($event)";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-angle-left\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-angle-left");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    builder.Attributes.Add("ng-show", "isBtnShow('prior')");
                    break;
                case NavBtn.Last:
                    defaultId = "btnLast";
                    defaultClass = "btn btn-function";
                    defaultNgClick = "doGoLast($event)";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-forward-step\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-forward-step");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    builder.Attributes.Add("ng-show", "isBtnShow('last')");
                    break;
                case NavBtn.Next:
                    defaultId = "btnNext";
                    defaultClass = "btn btn-function";
                    defaultNgClick = "doGoNext($event)";
                    defaultNgDisabled = "";
                    defaultTitle = name;
                    //tagInnerHtml = $"<i class=\"fa-solid fa-angle-right\"></i><span>{name}</span>";
                    tagInnerHtml.AddCssClass("fa-solid fa-angle-right");
                    //spanHtml.AddCssClass("d-none d-md-inline");
                    spanHtml.InnerHtml.AppendHtml(string.Format("{0}", name));
                    //tagInnerHtml.InnerHtml.AppendHtml(spanHtml);
                    builder.Attributes.Add("ng-show", "isBtnShow('next')");
                    break;
            }

            builder.Attributes.Add("type", "button");
            builder.Attributes.Add("id", defaultId);
            builder.Attributes.Add("class", defaultClass);
            builder.Attributes.Add("ng-click", defaultNgClick);
            builder.Attributes.Add("ng-disabled", defaultNgDisabled);
            builder.Attributes.Add("title", defaultTitle);
            builder.InnerHtml.AppendHtml(tagInnerHtml);
            builder.InnerHtml.AppendHtml(spanHtml);

            if (htmlAttributes != null)
            {
                builder.MergeAttributes(new RouteValueDictionary(AnonymousObjectToHtmlAttributes(htmlAttributes)),true);
            }

            string result = "";

            using (var writer = new StringWriter())
            {
                builder.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
                result = writer.ToString();
            }
            //return String.Create(builder.ToString(TagRenderMode.Normal));
            return new HtmlString(result);
        }

        /// <summary>
        /// 判斷按鈕是否存在
        /// </summary>
        /// <param name="navBtn"></param>
        /// <returns></returns>
        public static bool HasButton(NavBtn navBtn, dynamic ViewBag)
        {
            if ((ViewBag.NavBtns != null) && ((HashSet<NavBtn>)ViewBag.NavBtns).Contains(navBtn))
            {
                return true;
            }
            return false;
        }

        /// <summary>
        /// 將屬性為 _ 轉換為 - 
        /// 例如: data_type => data-type
        /// </summary>
        /// <param name="htmlAttributes"></param>
        /// <returns></returns>
        private static RouteValueDictionary AnonymousObjectToHtmlAttributes(object htmlAttributes)
        {
            RouteValueDictionary result = new RouteValueDictionary();
            if (htmlAttributes != null)
            {
                foreach (System.ComponentModel.PropertyDescriptor property in System.ComponentModel.TypeDescriptor.GetProperties(htmlAttributes))
                {
                    result.Add(property.Name.Replace('_', '-'), property.GetValue(htmlAttributes));
                }
            }
            return result;
        }
    }
}