(function ($) {
    // Register autoRefresh plugin
    $.fn.dataTable.AutoRefresh = function (api, options) {
        options = $.extend({
            enabled: false,
            interval: 10000
        }, options);

        let refreshIntervalId = null;
        let ajaxInProgress = false;

        const executeAjaxRequest = function () {
            if (!ajaxInProgress) {
                ajaxInProgress = true;
                api.ajax.reload(function (json) {
                    ajaxInProgress = false;
                }, false);
            }
        };

        const startAutoRefresh = function () {
            if (refreshIntervalId === null) {
                refreshIntervalId = setInterval(executeAjaxRequest, options.interval);
            }
        };

        const stopAutoRefresh = function () {
            if (refreshIntervalId !== null) {
                clearInterval(refreshIntervalId);
                refreshIntervalId = null;
            }
        };

        if (options.enabled) {
            startAutoRefresh();
        }

        return {
            start: startAutoRefresh,
            stop: stopAutoRefresh
        };
    };

    // DataTables init event
    $(document).on('init.dt', function (e, settings) {
        if (e.namespace !== 'dt' || !settings.oInit.autoRefresh) {
            return;
        }

        const api = new $.fn.dataTable.Api(settings);
        settings.oApi._autoRefresh = $.fn.dataTable.AutoRefresh(api, settings);
    });
})(jQuery);
