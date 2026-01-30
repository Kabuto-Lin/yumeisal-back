/*
* Ksijs Angularjs JavaScript Addon
* Directive
* 
* @版本:v1.0.0
* @更新日期:
* @說明:
*       模組會用到的directive都放這裡
*/
'use strict';

angular.module('ksijs.directive', [])

//--directive ----------------------------------------------------------------------------------------------------
//按鍵確認（例:確定要刪除這一筆?）
//confirmed-click="doDelete()" ng-confirm-click="確定刪除這筆資料嗎?"
.directive('ngConfirmClick', [
  function () {
      return {
          priority: -1,
          restrict: 'A',
          link: function (a_scope, a_element, a_attr) {
              var l_msg = a_attr.ngConfirmClick;
              var l_clickAction = a_attr.confirmedClick;
              a_element.bind('click', function (e) {
                  if (window.confirm(l_msg)) {
                      a_scope.$eval(l_clickAction)
                  }
                  else {
                      e.stopImmediatePropagation();
                      e.preventDefault();
                  }
              });
          }
      };
  }])



//限制只可輸入數值-小數點2位（例:'123.02'）
//來源:http://plnkr.co/edit/xjx2dzVAJ0gM6j9Jbxrq?p=preview
.directive('onlyNumber', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點、小數點後2位
                    if (RegExp(/^(-?\d*(\.\d{0,2})?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '-') {
                        //排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0') && (a_newText.substr(1, 1) != '.')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(1, 1) == '0') && (a_newText.substr(2, 1) != '.'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else
                            if (a_newText === '-') {
                                return null
                            }
                            else return a_newText;
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})



//限制只可輸入數值-小數點1位（例:'123.3'）
//來源:http://plnkr.co/edit/xjx2dzVAJ0gM6j9Jbxrq?p=preview
.directive('onlyNumber1', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點、小數點後1位
                    if (RegExp(/^(-?\d*(\.\d{0,1})?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '-') {
                        //排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0') && (a_newText.substr(1, 1) != '.')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(1, 1) == '0') && (a_newText.substr(2, 1) != '.'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else
                            if (a_newText === '-') {
                                return null
                            }
                            else return a_newText;
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})



//限制只可輸入數值-小數點2位（例:'123.02'）
//來源:http://plnkr.co/edit/xjx2dzVAJ0gM6j9Jbxrq?p=preview
.directive('onlyNumber2', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點、小數點後3位
                    if (RegExp(/^(-?\d*(\.\d{0,3})?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '-') {
                        //排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0') && (a_newText.substr(1, 1) != '.')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(1, 1) == '0') && (a_newText.substr(2, 1) != '.'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else
                            if (a_newText === '-') {
                                return null
                            }
                            else return a_newText;
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})

//限制只可輸入數值-小數點3位（例:'123.02'）
//來源:http://plnkr.co/edit/xjx2dzVAJ0gM6j9Jbxrq?p=preview
.directive('onlyNumber3', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點、小數點後3位
                    if (RegExp(/^(-?\d*(\.\d{0,3})?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '-') {
                        //排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0') && (a_newText.substr(1, 1) != '.')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(1, 1) == '0') && (a_newText.substr(2, 1) != '.'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else
                            if (a_newText === '-') {
                                return null
                            }
                            else return a_newText;
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})

//限制只可輸入數值-小數點2位（例:'123.02'）
//來源:http://plnkr.co/edit/xjx2dzVAJ0gM6j9Jbxrq?p=preview
.directive('onlyNumber4', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點、小數點後4位
                    if (RegExp(/^(-?\d*(\.\d{0,4})?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '-') {
                        //排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0') && (a_newText.substr(1, 1) != '.')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(1, 1) == '0') && (a_newText.substr(2, 1) != '.'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else
                            if (a_newText === '-') {
                                return null
                            }
                            else return a_newText;
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})

//限制只可輸入整數(正、負整數)
.directive('onlyInteger', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點0位
                    if (RegExp(/^(-?\d*?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '' || a_newText === '-') {
                        //不可以輸入的內容..排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(0, 2) == '0'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        }
                        else {
                            if (a_newText === '-') {
                                return null
                            }
                            else return a_newText;
                        }
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})

//限制只可輸入正整數（例:'123'）
.directive('onlyPInteger', ['$filter', function ($filter) {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入數字、小數點0位
                    if (RegExp(/^(\d*?)$/).test(a_newText) && (!isNaN(l_f))) {
                        //不可以輸入的內容..排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(0, 2) == '0')) || (a_newText == '-')) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else {
                            return a_newText;
                        }
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
            //顯示千分號1,234
            // ngModelCtrl.$formatters.push(function (a_text) {
            //Model -> View
            //     return $filter('number')(a_text, 0);
            // })
        }
    }
}])


//only-money = "true"只能輸入數字,"false" 可輸入任意文字 
.directive('onlyMoney', ['$filter', function ($filter) {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model

            function l_fromUser(a_newText) {
                if (attrs.onlyMoney == "false" && isNaN(a_newText)) return a_newText;

                if (!a_newText || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                var l_old = ngModelCtrl.$modelValue;
                a_newText = a_newText.toString().replace(/[\,]/g, '');
                var l_f = parseFloat(a_newText);



                if ((RegExp(/^(-?\d*(\.\d{0,2})?)$/).test(a_newText) && !isNaN(l_f))) {
                    if (a_newText.substring(a_newText.length - 1, a_newText.length) == '.') {
                        var b = $filter('number')(a_newText);
                        el.val(b + '.');
                    } else {
                        var b = $filter('number')(a_newText);
                        el.val(b);
                    }

                    return l_f;

                } else {

                    var b = $filter('number')(l_old);
                    el.val(b);
                    ngModelCtrl.$setViewValue(b);
                    ngModelCtrl.$render();

                    return l_old;
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
            //顯示千分號1,234
            ngModelCtrl.$formatters.push(function (a_newText) {
                if (attrs.onlyMoney == "false" && isNaN(a_newText)) return a_newText;
                if (a_newText == "-") return "-";
                return $filter('number')(a_newText, 2);
            });
        }
    };
}])

//only-money-onblur = "true"只能輸入數字,"false" 可輸入任意文字
//only-money-int = "99" 整數位數
//only-money-dec = "2" 小數位數
//允許輸入null（例:only-money-nullable="true"）
.directive('onlyMoneyOnblur', ['$filter', function ($filter) {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');

            var intLength = '99';//整數位數
            var decLength = '0';//小數位數
            var nullable = false;//允許null
            if (!isNaN(attrs.onlyMoneyInt)) {
                intLength = attrs.onlyMoneyInt;
            }

            if (!isNaN(attrs.onlyMoneyDec)) {
                decLength = attrs.onlyMoneyDec;
            }

            if (attrs.onlyMoneyNullable == "true") {
                nullable = true;
            }

            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                if (nullable == true) {
                    if (a_newText == "" || a_newText == null) {
                        return null;
                    }
                }

                if (a_newText == "-") return 0;
                if (attrs.onlyMoneyOnblur == "false" && isNaN(a_newText)) return a_newText;
                if (!a_newText || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                //console.log(a_newText);
                var l_old = ngModelCtrl.$modelValue;
                a_newText = a_newText.toString().replace(/[\,]/g, '');
                var l_f = parseFloat(a_newText);

                var regexp = null;

                if (decLength == '0') {
                    regexp = new RegExp("^(-?\\d{0," + intLength + "}(\\d{0," + decLength + "})?)$");
                } else {
                    regexp = new RegExp("^(-?\\d{0," + intLength + "}(\\.\\d{0," + decLength + "})?)$");
                }

                if (regexp.test(a_newText) && !isNaN(l_f)) {
                    return l_f;
                } else {
                    //console.log(a_newText);
                    var countDecimals = 0;
                    if (l_old) countDecimals = Number(l_old).countDecimals();
                    var b = $filter('number')(l_old, countDecimals);
                    el.val(b);
                    ngModelCtrl.$setViewValue(b);
                    ngModelCtrl.$render();

                    return l_old;
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);

            ngModelCtrl.$formatters.push(function (a_newText) {
                if (nullable == true) {
                    if (a_newText == "" || a_newText == null) {
                        return null;
                    }
                }
                if (attrs.onlyMoney == "false" && isNaN(a_newText)) return a_newText;
                if (a_newText == "-") return "-";
                var countDecimals = 0;
                if (!isNaN(a_newText)) countDecimals = Number(a_newText).countDecimals();
                return $filter('number')(a_newText, countDecimals);
            });

            el.bind('blur', function () {
                var modelValue = ngModelCtrl.$modelValue;
                var viewValue = ngModelCtrl.$viewValue;
                if (nullable == true) {
                    if (viewValue == null) {
                        return;
                    }
                    if (viewValue == "") {
                        ngModelCtrl.$modelValue = null;
                        ngModelCtrl.$render();
                        return;
                    }
                }
                if (attrs.onlyMoneyOnblur == "false" && !RegExp(/^(-?\d*(\.\d{0,2})?)$/).test(viewValue)) return viewValue;
                ngModelCtrl.$modelValue = parseFloat(ngModelCtrl.$modelValue);
                if (viewValue == "-") return ngModelCtrl.$viewValue == '0';
                var countDecimals = 0;
                if (!isNaN(modelValue)) countDecimals = Number(modelValue).countDecimals();
                ngModelCtrl.$viewValue = $filter('number')(modelValue, countDecimals);
                ngModelCtrl.$modelValue = parseFloat(ngModelCtrl.$modelValue);
                ngModelCtrl.$render();
            });
        }
    };
}])

//限制只可輸入數值-整數a位小數點b位（例:only-number-float="a,b"）
//限制只可輸入數值-整數a位小數點b位且限制最大值c最小值d（例:only-number-float="a,b,c,d"）Validity:range
.directive('onlyNumberFloat', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            var intLength = '99';//最大整數位數
            var decLength = '2';//最大小數位數
            var maxNumber = '';
            var minNumber = '';
            var regexp = null;

            ngModelCtrl.$options = {
                allowInvalid: true,
                updateOnDefault: true
            };

            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點、小數點後4位
                    if (regexp.test(a_newText) && (!isNaN(l_f)) || a_newText === '-') {
                        //排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0') && (a_newText.substr(1, 1) != '.')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(1, 1) == '0') && (a_newText.substr(2, 1) != '.'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else
                            if (a_newText === '-') {
                                return null;
                            }
                            else {
                                return a_newText;
                            }
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            
            
            attrs.$observe('onlyNumberFloat', function (param) {
                if (param) {
                    var arrayParam = attrs.onlyNumberFloat.split(',');
                    if (arrayParam.length == 2) {
                        if (!isNaN(arrayParam[0]) && !isNaN(arrayParam[1])) {
                            intLength = arrayParam[0];
                            decLength = arrayParam[1];
                        }
                    }

                    if (arrayParam.length == 4) {
                        if (!isNaN(arrayParam[0]) && !isNaN(arrayParam[1]) && !isNaN(arrayParam[2]) && !isNaN(arrayParam[3])) {
                            intLength = arrayParam[0];
                            decLength = arrayParam[1];
                            if (arrayParam[2] >= arrayParam[3]) {
                                maxNumber = Number(arrayParam[2]);
                                minNumber = Number(arrayParam[3]);
                            } else {
                                console.error("maxNumber 需大於等於 minNumber");
                            }
                        }
                    }
                }

                if (decLength == '0') {
                    regexp = new RegExp("^(-?\\d{0," + intLength + "}(\\d{0," + decLength + "})?)$");
                } else {
                    regexp = new RegExp("^(-?\\d{0," + intLength + "}(\\.\\d{0," + decLength + "})?)$");
                }

                ngModelCtrl.$validate();
            });

            ngModelCtrl.$validators.range = function (modelValue, viewValue) {
                if (maxNumber !== "" && minNumber !== "" && !isNaN(maxNumber) && !isNaN(minNumber)) {
                    if (Number(viewValue) > maxNumber || Number(viewValue) < minNumber) {
                        return false;
                    } else {
                        return true
                    }
                }
                return true;
            };

            ngModelCtrl.$parsers.push(l_fromUser);
        }
    };
})

//elm.bind('blur', function () {
//    ctrl.$viewValue = (ctrl.$modelValue / 100).toFixed(2);
//    ctrl.$render();
//});

//限制只可輸入數字字串（例:'0023'）
.directive('onlyIntegerStr', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                //可輸入數字、小數點0位
                if (RegExp(/^(\d*?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '') {
                    return a_newText;
                } else {
                    ////console.log('nie');
                    ngModelCtrl.$setViewValue(l_old);
                    ngModelCtrl.$render();
                    return l_old;
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})

//限制只可大寫字母(自動轉換)
.directive('onlyUpperCase', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModel) {
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_transText = a_newText.toUpperCase().replace(/ /g, '');
                if (l_transText != a_newText) {
                    ngModel.$setViewValue(l_transText);
                    ngModel.$render();
                }
                return l_transText;
            }
            ngModel.$parsers.push(l_fromUser);
        }
    }
})

//限制只可小寫字母(自動轉換)
.directive('onlyLowerCase', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModel) {
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_transText = a_newText.toLowerCase().replace(/ /g, '');
                if (l_transText != a_newText) {
                    ngModel.$setViewValue(l_transText);
                    ngModel.$render();
                }
                return l_transText;
            }
            ngModel.$parsers.push(l_fromUser);
        }
    }
})

//max-length="16" 限制長度
.directive('maxLength', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModel) {
            //傳入newText，return value 給 model
            var maxlength = Number(attrs.maxLength);
            function l_fromUser(a_newText) {

                if (a_newText) {
                    var l_old = ngModel.$modelValue;
                    var l_len = a_newText.length;
                    if (l_len > maxlength) {
                        ngModel.$setValidity('length', false);
                        ngModel.$setViewValue(l_old);
                        ngModel.$render();
                        return l_old;
                    }
                }
                ngModel.$setValidity('length', true);
                return a_newText;
            }
            ngModel.$parsers.push(l_fromUser);
        }
    }
})


