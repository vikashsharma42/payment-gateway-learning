(function () {
    // Marks an email input as taken when an account already uses it.
    // Inputs opt in with data-check-url="<handler url>". Optional data-check-scope="<selector of the
    // restaurant select>" limits the check to that restaurant. The server still checks on submit.
    // Each answer is remembered for this page, and a newer check cancels one still in flight.
    var answers = Object.create(null);

    function clearFeedback(input) {
        input.classList.remove('is-invalid');
        var old = input.parentElement.querySelector('[data-email-feedback]');
        if (old) old.remove();
    }

    function showTaken(input) {
        input.classList.add('is-invalid');
        var fb = document.createElement('div');
        fb.className = 'invalid-feedback d-block';
        fb.setAttribute('data-email-feedback', '');
        fb.textContent = 'An account with this email already exists.';
        input.insertAdjacentElement('afterend', fb);
    }

    // Adds the chosen restaurant to the check. An empty value means an administrator account.
    function restaurantParam(input) {
        var select = input.dataset.checkScope ? document.querySelector(input.dataset.checkScope) : null;
        return select ? '&restaurantId=' + encodeURIComponent(select.value) : '';
    }

    function check(input) {
        var value = input.value.trim();
        clearFeedback(input);
        if (!value || input.validity.typeMismatch) return;

        var url = input.dataset.checkUrl + '&email=' + encodeURIComponent(value) + restaurantParam(input);

        if (Object.prototype.hasOwnProperty.call(answers, url)) {
            if (!answers[url]) showTaken(input);
            return;
        }

        if (input._checkController) input._checkController.abort();
        var controller = typeof AbortController === 'function' ? new AbortController() : null;
        input._checkController = controller;

        fetch(url, {
            credentials: 'same-origin',
            headers: { 'Accept': 'application/json' },
            signal: controller ? controller.signal : undefined
        })
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (data) {
                if (!data) return;
                answers[url] = !!data.available;
                // Ignore a reply for an email the user has already changed
                if (data.available || input.value.trim() !== value) return;
                showTaken(input);
            })
            .catch(function () { /* cancelled, or the server checks again on submit */ });
    }

    document.querySelectorAll('input[data-check-url]').forEach(function (input) {
        input.addEventListener('blur', function () { check(input); });
        input.addEventListener('input', function () { clearFeedback(input); });

        // Changing the restaurant changes which accounts count as taken, so check again
        var scope = input.dataset.checkScope ? document.querySelector(input.dataset.checkScope) : null;
        if (scope) scope.addEventListener('change', function () { check(input); });
    });
})();
