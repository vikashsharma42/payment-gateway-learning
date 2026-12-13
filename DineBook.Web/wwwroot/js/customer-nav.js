// Customer navigation layer. HTMX boosts the links and forms of the customer shell and swaps only
// <main>, plus the header and the page's scripts (see _Layout.cshtml: hx-select, hx-select-oob).
// The header and footer stay in place, so navigation feels like an app.
//
// Loaded only on the customer shell (public and customer pages, never Manager, Staff or Admin).
// Pages that need a full load (Cashfree payment pages, ViewData["NoBoost"]) are left to the browser.
// Browser Back and Forward work through HTMX history support. No inline scripts (CSP).
(function () {
    'use strict';

    var body = document.body;
    if (!body || !body.classList.contains('customer-shell') || !window.htmx) {
        return;
    }

    // The CSP allows scripts only from this site. Nothing here needs eval.
    htmx.config.allowEval = false;
    // The header and the page change together, so the page does not need to scroll the target into view.
    htmx.config.scrollIntoViewOnBoost = false;
    // Smooth transitions where the browser supports the View Transitions API. Other browsers swap at once.
    htmx.config.globalViewTransitions = true;
    // Show the server's error pages (404, 500) in place rather than leaving the old page on screen.
    htmx.config.responseHandling = [
        { code: '204', swap: false },
        { code: '[23]..', swap: true },
        { code: '[45]..', swap: true, error: false }
    ];

    var progress = document.getElementById('nav-progress');
    var lastTrigger = null;
    var restoring = false;

    function startProgress() {
        if (!progress) return;
        progress.classList.remove('is-done');
        progress.classList.remove('is-running');
        void progress.offsetWidth; // restart the animation
        progress.classList.add('is-running');
    }

    function finishProgress() {
        if (!progress) return;
        progress.classList.remove('is-running');
        progress.classList.add('is-done');
    }

    // The response is a full HTML page. Read the parts that live outside <main> (toast, celebrate).
    function parseResponse(xhr) {
        if (!xhr || !xhr.responseText) return null;
        try {
            return new DOMParser().parseFromString(xhr.responseText, 'text/html');
        } catch (e) {
            return null;
        }
    }

    function closeOpenModals() {
        var open = document.querySelectorAll('.modal.show');
        for (var i = 0; i < open.length; i++) {
            var instance = window.bootstrap && bootstrap.Modal.getInstance(open[i]);
            if (instance) instance.hide();
        }
    }

    // A response that is not a customer page (another shell, a payment page, a redirect outside the shell)
    // must be loaded as a full page, so its own layout and scripts run.
    body.addEventListener('htmx:beforeSwap', function (event) {
        var xhr = event.detail.xhr;
        if (!xhr) return;
        var html = xhr.responseText || '';
        var isCustomerPage = /<body[^>]*customer-shell/.test(html);
        var needsFullLoad = !isCustomerPage || /<body[^>]*data-no-boost="true"/.test(html);
        if (needsFullLoad && xhr.responseURL) {
            event.detail.shouldSwap = false;
            finishProgress();
            window.location.assign(xhr.responseURL);
        }
    });

    body.addEventListener('htmx:beforeRequest', function (event) {
        lastTrigger = event.detail.elt;
        startProgress();
    });

    body.addEventListener('htmx:afterSettle', function (event) {
        finishProgress();
        closeOpenModals();

        // Move focus to the new page, and scroll to the top, for a link or a form.
        // Back and Forward keep the browser's own scroll position.
        if (!restoring && lastTrigger && (lastTrigger.matches('a, form, button'))) {
            window.scrollTo(0, 0);
            var main = document.getElementById('main');
            if (main) main.focus({ preventScroll: true });
        }
        lastTrigger = null;

        // A toast or celebration set by the server for the page that was just loaded
        var doc = !restoring ? parseResponse(event.detail.xhr) : null;
        if (doc) {
            var host = doc.getElementById('toast-host');
            if (host && host.dataset.toast && window.showToast) {
                try {
                    var toast = JSON.parse(host.dataset.toast);
                    window.showToast(toast.Type, toast.Message);
                } catch (e) {
                    // A malformed toast is ignored; the page itself still shows
                }
            }
            if (doc.body && doc.body.dataset.celebrate === 'true' && window.celebrate) {
                window.celebrate();
            }
        }
    });

    body.addEventListener('htmx:historyRestore', function () {
        // Back and Forward re-use the cached page. Do not repeat its toast or celebration.
        restoring = true;
        setTimeout(function () { restoring = false; }, 0);
    });

    body.addEventListener('htmx:sendError', failed);
    body.addEventListener('htmx:timeout', failed);
    body.addEventListener('htmx:responseError', failed);

    function failed() {
        finishProgress();
        lastTrigger = null;
        if (window.showToast) {
            window.showToast('danger', 'We could not load that page. Check your connection and try again.');
        }
    }
})();
