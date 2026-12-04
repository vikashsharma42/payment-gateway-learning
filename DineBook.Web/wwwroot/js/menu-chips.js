// Menu page and pre-order section: sticky category chips.
// - Tapping a chip smoothly scrolls to its section, just below the sticky chip bar. The URL is never changed.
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

    // The main navbar (sticky, see site.css) sits above the chip bar. Both heights change with the screen size.
    var navbar = document.querySelector('.customer-header');

    function navbarHeight() {
        return navbar ? navbar.offsetHeight : 0;
    }

    // --menu-top: where the chip bar sticks (just below the navbar)
    // --menu-nav-h: the whole stuck stack, used by sections for their scroll offset (see site.css)
    function measureBar() {
        var top = navbarHeight();
        document.documentElement.style.setProperty('--menu-top', top + 'px');
        document.documentElement.style.setProperty('--menu-nav-h', (top + bar.offsetHeight) + 'px');
    }

    function offset() {
        return navbarHeight() + bar.offsetHeight + 16;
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
            // The default anchor jump is cancelled so the address bar keeps the page's own URL
            event.preventDefault();
            setActive(id);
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

    // Start from wherever the page is scrolled to; the page is never scrolled on load
    setActive(currentSection().id);
})();
