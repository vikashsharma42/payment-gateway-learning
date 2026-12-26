// Popups and posts for the staff menu pages (Pages/Staff/Menu/*). One script for all of them, see docs/designing.md.
// Markup contract (set by the pages):
//   button [data-popup-url]           opens a popup page into #staff-modal
//   button/checkbox [data-post-url]   posts to that URL with one field: data-field = data-value
//   checkbox [data-post-change]       sends its checked state in the field named by that attribute
//   form [data-ajax-form]             posts with fetch; on success the popup closes and the panel refreshes
//   #staff-panel, #staff-modal, #staff-modal-dialog, #staff-alert, #staff-token
(function () {
    if (window.staffPopupReady) { return; }
    window.staffPopupReady = true;

    function panel() { return document.getElementById('staff-panel'); }
    function token() {
        var el = document.querySelector('#staff-token input');
        return el ? el.value : '';
    }

    function notify(kind, message) {
        var box = document.getElementById('staff-alert');
        box.className = 'alert alert-' + kind + ' mt-3';
        box.textContent = message;
    }

    function send(url, data) {
        data.set('__RequestVerificationToken', token());
        return fetch(url, { method: 'POST', body: data, credentials: 'same-origin', headers: { 'Accept': 'application/json' } })
            .then(function (response) {
                return response.json().catch(function () {
                    return { ok: false, message: 'Something went wrong. Try again.' };
                });
            });
    }

    function refresh() {
        return fetch(window.location.href, { credentials: 'same-origin', cache: 'no-store' })
            .then(function (response) { return response.text(); })
            .then(function (html) {
                var fresh = new DOMParser().parseFromString(html, 'text/html').getElementById('staff-panel');
                if (fresh) { panel().replaceWith(fresh); }
            });
    }

    function openPopup(url) {
        fetch(url, { credentials: 'same-origin', cache: 'no-store' })
            .then(function (response) {
                if (!response.ok) { throw new Error('popup'); }
                return response.text();
            })
            .then(function (html) {
                document.getElementById('staff-modal-dialog').innerHTML = html;
                bootstrap.Modal.getOrCreateInstance(document.getElementById('staff-modal')).show();
            })
            .catch(function () {
                notify('danger', 'Could not open this form. Try again.');
            });
    }

    function closePopup() {
        bootstrap.Modal.getOrCreateInstance(document.getElementById('staff-modal')).hide();
    }

    function fieldFrom(el) {
        var data = new FormData();
        var name = el.getAttribute('data-field');
        if (name) { data.set(name, el.getAttribute('data-value') || ''); }
        return data;
    }

    document.addEventListener('click', function (event) {
        var target = event.target instanceof Element ? event.target : null;
        if (!target) { return; }

        var popup = target.closest('[data-popup-url]');
        if (popup) {
            event.preventDefault();
            openPopup(popup.getAttribute('data-popup-url'));
            return;
        }

        var post = target.closest('[data-post-url]');
        if (post && !post.hasAttribute('data-post-change')) {
            var question = post.getAttribute('data-confirm');
            if (question && !window.confirm(question)) { return; }
            send(post.getAttribute('data-post-url'), fieldFrom(post)).then(function (result) {
                notify(result.ok ? 'success' : 'danger', result.message);
                return refresh();
            });
        }
    });

    document.addEventListener('change', function (event) {
        var toggle = event.target;
        if (!toggle.matches || !toggle.matches('[data-post-change]')) { return; }
        var data = fieldFrom(toggle);
        data.set(toggle.getAttribute('data-post-change'), toggle.checked ? 'true' : 'false');
        send(toggle.getAttribute('data-post-url'), data).then(function (result) {
            notify(result.ok ? 'success' : 'danger', result.message);
            return refresh();
        });
    });

    // Capture phase: the popup form posts here before boosted navigation (htmx) sees it
    document.addEventListener('submit', function (event) {
        var form = event.target;
        if (!form.matches || !form.matches('[data-ajax-form]')) { return; }
        event.preventDefault();

        var errorBox = form.querySelector('[data-form-error]');
        errorBox.classList.add('d-none');

        send(form.getAttribute('action') || window.location.href, new FormData(form)).then(function (result) {
            if (result.ok) {
                closePopup();
                notify('success', result.message);
                return refresh();
            }
            errorBox.textContent = result.message;
            errorBox.classList.remove('d-none');
        });
    }, true);
})();
