(function () {
    var MAX_VISIBLE = 4;
    var host = document.getElementById('toast-host');
    if (!host) return;

    // Keep toasts in the top-right corner, above page content, and announced to screen readers
    host.classList.add('toast-container', 'position-fixed', 'top-0', 'end-0', 'p-3');
    host.setAttribute('aria-live', 'polite');
    host.setAttribute('aria-atomic', 'false');

    // Icon classes for each toast type. Check the names against the icon set in wwwroot/lib.
    var ICONS = {
        success: 'ki-filled ki-check-circle',
        danger: 'ki-filled ki-cross-circle',
        warning: 'ki-filled ki-information-5',
        info: 'ki-filled ki-information-2'
    };

    // Errors stay a little longer so people can read them
    var DELAYS = { success: 4000, danger: 7000, warning: 6000, info: 4000 };

    // Hides the oldest toasts so that one more fits within MAX_VISIBLE
    function trimOldest() {
        var toasts = host.querySelectorAll('.toast');
        var excess = toasts.length - MAX_VISIBLE + 1;
        for (var i = 0; i < excess; i++) {
            if ($(toasts[i]).data('bs.toast')) $(toasts[i]).toast('hide');
            else toasts[i].remove();
        }
    }

    // Shows a toast. type: "success", "danger", "warning" or "info"
    window.showToast = function (type, message) {
        if (!window.jQuery || !$.fn.toast || !message) return;
        if (!ICONS[type]) type = 'info';

        // Skip an identical message that is already on screen
        var existing = host.querySelectorAll('.toast[data-message]');
        for (var i = 0; i < existing.length; i++) {
            if (existing[i].dataset.message === message && existing[i].classList.contains('show')) return;
        }

        trimOldest();

        var el = document.createElement('div');
        el.className = 'toast align-items-center text-white border-0 shadow';
        el.classList.add(type === 'success' ? 'bg-success' : type === 'warning' ? 'bg-warning' : type === 'info' ? 'bg-info' : 'bg-danger');
        el.setAttribute('role', type === 'danger' ? 'alert' : 'status');
        el.setAttribute('aria-live', type === 'danger' ? 'assertive' : 'polite');
        el.dataset.message = message;

        var row = document.createElement('div');
        row.className = 'd-flex';

        var body = document.createElement('div');
        body.className = 'toast-body d-flex align-items-start font-weight-bold';

        var icon = document.createElement('i');
        icon.setAttribute('aria-hidden', 'true');
        icon.className = ICONS[type] + ' flex-shrink-0';

        var text = document.createElement('span');
        text.textContent = message;

        body.appendChild(icon);
        body.appendChild(text);

        var close = document.createElement('button');
        close.type = 'button';
        close.className = 'close text-white ml-2 mr-2 m-auto';
        close.innerHTML = '<span aria-hidden="true">&times;</span>';
        close.setAttribute('data-dismiss', 'toast');
        close.setAttribute('aria-label', 'Close');

        row.appendChild(body);
        row.appendChild(close);
        el.appendChild(row);

        host.appendChild(el);

        $(el).on('hidden.bs.toast', function () { el.remove(); });

        $(el).toast({ delay: DELAYS[type] || 5000, autohide: true }).toast('show');
    };

    // Toast set by the server in TempData (see AppPageModel)
    if (host.dataset.toast) {
        try {
            var toast = JSON.parse(host.dataset.toast);
            window.showToast(toast.Type, toast.Message);
        } catch (e) {
            // Ignore malformed data
        }
    }
})();