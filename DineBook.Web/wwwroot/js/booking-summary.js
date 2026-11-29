// Booking page: two steps (choose a time, then review). The server still checks everything on confirm.
(function () {
    'use strict';

    var form = document.querySelector('[data-slot-form]');
    if (!form) {
        return;
    }

    var timeOutput = form.querySelector('[data-summary-time]');
    var slotError = form.querySelector('[data-slot-error]');
    var chooseSteps = form.querySelectorAll('[data-step="choose"]');
    var reviewSteps = form.querySelectorAll('[data-step="review"]');

    function chosenRadio() {
        return form.querySelector('.slot-radio:checked');
    }

    function showChosenTime() {
        var chosen = chosenRadio();
        if (timeOutput) {
            timeOutput.textContent = chosen && chosen.dataset.label ? chosen.dataset.label : 'Choose a time above';
        }
    }

    function setStep(reviewing) {
        chooseSteps.forEach(function (el) { el.hidden = reviewing; });
        reviewSteps.forEach(function (el) { el.hidden = !reviewing; });
        var heading = form.querySelector(reviewing ? '[data-step="review"] h3' : '[data-step="choose"] legend');
        if (heading) {
            heading.setAttribute('tabindex', '-1');
            heading.focus();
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

    form.addEventListener('click', function (event) {
        var target = event.target;
        if (!(target instanceof Element)) {
            return;
        }

        if (target.closest('[data-next]')) {
            if (!chosenRadio()) {
                if (slotError) {
                    slotError.textContent = 'Please choose a time.';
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
})();
