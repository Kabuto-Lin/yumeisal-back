/*
* Ksijs JavaScript Addon
* Common
* 
* @版本:v1.0.0
* @更新日期:
* @說明:
*       共用的JS方法
*       
*/
'use strict';

//擴充String format 
//'{0}{1}'.format('test1','test2'); => 'test1test2'
String.prototype.format = String.prototype.f = function () {
    var s = this,
        i = arguments.length;
    while (i--) {
        s = s.replace(new RegExp('\\{' + i + '\\}', 'gm'), arguments[i]);
    }
    return s;
};


//參數設定產生器
var ksiConfigGenerate = function (obj) {
    var config = {};
    config._default = {
        //是否在欄位按下Enter時，跳至下一欄位 true false
        common_isInputEnterToNext: true,

        //日期選擇器西元年西元值日期格式
        common_datepickerDateFormat: 'yy/mm/dd',

        //日期選擇器民國年西元值日期格式
        common_datepickerTwAdDateFormat: 'yy/mm/dd',

        //日期選擇器民國年民國值日期格式
        common_datepickerTwROCDateFormat: 'yy/mm/dd'
    };

    config.config = {};

    if (typeof obj !== 'object') {
        throw ksijsLocalized.common.configIsNotObjectMsg;
    } else {
        config.config = obj;
    };

    config.getValue = function (key) {
        return typeof config.config[key] === 'undefined' ? config._default[key] : config.config[key];
    }

    config.getDefaultValue = function (key) {
        return config._default[key];
    }

    config.addConfig = function (addObj) {
        if (typeof addObj !== 'object') {
            throw ksijsLocalized.common.configIsNotObjectMsg;
        } else {
            for (var o in addObj) {
                config.config[o] = addObj[o];
            }
        };
    }

    return config;
}

//載入設定檔
var ksiConfig = ksiConfigGenerate(myConfig);


var copyRow = function (a_obj) {
    if (a_obj == null || typeof (a_obj) != 'object')
        return a_obj;
    var l_temp = a_obj.constructor();
    for (var l_key in a_obj)
        l_temp[l_key] = copyRow(a_obj[l_key]);
    return l_temp;
}

//copy row with execlude
//排除某些欄位不copy
//a_exec = 'col1;col2;col3'
var copyRowWithExec = function (a_obj, a_exec) {
    if (a_obj == null || typeof (a_obj) != 'object')
        return a_obj;
    var l_temp = a_obj.constructor();
    for (var l_key in a_obj)
    {
        if (!isInArrayStr(l_key, a_exec))
          l_temp[l_key] = copyRowWithExec(a_obj[l_key]);
    }
    return l_temp;
}

//copy Value with execlude
//排除某些欄位不copy
//a_exec = array of string ['col1','col2','col3']
var copyValueWithExec = function (a_dstObj, a_srcObj, a_exec) {
    if (a_dstObj == null || typeof (a_dstObj) != 'object')
        return;
    if (a_srcObj == null || typeof (a_srcObj) != 'object')
        return;
    for (var l_key in a_srcObj) {
        if (!isInArray(l_key, a_exec))
            a_dstObj[l_key] = a_srcObj[l_key];
    }
}

var newRow = function (a_obj) {
    if (a_obj == null || typeof (a_obj) != 'object')
        return a_obj;
    var l_temp = a_obj.constructor();
    for (var l_key in a_obj)
        l_temp[l_key] = null;
    return l_temp;
}

//判斷字串是否在陣列中
//a_srcFieldsArr 為陣列
var isInArray = function (a_str, a_srcFieldsArr) {
    if (a_str == null) return false;
    if (a_srcFieldsArr == null) return false;
    for (var l_str in a_srcFieldsArr) {
        if (a_srcFieldsArr[l_str].toUpperCase() == a_str.toUpperCase())
            return true;
    }
    return false;
}

//判斷字串是否在以;為分格的字串（陣列）中
//a_srcFields 為字串; 例:'abcd;23;23'
var isInArrayStr = function (a_str, a_srcFields) {
    if (a_srcFields == null) return false;
    if (a_srcFields == '') return false;
    var l_arr = a_srcFields.toString().split(";");
    for (var l_str in l_arr) {
        if (l_arr[l_str].toUpperCase() == a_str.toUpperCase())
            return true;
    }
    return false;
}

var padLeft = function (str, lenght) {
    if (str.length >= lenght)
        return str;
    else
        return padLeft("0" + str, lenght);
}

var padRight = function (str, lenght) {
    if (str.length >= lenght)
        return str;
    else
        return padRight(str + "0", lenght);
}

var newDeltaRow = function ()
{ var l_dr = new Object(); l_dr.oldRow = null; l_dr.newRow = null; return l_dr; }


var newDeltaDetail = function ()
{ var l_d = new Object(); l_d.id = ''; l_d.rows = []; return l_d; }

var newDeltaMD = function ()
{ var l_d = new Object(); l_d.searchData = null; l_d.prog_No = nvl(window._Prog_No, ''); l_d.prog_Id = nvl(window._Prog_Id, ''); l_d.userId = ""; l_d.type = ""; l_d.masterRow = newDeltaRow(); l_d.masterRows = []; l_d.details = []; return l_d; }

var newDeltaQuOther = function ()
{ var l_d = new Object(); l_d.name = ''; l_d.oldRow = new Object(); return l_d; }


//使用RowId來找到資料在Row Array中的位置
var getRowByField = function (a_Field, a_Value, a_srcRows) {
    if ((a_srcRows == null) || (a_srcRows.length == 0)) return null;
    if (typeof (a_srcRows[0][a_Field]) == "undefined") {
        var msg = ksijsLocalized.common.getRowByFieldMsg.format(a_Field, a_srcRows.toString());
        swal(msg, '', 'warning').catch(swal.noop);
        return null;
    }
    var i = -1;
    for (var l_row in a_srcRows) {
        i++;
        if (a_srcRows[l_row][a_Field] == a_Value)
            return a_srcRows[l_row];
    }
    return null;
}

