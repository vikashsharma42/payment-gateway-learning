// Menu page: the category chip for the section on screen is highlighted, and tapping a chip scrolls to its section.
(function () {
    'use strict';

    var chips = document.querySelectorAll('.menu-chip');
    if (!chips.length || !('IntersectionObserver' in window)) {
        return;
    }

    var sections = document.querySelectorAll('.menu-section');

    // Scrolls only the chip row sideways, so the active chip stays visible without moving the page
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
        var offset = chipBox.left - rowBox.left - (row.clientWidth - chipBox.width) / 2;
        row.scrollTo({ left: row.scrollLeft + offset, behavior: 'smooth' });
    }

    function setActive(id) {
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

    // A section counts as current while it crosses the upper-middle of the screen
    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (entry.isIntersecting) {
                setActive(entry.target.id);
            }
        });
    }, { rootMargin: '-30% 0px -60% 0px' });

    sections.forEach(function (section) {
        observer.observe(section);
    });

    if (sections.length) {
        setActive(sections[0].id);
    }
})();
