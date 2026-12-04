// Image placeholders: a shimmer shows in each .media-skel until its photo has loaded (see site.css).
// When a photo cannot load, img-fallback.js either shows the default dish image or swaps in a letter tile.
// The placeholder ends in both cases. No inline scripts (CSP).
(function () {
    'use strict';

    function reveal(img) {
        var wrapper = img.closest('.media-skel');
        if (wrapper) {
            wrapper.classList.add('is-loaded');
        }
    }

    // A failed photo is either replaced (letter tile) or given the default image. Only the first case needs us to act.
    function settleAfterError(img) {
        window.setTimeout(function () {
            if (!img.isConnected || !img.hasAttribute('data-fallback')) {
                reveal(img);
            }
        }, 0);
    }

    function watch(img) {
        img.addEventListener('load', function () { reveal(img); });
        img.addEventListener('error', function () { settleAfterError(img); });

        if (img.complete) {
            if (img.naturalWidth > 0) {
                reveal(img);
            } else if (img.currentSrc) {
                settleAfterError(img);
            }
        }
    }

    document.querySelectorAll('.media-skel img').forEach(watch);
})();
