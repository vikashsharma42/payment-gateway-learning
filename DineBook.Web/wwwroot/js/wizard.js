// Admin wizard for creating a restaurant and its first location.
// Steps are shown one at a time. Nothing is posted until the last step's Save button, which creates both together.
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

  function addRow(label, value) {
    var row = document.createElement("div");
    row.className = "wz-review-row";
    var dt = document.createElement("dt");
    dt.textContent = label;
    var dd = document.createElement("dd");
    dd.textContent = value || "—";
    row.appendChild(dt);
    row.appendChild(dd);
    review.appendChild(row);
  }

  function fillReview() {
    review.textContent = "";
    var openBox = form.querySelector('input[type="checkbox"][name="Input.IsOpen"]');
    var street = [field("Input.Street"), field("Input.City"), field("Input.State"), field("Input.ZipCode"), field("Input.Country")]
      .filter(function (p) { return p.length > 0; }).join(", ");
    var rules = field("Input.Settings.DepositRules").split("\n").filter(function (l) { return l.trim().length > 0; }).length;
    var sizes = field("Input.Settings.TableSizes").split("\n").filter(function (l) { return l.trim().length > 0; }).length;

    addRow("Restaurant", field("Input.Name"));
    addRow("Web address", "/" + (field("Input.Slug") || "(from name)"));
    addRow("Status", openBox && openBox.checked ? "Open for bookings" : "Closed");
    addRow("Owner", field("Input.OwnerName"));
    addRow("Restaurant phone", field("Input.Phone"));
    addRow("Restaurant email", field("Input.Email"));
    addRow("About", field("Input.Description"));
    addRow("Opens", field("Input.OpensAt") + " to " + field("Input.ClosesAt"));
    addRow("Tax type", field("Input.TaxType"));
    addRow("Tax", field("Input.TaxPercent") + "%");
    addRow("System access fee", "₹" + field("Input.SystemAccessFee"));
    addRow("Location", field("Input.LocationName"));
    addRow("Location web address", field("Input.LocationSlug") || "(from name)");
    addRow("Location phone", field("Input.LocationPhone"));
    addRow("Location email", field("Input.LocationEmail"));
    addRow("Address", street);
    addRow("Guests booked straight away", field("Input.Settings.MaxGuestsPerBooking"));
    addRow("Family party from", field("Input.Settings.FamilyPartyMinGuests") + " guests");
    addRow("Largest party", field("Input.Settings.MaxPartyGuests") + " guests");
    addRow("Standard table sizes", sizes + (sizes === 1 ? " size" : " sizes"));
    var tables = field("Input.TablesText").split("\n").filter(function (l) { return l.trim().length > 0; }).length;
    var dishes = field("Input.MenuText").split("\n").filter(function (l) { return l.trim().length > 0; }).length;
    addRow("Tables", tables + (tables === 1 ? " table" : " tables"));
    addRow("Menu dishes", dishes + (dishes === 1 ? " dish" : " dishes"));
    addRow("Deposit rules", rules + (rules === 1 ? " rule" : " rules"));
  }

  function show(index) {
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
    if (heading) {
      heading.setAttribute("tabindex", "-1");
      heading.focus();
    }
  }

  next.addEventListener("click", function () {
    if (stepIsValid(current)) show(current + 1);
  });

  // Save found an invalid field: open the step that holds it
  form.addEventListener("form:invalid", function (event) {
    var index = steps.findIndex(function (step) { return step.contains(event.detail); });
    if (index >= 0) show(index);
  });

  back.addEventListener("click", function () {
    show(current - 1);
  });

  // Enter moves to the next step instead of submitting the form early
  form.addEventListener("keydown", function (event) {
    if (event.key !== "Enter" || event.target.tagName === "TEXTAREA") return;
    event.preventDefault();
    if (current < steps.length - 1) next.click();
  });

  // Open on the first step that has a server message, otherwise the first step
  var firstError = -1;
  steps.some(function (step, i) {
    if (hasServerError(step)) { firstError = i; return true; }
    return false;
  });
  show(firstError >= 0 ? firstError : 0);
})();
