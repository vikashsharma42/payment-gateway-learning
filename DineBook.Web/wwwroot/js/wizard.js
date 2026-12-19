// Admin wizard for creating a restaurant and its first location.
// Steps are shown one at a time. Nothing is posted until the last step's Save button, which creates both together.
// The review step lists every section with an Edit link back to its step. Finished steps can be opened from the progress list.
(function () {
  "use strict";

  var form = document.querySelector("[data-wizard]");
  if (!form) return;

  var steps = Array.prototype.slice.call(form.querySelectorAll("[data-wizard-step]"));
  var indicators = Array.prototype.slice.call(document.querySelectorAll("[data-step-indicator]"));
  var back = form.querySelector("[data-wizard-back]");
  var next = form.querySelector("[data-wizard-next]");
  var save = form.querySelector("[data-wizard-save]");
  var review = form.querySelector("[data-review]");
  var current = 0;

  // Step numbers (0-based) for the review sections
  var RESTAURANT = 0, LOCATION = 1, BOOKING = 2, TABLES_MENU = 3;

  // A step with a server-side validation message is where the guest needs to go
  function hasServerError(step) {
    return Array.prototype.some.call(step.querySelectorAll(".text-danger"), function (el) {
      return el.textContent.trim().length > 0;
    });
  }

  // form-validation.js shows every message of the step under its field
  function stepIsValid(index) {
    return window.dineValidate(steps[index]);
  }

  function field(name) {
    var el = form.querySelector('[name="' + name + '"]');
    return el ? el.value.trim() : "";
  }

  // The ticked values of a group of check boxes, joined for the review
  function checkedValues(name) {
    return Array.prototype.map.call(form.querySelectorAll('input[name="' + name + '"]:checked'), function (el) {
      return el.value;
    }).join(", ");
  }

  // The phone number with the dial code of its chosen country
  function phone(name, countryName) {
    var select = form.querySelector('[name="' + countryName + '"]');
    var number = field(name);
    if (!select || !number || number.charAt(0) === "+") return number;
    return select.options[select.selectedIndex].getAttribute("data-dial") + " " + number;
  }

  // A number with too few or too many digits is stopped on its own step, before the form is posted
  function checkPhones() {
    Array.prototype.forEach.call(form.querySelectorAll(".phone-field"), function (box) {
      var select = box.querySelector(".phone-country");
      var input = box.querySelector(".phone-national");
      var option = select.options[select.selectedIndex];
      var min = Number(option.getAttribute("data-min"));
      var max = Number(option.getAttribute("data-max"));
      var value = input.value.trim();
      var count = value.replace(/\D/g, "").length;
      var wrong = value && value.charAt(0) !== "+" && (count < min || count > max);
      input.setCustomValidity(wrong
        ? "Enter a valid " + option.getAttribute("data-name") + " phone number (" + (min === max ? min : min + " to " + max) + " digits)."
        : "");
    });
  }

  function lines(name) {
    return field(name).split("\n").filter(function (l) { return l.trim().length > 0; }).length;
  }

  function plural(count, one, many) {
    return count + " " + (count === 1 ? one : many);
  }

  // One review row. A step number adds an Edit button that opens that step.
  function addRow(label, value, stepIndex) {
    var row = document.createElement("div");
    row.className = "wz-review-row";

    var dt = document.createElement("dt");
    dt.textContent = label;

    var dd = document.createElement("dd");
    dd.textContent = value || "—";

    if (typeof stepIndex === "number") {
      var edit = document.createElement("button");
      edit.type = "button";
      edit.className = "btn btn-link btn-sm p-0 ms-2 wz-edit";
      edit.textContent = "Edit";
      edit.setAttribute("aria-label", "Edit " + label);
      edit.addEventListener("click", function () { show(stepIndex); });
      dd.appendChild(edit);
    }

    row.appendChild(dt);
    row.appendChild(dd);
    review.appendChild(row);
  }

  function addHeading(text) {
    var heading = document.createElement("dt");
    heading.className = "wz-review-heading";
    heading.textContent = text;
    review.appendChild(heading);
  }

  function fillReview() {
    review.textContent = "";
    var openBox = form.querySelector('input[type="checkbox"][name="Input.IsOpen"]');
    var street = [field("Input.Street"), field("Input.City"), field("Input.State"), field("Input.ZipCode"), field("Input.Country")]
      .filter(function (p) { return p.length > 0; }).join(", ");

    addHeading("Restaurant");
    addRow("Restaurant", field("Input.Name"), RESTAURANT);
    addRow("Status", openBox && openBox.checked ? "Open for bookings" : "Closed", RESTAURANT);
    addRow("Owner", field("Input.OwnerName"), RESTAURANT);
    addRow("Phone", phone("Input.Phone", "Input.PhoneCountry"), RESTAURANT);
    addRow("Email", field("Input.Email"), RESTAURANT);
    addRow("About", field("Input.Description"), RESTAURANT);
    addRow("Opens", field("Input.OpensAt") + " to " + field("Input.ClosesAt"), RESTAURANT);
    addRow("Tax type", field("Input.TaxType"), RESTAURANT);
    addRow("Tax", field("Input.TaxPercent") + "%", RESTAURANT);
    addRow("System access fee", "₹" + field("Input.SystemAccessFee"), RESTAURANT);
    addRow("Cuisines", checkedValues("Input.Cuisines"), RESTAURANT);
    addRow("Amenities", checkedValues("Input.Amenities"), RESTAURANT);
    addRow("Take payments with", field("Input.CashfreeEnvironment"), RESTAURANT);
    addRow("Sandbox app ID", field("Input.CashfreeSandboxAppId"), RESTAURANT);
    addRow("Production app ID", field("Input.CashfreeProductionAppId"), RESTAURANT);
    addRow("Sandbox secret key", field("Input.CashfreeSandboxSecretKey") ? "Entered (hidden)" : "Not entered", RESTAURANT);
    addRow("Production secret key", field("Input.CashfreeProductionSecretKey") ? "Entered (hidden)" : "Not entered", RESTAURANT);

    addHeading("First location");
    addRow("Location", field("Input.LocationName"), LOCATION);
    addRow("Location phone", phone("Input.LocationPhone", "Input.LocationPhoneCountry"), LOCATION);
    addRow("Location email", field("Input.LocationEmail"), LOCATION);
    addRow("Address", street, LOCATION);

    addHeading("Booking settings");
    addRow("Guests booked straight away", field("Input.Settings.MaxGuestsPerBooking"), BOOKING);
    addRow("Family party from", plural(Number(field("Input.Settings.FamilyPartyMinGuests")) || 0, "guest", "guests"), BOOKING);
    addRow("Largest party", plural(Number(field("Input.Settings.MaxPartyGuests")) || 0, "guest", "guests"), BOOKING);
    addRow("Standard table sizes", plural(lines("Input.Settings.TableSizes"), "size", "sizes"), BOOKING);
    addRow("Deposit rules", plural(lines("Input.Settings.DepositRules"), "rule", "rules"), BOOKING);

    addHeading("Tables and menu");
    addRow("Tables", plural(lines("Input.TablesText"), "table", "tables"), TABLES_MENU);
    addRow("Menu dishes", plural(lines("Input.MenuText"), "dish", "dishes"), TABLES_MENU);
  }

  // The description counter and the Restaurant Features panel follow what is typed and ticked
  function refreshSummaries() {
    checkPhones();
    Array.prototype.forEach.call(form.querySelectorAll("[data-count-for]"), function (el) {
      var input = form.querySelector('[name="' + el.getAttribute("data-count-for") + '"]');
      el.textContent = input ? input.value.length : 0;
    });
    Array.prototype.forEach.call(form.querySelectorAll("[data-summary]"), function (el) {
      if (!el.hasAttribute("data-hint")) el.setAttribute("data-hint", el.textContent);
      el.textContent = checkedValues(el.getAttribute("data-summary")) || el.getAttribute("data-hint");
    });
  }

  function show(index, moveFocus) {
    current = index;
    steps.forEach(function (step, i) { step.hidden = i !== index; });
    indicators.forEach(function (item, i) {
      item.classList.toggle("is-current", i === index);
      item.classList.toggle("is-done", i < index);
      if (i === index) item.setAttribute("aria-current", "step");
      else item.removeAttribute("aria-current");
    });
    back.hidden = index === 0;
    next.hidden = index === steps.length - 1;
    save.hidden = index !== steps.length - 1;
    if (index === steps.length - 1) fillReview();

    var heading = steps[index].querySelector("h2");
    // Not on the first load, so the page opens without a focus outline on the heading
    if (heading && moveFocus !== false) {
      heading.setAttribute("tabindex", "-1");
      heading.focus();
    }
  }

  next.addEventListener("click", function () {
    if (stepIsValid(current)) show(current + 1);
  });

  // Finished steps (before the current one) can be opened from the progress list. Later steps cannot be skipped to.
  indicators.forEach(function (item, i) {
    item.addEventListener("click", function () {
      if (i < current) show(i);
    });
  });

  // Save found an invalid field: open the step that holds it
  form.addEventListener("form:invalid", function (event) {
    var index = steps.findIndex(function (step) { return step.contains(event.detail); });
    if (index >= 0) show(index);
  });

  back.addEventListener("click", function () {
    show(current - 1);
  });

  // Both sandbox and production need an app id and secret key, so both pairs are required
  Array.prototype.forEach.call(form.querySelectorAll("[data-cashfree]"), function (el) {
    // Edit keeps the stored secret when the box is blank, so a secret marked data-keep-stored is not required
    if (el.hasAttribute("data-keep-stored")) return;
    el.required = true;
  });

  // Enter moves to the next step instead of submitting the form early
  form.addEventListener("keydown", function (event) {
    // The country picker handles its own Enter key
    if (event.key !== "Enter" || event.target.tagName === "TEXTAREA" || event.target.closest(".phone-picker")) return;
    event.preventDefault();
    if (current < steps.length - 1) next.click();
  });

  // Open on the first step that has a server message, otherwise the first step
  var firstError = -1;
  steps.some(function (step, i) {
    if (hasServerError(step)) { firstError = i; return true; }
    return false;
  });
  form.addEventListener("input", refreshSummaries);
  form.addEventListener("change", refreshSummaries);
  refreshSummaries();

  show(firstError >= 0 ? firstError : 0, false);
})();
