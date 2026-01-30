/*
* Ksijs Angularjs JavaScript Addon
* Enums
* 
* @版本:v1.0.0
* @更新日期:
* @說明:
*       列舉項目
*/

'use strict';

angular.module('ksijs.enums', []).
  factory('ksiEnum', [function () {
      var service = {
          status: { browse: 0, insert: 1, edit: 2, search: 3 },
          printType: { PREVIEW: 0, PDF: 1, XLS: 2, ODS: 3, DOC: 4, ODT: 5 },
          somethingelse: { abc: 1, def: 2 }
      };
      return service;
  }]);