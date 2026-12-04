(function () {
    // Marks an email input as taken when an account already uses it.
    // Inputs opt in with data-check-url="<handler url>". Optional data-check-scope="<selector of the
    // restaurant select>" limits the check to that restaurant. The server still checks on submit.
    // Each request is sent once per page: a finished answer is kept, and a request still in flight is shared
    // by every caller that asks for the same address.
    var answers = Object.create(null);   // url -> true when the email is free
    var inFlight = Object.create(null);  // url -> promise of the answer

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

    // Resolves to true (free), false (taken), or null (no answer). Never sends the same address twice.
    function lookup(url) {
        if (Object.prototype.hasOwnProperty.call(answers, url)) {
            return Promise.resolve(answers[url]);
        }
        if (inFlight[url]) {
            return inFlight[url];
        }

        var request = fetch(url, {
            credentials: 'same-origin',
            headers: { 'Accept': 'application/json' }
        })
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (data) {
                delete inFlight[url];
                if (!data) return null;
                answers[url] = !!data.available;
                return answers[url];
            }, function () {
                delete inFlight[url];
                return null; // the server checks again on submit
            });

        inFlight[url] = request;
        return request;
    }

    function check(input) {
        var value = input.value.trim();
        clearFeedback(input);
        if (!value || input.validity.typeMismatch) return;

        var url = input.dataset.checkUrl + '&email=' + encodeURIComponent(value) + restaurantParam(input);

        lookup(url).then(function (available) {
            // Ignore a reply for an email the user has already changed
            if (available === false && input.value.trim() === value) {
                showTaken(input);
            }
        });
    }

    document.querySelectorAll('input[data-check-url]').forEach(function (input) {
        input.addEventListener('blur', function () { check(input); });
        input.addEventListener('input', function () { clearFeedback(input); });

        // Changing the restaurant changes which accounts count as taken, so check again
        var scope = input.dataset.checkScope ? document.querySelector(input.dataset.checkScope) : null;
        if (scope) scope.addEventListener('change', function () { check(input); });
    });
})();
