// Required-field marks: adds a red * to the label of every form field the form requires.
// A field counts as required when it has the required attribute, aria-required="true", or the
// data-val-required rule that the server writes for a [Required] property. Runs on page load and after
// each shell navigation (htmx). No inline script (CSP).
(function () {
  "use strict";

  var FIELDS = "input, select, textarea";

  function escapeId(id) {
    return window.CSS && CSS.escape ? CSS.escape(id) : id.replace(/"/g, '\\"');
  }

  function isRequired(field) {
    if (field.type === "hidden" || field.disabled) {
      return false;
    }
    return field.hasAttribute("required")
      || field.getAttribute("aria-required") === "true"
      || field.hasAttribute("data-val-required");
  }

  // The label of a field: by its for attribute, by a wrapping label, or the label in the same form row
  function labelFor(field) {
    if (field.id) {
      var byFor = document.querySelector('label[for="' + escapeId(field.id) + '"]');
      if (byFor) {
        return byFor;
      }
    }
    var wrapping = field.closest("label");
    if (wrapping) {
      return wrapping;
    }
    var row = field.closest(".mb-3, .form-group, .form-floating, [class*='col']");
    return row ? row.querySelector("label") : null;
  }

  function mark(root) {
    var fields = (root || document).querySelectorAll(FIELDS);
    for (var i = 0; i < fields.length; i++) {
      var field = fields[i];
      if (!isRequired(field)) {
        continue;
      }
      var label = labelFor(field);
      if (!label || label.querySelector(".req-mark")) {
        continue;
      }
      var star = document.createElement("span");
      star.className = "req-mark";
      star.setAttribute("aria-hidden", "true");
      star.textContent = "*";
      label.appendChild(star);
    }
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", function () { mark(document); });
  } else {
    mark(document);
  }
  document.addEventListener("htmx:afterSettle", function () { mark(document); });
})();