//max-length="16" 只驗證 可輸入大於限制的長度
.directive('maxLength2', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModel) {
            //傳入newText，return value 給 model
            var maxlength = Number(attrs.maxLength2);
            function l_fromUser(a_newText) {
                if (a_newText) {
                    var l_old = ngModel.$modelValue;
                    var l_len = a_newText.length;
                    if (l_len > maxlength) {
                        ngModel.$setValidity('length', false);
                        return a_newText;
                    }
                }
                ngModel.$setValidity('length', true);
                return a_newText;

            }
            ngModel.$parsers.push(l_fromUser);
        }
    }
})

//only-receipt 只能輸入統一發票格式 可key"收據xxx"
.directive('onlyReceipt', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModel) {
            //傳入newText，return value 給 model

            var f = /^[a-zA-Z]{2}[0-9]{1}[0-9]*$/;

            function l_fromUser(a_newText) {
                if (a_newText) {
                    a_newText = a_newText.toUpperCase();
                    ngModel.$setViewValue(a_newText);
                    ngModel.$render();
                    if (a_newText.length >= 2) {
                        if (a_newText.substring(0, 2) == "收據") {
                            ngModel.$setValidity('receipt', true);
                            return a_newText;
                        } else if (a_newText.length != 10) {
                            ngModel.$setValidity('receipt', false);
                            return a_newText
                        }
                    }

                    if (f.test(a_newText)) {
                        ngModel.$setValidity('receipt', true);
                        return a_newText;
                    }

                    ngModel.$setValidity('receipt', false);
                    return a_newText;
                } else {

                    ngModel.$setValidity('receipt', true);
                    return a_newText;
                }

            }
            ngModel.$parsers.push(l_fromUser);
        }
    }
})

