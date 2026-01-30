/*
* Ksijs Angularjs JavaScript
*
* @版本:v1.0.0
* @更新日期:
* @說明:
*       模組的Angularjs流程
*       
*/

'use strict';
/// <reference path="ksijs-localized.js" />
//ngGrid Header 群組
/// <reference path="category_header.html" />

angular.module('ksijs', ['ngResource', 'ksijs.enums', 'ksijs.directive', 'ui.select', 'ngSanitize'])

    //資料Web Server 例︰http:/localhost/api/apiMKCCOM01/:action
    .factory('ksiServer', ['$resource', function ($resource) {
        return $resource('/api/:controller/:action', { action: 'Init' }, {
            'init': { method: 'GET', params: { action: 'Init' }, isArray: false },
            'search': {
                method: 'POST', params: { action: 'Search' }, isArray: false, headers: {
                    'MnuIdToken': mnuIdToken
                }
            },
            'edit': {
                method: 'POST', params: { action: 'edit' }, isArray: false, headers: {
                    'MnuIdToken': mnuIdToken
                }
            },
            'batchSave': { method: 'POST', params: { action: 'batchSave' }, isArray: false },
            'insert': {
                method: 'POST', params: { action: 'insert' }, isArray: false, headers: {
                    'MnuIdToken': mnuIdToken
                }
            },
            'delete': {
                method: 'POST', params: { action: 'delete' }, isArray: false, headers: {
                    'MnuIdToken': mnuIdToken
                }
            },
            'detail': { method: 'POST', params: { action: 'detail' }, isArray: false },
            'refreshOpData': { method: 'POST', params: { action: 'RefreshOpData' }, isArray: false },
            'getOpData': { method: 'POST', params: { action: 'OpData' }, isArray: false },
            'quOther': { method: 'POST', params: { action: 'quOther' }, isArray: false },
            'getOther': { method: 'POST', params: { action: 'getOther' }, isArray: false },
            'quUpdate': { method: 'POST', params: { action: 'quUpdate' }, isArray: false },
            'exportFile': { method: 'POST', params: { action: 'ExportFile' }, isArray: false },
            'expXLS': { method: 'POST', params: { action: 'ExpXLS' }, isArray: false },
            'expDetailXLS': { method: 'POST', params: { action: 'ExpDetailXLS' }, isArray: false },
            'print': { method: 'POST', params: { action: 'Print' }, isArray: false },
            'printed': { method: 'POST', params: { action: 'Printed' }, isArray: false },
            'getFile': { method: 'GET', params: { action: 'GetFile' }, isArray: false },
            'uploadFile': {
                method: 'POST', params: { controller: 'UpLoad', action: 'UploadFile' }, isArray: true, headers: {
                    'Content-Type': 'multipart/form-data'  //, enctype: 'multipart/form-data'
                }
            },
            'batchOK': { method: 'POST', params: { action: 'batchOK' }, isArray: false },
            'impMasterXLS': { method: 'POST', params: { action: 'impMasterXLS' }, isArray: false },
            'impDetailXLS': { method: 'POST', params: { action: 'impDetailXLS' }, isArray: false },
            'expDetailTemplate': { method: 'POST', params: { action: 'ExpDetailTemplate' }, isArray: false }
        });

    }])

    //
    .factory('ksiLib', ['ksiEnum', 'ksiServer', '$window', '$timeout', '$q', '$sce', '$compile', '$http', function (ksiEnum, ksiServer, $window, $timeout, $q, $sce, $compile, $http) {
        return {
            setStatus: function ($scope, a_status) {
                $scope.status = a_status;
                if (($scope.status == ksiEnum.status.insert) || ($scope.status == ksiEnum.status.edit)) {
                    $scope.isShowEditPanel = true;
                } else {
                    $scope.isShowEditPanel = false;
                    $scope.editRow = {};
                }
            },
            init: function ($scope, a_myLib) {
                //--初始化initializing
                //Data Server API 代碼 //例︰ apiMKCCOM01
                $scope.isShowErrorMessage = true; //是否顯示所有ex錯誤訊息
                $scope.progArea = "undefined" != typeof g_AREA && g_AREA ? g_AREA : "";
                $scope.progApi = 'api' + $scope.progNo;
                $scope.loading = true;
                $scope.isMobile = isMobileCheck();
                $scope.setStatus = function (a_status) {
                    $scope.status = a_status;
                    if (($scope.status == ksiEnum.status.insert) || ($scope.status == ksiEnum.status.edit)) {
                        $scope.isShowEditPanel = true;
                    } else {
                        $scope.isShowEditPanel = false;
                        $scope.editRow = {};
                    }
                }
                $scope.setStatus(ksiEnum.status.browse);
                $scope.details = [];
                $scope.detailsData = [];
                $scope.detailsData_old = [];
                $scope.detailsSelectedRows = [];
                $scope.masterData = [];
                $scope.masterData_old = [];
                $scope.searchData = [];
                $scope.searchData_old = [];
                $scope.opData = [];
                $scope.masterDelta = newDeltaRow();
                $scope.editRow = null;
                $scope.displayRow = [];//單純用來顯示的欄位
                $scope.number = '';
                $scope.isResetSearchDefaultValue = false;

                $scope.curRow = [];
                $scope.isShowEditPanel = false;
                $scope.isRead = !($scope.isShowEditPanel);
                $scope.oldValue = null;
                //記錄欄位舊值 ng-focus="setOldValue($event)"
                $scope.setOldValue = function (a_sender) {
                    $scope.oldValue = a_sender.target.value;
                }
                //記錄欄位舊值 ng-focus="setSelectOldValue(COL_FIELD)" 用於select時
                //若使用$event.target.value會是抓到element上的value(option的索引值)而非model value
                $scope.setSelectOldValue = function (a_oldvalue) {
                    $scope.oldValue = angular.copy(a_oldvalue);
                }
                //--事件
                $scope.goBack = function (e) {
                    $scope.ifDirtyAndGo(e, function () {
                        if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                        $scope.setStatus(ksiEnum.status.browse);
                        a_myLib.doClearDetail($scope);

                        if (!$scope.$$phase) {
                            $scope.$apply();
                        }
                    });
                }
                $scope.quModals = [];//定義子查詢視窗
                $scope.quModals.push({ sender: 'batchPrintSetting', url: '/SYS/SYSBPT010Q', isMultiSelect: false, isAutoSearch: false });            //批次列印設定視窗
                $scope.doShowSearchModal = function (e) {
                    $scope.ifDirtyAndGo(e, function () {
                        showSearchModal();
                        if ($scope.isResetSearchDefaultValue) resetSearchForm($scope);
                        if (!isMobileCheck()) {
                            setFocusFirst('S');
                        }
                        if (!$scope.$$phase) {
                            $scope.$apply();
                        }
                    });
                }
                $scope.onBtnSearchClick = function () { a_myLib.onBtnSearchClick($scope); }
                $scope.doInsert = function (e) { a_myLib.doInsert($scope, e); }
                $scope.doInsertBatch = function () { a_myLib.doInsertBatch($scope); }
                $scope.doCopy = function (e) { return a_myLib.doCopy($scope, e); }
                $scope.doBatchCopy = function () { return a_myLib.doBatchCopy($scope); }
                $scope.doEdit = function (a_row) { a_myLib.doEdit($scope, a_row); }
                $scope.doGoFirst = function (e) { a_myLib.doGoFirst($scope, e); }
                $scope.doGoPrior = function (e) { a_myLib.doGoPrior($scope, e); }
                $scope.doGoNext = function (e) { a_myLib.doGoNext($scope, e); }
                $scope.doGoLast = function (e) { a_myLib.doGoLast($scope, e); }
                $scope.doCancel = function (e) { a_myLib.doCancel($scope, e); }
                $scope.doSearch = function () { a_myLib.doSearch($scope); }
                $scope.doSave = function () { a_myLib.doSave($scope); }
                $scope.doBatchSave = function () { a_myLib.doBatchSave($scope); }
                $scope.doBatchOK = function () { a_myLib.doBatchOK($scope); }
                $scope.doDelete = function () { a_myLib.doDelete($scope); }
                $scope.doDelMultiRow = function () { a_myLib.doDelMultiRow($scope); } //主檔批次刪除 2018.05.16 add
                $scope.doInsDetailRow = function (a_index) { return a_myLib.doInsDetailRow($scope, a_index); }
                $scope.doDelMutiDetailRow = function (a_index) { a_myLib.doDelMutiDetailRow($scope, a_index); }
                $scope.doRefreshDetail = function (a_oldRow) { a_myLib.doRefreshDetail($scope, a_oldRow); }
                $scope.doClearDetail = function () { a_myLib.doClearDetail($scope); }
                $scope.doRefreshOpData = function (a_opNames) { a_myLib.doRefreshOpData($scope, a_opNames); }
                $scope.doGetOpData = function (a_opName, a_opParam, a_target) { return a_myLib.doGetOpData($scope, a_opName, a_opParam, a_target); }
                $scope.doQuOther = function (a_deltaQuOther) { return a_myLib.doQuOther($q, $scope, a_deltaQuOther, true); }
                $scope.doQuOtherNoLoading = function (a_deltaQuOther) { return a_myLib.doQuOther($q, $scope, a_deltaQuOther, false); }
                $scope.doQuOtherByUrl = function (a_url, a_deltaQuOther) { return a_myLib.doQuOtherByUrl($q, $scope, a_url, a_deltaQuOther); }
                $scope.doQuUpdate = function (a_deltaQuOther) { return a_myLib.doQuUpdate($q, $scope, a_deltaQuOther); }
                $scope.doExportFile = function () { return a_myLib.doExportFile($scope); }
                $scope.doExpXLS = function () { return a_myLib.doExpXLS($scope,'XLS'); }
                $scope.doExportODS = function () { return a_myLib.doExpXLS($scope,'ODS'); }
                $scope.doExpDetailXLS = function () { return a_myLib.doExpDetailXLS($scope); }
                $scope.doImpMasterXLS = function () { a_myLib.doImpMasterXLS($scope); }
                $scope.doImpDetailXLS = function (a_index) { a_myLib.doImpDetailXLS($scope, a_index); }
                $scope.doPrint = function (a_type, $event) { return a_myLib.doPrint($scope, a_type, $event); }
                $scope.doPrinted = function (a_isOK) { $("#print-alert").addClass('hide'); return a_myLib.doPrinted($scope, a_isOK); }
                $scope.doShowPrintOption = function ($event) { return a_myLib.doShowPrintOption($scope, $event); }
                $scope.clearSortInfo_D = function ($scope, a_grid) { a_myLib.clearSortInfo_D($scope, a_grid); }
                $scope.doQuModal = function (a_sender) { return a_myLib.doQuModal($scope, a_sender, null); }
                $scope.doQuModal_D = function (a_sender) { return a_myLib.doQuModal($scope, a_sender, this.$parent.row.entity); }

                //判斷是否按鍵為顯示
                $scope.isBtnShow = function (a_btnName) { return a_myLib.isBtnShow($scope, a_btnName); }
                //判斷是否欄位為唯讀
                $scope.isReadOnly = function (a_srcField) { return a_myLib.isReadOnly($scope, a_srcField); }
                //scrolled
                $scope.onScrolled = function (a_oldRow) { return a_myLib.onScrolled($scope, a_oldRow); }
                //判斷grid cell是否有error
                $scope.isCellError = function (obj_na, type) { return a_myLib.isCellError(obj_na, type); }
                //判斷grid cell是否有日期error
                $scope.isCellError_Date = function (obj_na) { return a_myLib.isCellError_Date(obj_na); }
                //判斷是否為必須輸入
                $scope.isRequiredClass = function (a_srcField) {
                    if ($scope.isRequired(a_srcField)) return 'required-label';
                    else return '';
                }
                //判斷是否為必須輸入
                $scope.isRequired = function (a_srcField) { return a_myLib.isRequired($scope, a_srcField); }
                $scope.isRequired_D = function (a_gridId, a_Row, a_srcField) { return a_myLib.isRequired_D($scope, a_gridId, a_Row, a_srcField); }
                $scope.isRequired_D2 = function (detail, a_srcField) { return a_myLib.isRequired_D2(detail, a_srcField); }
                $scope.isReadOnly_D = function (a_gridId, a_Row, a_srcField) { return a_myLib.isReadOnly_D($scope, a_gridId, a_Row, a_srcField); }
                $scope.isReadOnly_D2 = function (detail, a_srcField) { return a_myLib.isReadOnly_D2(detail, null, a_srcField); }
                $scope.isReadOnly_D3 = function (detail, a_srcField) { return a_myLib.isReadOnly_D3($scope, detail, a_srcField); }
                $scope.scroll2Row = function (a_grid) { return a_myLib.scroll2Row(a_grid); }
                $scope.clearSortInfo = function () { return a_myLib.clearSortInfo($scope); }
                $scope.gridDblClickHandler = function (a_row, $event) { return a_myLib.gridDblClickHandler($scope, a_row, $event); }
                $scope.doRemoveRow = function ($event) { return a_myLib.doRemoveRow($scope, $event, this); }
                $scope.doRemoveRowBatch = function ($event) { return a_myLib.doRemoveRowBatch($scope, $event, this); }
                $scope.doCopyRow = function ($event) { return a_myLib.doCopyRow($scope, $event, this); }
                $scope.selectByRowId = function (a_DataSrc, a_rowId) { return a_myLib.selectByRowId($scope, a_DataSrc, a_rowId); }
                $scope.setGridUI = function (a_grid, a_isMultiSelect) { return a_myLib.setGridUI(a_grid, a_isMultiSelect); }
                $scope.setGridMasterUI = function () { return a_myLib.setGridMasterUI($scope); }
                $scope.doGetRow = function ($event) { return a_myLib.doGetRow($scope, $event, this); }
                $scope.doGetRow_dblClick = function (a_row) { return a_myLib.doGetRow_dblClick($scope, a_row); }
                $scope.doGetMultiRow = function ($event) { return a_myLib.doGetMultiRow($scope, $event); }
                $scope.doModalClose = function ($event) { return a_myLib.doModalClose($scope, $event); }//1050201新增M檔被Modal開啟時,離開事件
                $scope.onCellSelectChanged = function ($event, a_gridId, a_Row, a_srcField) { return a_myLib.onCellSelectChanged($scope, $event, a_gridId, a_Row, a_srcField); }
                $scope.doUpload = function () { return a_myLib.doUpload($scope); }
                $scope.doMasterUpload = function () { return a_myLib.doMasterUpload($scope); }
                $scope.doDetailUpload = function (a_index) { return a_myLib.doDetailUpload($scope, a_index); }
                $scope.doExpDetailTemplate = function (a_index) { return a_myLib.doExpDetailTemplate($scope, a_index); }
                $scope.scroll2EndRow = function (a_grid, a_isFocus) { return a_myLib.scroll2EndRow(a_grid, a_isFocus); }
                $scope.doClearMaster = function () { a_myLib.doClearMaster($scope); }
                $scope.cell_DateClick = function (a_row, e) {
                    a_row.toggleSelected(e);
                    angular.element(e.target).datepicker().datepicker('show');
                }
                $scope.rebuildMasterGrid = function () { a_myLib.doRebuildMasterGrid($scope); }
                $scope.rebuildDetailGrids = function () { a_myLib.doRebuildDetailGrids($scope); }
                //test onBlur
                $scope.onBlurGridCell = function (a_grid, a_row_Entity, a_col_Name, e) { a_myLib.onBlurGridCell($scope, a_grid, a_row_Entity, a_col_Name, e); }
                $scope.onChangeGridCell = function (a_grid, a_row_Entity, a_col_Name, a_value) { a_myLib.onChangeGridCell($scope, a_grid, a_row_Entity, a_col_Name, a_value); }
                $scope.openManualModal = function () { a_myLib.openManualModal($scope); }
                $scope.doCloseModal = function ($event) { return a_myLib.doCloseModal($scope, $event); }
                //多國語系
                $scope.i18n = function (a_obj, a_TW_NA) { return a_myLib.i18n($scope, a_obj, a_TW_NA); }
                $scope.setI18nGrid = function (a_lang) { return a_myLib.setI18nGrid($scope, a_lang); }

                //判斷畫面是否有被異動
                //ifDirtyAndGo(event,繼續執行function,參數)
                //參數: { title : '詢問訊息'}
                $scope.ifDirtyAndGo = function (e, callback, option) {
                    var l_masterForm = $('form[name=masterForm]');
                    //警告是否存檔
                    if (e != null && l_masterForm.hasClass('ng-dirty')) {

                        var title = ksijsLocalized.angular.ifDirtyAndGoMsg;/*〔資料已修改〕尚未儲存！仍要繼續嗎？*/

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
                };

                $scope.doInitReady = function () { };
                //--以上為function libs -----------------------------------------------------------------------

                //--QuModal -----------------------------------------------------------------------------------
                //判斷是否來自於quModal子查詢--------------------------------------
                //1.非來自於quModal子查詢
                if (isNull(window.parent.scope)) {
                    $scope.isQuModal = false;
                    $scope.isMultiSelect = false;
                }
                //2.來自於quModal子查詢
                else {
                    $scope.mScope = window.parent.scope; //主視窗Scope
                    $scope.mScopeData = $scope.mScope.quModalData; //mScope傳給子查詢的資料
                    $scope.isQuModal = true;//是子查詢
                    $scope.isMultiSelect = $scope.mScope.quModalData.isMultiSelect;//是否複選
                    window.parent.quModalScope($scope);//回傳scope給window.parent
                }
                //--end QuModal-----------------------------------------------------------------------

                //--ng-Grid -----------------------------------------------------------------------
                $scope.filterOptions = {
                    filterText: "",
                    useExternalFilter: true
                };
                $scope.totalServerItems = 0;
                $scope.pagingOptions = {
                    pageSizes: ['30', '50', '100', '150', '300'],
                    pageSize: '150',
                    currentPage: 1
                };
                $scope.sortInfo = { fields: [], columns: [], directions: [] };

                //ngGridEventData
                $scope.watch_ngGridEventData = $scope.$on("ngGridEventData", function (ev, a_gridId) {
                    var l_gridId = $scope.gridMaster.ngGrid.gridId;
                    if (l_gridId != a_gridId) return;
                    //clear selected
                    $scope.gridMaster.selectAll(false);
                    //2015.03.23 Allen 增加單選時,才預設選取第一行
                    if ($scope.isMultiSelect == false) {
                        if ($scope.gridMaster.ngGrid.data.length > 0) {
                            //預設Select第1筆
                            if ($scope.curRowId == 0)
                                $scope.gridMaster.selectRow(0, true);
                            else
                                $scope.selectByRowId($scope.gridMaster.ngGrid.data, $scope.curRowId);
                            //Scroll to selected item
                            $scope.scroll2Row($scope.gridMaster);
                        }
                    }
                });

                //ngPanelGridEventData
                $scope.watch_ngGridEventData = $scope.$on("ngGridEventData", function (ev, a_gridId) {
                    if ($scope.panelGridMaster != null) {
                        var l_gridId = $scope.panelGridMaster.ngGrid.gridId;
                        if (l_gridId != a_gridId) return;
                        //clear selected
                        $scope.panelGridMaster.selectAll(false);
                        if ($scope.panelGridMaster.ngGrid.data.length > 0) {
                            //預設Select第1筆
                            if ($scope.curRowId == 0)
                                $scope.panelGridMaster.selectRow(0, true);
                            else
                                $scope.selectByRowId($scope.panelGridMaster.ngGrid.data, $scope.curRowId);
                            //Scroll to selected item
                            $scope.scroll2Row($scope.panelGridMaster);
                        }
                    }
                });

                //ngGridEventData Details
                $scope.watch_ngGridEventData_D = $scope.$on("ngGridEventData", function (ev, a_gridId) {
                    var l_gridId = $scope.gridMaster.ngGrid.gridId;
                    if (l_gridId == a_gridId) return;
                    //找到gridDetail
                    var l_gridDetail = a_myLib.findGridDetail($scope, a_gridId);
                    if (l_gridDetail == null) return;
                    var l_gridIndex = a_myLib.findGridDetailIndex($scope, a_gridId);
                    //clear selected
                    l_gridDetail.selectAll(false);
                    if (l_gridDetail.ngGrid.data.length > 0) {
                        //預設Select第1筆
                        if ($scope.curRowId_D[l_gridIndex] == 0) {
                            l_gridDetail.selectRow(0, true);
                            //Scroll to selected item
                            $scope.scroll2Row(l_gridDetail);
                            //使不選取（目的為了Focus及捲動）
                            l_gridDetail.selectRow(0, false);
                            //Focus到第一個Cell
                            //a_myLib.setFocusRowFirst(l_gridDetail, 0);
                        }
                        else {
                            a_myLib.selectByRowId_D($scope, l_gridDetail.ngGrid.data, $scope.curRowId_D[l_gridIndex], l_gridDetail);
                            //Scroll to selected item
                            //使不選取（目的為了Focus及捲動）
                            a_myLib.disSelectByRowId_D($scope, l_gridDetail.ngGrid.data, $scope.curRowId_D[l_gridIndex], l_gridDetail);
                            //若是最後一筆，
                            var l_index = indexOfRowId($scope.curRowId_D[l_gridIndex], l_gridDetail.ngGrid.data)
                            var l_indexMap = l_gridDetail.ngGrid.rowMap[l_index];
                            //Scroll to End item
                            if (l_indexMap == l_gridDetail.ngGrid.data.length - 1) {
                                //Focus到最後1個Row的第一個Cell
                                $scope.scroll2EndRow(l_gridDetail, false);
                            }
                            else {
                                //Scroll to selected item
                                $scope.scroll2Row(l_gridDetail);
                            }
                        }

                    }
                });

                //MasterGrid資料載入事件
                $scope.$on("ngGridEventData", function (ev, a_gridId) {
                    //不勾選
                    var l_gridId = $scope.gridMaster.ngGrid.gridId;
                    if (l_gridId != a_gridId) return;
                    unCheckGridAllSelected(l_gridId);
                    //Grid資料載入後事件
                    $scope.$broadcast('ngGridEventDataed', a_gridId);
                });

                //Grid Cell離開事件，同onBlur,  因取newValue有問題，故廢棄
                //因為寫在onBlur事件，故ng-gird大量資料時onBlur取用newValue有問題，建議使用watch
                $scope.$on('ngGridEventEndCellEdit', function (e) {
                    return a_myLib.onNgGridEventEndCellEdit($scope, e);
                });

                //分頁查詢
                $scope.watch_pagingOptions = $scope.$watch('pagingOptions', function (newVal, oldVal) {
                    if (newVal.pageSize !== oldVal.pageSize) {
                        $scope.searchData.pageSize = newVal.pageSize;
                        //一律移到第一頁
                        if ($scope.pagingOptions.currentPage != 1) {
                            $scope.pagingOptions.currentPage = 1;
                        }
                        else $scope.doSearch();
                    } else if (newVal.currentPage !== oldVal.currentPage) {
                        if (isNull($scope.gridMaster.ngGrid.data)) return;
                        $scope.searchData.currentPage = newVal.currentPage;
                        $scope.doSearch();
                        //$scope.getPagedDataAsync($scope.pagingOptions.pageSize, $scope.pagingOptions.currentPage);
                    }
                }, true);

                //排序欄位異動
                $scope.watch_sortInfo = $scope.$watch('sortInfo', function (newVal, oldVal) {
                    if ((newVal !== oldVal) || (newVal !== null)) {
                        $scope.searchData.sortFields = newVal.fields;
                        $scope.searchData.sortDirections = newVal.directions;
                        if (isNull($scope.gridMaster.ngGrid)) return;
                        if (isNull($scope.gridMaster.ngGrid.data)) return;
                        if ($scope.gridMaster.ngGrid.data.length == 0) return;
                        if (newVal.fields.length == 0) return;
                        //一律移到第一頁
                        if ($scope.pagingOptions.currentPage != 1) {
                            $scope.pagingOptions.currentPage = 1;
                        }
                        else $scope.doSearch();
                    }
                }, true);

                $scope.$on("quModalInited", function (e, a_arg) {
                    if ((!isNull($scope.gridMaster)) && (!isNull($scope.gridMaster.ngGrid))) {
                        //不勾選
                        var l_gridId = $scope.gridMaster.ngGrid.gridId;
                        unCheckGridAllSelected(l_gridId);
                    }
                })

                $scope.curRowId = 0;
                $scope.curRowId_D = [];
                $scope.nearRowId = 0;//curRow的鄰近一筆

                $scope.gridMasterData = [];
                //刷新GridData及設定Grid的SelectRow
                $scope.refreshGridData = function (a_rowId) {
                    $scope.gridMasterData = [];
                    angular.forEach($scope.masterData, function (a_row) {
                        $scope.gridMasterData.push(a_row);
                    })
                    $scope.curRowId = a_rowId;
                };
                //$scope.csvOpts = { columnOverrides: { obj: function (o) { return o.a + '|' + o.b; } } };
                $scope.csvOpts = {};
                $scope.gridMaster = {
                    data: 'gridMasterData',
                    rowHeight: 46,
                    dblClickFn: $scope.gridDblClickHandler,
                    // plugins: [ngGridDoubleClick, new ngGridCsvExportPlugin($scope.csvOpts)],
                    plugins: [ngGridDoubleClick],
                    //plugins: [ngGridDoubleClick, new ngGridCsvExportPlugin($scope.csvOpts, $http, $window, $compile, $filter)],
                    selectedItems: $scope.curRow,
                    multiSelect: false,
                    enableColumnResize: true,
                    enableCellSelection: true,
                    enableHighlighting: true,
                    // showFilter: true,
                    // showColumnMenu: true,
                    //columnDefs: [{ field: 'COMM_NO', displayName: '類別代碼' }, { field: 'COMM_NA', displayName: '類別中文' }],
                    enablePaging: true,
                    showFooter: true,
                    enablePinning: true,
                    totalServerItems: 'totalServerItems',
                    pagingOptions: $scope.pagingOptions,
                    //filterOptions: $scope.filterOptions,
                    sortInfo: $scope.sortInfo,
                    useExternalSorting: true,//server site sorting
                    i18n: ksijsLocalized.public.language.toLowerCase(),
                    footerRowHeight: 50,
                    menuTemplate: getMenuTemplate(),
                    checkboxHeaderTemplate: getCheckboxHeaderTemplate(),
                    checkboxCellTemplate: getCheckboxCellTemplate()
                };

                //
                //--以下為panelMasterGrid init--------------------------------------------------------------------------
                //定義明細Grid內容
                $scope.panelMasterGrid = {
                    data: 'gridMasterData',
                    multiSelect: false,
                    enableColumnResize: true,
                    showSelectionCheckbox: false,
                    selectWithCheckboxOnly: false,
                    enablePinning: true,
                    pinSelectionCheckbox: true,
                    i18n: ksijsLocalized.public.language.toLowerCase(),
                    selectedItems: $scope.curRow,
                    enableCellSelection: true,
                    enableHighlighting: true,
                    sortInfo: $scope.sortInfo,
                    useExternalSorting: true,//server site sorting
                    //enableCellEdit:true,
                    columnDefs: []
                };

                //--end panelMasterGrid init--------------------------------------------------------------------------


                //
                //--以下為Detail init--------------------------------------------------------------------------
                //定義明細Grid內容
                $scope.gridDetails = [];
                $scope.detailsSelected = [];
                $scope.sortInfo_D = [];
                //刷新GridData及設定Grid的SelectRow
                $scope.addDetail = function (a_Select, a_Copy, a_Del) {
                    var l_cnt = $scope.gridDetails.length;
                    var l_Arr = [];
                    $scope.detailsSelected.push(l_Arr);
                    $scope.sortInfo_D.push({ fields: [], columns: [], directions: [] });
                    var l_gridDetail = {
                        data: 'detailsData[' + l_cnt.toString() + ']',
                        rowHeight: 46,
                        dataIndex: l_cnt.toString(),
                        multiSelect: nvl(a_Select, true),
                        enableColumnResize: true,
                        showSelectionCheckbox: nvl(a_Select, true),
                        selectWithCheckboxOnly: nvl(a_Select, true),
                        enablePinning: true,
                        pinSelectionCheckbox: true,
                        i18n: ksijsLocalized.public.language.toLowerCase(),
                        selectedItems: $scope.detailsSelected[l_cnt],
                        enableCellSelection: false,
                        enableHighlighting: true,
                        sortInfo: $scope.sortInfo_D[l_cnt],
                        //enableCellEdit:true,
                        columnDefs: [],
                        menuTemplate: getMenuTemplate(),
                        checkboxHeaderTemplate: getCheckboxHeaderTemplate(),
                        checkboxCellTemplate: getCheckboxCellTemplate(),
                        disableColumnVirture: true,//關閉欄位虛擬化
                        //virtualizationThreshold: 100,
                    }
                    if (nvl(a_Copy, true)) {
                        var title = ksijsLocalized.angular.detailGridCopy;/*複*/
                        l_gridDetail.columnDefs.push({ field: "", displayName: title, width: '26px', pinnable: false, pinned: true, sortable: false, resizable: false, groupable: false, cellTemplate: getCellTemplate_CopyRow() })
                    }
                    if (nvl(a_Del, true)) {
                        var title = ksijsLocalized.angular.detailGridDelete;/*刪*/
                        l_gridDetail.columnDefs.push({ field: "", displayName: title, width: '26px', pinnable: false, pinned: true, sortable: false, resizable: false, groupable: false, cellTemplate: getCellTemplate_RemoveRow() })
                    }
                    $scope.gridDetails.push(l_gridDetail);
                    return l_gridDetail;
                    //  $scope.gridDetails[0].columnDefs = [{ field: "", displayName: "刪", width: '24px', cellTemplate: getCellTemplate_RemoveRow() }];
                };
                //--end Detail init--------------------------------------------------------------------------

                //--以下為 $scope.$watch--------------------------------------------------------------------------
                //RebuildGrid，以避免Grid顯示問題
                $scope.$watch('isShowEditPanel', function (a_newValue, a_oldValue) {
                    if (a_newValue == false) {
                        $timeout(
                            //gridMaster RebuildGrid
                            function () {
                                if ($scope.gridMaster.$gridServices)
                                    $scope.gridMaster.$gridServices.DomUtilityService.RebuildGrid($scope.gridMaster.$gridScope, $scope.gridMaster.ngGrid);

                                //Scroll to selected item
                                $scope.scroll2Row($scope.gridMaster);
                            }, 100);
                    }
                    else {
                        $timeout(
                            //gridDetails RebuildGrid
                            function () {
                                for (var i = 0; i < $scope.gridDetails.length; i++) {
                                    if ($scope.gridDetails[i].ngGrid) {
                                        if ($scope.gridDetails[i].$gridServices)
                                            $scope.gridDetails[i].$gridServices.DomUtilityService.RebuildGrid($scope.gridDetails[i].$gridScope, $scope.gridDetails[i].ngGrid);
                                        //datepickerIni();
                                        var l_gridId = $scope.gridDetails[i].ngGrid.gridId;
                                        unCheckGridAllSelected(l_gridId);
                                    }
                                }
                            }, 100);

                    }
                });
                //將spinner 啟動或停止
                $scope.$watch('loading', function (a_newValue, a_oldValue) {
                    if (isEmpty(a_newValue)) return;
                    //active spinner
                    if (a_newValue == true) {
                        //將.loading-image增加spinner
                        var l_objs = document.querySelectorAll('.loading-image');
                        var i;
                        for (i = 0; i < l_objs.length; i++) {
                            var l_obj = angular.element(l_objs[i]);
                            var l_spinner = newSpinner(l_obj);
                            $scope.spinners.push(l_spinner);
                        }
                    }
                    //stop spinner
                    if (a_newValue == false) {
                        var i = 0;
                        for (i = 0; i < $scope.spinners.length; i++) {
                            var l_obj = $scope.spinners[i];
                            l_obj.stop();
                        }
                        $scope.spinners = [];
                    }
                });

                //動態加入離開程式提醒事件
                //$scope.$watch('masterForm.$dirty', function (a_newValue, a_oldValue) {
                //    if ($window._Layout != '_M') {
                //        return;
                //    }
                //    if (a_newValue == false) {
                //        $window.onbeforeunload = null;
                //    }
                //    else {
                //        $window.onbeforeunload = e_OnBeforeUnLoad;
                //    }
                //});
                //--end: ng-Grid ---------------------------------------------

                //--以下為 (document).ready--------------------------------------------------------------------------
                $scope.spinners = [];
                angular.element(document).ready(function () {


                    //--將loading loading-image div 加入 panelGridDetail --------------------------------------
                    var l_loading = angular.element("<div class=\"loading\" ng-show=\"loading\"></div>");
                    var i = 0;
                    for (i = 0; i < 7; i++) {
                        var l_d = document.getElementById('panelGridDetail' + i.toString());
                        if (isNull(l_d)) continue;
                        var l_d0 = angular.element(l_d);
                        l_d0.css('position', 'relative');
                        if (!isNull(l_d0)) {
                            l_d0.append(l_loading);
                            // loading_image
                            var l_loading_image = angular.element("<div class=\"loading-image\" ng-show=\"loading\" ></div>");
                            //將spinner加入loading-image
                            var l_spinner = newSpinner(l_loading_image);
                            $scope.spinners.push(l_spinner);
                            l_d0.append(l_loading_image);
                            $compile(l_loading)($scope);
                            $compile(l_loading_image)($scope);
                        }
                    }

                    if ($window._Layout != '_M') {
                        if ($('#tabMaster').length > 0) {
                            $('#tabMaster a:first').tab('show');
                        }
                    }
                });

                //多國語系-取得多語系設定檔
                //--i18n --------------------------------------------------------------------
                $scope.$on("inited", function () {
                    $scope.master.searchData.i18n = getLang(); //searchData參數i18n
                    $scope.searchData_old.i18n = getLang(); //searchData參數i18n
                    if (!$scope.master.isI18n) return;
                    var l_delta = newDeltaQuOther();
                    l_delta.name = "DICDATA";     //指定那一個查詢
                    l_delta.oldRow.LANG = getLang(); //查詢參數GOO_NO的值
                    l_delta.oldRow.PROG_NO = $scope.progNo; //查詢參數PROG_NO的值
                    l_delta.oldRow.PROG_ID = nvl($window._Prog_Id, '0'); //查詢參數PROG_ID的值
                    $scope.doQuOtherByUrl('apiIndex', l_delta).then(function (a_result) {
                        // success
                        $scope.dicDATA = a_result.DICDATA;
                        console.log('dicDATA=' + parseInt($scope.dicDATA.length));
                        var l_lang = getLang();
                        //console.log(l_lang);
                        $scope.setI18nGrid(l_lang);
                    });
                });


                //--initing -----------------------------------------------------------------
                $scope.$broadcast('initing', null);

                //--以下放initing之後 ---------------------------------------------------------

                /*設定ResizeOption
                可在$scope.resizeOption設定參數
                enable : true 啟用自動大小
                paddingBottomPx : 底部留白高度 
                範例:
                $scope.resizeOption = {
                    enable:false,
                    paddingBottomPx:300
                }*/
                $scope._defaultResizeOption = {
                    enable: true,
                    paddingBottomPx: 150
                };

                if (window._Layout == "_MS") {
                    /*預設 _MS 版型不啟用自動大小*/
                    $scope._defaultResizeOption.enable = false;
                    /* 單點查詢 */
                    $scope.gridMaster.beforeSelectionChange = function (row, e) {
                        if (typeof e == 'boolean') {
                            return true;
                        }
                        if (row && row.entity) {
                            var a_row = row.entity;
                            $scope.ifDirtyAndGo(e, function () {
                                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }

                                if (nvl($window._Layout, 'M') == '_Q') return;
                                if ($scope.gridMaster.ngGrid.data.length <= 0) return;
                                $scope.doEdit(a_row);

                                var l_row = $scope.editRow;
                                var l_rowId = l_row["ROWSEQ"];
                                var l_index = indexOfRowId(l_rowId, $scope.masterData);

                                $scope.gridMaster.selectItem(l_index, true);
                                if ($scope.panelGridMaster != null) {
                                    $scope.panelGridMaster.selectItem(l_index, true);
                                }

                                if (!$scope.$$phase) {
                                    $scope.$apply();
                                }
                            });
                        }
                        return false;
                    }
                }

                //--放在inited最後面----------------------------------------------------------------------------------------
                //--初始化資料initializing ----取得程式初始設定，放入Master物件(傳入參數)//Resource.action([parameters], [success], [error])
                //--執行../api/apiM/init
                ksiServer.init({ controller: $scope.progApi },
                    //success
                    function (a_data) {
                        $scope.master = a_data;
                        if ($scope.master != null) {
                            $scope.master.notNullField_Scrolled = [];
                            $scope.master.noEditField_Scrolled = [];
                            $scope.master.allReadOnly = false;
                            $scope.master.noDelete = false;
                        }
                        if (a_data.details != null)
                            $scope.details = a_data.details;
                        $scope.totalServerItems = $scope.master.totalCount;
                        $scope.masterData = $scope.master.masterData;
                        angular.copy($scope.masterData, $scope.masterData_old);
                        $scope.master.searchData.prog_No = nvl($window._Prog_No, '');
                        $scope.master.searchData.prog_Id = nvl($window._Prog_Id, '');
                        $scope.searchData = $scope.master.searchData;
                        angular.copy($scope.searchData, $scope.searchData_old);
                        $scope.opData = $scope.master.opData;
                        //多國語系
                        $scope.dicData = $scope.master.dicData;
                        $scope.refreshGridData(0);
                        $scope.loading = false;

                        //不分頁程式
                        if (!$scope.master.isPaging) {
                            $scope.gridMaster.$gridScope.enablePaging = false;
                            $scope.gridMaster.ngGrid.config.useExternalSorting = false;
                            $scope.watch_sortInfo(); //清除watch
                            $scope.watch_pagingOptions(); //清除watch
                        }
                        $scope.$broadcast('inited', null);
                        if ($scope.isQuModal) {
                            $scope.watch_ngGridEventData(); //清除watch
                            $scope.$broadcast('quModalInited', $scope.mScopeData);
                        }

                        //自動高度gridMaster
                        var resizeGridMasterTimer;
                        $scope.resizeGridMaster = function () {
                            var paddingBottom = $scope.resizeOption && $scope.resizeOption.paddingBottomPx ? $scope.resizeOption.paddingBottomPx : $scope._defaultResizeOption.paddingBottomPx;
                            var height = $(window).height() - paddingBottom;
                            $(".gridMasterStyle").css("height", height + "px");
                            if ($scope.gridMaster.$gridServices)
                                $scope.gridMaster.$gridServices.DomUtilityService.RebuildGrid($scope.gridMaster.$gridScope, $scope.gridMaster.ngGrid);
                        }
                        var enable = $scope.resizeOption && $scope.resizeOption.enable ? $scope.resizeOption.enable : $scope._defaultResizeOption.enable;
                        if ($(".gridMasterStyle").length > 0 && enable) {
                            $scope.resizeGridMaster();
                            $(window).resize(function () {
                                clearTimeout(resizeGridMasterTimer);
                                if ($scope.isShowEditPanel == false) {
                                    resizeGridMasterTimer = setTimeout($scope.resizeGridMaster, 100);
                                }
                            });
                        }

                        $scope.doInitReady();
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        var msg = ksijsLocalized.angular.serverInitErrorMsg;/*載入程式初始設定時發生錯誤!*/
                        $scope.error = msg + '\n' + a_err.data;

                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                        }
                    }
                );
            },//-- end init
            //--查詢doSearch ----查詢事件 Resource.action([parameters], postData, [success], [error])
            onBtnSearchClick: function ($scope) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }
                //執行查詢前事件 searching ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;

                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function (data) {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, "", "warning").catch(swal.noop);
                        return;
                    }
                    $scope.clearSortInfo();
                    $scope.gridMaster.ngGrid.rowMap = [];
                    if ($scope.master.isPaging) {
                        //一律移到第一頁
                        if ($scope.pagingOptions.currentPage != 1) {
                            $scope.pagingOptions.currentPage = 1; //會觸發$scope.doSearch();
                        }
                        else $scope.doSearch();
                    }
                    else {
                        $scope.doSearch();
                    }
                });

                $scope.$broadcast('searching', l_arg);

                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            //--查詢doSearch ----查詢事件 Resource.action([parameters], postData, [success], [error])
            doSearch: function ($scope) {
                $('#searchModal').modal('hide');
                $scope.loading = true;
                $scope.masterData_old = [];
                $scope.searchData.pageSize = $scope.pagingOptions.pageSize;
                ksiServer.search({ controller: $scope.progApi }, $scope.master.searchData,
                    //success
                    function (a_data) {
                        //設定form為未修改
                        if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                        //clear selected
                        if ($scope.gridMaster != null) {
                            $scope.gridMaster.selectAll(false);
                        }
                        $scope.totalServerItems = a_data.totalCount;
                        $scope.masterData = a_data.masterData;
                        angular.copy($scope.masterData, $scope.masterData_old);
                        $scope.refreshGridData(0);
                        $scope.loading = false;
                        $scope.setStatus(ksiEnum.status.browse);
                        $scope.$broadcast('searched', null);

                        if (window._Layout == "_MS") {
                            if ($scope.curRowId == 0 && $scope.totalServerItems > 0) {
                                $scope.doEdit($scope.masterData[0]);
                            }
                        }
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        var msg = ksijsLocalized.angular.doSearchErrorMsg;/*查詢資料時發生錯誤！*/
                        $scope.error = msg + '\n' + a_err.data;

                        var l_arg = new Object();
                        l_arg.error = a_err;
                        l_arg.msg = $scope.error;
                        l_arg.isShowMessage = true;
                        $scope.$broadcast('searched_error', l_arg);

                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, "", "error").catch(swal.noop);
                        }
                    }
                );
            },
            doSave: function ($scope) {
                var l_masterForm = $('form[name=masterForm]');
                //請輸入必填欄位！
                if (l_masterForm.hasClass('ng-invalid-required')) {
                    var l_requiredObj = $scope.masterForm.$error.required[0].$name;
                    var title = $("label[for='" + l_requiredObj + "']").text().trim(); //若欄位有label取標題
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    if (title) {
                        swal(msg + '[' + title + ']', "", "warning").catch(swal.noop);
                    } else {
                        swal(msg, "", "warning").catch(swal.noop);
                    }

                    setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    return;
                }
                if (l_masterForm.hasClass('ng-invalid-date')) {
                    var msg = ksijsLocalized.angular.dateFieldErrorMsg;/*紅色欄位日期錯誤，請修正！*/
                    swal(msg, "", "warning").catch(swal.noop);
                    var l_requiredObj = $scope.masterForm.$error.date[0].$name;
                    setTimeout(function () {
                        setFocusByName(l_requiredObj);
                    }, 10);
                    return;
                }
                if (l_masterForm.hasClass('ng-invalid')) {
                    var msg = ksijsLocalized.angular.fieldErrorMsg;/*紅色欄位錯誤，請修正！*/
                    swal(msg, "", "warning").catch(swal.noop);
                    return;
                }
                //--------------------------------------------------------
                //新增儲存 doSave - insert -------------------------------
                //--------------------------------------------------------
                if ($scope.status == ksiEnum.status.insert) {
                    //產生異動資料 delta ---------------
                    var l_delta = newDeltaMD();
                    l_delta.searchData = $scope.searchData;
                    //單檔
                    $scope.masterDelta.oldRow = null;
                    $scope.masterDelta.newRow = $scope.editRow;
                    l_delta.masterRow = $scope.masterDelta;
                    //明細檔
                    if ($scope.details.length > 0) {
                        for (var i = 0; i < $scope.details.length; i++) {
                            var l_deltaDetail = new newDeltaDetail();
                            l_deltaDetail.id = i.toString();
                            for (var j = 0; j < $scope.detailsData[i].length; j++) {
                                var l_deltaRow = newDeltaRow();
                                l_deltaRow.newRow = $scope.detailsData[i][j];
                                l_deltaDetail.rows.push(l_deltaRow);
                            }
                            l_delta.details.push(l_deltaDetail);
                        }
                    }
                    //執行存檔前事件 posting ---------------
                    var l_arg = new Object();
                    l_arg.status = ksiEnum.status.insert;
                    l_arg.oldRow = l_delta.masterRow.oldRow;
                    l_arg.newRow = l_delta.masterRow.newRow;
                    l_arg.message = '';
                    l_arg.cancel = false;
                    if ($scope.details.length > 0)
                        l_arg.details = l_delta.details;

                    /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function () {

                        if (l_arg.cancel) {
                            if (l_arg.message)
                                swal(l_arg.message, "", "warning").catch(swal.noop);
                            return;
                        }
                        //開始 insert 到server ---------------
                        $scope.loading = true;
                        //傳輸到server
                        ksiServer.insert({ controller: $scope.progApi }, l_delta,
                            //success
                            function (a_data) {
                                $scope.loading = false;
                                //設定form為未修改
                                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                                setNewRowId(a_data.curRow, $scope.masterData);
                                $scope.editRow = copyRow(a_data.curRow); //回傳異動後Row置換editRow
                                $scope.masterData.unshift(a_data.curRow);
                                $scope.refreshGridData(0);
                                $scope.doEdit(a_data.curRow);
                                //執行存檔後事件
                                var l_arg = new Object();
                                if (!a_data.message) {
                                    /*存檔成功！*/
                                    l_arg.msg = ksijsLocalized.angular.doSaveSuccessMsg;
                                } else {
                                    /*存檔成功！*/
                                    l_arg.msg = ksijsLocalized.angular.doSaveSuccessMsg + "\\n" + a_data.message;
                                }

                                l_arg.status = ksiEnum.status.insert;
                                l_arg.newRow = a_data.curRow;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('posted', l_arg);
                                if (l_arg.isShowMessage)
                                    swal(l_arg.msg, '', 'success').catch(swal.noop);
                            },
                            //error
                            function (a_err) {
                                $scope.loading = false;
                                var l_msg = '';
                                /*主鍵值*/
                                if (a_err.data.indexOf(ksijsLocalized.angular.doSavePrimaryKey) == -1) {
                                    l_msg = ksijsLocalized.angular.doSaveInsertErrorMsg + '\n';/*新增資料時發生錯誤！*/
                                }
                                l_msg = l_msg + a_err.data;
                                //$scope.error = '新增資料時發生錯誤! ' + '\n' + a_err.data;
                                $scope.error = l_msg;

                                //執行存檔後發生錯誤事件
                                var l_arg = new Object();
                                l_arg.status = ksiEnum.status.insert;
                                l_arg.error = a_err;
                                l_arg.oldRow = l_delta.masterRow.oldRow;
                                l_arg.newRow = l_delta.masterRow.newRow;
                                l_arg.msg = $scope.error;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('posted_error', l_arg);

                                if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);

                            });
                    });

                    $scope.$broadcast('posting', l_arg);

                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }

                }
                //--------------------------------------------------------
                //修改儲存 doSave - edit -----------------------------
                //--------------------------------------------------------
                else if ($scope.status == ksiEnum.status.edit) {
                    //產生異動資料 delta ---------------
                    var l_delta = newDeltaMD();
                    l_delta.prog_No = $scope.progNo;
                    l_delta.searchData = $scope.searchData;
                    //主檔
                    $scope.masterDelta.newRow = $scope.editRow;
                    l_delta.masterRow = $scope.masterDelta;
                    //明細檔
                    if ($scope.details.length > 0) {
                        for (var i = 0; i < $scope.details.length; i++) {
                            var l_deltaDetail = new newDeltaDetail();
                            l_deltaDetail.id = i.toString();
                            //產生新增、修改之資料
                            for (var j = 0; j < $scope.detailsData[i].length; j++) {
                                var l_row = $scope.detailsData[i][j];
                                //新增之明細
                                if (isEmpty(l_row['ROWSEQ_O'])) {
                                    var l_deltaRow = newDeltaRow();
                                    l_deltaRow.newRow = $scope.detailsData[i][j];
                                    l_deltaDetail.rows.push(l_deltaRow);
                                }
                                //修改之明細
                                else {
                                    var l_deltaRow = newDeltaRow();
                                    l_deltaRow.newRow = $scope.detailsData[i][j];
                                    l_deltaRow.oldRow = getRowByField('ROWSEQ_O', l_row['ROWSEQ_O'], $scope.detailsData_old[i]);
                                    l_deltaDetail.rows.push(l_deltaRow);
                                }
                            }
                            //產生刪除之資料
                            for (var j = 0; j < $scope.detailsData_old[i].length; j++) {
                                var l_row = $scope.detailsData_old[i][j];
                                if (getRowByField('ROWSEQ_O', l_row['ROWSEQ_O'], $scope.detailsData[i]) == null) {
                                    var l_deltaRow = newDeltaRow();
                                    l_deltaRow.newRow = null;
                                    l_deltaRow.oldRow = $scope.detailsData_old[i][j];
                                    l_deltaDetail.rows.push(l_deltaRow);
                                }
                            }
                            l_delta.details.push(l_deltaDetail);
                        }
                    }
                    //執行存檔前事件 posting ---------------
                    var l_arg = new Object();
                    l_arg.status = ksiEnum.status.edit;
                    l_arg.oldRow = l_delta.masterRow.oldRow;
                    l_arg.newRow = l_delta.masterRow.newRow;
                    l_arg.message = '';
                    l_arg.cancel = false;
                    if ($scope.details.length > 0)
                        l_arg.details = l_delta.details;

                    /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function (data) {

                        if (l_arg.cancel) {
                            if (l_arg.message)
                                swal(l_arg.message, '', 'warning').catch(swal.noop);
                            return;
                        }
                        //開始 edit 到server ---------------
                        $scope.loading = true;
                        //傳輸到server
                        ksiServer.edit({ controller: $scope.progApi }, l_delta,
                            //success
                            function (a_data) {
                                $scope.loading = false;
                                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                                $scope.editRow = copyRow(a_data.curRow); //回傳異動後Row置換editRow
                                var l_pos = indexOfRow($scope.masterDelta.oldRow, $scope.masterData);
                                $scope.masterData[l_pos] = a_data.curRow; //取代oldRow那一筆
                                $scope.masterDelta.oldRow = copyRow(a_data.curRow);//取代oldRow那一筆
                                $scope.refreshGridData(a_data.curRow["ROWSEQ"]);
                                //多檔，明細的處理
                                if ($scope.details.length > 0) {
                                    $scope.doRefreshDetail(a_data.curRow);
                                }
                                //執行存檔後事件
                                var l_arg = new Object();
                                if (!a_data.message) {
                                    /*存檔成功！*/
                                    l_arg.msg = ksijsLocalized.angular.doSaveSuccessMsg;
                                } else {
                                    /*存檔成功！*/
                                    l_arg.msg = ksijsLocalized.angular.doSaveSuccessMsg + "\\n" + a_data.message;
                                }
                                l_arg.status = ksiEnum.status.edit;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('posted', l_arg);
                                if (l_arg.isShowMessage) swal(l_arg.msg, '', 'success').catch(swal.noop);
                                //$window.alert("存檔成功！");
                                //執行捲動事件 scrolled ----------------
                                $scope.onScrolled($scope.editRow);
                            },
                            //error
                            function (a_err) {
                                $scope.loading = false;
                                //$scope.error = '修改資料時發生錯誤! ' + '\n' + a_err.data;
                                /*修改資料時發生錯誤！*/
                                $scope.error = ksijsLocalized.angular.doSaveEditErrorMsg + '\n' + a_err.data;

                                //執行存檔後發生錯誤事件
                                var l_arg = new Object();
                                l_arg.status = ksiEnum.status.edit;
                                l_arg.error = a_err;
                                l_arg.oldRow = l_delta.masterRow.oldRow;
                                l_arg.newRow = l_delta.masterRow.newRow;
                                l_arg.msg = $scope.error;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('posted_error', l_arg);

                                if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                            });

                    });

                    $scope.$broadcast('posting', l_arg);

                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }

                }
            },
            //--主檔批次儲存
            doBatchSave: function ($scope) {
                //--------------------------------------------------------
                //批次儲存 doBatchSave - insert or edit or delete --------
                //--------------------------------------------------------
                var l_masterForm = $('form[name=masterForm]');
                //請輸入必填欄位！
                if (l_masterForm.hasClass('ng-invalid-required')) {
                    var l_requiredObj = $scope.masterForm.$error.required[0].$name;
                    var title = $("label[for='" + l_requiredObj + "']").text().trim(); //若欄位有label取標題
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    if (title) {
                        swal(msg + '[' + title + ']', "", "warning").catch(swal.noop);
                    } else {
                        swal(msg, "", "warning").catch(swal.noop);
                    }

                    setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    return;
                }
                if (l_masterForm.hasClass('ng-invalid-date')) {
                    var msg = ksijsLocalized.angular.dateFieldErrorMsg;/*紅色欄位日期錯誤，請修正！*/
                    swal(msg, "", "warning").catch(swal.noop);
                    var l_requiredObj = $scope.masterForm.$error.date[0].$name;
                    setTimeout(function () {
                        setFocusByName(l_requiredObj);
                    }, 10);
                    return;
                }
                if (l_masterForm.hasClass('ng-invalid')) {
                    var msg = ksijsLocalized.angular.fieldErrorMsg;/*紅色欄位錯誤，請修正！*/
                    swal(msg, "", "warning").catch(swal.noop);
                    return;
                }

                if ($scope.status == ksiEnum.status.browse) {
                    //產生主檔異動資料 delta ---------------
                    var l_delta = newDeltaMD();
                    l_delta.searchData = $scope.searchData;
                    //產生新增、修改之資料
                    for (var j = 0; j < $scope.masterData.length; j++) {
                        var l_row = $scope.masterData[j];
                        //新增之明細
                        if (isEmpty(l_row['ROWSEQ_O'])) {
                            var l_deltaRow = newDeltaRow();
                            l_deltaRow.newRow = $scope.masterData[j];
                            l_deltaRow.oldRow = null;
                            l_delta.masterRows.push(l_deltaRow);
                        }
                        //修改之明細
                        else {
                            var l_deltaRow = newDeltaRow();
                            l_deltaRow.newRow = $scope.masterData[j];
                            l_deltaRow.oldRow = getRowByField('ROWSEQ_O', l_row['ROWSEQ_O'], $scope.masterData_old);
                            l_delta.masterRows.push(l_deltaRow);
                        }
                    }
                    //產生刪除之資料
                    for (var j = 0; j < $scope.masterData_old.length; j++) {
                        var l_row = $scope.masterData_old[j];
                        if (getRowByField('ROWSEQ_O', l_row['ROWSEQ_O'], $scope.masterData) == null) {
                            var l_deltaRow = newDeltaRow();
                            l_deltaRow.newRow = null;
                            l_deltaRow.oldRow = $scope.masterData_old[j];
                            l_delta.masterRows.push(l_deltaRow);
                        }
                    }

                    //執行存檔前事件 posting ---------------
                    var l_arg = new Object();
                    l_arg.status = ksiEnum.status.edit;
                    l_arg.oldRow = null;
                    l_delta.masterRow.newRow = new Object();
                    l_arg.newRow = l_delta.masterRow.newRow;
                    l_arg.rows = l_delta.masterRows;
                    l_arg.message = '';
                    l_arg.cancel = false;


                    /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function (data) {
                        if (l_arg.cancel) {
                            if (l_arg.message)
                                swal(l_arg.message, '', 'warning').catch(swal.noop);
                            return;
                        }
                        //開始 Batch Save 到server ---------------
                        $scope.loading = true;
                        ksiServer.batchSave({ controller: $scope.progApi }, l_delta,
                            //success
                            function (a_data) {
                                $scope.loading = false;
                                angular.copy($scope.masterData, $scope.masterData_old);
                                $scope.setStatus(ksiEnum.status.browse);
                                //設定form為未修改
                                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                                //執行存檔後事件
                                var l_arg = new Object();
                                l_arg.isShowMessage = true;
                                l_arg.isReSearch = true;
                                $scope.$broadcast('posted', l_arg);
                                if (l_arg.isShowMessage) {
                                    /*存檔成功！*/
                                    swal(ksijsLocalized.angular.doSaveSuccessMsg, '', 'success').then(function () {
                                        //自動查詢
                                        if (l_arg.isReSearch)
                                            $scope.onBtnSearchClick();
                                    }, function () { });
                                }
                            },
                            //error
                            function (a_err) {
                                $scope.loading = false;
                                /*〔批次儲存〕資料時發生錯誤！*/
                                $scope.error = ksijsLocalized.angular.doBatchSaveErrorMsg + '\n' + a_err.data;

                                //執行存檔後發生錯誤事件
                                var l_arg = new Object();
                                l_arg.status = ksiEnum.status.insert;
                                l_arg.error = a_err;
                                l_arg.oldRow = l_delta.masterRow.oldRow;
                                l_arg.newRow = l_delta.masterRow.newRow;
                                l_arg.msg = $scope.error;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('posted_error', l_arg);

                                if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);

                            });
                    });

                    $scope.$broadcast('posting', l_arg);

                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }

                }
            },
            //--刪除doDelete ----刪除事件 Resource.action([parameters], postData, [success], [error])
            doDelete: function ($scope) {
                if ($scope.gridMasterData.length < 1) {
                    /*無資料可供刪除！*/
                    swal(ksijsLocalized.angular.doDeleteNoDataMsg, '', 'info').catch(swal.noop);
                    return;
                }
                //產生異動資料 delta ---------------
                var l_delta = newDeltaMD();
                l_delta.searchData = $scope.searchData;
                //主檔
                $scope.masterDelta.oldRow = $scope.curRow[0];
                $scope.masterDelta.newRow = null;
                l_delta.masterRow = $scope.masterDelta;
                //明細檔
                if ($scope.details.length > 0) {
                    //在GridMaster界面刪除資料(無Detail資料)
                    if (!$scope.isShowEditPanel) {
                        l_delta.type = "DEL_D_ALL";
                    }
                    //在Edit Panel界面刪除資料(無Detail資料)
                    else {
                        for (var i = 0; i < $scope.details.length; i++) {
                            var l_deltaDetail = new newDeltaDetail();
                            l_deltaDetail.id = i.toString();
                            for (var j = 0; j < $scope.detailsData_old[i].length; j++) {
                                var l_deltaRow = newDeltaRow();
                                l_deltaRow.oldRow = $scope.detailsData_old[i][j];
                                l_deltaDetail.rows.push(l_deltaRow);
                            }
                            l_delta.details.push(l_deltaDetail);
                        }
                    }
                }
                //執行刪除前事件 deleting
                var l_arg = new Object();
                l_arg.oldRow = l_delta.masterRow.oldRow;
                l_arg.newRow = l_delta.masterRow.newRow;
                l_arg.alertMessage = ksijsLocalized.angular.doRemoveRowMsg;
                l_arg.message = '';
                l_arg.cancel = false;
                if ($scope.details.length > 0)
                    l_arg.details = l_delta.details;

                /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function (data) {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }

                    swal({
                        /*確定刪除多筆資料！*/
                        title: l_arg.alertMessage,
                        text: "",
                        type: 'warning',
                        showCancelButton: true
                    }).then(function () {
                        //找到上一筆資料的RowId
                        $scope.nearRowId = getNearRowIdWithMap($scope.curRow[0], $scope.gridMasterData, $scope.gridMaster.ngGrid.rowMap);
                        $scope.curRowId = $scope.curRow[0]["ROWSEQ"];
                        //若是第1筆
                        if ($scope.nearRowId == $scope.curRowId) $scope.nearRowId = 0;
                        //開始 刪除 到server ---------------
                        $scope.loading = true;
                        //傳輸到server
                        ksiServer.delete({ controller: $scope.progApi }, l_delta,
                            //success
                            function (a_data) {
                                $scope.loading = false;

                                var l_arg = new Object();
                                l_arg.msg = ksijsLocalized.angular.doDeletedMsg;/*資料已刪除！*/
                                l_arg.status = ksiEnum.status.delete;
                                l_arg.oldRow = a_data.curRow;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('deleted', l_arg);

                                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                                var l_pos = indexOfRow($scope.masterDelta.oldRow, $scope.gridMasterData);
                                //目前在編輯
                                if ($scope.isShowEditPanel) {
                                    //找到刪除資料在Grid內的上一筆row
                                    var l_nearRow = getNearRowWithMap($scope.masterDelta.oldRow, $scope.gridMasterData, $scope.gridMaster.ngGrid.rowMap);
                                    if (l_nearRow == null) {
                                        $scope.doInsert();
                                    }
                                    else $scope.doEdit(l_nearRow);
                                }
                                $scope.masterData.splice(l_pos, 1); //實際刪除
                                $scope.refreshGridData($scope.nearRowId);//focus到刪除資料的上一筆

                                if (l_arg.isShowMessage)
                                    swal(l_arg.msg, '', 'success').catch(swal.noop);
                            },
                            //error
                            function (a_err) {
                                $scope.loading = false;
                                /*刪除資料時發生錯誤！*/
                                $scope.error = ksijsLocalized.angular.doDeleteErrorMsg + '\n' + a_err.data;

                                if (typeof a_err.data != 'undefined') {
                                    if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                                }
                            });

                        if (!$scope.$$phase) {
                            $scope.$apply();
                        }
                    }, function () { })


                });

                $scope.$broadcast('deleting', l_arg);

                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }

            },
            //--清空明細資料doClearDetail
            doClearDetail: function ($scope) {
                $scope.detailsData = [];
                $scope.detailsData_old = [];
                $scope.curRowId_D = [];
                for (var i = 0; i < $scope.details.length; i++) {
                    $scope.detailsData.push([]);
                    $scope.curRowId_D.push(0);
                }
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].ngGrid) {
                        $scope.gridDetails[i].selectAll(false);
                        //datepickerIni();
                        var l_gridId = $scope.gridDetails[i].ngGrid.gridId;
                        unCheckGridAllSelected(l_gridId);
                    }
                }
            },
            //--清空明細資料 doClearMaster
            doClearMaster: function ($scope) {
                $scope.masterData = [];
                $scope.masterData_old = [];
                $scope.refreshGridData(0);
                $scope.gridMaster.selectAll(false);
                var l_gridId = $scope.gridMaster.ngGrid.gridId;
                unCheckGridAllSelected(l_gridId);
            },
            //--刷新MasterGird畫面--
            doRebuildMasterGrid: function ($scope) {
                $timeout(
                    //gridMaster RebuildGrid
                    function () {
                        if ($scope.gridMaster.$gridServices)
                            $scope.gridMaster.$gridServices.DomUtilityService.RebuildGrid($scope.gridMaster.$gridScope, $scope.gridMaster.ngGrid);

                        //Scroll to selected item
                        $scope.scroll2Row($scope.gridMaster);
                    }, 100);
            },
            //--刷新所有DetailGrid畫面--
            doRebuildDetailGrids: function ($scope) {
                $timeout(
                    //gridDetails RebuildGrid
                    function () {
                        for (var i = 0; i < $scope.gridDetails.length; i++) {
                            if ($scope.gridDetails[i].ngGrid) {
                                if ($scope.gridDetails[i].$gridServices)
                                    $scope.gridDetails[i].$gridServices.DomUtilityService.RebuildGrid($scope.gridDetails[i].$gridScope, $scope.gridDetails[i].ngGrid);
                                //datepickerIni();
                                var l_gridId = $scope.gridDetails[i].ngGrid.gridId;
                                unCheckGridAllSelected(l_gridId);
                            }
                        }
                    }, 100);
            },
            //--刷新明細資料doRefreshDetail ---- Resource.action([parameters], postData, [success], [error])
            doRefreshDetail: function ($scope, a_oldRow) {

                //clearSortInfo, clear rowMap
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].ngGrid) {
                        this.clearSortInfo_D($scope, $scope.gridDetails[i]);
                        $scope.gridDetails[i].ngGrid.rowMap = [];
                    }
                }
                //若是新增，則清空Detail
                if (a_oldRow == null) {
                    this.doClearDetail($scope);
                    $scope.$broadcast('doRefreshDetailed', null);
                    return;
                }
                //若是編輯 -------------------------------
                if ($scope.gridMasterData.length < 1) {
                    $scope.$broadcast('doRefreshDetailed', null);
                    return;
                }
                //產生異動資料Delta
                //產生異動資料 delta ---------------
                var l_delta = newDeltaMD();
                l_delta.searchData = $scope.searchData;
                //單檔
                $scope.masterDelta.oldRow = a_oldRow;
                $scope.masterDelta.newRow = null;
                l_delta.masterRow = $scope.masterDelta;
                //開始從Server取得Details資料
                $scope.loading = true;
                ksiServer.detail({ controller: $scope.progApi }, l_delta,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        //放入DetailsData Array
                        $scope.detailsData = [];
                        $scope.detailsData_old = [];
                        $scope.curRowId_D = [];
                        for (var i = 0; i < $scope.details.length; i++) {
                            $scope.detailsData.push(a_data[i.toString()]);
                            $scope.curRowId_D.push(0);
                        }
                        angular.copy($scope.detailsData, $scope.detailsData_old);
                        //Grid資料載入後事件
                        $scope.$broadcast('doRefreshDetailed', l_delta.masterRow);
                        var l_arg = new Object();
                        l_arg.status = $scope.status;
                        for (var i = 0; i < $scope.details.length; i++) {
                            l_arg.index = i;
                            $scope.$broadcast('doSumDetail', l_arg);
                        }
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        /*載入明細資料時發生錯誤！*/
                        $scope.error = ksijsLocalized.angular.doRefreshDetailErrorMsg + '\n' + a_err.data;
                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                        }
                    }
                );
            },
            //--刷新下拉資料doRefreshDetail ---- Resource.action([parameters], postData, [success], [error])
            //傳入字串陣列，例: $scope.doRefreshOpData(["COMSYS_ID", "BUYER"]);
            doRefreshOpData: function ($scope, a_opNames, a_target) {
                if (isEmpty(a_opNames)) {
                    return;
                }
                $scope.loading = true;
                //開始從Server刷新下拉資料
                ksiServer.refreshOpData({ controller: $scope.progApi }, a_opNames,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        var l_newOpData = a_data;
                        //刷新下拉資料
                        for (var l_key in $scope.opData) {
                            for (var l_key2 in l_newOpData) {
                                if (l_key.toUpperCase() == l_key2.toUpperCase())
                                    $scope.opData[l_key] = l_newOpData[l_key2];
                            }
                        }
                        $scope.$broadcast('doRefreshOpDataed', l_newOpData);
                        //$scope.opData = a_data.opData;
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        /*刷新下拉資料時發生錯誤！*/
                        $scope.error = ksijsLocalized.angular.doRefreshOpDataErrorMsg  + '\n' + a_err.data;
                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                        }
                    }
                );
            },
            //--QuOther ---- Resource.action([parameters], postData, [success], [error])
            doQuOther: function ($q, $scope, a_deltaQuOther, isLoading) {
                if (isEmpty(a_deltaQuOther)) {
                    return;
                }
                if (isLoading) $scope.loading = true;
                var l_defer = $q.defer();
                //開始從Server QuOther資料
                ksiServer.quOther({ controller: $scope.progApi }, a_deltaQuOther,
                    //success
                    function (a_data) {
                        if (isLoading) $scope.loading = false;
                        //資料
                        l_defer.resolve(a_data);
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        /*查詢資料時發生錯誤！*/
                        $scope.error = ksijsLocalized.angular.doSearchErrorMsg  + '\n' + a_err.data;
                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage && a_deltaQuOther.isShowMessage != false) swal($scope.error, '', 'error').catch(swal.noop);
                        }
                        l_defer.reject($scope.error);
                    }
                );
                return l_defer.promise;
            },
            doQuOtherByUrl: function ($q, $scope, a_url, a_deltaQuOther) {
                if (isEmpty(a_deltaQuOther)) {
                    return;
                }
                $scope.loading = true;
                var l_defer = $q.defer();
                //開始從Server QuOther資料
                ksiServer.quOther({ controller: a_url }, a_deltaQuOther,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        //資料
                        l_defer.resolve(a_data);
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        /*查詢資料時發生錯誤！*/
                        $scope.error = ksijsLocalized.angular.doSearchErrorMsg + '\n' + a_err.data;
                        swal($scope.error, '', 'error').catch(swal.noop);
                        l_defer.reject($scope.error);
                    }
                );
                return l_defer.promise;
            },
            //--QuUpdate ---- Resource.action([parameters], postData, [success], [error])
            doQuUpdate: function ($q, $scope, a_deltaQuOther) {
                if (isEmpty(a_deltaQuOther)) {
                    return;
                }
                $scope.loading = true;
                var l_defer = $q.defer();
                //開始從Server QuUpdate資料
                ksiServer.quUpdate({ controller: $scope.progApi }, a_deltaQuOther,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        //資料
                        l_defer.resolve(a_data);
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        /*更新資料時發生錯誤！*/
                        $scope.error = ksijsLocalized.angular.doQuUpdateErrorMsg + '\n' + a_err.data;
                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                        }
                        l_defer.reject($scope.error);
                    }
                );
                return l_defer.promise;
            },
            //匯出檔案
            doExportFile: function ($scope) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }
                if (isEmpty($scope.master.searchData)) {
                    return;
                }
                //執行[匯出檔案]前事件 exportingFile ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;

                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function () {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }
                    $scope.loading = true;

                    //開始從Server刷新下拉資料
                    ksiServer.exportFile({ controller: $scope.progApi }, $scope.master.searchData,
                        //success
                        function (a_data) {
                            $scope.loading = false;
                            //執行[匯出檔案]後事件 exportedFile ---------------
                            var l_arg = new Object();
                            l_arg.fileName = a_data.FileName;
                            l_arg.saveName = a_data.SaveName;
                            $scope.$broadcast('exportedFile', l_arg);
                            location.href = '/api/apiSys/getFile?FileName=' + l_arg.fileName + "&SaveName=" + l_arg.saveName;
                        },
                        //error
                        function (a_err) {
                            $scope.loading = false;
                            /*匯出檔案時發生錯誤！*/
                            $scope.error = ksijsLocalized.angular.doExpXLSErrorMsg + '\n' + a_err.data;

                            //執行匯出檔案時發生錯誤事件
                            var l_arg = new Object();
                            l_arg.error = a_err;
                            l_arg.msg = $scope.error;
                            l_arg.isShowMessage = true;
                            $scope.$broadcast('exportingFile_error', l_arg);

                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                            }
                        }
                    );
                });

                $scope.$broadcast('exportingFile', l_arg);

                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            //匯出Excel檔案
            doExpXLS: function ($scope, printType) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }
                if (isEmpty($scope.master.searchData)) {
                    return;
                }
                if (l_Form.hasClass('ng-invalid-date')) {
                    var msg = ksijsLocalized.angular.dateFieldErrorMsg;/*紅色欄位日期錯誤，請修正！*/
                    swal(msg, "", "warning").catch(swal.noop);
                    var l_requiredObj = $scope.searchForm.$error.date[0].$name;
                    setTimeout(function () {
                        setFocusByName(l_requiredObj);
                    }, 10);
                    return;
                }
                if (l_Form.hasClass('ng-invalid')) {
                    var msg = ksijsLocalized.angular.fieldErrorMsg;/*紅色欄位錯誤，請修正！*/
                    swal(msg, "", "warning").catch(swal.noop);
                    return;
                }
                //執行[匯出Excel檔案]前事件 expXLSing ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                l_arg.printType = printType;

                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function () {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }
                    $scope.loading = true;
                    
                    $scope.master.searchData.reportKind = l_arg.printType;
                    
                    //開始從Server刷新下拉資料
                    ksiServer.expXLS({ controller: $scope.progApi }, $scope.master.searchData,
                        //success
                        function (a_data) {
                            $scope.loading = false;
                            //執行[匯出Excel檔案]後事件 expXLSed ---------------
                            var l_arg = new Object();
                            l_arg.fileName = a_data.FileName;
                            l_arg.saveName = a_data.SaveName;
                            l_arg.printType = printType;
                            $scope.$broadcast('expXLSed', l_arg);
                            location.href = '/api/apiSys/getFile?FileName=' + l_arg.fileName + "&SaveName=" + l_arg.saveName;
                        },
                        //error
                        function (a_err) {
                            $scope.loading = false;
                            /*匯出Excel檔案時發生錯誤！*/
                            $scope.error = ksijsLocalized.angular.doExpXLSErrorMsg + '\n' + a_err.data;

                            //執行匯出Excel檔案時發生錯誤事件
                            var l_arg = new Object();
                            l_arg.error = a_err;
                            l_arg.msg = $scope.error;
                            l_arg.isShowMessage = true;
                            $scope.$broadcast('expXLSing_error', l_arg);

                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                            }
                        }
                    );
                });

                $scope.$broadcast('expXLSing', l_arg);

                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            //匯出明細Excel檔案
            doExpDetailXLS: function ($scope) {
                //產生資料 delta ---------------
                var l_delta = newDeltaMD();
                l_delta.searchData = $scope.searchData;
                l_delta.i18n = $scope.master.searchData.i18n;
                //主檔
                $scope.masterDelta.oldRow = $scope.curRow[0];
                $scope.masterDelta.newRow = null;
                l_delta.masterRow = $scope.masterDelta;
                //執行[匯出明細Excel檔案]前事件 expXLSing ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                l_arg.oldRow = $scope.masterDelta.oldRow;

                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function (data) {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }
                    $scope.loading = true;

                    //開始從Server刷新下拉資料
                    ksiServer.expDetailXLS({ controller: $scope.progApi }, l_delta,
                        //success
                        function (a_data) {
                            $scope.loading = false;
                            //執行[匯出明細Excel檔案]後事件 expXLS_Ded ---------------
                            var l_arg = new Object();
                            l_arg.fileName = a_data.FileName;
                            l_arg.saveName = a_data.SaveName;
                            $scope.$broadcast('expDetailXLSed', l_arg);
                            location.href = '/api/apiSys/getFile?FileName=' + l_arg.fileName + "&SaveName=" + l_arg.saveName;
                        },
                        //error
                        function (a_err) {
                            $scope.loading = false;
                            /*匯出明細Excel檔案時發生錯誤！*/
                            $scope.error = ksijsLocalized.angular.doExpDetailXLSErrorMsg + '\n' + a_err.data;

                            //執行匯出明細Excel檔案時發生錯誤事件
                            var l_arg = new Object();
                            l_arg.error = a_err;
                            l_arg.msg = $scope.error;
                            l_arg.isShowMessage = true;
                            $scope.$broadcast('expDetailXLSing_error', l_arg);

                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                            }
                        });
                });

                $scope.$broadcast('expDetailXLSing', l_arg);

                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }

            },
            //新版執行列印、匯出Pdf檔案 2016.03.16 by Bin
            doPrint: function ($scope, printType, $event) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }
                if (isEmpty($scope.master.searchData)) {
                    return;
                }

                $scope.ifDirtyAndGo($event, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    
                    //執行列印前事件 printing ---------------
                    var l_arg = new Object();
                    l_arg.message = '';
                    l_arg.printType = printType;
                    l_arg.cancel = false;
                    l_arg.isConfirm = false;

                    /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function (data) {
                        if (l_arg.cancel) {
                            if (l_arg.message)
                                swal(l_arg.message, '', 'warning').catch(swal.noop);
                            return;
                        }
                        $scope.isConfirmPrintOK = l_arg.isConfirm;
                        $scope.loading = true;
                        $scope.master.searchData.reportKind = ksiEnum.printType[l_arg.printType];
                        //開始從Server刷新下拉資料
                        ksiServer.print({ controller: $scope.progApi }, $scope.master.searchData,
                            //success
                            function (a_data) {
                                $scope.loading = false;
                                //執行列印後事件 printed ---------------
                                var l_arg2 = new Object();
                                l_arg2.isOK = true;
                                l_arg2.data = a_data;
                                if ($scope.isConfirmPrintOK) {
                                    $('#print-alert').removeClass('hide');
                                }
                                $scope.$broadcast('printed', l_arg2);

                                var l_RptKind = l_arg.printType;
                                //預覽
                                if (l_RptKind == "PREVIEW") {
                                    var myWindow = window.open('/System/ReportViewer?RptTitle=' + a_data.RptTitle + '&RptFileName=' + a_data.RptFileName, '', 'top=20,left=150,width=800,height=600,scrollbars=no,resizable=yes,menubar=no,status=no, location=no, addressbar=no');
                                    myWindow.focus();
                                }
                                else
                                    location.href = '/System/GetReport?RptTitle=' + a_data.RptTitle + '&RptFileName=' + a_data.RptFileName;

                            },
                            //error
                            function (a_err) {
                                $scope.loading = false;
                                /*執行列印時發生錯誤！*/
                                //$scope.error = ksijsLocalized.angular.doPrintErrorMsg  + '\n' + a_err.data;
                                $scope.error = ksijsLocalized.angular.doPrintErrorMsg + '\n' + a_err.data;

                                //執行列印時發生錯誤事件
                                var l_arg = new Object();
                                l_arg.error = a_err;
                                l_arg.msg = $scope.error;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('printing_error', l_arg);

                                if (typeof a_err.data != 'undefined') {
                                    if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                                }
                            });
                    });

                    $scope.$broadcast('printing', l_arg);

                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }

                }, { title: ksijsLocalized.angular.doPrintConfirmMsg });/*﹝資料已修改﹞尚未儲存！列印時將以已儲存資料為主，仍要繼續嗎？*/
            },
            //執行列印成功事件
            doPrinted: function ($scope, a_isOK) {
                if (isEmpty($scope.master.searchData)) {
                    return;
                }
                //執行列印後事件 printed ---------------
                var l_arg2 = new Object();
                l_arg2.isOK = a_isOK;

                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg2.defer = $q.defer();
                l_arg2.async = false;
                l_arg2.defer.then(function (data) {
                    if (!l_arg2.isOK) return;
                    //成功則執行
                    $scope.loading = true;
                    //開始call server
                    ksiServer.printed({ controller: $scope.progApi }, $scope.master.searchData,
                        //success
                        function (a_data) {
                            $scope.loading = false;
                        },
                        //error
                        function (a_err) {
                            $scope.loading = false;
                            /*執行列印成功事件發生錯誤！*/
                            $scope.error = ksijsLocalized.angular.doPrintedMsg  + '\n' + a_err.data;
                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                            }
                        });
                });

                $scope.$broadcast('printed', l_arg2);

                if (l_arg2.async == false) {
                    l_arg2.defer.resolve();
                }

            },
            //判斷按鍵是否為顯示或唯讀
            isBtnShow: function ($scope, a_btnName) {
                var l_btnSet = [];
                if ($scope.status == ksiEnum.status.insert) {
                    l_btnSet = ['editpanel', 'save', 'savetemp', 'search'];
                    l_btnSet.push('goback', 'first', 'prior', 'next', 'last');
                }
                else if ($scope.status == ksiEnum.status.edit) {
                    l_btnSet = ['insert', 'editpanel', 'copy', 'save', 'savetemp', 'delete', 'search', 'byself'];
                    l_btnSet.push('goback', 'first', 'prior', 'next', 'last');
                }
                else if ($scope.status == ksiEnum.status.search) {
                    l_btnSet = ['searchpanel'];
                }
                else if ($scope.status == ksiEnum.status.browse) {
                    l_btnSet = ['insert', 'delete', 'search', 'print'];
                }
                if (isInArray(a_btnName, l_btnSet))
                    return true;
                else return false;
            },
            //判斷是否為唯讀
            isReadOnly: function ($scope, a_srcField) {
                if ($scope.master == null) return true;
                var l_ReadOnlyFields = "";
                //新增狀態
                if ($scope.status == ksiEnum.status.insert) {
                    //不可修改
                    l_ReadOnlyFields = $scope.master.noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                } else if ($scope.status == ksiEnum.status.browse) {
                    return true;
                }
                //其他狀態
                else {
                    //不可修改，但可新增
                    l_ReadOnlyFields = $scope.master.noEditButInsertField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                    //不可修改
                    l_ReadOnlyFields = $scope.master.noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }
                //全部唯讀
                if ($scope.master.allReadOnly) {
                    return true;
                } else {
                    //不可修改
                    l_ReadOnlyFields = $scope.master.noEditField_Scrolled;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                    return false;
                }
            },
            onScrolled: function ($scope, a_oldRow) {
                var l_arg = new Object();
                l_arg.oldRow = a_oldRow;
                l_arg.newRow = null;
                l_arg.notNullField = [];
                l_arg.noEditField = [];
                l_arg.allReadOnly = false;
                l_arg.noDelete = false;
                $scope.$broadcast('scrolled', l_arg);
                $scope.master.notNullField_Scrolled = l_arg.notNullField;
                $scope.master.noEditField_Scrolled = l_arg.noEditField;
                $scope.master.allReadOnly = l_arg.allReadOnly;//全部唯讀
                $scope.master.noDelete = l_arg.noDelete;//不可刪除
            },
            isCellError: function (obj_na, type) {
                if (type) {
                    if ($('#' + obj_na).hasClass("ng-invalid" + "-" + type)) {
                        return true;
                    }
                    else {
                        return false;
                    }
                } else {
                    if ($('#' + obj_na).hasClass("ng-invalid")) {
                        return true;
                    }
                    else {
                        return false;
                    }
                }
            },
            isCellError_Date: function (obj_na) {
                if ($('#' + obj_na).hasClass("ng-invalid-date")) {
                    return true;
                }
                else {
                    return false;
                }
            },
            ////廢棄
            //--顯示QuModal查詢子視窗
            //showQuModal:  function ($scope, $sce, a_arg)
            //{
            //    var i = 0;
            //    var l_obj = window.parent;
            //    if (l_obj != window.top)
            //    {
            //        i++;
            //        l_obj = l_obj.parent;
            //    }
            //    //$scope.quModalUrl = '';
            //    $scope.quModalData = a_arg;
            //    //$scope.quModalUrl = $sce.trustAsResourceUrl(a_arg.url);              
            //    showQuModal();
            //},
            //--QuModal查詢子視窗顯示事件 doQuModal ----------------------------------------
            doQuModal: function ($scope, a_sender, a_gridRow) {
                //取得關連Cell
                //if (a_gridRow != null)
                //{
                //    var a_gridId = a_gridRow.$parent.$parent.gridId;
                //    var l_id = a_gridId + '_' + a_gridRow.col.field + '_' + a_gridRow.$parent.$index;
                //}

                //開放給子視窗存取
                window.scope = $scope;
                var l_row = null;
                var l_arg = new Object();
                //初始化傳遞參數
                angular.forEach($scope.quModals, function (a_row) {
                    a_row['isShow'] = false;
                    a_row['sender'] = a_row['sender'].toUpperCase();
                    //將與sender名稱一樣的modal顯示出來
                    if (a_row['sender'] == a_sender.toUpperCase()) {
                        //將參數copy到arg
                        l_arg = copyRowWithExec(a_row, 'quScope;srcUrl;url;isShow');
                        l_row = a_row;
                        a_row['srcUrl'] = $sce.trustAsResourceUrl(a_row['url']);//載入頁面$sce.trustAsResourceUrl(a_row['url']);
                        a_row['isShow'] = true;
                    }
                })
                if (l_row == null) {
                    /*執行doQumodal時sender={0}尚未在$scope.quModals中定義！*/
                    swal(ksijsLocalized.angular.doQuModalMsg.format(a_sender), '', 'warning').catch(swal.noop);
                    return;
                }
                //window function開放給子視窗登錄scope
                window.quModalScope = function (a_scope) {
                    l_row.quScope = a_scope; //$scope.quModals[i].quScope = 子視窗
                };
                //增加欄位
                l_arg.oldRow = new Object(); //oldRow用來傳遞欄位  
                l_arg.cancel = false;
                $scope.$broadcast("quModaling", l_arg, a_gridRow);
                //顯示QuModal查詢子視窗 ---------------
                $scope.quModalData = l_arg;
                if (l_arg.cancel) {
                    if (l_arg.message != '')
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }
                var l_zIndex = getWindowLevel();
                l_zIndex = 1050 + l_zIndex;
                showQuModal(l_zIndex)
                if (a_sender == "batchPrintSetting") {
                    $("#printOptionModal").modal("hide");
                }
                //若是已戴入
                if (!isNull(l_row.quScope)) {
                    //不勾選
                    if (!isNull(l_row.quScope.gridMaster.ngGrid)) l_row.quScope.gridMaster.selectAll(false);
                    l_row.quScope.$broadcast("quModalInited", l_arg);
                    if (!l_row.quScope.$$phase) {
                        l_row.quScope.$apply();
                    }
                }
            },
            doShowPrintOption: function ($scope, $event) {
                $scope.ifDirtyAndGo($event, function () {
                    //$("#printOptionModal").modal({
                    //    backdrop: true,
                    //    keyboard: true
                    //});
                    $("#printOptionModal").modal('show');
                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });
            },
            //判斷是否為必須輸入
            isRequired: function ($scope, a_srcField) {
                if ($scope.master == null) return false;
                if ($scope.status == ksiEnum.status.browse) {
                    return false;
                }

                var l_notNullField = "";
                //不可空白
                l_notNullField = $scope.master.notNullField;
                if (isInArray(a_srcField, l_notNullField))
                    return true;
                //不可空白Scrolled
                l_notNullField = $scope.master.notNullField_Scrolled;
                if (isInArray(a_srcField, l_notNullField))
                    return true;
                return false;
            },
            //判斷是否為必須輸入(明細)for有編輯區模式
            isRequired_D2: function (detail, a_srcField) {
                if (detail == null) return false;
                var l_notNullField = "";
                //不可空白
                l_notNullField = detail.notNullField;
                if (isInArray(a_srcField, l_notNullField))
                    return true;
                //不可空白Scrolled
                l_notNullField = detail.notNullField_Scrolled;
                if (isInArray(a_srcField, l_notNullField))
                    return true;
                return false;
            },
            //判斷是否為必須輸入(明細)
            isRequired_D: function ($scope, a_gridId, a_Row, a_srcField) {
                var l_index = -2; var l_notNullField = "";
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        l_index = $scope.gridDetails[i].dataIndex;
                        l_notNullField = $scope.details[l_index].notNullField;
                        break;
                    }
                }
                if (l_index == -2) {
                    if ($scope.gridMaster.gridId == a_gridId) {
                        if ($scope.master == null) return true;
                        l_index = -1;
                        l_notNullField = $scope.master.notNullField;
                    }
                    else {
                        return false;
                    }
                }

                var l_notNullFields = "";
                //不可空白
                l_notNullFields = l_notNullField;
                if (isInArray(a_srcField, l_notNullFields))
                    return true;
                //不可空白Scrolled
                //執行[不可空白判斷]事件 isRequired----------------
                var l_arg2 = new Object();
                var l_notNullFields2 = [];
                l_arg2.index = l_index;
                l_arg2.oldRow = a_Row;
                l_arg2.fieldName = a_srcField;
                l_arg2.notNullFields = l_notNullFields2;
                $scope.$broadcast('isRequired_D', l_arg2);
                if (isInArray(a_srcField, l_notNullFields2))
                    return true;
                return false;
            },
            //判斷是否為唯讀(明細)
            isReadOnly_D: function ($scope, a_gridId, a_Row, a_srcField) {
                var l_index = -2; var l_noEditField = ""; var l_noEditButInsertField = "";
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        l_index = $scope.gridDetails[i].dataIndex;
                        l_noEditField = $scope.details[l_index].noEditField;
                        l_noEditButInsertField = $scope.details[l_index].noEditButInsertField;
                        break;
                    }
                }
                if (l_index == -2) {
                    if ($scope.gridMaster.gridId == a_gridId) {
                        if ($scope.master == null) return true;
                        l_index = -1;
                        l_noEditField = $scope.master.noEditField;
                        l_noEditButInsertField = $scope.master.noEditButInsertField;
                    }
                    else {
                        // $window.alert('執行isRequired_D時傳入a_gridId找不到對應DetailGrid！');
                        return false;
                    }
                }

                var l_ReadOnlyFields = "";
                //新增狀態
                if (isEmpty(a_Row['ROWSEQ_O'])) {
                    //不可修改
                    l_ReadOnlyFields = l_noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }//其他狀態
                else {
                    //不可修改，但可新增
                    l_ReadOnlyFields = l_noEditButInsertField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                    //不可修改
                    l_ReadOnlyFields = l_noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }
                //執行[不可俢改判斷]事件 isRequired----------------
                var l_arg2 = new Object();
                var l_ReadOnlyFields2 = [];
                l_arg2.index = l_index;
                l_arg2.oldRow = a_Row;
                l_arg2.fieldName = a_srcField;
                l_arg2.readOnlyFields = l_ReadOnlyFields2;
                l_arg2.allReadOnly = false;
                $scope.$broadcast('isReadOnly_D', l_arg2);
                //全部唯讀
                if (l_arg2.allReadOnly) {
                    return true;
                } else {
                    if (isInArray(a_srcField, l_ReadOnlyFields2))
                        return true;
                    return false;
                }
            },
            //判斷是否為唯讀(左Grid右編輯區模式)
            isReadOnly_D2: function (detail, a_Row, a_srcField) {
                var l_index = -2; var l_noEditField = ""; var l_noEditButInsertField = "";
                if (detail == null) return true;
                l_noEditField = detail.noEditField;
                l_noEditButInsertField = detail.noEditButInsertField;

                var l_ReadOnlyFields = "";
                //新增狀態
                if (isEmpty(a_Row['ROWSEQ_O'])) {
                    //不可修改
                    l_ReadOnlyFields = l_noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }//其他狀態
                else {
                    //不可修改，但可新增
                    l_ReadOnlyFields = l_noEditButInsertField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                    //不可修改
                    l_ReadOnlyFields = l_noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }
                //執行[不可俢改判斷]事件 isRequired----------------
                var l_arg2 = new Object();
                var l_ReadOnlyFields2 = [];
                l_arg2.index = l_index;
                l_arg2.oldRow = a_Row;
                l_arg2.fieldName = a_srcField;
                l_arg2.readOnlyFields = l_ReadOnlyFields2;
                l_arg2.allReadOnly = false;
                $scope.$broadcast('isReadOnly_D2', l_arg2);
                //全部唯讀
                if (l_arg2.allReadOnly) {
                    return true;
                } else {
                    if (isInArray(a_srcField, l_ReadOnlyFields2))
                        return true;
                    return false;
                }
            },
            //判斷是否為唯讀(無Grid模式)
            isReadOnly_D3: function ($scope, detail, a_srcField) {
                var l_index = -2; var l_noEditField = ""; var l_noEditButInsertField = "";
                if (detail == null) return true;
                l_noEditField = detail.noEditField;
                l_noEditButInsertField = detail.noEditButInsertField;

                var l_ReadOnlyFields = "";
                //新增狀態
                if ($scope.status == ksiEnum.status.insert) {
                    //不可修改
                    l_ReadOnlyFields = l_noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }//其他狀態
                else {
                    //不可修改，但可新增
                    l_ReadOnlyFields = l_noEditButInsertField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                    //不可修改
                    l_ReadOnlyFields = l_noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }

                return false;
            },
            //--新增 doInsert ----新增事件
            doInsert: function ($scope, e) {
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    $scope.gridMaster.selectAll(false);

                    var l_arg = new Object();
                    l_arg.message = '';
                    l_arg.cancel = false;
                    $scope.$broadcast('Inserting', l_arg);
                    if (l_arg.cancel) {
                        if (l_arg.message != '')
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }

                    //newRow for Insert
                    $scope.editRow = newRow($scope.master.emptyRow);
                    $scope.setStatus(ksiEnum.status.insert);
                    //執行捲動事件 scrolled ----------------
                    $scope.onScrolled($scope.editRow);
                    //執行新增後事件 Inserted----------------
                    var l_arg2 = new Object();
                    l_arg2.oldRow = null;
                    l_arg2.newRow = $scope.editRow;
                    l_arg2.isFocusFirst = true;
                    if (isMobileCheck()) {
                        l_arg2.isFocusFirst = false;
                    }
                    $scope.$broadcast('inserted', l_arg2);
                    //tab的處理
                    $('#tabMaster a:first').tab('show');
                    $('#tabDetail a:first').tab('show');
                    //多檔，明細的處理
                    if ($scope.details.length > 0) {
                        $scope.doRefreshDetail(null);
                    }

                    //是否focus到第一項
                    if (l_arg2.isFocusFirst)
                        setFocusFirst('M');

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });

                //$scope.$broadcast('inserted_details', l_arg2); //20150311新增 for沒有grid的明細檔初始用
            },
            //--新增 doInsertBatch ----新增事件(批次程式_Q)
            doInsertBatch: function ($scope) {
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                $scope.$broadcast('inserting', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message != '')
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }
                //newRow for Insert
                var l_newRow = newRow($scope.master.emptyRow);
                setNewRowId(l_newRow, $scope.masterData);
                $scope.curRowId = l_newRow["ROWSEQ"];
                //$scope.masterData.push(l_newRow);
                $scope.masterData.unshift(l_newRow);
                //$scope.masterData.unshift(a_data.curRow);
                $scope.refreshGridData($scope.curRowId);
                //執行新增後事件 Inserted----------------
                var l_arg2 = new Object();
                l_arg2.oldRow = null;
                l_arg2.newRow = l_newRow;
                $scope.$broadcast('inserted', l_arg2);
                //tab的處理
                $('#tabMaster a:first').tab('show');
                $('#tabDetail a:first').tab('show');
            },
            //主檔多筆複製
            doBatchCopy: function ($scope) {

                var l_noCopyField = nvl($scope.master.noCopyField, []);
                l_noCopyField = l_noCopyField.concat(["ROWSEQ_O", "ROWSEQ", "UPD_NO", "UPD_DATE", "CRT_NO", "CRT_DATE"]);

                angular.forEach($scope.curRow, function (l_row) {
                    var l_newRow = newRow($scope.master.emptyRow);
                    copyValueWithExec(l_newRow, l_row, l_noCopyField);
                    setNewRowId(l_newRow, $scope.masterData);
                    $scope.masterData.unshift(l_newRow);
                });

                $scope.masterForm.$setDirty();
            },
            //刪除多筆主檔
            doDelMultiRow: function ($scope) {

                var l_arg = new Object();
                l_arg.status = $scope.status;
                l_arg.alertMessage = ksijsLocalized.angular.doDelMutiDetailRowConfirmMsg;
                l_arg.message = '';
                l_arg.cancel = false;
                //執行[主檔多筆刪除前]事件 multiDeleting ---------------
                $scope.$broadcast('multiDeleting', l_arg);

                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }

                var l_delRows = $scope.curRow;
                if (l_delRows.length < 1) {
                    /*無資料可供刪除！*/
                    swal(ksijsLocalized.angular.doDelMutiDetailRowMsg, '', 'warning').catch(swal.noop);
                    return;
                }

                swal({
                    /*確定刪除多筆資料！*/
                    title: l_arg.alertMessage,
                    text: "",
                    type: 'warning',
                    showCancelButton: true
                }).then(function () {
                    //從後面刪
                    var l_srcRows = $scope.masterData;
                    for (var i = l_srcRows.length - 1; i >= 0; i--) {
                        var l_rowId = l_srcRows[i]["ROWSEQ"];
                        for (var l_row in l_delRows) {
                            if (l_delRows[l_row]["ROWSEQ"] == l_rowId) {
                                //clear selected
                                //$scope.gridDetails[a_index].selectItem(i, false);
                                l_srcRows.splice(i, 1);
                            }
                        }
                    }
                    //設定form為改修改
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setDirty(); }
                    //clear selected
                    $scope.gridMaster.selectAll(false);
                    var l_gridId = $scope.gridMaster.ngGrid.gridId;
                    unCheckGridAllSelected(l_gridId);

                    //執行[主檔多筆刪除後]事件 multiDeleted ---------------
                    var l_arg = new Object();
                    l_arg.status = $scope.status;
                    $scope.$broadcast('multiDeleted', l_arg);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }

                    /*資料已刪除！*/
                    swal(ksijsLocalized.angular.doDeletedMsg, '', 'success').catch(swal.noop);
                }, function () { })



            },
            //--新增明細 doInsDetailRow ----明細新增事件
            doInsDetailRow: function ($scope, a_index) {
                //執行[明細新增前]事件 detailInserting ---------------
                var l_arg = new Object();
                l_arg.index = a_index;
                l_arg.status = $scope.status;
                l_arg.message = '';
                l_arg.cancel = false;
                $scope.$broadcast('detailInserting', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }
                //newRow for detail Insert Insert

                var dataIndex = $scope.gridDetails[a_index].dataIndex;

                var l_newRow = newRow($scope.details[dataIndex].emptyRow);
                setNewRowId(l_newRow, $scope.detailsData[dataIndex]);
                $scope.curRowId_D[dataIndex] = l_newRow["ROWSEQ"];
                $scope.detailsData[dataIndex].push(l_newRow);
                //設定form為改修改
                if (!isNull($scope.masterForm)) { $scope.masterForm.$setDirty(); }
                //清空選擇
                var l_grid = $scope.gridDetails[a_index];
                //  this.clearDetailSelected($scope, a_index);
                // var l_index = $scope.detailsData[a_index].length - 1;
                //Selected Row沒用
                // $scope.gridDetails[a_index].selectRow(l_index, true);
                // var l_gridId = $scope.gridDetails[a_index].ngGrid.gridId;
                // setFocusGridRow(l_gridId);
                //--end Selected Row
                //this.scroll2RowIndex($scope.gridDetails[a_index], l_index);
                //執行明細新增後事件 detail Insert----------------
                var l_arg2 = new Object();
                l_arg2.index = a_index;
                l_arg2.oldRow = null;
                l_arg2.newRow = l_newRow;
                $scope.$broadcast('detailInserted', l_arg2);
                return l_newRow;
            },
            //刪除多筆明細
            doDelMutiDetailRow: function ($scope, a_index) {

                var l_arg = new Object();
                l_arg.index = a_index;
                l_arg.status = $scope.status;
                l_arg.alertMessage = ksijsLocalized.angular.doDelMutiDetailRowConfirmMsg;
                l_arg.message = '';
                l_arg.cancel = false;
                //執行[明細多筆刪除前]事件 multiDetailDeleting ---------------
                $scope.$broadcast('multiDetailDeleting', l_arg);

                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }

                var l_delRows = $scope.detailsSelected[a_index];
                if (l_delRows.length < 1) {
                    /*無資料可供刪除！*/
                    swal(ksijsLocalized.angular.doDelMutiDetailRowMsg, '', 'warning').catch(swal.noop);
                    return;
                }

                swal({
                    /*確定刪除多筆資料！*/
                    title: l_arg.alertMessage,
                    text: "",
                    type: 'warning',
                    showCancelButton: true
                }).then(function () {
                    var dataIndex = $scope.gridDetails[a_index].dataIndex;
                    //從後面刪
                    var l_srcRows = $scope.detailsData[dataIndex];
                    for (var i = l_srcRows.length - 1; i >= 0; i--) {
                        var l_rowId = l_srcRows[i]["ROWSEQ"];
                        for (var l_row in l_delRows) {
                            if (l_delRows[l_row]["ROWSEQ"] == l_rowId) {
                                //clear selected
                                //$scope.gridDetails[a_index].selectItem(i, false);
                                l_srcRows.splice(i, 1);
                            }
                        }
                    }
                    //設定form為改修改
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setDirty(); }
                    //clear selected
                    $scope.gridDetails[a_index].selectAll(false);
                    var l_gridId = $scope.gridDetails[a_index].ngGrid.gridId;
                    unCheckGridAllSelected(l_gridId);

                    //執行[明細多筆刪除後]事件 multiDetailDeleted ---------------
                    var l_arg = new Object();
                    l_arg.index = a_index;
                    l_arg.status = $scope.status;
                    $scope.$broadcast('multiDetailDeleted', l_arg);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                    /*資料已刪除！*/
                    swal(ksijsLocalized.angular.doDeletedMsg, '', 'success').catch(swal.noop);
                }, function () { })



            },
            //--修改 doEdit ----修改事件
            doEdit: function ($scope, a_row) {
                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                $scope.curRowId = a_row["ROWSEQ"];
                $scope.editRow = copyRow(a_row);
                $scope.setStatus(ksiEnum.status.edit);

                //執行捲動事件 scrolled---------------
                $scope.onScrolled($scope.editRow);
                $scope.masterDelta.oldRow = copyRow(a_row);//存舊值

                //執行修改後事件 edited----------------
                var l_arg2 = new Object();
                l_arg2.oldRow = $scope.masterDelta.oldRow;
                l_arg2.newRow = $scope.editRow;
                l_arg2.isFocusFirst = true;
                if (isMobileCheck()) {
                    l_arg2.isFocusFirst = false;
                }
                $scope.$broadcast('edited', l_arg2);

                //多檔，明細的處理
                if ($scope.details.length > 0) {
                    $scope.doRefreshDetail($scope.masterDelta.oldRow);
                }
                //tab的處理
                $('#tabMaster a:first').tab('show');
                //$('#tabMaster0 a:first').tab('show');
                $('#tabDetail a:first').tab('show');

                //是否focus到第一項
                if (l_arg2.isFocusFirst)
                    setFocusFirst('M');
            },
            //Scroll to selected item
            scroll2Row: function (a_grid) {
                //Scroll to selected item
                var l_grid = a_grid.ngGrid;
                if (isNull(l_grid)) { return; }
                if (l_grid.data.length <= 10) { return; }
                var l_index = l_grid.data.indexOf(a_grid.selectedItems[0]);
                if (l_index == -1) { return; }
                var l_indexMap = l_grid.rowMap[l_index];
                //Scroll to End item
                if (l_indexMap == l_grid.data.length - 1) {
                    this.scroll2EndRow(a_grid, false);
                }
                else {
                    var l_index2 = Math.max(0, (l_grid.rowMap[l_index] - 6));//置中
                    l_grid.$viewport.scrollTop(l_index2 * l_grid.config.rowHeight);
                }
            },
            //Scroll to selected item
            scroll2RowIndex: function (a_grid, a_index) {
                //Scroll to selected item
                var l_grid = a_grid.ngGrid;
                if (isNull(l_grid)) { return; }
                if (l_grid.data.length <= 10) { return; }
                var l_index = a_index;
                if (l_index == -1) { return; }
                var l_indexMap = l_grid.rowMap[l_index];
                //Scroll to End item
                if (l_indexMap == l_grid.data.length - 1) {
                    this.scroll2EndRow(a_grid, false);
                }
                else {
                    var l_index2 = Math.max(0, (l_grid.rowMap[l_index] - 6));//置中
                    l_grid.$viewport.scrollTop(l_index2 * l_grid.config.rowHeight);
                }
            },
            //Scroll to End item
            scroll2EndRow: function (a_grid, a_isFocus) {
                //Scroll to End item
                var l_grid = a_grid.ngGrid;
                if (isNull(l_grid)) { return; }
                var l_top = (l_grid.data.length - 1) * l_grid.config.rowHeight;
                $timeout(function () {
                    l_grid.$viewport.scrollTop(l_top);
                    //a_grid.$gridScope.adjustScrollTop(l_top, true);
                    if (a_isFocus) {
                        var l_row = a_grid.$gridScope.renderedRows[a_grid.$gridScope.renderedRows.length - 1];
                        // console.log(l_row);
                        setFocusFirstByRow(l_row);
                    }
                }, 0);
            },
            //使Grid Row Select的focus()
            setFocusRowFirst: function (a_grid, a_rowIndex) {
                var l_row = a_grid.$gridScope.renderedRows[a_rowIndex];
                setFocusFirstByRow(l_row);
            },
            clearSortInfo: function ($scope) {
                $scope.searchData.sortFields = [];
                $scope.searchData.sortDirections = [];
                $scope.sortInfo.fields = [];
                $scope.sortInfo.columns = [];
                $scope.sortInfo.directions = [];
                /*
                l_grid.ngGrid.config.sortInfo = { fields: [], columns: [], directions: [] };
                */
                var l_grid = $scope.gridMaster;
                angular.forEach(l_grid.ngGrid.lastSortedColumns, function (c) {
                    c.sortPriority = null;
                    c.sortDirection = "";
                });
                l_grid.ngGrid.lastSortedColumns = [];
            },
            clearSortInfo_D: function ($scope, a_grid) {
                var l_gi = this.findGridDetailIndex($scope, a_grid.gridId);
                $scope.sortInfo_D[l_gi].fields = [];
                $scope.sortInfo_D[l_gi].columns = [];
                $scope.sortInfo_D[l_gi].directions = [];
                // a_grid.ngGrid.config.sortInfo = { fields: [], columns: [], directions: [] };
                angular.forEach(a_grid.ngGrid.lastSortedColumns, function (c) {
                    c.sortPriority = null;
                    c.sortDirection = "";
                });
                a_grid.ngGrid.lastSortedColumns = [];
            },
            //Grid Double Click
            gridDblClickHandler: function ($scope, a_row, $event) {
                $scope.ifDirtyAndGo($event, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }

                    if (nvl($window._Layout, 'M') == '_Q') return;
                    if ($scope.gridMaster.ngGrid.data.length <= 0) return;
                    $scope.doEdit(a_row);

                    var l_row = $scope.editRow;
                    var l_rowId = l_row["ROWSEQ"];
                    var l_index = indexOfRowId(l_rowId, $scope.masterData);

                    $scope.gridMaster.selectItem(l_index, true);
                    if ($scope.panelGridMaster != null) {
                        $scope.panelGridMaster.selectItem(l_index, true);
                    }

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });
            },
            doRemoveRow: function ($scope, $event, a_sender) {
                var a_myLib = this;

                //取得最近的nearRowId
                var l_gridId = a_sender.$parent.$parent.gridId;
                var l_rowIndex = a_sender.row.rowIndex;
                var l_gridIndex = a_myLib.findGridDetailIndex($scope, l_gridId);
                var l_gridDetail = $scope.gridDetails[l_gridIndex];
                //執行[明細刪除前]事件 detailDeleting ---------------
                var l_arg = new Object();
                l_arg.index = l_gridIndex;
                l_arg.status = $scope.status;
                l_arg.oldRow = a_sender.row.entity;
                l_arg.alertMessage = ksijsLocalized.angular.doRemoveRowMsg;
                l_arg.message = '';
                l_arg.cancel = false;

                /*使用$q，當detailDeleting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function () {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }

                    var l_rowMapIndex = rowMapReverse(l_gridDetail.ngGrid.rowMap, l_rowIndex);
                    var l_nearRowId = getNearRowIdWithMap($scope.detailsData[l_gridIndex][l_rowMapIndex], $scope.detailsData[l_gridIndex], l_gridDetail.ngGrid.rowMap);
                    $scope.curRowId_D[l_gridIndex] = $scope.detailsData[l_gridIndex][0]["ROWSEQ"];
                    if (l_nearRowId == $scope.curRowId_D[l_gridIndex]) { l_nearRowId = 0; }
                    $scope.curRowId_D[l_gridIndex] = l_nearRowId;
                    //正式刪除
                    a_myLib.doDelDetailRowOne($scope, l_gridId, a_sender.row.entity);
                    //執行[明細刪除後]事件 detailDeleted ---------------
                    var l_arg2 = new Object();
                    l_arg2.index = l_gridIndex;
                    l_arg2.status = $scope.status;
                    $scope.$broadcast('detailDeleted', l_arg2);
                    $scope.$broadcast('doSumDetail', l_arg2);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });

                swal({
                    /*確定刪除資料？*/
                    title: l_arg.alertMessage,
                    text: "",
                    type: 'warning',
                    showCancelButton: true
                }).then(function () {
                    $scope.$broadcast('detailDeleting', l_arg);
                    if (l_arg.async == false) {
                        l_arg.defer.resolve(l_arg);
                    }
                }, function () { });

                $event.stopPropagation();//防止執行row click
            },
            doRemoveRowBatch: function ($scope, $event, a_sender) {
                var a_myLib = this;
                swal({
                    title: ksijsLocalized.angular.doRemoveRowMsg,
                    text: "",
                    type: 'warning',
                    showCancelButton: true
                }).then(function () {
                    //取得最近的nearRowId
                    var l_gridId = a_sender.$parent.$parent.gridId;
                    var l_rowIndex = a_sender.row.rowIndex;
                    //執行[刪除前]事件 deleting ---------------
                    var l_arg = new Object();
                    l_arg.status = $scope.status;
                    l_arg.oldRow = a_sender.row.entity;
                    l_arg.message = '';
                    l_arg.cancel = false;
                    $scope.$broadcast('deleting', l_arg);
                    if (l_arg.cancel) {
                        if (l_arg.message != '')
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }

                    var l_rowMapIndex = rowMapReverse($scope.gridMaster.ngGrid.rowMap, l_rowIndex);
                    var l_nearRowId = getNearRowIdWithMap($scope.masterData[l_rowMapIndex], $scope.masterData, $scope.gridMaster.ngGrid.rowMap);
                    $scope.curRowId = $scope.masterData[0]["ROWSEQ"];
                    //若是第1筆
                    if (l_nearRowId == $scope.curRowId) { l_nearRowId = 0; }
                    $scope.nearRowId = l_nearRowId;
                    //正式刪除
                    a_myLib.doDelRowOne($scope, a_sender.row.entity);
                    //執行[明細刪除後]事件 detailDeleted ---------------
                    var l_arg = new Object();
                    l_arg.status = $scope.status;
                    $scope.$broadcast('deleted', l_arg);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                }, function () { });
                $event.stopPropagation();//防止執行row click
            },
            doDelDetailRowOne: function ($scope, a_gridId, a_row) {
                //找到Row在實際資料位置
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        //var l_index = rowMapReverse($scope.gridDetails[i].ngGrid.rowMap, a_index);
                        var l_index = indexOfRow(a_row, $scope.detailsData[i]);
                        $scope.gridDetails[i].selectItem(l_index, false);
                        var dataIndex = $scope.gridDetails[i].dataIndex;
                        $scope.detailsData[dataIndex].splice(l_index, 1);
                    }
                }
                //設定form為改修改
                if (!isNull($scope.masterForm)) { $scope.masterForm.$setDirty(); }
            },
            doDelRowOne: function ($scope, a_row) {
                //找到Row在實際資料位置
                var l_index = indexOfRow(a_row, $scope.masterData);
                $scope.gridMaster.selectItem(l_index, false);
                $scope.masterData.splice(l_index, 1);
                $scope.refreshGridData($scope.nearRowId);//focus到刪除資料的上一筆
                //設定form為改修改
                if (!isNull($scope.masterForm)) { $scope.masterForm.$setDirty(); }
            },
            doCopy: function ($scope, e) {
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }

                    var l_arg = new Object();
                    l_arg.message = '';
                    l_arg.cancel = false;

                    /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function (data) {
                        if (l_arg.cancel) {
                            if (l_arg.message != '')
                                swal(l_arg.message, '', 'warning').catch(swal.noop);
                            return;
                        }

                        //newRow for Insert
                        //處理主檔
                        var l_editRow_O = $scope.editRow;
                        var l_noCopyField = nvl($scope.master.noCopyField, []);
                        l_noCopyField = l_noCopyField.concat(["ROWSEQ_O", "ROWSEQ", "UPD_NO", "UPD_DATE", "CRT_NO", "CRT_DATE"]);
                        $scope.editRow = newRow($scope.master.emptyRow);
                        copyValueWithExec($scope.editRow, l_editRow_O, l_noCopyField);

                        //處理明細
                        if ($scope.details.length > 0) {
                            var l_noCopyField_D = [];

                            for (var i = 0; i < $scope.details.length; i++) {
                                var l_noCopyField_D = nvl($scope.details[i].noCopyField, []);
                                l_noCopyField_D = l_noCopyField_D.concat(["ROWSEQ_O", "UPD_NO", "UPD_DATE", "CRT_NO", "CRT_DATE"]);

                                angular.forEach($scope.detailsData[i], function (l_row) {
                                    for (var l_key in l_row) {
                                        if (isInArray(l_key, l_noCopyField_D))
                                            l_row[l_key] = null;
                                    }
                                });
                            }
                        }

                        $scope.setStatus(ksiEnum.status.insert);
                        //執行捲動事件 scrolled ----------------
                        $scope.onScrolled($scope.editRow);

                        //執行新增後事件 Inserted----------------
                        var l_arg2 = new Object();
                        l_arg2.oldRow = null;
                        l_arg2.newRow = $scope.editRow;
                        l_arg2.details = $scope.details;
                        l_arg2.isFocusFirst = true;

                        /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                        l_arg2.defer = $q.defer();
                        l_arg2.async = false;
                        l_arg2.defer.promise.then(function (data) {
                            //tab的處理
                            $('#tabMaster a:first').tab('show');
                            $('#tabDetail a:first').tab('show');

                            if (l_arg2.isFocusFirst)
                                setFocusFirst('M');

                            if (!$scope.$$phase) {
                                $scope.$apply();
                            }
                        });

                        //執行[複製後]事件 copyed ---------------
                        $scope.$broadcast('copyed', l_arg2);

                        if (l_arg2.async == false) {
                            l_arg2.defer.resolve();
                        }
                    });

                    //執行[複製前]事件 copying ---------------
                    $scope.$broadcast('copying', l_arg);

                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }
                });
            },
            doCopyRow: function ($scope, $event, a_sender) {
                var l_gridId = a_sender.$parent.$parent.gridId;
                var l_gridIndex = this.findGridDetailIndex($scope, l_gridId);
                var myLib = this;
                var l_arg = new Object();
                l_arg.index = l_gridIndex;
                l_arg.oldRow = a_sender.row.entity
                l_arg.message = '';
                l_arg.cancel = false;
                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function (data) {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }
                    var l_newRow = myLib.doCopyDetailRowOne($scope, a_sender.$parent.$parent.gridId, a_sender.row.entity);
                    //執行明細[複製後]事件 detailCopyed ---------------
                    var l_arg2 = new Object();
                    l_arg2.index = l_gridIndex;
                    l_arg2.oldRow = a_sender.row.entity;
                    l_arg2.newRow = l_newRow;
                    $scope.$broadcast('detailCopyed', l_arg2);
                    $scope.$broadcast('doSumDetail', l_arg2);
                    //$scope.doDelDetailRowOne(this.$parent.$parent.gridId, this.row.rowIndex);
                    $event.stopPropagation();//防止執行row click
                });

                //執行明細[複製前]事件 detailCopying ---------------
                $scope.$broadcast('detailCopying', l_arg);
                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            doCopyDetailRowOne: function ($scope, a_gridId, a_srcRow) {
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        var l_newRow = this.doInsDetailRow($scope, i);
                        var l_noCopyField = nvl($scope.details[i].noCopyField, []);
                        l_noCopyField = l_noCopyField.concat(["ROWSEQ_O", "ROWSEQ", "UPD_NO", "UPD_DATE", "CRT_NO", "CRT_DATE"]);
                        copyValueWithExec(l_newRow, a_srcRow, l_noCopyField);
                        return l_newRow;
                    }
                }
            },
            //設定Grid的SelectRow
            //.ngGrid.rowMap 為.ngGrid.Data跟.ngGrid.filteredRows的對照表
            selectByRowId: function ($scope, a_DataSrc, a_rowId) {
                angular.forEach(a_DataSrc, function (a_row, a_index) {
                    if (a_row["ROWSEQ"] == a_rowId) {
                        $scope.gridMaster.selectRow($scope.gridMaster.ngGrid.rowMap[a_index], true);
                        return;
                    }
                })
            },
            //設定Grid的SelectRow
            //.ngGrid.rowMap 為.ngGrid.Data跟.ngGrid.filteredRows的對照表
            selectByRowId_D: function ($scope, a_DataSrc, a_rowId, a_grid) {
                angular.forEach(a_DataSrc, function (a_row, a_index) {
                    if (a_row["ROWSEQ"] == a_rowId) {
                        a_grid.selectRow(a_grid.ngGrid.rowMap[a_index], true);
                        return;
                    }
                })
            },
            disSelectByRowId_D: function ($scope, a_DataSrc, a_rowId, a_grid) {
                angular.forEach(a_DataSrc, function (a_row, a_index) {
                    if (a_row["ROWSEQ"] == a_rowId) {
                        a_grid.selectRow(a_grid.ngGrid.rowMap[a_index], false);
                        return;
                    }
                })
            },
            setGridUI: function (a_grid, a_isMultiSelect) {
                if (!a_isMultiSelect) {
                    /*選取*/
                    a_grid.columnDefs.unshift({ field: "", displayName: ksijsLocalized.angular.setGridUIMsg, width: '48px', pinnable: false, pinned: true, sortable: false, resizable: false, groupable: false, cellTemplate: getCellTemplate_GetRow() });
                }
                else {
                    a_grid.multiSelect = true;
                    a_grid.showSelectionCheckbox = true;
                    a_grid.selectWithCheckboxOnly = true;
                    a_grid.pinSelectionCheckbox = true;
                }
            },
            setGridMasterUI: function ($scope) {
                //if (nvl($window._Layout, 'M') != '_Q') return;
                if ($scope.isQuModal) {
                    $scope.setGridUI($scope.gridMaster, $scope.isMultiSelect);
                    if (!$scope.isMultiSelect) {
                        //grid double click
                        $scope.gridMaster.dblClickFn = $scope.doGetRow_dblClick;
                    }
                }
            },
            newArg_Callback: function ($scope) {
                var l_arg = new Object();
                l_arg.sender = $scope.progNo.toUpperCase();
                l_arg.dst = $scope.mScopeData.sender;
                l_arg.cancel = false;
                l_arg.rows = [];
                l_arg.oldRow = null;
                return l_arg;
            },
            //子查詢選取
            doGetRow: function ($scope, $event, a_sender) {
                var l_arg = this.newArg_Callback($scope);
                l_arg.oldRow = a_sender.row.entity;
                /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function () {
                    if (l_arg.cancel) {
                        $event.stopPropagation();//防止執行row click
                        return;
                    }
                    //將結果回傳給主視窗
                    /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function () {
                        if (!$scope.mScope.$$phase) {
                            $scope.mScope.$apply();
                        }
                        hideQuModal();
                        $event.stopPropagation();//防止執行row click
                    });
                    $scope.mScope.$broadcast("quModalCallbacked", l_arg);
                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }
                });
                $scope.$broadcast("quModalCallbacking", l_arg);
                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            //子查詢選取-double click
            doGetRow_dblClick: function ($scope, a_row) {
                var l_arg = this.newArg_Callback($scope);
                l_arg.oldRow = a_row;
                /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function () {
                    if (l_arg.cancel) {
                        $event.stopPropagation();//防止執行row click
                        return;
                    }
                    //將結果回傳給主視窗
                    /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function () {
                        if (!$scope.mScope.$$phase) {
                            $scope.mScope.$apply();
                        }
                        hideQuModal();
                    });
                    $scope.mScope.$broadcast("quModalCallbacked", l_arg);
                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }
                });
                $scope.$broadcast("quModalCallbacking", l_arg);
                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            doGetMultiRow: function ($scope, $event) {
                var l_arg = this.newArg_Callback($scope);
                l_arg.rows = $scope.gridMaster.selectedItems;
                /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function () {
                    if (l_arg.cancel) {
                        $event.stopPropagation();//防止執行row click
                        return;
                    }
                    //將結果回傳給主視窗
                    /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function () {
                        if (!$scope.mScope.$$phase) {
                            $scope.mScope.$apply();
                        }
                        hideQuModal();
                    });
                    $scope.mScope.$broadcast("quModalCallbacked", l_arg);
                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }
                });
                $scope.$broadcast("quModalCallbacking", l_arg);
                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            doModalClose: function ($scope, $event) {
                var l_arg = this.newArg_Callback($scope);
                l_arg.name = "";
                //決定參數
                $scope.$broadcast("quModalCloseing", l_arg);
                if (l_arg.cancel) {
                    $event.stopPropagation();//防止執行row click
                    return;
                }
                //將結果回傳給主視窗
                $scope.mScope.$broadcast("quModalCloseed", l_arg);
                if (!$scope.mScope.$$phase) {
                    $scope.mScope.$apply();
                }
                hideQuModal();
                $event.stopPropagation();//防止執行row click
            },
            //Grid Select/CheckBox Value Change
            onCellSelectChanged2: function ($scope, e, a_gridId, a_Row, a_srcField) {
                if ($scope.master == null) return false;
                var l_index = -1;
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        l_index = i;
                        break;
                    }
                }
                //if (l_index == -1) {
                // $window.alert('執行isRequired_D時傳入a_gridId找不到對應DetailGrid！');
                //  return false;
                //}
                //執行[Grid Cell欄位值改變]事件 cellChanged----------------
                var l_arg2 = new Object();
                //var l_id = a_gridId+'_'+a_srcField+'_'+{{$parent.$index}};
                //l_arg2.sender = 
                l_arg2.index = l_index;
                l_arg2.oldRow = a_Row;
                l_arg2.fieldName = a_srcField;
                l_arg2.oldValue = $scope.oldValue;
                l_arg2.newValue = a_Row[a_srcField];
                l_arg2.isValueError = false;
                $scope.$broadcast('cellChanged', l_arg2);
                if (!$scope.$$phase) {
                    $scope.$apply();
                }
                return;
            },
            //Grid Select/CheckBox Value Change
            onCellSelectChanged: function ($scope, e, a_gridId, a_Row, a_srcField) {
                //e=ng-row
                var a_gridId = e.$parent.$parent.gridId;
                var l_index = -1;
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        l_index = i;
                        break;
                    }
                }
                //if (l_index == -1) {
                // $window.alert('執行isRequired_D時傳入a_gridId找不到對應DetailGrid！');
                //  return false;
                //}
                //執行[Grid Cell欄位值改變]事件 cellChanged----------------
                var l_arg2 = new Object();
                var l_id = a_gridId + '_' + e.col.field + '_' + e.$index;
                l_arg2.sender = $('#' + l_id);
                l_arg2.index = l_index;
                l_arg2.oldRow = e.row.entity;
                l_arg2.fieldName = e.col.field;
                l_arg2.newValue = l_arg2.oldRow[l_arg2.fieldName];
                //ng-change只有change時會觸發，故以下判斷會有問題
                //if (nvl(l_arg2.newValue, '') == nvl($scope.oldValue, ''))
                //{ return; }
                l_arg2.oldValue = $scope.oldValue;
                l_arg2.scope = e.$parent;
                l_arg2.isValueError = false;
                $scope.$broadcast('cellChanged', l_arg2);
                if (!$scope.$$phase) {
                    $scope.$apply();
                }
                return;
            },
            //Grid Cell離開事件，同onBlur, ng-gird大量資料時onBlur取用newValue有問題，建議使用onChangeGridCell
            onNgGridEventEndCellEdit: function ($scope, e) {
                //取得row
                var a_gridId = e.targetScope.$parent.$parent.gridId;
                var l_index = -1;
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        l_index = i;
                        break;
                    }
                }
                //  if (l_index == -1) {
                //      return;
                //  }
                //執行[Grid Cell欄位值改變]事件 cellChanged----------------
                var l_arg2 = new Object();
                var l_id = a_gridId + '_' + e.targetScope.col.field + '_' + e.targetScope.$parent.$index;
                l_arg2.sender = $('#' + l_id);
                l_arg2.index = l_index;
                l_arg2.oldRow = e.targetScope.row.entity;
                l_arg2.fieldName = e.targetScope.col.field;
                //以下取用newValue有問題
                // l_arg2.newValue = l_arg2.oldRow[l_arg2.fieldName];
                l_arg2.newValue = l_arg2.sender.val();
                if (nvl(l_arg2.newValue, '') == nvl($scope.oldValue, '')) {
                    //$log.log('oldValue =  newValue');
                    //$log.log('newValue' + l_arg2.newValue.toString());
                    //$log.log('oldValue' + $scope.oldValue.toString());
                    return;
                }
                l_arg2.oldValue = $scope.oldValue;
                l_arg2.scope = e.targetScope;
                $(l_arg2.sender).removeAttr("ValueError");
                //$broadcast
                $scope.$broadcast('cellChanged', l_arg2);
                if (!$scope.$$phase) {
                    $scope.$apply();
                }
                return;
            },
            //未使用，Grid Cell離開事件，同onBlur, ng-gird大量資料時onBlur取用newValue有問題，建議使用onChangeGridCell
            onBlurGridCell: function ($scope, a_grid, a_row_Entity, a_col_Name, a_value, e) {
                //取得row
                var l_gridId = a_grid.gridId;
                var l_index = -1;
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == l_gridId) {
                        l_index = i;
                        break;
                    }
                }
                //  if (l_index == -1) {
                //      return;
                //  }
                //執行[Grid Cell欄位值改變]事件 cellChanged----------------
                var l_arg2 = new Object();
                //var l_id = a_gridId + '_' + a_col_Name + '_' + a_index;
                l_arg2.sender = e.delegateTarget;//$('#' + l_id);
                l_arg2.index = l_index;
                l_arg2.oldRow = a_row_Entity;
                l_arg2.fieldName = a_col_Name;
                l_arg2.newValue = l_arg2.oldRow[l_arg2.fieldName]; //a_value; //e.delegateTarget.value;
                //$log.log('target' + e.delegateTarget.id);
                //l_arg2.newValue = a_value;
                if (nvl(l_arg2.newValue, '') == nvl($scope.oldValue, '')) {
                    $log.log('oldValue =  newValue');
                    $log.log('GOO_NO =' + a_row_Entity['GOO_NO'].toString());
                    $log.log('newValue' + l_arg2.newValue.toString());
                    $log.log('targetValue' + e.delegateTarget.value.toString());
                    $log.log('oldValue' + $scope.oldValue.toString());
                    return;
                }
                l_arg2.oldValue = $scope.oldValue;
                l_arg2.scope = a_grid;
                $(l_arg2.sender).removeAttr("ValueError");
                //$broadcast
                $scope.$broadcast('cellChanged', l_arg2);
                return;
            },
            //Grid Cell Change事件，因ng-gird大量資料時onBlur取用newValue有問題，建議使用onChangeGridCell
            onChangeGridCell: function ($scope, a_grid, a_row_Entity, a_col_Name, a_value) {
                //取得row
                var l_gridId = a_grid.gridId;
                var l_index = -1;
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == l_gridId) {
                        l_index = i;
                        break;
                    }
                }
                //執行[Grid Cell欄位值改變]事件 cellChanging----------------
                var l_arg2 = new Object();
                l_arg2.index = l_index;
                l_arg2.oldRow = a_row_Entity;
                l_arg2.fieldName = a_col_Name;
                l_arg2.newValue = a_value;
                l_arg2.oldValue = $scope.oldValue;
                l_arg2.scope = a_grid;
                $(l_arg2.sender).removeAttr("ValueError");
                //$broadcast
                $scope.$broadcast('cellChanging', l_arg2);
                return;
            },
            //Grid Cell onChange事件, 修正GridCell問題
            onChangeGridCell_Fix: function ($scope, a_row_Entity, a_col_Name, a_value) {
                //取得row
                a_row_Entity[a_col_Name] = a_value;
                $log.log('change=' + a_row_Entity['GOO_NO'] + '=' + a_value.toString());
            },
            //Grid Cell離開事件，同onBlur
            clearDetailSelected: function ($scope, a_index) {
                //clear selected
                $scope.gridDetails[a_index].selectAll(false);
                var l_gridId = $scope.gridDetails[a_index].ngGrid.gridId;
                unCheckGridAllSelected(l_gridId);
            },
            findGridDetail: function ($scope, a_gridId) {
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        return $scope.gridDetails[i];
                    }
                }
                return null;
            },
            findGridDetailIndex: function ($scope, a_gridId) {
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        return $scope.gridDetails[i].dataIndex;
                    }
                }
                return -i;
            },
            //--移到第一筆
            doGoFirst: function ($scope, e) {
                //警告是否存檔
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    if ($scope.masterData == null) return;
                    if ($scope.masterData.length == 0) return;
                    var l_index = 0;
                    $scope.gridMaster.selectItem(l_index, true);
                    if ($scope.panelGridMaster != null) {
                        $scope.panelGridMaster.selectItem(l_index, true);
                    }
                    $scope.doEdit($scope.masterData[l_index]);
                });
            },
            //--移到上一筆
            doGoPrior: function ($scope, e) {
                //警告是否存檔
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    if ($scope.masterData == null) return;
                    if ($scope.masterData.length == 0) return;
                    var l_row = $scope.editRow;
                    var l_rowId = l_row["ROWSEQ"];
                    var l_index = indexOfRowId(l_rowId, $scope.masterData);
                    l_index = l_index - 1;
                    if (l_index < 0) { l_index = 0 }
                    $scope.gridMaster.selectItem(l_index, true);
                    if ($scope.panelGridMaster != null) {
                        $scope.panelGridMaster.selectItem(l_index, true);
                    }
                    $scope.doEdit($scope.masterData[l_index]);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });

            },
            //--移到下一筆
            doGoNext: function ($scope, e) {
                //警告是否存檔
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    if ($scope.masterData == null) return;
                    if ($scope.masterData.length == 0) return;
                    var l_row = $scope.editRow;
                    var l_rowId = l_row["ROWSEQ"];
                    var l_index = indexOfRowId(l_rowId, $scope.masterData);
                    l_index = l_index + 1;
                    if (l_index > $scope.masterData.length - 1) { l_index = $scope.masterData.length - 1 }
                    $scope.gridMaster.selectItem(l_index, true);
                    if ($scope.panelGridMaster != null) {
                        $scope.panelGridMaster.selectItem(l_index, true);
                    }
                    $scope.doEdit($scope.masterData[l_index]);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });
            },
            //--移到最後一筆
            doGoLast: function ($scope, e) {
                //警告是否存檔
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    if ($scope.masterData == null) return;
                    if ($scope.masterData.length == 0) return;
                    var l_index = $scope.masterData.length - 1;
                    $scope.gridMaster.selectItem(l_index, true);
                    if ($scope.panelGridMaster != null) {
                        $scope.panelGridMaster.selectItem(l_index, true);
                    }
                    $scope.doEdit($scope.masterData[l_index]);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });
            },
            //--取消目前選取狀態(等同返回效果)
            //--MS版面專用
            doCancel: function ($scope, e) {
                //警告是否存檔
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    $scope.gridMaster.selectAll(false);
                    $scope.setStatus(ksiEnum.status.browse);
                    $scope.doClearDetail($scope);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });
            },
            //--批次處理doBatchOK ----批次處理 Resource.action([parameters], postData, [success], [error])
            doBatchOK: function ($scope) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }
                //執行確定前事件 batchOKing ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;

                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                               若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function (data) {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }
                    //
                    $scope.loading = true;
                    ksiServer.batchOK({ controller: $scope.progApi }, $scope.master.searchData,
                        //success
                        function (a_data) {
                            $scope.loading = false;
                            //取得執行批次處理結果 batchOKed---------------
                            var l_arg = new Object();
                            l_arg.isShowMessage = true;
                            l_arg.message = '';
                            l_arg.oldRow = a_data;
                            $scope.$broadcast('batchOKed', l_arg);
                            if (l_arg.message == '')
                                /*作業完成！*/
                                l_arg.message = ksijsLocalized.angular.doBatchOKMsg;
                            if (l_arg.isShowMessage)
                                swal(l_arg.message, '', 'success').catch(swal.noop);
                        },
                        //error
                        function (a_err) {
                            $scope.loading = false;
                            /*作業失敗！*/
                            $scope.error = ksijsLocalized.angular.doBatchErrorMsg + '\n' + a_err.data;
                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                            }
                        });
                });

                $scope.$broadcast('batchOKing', l_arg);
                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            //--上傳檔案doUpload 
            doUpload: function ($scope) {
                //執行確定前事件 uploading ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                l_arg.files = [];
                $scope.$broadcast('uploading', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }
                if (l_arg.files.length == 0) {
                    /*請選擇檔案以供上傳！*/
                    swal(ksijsLocalized.angular.doUploadMsg, '', 'warning').catch(swal.noop);
                    return;
                }
                var l_fd = new FormData();
                angular.forEach(l_arg.files, function (a_fileName) {
                    l_fd.append('file', a_fileName);
                });
                //
                $scope.loading = true;
                $http.post('/api/UpLoad/UpLoadFile', l_fd,
                    {
                        transformRequest: angular.identity,
                        headers: { 'Content-Type': undefined }
                    })
                    .then(
                        function (a_data) {
                            $scope.loading = false;
                            //取得執行批次處理結果 uploaded---------------
                            var l_arg = new Object();
                            l_arg.files = a_data;
                            l_arg.isShowMessage = true;
                            l_arg.message = '';
                            $scope.$broadcast('uploaded', l_arg);
                            if (l_arg.message == '')
                                /*上傳作業完成！*/
                                l_arg.message = ksijsLocalized.angular.doUploadOKMsg;
                            if (l_arg.isShowMessage)
                                swal(l_arg.message, '', 'success').catch(swal.noop);
                        }
                        , function (a_err) {
                            $scope.loading = false;
                            /*上傳作業失敗！*/
                            $scope.error = ksijsLocalized.angular.doUploadErrorMsg + '\n' + a_err.data.ExceptionMessage;
                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                            }
                        }
                    );
                return;
                // myServer.uploadFile({}, l_fd,
                // //success
                // function (a_data) {
                //     $scope.loading = false;
                //     //取得執行批次處理結果 uploaded---------------
                //     var l_arg = new Object();
                //     l_arg.files = a_data;
                //     l_arg.message = '';
                //     $scope.$broadcast('uploaded', l_arg);
                //     if (l_arg.message == '')
                //         l_arg.message = '上傳作業完成！';
                //     $window.alert(l_arg.message);
                // },
                // //error
                //  function (a_err) {
                //      $scope.loading = false;
                //      $scope.error = '上傳作業失敗! ' + '\n' + a_err.data;
                //      if (typeof a_err.data != 'undefined') {
                //          if ($scope.isShowErrorMessage) swal($scope.error,'','error');
                //      }
                //  }
                // );
            },
            doMasterUpload: function ($scope) {
                //執行確定前事件 masteruploading ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                l_arg.files = [];
                $scope.$broadcast('masteruploading', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message).catch(swal.noop);
                    return;
                }
                if (l_arg.files.length == 0) {
                    /*請選擇檔案以供上傳！*/
                    swal(ksijsLocalized.angular.doUploadMsg, '', 'warning').catch(swal.noop);
                    return;
                }
                var l_fd = new FormData();
                angular.forEach(l_arg.files, function (a_fileName) {
                    l_fd.append('file', a_fileName);
                });
                //
                $scope.loading = true;
                $http.post('/api/UpLoad/UpLoadFile', l_fd,
                    {
                        transformRequest: angular.identity,
                        headers: { 'Content-Type': undefined }
                    })
                    .then(
                        function (a_data) {
                            $scope.loading = false;
                            //取得執行批次處理結果 uploaded---------------
                            var l_arg = new Object();
                            l_arg.files = a_data;
                            l_arg.isShowMessage = true;
                            l_arg.message = '';
                            $scope.$broadcast('masteruploaded', l_arg);
                            if (l_arg.message == '')
                                /*上傳作業完成！*/
                                l_arg.message = ksijsLocalized.angular.doUploadOKMsg;
                            if (l_arg.isShowMessage)
                                swal(l_arg.message, '', 'success').catch(swal.noop);
                        }
                        , function (a_err) {
                            $scope.loading = false;
                            /*上傳作業失敗！*/
                            $scope.error = ksijsLocalized.angular.doUploadErrorMsg + '\n' + a_err.data;
                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                            }
                        }
                    );
                return;
                //myServer.uploadFile({}, l_fd,
                ////success
                //function (a_data) {
                //    $scope.loading = false;
                //    //取得執行批次處理結果 detailuploaded---------------
                //    var l_arg = new Object();
                //    l_arg.files = a_data;
                //    l_arg.message = '';
                //    $scope.$broadcast('masterloaded', l_arg);
                //    if (l_arg.message == '')
                //        l_arg.message = '上傳作業完成！';
                //    $window.alert(l_arg.message);
                //},
                ////error
                // function (a_err) {
                //     $scope.loading = false;
                //     $scope.error = '上傳作業失敗! ' + '\n' + a_err.data;
                //     if ($scope.isShowErrorMessage) swal($scope.error,'','error');
                // }
                //);
            },
            doImpMasterXLS: function ($scope) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }

                //執行確定前事件 impMasterXLSing ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                $scope.$broadcast('impMasterXLSing', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }



                $scope.loading = true;
                ksiServer.impMasterXLS({ controller: $scope.progApi }, $scope.master.searchData,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        //----
                        //angular.copy($scope.detailsData, $scope.detailsData_old);
                        //$scope.detailsData[a_index] = [];
                        //$scope.curRowId_D[a_index] = 0;
                        //for (var i = 0; i < a_data.ROWS.length; i++) {
                        //    $scope.detailsData[a_index].push(a_data.ROWS[i.toString()]);

                        //}
                        //----
                        //取得執行批次處理結果 impMasterXLSed---------------
                        var l_arg = new Object();
                        l_arg.isShowMessage = true;
                        l_arg.message = '';
                        l_arg.result = a_data;
                        $scope.$broadcast('impMasterXLSed', l_arg);
                        if (l_arg.message == '')
                            /*作業完成！*/
                            l_arg.message = ksijsLocalized.angular.doBatchOKMsg;
                        if (l_arg.isShowMessage)
                            swal(l_arg.message, '', 'success').catch(swal.noop);
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        $scope.error = ksijsLocalized.angular.doBatchErrorMsg + '\n' + a_err.data;

                        /*作業失敗！*/
                        var l_arg = new Object();
                        l_arg.error = a_err;
                        l_arg.msg = $scope.error;
                        l_arg.isShowMessage = true;
                        $scope.$broadcast('impMasterXLS_error', l_arg);

                        if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                    }
                );
            },
            //--上傳檔案doDetailUpload 
            doDetailUpload: function ($scope, a_index) {
                //執行確定前事件 detailuploading ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                l_arg.files = [];
                l_arg.index = a_index;
                $scope.$broadcast('detailuploading', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }
                if (l_arg.files.length == 0) {
                    /*請選擇檔案以供上傳！*/
                    swal(ksijsLocalized.angular.doUploadMsg, '', 'warning').catch(swal.noop);
                    return;
                }
                var l_fd = new FormData();
                angular.forEach(l_arg.files, function (a_fileName) {
                    l_fd.append('file', a_fileName);
                });
                //
                $scope.loading = true;
                $http.post('/api/UpLoad/UpLoadFile', l_fd,
                    {
                        transformRequest: angular.identity,
                        headers: { 'Content-Type': undefined }
                    })
                    .then(
                        function (a_data) {
                            $scope.loading = false;
                            //取得執行批次處理結果 uploaded---------------
                            var l_arg = new Object();
                            l_arg.files = a_data;
                            l_arg.isShowMessage = true;
                            l_arg.message = '';
                            l_arg.index = a_index;
                            $scope.$broadcast('detailuploaded', l_arg);
                            if (l_arg.message == '')
                                /*上傳作業完成！*/
                                l_arg.message = ksijsLocalized.angular.doUploadOKMsg;
                            if (l_arg.isShowMessage)
                                swal(l_arg.message, '', 'success').catch(swal.noop);
                        }
                        ,function (a_err) {
                            $scope.loading = false;
                            /*上傳作業失敗！*/
                            $scope.error = ksijsLocalized.angular.doUploadErrorMsg + '\n' + a_err.data.ExceptionMessage;
                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                            }
                        }
                    );
                return;
                //myServer.uploadFile({}, l_fd,
                ////success
                //function (a_data) {
                //    $scope.loading = false;
                //    //取得執行批次處理結果 detailuploaded---------------
                //    var l_arg = new Object();
                //    l_arg.files = a_data;
                //    l_arg.message = '';
                //    l_arg.index = a_index;
                //    $scope.$broadcast('detailuploaded', l_arg);
                //    if (l_arg.message == '')
                //        l_arg.message = '上傳作業完成！';
                //    $window.alert(l_arg.message);
                //},
                ////error
                // function (a_err) {
                //     $scope.loading = false;
                //     $scope.error = '上傳作業失敗! ' + '\n' + a_err.data;
                //     if($scope.isShowErrorMessage) swal($scope.error,'','error');
                // }
                //);
            },
            doImpDetailXLS: function ($scope, a_index) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }

                ////產生異動資料 delta ---------------
                //var l_delta = newDeltaMD();
                ////單檔
                //$scope.masterDelta.oldRow = null;
                //$scope.masterDelta.newRow = $scope.editRow;
                //l_delta.masterRow = $scope.masterDelta;
                ////明細檔
                //if ($scope.details.length > 0) {
                //    for (var i = 0; i < $scope.details.length; i++) {
                //        var l_deltaDetail = new newDeltaDetail();
                //        l_deltaDetail.id = i.toString();
                //        for (var j = 0; j < $scope.detailsData[i].length; j++) {
                //            var l_deltaRow = newDeltaRow();
                //            l_deltaRow.newRow = $scope.detailsData[i][j];
                //            l_deltaDetail.rows.push(l_deltaRow);
                //        }
                //        l_delta.details.push(l_deltaDetail);
                //    }
                //}


                //執行確定前事件 impDetailXLSing ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                l_arg.index = a_index;
                $scope.$broadcast('impDetailXLSing', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }



                $scope.loading = true;
                ksiServer.impDetailXLS({ controller: $scope.progApi }, $scope.master.searchData,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        //----
                        $scope.curRowId_D[a_index] = 0;
                        for (var i = 0; i < a_data.ROWS.length; i++) {
                            $scope.detailsData[a_index].push(a_data.ROWS[i.toString()]);
                        }
                        //----
                        //取得執行批次處理結果 impDetailXLSed---------------
                        var l_arg = new Object();
                        l_arg.isShowMessage = true;
                        l_arg.message = '';
                        l_arg.result = a_data;
                        l_arg.index = a_index;
                        $scope.$broadcast('impDetailXLSed', l_arg);
                        if (l_arg.message == '')
                            /*作業完成！*/
                            l_arg.message = ksijsLocalized.angular.doBatchOKMsg
                        if (l_arg.isShowMessage)
                            swal(l_arg.message, '', 'success').catch(swal.noop);
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        $scope.error = ksijsLocalized.angular.doBatchErrorMsg + '\n' + a_err.data;

                        /*作業失敗！*/
                        var l_arg = new Object();
                        l_arg.error = a_err;
                        l_arg.msg = $scope.error;
                        l_arg.isShowMessage = true;
                        $scope.$broadcast('impMasterXLS_error', l_arg);

                        if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                    }
                );
            },
            //匯出明細Excel檔案
            doExpDetailTemplate: function ($scope, a_index) {
                var l_arg = new Object();
                $scope.$broadcast('expDetailTemplateing', l_arg);
                $scope.loading = true;
                ksiServer.expDetailTemplate({ controller: $scope.progApi, a_index: a_index }, a_index,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        //執行[匯出明細Excel檔案]後事件 expXLS_Ded ---------------
                        var l_arg = new Object();
                        l_arg.fileName = a_data.FileName;
                        l_arg.saveName = a_data.SaveName;
                        $scope.$broadcast('expDetailTemplateed', l_arg);
                        location.href = '/api/apiSys/getFile?FileName=' + l_arg.fileName + "&SaveName=" + l_arg.saveName;
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        /*匯出明細Excel檔案時發生錯誤！*/
                        $scope.error = ksijsLocalized.angular.doExpDetailTemplateMsg  + '\n' + a_err.data;
                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                        }
                    }
                );
            },
            //子查詢關閉
            doCloseModal: function ($scope, $event) {
                //子查詢關閉，將form設定為未修改狀態
                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                var l_arg = new Object();
                l_arg.sender = $scope.progNo.toUpperCase();
                //將結果回傳給主視窗
                $scope.mScope.$broadcast("quModalClosed", l_arg);
                if (!$scope.mScope.$$phase) {
                    $scope.mScope.$apply();
                }
                hideQuModal();
                $event.stopPropagation();//防止執行row click
            },

            //多國語系
            i18n: function ($scope, a_obj, a_TW_NA) {
                if (typeof $scope.dicDATA == 'undefined') {
                    return a_TW_NA;
                }
                else {
                    if ($scope.dicDATA.length > 0) {
                        var n_COL_NA = ""; var l_find = false;
                        for (var i = 0; i < $scope.dicDATA.length; i++) {
                            if ($scope.dicDATA[i].OBJ_ID.toUpperCase() == a_obj.toUpperCase()) {
                                n_COL_NA = $scope.dicDATA[i].COL_NA;
                                l_find = true;
                                break;
                            }
                        }
                        if (!l_find) {
                            n_COL_NA = a_TW_NA;
                            //避免讀取太慢，改為非同步
                            $timeout(function () {
                                var l_delta = newDeltaQuOther();
                                l_delta.name = "DICM3";     //指定那一個查詢
                                l_delta.oldRow.OBJ_ID = a_obj; //查詢參數OBJ_ID的值
                                l_delta.oldRow.PROG_NO = $scope.progNo; //查詢參數PROG_NO的值
                                l_delta.oldRow.PROG_ID = nvl($window._Prog_Id, '0'); //查詢參數PROG_ID的值
                                l_delta.oldRow.TW_NA = a_TW_NA;
                                var l_dr = findRow($scope.dicTemp, 'KEY', a_obj);
                                if (l_dr == null) {
                                    var l_obj = new Object();
                                    l_obj['KEY'] = a_obj;
                                    l_obj['VALUE'] = a_obj;
                                    $scope.dicTemp.push(l_obj);
                                    $scope.doQuOtherByUrl('apiIndex', l_delta).then(function (a_result) {
                                        // success
                                        var l_DICM3 = a_result.DICM3;
                                        //$scope.cache[i] = (l_DICM3[0]["COL_NA"]);
                                        var l_dr2 = findRow($scope.dicTemp, 'KEY', a_obj);
                                        l_dr2['VALUE'] = l_DICM3[0]["COL_NA"];
                                        return l_DICM3[0]["COL_NA"];
                                    });
                                }
                                else {
                                    //var i = $scope.Dic.indexOf(a_obj);
                                    //return $scope.cache[i];
                                    //var l_dr = findRow($scope.dicTemp, 'KEY', a_obj);
                                    return l_dr['VALUE'];
                                }
                            }, 100);
                        }
                        return n_COL_NA;
                    }
                    //insert into mkfdicm3
                    else {
                        if (isEmpty(a_obj)) {
                            return a_TW_NA;
                        }
                        else {
                            var l_delta = newDeltaQuOther();
                            l_delta.name = "DICM3";     //指定那一個查詢
                            l_delta.oldRow.OBJ_ID = a_obj; //查詢參數OBJ_ID的值
                            l_delta.oldRow.PROG_NO = $scope.progNo; //查詢參數PROG_NO的值
                            l_delta.oldRow.PROG_ID = nvl($window._Prog_Id, '0'); //查詢參數PROG_ID的值
                            l_delta.oldRow.TW_NA = a_TW_NA;
                            var l_dr = findRow($scope.dicTemp, 'KEY', a_obj);
                            if (l_dr == null) {
                                var l_obj = new Object();
                                l_obj['KEY'] = a_obj;
                                l_obj['VALUE'] = a_obj;
                                $scope.dicTemp.push(l_obj);
                                $scope.doQuOtherByUrl('apiIndex', l_delta).then(function (a_result) {
                                    // success
                                    var l_DICM3 = a_result.DICM3;
                                    //$scope.cache[i] = (l_DICM3[0]["COL_NA"]);
                                    var l_dr2 = findRow($scope.dicTemp, 'KEY', a_obj);
                                    l_dr2['VALUE'] = l_DICM3[0]["COL_NA"];
                                    return l_DICM3[0]["COL_NA"];
                                });
                            }
                            else {
                                //var i = $scope.Dic.indexOf(a_obj);
                                //return $scope.cache[i];
                                //var l_dr = findRow($scope.dicTemp, 'KEY', a_obj);
                                return l_dr['VALUE'];
                            }
                        }
                    }
                }
            },
            //重置Grid Column Header(多語系)
            setI18nGrid_One: function ($scope, a_grid, a_lang, a_alias) {
                var l_lang_grid = a_lang.toLowerCase();
                a_grid.i18n = l_lang_grid;
                if (a_grid.$gridScope != null) {
                    var l_columns = a_grid.$gridScope.columns;
                    angular.forEach(l_columns, function (a_col) {
                        //a_col.displayName = a_col.displayName + 'a';
                        var l_col_na = $scope.i18n(a_alias + nvl(a_col.field, a_col.displayName), a_col.displayName);
                        a_col.displayName = nvl(l_col_na, a_col.displayName);
                    })
                }
            },
            //重置Grid Column Header(多語系)
            setI18nGrid: function ($scope, a_lang) {
                this.setI18nGrid_One($scope, $scope.gridMaster, a_lang, 'gm');
                //detail
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    this.setI18nGrid_One($scope, $scope.gridDetails[i], a_lang, 'g' + parseInt(i));
                }
                return;
                // if ($scope.gridMaster.$gridScope != null) {
                //     var l_columns = $scope.gridMaster.$gridScope.columns;
                //     angular.forEach(l_columns, function (a_col) {
                //         //a_col.displayName = a_col.displayName + 'a';
                //         var l_col_na = $scope.i18n('gm' + a_col.field, a_lang, a_col.displayName);
                //         a_col.displayName = nvl(l_col_na, a_col.displayName);
                //     })
                // }
            },
            //開啟說明視窗
            openManualModal: function ($scope) {
                var myModal = new bootstrap.Modal(document.getElementById('manualModal'));
                myModal.show();
                //$("#manualModal").modal({
                //    backdrop: true,
                //    keyboard: true,
                //});
            }
        } //-- end return
    }])

    .filter('propsFilter', function () {
        return function (items, props) {
            var out = [];

            if (angular.isArray(items)) {
                var keys = Object.keys(props);

                items.forEach(function (item) {
                    var itemMatches = false;

                    for (var i = 0; i < keys.length; i++) {
                        var prop = keys[i];
                        var text = props[prop].toLowerCase();
                        var target = item[prop];
                        if (!target) {
                            target = "";
                        }
                        if (target.toString().toLowerCase().indexOf(text) !== -1) {
                            itemMatches = true;
                            break;
                        }
                    }

                    if (itemMatches) {
                        out.push(item);
                    }
                });
            } else {
                // Let the output be the input untouched
                out = items;
            }

            return out;
        };
    })

    //金額格式並不顯示小數0 if 123.40 => 123.4 , 123.00 => 123
    .filter('decimalMoney', ['$filter', function ($filter) {
        return function (str) {
            var countDecimals = 0;
            if (!isNaN(str)) countDecimals = Number(str).countDecimals();
            return $filter('number')(str, countDecimals);
        }
    }]);//--end
