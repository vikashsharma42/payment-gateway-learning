// Menu page and pre-order section: sticky category chips.
// - Tapping a chip smoothly scrolls to its section, just below the sticky chip bar, and updates the URL hash.
// - While scrolling, the chip of the section on screen is highlighted and kept in view inside the chip row.
// No inline scripts (CSP).
(function () {
    'use strict';

    var bar = document.querySelector('.menu-chips');
    var chips = Array.prototype.slice.call(document.querySelectorAll('.menu-chip'));
    var sections = Array.prototype.slice.call(document.querySelectorAll('.menu-section'));
    if (!bar || !chips.length || !sections.length) {
        return;
    }

    var reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var activeId = null;
    var lockUntil = 0;     // while a chip-click scroll is running, the scroll spy stays quiet
    var lockTimer = 0;
    var ticking = false;

    // The bar's height changes with the screen size; sections use it for their scroll offset (see site.css)
    function measureBar() {
        document.documentElement.style.setProperty('--menu-nav-h', bar.offsetHeight + 'px');
    }

    function offset() {
        return bar.offsetHeight + 16;
    }

    // Moves only the chip row sideways, so the page itself does not move
    function keepInRow(chip) {
        var row = chip.closest('.menu-chip-list');
        if (!row) {
            return;
        }
        var rowBox = row.getBoundingClientRect();
        var chipBox = chip.getBoundingClientRect();
        if (chipBox.left >= rowBox.left && chipBox.right <= rowBox.right) {
            return;
        }
        var delta = chipBox.left - rowBox.left - (row.clientWidth - chipBox.width) / 2;
        row.scrollTo({ left: row.scrollLeft + delta, behavior: reduceMotion ? 'auto' : 'smooth' });
    }

    function setActive(id) {
        if (id === activeId) {
            return;
        }
        activeId = id;
        chips.forEach(function (chip) {
            var on = chip.getAttribute('href') === '#' + id;
            chip.classList.toggle('is-active', on);
            if (on) {
                chip.setAttribute('aria-current', 'true');
                keepInRow(chip);
            } else {
                chip.removeAttribute('aria-current');
            }
        });
    }

    // The current section is the last one whose top has passed under the bar
    function currentSection() {
        var line = offset() + 8;
        var current = sections[0];
        for (var i = 0; i < sections.length; i++) {
            if (sections[i].getBoundingClientRect().top <= line) {
                current = sections[i];
            } else {
                break;
            }
        }
        // At the very bottom the last section can be too short to reach the line
        if (window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2) {
            current = sections[sections.length - 1];
        }
        return current;
    }

    function onScroll() {
        if (ticking || Date.now() < lockUntil) {
            return;
        }
        ticking = true;
        window.requestAnimationFrame(function () {
            ticking = false;
            setActive(currentSection().id);
        });
    }

    function setHash(id) {
        // replaceState changes the address without the browser jumping to the anchor or adding history entries
        if (window.history && window.history.replaceState) {
            window.history.replaceState(null, '', '#' + id);
        }
    }

    function scrollToSection(section, smooth) {
        var top = section.getBoundingClientRect().top + window.scrollY - offset();
        window.scrollTo({ top: Math.max(0, top), behavior: smooth && !reduceMotion ? 'smooth' : 'auto' });
    }

    // Holds the spy until the scroll settles (scrollend, or a timeout where it is not supported)
    function lockSpy() {
        lockUntil = Date.now() + 1200;
        window.clearTimeout(lockTimer);
        lockTimer = window.setTimeout(function () {
            lockUntil = 0;
            onScroll();
        }, 1250);
    }

    chips.forEach(function (chip) {
        chip.addEventListener('click', function (event) {
            var id = (chip.getAttribute('href') || '').substring(1);
            var section = document.getElementById(id);
            if (!section) {
                return;
            }
            event.preventDefault();
            setActive(id);
            setHash(id);
            lockSpy();
            scrollToSection(section, true);
        });
    });

    window.addEventListener('scroll', onScroll, { passive: true });
    window.addEventListener('scrollend', function () {
        lockUntil = 0;
        onScroll();
    });
    window.addEventListener('resize', function () {
        measureBar();
        onScroll();
    });

    measureBar();

    // Opened with a hash (e.g. #menu-section-3): go to that section once the bar is measured
    var initial = window.location.hash ? document.getElementById(window.location.hash.substring(1)) : null;
    if (initial && sections.indexOf(initial) !== -1) {
        setActive(initial.id);
        scrollToSection(initial, false);
    } else {
        setActive(sections[0].id);
    }
})();