//限制只可輸入正整數（例:'七碼yyymmdd顯示yyy/mm/dd'）
.directive('onlyDateTw2', ['$filter', '$window', function ($filter, $window) {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, element, attrs, ngModel) {
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModel.$modelValue;
                var l_f = new String(a_newText);
                if (!l_f.length == 0) {

                    if (a_newText === '') {
                        ngModel.$setValidity('date', false);
                        return '';
                    }
                    else {
                        var v = new String(a_newText);
                        v = v.replace(/\//ig, '');
                        var Y, M, D, d_value, s_value;
                        if (v.length == 7) {/*1001215*/
                            Y = v.substring(0, 3) - 0 + 1911;
                            M = v.substring(3, 5) - 0 - 1;
                            D = v.substring(5, 7) - 0;
                            d_value = new Date(Y, M, D);
                        } else if (v.length == 6) {/*981215*/
                            Y = v.substring(0, 2) - 0 + 1911;
                            M = v.substring(2, 4) - 0 - 1;
                            D = v.substring(4, 6) - 0;
                            d_value = new Date(Y, M, D);
                        } else {
                            return "";
                        }

                        var d_value = new Date(d_value);
                        var year, mon, day;
                        year = d_value.getFullYear() - 1911;
                        mon = (d_value.getMonth().toString() - 0) < 9 ? "0" + (d_value.getMonth() - 0 + 1) : (d_value.getMonth() - 0 + 1);

                        day = (d_value.getDate().toString() - 0) < 10 ? "0" + (d_value.getDate() - 0) : (d_value.getDate() - 0);
                        s_value = year + "" + mon + "" + day;

                        ngModel.$setValidity('date', true);
                        return s_value;
                    }
                }
                else {
                    ngModel.$setValidity('date', true);
                    return '';
                }
            }
            ngModel.$parsers.push(l_fromUser);
            //顯示日期格式
            ngModel.$formatters.push(function toView(a_value) {
                //Model value -> View display text

                var v = new String(a_value);

                v = v.replace(/\//ig, '');
                var Y, M, D, d_value, s_value;
                if (v.length == 7) {/*1001215*/
                    Y = v.substring(0, 3) - 0 + 1911;
                    M = v.substring(3, 5) - 0 - 1;
                    D = v.substring(5, 7) - 0;
                    d_value = new Date(Y, M, D);
                } else if (v.length == 6) {/*981215*/
                    Y = v.substring(0, 2) - 0 + 1911;
                    M = v.substring(2, 4) - 0 - 1;
                    D = v.substring(4, 6) - 0;
                    d_value = new Date(Y, M, D);
                } else {
                    return "";
                }

                var year, mon, day;
                year = d_value.getFullYear() - 1911;
                mon = d_value.getMonth() < 9 ? "0" + (d_value.getMonth() - 0 + 1) : (d_value.getMonth() - 0 + 1);

                day = d_value.getDate() < 10 ? "0" + (d_value.getDate() - 0) : (d_value.getDate() - 0);
                s_value = year + "/" + mon + "/" + day;

                return s_value;
            })
        }
    }
}])

