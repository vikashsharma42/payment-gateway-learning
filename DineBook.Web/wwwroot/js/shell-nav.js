// Shell navigation layer. HTMX boosts the links and forms of one shell and swaps only <main>, plus the
// header (customer shell), the sidebar (Admin, Manager and Staff shells) and the page's scripts (see
// _Layout.cshtml: hx-select, hx-select-oob). The header, sidebar and footer stay in place, so navigation feels like an app.
//
// Loaded on three shells: the customer shell (public and customer pages), the Admin shell, and the operations
// shell (Manager and Staff). Pages that need a full load (Cashfree payment pages, ViewData["NoBoost"]) are left to
// the browser. Back and Forward work through HTMX history. The server checks permissions on every request. No inline scripts (CSP).
(function () {
  "use strict";

  var body = document.body;
  var shell =
    body && body.classList.contains("customer-shell")
      ? "customer-shell"
      : body && body.classList.contains("admin-shell")
        ? "admin-shell"
        : body && body.classList.contains("ops-shell")
          ? "ops-shell"
          : null;
  if (!shell || !window.htmx) {
    return;
  }
  // A response belongs to this navigation only if its body is in the same shell
  var sameShell = new RegExp("<body[^>]*" + shell);

  // The CSP allows scripts only from this site. Nothing here needs eval.
  htmx.config.allowEval = false;
  // The header and the page change together, so the page does not need to scroll the target into view.
  htmx.config.scrollIntoViewOnBoost = false;
  // Smooth transitions where the browser supports the View Transitions API. Other browsers swap at once.
  htmx.config.globalViewTransitions = true;
  // Show the server's error pages (404, 500) in place rather than leaving the old page on screen.
  htmx.config.responseHandling = [
    { code: "204", swap: false },
    { code: "[23]..", swap: true },
    { code: "[45]..", swap: true, error: false },
  ];

  var progress = document.getElementById("nav-progress");
  var lastTrigger = null;
  var restoring = false;
  var navStarted = 0;

  function startProgress() {
    if (!progress) return;
    progress.classList.remove("is-done");
    progress.classList.remove("is-running");
    void progress.offsetWidth; // restart the animation
    progress.classList.add("is-running");
  }

  function finishProgress() {
    if (!progress) return;
    progress.classList.remove("is-running");
    progress.classList.add("is-done");
  }

  // The response is a full HTML page. Read the parts that live outside <main> (toast, celebrate).
  function parseResponse(xhr) {
    if (!xhr || !xhr.responseText) return null;
    try {
      return new DOMParser().parseFromString(xhr.responseText, "text/html");
    } catch (e) {
      return null;
    }
  }

  // Dialogs and the mobile menu belong to the page that was left, so close them
  function closeOpenModals() {
    if (!window.bootstrap) return;
    var open = document.querySelectorAll(".modal.show");
    for (var i = 0; i < open.length; i++) {
      var modal = bootstrap.Modal.getInstance(open[i]);
      if (modal) modal.hide();
    }
    var menus = document.querySelectorAll(".offcanvas.show");
    for (var j = 0; j < menus.length; j++) {
      var menu = bootstrap.Offcanvas.getInstance(menus[j]);
      if (menu) menu.hide();
    }
  }

  // A response that is not a page of this shell (another shell, a payment page, a redirect such as sign-out)
  // must be loaded as a full page, so its own layout and scripts run.
  body.addEventListener("htmx:beforeSwap", function (event) {
    var xhr = event.detail.xhr;
    if (!xhr) return;
    var html = xhr.responseText || "";
    var needsFullLoad =
      !sameShell.test(html) ||
      /id="shell-root"[^>]*data-no-boost="true"/.test(html);
    if (needsFullLoad && xhr.responseURL) {
      event.detail.shouldSwap = false;
      finishProgress();
      window.location.assign(xhr.responseURL);
    }
  });

  body.addEventListener("htmx:beforeRequest", function (event) {
    lastTrigger = event.detail.elt;
    navStarted = performance.now();
    startProgress();
  });

  body.addEventListener("htmx:afterSettle", function (event) {
    finishProgress();
    closeOpenModals();

    // A request marked data-partial updates part of the page (booking times), so it is not a navigation
    var partial = !!(lastTrigger && lastTrigger.hasAttribute("data-partial"));
    if (partial) {
      lastTrigger = null;
      navStarted = 0;
    }

    // Move focus to the new page, and scroll to the top, for a link or a form.
    // Back and Forward keep the browser's own scroll position.
    if (!restoring && lastTrigger && lastTrigger.matches("a, form, button")) {
      window.scrollTo(0, 0);
      var main = document.getElementById("main");
      if (main) main.focus({ preventScroll: true });
    }
    lastTrigger = null;

    // Real user monitoring: report the soft navigation (no-op when this page view is not sampled)
    if (!restoring && navStarted && window.dineRumSoftNavigation) {
      var newRoute = null;
      var newDoc = parseResponse(event.detail.xhr);
      if (newDoc && newDoc.body) {
        newRoute = newDoc.body.getAttribute("data-rum-route");
      }
      if (newRoute === null) {
        newRoute = "";
      }
      window.dineRumSoftNavigation(newRoute, performance.now() - navStarted);
    }
    navStarted = 0;

    // A toast or celebration set by the server for the page that was just loaded
    var doc = !restoring ? parseResponse(event.detail.xhr) : null;
    if (doc) {
      var host = doc.getElementById("toast-host");
      if (host && host.dataset.toast && window.showToast) {
        try {
          var toast = JSON.parse(host.dataset.toast);
          window.showToast(toast.Type, toast.Message);
        } catch (e) {
          // A malformed toast is ignored; the page itself still shows
        }
      }
      if (
        doc.body &&
        doc.body.dataset.celebrate === "true" &&
        window.celebrate
      ) {
        window.celebrate();
      }
    }
  });

  body.addEventListener("htmx:historyRestore", function () {
    // Back and Forward re-use the cached page. Do not repeat its toast or celebration.
    restoring = true;
    setTimeout(function () {
      restoring = false;
    }, 0);

    // A cached copy of a page with partial updates has no script bound to it, so load that page again
    if (document.querySelector("[data-partial]")) {
      window.location.reload();
    }
  });

  body.addEventListener("htmx:sendError", failed);
  body.addEventListener("htmx:timeout", failed);
  body.addEventListener("htmx:responseError", failed);

  function failed() {
    finishProgress();
    lastTrigger = null;
    if (window.showToast) {
      window.showToast(
        "danger",
        "We could not load that page. Check your connection and try again.",
      );
    }
  }
})();
