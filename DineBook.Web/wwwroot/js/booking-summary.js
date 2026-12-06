// Booking page: a two-step flow (choose a time, then review), the guest stepper and the notes counter.
// The server still checks every rule on confirm, so this script only makes the page easier to use.
(function () {
    'use strict';

    // ---- Day, reservation type and number of guests (outside the slot form) ----
    // Nothing is sent to the server here. The guest picks a reservation type, and its range limits the +/- buttons.
    // "Show times" loads the times for the date and guests on screen.
    var filterForm = document.querySelector('[data-filter-form]');
    if (filterForm) {
        var dateInput = filterForm.querySelector('input[type="date"]');
        var guestInput = filterForm.querySelector('[data-guests-select]');
        var stepButtons = filterForm.querySelectorAll('[data-guests-step]');
        var typeInputs = filterForm.querySelectorAll('[data-guest-type]');
        var typeNote = filterForm.querySelector('[data-type-note]');
        var notice = document.querySelector('[data-stale-notice]');
        var results = document.querySelector('[data-results]');

        var currentKey = function () {
            return (guestInput ? guestInput.value : '') + '|' + (dateInput ? dateInput.value : '');
        };
        var loaded = currentKey();

        // Times on screen belong to the date and party size the page was loaded with
        var checkStale = function () {
            var stale = loaded !== currentKey();
            if (notice) {
                notice.hidden = !stale;
            }
            if (results) {
                results.hidden = stale;
            }
        };

        var selectedType = function () {
            return filterForm.querySelector('[data-guest-type]:checked');
        };

        // The selected type sets the range. A count outside it moves to the type's smallest party.
        var rangeOfSelectedType = function () {
            var type = selectedType();
            return {
                min: type ? parseInt(type.dataset.min, 10) : 1,
                max: type ? parseInt(type.dataset.max, 10) : 1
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

            stepButtons.forEach(function (button) {
                var next = current + parseInt(button.dataset.guestsStep, 10);
                button.disabled = next < range.min || next > range.max;
            });
        };

        typeInputs.forEach(function (input) {
            input.addEventListener('change', function () {
                refreshStepper();
                checkStale();
            });
        });

        stepButtons.forEach(function (button) {
            button.addEventListener('click', function () {
                var range = rangeOfSelectedType();
                var next = parseInt(guestInput.value, 10) + parseInt(button.dataset.guestsStep, 10);
                guestInput.value = Math.min(range.max, Math.max(range.min, next));
                refreshStepper();
                checkStale();
            });
        });

        refreshStepper();
        filterForm.addEventListener('change', checkStale);
        filterForm.addEventListener('input', checkStale);
    }

    // ---- Time selection and the two steps ----
    var form = document.querySelector('[data-slot-form]');
    if (!form) {
        return;
    }

    var timeOutput = form.querySelector('[data-summary-time]');
    var asideTime = document.querySelector('[data-aside-time]');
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
        var timeText = chosen && chosen.dataset.label ? chosen.dataset.label : 'Choose a time';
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
