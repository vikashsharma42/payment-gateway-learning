// Dish photos: when a photo fails to load, show the default dish image instead of a broken-image icon.
// Applies to img[data-fallback="<default image url>"]. A tile with a letter is used only if the default fails too.
// No inline scripts (CSP).
(function () {
    'use strict';

    function swapToLetter(img) {
        var tile = document.createElement('div');
        tile.className = 'dish-card-fallback';
        tile.setAttribute('aria-hidden', 'true');
        tile.textContent = (img.alt || '?').charAt(0).toUpperCase();
        img.replaceWith(tile);
    }

    function useDefault(img) {
        var fallback = img.getAttribute('data-fallback');
        if (fallback && img.getAttribute('src') !== fallback) {
            img.addEventListener('error', function () { swapToLetter(img); }, { once: true });
            img.src = fallback;
        } else {
            swapToLetter(img);
        }
    }

    function init() {
        document.querySelectorAll('img[data-fallback]').forEach(function (img) {
            // An image can fail before this script runs
            if (img.complete && img.naturalWidth === 0) {
                useDefault(img);
                return;
            }
            img.addEventListener('error', function () { useDefault(img); }, { once: true });
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
