// Pages any table marked data-paginate="N" (N rows per page) in the browser. For small lists that the server sends in full.
// A row followed by its edit row (a row with a different cell count) moves with it.
(function () {
    'use strict';

    // Groups of rows: each data row with the rows that follow it. Rows before the first data row (for example an empty-state row) are not paged.
    function groupsOf(table) {
        var tbody = table.tBodies[0];
        var headerRow = table.tHead && table.tHead.rows[0];
        if (!tbody || !headerRow) return [];

        var columns = headerRow.cells.length;
        var groups = [];
        Array.prototype.forEach.call(tbody.rows, function (row) {
            if (row.cells.length === columns) {
                groups.push([row]);
            } else if (groups.length > 0) {
                groups[groups.length - 1].push(row);
            }
        });
        return groups;
    }

    function setup(table) {
        var size = Math.max(1, parseInt(table.getAttribute('data-paginate'), 10) || 10);
        var holder = table.closest('.table-responsive') || table;
        var previous = holder.nextElementSibling;
        if (previous && previous.hasAttribute('data-table-pager')) previous.remove();

        var groups = groupsOf(table);
        var page = 1;
        var pages = Math.max(1, Math.ceil(groups.length / size));

        if (groups.length <= size) {
            groups.forEach(function (group) { group.forEach(function (row) { row.hidden = false; }); });
            return;
        }

        var nav = document.createElement('nav');
        nav.setAttribute('aria-label', 'Pages');
        nav.setAttribute('data-table-pager', '');
        nav.className = 'table-pager d-flex flex-wrap justify-content-between align-items-center gap-2 mt-3';
        nav.innerHTML =
            '<span class="text-muted small" aria-live="polite"></span>' +
            '<div class="btn-group" role="group">' +
            '<button type="button" class="btn btn-outline-secondary btn-sm" data-direction="-1">Previous</button>' +
            '<button type="button" class="btn btn-outline-secondary btn-sm" data-direction="1">Next</button>' +
            '</div>';
        holder.insertAdjacentElement('afterend', nav);

        var label = nav.querySelector('span');
        var buttons = nav.querySelectorAll('button');

        function render() {
            var first = (page - 1) * size;
            groups.forEach(function (group, index) {
                var show = index >= first && index < first + size;
                group.forEach(function (row) { row.hidden = !show; });
            });
            label.textContent = 'Page ' + page + ' of ' + pages + ' · ' + groups.length + ' in total';
            buttons[0].disabled = page <= 1;
            buttons[1].disabled = page >= pages;
        }

        nav.addEventListener('click', function (event) {
            var button = event.target.closest('button[data-direction]');
            if (!button || button.disabled) return;
            page = Math.min(pages, Math.max(1, page + parseInt(button.getAttribute('data-direction'), 10)));
            render();
        });

        render();
    }

    function init(root) {
        (root && root.querySelectorAll ? root : document).querySelectorAll('table[data-paginate]').forEach(setup);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', function () { init(document); });
    } else {
        init(document);
    }

    // Boosted navigation (shell-nav.js) swaps in new content and fires htmx:load on it
    document.addEventListener('htmx:load', function (event) { init(event.target); });
})();
