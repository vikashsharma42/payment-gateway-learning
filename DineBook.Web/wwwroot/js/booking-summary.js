// Booking page: pick a day, party size and time, review, then confirm.
// Changing the day or party size refreshes the times straight away (the page still works without this script).
// The server checks every rule on confirm; this script only makes the page quicker and clearer to use.
(function () {
    'use strict';

    // ---- Day and party size (outside the slot form) ----
    var filterForm = document.querySelector('[data-filter-form]');
    var refreshTimer = null;

    // Waits briefly so a run of + / - clicks produces one page load, not several
    function scheduleRefresh(delay) {
        if (!filterForm || typeof filterForm.requestSubmit !== 'function') {
            return;
        }
        window.clearTimeout(refreshTimer);
        refreshTimer = window.setTimeout(function () {
            filterForm.requestSubmit();
        }, delay);
    }

    if (filterForm) {
        var guestInput = filterForm.querySelector('.guest-count');
        var dateInput = filterForm.querySelector('input[type="date"]');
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
                scheduleRefresh(500);
            });
        });

        guestInput.addEventListener('change', function () {
            guestInput.value = clampGuests(parseInt(guestInput.value, 10));
            refreshStepButtons();
            scheduleRefresh(500);
        });

        if (dateInput) {
            dateInput.addEventListener('change', function () {
                scheduleRefresh(0);
            });
        }

        refreshStepButtons();
    }

    // ---- Time selection and the two steps ----
    var form = document.querySelector('[data-slot-form]');
    if (!form) {
        return;
    }

    var filterCard = document.querySelector('[data-filter-card]');
    var timeOutput = form.querySelector('[data-summary-time]');
    var footerHint = form.querySelector('[data-footer-hint]');
    var slotError = form.querySelector('[data-slot-error]');
    var chooseSteps = form.querySelectorAll('[data-step="choose"]');
    var reviewSteps = form.querySelectorAll('[data-step="review"]');
    var progressItems = document.querySelectorAll('[data-progress]');
    var notes = form.querySelector('textarea');
    var counter = form.querySelector('[data-counter]');
    var dateLabel = form.dataset.dateLabel || '';
    var guestsLabel = form.dataset.guestsLabel || '';

    function chosenRadio() {
        return form.querySelector('.slot-radio:checked');
    }

    // Shows the chosen time in the review and in the footer line, e.g. "Tue, 08 Dec · 7:00 PM · 2 guests"
    function showChosenTime() {
        var chosen = chosenRadio();
        var label = chosen && chosen.dataset.label ? chosen.dataset.label : '';

        if (timeOutput) {
            timeOutput.textContent = label || 'Choose a time';
        }

        if (footerHint) {
            footerHint.textContent = label
                ? [dateLabel, label, guestsLabel].filter(Boolean).join(' · ')
                : 'Pick a time to continue';
            footerHint.classList.toggle('is-ready', Boolean(label));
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

        // The day and party size are changed before the review. Hiding them there avoids a reload that would lose it.
        if (filterCard) {
            filterCard.hidden = reviewing;
        }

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
            setStep(true);
        }

        if (target.closest('[data-back]')) {
            setStep(false);
        }
    });

    showChosenTime();
    updateCounter();
})();