//限制只可輸入正整數（例:'七碼yyymmdd顯示yyy/mm/dd'）
.directive('onlyDateTw', ['$filter', '$window', function ($filter, $window) {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, element, attrs, ngModel) {
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModel.$modelValue;
                var l_f = a_newText;

                if (l_f.length !== 0) {
                    if (a_newText === '') {
                        ngModel.$setValidity('date', false);
                        ngModel.$setViewValue('');
                        ngModel.$render();
                        return '';
                    }
                    else {
                        var v = a_newText;
                        v = v.replace(/\//ig, '');
                        var Y, M, D, d_value, s_value;

                        if (v.length > 7) {
                            ngModel.$setViewValue(l_old);
                            return l_old;
                        }

                        if (v.length == 7) {/*1001215*/
                            if (parseInt(a_newText.substring(0, 1)) > 2) {
                                a_newText = "1" + a_newText.substring(1, v.length);
                                ngModel.$setViewValue(a_newText);
                                element.val(a_newText);
                                return a_newText;
                            }

                            Y = v.substring(0, 3) - 0 + 1911;
                            M = v.substring(3, 5) - 0 - 1;
                            D = v.substring(5, 7) - 0;
                            d_value = new Date(Y, M, D);
                        } else {
                            ngModel.$setValidity('date', false);

                            return "";
                        }

                        d_value = new Date(d_value);
                        var year, mon, day;
                        year = d_value.getFullYear() - 1911;
                        year = year < 100 ? "0" + year.toString() : year;
                        mon = (d_value.getMonth().toString() - 0) < 9 ? "0" + (d_value.getMonth() - 0 + 1) : (d_value.getMonth() - 0 + 1);

                        day = (d_value.getDate().toString() - 0) < 10 ? "0" + (d_value.getDate() - 0) : (d_value.getDate() - 0);
                        s_value = year + "" + mon + "" + day;
                        var t_value = year + "/" + mon + "/" + day;

                        ngModel.$setValidity('date', true);

                        if (v.length == 7) {
                            element.val(t_value);
                        }
                        return s_value;
                    }
                }
                else {
                    ngModel.$setValidity('date', true);

                    return '';
                }
            }
            ngModel.$parsers.push(l_fromUser);
            //顯示日期格式
            ngModel.$formatters.push(function (a_value) {
                //Model value -> View display text
                if (!a_value) return "";
                var v = a_value;

                v = v.replace(/\//ig, '');
                var Y, M, D, d_value, s_value;
                if (v.length == 7) {/*1001215*/
                    Y = v.substring(0, 3) - 0 + 1911;
                    M = v.substring(3, 5) - 0 - 1;
                    D = v.substring(5, 7) - 0;
                    d_value = new Date(Y, M, D);
                } else {
                    return "";
                }

                var year, mon, day;
                year = d_value.getFullYear() - 1911;
                year = year < 100 ? "0" + year.toString() : year;
                mon = d_value.getMonth() < 9 ? "0" + (d_value.getMonth() - 0 + 1) : (d_value.getMonth() - 0 + 1);

                day = d_value.getDate() < 10 ? "0" + (d_value.getDate() - 0) : (d_value.getDate() - 0);
                s_value = year + "/" + mon + "/" + day;

                return s_value;
            });
        }
    };
}])

