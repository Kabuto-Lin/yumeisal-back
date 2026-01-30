/*
* Ksijs JavaScript Addon
* Date
* 
* @版本:v1.0.0
* @更新日期:
* @說明:
*       因為JSON有時區問題,故欄位給值，請放入字串，例
*       a_arg.newRow['PARA_DATE3'] = myDate.now.date.toString(); 
*       http://jsfiddle.net/laienyan/jLzWY/8/
*
*/

'use strict';

var myDate = new Object();

//將日期轉為不含時間字串2014/06/26
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.dateToStr(l_dt);
myDate.dateToStr = function (a_date) {
    var l_yy = a_date.getFullYear();
    var l_mm = a_date.getMonth() + 1; //Months are zero based
    var l_dd = a_date.getDate();
    return l_yy + "/" + (l_mm <= 9 ? '0' + l_mm : l_mm) + "/" + (l_dd <= 9 ? '0' + l_dd : l_dd);
}

//將日期轉為字串2014/06/26 18:23:23
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.dateTimeToStr(l_dt);
myDate.dateTimeToStr = function (a_date) {
    var l_hh = a_date.getHours();
    var l_nn = a_date.getMinutes();
    var l_ss = a_date.getSeconds();
    return myDate.dateToStr(a_date) + ' ' + (l_hh <= 9 ? '0' + l_hh : l_hh) + ":" + (l_nn <= 9 ? '0' + l_nn : l_nn) + ":" + (l_ss <= 9 ? '0' + l_ss : l_ss);
}


//將日期轉為不含時間字串104/06/26
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.dateToStrTW(l_dt);
myDate.dateToStrTW = function (a_date) {
    var l_yy = a_date.getFullYear()-1911;
    var l_mm = a_date.getMonth() + 1; //Months are zero based
    var l_dd = a_date.getDate();
    return l_yy + "/" + (l_mm <= 9 ? '0' + l_mm : l_mm) + "/" + (l_dd <= 9 ? '0' + l_dd : l_dd);
}

//將日期轉為字串104/06/26 18:23:23
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.dateTimeToStrTW(l_dt);
myDate.dateTimeToStrTW = function (a_date) {
    var l_hh = a_date.getHours();
    var l_nn = a_date.getMinutes();
    var l_ss = a_date.getSeconds();
    return myDate.dateToStrTW(a_date) + ' ' + (l_hh <= 9 ? '0' + l_hh : l_hh) + ":" + (l_nn <= 9 ? '0' + l_nn : l_nn) + ":" + (l_ss <= 9 ? '0' + l_ss : l_ss);
}

//將日期轉為不含時間字串1040626
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.dateToStrTW7(l_dt);
myDate.dateToStrTW7 = function (a_date) {
    var l_yy = a_date.getFullYear() - 1911;
    var l_mm = a_date.getMonth() + 1; //Months are zero based
    var l_dd = a_date.getDate();
    return l_yy + "" + (l_mm <= 9 ? '0' + l_mm : l_mm) + "" + (l_dd <= 9 ? '0' + l_dd : l_dd);
}


//取得目前日期含時間
//例用範例：var l_dt = myDate.now();
myDate.now = function () {
    var l_d = new Date();
    return l_d;
}

//取得目前日期不含時間
//例用範例：var l_dt = myDate.now.date();
myDate.now.date = function () {
    var l_d = new Date();
    l_d.setHours(0);
    l_d.setMinutes(0);
    l_d.setSeconds(0);
    l_d.setMilliseconds(0);
    return l_d;
}

//取得目前民國7碼日期yyyymmdd
//例用範例：var l_dt = myDate.now.dateTW();
myDate.now.dateTW = function () {
    var a_date = new Date();
    var l_yy = a_date.getFullYear() - 1911;
    var l_mm = a_date.getMonth() + 1; //Months are zero based
    var l_dd = a_date.getDate();
    return l_yy + "" + (l_mm <= 9 ? '0' + l_mm : l_mm) + "" + (l_dd <= 9 ? '0' + l_dd : l_dd);
}

//取得目前民國14碼日期時間yyyymmdd hhMMss
//例用範例：var l_dt = myDate.now.datetimeTW();
myDate.now.datetimeTW = function () {
    var a_date = new Date();
    var l_yy = a_date.getFullYear() - 1911;
    var l_mm = a_date.getMonth() + 1; //Months are zero based
    var l_dd = a_date.getDate();

    var l_hh = a_date.getHours();
    var l_nn = a_date.getMinutes();
    var l_ss = a_date.getSeconds();
    return l_yy + "" + (l_mm <= 9 ? '0' + l_mm : l_mm) + "" + (l_dd <= 9 ? '0' + l_dd : l_dd)+' '+ (l_hh <= 9 ? '0' + l_hh : l_hh) + "" + (l_nn <= 9 ? '0' + l_nn : l_nn) + "" + (l_ss <= 9 ? '0' + l_ss : l_ss);
}

//取得傳入日期不含時間
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.now.date(l_dt);
myDate.date = function (a_d) {
    var l_d = new Date(a_d);
    l_d.setHours(0);
    l_d.setMinutes(0);
    l_d.setSeconds(0);
    l_d.setMilliseconds(0);
    return l_d.get;
}

//取得特定日期加減天數
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.addDays(l_dt,2);
myDate.addDays = function (a_d, a_days) {
    var l_d = new Date(a_d);
    l_d.setDate(a_d.getDate() + a_days);
    return l_d;
}

