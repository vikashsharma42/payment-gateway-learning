// Admin, manager and staff sidebar: hide it to give the page the full width on a desktop, and show it again. The choice is
// remembered in this browser. On phones the sidebar is an offcanvas menu and this script does nothing there.
// No inline script (CSP).
(function () {
  "use strict";

  var KEY = "dinebook.adminSidebar";
  var body = document.body;
  if (!body || !(body.classList.contains("admin-shell") || body.classList.contains("ops-shell"))) {
    return;
  }

  function read() {
    try {
      return localStorage.getItem(KEY);
    } catch (e) {
      return null;
    }
  }

  function write(value) {
    try {
      localStorage.setItem(KEY, value);
    } catch (e) {
      // Storage can be blocked. The sidebar still works for this visit.
    }
  }

  function apply(collapsed) {
    body.classList.toggle("sidebar-collapsed", collapsed);
    var button = document.getElementById("sidebar-collapse");
    if (button) {
      button.setAttribute("aria-expanded", String(!collapsed));
      button.setAttribute("aria-label", collapsed ? "Show sidebar" : "Hide sidebar");
      button.setAttribute("title", collapsed ? "Show sidebar" : "Hide sidebar");
    }
  }

  apply(read() === "collapsed");

  document.addEventListener("click", function (event) {
    var target = event.target;
    if (!target || !target.closest) {
      return;
    }
    if (target.closest("#sidebar-collapse")) {
      var collapsed = !body.classList.contains("sidebar-collapsed");
      write(collapsed ? "collapsed" : "open");
      apply(collapsed);
    } else if (target.closest("#sidebar-open")) {
      write("open");
      apply(false);
    }
  });

  // Navigation swaps the sidebar, so its button needs the current state again
  document.addEventListener("htmx:afterSettle", function () {
    apply(body.classList.contains("sidebar-collapsed"));
  });
})();
