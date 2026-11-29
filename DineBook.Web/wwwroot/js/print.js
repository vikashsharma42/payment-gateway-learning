// "Print receipt" buttons. The page's own styles hide the navigation when printing (see site.css).
(function () {
    'use strict';

    document.querySelectorAll('[data-print]').forEach(function (button) {
        button.addEventListener('click', function () {
            window.print();
        });
    });
})();
