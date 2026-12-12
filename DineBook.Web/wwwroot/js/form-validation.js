// Field validation for every POST form. On submit all fields are checked together and each message is shown
// under its field, instead of the browser's one-at-a-time bubble. Rules and messages come from the data-val-*
// attributes that the tag helpers write for DataAnnotations, then from the HTML attributes (required, min, max).
// The server still validates every post. No inline script (CSP).
(function () {
  "use strict";

  var SKIP = ["hidden", "submit", "button", "reset", "image", "file"];

  function isPostForm(form) {
    return form instanceof HTMLFormElement && (form.getAttribute("method") || "").toLowerCase() === "post";
  }

  // Turns off the browser's bubble, which would stop the submit before this script runs
  function prepare() {
    Array.prototype.forEach.call(document.forms, function (form) {
      if (isPostForm(form)) form.noValidate = true;
    });
  }

  function fieldsOf(root) {
    return Array.prototype.filter.call(root.querySelectorAll("input, select, textarea"), function (field) {
      return field.name && !field.disabled && SKIP.indexOf(field.type) === -1;
    });
  }

  function labelText(field) {
    var label = field.labels && field.labels[0];
    var text = label ? label.textContent : field.getAttribute("aria-label");
    return (text || "This field").replace(/\*/g, "").trim();
  }

  function otherValue(field, other) {
    // "*.Password" means the Password field with the same prefix as this one
    var prefix = field.name.slice(0, field.name.lastIndexOf(".") + 1);
    var target = field.form.querySelector('[name="' + other.replace("*.", prefix) + '"]');
    return target ? target.value : "";
  }

  // The message for a field, or an empty string when it is valid
  function errorFor(field) {
    var rule = function (name) { return field.getAttribute("data-val-" + name); };
    var value = field.value;
    var validity = field.validity;

    if (field.type === "checkbox" || field.type === "radio") {
      // A bool property also gets data-val-required, so only the required attribute counts here
      return validity.valueMissing ? rule("required") || "Please choose an option." : "";
    }
    if (validity.badInput) return rule("number") || "Enter a valid value.";
    if (value.trim() === "") {
      var required = field.hasAttribute("required") || rule("required") !== null;
      return required ? rule("required") || labelText(field) + " is required." : "";
    }

    var length = value.length;
    if (rule("length") && (length > Number(rule("length-max") || Infinity) || length < Number(rule("length-min") || 0))) {
      return rule("length");
    }
    if (rule("minlength") && length < Number(rule("minlength-min"))) return rule("minlength");
    if (rule("maxlength") && length > Number(rule("maxlength-max"))) return rule("maxlength");
    if (rule("range") && (Number(value) < Number(rule("range-min")) || Number(value) > Number(rule("range-max")))) {
      return rule("range");
    }
    if (rule("regex")) {
      var match = new RegExp(rule("regex-pattern")).exec(value);
      if (!match || match[0] !== value) return rule("regex");
    }
    if ((rule("email") || field.type === "email") && !/^[^\s@]+@[^\s@]+$/.test(value)) {
      return rule("email") || "Enter a valid email.";
    }
    if (rule("equalto") && value !== otherValue(field, rule("equalto-other"))) return rule("equalto");

    return validity.valid ? "" : field.validationMessage;
  }

  function messageSpan(field, create) {
    var span = field.form.querySelector('[data-valmsg-for="' + field.name + '"]');
    if (span || !create) return span;

    // Forms that bind plain parameters have no asp-validation-for, so the span is added here
    span = document.createElement("span");
    span.className = "text-danger small d-block w-100";
    span.setAttribute("data-valmsg-for", field.name);
    var anchor = field.closest(".input-group, .auth-input-wrap, .form-check") || field;
    anchor.insertAdjacentElement("afterend", span);
    return span;
  }

  function show(field, message) {
    var span = messageSpan(field, !!message);
    if (span) span.textContent = message;
    field.classList.toggle("is-invalid", !!message);
    if (message) field.setAttribute("aria-invalid", "true");
    else field.removeAttribute("aria-invalid");
  }

  // Checks every field, shows the messages and returns the first invalid field (or null)
  function validate(fields) {
    var first = null;
    var seen = {};
    fields.forEach(function (field) {
      if (field.type === "radio") {
        if (seen[field.name]) return;
        seen[field.name] = true;
      }
      var message = errorFor(field);
      show(field, message);
      if (message) openSections(field);
      if (message && !first) first = field;
    });
    return first;
  }

  // A message inside a closed <details> would not be seen
  function openSections(field) {
    for (var node = field.parentElement; node; node = node.parentElement) {
      if (node.tagName === "DETAILS") node.open = true;
    }
  }


  // On window in the capture phase: runs before HTMX, the confirm dialog and the double-submit guard
  window.addEventListener("submit", function (event) {
    var form = event.target;
    if (!isPostForm(form) || (event.submitter && event.submitter.formNoValidate)) return;

    var first = validate(fieldsOf(form));
    if (!first) return;

    event.preventDefault();
    event.stopImmediatePropagation();
    // The wizard listens for this to open the step that holds the field
    form.dispatchEvent(new CustomEvent("form:invalid", { detail: first }));
    first.focus();
  }, true);

  // Clears or updates a message while the person corrects the field
  function recheck(event) {
    var field = event.target;
    if (field.form && isPostForm(field.form) && field.classList.contains("is-invalid")) {
      show(field, errorFor(field));
    }
  }
  document.addEventListener("input", recheck);
  document.addEventListener("change", recheck);

  window.dineValidate = function (root) {
    var first = validate(fieldsOf(root));
    if (first) first.focus();
    return !first;
  };

  prepare();
  document.addEventListener("htmx:load", prepare);
  document.addEventListener("htmx:afterSettle", prepare);
  document.addEventListener("htmx:historyRestore", prepare);
})();
