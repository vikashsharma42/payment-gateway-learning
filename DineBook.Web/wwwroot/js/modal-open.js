// Opens a Bootstrap modal on load when the server marks it (data-open-on-load), for example after a failed post.
(function () {
  "use strict";

  if (!window.bootstrap) return;

  Array.prototype.forEach.call(document.querySelectorAll("[data-open-on-load]"), function (el) {
    window.bootstrap.Modal.getOrCreateInstance(el).show();
  });
})();
