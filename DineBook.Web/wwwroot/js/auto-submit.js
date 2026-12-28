// Submits the form of a switch as soon as it changes. Used by toggles such as table or dish availability.
(function () {
    document.addEventListener('change', function (event) {
        var el = event.target;
        if (!el || !el.matches || !el.matches('[data-auto-submit]') || !el.form) return;
        el.form.requestSubmit();
    });
})();
