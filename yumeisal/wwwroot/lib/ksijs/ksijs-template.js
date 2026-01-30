/*
* Ksijs JavaScript Addon
* Template
* 
* @版本:v1.0.0
* @更新日期:
* @說明:
*       NgGrid欄位Template
*       
*/

'use strict';


function getCellTemplate(a_maxLen) {
    return "<input ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" maxlength=\"" + a_maxLen.toString() + "\" ng-focus=\"setOldValue($event)\"/>";
}

function getCellTemplate2(a_col_Name, a_error_Msg, a_maxLen) {
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" maxlength=\"" + a_maxLen.toString() + "\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\" />" +
           "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Qubtn(a_col_Name, a_error_Msg, a_maxLen, a_sender) {
    return "<div class=\"input-group\">" +
           "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" maxlength=\"" + a_maxLen.toString() + "\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\" />" +
           "<span class=\"input-group-addon btn btn-info \" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-click=\"doQuModal_D(\'" + a_sender + "\')\" >" +
           "<span class=\"caret\"></span> </span>" +
           "</div>" +
           "<i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";

}

//明細Grid 有子查詢按鍵_按鍵不控管是否唯讀
function getCellTemplate_Qubtn_NoReadOnly(a_col_Name, a_error_Msg, a_maxLen, a_sender) {
    return "<div class=\"input-group\">" +
           "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" maxlength=\"" + a_maxLen.toString() + "\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\" />" +
           "<span class=\"input-group-addon btn btn-info\" ng-click=\"doQuModal_D(\'" + a_sender + "\')\" >" +
           "<span class=\"caret\"></span> </span>" +
           "</div>" +
          "<i class=\"fa-solid fa-triangle-exclamation error-icon\" style=\"left: -24px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Select(a_option) {
    return "<select id=\"{{$parent.$parent.gridId}}_col.field\" ng-model=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC for m in " + a_option + "' ng-focus=\"setOldValue($event)\">"
           + "<option value=\"\"></option>"
           + "</select>";
}

function getCellTemplate_Select2(a_col_Name, a_error_Msg, a_option) {
    return "<select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC for m in " + a_option + "' ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this)\" ng-focus=\"setSelectOldValue(COL_FIELD)\">"
           + "<option value=\"\"></option>"
           + "</select>"
           + "<i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Select_Linked(a_col_Name, a_error_Msg, a_option,onchange) {
    return "<select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC for m in " + a_option + "' ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-init=\"onCellSelectChanged(this);" + onchange + "\" ng-change=\"onCellSelectChanged(this);" + onchange + "\" ng-focus=\"setSelectOldValue(COL_FIELD)\">"
           + "<option value=\"\"></option>"
           + "</select>"
           + "<i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Select_Group(a_col_Name, a_error_Msg, a_option) {
    return "<select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC group by m.GROUP for m in " + a_option + "' ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this)\" ng-focus=\"setSelectOldValue(COL_FIELD)\">" +
           + "<option value=\"\"></option>"
           + "</select>"
           + "<i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>" ;
}

