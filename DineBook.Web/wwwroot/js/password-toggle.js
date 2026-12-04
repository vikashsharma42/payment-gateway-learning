// Show/hide for password fields. The button sits in an .auth-field next to its input and has
// data-password-toggle. Works without a server round trip, and keeps the value unchanged.
(function () {
    'use strict';

    function attach(button) {
        var field = button.closest('.auth-field');
        var input = field ? field.querySelector('input') : null;
        if (!input) {
            return;
        }

        button.addEventListener('click', function () {
            var reveal = input.type === 'password';
            input.type = reveal ? 'text' : 'password';
            button.classList.toggle('is-visible', reveal);
            button.setAttribute('aria-pressed', reveal ? 'true' : 'false');
            button.setAttribute('aria-label', reveal ? 'Hide password' : 'Show password');
            input.focus();
        });
    }

    function init() {
        document.querySelectorAll('[data-password-toggle]').forEach(attach);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