//使用RowId來找到資料在Row Array中的位置
var indexOfRowId = function (a_rowId, a_srcRows) {
    if ((a_srcRows == null) || (a_srcRows.length == 0)) return -1;
    if (typeof (a_srcRows[0]["ROWSEQ"]) == "undefined") {
        var msg = ksijsLocalized.common.indexOfRowIdMsg.format(a_srcRows.toString());
        swal(msg, '', 'warning').catch(swal.noop);
        return -1;
    }
    var i = -1;
    for (var l_row in a_srcRows) {
        i++;
        if (a_srcRows[l_row]["ROWSEQ"] == a_rowId)
            return i;
    }
    return i;
}
//找到a_row在Row Array中的位置
var indexOfRow = function (a_row, a_srcRows) {
    if (a_row == null) return -1;
    var l_rowId = a_row["ROWSEQ"];
    if (l_rowId == null) return -1;
    return indexOfRowId(l_rowId, a_srcRows);
}

//找到鄰近（上一筆或下一筆）資料RowIndex, Index為-1表示找不到（for delete）
var getNearRowIndex = function (a_row, a_srcRows) {
    var l_pos = indexOfRow(a_row, a_srcRows)
    var l_priorPos = 0;
    //找不到目前這筆
    if (l_pos == -1)
        return -1;
        //目前這筆是第1筆
    else if (l_pos == 0) {
        //則回傳下一筆
        if (a_srcRows.length > 1)
            return 1;
        else return -1;
    }
    else {
        l_priorPos = l_pos - 1;
        return l_priorPos;
    }
}

//找到鄰近（上一筆或下一筆）資料（for delete）
var getNearRow = function (a_row, a_srcRows) {
    var l_priorRowIndex = getNearRowIndex(a_row, a_srcRows);
    if (l_priorRowIndex == -1) {
        return null;
    } else return a_srcRows[l_priorRowIndex];
}

//找到鄰近（上一筆或下一筆）資料（for delete）, 因為有排序問題，故加入RowMap
var getNearRowWithMap = function (a_row, a_srcRows, a_rowMap) {
    if (a_rowMap.length == 0) return null;
    //目前Row在實際Data中的index
    var l_pos = indexOfRow(a_row, a_srcRows);
    if (l_pos == -1) return null;
    var l_pos_map = 0;
    //用rowMap推算目前Row在View中的index
    l_pos_map = a_rowMap[l_pos];

    //最近一筆=在View中的index -1
    if (l_pos_map == 0)
      l_pos_map = 1;
    else if (l_pos_map > 0)
      l_pos_map--;
    var l_priorRowIndex = -1;
    //最近一筆在實際資料的index
    for (var i = 0; i < a_rowMap.length; i++) {
        if (a_rowMap[i] == l_pos_map)
        {
            l_priorRowIndex = i;
            break;
        }
    }
    if (l_priorRowIndex == -1) {
        return null;
    } else return a_srcRows[l_priorRowIndex];
}

//找到上一筆資料RowId, RowId為0表示找不到
var getNearRowId = function (a_row, a_srcRows) {
    var l_nearRow = getNearRow(a_row, a_srcRows);
    if (l_nearRow == null)
        return 0;
    else return l_nearRow["ROWSEQ"];
}


//找到上一筆資料RowId, RowId為0表示找不到, 因為有排序問題，故加入RowMap
var getNearRowIdWithMap = function (a_row, a_srcRows, a_rowMap) {
    var l_nearRow = getNearRowWithMap(a_row, a_srcRows, a_rowMap);
    if (l_nearRow == null)
        return 0;
    else return l_nearRow["ROWSEQ"];
}



//找到上一筆資料RowId, Index為-1表示找不到
var getPriorRowIndex = function (a_row, a_srcRows) {
    var l_pos = indexOfRow(a_row, a_srcRows)
    //找不到目前這筆
    if (l_pos == -1)
        return -1;
        //目前這筆是第1筆
    else if (l_pos == 0) {
        return -1; //則回傳第-1筆
    }
    else {
        return l_pos - 1;
    }
}

//找到下一筆資料RowId, Index為-1表示找不到
var getNextRowIndex = function (a_row, a_srcRows) {
    var l_pos = indexOfRow(a_row, a_srcRows)
    //找不到目前這筆
    if (l_pos == -1)
        return -1;
        //目前這筆是第end筆
    else if (l_pos == a_srcRows.length - 1) {
        return -1;  //則回傳第-1筆
    }
    else {
        return l_pos + 1;
    }
}

//找到Row Array中最大RowId
var getMaxRowId = function (a_srcRows) {
    if ((a_srcRows == null) || (a_srcRows.length == 0)) return 0;
    var i = 0;
    for (var l_row in a_srcRows) {
        if (typeof (a_srcRows[l_row]["ROWSEQ"]) == "undefined") {
            var msg = ksijsLocalized.common.getMaxRowIdUdfMsg.format(a_srcRows[l_row].toString());
            swal(msg, '', 'warning').catch(swal.noop);
            return -1;
        }
        if (a_srcRows[l_row]["ROWSEQ"] == null) {
            var msg = ksijsLocalized.common.getMaxRowIdNullMsg.format(a_srcRows[l_row].toString());
            swal(msg, '', 'warning').catch(swal.noop);
            return -1;
        }
        if (a_srcRows[l_row]["ROWSEQ"] > i)
            i = a_srcRows[l_row]["ROWSEQ"];
    }
    return i;
}

//設定Insert資料的RowId
var setNewRowId = function (a_row, a_srcRows) {
    if (a_row == null) {
        var msg = ksijsLocalized.common.setNewRowIdMsg1.format(a_row.toString());
        swal(msg, '', 'warning').catch(swal.noop);
        return false;
    }
    if (a_srcRows == null) {
        var msg = ksijsLocalized.common.setNewRowIdMsg2.format(a_srcRows.toString());
        swal(msg, '', 'warning').catch(swal.noop);
        return false;
    }
    var l_max = getMaxRowId(a_srcRows);
    if (l_max == -1) return false;
    a_row["ROWSEQ"] = l_max + 1;
    return true;
}


