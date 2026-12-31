(function ($) {
    const originalAjax = $.ajax;

    $.ajax = function (options) {
        const defaultOptions = {
            autoRefresh: {
                enabled: false,
                interval: 2000
            }
        };

        const mergedOptions = $.extend(true, {}, defaultOptions, options);

        if (!mergedOptions.autoRefresh.enabled) {
            // If auto-refresh is not enabled, just call the original $.ajax function
            return originalAjax.call($, mergedOptions);
        }

        const autoRefreshHandler = {
            intervalId: null,

            start() {
                // Execute the initial AJAX call immediately
                originalAjax.call($, mergedOptions);

                // Start the auto-refresh interval
                this.intervalId = setInterval(() => {
                    originalAjax.call($, mergedOptions);
                }, mergedOptions.autoRefresh.interval);
            },

            stop() {
                if (this.intervalId) {
                    clearInterval(this.intervalId);
                    this.intervalId = null;
                }
            },

            forceRefresh() {
                originalAjax.call($, mergedOptions);
            },

            isAutoRefreshEnabled() {
                return this.intervalId !== null;
            }
        };

        // Execute the initial AJAX call and start the auto-refresh interval
        autoRefreshHandler.start();

        // Attach start/stop/forceRefresh/isAutoRefreshEnabled functions to the jqXHR object returned by the original $.ajax function
        const jqXHR = originalAjax.call($);
        jqXHR.startAutoRefresh = autoRefreshHandler.start.bind(autoRefreshHandler);
        jqXHR.stopAutoRefresh = autoRefreshHandler.stop.bind(autoRefreshHandler);
        jqXHR.forceRefresh = autoRefreshHandler.forceRefresh.bind(autoRefreshHandler);
        jqXHR.isAutoRefreshEnabled = autoRefreshHandler.isAutoRefreshEnabled.bind(autoRefreshHandler);

        return jqXHR;
    };
})(jQuery);
