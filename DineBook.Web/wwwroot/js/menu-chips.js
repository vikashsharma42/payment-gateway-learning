// Menu page and pre-order section: sticky category chips.
// - Tapping a chip smoothly scrolls to its section, just below the sticky chip bar. The URL is never changed.
// - While scrolling, the chip of the section on screen is highlighted and kept in view inside the chip row.
//   Section positions are measured when the layout changes (resize, or a size change seen by a
//   ResizeObserver), not on every scroll frame. A scroll frame only compares the cached positions with
//   the scroll position, so it does not force the browser to lay out the page.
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
    var lineOffset = 0;    // distance from the top of the window to the line where a section becomes current
    var tops = [];         // each section's top in page coordinates (cached, see measure)

    // The main navbar (sticky, see site.css) sits above the chip bar. Both heights change with the screen size.
    var navbar = document.querySelector('.customer-header');

    function navbarHeight() {
        return navbar ? navbar.offsetHeight : 0;
    }

    function offset() {
        return navbarHeight() + bar.offsetHeight + 16;
    }

    // Reads the layout once and keeps the results. Runs on load, on resize and when a size changes.
    // --menu-top: where the chip bar sticks (just below the navbar)
    // --menu-nav-h: the whole stuck stack, used by sections for their scroll offset (see site.css)
    function measure() {
        var top = navbarHeight();
        document.documentElement.style.setProperty('--menu-top', top + 'px');
        document.documentElement.style.setProperty('--menu-nav-h', (top + bar.offsetHeight) + 'px');
        lineOffset = offset() + 8;
        tops = sections.map(function (section) {
            return section.getBoundingClientRect().top + window.scrollY;
        });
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

    // The current section is the last one whose top has passed under the bar.
    // Uses the cached positions only: no layout read.
    function currentSection() {
        var line = window.scrollY + lineOffset;
        var index = 0;
        for (var i = 0; i < tops.length; i++) {
            if (tops[i] <= line) {
                index = i;
            } else {
                break;
            }
        }
        // At the very bottom the last section can be too short to reach the line
        if (window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2) {
            index = sections.length - 1;
        }
        return sections[index];
    }

    function syncToScroll() {
        setActive(currentSection().id);
    }

    // One update per animation frame while scrolling
    function onScroll() {
        if (ticking || Date.now() < lockUntil) {
            return;
        }
        ticking = true;
        window.requestAnimationFrame(function () {
            ticking = false;
            syncToScroll();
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
            syncToScroll();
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
        syncToScroll();
    });
    window.addEventListener('resize', function () {
        measure();
        syncToScroll();
    });

    // A section, the chip bar or the navbar changes size (images loading, text wrapping, a new breakpoint):
    // positions are measured again. Browsers without ResizeObserver still measure on resize and scrollend.
    if ('ResizeObserver' in window) {
        var observer = new ResizeObserver(function () {
            measure();
            syncToScroll();
        });
        sections.forEach(function (section) { observer.observe(section); });
        observer.observe(bar);
        if (navbar) {
            observer.observe(navbar);
        }
    }

    measure();

    // Start from wherever the page is scrolled to; the page is never scrolled on load
    setActive(currentSection().id);
})();