/*
ng-Grid DoubleClick row plugin
*/
function ngGridDoubleClick() {
    var self = this;
    self.$scope = null;
    self.myGrid = null;

    // The init method gets called during the ng-grid directive execution.
    self.init = function (scope, grid, services) {
        // The directive passes in the grid scope and the grid object which
        // we will want to save for manipulation later.
        self.$scope = scope;
        self.myGrid = grid;
        // In this example we want to assign grid events.
        self.assignEvents();
    };
    self.assignEvents = function () {
        // Here we set the double-click event handler to the header container.
        if (isMobileCheck()) {
            var touchtime = 0;
            var lastObject = null;
            self.myGrid.$canvas.on("click", function (event) {
                if (touchtime == 0) {
                    // set first click
                    touchtime = new Date().getTime();
                    lastObject = self.$scope.selectedItems[0];
                } else {
                    // compare first click to this click and see if they occurred within double click threshold
                    if (((new Date().getTime()) - touchtime) < 400) {
                        // double click occurred
                        if (self.$scope.selectedItems[0] === lastObject) {
                            self.onDoubleClick(event);
                        }
                        touchtime = 0;
                        lastObject = null;
                    } else {
                        // not a double click so set as a new first click
                        touchtime = new Date().getTime();
                        lastObject = self.$scope.selectedItems[0];
                    }
                }
            });
        } else {
            self.myGrid.$canvas.on('dblclick', self.onDoubleClick);
        }
    };
    // double-click function
    self.onDoubleClick = function (event) {
        self.myGrid.config.dblClickFn(self.$scope.selectedItems[0],event);
        self.$scope.$apply();

    };
}


//回傳貨幣格式.
//argValue檢查值.
function AdjMoneyFormat(argValue) {
    var isMinus = false;
    var tempValue = argValue;
    var decimalValue = "";
    var dotValue = "";
    var dotIndex;
    var splitValue;
    var finalValue = "";
    var shiftIndex;
    //先檢查是否有輸入負數.
    if (argValue.indexOf("-", 0) == 0) {
        isMinus = true;
    }
    //把value中的逗號、負號取代掉 重新格式化.
    tempValue = ReplaceAll(tempValue, "-", "");
    tempValue = ReplaceAll(tempValue, ",", "");
    //若開頭文字有輸入0 則把0刪除.
    while (tempValue.substring(0, 1) == '0' && tempValue.length != 1) {
        tempValue = tempValue.substring(1, tempValue.length);
    }
    //alert(argValue + " to " + tempValue);
    //取出小數位數位置.
    dotIndex = tempValue.indexOf(".", 0);
    //把整數和小數位數拆開.
    if (dotIndex != -1) {
        decimalValue = tempValue.substring(0, dotIndex);
    }
    else {
        decimalValue = tempValue;
    }
    if (dotIndex != -1) {
        dotValue = tempValue.substring(dotIndex + 1);
        //把多的點取代掉.
        dotValue = ReplaceAll(dotValue, ".", "");
    }
    //alert(argValue + " to [" + decimalValue + "][" + dotValue + "]");
    //把整數串分割開.
    splitValue = decimalValue.split("");
    //alert(finalValue);
    //加上三位一撇.
    shiftIndex = splitValue.length % 3;
    //alert(shiftIndex);
    for (var i = 0; i < splitValue.length; i++) {
        if (i % 3 == shiftIndex && i != 0) {
            finalValue = finalValue + ",";
        }
        finalValue = finalValue + splitValue[i];
    }
    if (dotValue != "") {
        finalValue = finalValue + "." + dotValue;
    }
    if (isMinus) {
        return "-" + finalValue;
    }
    else {
        return finalValue;
    }
}


//argValue檢查值.
function rowMapReverse(a_rowMap, a_value) {
    var l_index = 0;
    for (var i = 0; i < a_rowMap.length; i++) {
        if (a_rowMap[i] == a_value) {
            l_index = i;
            break;
        }
    }
    return l_index;
}


function dateToStr(a_date) {
    var l_yy = a_date.getFullYear();
    var l_mm = a_date.getMonth() + 1; //Months are zero based
    var l_dd = a_date.getDate();
    return l_yy + "/" + (l_mm <= 9 ? '0' + l_mm : l_mm) + "/" + (l_dd <= 9 ? '0' + l_dd : l_dd);
}

function dateTimeToStr(a_date) {
    var l_hh = a_date.getHours();
    var l_nn = a_date.getMinutes();
    var l_ss = a_date.getSeconds();
    return dateToStr(a_date) + ' ' + (l_hh <= 9 ? '0' + l_hh : l_hh) + ":" + (l_nn <= 9 ? '0' + l_nn : l_nn) + ":" + (l_ss <= 9 ? '0' + l_ss : l_ss);
}

function datepickerIni() {
    

    $(document).on('focus', '.datepicker', function () {
        $(this).datepicker({
            dateFormat: ksiConfig.getValue("common_datepickerDateFormat"),
            changeYear: true,
            regional: "zh-TW",
            beforeShow: function (input, inst) {
                if ($(this).attr('maxDate')) {
                    //var dateItem = $('#' + $(this).attr('maxDate'));
                    //if (dateItem.val() !== "") {
                    //    $(this).datepicker('option', 'maxDate', dateItem.val());
                    //}
                    $(this).datepicker('option', 'maxDate', $(this).attr('maxDate'));
                }

                if ($(this).attr('minDate')) {
                    //var dateItem = $('#' + $(this).attr('minDate'));
                    //if (dateItem.val() !== "") {
                    //    $(this).datepicker('option', 'minDate', dateItem.val());
                    //}
                    $(this).datepicker('option', 'minDate', $(this).attr('minDate'));
                }
            }
        });
    });

    $(document).on('focus', '.datepicker-tw-ad', function () {
        $(this).datepicker({
            dateFormat: ksiConfig.getValue("common_datepickerTwAdDateFormat"),
            changeYear: true,
            regional: "zh-TW-AD",
            beforeShow: function (input, inst) {
                if ($(this).attr('maxDate')) {
                    var dateItem = $('#' + $(this).attr('maxDate'));
                    if (dateItem.val() !== "") {
                        $(this).datepicker('option', 'maxDate', dateItem.val());
                    }
                }

                if ($(this).attr('minDate')) {
                    var dateItem = $('#' + $(this).attr('minDate'));
                    if (dateItem.val() !== "") {
                        $(this).datepicker('option', 'minDate', dateItem.val());
                    }
                }
            }
        });
    });

    $(document).on('focus', '.datepicker-tw-roc', function () {
        $(this).datepicker({
            dateFormat: ksiConfig.getValue("common_datepickerTwROCDateFormat"),
            changeYear: true,
            regional: "zh-TW-ROC",
            beforeShow: function (input, inst) {
                if ($(this).attr('maxDate')) {
                    var dateItem = $('#' + $(this).attr('maxDate'));
                    if (dateItem.val() !== "") {
                        $(this).datepicker('option', 'maxDate', dateItem.val());
                    }

                }

                if ($(this).attr('minDate')) {
                    var dateItem = $('#' + $(this).attr('minDate'));
                    if (dateItem.val() !== "") {
                        $(this).datepicker('option', 'minDate', dateItem.val());
                    }
                }

            }
        });
    });

}