function getCellTemplate_Select_FilterByField(a_col_Name, a_error_Msg, a_option, a_filter_FieldName) {
    return "<select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC for m in " + a_option + "| filter: {GROUP:row.entity." + a_filter_FieldName + "}' ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this,'{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setSelectOldValue(COL_FIELD)\">" +
           + "<option value=\"\"></option>"
           + "</select>"
           + "<i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

//Filter By Function
function getCellTemplate_Select_Filter(a_col_Name, a_error_Msg, a_option, a_filter) {
    return "<select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC for m in " + a_option + "| filter: " + a_filter + "(KEY, row.entity)' ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this,'{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\">" +
           + "<option value=\"\"></option>"
           + "</select>"
           + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Select_NoEmpty(a_col_Name, a_error_Msg, a_option) {
    return "<select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC for m in " + a_option + "' ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this)\" ng-focus=\"setOldValue($event)\">"
           + "</select>"
           + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

//----------Combobox--------------------------------------------

function getCellTemplate_Combobox(a_option) {
    return "<ui-select id=\"{{$parent.$parent.gridId}}_col.field\" ng-click=\"row.toggleSelected($event)\" ng-model=\"COL_FIELD\" theme=\"bootstrap\" ng-change=\"onCellSelectChanged(this)\" ng-focus=\"setSelectOldValue(COL_FIELD)\"> "
        + " <ui-select-match placeholder=\"選擇...\">{{ $select.selected.DESC }}</ui-select-match>"
        + " <ui-select-choices position=\"down\" repeat=\"m.KEY as m in " + a_option + " | propsFilter: { KEY: $select.search, DESC: $select.search }\"> "
        + " <div ng-bind-html=\"m.DESC | highlight: $select.search\"></div> "
        + " </ui-select-choices></ui-select> ";
}

function getCellTemplate_Combobox2(a_col_Name, a_error_Msg, a_option) {
    return "<div><ui-select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" ng-model=\"COL_FIELD\" theme=\"bootstrap\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this)\" ng-focus=\"setSelectOldValue(COL_FIELD)\"> "
        + " <ui-select-match placeholder=\"選擇...\">{{ $select.selected.DESC }}</ui-select-match>"
        + " <ui-select-choices position=\"down\" repeat=\"m.KEY as m in " + a_option + " | propsFilter: { KEY: $select.search, DESC: $select.search }\"> "
        + " <div ng-bind-html=\"m.DESC | highlight: $select.search\"></div> "
        + " </ui-select-choices></ui-select> "
        + " <i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i></div> ";
}

function getCellTemplate_Combobox_Group(a_col_Name, a_error_Msg, a_option,groupField) {
    return "<ui-select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" ng-model=\"COL_FIELD\" theme=\"bootstrap\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this)\" ng-focus=\"setSelectOldValue(COL_FIELD)\"> "
        + " <ui-select-match placeholder=\"選擇...\">{{ $select.selected.DESC }}</ui-select-match>"
        + " <ui-select-choices position=\"down\" group-by=\"'" + groupField + "'\" repeat=\"m.KEY as m in " + a_option + " | propsFilter: { KEY: $select.search, DESC: $select.search }\"> "
        + " <div ng-bind-html=\"m.DESC | highlight: $select.search\"></div> "
        + " </ui-select-choices></ui-select> "
        + " <i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i> ";
}


function getCellTemplate_CB(a_col_Name) {
    return "<div class=\"checkBoxCell\"><input type=\"checkbox\" ng-model=\"COL_FIELD\" grid-cell-checkbox=\"COL_FIELD\" ng-true-value=\"'Y'\" ng-false-value=\"'N'\" ng-change=\"onCellSelectChanged(this,\'{{$parent.$parent.gridId}}\',row.entity,'" + a_col_Name + "\')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\" /></div>";
}


function getCellTemplate_CB2(a_col_Name, a_true, a_false) {
    return "<input type=\"checkbox\" class=\"checkBoxCell\" ng-model=\"COL_FIELD\" grid-cell-checkbox=\"COL_FIELD\" ng-true-value=\"" + a_true + "\" ng-false-value=\""+a_false + "\" ng-change=\"onCellSelectChanged(this,\'{{$parent.$parent.gridId}}\',row.entity,'" + a_col_Name + "\')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\" />";
 }

//true =1, false =0
//此方式需搭配watch使用
//function getCellTemplate_CB10(a_col_Name) {
    //return "<input type=\"checkbox\" class=\"checkBoxCell\" ng-model=\"COL_FIELD\" grid-cell-checkbox=\"COL_FIELD\" ng-true-value=\"1\" ng-false-value=\"0\" ng-checked=\"COL_FIELD == 1||COL_FIELD == '1'\" ng-change=\"onCellSelectChanged(this,\'{{$parent.$parent.gridId}}\',row.entity,'" + a_col_Name + "\')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\" />";
///}

function getCellTemplate_Integer(a_col_Name, a_error_Msg) {
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" select-on-focus class=\"form-control\" ng-model=\"COL_FIELD\" onlyInteger ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onChangeGridCell(this,row.entity, '" + a_col_Name + "',COL_FIELD)\" />"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Number() {
    return "<input ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\"  only-number ng-focus=\"setOldValue($event)\" />"
    + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Number(a_col_Name, a_error_Msg, a_length) {
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-number maxlength=\"" + a_length.toString() + "\" ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
    + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Number_F_testOnBlur(a_col_Name, a_length, a_error_Msg) {
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" select-on-focus class=\"form-control\" ng-model=\"COL_FIELD\" only-number" + a_length.toString() + " ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-blur=\"onBlurGridCell(this,row.entity, '" + a_col_Name + "',$event)\"  ng-change=\"onChangeGridCell(this,row.entity, '" + a_col_Name + "',COL_FIELD)\"/>"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

//正整數
function getCellTemplate_PNumber(a_col_Name, a_error_Msg, a_length) {
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-number maxlength=\"" + a_length.toString() + "\" ng-focus=\"setOldValue($event)\" onfocus=\"$(this).select();\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"canEdit_D('{{$parent.$parent.gridId}}',infor,'" + a_col_Name + "') || isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" only-p-integer />"
    + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}


//a_Int:整數位數
//a_Dec:小數位數
function getCellTemplate_Money(a_col_Name, a_error_Msg, a_length, a_Int, a_Dec) {
    if (a_Int && a_Dec) {
        return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-money-onblur only-money-int=\"" + a_Int + "\" only-money-dec=\"" + a_Dec + "\" maxlength=\"" + a_length.toString() + "\" ng-focus=\"setOldValue($event);\" onfocus=\"$(this).select();\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
+ "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
    } else {
        return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-money-onblur maxlength=\"" + a_length.toString() + "\" ng-focus=\"setOldValue($event)\" onfocus=\"$(this).select();\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
   + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
    }
}


function getCellTemplate_Number_F(a_col_Name, a_length, a_error_Msg) {
    //return "<input id=\"{{$parent.$parent.gridId}}_" + col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-required=\"true\" only-number />"
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-number=\"" + a_length.toString() + "\" ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Number2(a_col_Name, a_error_Msg) {
    //return "<input id=\"{{$parent.$parent.gridId}}_" + col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-required=\"true\" only-number />"
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-number ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Number3(a_col_Name, a_error_Msg) {
    //return "<input id=\"{{$parent.$parent.gridId}}_" + col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-required=\"true\" only-number />"
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-number3 ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Number4(a_col_Name, a_error_Msg) {
    //return "<input id=\"{{$parent.$parent.gridId}}_" + col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-required=\"true\" only-number />"
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-number4 ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}
/*
function getCellTemplate_Date(){
    return "<ng-form name=\"dateForm\"> " +
    "<input id=\"COL_FIELD\" name=\"test\" ng-input=\"COL_FIELD\" class=\"form-control datepicker\" ng-model=\"COL_FIELD\" only-date />" +
    "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"dateForm.COL_FIELD.$error.required\" data-bs-toggle=\"tooltip\" data-bs-placement\=\"right\" title=\"【日期參數1】不可空白!\"></i>" +
    "<i class=\"fa-solid fa-triangle-exclamation error-icon\"  data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【日期參數1】有誤!\"></i>" +
    "</ng-form>";
}
*/
function getCellTemplate_Date(a_col_Name, a_error_Msg) {
    //return "<input id=\"{{$parent.$parent.gridId}}_" + col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" class=\"form-control datepicker\" ng-model=\"COL_FIELD\" ng-required=\"true\" only-date />"
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"cell_DateClick(row, $event) \" class=\"form-control datepicker\" ng-model=\"COL_FIELD\" only-date select-on-focus ng-focus=\"setOldValue($event)\"  ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\"/>"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError_Date('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】有誤!\"></i>";
}

function getCellTemplate_DateTW(a_col_Name, a_error_Msg) {
    //return "<input id=\"{{$parent.$parent.gridId}}_" + col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" class=\"form-control datepicker\" ng-model=\"COL_FIELD\" ng-required=\"true\" only-date />"
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"cell_DateClick(row, $event) \" class=\"form-control datepicker-tw-roc\" ng-model=\"COL_FIELD\" only-date-tw select-on-focus ng-focus=\"setOldValue($event)\"  ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\"  only-date-tw/>"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError_Date('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】有誤!\"></i>";
}

function getCellTemplate_DateTime() {
    return "<input ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-date-time select-on-focus ng-focus=\"setOldValue($event)\" />";
}

function getCellTemplate_DateTime2(a_col_Name, a_error_Msg) {
    return "<input ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-date-time select-on-focus ng-focus=\"setOldValue($event)\"  ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\"/>" +
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>"
        ;
}
function getCellTemplate_DateTime3(a_col_Name, a_error_Msg) {
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" type=\"text\" class=\"form-control datetimepicker\" ng-model=\"COL_FIELD\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" only-date-time />"
        + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>"
        + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError_Date('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】有誤!\"></i>";
}

//a_Content eg:{{\COL_FIELD\}}
function getCellTemplate_Common_lbl(a_Content) {
    if (a_Content) {
        return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >" + a_Content + "</span></div>";
    } else {
        return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >"+"{{\COL_FIELD\}}"+"</span></div>";
    }
}

//民國7碼yyymmdd轉yyy/mm/dd
function getCellTemplate_DateTime_lbl_tw() {
    return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >{{\COL_FIELD| twDateFilter\}}</span></div>";
}

//金額格式
function getCellTemplate_Money_lbl(a_fractionSize) {
    if (typeof a_fractionSize == undefined || a_fractionSize === null || a_fractionSize === "") {
        return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;text-align:right;float:right;\" >{{\COL_FIELD| number\}}</span></div>";
    } else {
        return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;text-align:right;float:right;\" >{{\COL_FIELD| number:" + a_fractionSize + "\}}</span></div>";
    }
    
}

function getCellTemplate_DateTime_lbl() {
    return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >{{\COL_FIELD| date:'yyyy/MM/dd HH:mm:ss'\}}</span></div>";
}

function getCellTemplate_Date_lbl() {
    return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >{{\COL_FIELD| date:'yyyy/MM/dd'\}}</span></div>";
}

function getCellTemplate_Int_lbl() {
    return "<div class=\"ngCellText number\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >{{\COL_FIELD| number : 0\}}</span></div>";
}

//
function getCellTemplate_Num_lbl(a_fra) {
    return "<div class=\"ngCellText number\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >{{\COL_FIELD| number : " + a_fra + "\}}</span></div>";
}

function getCellTemplate_RemoveRow() {
    return "<button class='btn btn-link cellBtn'  type='button' ng-click='doRemoveRow($event)' ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'BTN_DEL')\"  tabindex=\"-1\"><i class='fa-solid fa-xmark'></i></button>";
    //return "<i class='fa-solid fa-xmark cellBtn' ng-click='doRemoveRow($event)' ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'BTN_DEL')\" tabindex=\"-1\"></i>";
}

//批次程式使用
function getCellTemplate_RemoveRowBatch() {
    return "<button class='btn btn-link cellBtn'  type='button' ng-click='doRemoveRowBatch($event)' ng-disabled=\"isReadOnly('{{$parent.$parent.gridId}}',row.entity,'BTN_DEL')\"  tabindex=\"-1\"><i class='fa-solid fa-xmark'></i></button>";
}

function getCellTemplate_CopyRow() {
    return "<button class='btn btn-link cellBtn'  type='button' ng-click='doCopyRow($event)' ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'BTN_COPY')\" tabindex=\"-1\"><i class='fa-solid fa-plus'></i></button>";
    //return "<i class='fa-solid fa-plus cellBtn' ng-click='doCopyRow($event)' tabindex=\"-1\"></i>";
}

function getCellTemplate_GetRow() {
    return "<button class='btn btn-link cellBtn'  type='button' ng-click='doGetRow($event)' ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'BTN_GETROW')\" tabindex=\"-1\"><i class='glyphicon glyphicon-download-alt'></i></button>";
    // return "<i class='fa-solid fa-download cellBtn' ng-click='doGetRow($event)' tabindex=\"-1\">選</i>";
}
//欄位連結
function getCellTemplate_href() {
    return '<div  class=\"ngCellText\" ><a ng-click="ShowField(row.entity,col.field);" style="color:red" href="#">{{row.entity[col.field]}}</a></div>';
}

function getHeaderCellTemplate_Multi_Line() {
    var l_myHeaderCellTemplate = '<div class="ngHeaderSortColumn {{col.headerClass}}" ng-style="{cursor: col.cursor}" ng-class="{ ngSorted: !noSortVisible }">' +
  '<div ng-click="col.sort($event)" ng-class="\'colt\' + col.index" class="ngHeaderText"><div style="white-space: normal">{{col.displayName}}</div></div>' +
  '<div class="ngSortButtonDown" ng-show="col.showSortButtonDown()"></div>' +
  '<div class="ngSortButtonUp" ng-show="col.showSortButtonUp()"></div>' +
  '<div class="ngSortPriority">{{col.sortPriority}}</div>' +
  '</div>' +
  '<div ng-show="col.resizable" class="ngHeaderGrip" ng-click="col.gripClick($event)" ng-mousedown="col.gripOnMouseDown($event)"></div>';
    return l_myHeaderCellTemplate;
}

function getMenuTemplate() {
    var l_Template = "<div ng-show=\"showColumnMenu || showFilter\"  class=\"ngHeaderButton\" ng-click=\"toggleShowMenu()\">\r" +
  "\n" +
  "    <div><span style=\"margin:5px; color:navy\" class=\"glyphicon glyphicon-th\" aria-hidden=\"true\"></div>\r" +
  "\n" +
  "</div>\r" +
  "\n" +
  "<div ng-show=\"showMenu\" class=\"ngColMenu\">\r" +
  "\n" +
  "    <div ng-show=\"showFilter\">\r" +
  "\n" +
  "        <input placeholder=\"{{i18n.ngSearchPlaceHolder}}\" type=\"text\" ng-model=\"filterText\"/>\r" +
  "\n" +
  "    </div>\r" +
  "\n" +
  "    <div ng-show=\"showColumnMenu\">\r" +
  "\n" +
  "        <span class=\"ngMenuText\">{{i18n.ngMenuText}}</span>\r" +
  "\n" +
  "        <ul class=\"ngColList\">\r" +
  "\n" +
  "            <li class=\"ngColListItem\" ng-repeat=\"col in columns | ngColumns\">\r" +
  "\n" +
  "                <label><input ng-disabled=\"col.pinned\" type=\"checkbox\" class=\"ngColListCheckbox\" ng-model=\"col.visible\"/>{{col.displayName}}</label>\r" +
  "\n" +
  //"\t\t\t\t<a title=\"Group By\" ng-class=\"col.groupedByClass()\" ng-show=\"col.groupable && col.visible\" ng-click=\"groupBy(col)\"></a>\r" +
  //"\n" +
  //"\t\t\t\t<span class=\"ngGroupingNumber\" ng-show=\"col.groupIndex > 0\">{{col.groupIndex}}</span>          \r" +
  "\n" +
  "            </li>\r" +
  "\n" +
  "        </ul>\r" +
  "\n" +
  "    </div>\r" +
  "\n" +
  "</div>";
    return l_Template;
}

//明細Header Checkbox
function getCheckboxHeaderTemplate() {
    var l_checkboxHeaderTemplate =
      "<input class=\"ngSelectionHeader\" type=\"checkbox\" ng-show=\"multiSelect\" ng-model=\"allSelected\" ng-change=\"toggleSelectAll(allSelected)\" ng-disabled=\"master.allReadOnly\"/>"
    return l_checkboxHeaderTemplate;
}

//明細Checkbox
function getCheckboxCellTemplate() {
    var l_checkboxCellTemplate =
      "<div class=\"ngSelectionCell\"><input tabindex=\"-1\" class=\"ngSelectionCheckbox\" type=\"checkbox\" ng-checked=\"row.selected\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'BTN_CHECK')\"/></div>";
    return l_checkboxCellTemplate;
}