//限制只可輸入正整數（例:'123'）預設為yyyy/MM/dd
//only-date-format="yyyy-MM-dd"
.directive('onlyDate', ['$filter', '$window', function($filter, $window) {
  return {
    restrict: 'A',
    require: 'ngModel',
    link: function(scope, element, attrs, ngModel) {
      var dateFormat = "yyyy/MM/dd";
      if (attrs.onlyDateFormat) {
        dateFormat = attrs.onlyDateFormat;
      }
      
      //傳入newText，return value 給 model
      function l_fromUser(a_newText) {
        var l_old = ngModel.$modelValue;
        var l_f = Date.parse(a_newText);

        if (a_newText) {
          var v = a_newText;
          v = v.replace(/\//ig, '');
          if(!isNaN(v)){
            if(v.length == 8){
              var yyyy = v.substring(0, 4) - 0 ;
              var MM = v.substring(4, 6) - 0 - 1;
              var dd = v.substring(6) - 0;
              var dateValue = new Date(yyyy, MM, dd);
			  var formatDate = ("0000"+ String(dateValue.getFullYear())).slice(-4) + "/" + ("0"+ String(dateValue.getMonth()+1)).slice(-2) + "/" + ("0" + String(dateValue.getDate())).slice(-2);
			  
			  ngModel.$setViewValue(formatDate);
              ngModel.$render();
              ngModel.$setValidity('date', true);
              
              return formatDate;
              //return dateValue.getFullYear() + "/" + (dateValue.getMonth()+1) + "/" + dateValue.getDate();
            }else{
              ngModel.$setValidity('date', false);
            }
            //return v;
          }else{
            ngModel.$setValidity('date', false);
            return l_old;
          }
        } else {
          ngModel.$setValidity('date', true);
          return null;
        }

      }
      ngModel.$parsers.push(l_fromUser);
      //顯示日期格式
      ngModel.$formatters.push(function(a_value) {
        //Model value -> View display text
        return $filter('date')(a_value, dateFormat);
      })
    }
  }
}])

//限制只可輸入正整數（例:'123'）
.directive('onlyDateTime', ['$filter', '$window', function ($filter, $window) {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, element, attrs, ngModel) {
            if (!element.attr('placeholder')) {
                element.attr("placeholder", "yyyy/MM/dd HH:mm:ss");
                //  $compile(element[0].form)(scope);
            }
            function l_fromUser(a_text) {
                var l_old = ngModel.$modelValue;
                var l_f = Date.parse(a_text);
                if (!isNaN(l_f) || a_text === '') {
                    ngModel.$setValidity('date', true);
                    if (a_text === '') {
                        return null
                    }
                    else {
                        var l_d = new Date(a_text);
                        return $filter('date')(l_d, "yyyy/MM/dd HH:mm:ss"); //dateToStr(l_d);
                    }
                }
                else {
                    ngModel.$setValidity('date', false);
                }
            }
            ngModel.$parsers.push(l_fromUser);
            //顯示日期格式
            ngModel.$formatters.push(function (a_text) {
                //Model -> View
                return $filter('date')(a_text, "yyyy/MM/dd HH:mm:ss");
            })
        }
    }
}])


//格式化日期
.directive('validDate', ['$filter', '$window', '$parse', '$timeout', function ($filter, $window, $parse, $timeout) {
    return {
        require: 'ngModel',
        link: function (scope, element, attrs, ngModel) {
            ngModel.$parsers.push(function (a_data) {
                //View -> Model
                return a_data
            })
            ngModel.$formatters.push(function (a_data) {
                //Model -> View
                return $filter('date')(a_data, "yyyy/MM/dd");
            })
            function l_validate(value) {
                var d = Date.parse(value);
                // it is a date
                if (isNaN(d)) { // d.valueOf() could also work
                    ngModel.$setValidity('valid', false);
                } else {
                    ngModel.$setValidity('valid', true);
                }
            }

            scope.$watch(function () {
                return ngModel.$viewValue;
            }, l_validate);
        }
    }
}])