function datetimepickerIni() {

    $(document).on('focus', '.datetimepicker', function () {
        $(this).datetimepicker({
            dateFormat: 'yy-mm-dd',
            timeFormat: 'HH:mm:ss',
            changeYear: true,
            regional: "zh-TW"
        });
    });
}

function tooltipIni() {
    //$("[data-toggle='tooltip']").tooltip();
    //$(document).on('mouseover', "[data-toggle='tooltip']", function () {
    //    $("[data-toggle='tooltip']").tooltip();
    //})

    var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl)
    });
}

function isNull(obj) {
    if (obj === undefined || obj === null) {
        return true;
    }
    return false;
}

function isEmpty(obj) {
    if (obj === undefined || obj === null || obj === '') {
        return true;
    }
    return false;
}

function nvl(obj, a_newValue) {
    if (a_newValue === undefined) {
        var msg = ksijsLocalized.common.nvlMsg;
        swal(msg, '', 'warning').catch(swal.noop);
    }
    if (obj === undefined || obj === null || obj === '') {
        return a_newValue;
    }
    return obj;
}

//從Rows陣列中，找出某一個Row
function findRow(a_SrcArr, a_colName, a_value)
{
    if (isNull(a_SrcArr))
    {
        var msg = ksijsLocalized.common.findRowMsg;
        swal(msg, '', 'warning').catch(swal.noop);
        return null;
    }
    var l_return = null;
    angular.forEach(a_SrcArr, function (a_row) {
        if (a_row[a_colName] == a_value) {
            l_return = a_row;
        }
    })

    return l_return;
}

/*------------------------------------------------
   Scope 相關
------------------------------------------------*/
//hide QuModal
function hideQuModal()
{
    $('#quModal', parent.document).click(); //close modal
}

function showQuModal(a_zIndex) {
    //$('#quModal').zIndex(a_zIndex);
    $('#quModal').modal('show');
}



function showSearchModal() {
    $('#searchModal').modal('show');
}


//
function isQuModalShow(a_zIndex) {
    return $('#quModal').hasClass('in');
}

//使Grid All Select的checkbox不選
function unCheckGridAllSelected(a_gridId) {
    var l_grid = angular.element("." + a_gridId);
    var l_headerScope = $('.ngSelectionHeader', l_grid).scope();//angular.element(".ngSelectionHeader").scope();
    if (l_headerScope) l_headerScope.allSelected = false;
}

function getWindowLevel() {
    var i = 0;
    if (window == window.parent) {
        var i = 0;
    }
    else {
        i++;
        var l_obj = window.parent;
        if (l_obj != window.top) {
            i++;
            l_obj = l_obj.parent;
        }
    }
    return i;
}


function lPad(originalstr, length, strToPad) {
    while (originalstr.length < length)
        originalstr = strToPad + originalstr;
    return originalstr;
}

function rPad(originalstr, length, strToPad) {
    while (originalstr.length < length)
        originalstr = originalstr + strToPad;
    return originalstr;
}

//Set Focus by Name
function setFocusByName(a_objName) {
    setTimeout(function () { $("[name=" + a_objName + "]").eq(0).focus(); }, 10);
}


//將焦點放到第一個欄位
function setFocusFirst(a_FormType) {
    setTimeout(function () {
        var l_form = null;
        if (a_FormType == 'M')
        {
            l_form = $('form[name=masterForm]')[0];
            if (isNull(l_form))
            {
                swal(ksijsLocalized.common.setFocusFirstMsg1, '', 'warning').catch(swal.noop);
                return;
            }
        }
        else if (a_FormType == 'S')
        {
            l_form = $('form[name=searchForm]')[0];
            if (isNull(l_form)) {
                swal(ksijsLocalized.common.setFocusFirstMsg2, '', 'warning').catch(swal.noop);
                return;
            }
        }
        if (isNull(l_form)) return;
        ////將焦點放到第一個欄位
        for (var j = 0; j < l_form.length; j++) {
            if (!l_form[j].readonly != undefined && l_form[j].type != "hidden" && l_form[j].disabled != true && l_form[j].style.display != 'none' && !$(l_form[j]).hasClass("datepicker") && !$(l_form[j]).hasClass("datepicker-tw-ac") && !$(l_form[j]).hasClass("datepicker-tw-roc")) {
                l_form[j].focus();
                return;
            }
        }
    }, 500);
}

