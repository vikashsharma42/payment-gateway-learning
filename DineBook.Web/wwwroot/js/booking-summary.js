// Booking page: a two-step flow (choose a time, then review), the guest stepper and the notes counter.
// The server still checks every rule on confirm, so this script only makes the page easier to use.
(function () {
    'use strict';

    // ---- Day and party size (outside the slot form) ----
    // Changing the date or party size makes no server call. It marks the times on screen as out of date,
    // and the guest chooses "Show times" to load the new ones.
    var filterForm = document.querySelector('[data-filter-form]');
    if (filterForm) {
        var dateInput = filterForm.querySelector('input[type="date"]');
        var guestSelect = filterForm.querySelector('[data-guests-select]');
        var notice = document.querySelector('[data-stale-notice]');
        var results = document.querySelector('[data-results]');

        var currentKey = function () {
            return (guestSelect ? guestSelect.value : '') + '|' + (dateInput ? dateInput.value : '');
        };
        var loaded = currentKey();

        var checkStale = function () {
            var stale = loaded !== currentKey();
            if (notice) {
                notice.hidden = !stale;
            }
            if (results) {
                results.hidden = stale;
            }
        };

        filterForm.addEventListener('change', checkStale);
        filterForm.addEventListener('input', checkStale);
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
