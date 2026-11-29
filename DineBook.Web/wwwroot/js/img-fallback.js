// Dish photos: when a photo fails to load, show the dish's first letter on the same tile
// instead of a broken-image icon. Applies to img[data-fallback]. No inline scripts (CSP).
(function () {
    'use strict';

    function swap(img) {
        var tile = document.createElement('div');
        tile.className = 'dish-card-fallback';
        tile.setAttribute('aria-hidden', 'true');
        tile.textContent = (img.alt || '?').charAt(0).toUpperCase();
        img.replaceWith(tile);
    }

    function init() {
        document.querySelectorAll('img[data-fallback]').forEach(function (img) {
            // An image can fail before this script runs
            if (img.complete && img.naturalWidth === 0) {
                swap(img);
                return;
            }
            img.addEventListener('error', function () { swap(img); }, { once: true });
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
