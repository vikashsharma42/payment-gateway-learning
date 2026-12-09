// Image placeholders: a shimmer shows in each .media-skel until its photo has loaded (see site.css).
// When a photo cannot load, img-fallback.js either shows the default dish image or swaps in a letter tile.
// The placeholder ends in both cases. No inline scripts (CSP).
//
// This script is loaded once per full page, but the shell navigation (shell-nav.js) swaps <main> in place, so
// images that arrive later are watched too: a MutationObserver finds them as they are added.
(function () {
    'use strict';

    var WATCHED = 'revealWatched';

    function reveal(wrapper) {
        if (wrapper) {
            wrapper.classList.add('is-loaded');
        }
    }

    // A failed photo is either replaced (letter tile) or given the default image. Only the first case needs us to act.
    function settleAfterError(img, wrapper) {
        window.setTimeout(function () {
            if (!img.isConnected || !img.hasAttribute('data-fallback')) {
                reveal(wrapper);
            }
        }, 0);
    }

    function watch(img) {
        if (img.dataset[WATCHED]) {
            return;
        }
        img.dataset[WATCHED] = '1';

        // Taken now: a failed image may be replaced, and then it can no longer find its wrapper
        var wrapper = img.closest('.media-skel');

        img.addEventListener('load', function () { reveal(wrapper); });
        img.addEventListener('error', function () { settleAfterError(img, wrapper); });

        if (img.complete) {
            if (img.naturalWidth > 0) {
                reveal(wrapper);
            } else if (img.currentSrc) {
                settleAfterError(img, wrapper);
            }
        }
    }

    // Watch every photo inside a placeholder under this node (the node itself included)
    function scan(node) {
        if (!node || node.nodeType !== 1) {
            return;
        }
        if (node.matches && node.matches('.media-skel img')) {
            watch(node);
        }
        if (node.querySelectorAll) {
            node.querySelectorAll('.media-skel img').forEach(watch);
        }
    }

    scan(document.body);

    if ('MutationObserver' in window) {
        new MutationObserver(function (mutations) {
            for (var i = 0; i < mutations.length; i++) {
                var added = mutations[i].addedNodes;
                for (var j = 0; j < added.length; j++) {
                    scan(added[j]);
                }
            }
        }).observe(document.body, { childList: true, subtree: true });
    }
})();
