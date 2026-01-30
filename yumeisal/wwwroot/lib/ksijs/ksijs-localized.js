/*
* Ksijs Localized JavaScript
*
* @版本:v1.0.0
* @更新日期:
* @說明:
*       多語系檔 GetResourceValue(P_language)
*       'language' : R.ksijsLocalized["P_language"],
*/

'use strict';

var ksijsLocalized = {
    //共用 縮寫P
    'public': {
        /* 語言編碼 zh-TW */
        'language': R.ksijsLocalized["P_language"],
        /*確定*/
        'swalConfirmButtonText': R.ksijsLocalized["P_swalConfirmButtonText"],
        /*取消*/
        'swalCancelButtonText': R.ksijsLocalized["P_swalCancelButtonText"]
    },

    //ksijs-common 縮寫 Co
    'common': {
        /*載入參數檔必須為物件型別*/
        'configIsNotObjectMsg': R.ksijsLocalized["Co_configIsNotObjectMsg"],
        /*執行getRowByField時a_srcRows[0][{0}]為undefined {1}*/
        'getRowByFieldMsg': R.ksijsLocalized["Co_getRowByFieldMsg"],
        /*執行indexOfRowId時a_srcRows[0]['ROWSEQ']為undefined {0}*/
        'indexOfRowIdMsg': R.ksijsLocalized["Co_indexOfRowIdMsg"],
        /*執行getMaxRowId時a_srcRows[0]['ROWSEQ']為undefined {0}*/
        'getMaxRowIdUdfMsg': R.ksijsLocalized["Co_getMaxRowIdUdfMsg"],
        /*執行getMaxRowId時a_srcRows[0]['ROWSEQ']為null {0}*/
        'getMaxRowIdNullMsg': R.ksijsLocalized["Co_getMaxRowIdNullMsg"],
        /*執行setNewRowId時a_row為null {0}*/
        'setNewRowIdMsg1': R.ksijsLocalized["Co_setNewRowIdMsg1"],
        /*執行setNewRowId時a_srcRows為null {0}*/
        'setNewRowIdMsg2': R.ksijsLocalized["Co_setNewRowIdMsg2"],
        /*執行nvl時a_newValue未定義！*/
        'nvlMsg': R.ksijsLocalized["Co_nvlMsg"],
        /*執行findRow時a_SrcArr未定義！*/
        'findRowMsg': R.ksijsLocalized["Co_findRowMsg"],
        /*找不到masterForm請修正程式！*/
        'setFocusFirstMsg1': R.ksijsLocalized["Co_setFocusFirstMsg1"],
        /*找不到searchForm請修正程式！*/
        'setFocusFirstMsg2': R.ksijsLocalized["Co_setFocusFirstMsg2"]
    },

    //ksijs-angular 縮寫An
    'angular': {
        /*〔資料已修改〕尚未儲存！仍要繼續嗎？*/
        'ifDirtyAndGoMsg': R.ksijsLocalized["An_ifDirtyAndGoMsg"],
        /*複*/
        'detailGridCopy': R.ksijsLocalized["An_detailGridCopy"],
        /*刪*/
        'detailGridDelete': R.ksijsLocalized["An_detailGridDelete"],
        /*載入程式初始設定時發生錯誤!*/
        'serverInitErrorMsg': R.ksijsLocalized["An_serverInitErrorMsg"],
        /*請輸入紅色必填欄位！*/
        'requiredFieldMsg': R.ksijsLocalized["An_requiredFieldMsg"],
        /*紅色欄位日期錯誤，請修正！*/
        'dateFieldErrorMsg': R.ksijsLocalized["An_dateFieldErrorMsg"],
        /*紅色欄位錯誤，請修正！*/
        'fieldErrorMsg': R.ksijsLocalized["An_fieldErrorMsg"],
        /*查詢資料時發生錯誤！*/
        'doSearchErrorMsg': R.ksijsLocalized["An_doSearchErrorMsg"],
        /*存檔成功！*/
        'doSaveSuccessMsg': R.ksijsLocalized["An_doSaveSuccessMsg"],
        /*主鍵值*/
        'doSavePrimaryKey': R.ksijsLocalized["An_doSavePrimaryKey"],
        /*新增資料時發生錯誤！*/
        'doSaveInsertErrorMsg': R.ksijsLocalized["An_doSaveInsertErrorMsg"],
        /*修改資料時發生錯誤！*/
        'doSaveEditErrorMsg': R.ksijsLocalized["An_doSaveEditErrorMsg"],
        /*〔批次儲存〕資料時發生錯誤！*/
        'doBatchSaveErrorMsg': R.ksijsLocalized["An_doBatchSaveErrorMsg"],
        /*無資料可供刪除！*/
        'doDeleteNoDataMsg': R.ksijsLocalized["An_doDeleteNoDataMsg"],
        /*資料已刪除！*/
        'doDeletedMsg': R.ksijsLocalized["An_doDeletedMsg"],
        /*刪除資料時發生錯誤！*/
        'doDeleteErrorMsg': R.ksijsLocalized["An_doDeleteErrorMsg"],
        /*載入明細資料時發生錯誤！*/
        'doRefreshDetailErrorMsg': R.ksijsLocalized["An_doRefreshDetailErrorMsg"],
        /*刷新下拉資料時發生錯誤！*/
        'doRefreshOpDataErrorMsg': R.ksijsLocalized["An_doRefreshOpDataErrorMsg"],
        /*更新資料時發生錯誤！*/
        'doQuUpdateErrorMsg': R.ksijsLocalized["An_doQuUpdateErrorMsg"],
        /*匯出Excel檔案時發生錯誤！*/
        'doExpXLSErrorMsg': R.ksijsLocalized["An_doExpXLSErrorMsg"],
        /*匯出明細Excel檔案時發生錯誤！*/
        'doExpDetailXLSErrorMsg': R.ksijsLocalized["An_doExpDetailXLSErrorMsg"],
        /*執行列印時發生錯誤！*/
        'doPrintErrorMsg': R.ksijsLocalized["An_doPrintErrorMsg"],
        /*﹝資料已修改﹞尚未儲存！列印時將以已儲存資料為主，仍要繼續嗎？*/
        'doPrintConfirmMsg': R.ksijsLocalized["An_doPrintConfirmMsg"],
        /*執行列印成功事件發生錯誤！*/
        'doPrintedMsg': R.ksijsLocalized["An_doPrintedMsg"],
        /*執行doQumodal時sender={0}尚未在$scope.quModals中定義！*/
        'doQuModalMsg': R.ksijsLocalized["An_doQuModalMsg"],
        /*無資料可供刪除！*/
        'doDelMutiDetailRowMsg': R.ksijsLocalized["An_doDelMutiDetailRowMsg"],
        /*確定刪除多筆資料！*/
        'doDelMutiDetailRowConfirmMsg': R.ksijsLocalized["An_doDelMutiDetailRowConfirmMsg"],
        /*確定刪除資料？*/
        'doRemoveRowMsg': R.ksijsLocalized["An_doRemoveRowMsg"],
        /*選取*/
        'setGridUIMsg': R.ksijsLocalized["An_setGridUIMsg"],
        /*作業完成！*/
        'doBatchOKMsg': R.ksijsLocalized["An_doBatchOKMsg"],
        /*作業失敗！*/
        'doBatchErrorMsg': R.ksijsLocalized["An_doBatchErrorMsg"],
        /*請選擇檔案以供上傳！*/
        'doUploadMsg': R.ksijsLocalized["An_doUploadMsg"],
        /*上傳作業完成！*/
        'doUploadOKMsg': R.ksijsLocalized["An_doUploadOKMsg"],
        /*上傳作業失敗！*/
        'doUploadErrorMsg': R.ksijsLocalized["An_doUploadErrorMsg"],
        /*匯出明細Excel檔案時發生錯誤！*/
        'doExpDetailTemplateMsg': R.ksijsLocalized["An_doExpDetailTemplateMsg"]
        
    },

    //ksijs-angular-directive 縮寫Ad
    'angularDirective': {

    },

    //ksijs-template 縮寫Te
    'template': {

    }
};
