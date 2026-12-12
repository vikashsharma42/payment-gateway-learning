// Every "Pay" button: forms with data-pay. The server answers JSON and Cashfree's checkout opens from the current
// page, with no page in between. These forms also carry hx-boost="false", so HTMX never submits them as well.
//  - { sessionId, mode }   open checkout
//  - { next, fallback }    the food order is placed: post to next to start its payment
//  - { redirect }          nothing to pay
//  - { error }             show the message and stay on the page
// Listens on the document, so it also works after HTMX navigation. No inline script (CSP).
(function () {
  "use strict";

  var SDK = "https://sdk.cashfree.com/js/v3/cashfree.js";
  var busy = [];

  function loadCashfree() {
    if (typeof Cashfree !== "undefined") return Promise.resolve();
    return new Promise(function (resolve, reject) {
      var script = document.createElement("script");
      script.src = SDK;
      script.onload = resolve;
      script.onerror = function () {
        script.remove();
        reject(new Error("The payment library did not load. Check your connection and try again."));
      };
      document.head.appendChild(script);
    });
  }

  function post(url, body) {
    return fetch(url, { method: "POST", body: body, credentials: "same-origin", headers: { Accept: "application/json" } })
      .then(function (response) {
        return response.json().catch(function () { return {}; }).then(function (data) {
          // A redirect to a page (for example sign-in) is followed by the browser
          if (response.redirected && !data.sessionId) return { redirect: response.url };
          if (!response.ok) throw new Error(data.error || "We couldn't start your payment. Please try again.");
          return data;
        });
      });
  }

  function release(item) {
    delete item.form.dataset.busy;
    if (item.button) {
      item.button.disabled = false;
      item.button.textContent = item.label;
    }
  }

  document.addEventListener("submit", function (event) {
    var form = event.target;
    if (!form.matches || !form.matches("form[data-pay]")) return;
    event.preventDefault();
    if (form.dataset.busy) return;
    form.dataset.busy = "true";

    var button = event.submitter || form.querySelector('[type="submit"]');
    var item = { form: form, button: button, label: button ? button.textContent : "" };
    busy.push(item);
    var body = new FormData(form);
    var fallback = "";
    if (button) {
      button.disabled = true;
      button.textContent = "Opening secure checkout…";
    }

    post(form.action, body)
      .then(function (data) {
        if (!data.next) return data;
        fallback = data.fallback;
        return post(data.next, body);
      })
      .then(function (data) {
        if (data.redirect) {
          window.location.assign(data.redirect);
          return;
        }
        if (!data.sessionId) throw new Error("We couldn't start your payment. Please try again.");
        return loadCashfree().then(function () {
          return Cashfree({ mode: data.mode })
            .checkout({ paymentSessionId: data.sessionId, redirectTarget: "_self" })
            .then(function (result) {
              // The browser is already moving to Cashfree's page
              if (result && result.redirect) return;
              throw new Error((result && result.error && result.error.message) || "Payment was not completed.");
            });
        });
      })
      .catch(function (error) {
        // The order is already placed: its checkout page offers the payment again, never a second order
        if (fallback) {
          window.location.assign(fallback);
          return;
        }
        release(item);
        if (window.showToast) window.showToast("danger", error.message);
      });
  });

  // Back from Cashfree can restore the page from the browser cache with the button still busy
  window.addEventListener("pageshow", function (event) {
    if (event.persisted) busy.splice(0).forEach(release);
  });
})();
