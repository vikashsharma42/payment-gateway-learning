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

    function showChosenTime() {
        var chosen = chosenRadio();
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
        // RECONSTRUCTED: update the summary when a time is picked
        var target = event.target;
        if (target.classList && target.classList.contains('slot-radio')) {
            showChosenTime();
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
            // RECONSTRUCTED: the rest of this branch
            if (slotError) {
                slotError.textContent = '';
            }
            setStep(true);
            return;
        }

        // RECONSTRUCTED: the back button
        if (target.closest('[data-back]')) {
            setStep(false);
        }
    });

    showChosenTime();
    updateCounter();
})();