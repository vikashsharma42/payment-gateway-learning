// Booking page: a two-step flow (choose a time, then review), the guest stepper and the notes counter.
// The server still checks every rule on confirm, so this script only makes the page easier to use.
(function () {
    'use strict';

    // ---- Guest stepper (outside the slot form) ----
    var filterForm = document.querySelector('[data-filter-form]');
    if (filterForm) {
        var guestInput = filterForm.querySelector('.guest-count');
        var stepButtons = filterForm.querySelectorAll('[data-guests-step]');

        var minGuests = guestInput ? parseInt(guestInput.min, 10) || 1 : 1;
        var maxGuests = guestInput ? parseInt(guestInput.max, 10) || 10 : 10;

        var clampGuests = function (value) {
            if (isNaN(value)) {
                return minGuests;
            }
            return Math.min(maxGuests, Math.max(minGuests, value));
        };

        var refreshStepButtons = function () {
            var current = clampGuests(parseInt(guestInput.value, 10));
            stepButtons.forEach(function (button) {
                var step = parseInt(button.dataset.guestsStep, 10);
                var next = current + step;
                button.disabled = next < minGuests || next > maxGuests;
            });
        };

        stepButtons.forEach(function (button) {
            button.addEventListener('click', function () {
                var step = parseInt(button.dataset.guestsStep, 10);
                guestInput.value = clampGuests(parseInt(guestInput.value, 10) + step);
                refreshStepButtons();
            });
        });

        guestInput.addEventListener('change', function () {
            guestInput.value = clampGuests(parseInt(guestInput.value, 10));
            refreshStepButtons();
        });

        refreshStepButtons();

        // Times on screen belong to the date and party size the page was loaded with.
        // When either changes, hide them so an out-of-date booking cannot be reviewed.
        var dateInput = filterForm.querySelector('input[type="date"]');
        var loaded = guestInput.value + '|' + (dateInput ? dateInput.value : '');
        var notice = document.querySelector('[data-stale-notice]');
        var results = document.querySelector('[data-results]');
        var checkStale = function () {
            if (!notice || !results) {
                return;
            }
            var stale = loaded !== guestInput.value + '|' + (dateInput ? dateInput.value : '');
            notice.hidden = !stale;
            results.hidden = stale;
        };
        // Reload the times shortly after a change, so there is no extra "Show times" press.
        // The wait groups quick stepper presses into one request. The button stays for the case of no script.
        var submitButton = filterForm.querySelector('[data-filter-submit]');
        var staleText = document.querySelector('[data-stale-text]');
        var timer = 0;
        var scheduleReload = function () {
            window.clearTimeout(timer);
            var changed = loaded !== guestInput.value + '|' + (dateInput ? dateInput.value : '');
            if (changed && filterForm.requestSubmit && filterForm.checkValidity()) {
                timer = window.setTimeout(function () { filterForm.requestSubmit(); }, 900);
            }
        };
        if (filterForm.requestSubmit) {
            if (submitButton) {
                submitButton.hidden = true;
            }
            if (staleText) {
                staleText.textContent = 'Updating free times…';
            }
        }
        filterForm.addEventListener('change', scheduleReload);
        stepButtons.forEach(function (button) { button.addEventListener('click', scheduleReload); });

        filterForm.addEventListener('input', checkStale);
        filterForm.addEventListener('change', checkStale);
        stepButtons.forEach(function (button) { button.addEventListener('click', checkStale); });
    }

    // ---- Time selection and the two steps ----
    var form = document.querySelector('[data-slot-form]');
    if (!form) {
        return;
    }

    var timeOutput = form.querySelector('[data-summary-time]');
    var slotError = form.querySelector('[data-slot-error]');
    var chooseSteps = form.querySelectorAll('[data-step="choose"]');
    var reviewSteps = form.querySelectorAll('[data-step="review"]');
    var progressItems = document.querySelectorAll('[data-progress]');
    var notes = form.querySelector('textarea');
    var counter = form.querySelector('[data-counter]');

    function chosenRadio() {
        return form.querySelector('.slot-radio:checked');
    }

    var nextButton = form.querySelector('[data-next]');

    function showChosenTime() {
        var chosen = chosenRadio();
        if (nextButton) {
            nextButton.textContent = chosen ? 'Continue with ' + chosen.dataset.label : 'Continue to review';
        }
        if (timeOutput) {
            timeOutput.textContent = chosen && chosen.dataset.label ? chosen.dataset.label : 'Choose a time';
        }
    }

    function setProgress(reviewing) {
        progressItems.forEach(function (item) {
            var key = item.dataset.progress;
            item.classList.toggle('is-current', reviewing ? key === 'review' : key === 'choose');
            item.classList.toggle('is-done', reviewing ? key === 'choose' : false);
        });
    }

    function setStep(reviewing) {
        chooseSteps.forEach(function (el) { el.hidden = reviewing; });
        reviewSteps.forEach(function (el) { el.hidden = !reviewing; });
        setProgress(reviewing);

        var heading = form.querySelector(reviewing ? '[data-step="review"] h3' : '[data-step="choose"] legend');
        if (heading) {
            heading.setAttribute('tabindex', '-1');
            heading.focus();
        }
        form.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }

    function updateCounter() {
        if (notes && counter) {
            counter.textContent = notes.value.length + ' / ' + notes.maxLength;
        }
    }

    form.addEventListener('change', function (event) {
        if (event.target && event.target.classList.contains('slot-radio')) {
            showChosenTime();
            if (slotError) {
                slotError.textContent = '';
            }
        }
    });

    if (notes) {
        notes.addEventListener('input', updateCounter);
    }

    form.addEventListener('click', function (event) {
        var target = event.target;
        if (!(target instanceof Element)) {
            return;
        }

        if (target.closest('[data-next]')) {
            if (!chosenRadio()) {
                if (slotError) {
                    slotError.textContent = 'Please choose a time to continue.';
                }
                var first = form.querySelector('.slot-radio');
                if (first) {
                    first.focus();
                }
                return;
            }
            showChosenTime();
            var notesRow = form.querySelector('[data-summary-notes-row]');
            if (notes && notesRow) {
                notesRow.hidden = notes.value.trim() === '';
                form.querySelector('[data-summary-notes]').textContent = notes.value.trim();
            }
            setStep(true);
        }

        if (target.closest('[data-back]')) {
            setStep(false);
        }
    });

    showChosenTime();
    updateCounter();
})();