////將焦點放到Grid Row第一個欄位
function setFocusFirstByRow(a_row) {
    //var l_form = a_row.childNodes;
    //if (isNull(l_form)) return;
    ////將焦點放到第一個欄位
    setTimeout(function () {
        if (isNull(a_row.elm)) return;
        //Row Columns
        var l_cols = angular.element(a_row.elm[0].children);//.filter(function () { return this.nodeType !== 8; }); //Remove html comments for IE8
        for (var j = 0; j < l_cols.length; j++) {
            if (l_cols[j]) {
                var l_col = l_cols[j]
                //var l_cell = l_cols[j].children[1].children[0];
                var l_inputs = angular.element(l_col.children[1]).find('input');
                if (l_inputs.length > 0) {
                    for (var k = 0; k < l_inputs.length; k++) {
                        var l_cell = l_inputs[k];
                        if (!l_cell.readonly != undefined && l_cell.type != "hidden" && l_cell.disabled != true
                            && l_cell.display != 'none' && l_cell.tagName != 'I' && l_cell.tagName != 'DIV' && l_cell.tabIndex != -1
                            ) {
                            l_cell.focus();
                            return;
                        }
                    };//end each
                }
                else {
                    var l_selects = angular.element(l_col.children[1]).find('select');
                    if (l_selects.length > 0) {
                        for (var k = 0; k < l_selects.length; k++) {
                            var l_cell = l_selects[k];
                            if (!l_cell.readonly != undefined && l_cell.type != "hidden" && l_cell.disabled != true
                                && l_cell.display != 'none' && l_cell.tagName != 'I' && l_cell.tagName != 'DIV' && l_cell.tabIndex != -1
                                ) {
                                l_cell.focus();
                                break;
                            }
                        };//end each
                    }
                }
            }
        }
    }, 300);

    //for (var j = 0; j < l_form.length; j++) {
    //    if (!l_form[j].readonly != undefined && l_form[j].type != "hidden" && l_form[j].disabled != true
    //        && l_form[j].style.display != 'none' && l_form[j].tagName != 'I' && l_form[j].tagName != 'DIV'
    //        ) {            
    //        l_form[j].focus();
    //        return;
    //    }
    //}
}

function closePopupIfOpen(popupName) {
    if (typeof (window[popupName]) != 'undefined' && !window[popupName].closed) {
        window[popupName].close();
    }
}


function close_crviewer() {
    var myWindow = window.open('', '', 'top=20,left=150,width=800,height=600,scrollbars=no,resizable=no,menubar=no,status=no, location=no, addressbar=no');
    myWindow.close();
}

//開啟新視
function open_crviewer(a_par) {
    //closePopupIfOpen('MIS');
    //因為window.open用在IE8點第2次連結會有卡住問題，故改用location.href
    var myWindow = window.open('', '', 'top=20,left=150,width=800,height=600,scrollbars=no,resizable=yes,menubar=no,status=no, location=no, addressbar=no');
    myWindow.location.href = '';
    myWindow.focus();
    myWindow.location.href = '/System/crViewer' + a_par;

}

function getFormName(a_FormType) {
    if (a_FormType == 'M') {
        return 'masterForm';
    }
    else if (a_FormType == 'S') {
        return 'searchForm';
    }
    else return '';
}

//清空Form內的值
function resetSearchForm(a_scope) {
    var l_arg = new Object();
    l_arg = a_scope.searchData;
    l_arg.reset = true;
    a_scope.$broadcast('init_search', l_arg);

    if(l_arg.reset)
        copyValueWithExec(a_scope.searchData, a_scope.searchData_old, ["sortFields", "sortDirections", "pageSize", "currentPage", "reportKind"]);

    
    return;


    //用以下這種方式有問題
    //var l_form = null;
    //var l_formName = getFormName(a_FormType);
    //l_form = $('form[name=' + l_formName + ']')[0];
    //if (isNull(l_form)) {
    //  alert('找不到'+l_formName + '請修正程式！')
    //  return;
    //}

    //if (isNull(l_form)) return;
    //////將焦點放到第一個欄位
    //for (var j = 0; j < l_form.length; j++) {
    //    if (!l_form[j].readonly != undefined
    //        && l_form[j].type != "hidden" && l_form[j].type != "submit" && l_form[j].type != "reset" 
    //        && l_form[j].disabled != true && l_form[j].style.display != 'none') {
    //        l_form[j].value ="";
    //    }
    //}

}

function addLoading2DetailGrid()
{

    var l_loading =  $("<div class=\"loading\" ng-show=\"loading\"></div>");
    var l_loading_image =  $("<img class=\"loading-image\" ng-show=\"loading\" src=\"/images/ajax-loader.gif\" width=\"40\" height=\"40\" />");
    var l_d0 = $("#panelGridDetail0");
    l_d0.css('position', 'relative');
    if (!isNull(l_d0))
    {
        l_d0.append(l_loading);
        l_d0.append(l_loading_image);
    }
}

function newSpinner(a_target)
{
    var l_opts = {
        lines: 11, // The number of lines to draw
        length: 10, // The length of each line
        width: 5, // The line thickness
        radius: 20, // The radius of the inner circle
        corners: 1, // Corner roundness (0..1)
        rotate: 0, // The rotation offset
        direction: 1, // 1: clockwise, -1: counterclockwise
        color: '#CCF', // #rgb or #rrggbb or array of colors
        speed: 1, // Rounds per second
        trail: 45, // Afterglow percentage
        shadow: true, // Whether to render a shadow
        hwaccel: false, // Whether to use hardware acceleration
        className: 'spinner', // The CSS class to assign to the spinner
        zIndex: 2e9, // The z-index (defaults to 2000000000)
        top: '50%', // Top position relative to parent
        left: '50%' // Left position relative to parent
    };

    var l_spinner = new Spinner(l_opts).spin();
    a_target.append(l_spinner.el);
    return l_spinner;
}


function round(a_num, a_len) {
    var l_size = Math.pow(10, a_len);
    return Math.round(a_num * l_size) / l_size;
}

