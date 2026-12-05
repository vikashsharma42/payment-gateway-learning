// Live search on the admin users page. After the admin stops typing for 300 ms, matching users appear in a list.
// Each request asks the server for one page (8 users), and "Show more" asks for the next one.
// Requests are debounced, a finished answer is reused for the same term and page, and a newer term cancels
// the request still in flight. Choosing a user searches for that user's email in the table below.
// No inline scripts (CSP).
(function () {
    'use strict';

    var DELAY_MS = 300;
    var MIN_CHARS = 2;     // matches the server rule
    var PAGE_SIZE = 8;
    var SKELETON_ROWS = 3; 

    var box = document.querySelector('[data-user-search]');
    if (!box) return;

    var input = box.querySelector('input[name="Search"]');
    var panel = box.querySelector('.suggest-panel');
    var list = box.querySelector('[data-suggest-list]');
    var status = box.querySelector('[data-suggest-status]');
    var more = box.querySelector('[data-suggest-more]');
    var baseUrl = box.getAttribute('data-search-url');
    var form = input.form;

    var timer = 0;
    var controller = null;
    var currentTerm = '';
    var nextPage = 1;
    var answers = Object.create(null);   // "term|page" -> server reply
    var inFlight = Object.create(null);  // "term|page" -> promise of the reply

    function open() {
        panel.hidden = false;
        input.setAttribute('aria-expanded', 'true');
    }

    function close() {
        panel.hidden = true;
        input.setAttribute('aria-expanded', 'false');
    }

    function setStatus(text) {
        status.textContent = text;
    }

    // Asks for one page. Shares a request already in flight for the same term and page.
    function fetchPage(term, page) {
        var key = term + '|' + page;
        if (answers[key]) return Promise.resolve(answers[key]);
        if (inFlight[key]) return inFlight[key];

        controller = typeof AbortController === 'function' ? new AbortController() : null;

        var url = baseUrl + '&term=' + encodeURIComponent(term) + '&page=' + page + '&pageSize=' + PAGE_SIZE;
        var request = fetch(url, {
            credentials: 'same-origin',
            headers: { 'Accept': 'application/json' },
            signal: controller ? controller.signal : undefined
        })
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (data) {
                delete inFlight[key];
                if (data) answers[key] = data;
                return data;
            }, function () {
                delete inFlight[key];
                return null; // cancelled or failed: the table search still works
            });

        inFlight[key] = request;
        return request;
    }

    function addItem(user) {
        var li = document.createElement('li');
        var button = document.createElement('button');
        button.type = 'button';
        button.className = 'suggest-item';
        button.setAttribute('role', 'option');
        button.dataset.email = user.email;

        var name = document.createElement('span');
        name.className = 'fw-semibold d-block';
        name.textContent = user.name || user.email;

        var detail = document.createElement('span');
        detail.className = 'small text-muted d-block';
        detail.textContent = user.email + ' · ' + user.role;

        button.appendChild(name);
        button.appendChild(detail);
        li.appendChild(button);
        list.appendChild(li);
    }

    function render(data, term) {
        // Ignore a reply for a term the admin has already changed
        if (term !== currentTerm) return;

        if (nextPage === 1) list.innerHTML = '';
        data.items.forEach(addItem);

        var total = list.children.length;
        if (total === 0) {
            setStatus('No users match "' + term + '".');
        } else {
            setStatus('');
        }

        more.hidden = !data.hasNext;
        nextPage = data.page + 1;
        open();
    }

    // Placeholder rows keep the panel's size while the first page loads. They are hidden from assistive
    // technology; the status line carries the same message for screen readers.
    function showSkeleton() {
        list.innerHTML = '';
        for (var i = 0; i < SKELETON_ROWS; i++) {
            var li = document.createElement('li');
            li.className = 'suggest-skel';
            li.setAttribute('aria-hidden', 'true');
            var wide = document.createElement('span');
            wide.className = 'skel-line';
            var short = document.createElement('span');
            short.className = 'skel-line skel-line-short';
            li.appendChild(wide);
            li.appendChild(short);
            list.appendChild(li);
        }
    }

    function search(term) {
        // A newer term makes the request still in flight pointless, so cancel it before the term changes
        if (controller) controller.abort();
        currentTerm = term;
        nextPage = 1;
        more.hidden = true;
        // A page already answered for this term is shown at once, without placeholders
        if (answers[term + '|1']) list.innerHTML = '';
        else showSkeleton();
        setStatus('Searching…');
        panel.setAttribute('aria-busy', 'true');
        open();

        fetchPage(term, 1).then(function (data) {
            if (term !== currentTerm) return; // a newer term has taken over the panel
            panel.removeAttribute('aria-busy');
            if (data) {
                render(data, term);
            } else {
                // Failed: no placeholder or stale rows stay in the panel
                list.innerHTML = '';
                setStatus('Suggestions are unavailable right now.');
                open();
            }
        });
    }

    input.addEventListener('input', function () {
        var term = input.value.trim();
        window.clearTimeout(timer);

        if (term.length < MIN_CHARS) {
            currentTerm = '';
            close();
            return;
        }

        timer = window.setTimeout(function () { search(term); }, DELAY_MS);
    });

    more.addEventListener('click', function () {
        var term = currentTerm;
        var page = nextPage;
        more.disabled = true;
        fetchPage(term, page).then(function (data) {
            more.disabled = false;
            if (data) render(data, term);
        });
    });

    // Choosing a user puts the email in the box and runs the table search for it
    list.addEventListener('click', function (event) {
        var button = event.target.closest('[data-email]');
        if (!button) return;
        input.value = button.dataset.email;
        close();
        if (form.requestSubmit) form.requestSubmit();
        else form.submit();
    });

    document.addEventListener('click', function (event) {
        if (!box.contains(event.target)) close();
    });

    input.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') close();
    });
})();