//取得特定日期加減月數
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.addMonths(l_dt,2);
myDate.addMonths = function (a_d, a_months) {
    var l_d = new Date(a_d);
    var l_date = l_d.getDate();

    l_d.setDate(1);
    l_d.setMonth(l_d.getMonth() + a_months);
    l_d.setDate(Math.min(l_date, myDate.getDaysInMonth(l_d)));
    return l_d;
}

//取得特定日期加減年份
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.addYears(l_dt,2);
myDate.addYears = function (a_d, a_years) {
    var l_d = new Date(a_d);
    l_d.setYear(a_d.getFullYear() + a_years);
    return l_d;
}


//取得特定日期當年的1月1號
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.fistDayOfYear(l_dt);
myDate.fistDayOfYear = function (a_d) {
    var l_d = new Date(a_d);
    l_d.setMonth(0, 1); //1月的1號
    l_d.setHours(0);
    l_d.setMinutes(0);
    l_d.setSeconds(0);
    l_d.setMilliseconds(0);
    return l_d;
}

//取得特定日期當年的最後一天(例︰12/31號)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.lastDayOfYear(l_dt);
myDate.lastDayOfYear = function (a_d) {
    var l_d = new Date(a_d);
    l_d.setMonth(11, 31); //12月的31號
    l_d.setHours(0);
    l_d.setMinutes(0);
    l_d.setSeconds(0);
    l_d.setMilliseconds(0);
    return l_d;
}


//取得特定日期當月的1號
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.fistDayOfMonth(l_dt);
myDate.fistDayOfMonth = function (a_d) {
    var l_d = new Date(a_d);
    l_d.setDate(1); //當月的1號
    l_d.setHours(0);
    l_d.setMinutes(0);
    l_d.setSeconds(0);
    l_d.setMilliseconds(0);
    return l_d;
}


//取得特定日期當月的最後一天(例︰31號)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.lastDayOfMonth(l_dt);
myDate.lastDayOfMonth = function (a_d) {
    var l_d = myDate.addMonths(myDate.fistDayOfMonth(a_d), 1);
    var l_d2 = myDate.addDays(l_d, -1);
    return l_d2;
}


//取得目前日期含時間(回傳字串)
//例用範例：var l_dt = myDate.now.toString();
myDate.now.toString = function () {
    return myDate.dateTimeToStr(myDate.now());
}

//取得目前日期不含時間(回傳字串)
//例用範例：var l_dt = myDate.now.date.toString();
myDate.now.date.toString = function () {
    return myDate.dateToStr(myDate.now.date());
}



//取得傳入日期不含時間(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.now.date.toString(l_dt);
myDate.date.toString = function (a_d) {
    return myDate.dateToStr(myDate.date(a_d));
}

//取得特定日期加減天數(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.addDays.toString(l_dt,2);
myDate.addDays.toString = function (a_d, a_days) {
    return myDate.dateTimeToStr(myDate.addDays(a_d, a_days));
}

//取得特定日期加減月數(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.addMonths.toString(l_dt,2);
myDate.addMonths.toString = function (a_d, a_months) {
    return myDate.dateTimeToStr(myDate.addMonths(a_d, a_months));
}

//取得特定日期加減年份(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.addYears.toString(l_dt,2);
myDate.addYears.toString = function (a_d, a_years) {
    return myDate.dateTimeToStr(myDate.addYears(a_d, a_years));
}


//取得特定日期當年的1月1號(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.fistDayOfYear.toString(l_dt);
myDate.fistDayOfYear.toString = function (a_d) {
    return myDate.dateTimeToStr(myDate.fistDayOfYear(a_d));
}

//取得特定日期當年的最後一天(例︰12/31號)(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.lastDayOfYear.toString(l_dt);
myDate.lastDayOfYear.toString = function (a_d) {
    return myDate.dateTimeToStr(myDate.lastDayOfYear(a_d));
}


//取得特定日期當月的1號(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.fistDayOfMonth.toString(l_dt);
myDate.fistDayOfMonth.toString = function (a_d) {
    return myDate.dateTimeToStr(myDate.fistDayOfMonth(a_d));
}


//取得特定日期當月的最後一天(例︰31號)(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.lastDayOfMonth.toString(l_dt);
myDate.lastDayOfMonth.toString = function (a_d) {
    return myDate.dateTimeToStr(myDate.lastDayOfMonth(a_d));
}

//將字串轉為日期
myDate.strToDate = function (a_str)
{
    if (a_str instanceof Date)
        return myDate.date(a_str);
    else
    {
        var l_d = new Date(a_str);
        return myDate.date(l_d);
    }
}

//將字串轉為日期字串yyyy/mm/dd
myDate.strToDateStr = function (a_str) {
    if (a_str instanceof Date)
        return myDate.date.toString(a_str);
    else {
        var l_d = new Date(a_str);
        return myDate.date.toString(l_d);
    }
}

//是否為閏年
myDate.isLeapYear = function (a_d) {
    var l_d = new Date(a_d);
    var l_year = l_d.getFullYear();

    return (((l_year % 4 === 0) && (l_year % 100 !== 0)) || (l_year % 400 === 0));
}

//取得當月總天數
myDate.getDaysInMonth = function (a_d) {
    var l_d = new Date(a_d);
    var l_year = l_d.getFullYear();
    var l_month = l_d.getMonth();

    return [31, (myDate.isLeapYear(l_d) ? 29 : 28), 31, 30, 31, 30, 31, 31, 30, 31, 30, 31][l_month];
}