//攔截按鍵事件
function bindKeyDown() {
    // Prevent the backspace key from navigating back.
    $(document).unbind('keydown').bind('keydown', function (event) {
        var doPrevent = false;
        //backspace倒退鍵 - 防止go back
        if (event.keyCode === 8) {
            var d = event.srcElement || event.target;
            if ((d.tagName.toUpperCase() === 'INPUT' &&
                 (
                     d.type.toUpperCase() === 'TEXT' ||
                     d.type.toUpperCase() === 'PASSWORD' ||
                // d.type.toUpperCase() === 'FILE' ||
                     d.type.toUpperCase() === 'EMAIL' ||
                     d.type.toUpperCase() === 'SEARCH' ||
                     d.type.toUpperCase() === 'DATE')
                 ) ||
                 d.tagName.toUpperCase() === 'TEXTAREA') {
                doPrevent = d.readOnly || d.disabled;
            }
            else {
                doPrevent = true;
            }
        }
        //else if (event.keyCode === 13) {
        //    if ((d.tagName.toUpperCase() === 'INPUT' &&
        //        (
        //            d.type.toUpperCase() === 'TEXT' ||
        //            d.type.toUpperCase() === 'PASSWORD' ||
        //        // d.type.toUpperCase() === 'FILE' ||
        //            d.type.toUpperCase() === 'EMAIL' ||
        //            d.type.toUpperCase() === 'SEARCH' ||
        //            d.type.toUpperCase() === 'DATE')
        //        ) ||
        //        d.tagName.toUpperCase() === 'TEXTAREA') {
        //        doPrevent = true;
        //    }

        //enterToTab
        //var l_keyEvent = document.createEvent("Event");
        // This is a lovely method signature
        //l_keyEvent.initKeyboardEvent("onkeydown", true, true, window, 9, event.location, "", event.repeat, event.locale);
        // event.currentTarget.dispatchEvent(l_keyEvent);
        //  }
        //
        if (doPrevent) {
            event.preventDefault();
        }
    });
}

//此處放所有layout共通的documentReady事件
function documentReady_All() 
{
    $(document).ready(function () {

        if (isMobileCheck()) {
            $goTop.selectorName = "#goTopBtnM";
            $goTop.enable(true);
        } else{
            $goTop.enable(true);
        }
        

        swal.setDefaults({
            confirmButtonText: ksijsLocalized.public.swalConfirmButtonText,
            cancelButtonText: ksijsLocalized.public.swalCancelButtonText,
            allowOutsideClick: false
        })

        datepickerIni();
        datetimepickerIni();
        tooltipIni();
        //攔截按鍵事件
        bindKeyDown();

        function tog(v) { return v ? 'addClass' : 'removeClass'; }
        //在所有input text都加上清除扭
        $("input[type='text']").addClass('clearable');

        var clearableEvent = function () {
            if ($(this)[0].readOnly || $(this)[0].disabled) {
                return;
            }
            if (!$(this).hasClass('y')) $(this).addClass('t'); //第一次加載完後加上動畫
            $(this)[tog(this.value)]('x');
        };
        
        $(document)
            .on('focus', '.clearable', clearableEvent)
            .on('input', '.clearable', clearableEvent)
            .on('mousemove', '.x', function (e) {
                $(this)[tog(this.offsetWidth - 18 < e.clientX - this.getBoundingClientRect().left)]('onX');
            })
            .on('touchstart click', '.onX', function (ev) {
                ev.preventDefault();
                if ($(this).hasClass('number')) {
                    $(this).removeClass('x onX').val('0').change();
                } else {
                    $(this).removeClass('x onX').val('').change();
                }
            });

        //自動高度gridMaster
        //var resizeGridMasterTimer;
        //function resizeGridMaster() {
        //    var height = $("body").height() - 120;
        //    $(".gridMasterStyle").css("height", height + "px");
        //    //console.log("changeHeight:" + height);
        //}
        
        //if ($(".gridMasterStyle")) {
        //    resizeGridMaster();
        //    $(window).resize(function () {
        //        clearTimeout(resizeGridMasterTimer);
        //        resizeGridMasterTimer = setTimeout(resizeGridMaster, 500);
        //    });
        //}

        //按下Enter跳至下一項目
        if (ksiConfig.getValue("common_isInputEnterToNext")) {
            $('form[name=masterForm]').on('keypress', 'input:enabled,select:enabled', function (e) {
                if (e.which == 13) {
                    e.preventDefault();
                    // Get all focusable elements on the page
                    var $canfocus = $('form[name=masterForm] input[id]:enabled,form[name=masterForm] select[id]:enabled').not('.ngSelectionHeader,.ngSelectionCheckbox');
                    var index = $canfocus.index(this) + 1;
                    if (index >= $canfocus.length) index = 0;
                    $canfocus.eq(index).focus();

                    var ifTabExist = $canfocus[index].closest('.tab-pane');

                    if (ifTabExist != null && !$(ifTabExist).hasClass('active')) {
                        $('.nav-tabs a[href="#' + ifTabExist.id + '"]').tab('show');
                    }

                    $canfocus.eq(index).focus();
                }
            });

            $('form[name=searchForm]').on('keypress', 'input:enabled,select:enabled', function (e) {
                if (e.which == 13) {
                    e.preventDefault();
                    // Get all focusable elements on the page
                    var $canfocus = $('form[name=searchForm] input[id]:enabled,form[name=searchForm] select[id]:enabled').not('.ngSelectionHeader,.ngSelectionCheckbox');
                    var index = $canfocus.index(this) + 1;
                    if (index >= $canfocus.length) index = 0;
                    $canfocus.eq(index).focus();

                    var ifTabExist = $canfocus[index].closest('.tab-pane');

                    if (ifTabExist != null && !$(ifTabExist).hasClass('active')) {
                        $('.nav-tabs a[href="#' + ifTabExist.id + '"]').tab('show');
                    }

                    $canfocus.eq(index).focus();
                }
            });
        }
    });
}

//日期欄位輸入數字8碼會自動轉為日期格式
function ConvertDate(Date) {
    var l_DATE = $(Date).val();
    //有輸入 "/"、"-"的不轉換
    if (l_DATE.indexOf('/') != -1 || l_DATE.indexOf('-') != -1)
        return;
    //轉換日期格式
    if (l_DATE.length == 8) {
        $(Date).val(l_DATE.substr(0, 4) + '/' + l_DATE.substr(4, 2) + '/' + l_DATE.substr(6, 2));
        //移除必填警告
        $(Date).removeClass("ng-invalid");
        //Angular透過input來偵測值的變化，透過trigger來觸發angular綁值
        $(Date).trigger('input');
        return;
    }
}