//使日期input中的資料格式化
//在input中添加[required valid-date]屬性
.directive('validDate2', ['$filter', '$window', '$parse', '$timeout', function ($filter, $window, $parse, $timeout) {
    return {
        require: '?ngModel',
        restrict: 'A',
        compile: function () {
            var moment = $window.moment;
            var getter, setter;
            return function (scope, element, attrs, ngModel) {
                //Declaring the getter and setter
                getter = $parse(attrs.ngModel);
                setter = getter.assign;
                //Set the initial value to the View and the Model
                ngModel.$formatters.unshift(function (modelValue) {
                    if (!modelValue) return "";
                    var retVal = $filter('date')(modelValue, "yyyy/MM/dd");
                    setter(scope, retVal);
                    //console.log('Set initial View/Model value from: ' + modelValue + ' to ' + retVal);
                    return retVal;
                });

                // If the ngModel directive is used, then set the initial value and keep it in sync
                if (ngModel) {
                    element.on('blur', function (event) {
                        //var moment = $window.moment;
                        var date = moment($filter('date')(element.val(), "yyyy/MM/dd"));
                        // if the date entered is a valid date then save the value
                        if (date && moment(element.val(), "YYYY/MM/DD").isValid() && date <= moment() && date >= moment("1900/01/01")) {
                            element.css('background', 'white');
                            element[0].value = $filter('date')(date.toDate(), "yyyy/MM/dd");
                            //console.log('change value to ' + element.val());
                            var newValue = element.val();
                            scope.$apply(function () {
                                setter(scope, newValue);
                            });
                        } else { //show an error and clear the value
                            //console.log('INCORRECT VALUE ENTERED');
                            element.css('background', 'pink');
                            element[0].value = "";
                            scope.$apply(function () {
                                setter(scope, '');
                            });
                        }
                    });
                }
            };
        }
    };
}])

//民國7碼yyymmdd => yyy/mm/dd
.filter('twDateFilter', function () {
    return function (str) {
        if (str) {
            if (str.length == 7) {
                return str.substring(0, 3) + "/" + str.substring(3, 5) + "/" + str.substring(5, 7);
            } else if (str.length == 6) {
                return str.substring(0, 2) + "/" + str.substring(2, 4) + "/" + str.substring(4, 7);
            } else {
                return str;
            }
        } else {
            return str;
        }
    }
})




//在input日期下拉[Datepicker]
.directive('mydatepicker', ['$parse', function ($parse) {
    return {
        restrict: "E",
        replace: true,
        transclude: false,
        compile: function (element, attrs) {
            var modelAccessor = $parse(attrs.ngModel);

            var html = "<input type='text' id='" + attrs.id + "' >" +
               "</input>";

            var newElem = $(html);
            element.replaceWith(newElem);

            return function (scope, element, attrs, controller) {

                var processChange = function () {
                    var date = new Date(element.datepicker("getDate"));

                    scope.$apply(function (scope) {
                        // Change bound variable
                        modelAccessor.assign(scope, date);
                    });
                };

                element.datepicker({
                    inline: true,
                    onClose: processChange,
                    onSelect: processChange
                });

                scope.$watch(modelAccessor, function (val) {
                    var date = new Date(val);
                    element.datepicker("setDate", date);
                });

            };

        }
    };
}])

//將ngModel監聽事件改為blur
.directive('ngModelOnblur', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        priority: 1,//for 1.2.x
        link: function (scope, elm, attr, ngModelCtrl) {
            if (attr.type === 'radio' || attr.type === 'checkbox') return;
            elm.off('input keydown change');
            elm.bind('blur', function () {
                scope.$apply(function () {
                    ngModelCtrl.$setViewValue(elm.val());
                });
            });
            elm.bind("keydown keypress", function (event) {
                if (event.which === 13) {
                    scope.$apply(function () {
                        ngModelCtrl.$setViewValue(elm.val());
                    });
                }
            });
        }
    };
})

.directive('myQubtn', function () {
    return {
        restrict: 'E',
        replace: true,
        scope: true,
        //  transclude: true,
        template: '<span class="input-group-addon btn btn-info" ng-click="doQuModal()">' +
            '<span class="caret"></span> </span>'
        ,
        //compile: function (a_element, a_attrs) {
        //    var l_htmlText =
        //        '<span id="' + a_attrs.id + '" class="input-group-addon btn-info" ng-click="hi()">' +
        //        '<span class="caret"></span> </span>';
        //    a_element.replaceWith(l_htmlText);
        //},
        link: function (a_scope, a_element, a_attrs) {
            a_scope.doQuModal = function () { a_scope.$parent.doQuModal(a_attrs.id); }
        }
        //,
        //link: function (scope, a_element, a_attrs) {
        //    $compile(a_element.contents())(scope.$parent);
        //}
    };
})

/*
  app.directive('choices', function ($compile) {
      var tpl = '<ul class="abc" ng-repeat="choice in value">' +
        '  <li>' +
        '    {{ choice.name }}' +
        '    <span class="muted">' +
        '      ({{ choice.questions.length }} questions)' +
        '    </span>' +
        '' +
          '    <questions value="choice.questions" on-edit="onEdit({subQuestion: question})"></questions>'
      '  </li>' +
      '</ul>';

      return {
          restrict: 'E',
          terminal: true,
          scope: { value: '=', onEdit: '&' },
          template: tpl,
          link: function (scope, element, attrs) {
              $compile(element.contents())(scope.$new());
          }
      };
  });


  myMod.directive('myQubtn', function () {
      return {
          restrict: 'E',
          replace: true,
          scope: {
          stages: "="
          , at: "="  },
          compile: function(a_element, a_attrs)
          {
              var l_htmlText = 
                  '<span id="' + a_attrs.id + '" class="input-group-addon btn-info" ng-click="doQuModal(\'' + a_attrs.id + '\')">' +
                  '<span class="caret"></span> </span>';
              a_element.replaceWith($compile(l_htmlText));
              $compile($(element))(scope);
          }             
      };
  });
  */

