// Real user monitoring. Collects Core Web Vitals (LCP, INP, CLS), FCP, TTFB, page load time, same-site API timings
// and uncaught script errors, then sends them to /Telemetry/Collect.
//
// Privacy: no cookies, no storage, no form values, no query strings, no tokens. Page routes come from the server
// (data-rum-route). Endpoint paths have ids masked. Error messages are cut short and the server removes web and
// e-mail addresses. Nothing is sent when Do Not Track is on, and only a sample of page views is measured.
//
// Cost: passive observers and one wrapper around fetch that does not read response bodies. Samples are sent when
// the page is hidden or closed (sendBeacon), and buffered API timings are sent every minute, so the page never waits
// for a request. Runs deferred, after the page has loaded. No inline code (CSP).
(function () {
    'use strict';

    var body = document.body;
    if (!body || !body.hasAttribute('data-rum-rate')) {
        return;
    }
    if (navigator.doNotTrack === '1' || window.doNotTrack === '1') {
        return;
    }

    var rate = parseFloat(body.getAttribute('data-rum-rate'));
    if (!(rate > 0) || Math.random() >= rate) {
        return; // not sampled
    }

    var ENDPOINT = '/Telemetry/Collect';
    var ROUTE = (body.getAttribute('data-rum-route') || '').slice(0, 200);
    var MAX_API = 25;          // per batch, matches the server
    var MAX_ERRORS = 10;       // per batch, matches the server
    var MAX_TRACKED_API = 200; // per page view: API calls kept in memory
    var MAX_INTERACTIONS = 2000;
    var FLUSH_MS = 60000;
    var MAX_BODY = 15000;      // the server accepts 16 KB

    var apiBuffer = [];
    var errorBuffer = [];
    var seenErrors = {};
    var apiTracked = 0;
    var pageSent = false;

    var lcp = null;
    var fcp = null;
    var inputSeen = false;
    var clsValue = null;
    var sessionValue = 0;
    var sessionFirst = 0;
    var sessionLast = 0;
    var interactions = {};
    var interactionCount = 0;

    // Helpers ------------------------------------------------------------

    function round(value, digits) {
        if (typeof value !== 'number' || !isFinite(value) || value < 0) {
            return null;
        }
        var factor = Math.pow(10, digits);
        return Math.round(value * factor) / factor;
    }

    function navigationEntry() {
        try {
            var list = performance.getEntriesByType('navigation');
            return list && list.length ? list[0] : null;
        } catch (e) {
            return null;
        }
    }

    // Opens a PerformanceObserver for one entry type. Returns false when the browser does not support it.
    function observe(options, handler) {
        if (!window.PerformanceObserver) {
            return false;
        }
        try {
            var observer = new PerformanceObserver(function (list) {
                list.getEntries().forEach(handler);
            });
            observer.observe(options);
            return true;
        } catch (e) {
            return false;
        }
    }

    // Replaces ids in a path: numbers, and mixed letter-and-digit codes such as booking codes
    function maskPath(path) {
        var masked = path.split('/').map(function (segment) {
            if (/^\d+$/.test(segment)) {
                return ':id';
            }
            if (/^[A-Za-z0-9]{6,}$/.test(segment) && /\d/.test(segment) && /[A-Za-z]/.test(segment)) {
                return ':id';
            }
            return segment;
        }).join('/');
        return masked.slice(0, 200);
    }

    // Metrics ------------------------------------------------------------

    // Largest Contentful Paint: the last candidate before the first user input
    observe({ type: 'largest-contentful-paint', buffered: true }, function (entry) {
        if (!inputSeen) {
            lcp = entry.startTime;
        }
    });

    ['keydown', 'pointerdown'].forEach(function (type) {
        window.addEventListener(type, function () { inputSeen = true; }, { capture: true, once: true, passive: true });
    });

    // First Contentful Paint
    observe({ type: 'paint', buffered: true }, function (entry) {
        if (entry.name === 'first-contentful-paint') {
            fcp = entry.startTime;
        }
    });

    // Cumulative Layout Shift: the largest session window (shifts less than 1 s apart, window at most 5 s)
    if (observe({ type: 'layout-shift', buffered: true }, function (entry) {
        if (entry.hadRecentInput) {
            return;
        }
        if (!sessionValue || entry.startTime - sessionLast > 1000 || entry.startTime - sessionFirst > 5000) {
            sessionFirst = entry.startTime;
            sessionValue = 0;
        }
        sessionValue += entry.value;
        sessionLast = entry.startTime;
        if (clsValue === null || sessionValue > clsValue) {
            clsValue = sessionValue;
        }
    })) {
        clsValue = 0;
    }

    // Interaction to Next Paint: keeps the duration of each interaction (its slowest event).
    // The reported value is the slowest interaction, or for pages with 50 or more interactions the one at the
    // 98th percentile position, following the Core Web Vitals definition.
    observe({ type: 'event', buffered: true, durationThreshold: 40 }, function (entry) {
        if (!entry.interactionId) {
            return;
        }
        var key = String(entry.interactionId);
        if (!(key in interactions)) {
            if (interactionCount >= MAX_INTERACTIONS) {
                return;
            }
            interactionCount++;
            interactions[key] = 0;
        }
        if (entry.duration > interactions[key]) {
            interactions[key] = entry.duration;
        }
    });

    function computeInp() {
        var durations = [];
        for (var key in interactions) {
            if (Object.prototype.hasOwnProperty.call(interactions, key)) {
                durations.push(interactions[key]);
            }
        }
        if (!durations.length) {
            return null;
        }
        durations.sort(function (a, b) { return b - a; });
        var index = Math.min(durations.length - 1, Math.floor(durations.length / 50));
        return durations[index];
    }

    function pageData() {
        var nav = navigationEntry();
        return {
            route: ROUTE,
            device: window.innerWidth < 768 ? 'mobile' : 'desktop',
            navigation: nav && nav.type ? nav.type : 'other',
            lcp: round(lcp, 2),
            inp: round(computeInp(), 2),
            cls: round(clsValue, 4),
            fcp: round(fcp, 2),
            ttfb: nav ? round(nav.responseStart, 2) : null,
            navigationMs: nav && nav.loadEventEnd > 0 ? round(nav.loadEventEnd, 2) : null
        };
    }

    // Sending ------------------------------------------------------------

    function send(payload) {
        var json = JSON.stringify(payload);
        if (json.length > MAX_BODY && payload.api) {
            payload.api = payload.api.slice(0, 5);
            json = JSON.stringify(payload);
        }

        try {
            if (navigator.sendBeacon && navigator.sendBeacon(ENDPOINT, new Blob([json], { type: 'application/json' }))) {
                return;
            }
        } catch (e) {
            // fall through to fetch
        }

        if (window.fetch) {
            fetch(ENDPOINT, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: json,
                keepalive: true,
                credentials: 'same-origin'
            }).catch(function () { /* monitoring must never surface an error */ });
        }
    }

    // Sends the page view (first time only) with whatever API timings and errors are buffered.
    function flush(includePage) {
        var page = includePage ? pageData() : null;
        if (!page && !apiBuffer.length && !errorBuffer.length) {
            return;
        }
        var payload = {
            page: page,
            api: apiBuffer.splice(0, MAX_API),
            errors: errorBuffer.splice(0, MAX_ERRORS)
        };
        send(payload);
    }

    function onHidden() {
        var first = !pageSent;
        pageSent = true;
        flush(first);
    }

    document.addEventListener('visibilitychange', function () {
        if (document.visibilityState === 'hidden') {
            onHidden();
        }
    });
    window.addEventListener('pagehide', onHidden);

    setInterval(function () {
        if (apiBuffer.length || errorBuffer.length) {
            flush(false);
        }
    }, FLUSH_MS);

    // Soft navigation (HTMX shell navigation, shell-nav.js). The page view is sampled once, at load, so a soft
    // navigation is recorded only when this page view was sampled. It is sent as navigation "soft", which the
    // server stores as "other"; NavigationMs is the time from the click to the new content, not a page load.
    window.dineRumSoftNavigation = function (route, durationMs) {
        var ms = round(durationMs, 2);
        if (ms === null) {
            return;
        }
        send({
            page: {
                route: String(route || '').slice(0, 200),
                device: window.innerWidth < 768 ? 'mobile' : 'desktop',
                navigation: 'soft',
                lcp: null,
                inp: null,
                cls: null,
                fcp: null,
                ttfb: null,
                navigationMs: ms
            },
            api: [],
            errors: []
        });
    };

    // API timings -------------------------------------------------------

    // Describes a same-site request for the batch, or returns null when it is not measured
    function describeRequest(url, method) {
        try {
            var target = new URL(url, location.href);
            if (target.origin !== location.origin || target.pathname.indexOf('/Telemetry/') === 0) {
                return null;
            }
            if (method !== 'GET' && method !== 'POST') {
                return null;
            }
            var handler = target.searchParams.get('handler');
            if (handler !== null && !/^[A-Za-z0-9_]{1,60}$/.test(handler)) {
                handler = null;
            }
            return { endpoint: maskPath(target.pathname), handler: handler, method: method };
        } catch (e) {
            return null;
        }
    }

    function recordApi(info, status, startedAt) {
        if (apiTracked >= MAX_TRACKED_API || apiBuffer.length >= MAX_API * 4) {
            return;
        }
        apiTracked++;
        apiBuffer.push({
            endpoint: info.endpoint,
            handler: info.handler,
            method: info.method,
            status: status,
            durationMs: round(performance.now() - startedAt, 2)
        });
    }

    if (window.fetch && window.Request) {
        var nativeFetch = window.fetch;
        window.fetch = function (input, init) {
            var startedAt = performance.now();
            var url = typeof input === 'string' ? input : (input && input.url) || '';
            var method = String((init && init.method) || (input && input.method) || 'GET').toUpperCase();
            var info = describeRequest(url, method);
            var request = nativeFetch.apply(this, arguments);
            if (!info) {
                return request;
            }
            return request.then(function (response) {
                recordApi(info, response.status, startedAt);
                return response;
            }, function (error) {
                recordApi(info, 0, startedAt);
                throw error;
            });
        };
    }

    // Script errors ------------------------------------------------------

    function addError(message, source) {
        if (errorBuffer.length >= MAX_ERRORS) {
            return;
        }
        var text = String(message || '').slice(0, 300);
        var key = text + '|' + source;
        if (!text || seenErrors[key]) {
            return;
        }
        seenErrors[key] = true;
        errorBuffer.push({ route: ROUTE, message: text, source: source });
    }

    function scriptName(url) {
        if (!url) {
            return '';
        }
        try {
            return new URL(url, location.href).pathname.split('/').pop().slice(0, 200);
        } catch (e) {
            return '';
        }
    }

    window.addEventListener('error', function (event) {
        // Errors from other origins are reported as "Script error." with no detail. They are skipped.
        if (!event || !event.message || event.message === 'Script error.') {
            return;
        }
        addError(event.message, scriptName(event.filename));
    });

    window.addEventListener('unhandledrejection', function (event) {
        var reason = event && event.reason;
        addError(reason && reason.message ? reason.message : String(reason), '');
    });
})();