function ifDirtyAndGo(e,callback,option)
{
    var l_masterForm = $('form[name=masterForm]');
    //警告是否存檔
    if (e != null && l_masterForm.hasClass('ng-dirty')) {
        var title = '[資料已修改]尚未儲存！仍要繼續嗎?';

        if (option) {
            if (option.title) {
                title = option.title;
            }
        }

        swal({
            title: title,
            type: 'info',
            showCloseButton: true,
            showCancelButton: true
        }).then(function () {
            e.stopImmediatePropagation();
            e.preventDefault();
            callback();
        }, function () { });
    } else {
        callback();
    }
}


function ifDirtyAndGo_forPrint(e) {
    var l_masterForm = $('form[name=masterForm]');
    //警告是否存檔
    if (l_masterForm.hasClass('ng-dirty')) {
        if (!window.confirm('[資料已修改]尚未儲存！列印時將以已儲存資料為主，仍要繼續嗎?')) {
            e.stopImmediatePropagation();
            e.preventDefault();
            return false;
        }
    }
    return true;
}

//稅額運算（傳入未稅金額）
function getTax_Net(a_Amt_Net) {
    if (isNull(a_Amt_Net)) return 0;
    var l_Amt = FloatDiv(a_Amt_Net, 1.05);
    var l_Tax = FloatMul(l_Amt, 0.05);
    return l_Tax;
}

//稅額運算（傳入含稅金額）
function getTax(a_Amt) {
    if (isNull(a_Amt)) return 0;
    var l_Amt = a_Amt;
    var l_Tax = FloatMul(l_Amt, 0.05);
    return l_Tax;
}
//取得目前選擇的語系
function getLang() {
    var l_Lang = nvl(window.sessionStorage["LANGUAGE"], 'zh-tw');
    return l_Lang;
}

//數值進位(number=數值，fractionDigits=小數幾位) 用.toFixed進位有時會出問題
function round2(number, fractionDigits) {
    return round(number * Math.pow(10, fractionDigits)) / Math.pow(10, fractionDigits);
}

//為jQuery加上自訂的selector :focusable
jQuery.extend(jQuery.expr[':'], {
    focusable: function (el, index, selector) {
        return $(el).is('a, button, :input, [tabindex]');
    }
});

//檢查是否為行動裝置
window.isMobileCheck = function () {
    var check = false;
    (function (a) {
        if (/(android|bb\d+|meego).+mobile|avantgo|bada\/|blackberry|blazer|compal|elaine|fennec|hiptop|iemobile|ip(hone|od)|ipad|iris|kindle|Android|Silk|lge |maemo|midp|mmp|netfront|opera m(ob|in)i|palm( os)?|phone|p(ixi|re)\/|plucker|pocket|psp|series(4|6)0|symbian|treo|up\.(browser|link)|vodafone|wap|windows (ce|phone)|xda|xiino/i.test(navigator.userAgent)
            || /1207|6310|6590|3gso|4thp|50[1-6]i|770s|802s|a wa|abac|ac(er|oo|s\-)|ai(ko|rn)|al(av|ca|co)|amoi|an(ex|ny|yw)|aptu|ar(ch|go)|as(te|us)|attw|au(di|\-m|r |s )|avan|be(ck|ll|nq)|bi(lb|rd)|bl(ac|az)|br(e|v)w|bumb|bw\-(n|u)|c55\/|capi|ccwa|cdm\-|cell|chtm|cldc|cmd\-|co(mp|nd)|craw|da(it|ll|ng)|dbte|dc\-s|devi|dica|dmob|do(c|p)o|ds(12|\-d)|el(49|ai)|em(l2|ul)|er(ic|k0)|esl8|ez([4-7]0|os|wa|ze)|fetc|fly(\-|_)|g1 u|g560|gene|gf\-5|g\-mo|go(\.w|od)|gr(ad|un)|haie|hcit|hd\-(m|p|t)|hei\-|hi(pt|ta)|hp( i|ip)|hs\-c|ht(c(\-| |_|a|g|p|s|t)|tp)|hu(aw|tc)|i\-(20|go|ma)|i230|iac( |\-|\/)|ibro|idea|ig01|ikom|im1k|inno|ipaq|iris|ja(t|v)a|jbro|jemu|jigs|kddi|keji|kgt( |\/)|klon|kpt |kwc\-|kyo(c|k)|le(no|xi)|lg( g|\/(k|l|u)|50|54|\-[a-w])|libw|lynx|m1\-w|m3ga|m50\/|ma(te|ui|xo)|mc(01|21|ca)|m\-cr|me(rc|ri)|mi(o8|oa|ts)|mmef|mo(01|02|bi|de|do|t(\-| |o|v)|zz)|mt(50|p1|v )|mwbp|mywa|n10[0-2]|n20[2-3]|n30(0|2)|n50(0|2|5)|n7(0(0|1)|10)|ne((c|m)\-|on|tf|wf|wg|wt)|nok(6|i)|nzph|o2im|op(ti|wv)|oran|owg1|p800|pan(a|d|t)|pdxg|pg(13|\-([1-8]|c))|phil|pire|pl(ay|uc)|pn\-2|po(ck|rt|se)|prox|psio|pt\-g|qa\-a|qc(07|12|21|32|60|\-[2-7]|i\-)|qtek|r380|r600|raks|rim9|ro(ve|zo)|s55\/|sa(ge|ma|mm|ms|ny|va)|sc(01|h\-|oo|p\-)|sdk\/|se(c(\-|0|1)|47|mc|nd|ri)|sgh\-|shar|sie(\-|m)|sk\-0|sl(45|id)|sm(al|ar|b3|it|t5)|so(ft|ny)|sp(01|h\-|v\-|v )|sy(01|mb)|t2(18|50)|t6(00|10|18)|ta(gt|lk)|tcl\-|tdg\-|tel(i|m)|tim\-|t\-mo|to(pl|sh)|ts(70|m\-|m3|m5)|tx\-9|up(\.b|g1|si)|utst|v400|v750|veri|vi(rg|te)|vk(40|5[0-3]|\-v)|vm40|voda|vulc|vx(52|53|60|61|70|80|81|83|85|98)|w3c(\-| )|webc|whit|wi(g |nc|nw)|wmlb|wonu|x700|yas\-|your|zeto|zte\-/i.test(a.substr(0, 4))) check = true; })(navigator.userAgent || navigator.vendor || window.opera);
    return check;
};