.directive('formInput', function () {
    return {
        restrict: 'E',
        compile: function (element, attrs) {
            var type = attrs.type || 'text';
            var required = attrs.hasOwnProperty('required') ? "required='required'" : "";
            var htmlText = '<div class="control-group">' +
                '<label class="control-label" for="' + attrs.formId + '">' + attrs.label + '</label>' +
                    '<div class="controls">' +
                    '<input type="' + type + '" class="input-xlarge" id="' + attrs.formId + '" name="' + attrs.formId + '" ' + required + '>' +
                    '</div>' +
                '</div>';
            element.replaceWith(htmlText);
        }
    }
})

.directive('fileModel', ['$parse', function ($parse) {
    return {
        restrict: 'A',
        link: function (scope, element, attrs) {
            var model = $parse(attrs.fileModel);
            var modelSetter = model.assign;

            element.bind('change', function () {
                scope.$apply(function () {
                    modelSetter(scope, element[0].files[0]);
                });
            });
        }
    };
}])


.directive('categoryHeader', function () {
    function link(scope, element, attrs) {
        var gridId = scope.categoryHeader.$gridScope.gridId;
        element.addClass(gridId);
        // create cols as soon as $gridscope is avavilable
        // grids in tabs with lazy loading come later, so we need to 
        // setup a watcher
        scope.$watch('categoryHeader.$gridScope', function (gridScope, oldVal) {
            if (!gridScope) {
                return;
            }

            // setup listener for scroll events to sync categories with table
            var viewPort = scope.categoryHeader.$gridScope.domAccessProvider.grid.$viewport[0];
            var headerContainer = scope.categoryHeader.$gridScope.domAccessProvider.grid.$headerContainer[0];

            // watch out, this line usually works, but not always, because under certains conditions
            // headerContainer.clientHeight is 0
            // unclear how to fix this. a workaround is to set a constant value that equals your row height 
            scope.headerRowHeight = headerContainer.clientHeight;

            angular.element(viewPort).bind("scroll", function () {
                // copy total width to compensate scrollbar width
                $(element).find(".categoryHeaderScroller")
                  .width($(headerContainer).find(".ngHeaderScroller").width());
                $(element).find(".ngHeaderContainer")
                  .scrollLeft($(this).scrollLeft());
            });

            // setup listener for table changes to update categories                
            scope.categoryHeader.$gridScope.$on('ngGridEventColumns', function (event, reorderedColumns) {
                var gridId = scope.categoryHeader.$gridScope.gridId;
                createCategories(event, reorderedColumns, gridId);
            });
        });
        var createCategories = function (event, cols, gridId) {
            scope.categoryGridId = gridId;
            scope.categories = [];
            var lastDisplayName = "";
            var totalWidth = 0;
            var left = 0;
            angular.forEach(cols, function (col, key) {
                if (!col.visible) {
                    return;
                }
                totalWidth += col.width;
                var displayName = (typeof (col.colDef.categoryDisplayName) === "undefined") ?
                  "\u00A0" : col.colDef.categoryDisplayName;


                if (col.pinned) {
                    scope.categories.push({
                        displayName: lastDisplayName,
                        width: totalWidth - col.width,
                        left: left,
                        pinned: true,
                        colClass: col.colIndex()
                    });
                    left += (totalWidth - col.width);
                    totalWidth = col.width;
                } else if (displayName !== lastDisplayName) {
                    scope.categories.push({
                        displayName: lastDisplayName,
                        width: totalWidth - col.width,
                        left: left,
                        pinned: false,
                        colClass: ''
                    });
                    left += (totalWidth - col.width);
                    totalWidth = col.width;
                    lastDisplayName = displayName;
                }
            });
            if (totalWidth > 0) {
                scope.categories.push({
                    displayName: lastDisplayName,
                    width: totalWidth,
                    left: left
                });
            }
        };
        createCategories(null, scope.categoryHeader.$gridScope.columns, gridId);
    }
    return {
        scope: {
            categoryHeader: '='
        },
        restrict: 'EA',
        templateUrl: '/Scripts/ksijs/category_header.html',
        link: link
    };
})


