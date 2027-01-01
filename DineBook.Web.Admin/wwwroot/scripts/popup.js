// Shared popup host: one empty #ShowModal in the layout.
// A popup is a server-rendered partial. Popup.open(url) loads it into the host and shows it.
// A link or button with data-popup-url opens its popup on click, so pages need no popup markup of their own.
(function (window, $) {
    'use strict';

    var hostSelector = '#ShowModal';

    function host() {
        return $(hostSelector);
    }

    function nonce() {
        return $('#popup-nonce').data('nonce') || '';
    }

    function open(url, onLoaded) {
        $.get(url, function (data) {
            var html = String(data).replace(/<script(?![^>]*\b(?:nonce|src)=)/gi, '<script nonce="' + nonce() + '"');
            if (!/class="modal-dialog/.test(html)) {
                html = '<div class="modal-dialog modal-dialog-centered">' + html + '</div>';
            }
            host().html(html).modal('show');
            // bootstrap-select must be set up on the popup's selects; calling it again on a set-up select is harmless
            if ($.fn.selectpicker) {
                host().find('.selectpicker').selectpicker();
            }
            if ($.validator && $.validator.unobtrusive) {
                $.validator.unobtrusive.parse(host().find('form'));
            }
            if (typeof onLoaded === 'function') {
                onLoaded(host());
            }
        });
    }

    function close() {
        host().modal('hide');
    }

    host().on('hidden.bs.modal', function () {
        host().empty();
    });

    $(document).on('click', '[data-popup-url]', function (event) {
        event.preventDefault();
        open($(this).data('popup-url'));
    });

    window.Popup = { open: open, close: close };
})(window, jQuery);