//檢查是否為行動裝置或平板電腦
window.isMobileOrTabletCheck = function () {
    var check = false;
    (function (a) { if (/(android|bb\d+|meego).+mobile|avantgo|bada\/|blackberry|blazer|compal|elaine|fennec|hiptop|iemobile|ip(hone|od)|iris|kindle|lge |maemo|midp|mmp|mobile.+firefox|netfront|opera m(ob|in)i|palm( os)?|phone|p(ixi|re)\/|plucker|pocket|psp|series(4|6)0|symbian|treo|up\.(browser|link)|vodafone|wap|windows ce|xda|xiino|android|ipad|playbook|silk/i.test(a) || /1207|6310|6590|3gso|4thp|50[1-6]i|770s|802s|a wa|abac|ac(er|oo|s\-)|ai(ko|rn)|al(av|ca|co)|amoi|an(ex|ny|yw)|aptu|ar(ch|go)|as(te|us)|attw|au(di|\-m|r |s )|avan|be(ck|ll|nq)|bi(lb|rd)|bl(ac|az)|br(e|v)w|bumb|bw\-(n|u)|c55\/|capi|ccwa|cdm\-|cell|chtm|cldc|cmd\-|co(mp|nd)|craw|da(it|ll|ng)|dbte|dc\-s|devi|dica|dmob|do(c|p)o|ds(12|\-d)|el(49|ai)|em(l2|ul)|er(ic|k0)|esl8|ez([4-7]0|os|wa|ze)|fetc|fly(\-|_)|g1 u|g560|gene|gf\-5|g\-mo|go(\.w|od)|gr(ad|un)|haie|hcit|hd\-(m|p|t)|hei\-|hi(pt|ta)|hp( i|ip)|hs\-c|ht(c(\-| |_|a|g|p|s|t)|tp)|hu(aw|tc)|i\-(20|go|ma)|i230|iac( |\-|\/)|ibro|idea|ig01|ikom|im1k|inno|ipaq|iris|ja(t|v)a|jbro|jemu|jigs|kddi|keji|kgt( |\/)|klon|kpt |kwc\-|kyo(c|k)|le(no|xi)|lg( g|\/(k|l|u)|50|54|\-[a-w])|libw|lynx|m1\-w|m3ga|m50\/|ma(te|ui|xo)|mc(01|21|ca)|m\-cr|me(rc|ri)|mi(o8|oa|ts)|mmef|mo(01|02|bi|de|do|t(\-| |o|v)|zz)|mt(50|p1|v )|mwbp|mywa|n10[0-2]|n20[2-3]|n30(0|2)|n50(0|2|5)|n7(0(0|1)|10)|ne((c|m)\-|on|tf|wf|wg|wt)|nok(6|i)|nzph|o2im|op(ti|wv)|oran|owg1|p800|pan(a|d|t)|pdxg|pg(13|\-([1-8]|c))|phil|pire|pl(ay|uc)|pn\-2|po(ck|rt|se)|prox|psio|pt\-g|qa\-a|qc(07|12|21|32|60|\-[2-7]|i\-)|qtek|r380|r600|raks|rim9|ro(ve|zo)|s55\/|sa(ge|ma|mm|ms|ny|va)|sc(01|h\-|oo|p\-)|sdk\/|se(c(\-|0|1)|47|mc|nd|ri)|sgh\-|shar|sie(\-|m)|sk\-0|sl(45|id)|sm(al|ar|b3|it|t5)|so(ft|ny)|sp(01|h\-|v\-|v )|sy(01|mb)|t2(18|50)|t6(00|10|18)|ta(gt|lk)|tcl\-|tdg\-|tel(i|m)|tim\-|t\-mo|to(pl|sh)|ts(70|m\-|m3|m5)|tx\-9|up(\.b|g1|si)|utst|v400|v750|veri|vi(rg|te)|vk(40|5[0-3]|\-v)|vm40|voda|vulc|vx(52|53|60|61|70|80|81|83|85|98)|w3c(\-| )|webc|whit|wi(g |nc|nw)|wmlb|wonu|x700|yas\-|your|zeto|zte\-/i.test(a.substr(0, 4))) check = true; })(navigator.userAgent || navigator.vendor || window.opera);
    return check;
};

//置頂
window.$goTop = {
    selectorName: "#goTopBtn",

    enable: function (bool) {
        if (bool === false) {
            $(this.selectorName).unbind("click", this.goTop);
            window.document.body.removeEventListener('scroll', this.scrollListener, false)
        }
        $(this.selectorName).on("click", this.goTop);
        window.document.body.addEventListener('scroll', this.scrollListener, false)
    },

    scrollListener: function () {
        if (document.body.scrollTop > 120 || document.documentElement.scrollTop > 120) {
            if (!$(window.$goTop.selectorName).hasClass("display")) {
                $(window.$goTop.selectorName).addClass("display");
            }
        } else {
            if ($(window.$goTop.selectorName).hasClass("display")) {
                $(window.$goTop.selectorName).removeClass("display");
            }
        }
    },

    goTop: function () {
        document.body.scrollTop = 0; // For Safari
        document.documentElement.scrollTop = 0; // For Chrome, Firefox, IE and Opera
    }
};

jQuery.fn.extend({
    addClearable: function () {
        var target = $(this);
        var clearableEvent = function () {
            if (!$(this).hasClass('y')) $(this).addClass('t'); //第一次加載完後加上動畫
            $(this)[tog(this.value)]('x');
        };
        function tog(v) { return v ? 'addClass' : 'removeClass'; }
        target.on('focus', '.clearable', clearableEvent)
            .on('input', '.clearable', clearableEvent)
            .on('mousemove', '.x', function (e) {
                $(this)[tog(this.offsetWidth - 18 < e.clientX - this.getBoundingClientRect().left)]('onX');
            })
            .on('touchstart click', '.onX', function (ev) {
                ev.preventDefault();
                if ($(this).hasClass('number')) {
                    $(this).removeClass('x onX').val('0').change();
                } else {
                    $(this).removeClass('x onX').val('').change();
                }
            });
    }
});

var mnuIdToken = '';