//text-mask 文字遮罩 將4~7字轉為*號  text-mask-disabled =  "{Expressions}" if true關閉遮罩
.directive('textMask', [function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        Priority: 0,
        scope: {
            isDisabled: "=?textMaskDisabled"
        },
        link: function (scope, element, attrs, ngModel) {

            if (!scope.isDisabled) scope.isDisabled = false;

            scope.$watch("isDisabled", function (n, o) {
                var tmp = ngModel.$viewValue;
                if (n === true) {
                    element.val(tmp);
                } else {
                    element.val(toMask(tmp));
                }
            });

            function toMask(text) {
                if (text) {
                    switch (text.length) {
                        case 1:
                        case 2:
                        case 3:
                            return text;
                        case 4:
                            return text.substring(0, 3) + '*';
                        case 5:
                            return text.substring(0, 3) + '**';
                        case 6:
                            return text.substring(0, 3) + '***';
                        case 7:
                            return text.substring(0, 3) + '****';
                        case 8:
                            return text.substring(0, 3) + '*****';
                        case 9:
                            return text.substring(0, 3) + '*****' + text.substring(text.length - 1, text.length);
                        case 10:
                            return text.substring(0, 3) + '*****' + text.substring(text.length - 2, text.length);
                        default:
                            return text.substring(0, 3) + '*****' + text.substring(8, text.length);
                    }
                } else {
                    return '';
                }
            }

            ngModel.$$getOptions = {
                dobounce: { 'default': 500, 'blur': 0, '*': 1000 },
                updateOn: 'blur'
            };

            $(element).on('focus', function () {
                if (scope.isDisabled === false) {
                    element.val('');
                }
            });

            $(element).on('focusout', function () {
                var tmp = ngModel.$viewValue;
                ngModel.$commitViewValue();
                ngModel.$render();
                if (scope.isDisabled === true) {
                    element.val(tmp);
                } else {
                    element.val(toMask(tmp));
                }
            });

            //$(element).on('keyup', function (k) {
            //    console.log(k.keyCode);
            //    if (k.keyCode == 27) {
            //        ngModel.$rollbackViewValue();
            //        $(':focus').blur();
            //    }
            //});

            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModel.$modelValue;
                var l_f = a_newText;
                if (scope.isDisabled === true) {
                    element.val(a_newText);
                } else {
                    element.val(toMask(a_newText));
                }
                return a_newText;
            }
            ngModel.$parsers.push(l_fromUser);
            ngModel.$formatters.push(function (a_value) {
                //Model value -> View display text
                var result = "";
                if (scope.isDisabled === true) {
                    result = a_value;
                } else {
                    result = toMask(a_value);
                }
                return result;
            });
        }
    };
}])

.directive('selectOnFocus', function () {
    // Linker function
    return function (scope, element, attrs) {
        element.bind('focus', function () {
            this.select();
        });
    };
})

//限制只可輸入英數字與空白
.directive('onlyAlphanumeric', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var newTextNoSpace = a_newText.replace(/ /g, "");

                if (RegExp(/^\w*$/).test(newTextNoSpace)) {
                    if (newTextNoSpace != a_newText) {
                        ngModelCtrl.$setViewValue(newTextNoSpace);
                        ngModelCtrl.$render();
                        return newTextNoSpace;
                    } else {
                        return a_newText;
                    }
                } else {
                    ngModelCtrl.$setViewValue(l_old);
                    ngModelCtrl.$render();
                    return l_old;
                }
            }

            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
    })

    //限制只可輸入英文字與空白
    .directive('onlyAlphabet', function () {
        return {
            restrict: 'A',
            require: 'ngModel',
            link: function (scope, el, attrs, ngModelCtrl) {
                //傳入newText，return value 給 model
                function l_fromUser(a_newText) {
                    var l_old = ngModelCtrl.$modelValue;
                    if (RegExp(/^[a-zA-Z ]*$/).test(a_newText)) {
                        return a_newText;
                    } else {
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }

                ngModelCtrl.$parsers.push(l_fromUser);
            }
        }
    })

//限制日期輸入民國yyy/mm
.directive('onlyDateYyymm', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, element, attrs, ngModel) {
            if (!element.attr('placeholder')) {
                element.attr("placeholder", "yyy/mm");
                //  $compile(element[0].form)(scope);
            }
            function l_fromUser(a_text) {
                ngModel.$setValidity('date', false);
                var l_old = ngModel.$modelValue;
                var newTextNoSpace = a_text.replace(/ /g, "");
                newTextNoSpace = newTextNoSpace.replace(/\//g, "");
                if (RegExp(/^[0-9]*$/).test(newTextNoSpace) && newTextNoSpace.length < 6) {
                    if (newTextNoSpace.length == 5 && !RegExp(/^[0-9]{3}[\/]{1}[0-9]{2}$/).test(a_text)) {
                        var yyy = newTextNoSpace.substring(0, 3);
                        var mm = newTextNoSpace.substring(3, 6);
                        if (Number(mm) > 12) {
                            mm = "12";
                        } else if (Number(mm) < 1) {
                            mm = "01";
                        }
                        var result = yyy + "/" + mm;
                        ngModel.$setViewValue(result);
                        ngModel.$render();
                        return yyy + mm;
                    } else if (RegExp(/^[0-9]{3}[\/]{1}[0-9]{2}$/).test(a_text)) {
                        var yyy = newTextNoSpace.substring(0, 3);
                        var mm = newTextNoSpace.substring(3, 6);
                        if (Number(mm) > 12 || Number(mm) < 1) {
                            if (Number(mm) > 12) {
                                mm = "12";
                            } else if (Number(mm) < 1) {
                                mm = "01";
                            }
                        }
                        var result = yyy + "/" + mm;
                        ngModel.$setViewValue(result);
                        ngModel.$render();
                        return yyy + mm;
                        ngModel.$setValidity('date', true);
                    }
                } else {
                    ngModel.$setViewValue(l_old);
                    ngModel.$render();
                    return l_old;
                }
                return '';
            }
            ngModel.$parsers.push(l_fromUser);

            //顯示日期格式
            ngModel.$formatters.push(function (a_value) {

                if (a_value) {
                    var value = a_value.toString();
                    if (value.length == 5) {
                        return value.substring(0, 3) + "/" + value.substring(3, 6);
                    }
                }
                return a_value;
            });
        }
    }
})

.directive('iframeOnload', [function () {
    return {
        scope: {
            callBack: '&iframeOnload'
        },
        link: function (scope, element, attrs) {
            element.on('load', function () {
                return scope.callBack();
            })
        }
    }
}]);
