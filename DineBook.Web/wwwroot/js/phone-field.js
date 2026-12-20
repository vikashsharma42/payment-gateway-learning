// Phone fields: a searchable country picker with flags, and the national number grouped the way that country writes it.
// The country is still a <select> underneath, so the form submits it as before.
// A number typed with a leading + is left as typed; the server checks it against the chosen country.
(function () {
    'use strict';

    var uid = 0;

    function digitsOf(text) {
        return (text || '').replace(/\D/g, '');
    }

    function groupsOf(option) {
        var raw = option.getAttribute('data-groups') || '';
        return raw ? raw.split(',').map(function (n) { return parseInt(n, 10); }) : [];
    }

    // 9876543210 with groups 5,5 -> "98765 43210"
    function group(digits, groups) {
        var parts = [];
        var index = 0;
        groups.forEach(function (size) {
            if (index < digits.length) {
                parts.push(digits.substr(index, size));
                index += size;
            }
        });
        if (index < digits.length) {
            parts.push(digits.substr(index));
        }
        return parts.join(' ');
    }

    function flagImage(base, option) {
        var img = document.createElement('img');
        img.className = 'phone-flag';
        img.src = (base || '/img/flags/') + option.getAttribute('data-flag') + '.webp';
        img.alt = '';
        img.width = 20;
        img.height = 15;
        return img;
    }

    function buildPicker(field, select) {
        var base = select.getAttribute('data-flag-base');
        var id = 'phone-picker-' + (++uid);
        var items = [];

        var wrap = document.createElement('div');
        wrap.className = 'phone-picker';

        var button = document.createElement('button');
        button.type = 'button';
        button.className = 'phone-picker-btn';
        button.setAttribute('aria-haspopup', 'listbox');
        button.setAttribute('aria-expanded', 'false');
        button.setAttribute('aria-controls', id + '-panel');
        button.setAttribute('aria-label', 'Country code');

        var panel = document.createElement('div');
        panel.className = 'phone-picker-panel';
        panel.id = id + '-panel';
        panel.hidden = true;

        var search = document.createElement('input');
        search.type = 'search';
        search.className = 'phone-picker-search';
        search.placeholder = 'Search country or code';
        search.setAttribute('aria-label', 'Search countries');
        search.autocomplete = 'off';

        var list = document.createElement('ul');
        list.className = 'phone-picker-list';
        list.setAttribute('role', 'listbox');
        list.id = id + '-list';

        var empty = document.createElement('div');
        empty.className = 'phone-picker-empty';
        empty.textContent = 'No country matches.';
        empty.hidden = true;

        Array.prototype.forEach.call(select.options, function (option) {
            var li = document.createElement('li');
            li.className = 'phone-picker-item';
            li.setAttribute('role', 'option');
            li.setAttribute('aria-selected', 'false');
            li.tabIndex = -1;
            li.dataset.value = option.value;

            var name = document.createElement('span');
            name.className = 'name';
            name.textContent = option.getAttribute('data-name') || option.textContent;

            var dial = document.createElement('span');
            dial.className = 'dial';
            dial.textContent = option.getAttribute('data-dial') || '';

            li.appendChild(flagImage(base, option));
            li.appendChild(name);
            li.appendChild(dial);
            list.appendChild(li);

            items.push({
                li: li,
                option: option,
                name: name.textContent.toLowerCase(),
                digits: digitsOf(dial.textContent)
            });
        });

        function visibleItems() {
            return items.map(function (item) { return item.li; }).filter(function (li) { return !li.hidden; });
        }

        function applyFilter() {
            var query = search.value.trim().toLowerCase();
            var queryDigits = digitsOf(query);
            var shown = 0;
            items.forEach(function (item) {
                var match = query === ''
                    || item.name.indexOf(query) !== -1
                    || (queryDigits !== '' && item.digits.indexOf(queryDigits) !== -1);
                item.li.hidden = !match;
                if (match) { shown++; }
            });
            empty.hidden = shown > 0;
        }

        function syncSelected() {
            var option = select.options[select.selectedIndex];
            button.innerHTML = '';
            button.appendChild(flagImage(base, option));

            var label = document.createElement('span');
            label.className = 'dial';
            label.textContent = option.getAttribute('data-dial') || '';
            button.appendChild(label);

            var caret = document.createElement('span');
            caret.className = 'caret';
            caret.setAttribute('aria-hidden', 'true');
            caret.innerHTML = '<svg viewBox="0 0 12 12" width="12" height="12"><path d="M3 4.5l3 3 3-3" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"/></svg>';
            button.appendChild(caret);

            items.forEach(function (item) {
                item.li.setAttribute('aria-selected', item.option === option ? 'true' : 'false');
            });
        }

        function open() {
            panel.hidden = false;
            button.setAttribute('aria-expanded', 'true');
            search.value = '';
            applyFilter();
            var selected = list.querySelector('[aria-selected="true"]');
            if (selected && !selected.hidden) {
                selected.scrollIntoView({ block: 'nearest' });
            }
            search.focus();
        }

        function close(returnFocus) {
            panel.hidden = true;
            button.setAttribute('aria-expanded', 'false');
            if (returnFocus) {
                button.focus();
            }
        }

        function choose(value) {
            select.value = value;
            select.dispatchEvent(new Event('change', { bubbles: true }));
            syncSelected();
            close(true);
        }

        function move(li, step) {
            var visible = visibleItems();
            var next = visible[visible.indexOf(li) + step];
            if (next) {
                next.focus();
            }
        }

        button.addEventListener('click', function () {
            if (panel.hidden) {
                open();
            } else {
                close(false);
            }
        });

        search.addEventListener('input', applyFilter);
        search.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') {
                e.preventDefault();
                close(true);
            } else if (e.key === 'ArrowDown') {
                e.preventDefault();
                if (visibleItems()[0]) { visibleItems()[0].focus(); }
            } else if (e.key === 'Enter') {
                e.preventDefault();
                if (visibleItems()[0]) { choose(visibleItems()[0].dataset.value); }
            }
        });

        list.addEventListener('click', function (e) {
            var li = e.target.closest('.phone-picker-item');
            if (li) {
                choose(li.dataset.value);
            }
        });
        list.addEventListener('keydown', function (e) {
            var li = e.target.closest('.phone-picker-item');
            if (!li) { return; }
            if (e.key === 'ArrowDown') { e.preventDefault(); move(li, 1); }
            else if (e.key === 'ArrowUp') { e.preventDefault(); move(li, -1); }
            else if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); choose(li.dataset.value); }
            else if (e.key === 'Escape') { e.preventDefault(); close(true); }
        });

        // Click or tap anywhere else closes the list
        document.addEventListener('mousedown', function (e) {
            if (!panel.hidden && !wrap.contains(e.target)) {
                close(false);
            }
        });

        panel.appendChild(search);
        panel.appendChild(list);
        panel.appendChild(empty);
        wrap.appendChild(button);
        wrap.appendChild(panel);

        field.insertBefore(wrap, select);
        field.classList.add('is-enhanced');
        select.tabIndex = -1;
        select.setAttribute('aria-hidden', 'true');
        syncSelected();
        select.addEventListener('change', syncSelected);
    }

    function setup(field) {
        var select = field.querySelector('.phone-country');
        var input = field.querySelector('.phone-national');
        if (!select || !input) {
            return;
        }

        if (select.options.length) {
            buildPicker(field, select);
        }

        function reformat() {
            var option = select.options[select.selectedIndex];
            input.placeholder = option.getAttribute('data-example') || '';

            if (input.value.trim().charAt(0) === '+') {
                return;
            }

            var max = parseInt(option.getAttribute('data-max'), 10) || 15;
            input.value = group(digitsOf(input.value).slice(0, max), groupsOf(option));
        }

        select.addEventListener('change', reformat);
        input.addEventListener('input', reformat);
        reformat();
    }

    function init() {
        document.querySelectorAll('.phone-field:not(.is-enhanced)').forEach(setup);
    }

    init();
    // Admin pages open without a full load, so set up the fields of the new page too
    document.addEventListener('htmx:afterSettle', init);
    // Back and Forward restore the markup without its listeners: build the pickers again
    document.addEventListener('htmx:historyRestore', function () {
        document.querySelectorAll('.phone-picker').forEach(function (picker) {
            picker.parentElement.classList.remove('is-enhanced');
            picker.remove();
        });
        init();
    });
})();
