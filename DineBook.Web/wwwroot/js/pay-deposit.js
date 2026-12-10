// My dining: "Pay deposit" posts to the PayDeposit handler, which starts the Cashfree payment and answers JSON.
// This script then opens Cashfree's checkout on the same page. No separate deposit page.
(function () {
  "use strict";

  document.querySelectorAll("[data-pay-deposit]").forEach(function (form) {
    form.addEventListener("submit", function (event) {
      event.preventDefault();

      var button = form.querySelector("[data-pay-deposit-button]");
      var label = button ? button.textContent : "";

      function setBusy(busy, text) {
        if (button) {
          button.disabled = busy;
          button.textContent = text || label;
        }
      }

      function fail(message) {
        setBusy(false);
        if (window.showToast) {
          window.showToast("danger", message);
        }
      }

      if (typeof Cashfree === "undefined") {
        fail("The payment library did not load. Refresh the page and try again.");
        return;
      }

      setBusy(true, "Opening secure checkout…");

      fetch(form.action, {
        method: "POST",
        body: new FormData(form),
        credentials: "same-origin",
        headers: { Accept: "application/json" },
      })
        .then(function (response) {
          return response
            .json()
            .catch(function () {
              return {};
            })
            .then(function (data) {
              return { ok: response.ok, data: data };
            });
        })
        .then(function (result) {
          if (!result.ok) {
            throw new Error(result.data.error || "We couldn't start your payment. Please try again.");
          }
          var cashfree = Cashfree({ mode: result.data.mode });
          return cashfree
            .checkout({ paymentSessionId: result.data.sessionId, redirectTarget: "_self" })
            .then(function () {
              // Checkout closed without going to Cashfree's page: the deposit is still unpaid
              setBusy(false);
            });
        })
        .catch(function (error) {
          fail(error && error.message ? error.message : "Could not open checkout. Please try again.");
        });
    });
  });
})();
