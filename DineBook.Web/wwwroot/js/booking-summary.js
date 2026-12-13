// Booking page: a two-step flow (choose a time, then review and pay), the guest stepper and the notes counter.
// The server still checks every rule on confirm, so this script only makes the page easier to use.
(function () {
    "use strict";

    // ---- Day, reservation type and number of guests (outside the slot form) ----
    // Nothing is sent to the server here. The guest picks a reservation type, and its range limits the +/- buttons.
    // "Show times" loads the times for the date and guests on screen. HTMX replaces only #booking-results
    // (see Book.cshtml), so everything bound to elements inside it is bound again after each swap.
    var checkStale = function () { };
    var filterForm = document.querySelector("[data-filter-form]");
    if (filterForm) {
        var dateInput = filterForm.querySelector('input[type="date"]');
        var guestInput = filterForm.querySelector("[data-guests-select]");
        var stepButtons = filterForm.querySelectorAll("[data-guests-step]");
        var typeInputs = filterForm.querySelectorAll("[data-guest-type]");
        var typeNote = filterForm.querySelector("[data-type-note]");
        var notice = document.querySelector("[data-stale-notice]");

        var currentKey = function () {
            return (
                (guestInput ? guestInput.value : "") +
                "|" +
                (dateInput ? dateInput.value : "")
            );
        };
        var initialKey = currentKey();

        // Times on screen belong to the date and party size the server rendered them for
        checkStale = function () {
            var results = document.querySelector("[data-results]");
            var loaded = results
                ? results.dataset.guests + "|" + results.dataset.date
                : initialKey;
            var stale = loaded !== currentKey();
            if (notice) {
                notice.hidden = !stale;
            }
            if (results) {
                results.hidden = stale;
            }
        };

        var selectedType = function () {
            return filterForm.querySelector("[data-guest-type]:checked");
        };

        // The selected type sets the range. A count outside it moves to the type's smallest party.
        var rangeOfSelectedType = function () {
            var type = selectedType();
            return {
                min: type ? parseInt(type.dataset.min, 10) : 1,
                max: type ? parseInt(type.dataset.max, 10) : 1,
            };
        };

        var refreshStepper = function () {
            if (!guestInput) {
                return;
            }
            var range = rangeOfSelectedType();
            guestInput.min = range.min;
            guestInput.max = range.max;

            var current = parseInt(guestInput.value, 10);
            if (isNaN(current) || current < range.min || current > range.max) {
                current = range.min;
                guestInput.value = current;
            }

            var type = selectedType();
            if (typeNote && type) {
                typeNote.textContent = type.dataset.note;
            }

            // Party label next to the count (display only; the server gives the same names)
            var partyLabel = filterForm.querySelector("[data-party-label]");
            if (partyLabel) {
                var labels = ["", "Solo", "Duo", "Trio", "Quad"];
                var n = parseInt(guestInput.value, 10);
                partyLabel.textContent = labels[n] || (n >= 10 ? "Family" : n >= 5 ? "Group" : "");
            }

            stepButtons.forEach(function (button) {
                var next = current + parseInt(button.dataset.guestsStep, 10);
                button.disabled = next < range.min || next > range.max;
            });
        };

        typeInputs.forEach(function (input) {
            input.addEventListener("change", function () {
                refreshStepper();
                checkStale();
            });
        });

        stepButtons.forEach(function (button) {
            button.addEventListener("click", function () {
                var range = rangeOfSelectedType();
                var next =
                    parseInt(guestInput.value, 10) +
                    parseInt(button.dataset.guestsStep, 10);
                guestInput.value = Math.min(range.max, Math.max(range.min, next));
                refreshStepper();
                checkStale();
            });
        });

        refreshStepper();
        filterForm.addEventListener("change", checkStale);
        filterForm.addEventListener("input", checkStale);

        // The day chips are a separate form, so they must agree with the fields above.
        // A chip carries the party size now on screen (not the one from the last load) and moves the "Choose another date"
        // field to its day. Without this, Show times posted the old date and sent the guest back to the first day.
        // The chip form is replaced after every swap, so the listener sits on the document and finds it each time.
        document.addEventListener("click", function (event) {
            var chip = event.target.closest("#booking-days button[name='Input.Date']");
            if (!chip) {
                return;
            }
            var hiddenGuests = document.querySelector("#booking-days input[name='Input.Guests']");
            if (hiddenGuests && guestInput) {
                hiddenGuests.value = guestInput.value;
            }
            if (dateInput) {
                dateInput.value = chip.value;
            }
        });
    }

    // ---- Cashfree SDK ----
    // Loads the SDK on demand if the page has not loaded it yet, so confirm never falls back to the details page.
    var CASHFREE_SRC = "https://sdk.cashfree.com/js/v3/cashfree.js";
    function loadCashfree() {
        if (typeof Cashfree !== "undefined") {
            return Promise.resolve();
        }
        return new Promise(function (resolve, reject) {
            var script = document.querySelector('script[src="' + CASHFREE_SRC + '"]');
            if (!script) {
                script = document.createElement("script");
                script.src = CASHFREE_SRC;
                script.async = true;
                document.head.appendChild(script);
            }
            script.addEventListener("load", function () { resolve(); });
            script.addEventListener("error", function () {
                reject(new Error("The payment service did not load. Refresh the page and try again."));
            });
        });
    }

    // ---- Confirm and pay ----
    // Confirm on a booking with a deposit: the server books the table and starts the Cashfree payment (JSON),
    // then Cashfree's checkout opens on this page. No separate deposit page.
    function confirmAndPay(form, url) {
        var button = form.querySelector("[data-confirm]");
        var errorBox = form.querySelector("[data-confirm-error]");
        var label = button ? button.textContent : "";

        function setBusy(busy, text) {
            if (button) {
                button.disabled = busy;
                button.textContent = text || label;
            }
        }

        function fail(message) {
            setBusy(false);
            if (errorBox) {
                errorBox.textContent = message;
            }
            if (window.showToast) {
                window.showToast("danger", message);
            }
        }

        setBusy(true, "Booking your table…");
        if (errorBox) {
            errorBox.textContent = "";
        }

        fetch(url, {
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
                var data = result.data;
                if (!result.ok) {
                    throw new Error(data.error || "We could not book your table. Try again.");
                }
                // Nothing left to pay, or the payment could not start (the booking page then shows the booking)
                if (data.redirect) {
                    window.location.assign(data.redirect);
                    return;
                }
                setBusy(true, "Opening secure checkout…");
                // Straight to Cashfree: the SDK is loaded now if the page did not load it yet. No details page in between.
                return loadCashfree().then(function () {
                    var cashfree = Cashfree({ mode: data.mode });
                    return cashfree
                        .checkout({ paymentSessionId: data.sessionId, redirectTarget: "_self" })
                        .then(function (result) {
                            // The SDK reports a failure in the result. Show it on this page.
                            if (result && result.error) {
                                throw new Error(result.error.message || "Checkout could not be opened. Pay the deposit from My dining.");
                            }
                            // With redirectTarget "_self" the browser is already moving to Cashfree's page. Do not navigate here.
                            if (result && result.redirect) {
                                return;
                            }
                            // Checkout closed without going to Cashfree: the table stays booked and unpaid until the deposit is paid
                            fail("Payment was not completed. Your table is booked. Pay the deposit from My dining.");
                        });
                });
            })
            .catch(function (error) {
                fail(
                    error && error.message
                        ? error.message
                        : "Checkout could not be opened. Your table may be booked but unpaid. Pay the deposit from My dining.",
                );
            });
    }

    // ---- Time selection and the two steps ----
    function initSlotForm() {
        var progressItems = document.querySelectorAll("[data-progress]");
        var form = document.querySelector("[data-slot-form]");

        // New times always start at step 1, even if the old ones were being reviewed
        progressItems.forEach(function (item) {
            item.classList.toggle("is-current", item.dataset.progress === "choose");
            item.classList.remove("is-done");
        });
        if (!form) {
            return;
        }

        var timeOutput = form.querySelector("[data-summary-time]");
        var asideTime = document.querySelector("[data-aside-time]");
        var slotError = form.querySelector("[data-slot-error]");
        var chooseSteps = form.querySelectorAll('[data-step="choose"]');
        var reviewSteps = form.querySelectorAll('[data-step="review"]');
        var notes = form.querySelector("textarea");
        var counter = form.querySelector("[data-counter]");

        function chosenRadio() {
            return form.querySelector(".slot-radio:checked");
        }

        var nextButton = form.querySelector("[data-next]");

        // A deposit booking is confirmed by script (see confirmAndPay). Without a deposit the form posts as usual.
        var confirmUrl = form.dataset.confirmUrl;
        if (confirmUrl) {
            form.addEventListener("submit", function (event) {
                event.preventDefault();
                confirmAndPay(form, confirmUrl);
            });
        }

        function showChosenTime() {
            var chosen = chosenRadio();
            if (nextButton) {
                nextButton.textContent = chosen
                    ? "Continue with " + chosen.dataset.label
                    : "Continue to review";
            }
            var timeText =
                chosen && chosen.dataset.label ? chosen.dataset.label : "Choose a time";
            if (timeOutput) {
                timeOutput.textContent = timeText;
            }
            if (asideTime) {
                asideTime.textContent = timeText;
            }
        }

        function setProgress(reviewing) {
            progressItems.forEach(function (item) {
                var key = item.dataset.progress;
                item.classList.toggle(
                    "is-current",
                    reviewing ? key === "review" : key === "choose",
                );
                item.classList.toggle("is-done", reviewing ? key === "choose" : false);
            });
        }

        function setStep(reviewing) {
            chooseSteps.forEach(function (el) {
                el.hidden = reviewing;
            });
            reviewSteps.forEach(function (el) {
                el.hidden = !reviewing;
            });
            setProgress(reviewing);

            var heading = form.querySelector(
                reviewing ? '[data-step="review"] h3' : '[data-step="choose"] legend',
            );
            if (heading) {
                heading.setAttribute("tabindex", "-1");
                heading.focus();
            }
            form.scrollIntoView({ behavior: "smooth", block: "start" });
        }

        function updateCounter() {
            if (notes && counter) {
                counter.textContent = notes.value.length + " / " + notes.maxLength;
            }
        }

        form.addEventListener("change", function (event) {
            if (event.target && event.target.classList.contains("slot-radio")) {
                showChosenTime();
                if (slotError) {
                    slotError.textContent = "";
                }
            }
        });

        if (notes) {
            notes.addEventListener("input", updateCounter);
        }

        form.addEventListener("click", function (event) {
            var target = event.target;
            if (!(target instanceof Element)) {
                return;
            }

            if (target.closest("[data-next]")) {
                if (!chosenRadio()) {
                    if (slotError) {
                        slotError.textContent = "Select a time to continue.";
                    }
                    var first = form.querySelector(".slot-radio");
                    if (first) {
                        first.focus();
                    }
                    return;
                }
                showChosenTime();
                var notesRow = form.querySelector("[data-summary-notes-row]");
                if (notes && notesRow) {
                    notesRow.hidden = notes.value.trim() === "";
                    form.querySelector("[data-summary-notes]").textContent =
                        notes.value.trim();
                }
                setStep(true);
            }

            if (target.closest("[data-back]")) {
                setStep(false);
            }
        });

        showChosenTime();
        updateCounter();
    }

    initSlotForm();

    // ---- After "Show times" replaces the results ----
    // The listeners sit on the booking section, so they are dropped with it when another page is opened.
    var panel = document.querySelector(".booking-panel");
    if (!panel) {
        return;
    }

    // A response without the results (session ended, error page) is opened as a full page instead
    panel.addEventListener("htmx:beforeSwap", function (event) {
        var detail = event.detail;
        if (!detail.target || detail.target.id !== "booking-results") {
            return;
        }
        var html = detail.xhr.responseText || "";
        if (
            detail.xhr.status !== 200 ||
            html.indexOf('id="booking-results"') === -1
        ) {
            detail.shouldSwap = false;
            window.location.assign(detail.xhr.responseURL);
        }
    });

    var boundForm = document.querySelector("[data-slot-form]");
    panel.addEventListener("htmx:afterSettle", function () {
        // Keep the "Choose another date" field on the day whose times are shown (a chip click or Show times)
        var shown = document.querySelector("[data-results]");
        var dateField = document.querySelector('[data-filter-form] input[type="date"]');
        if (shown && dateField && shown.dataset.date) {
            dateField.value = shown.dataset.date;
        }
        checkStale();
        var current = document.querySelector("[data-slot-form]");
        if (current !== boundForm || !current) {
            boundForm = current;
            initSlotForm();
        }
    });
})();