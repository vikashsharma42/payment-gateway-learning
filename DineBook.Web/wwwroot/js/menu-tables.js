// Menu tables: the filter box hides rows whose dish, category or name does not match. No inline script (CSP).
(function () {
    "use strict";

    var filters = document.querySelectorAll("[data-table-filter]");
    Array.prototype.forEach.call(filters, function (input) {
        if (input.dataset.filterBound === "true") return;
        input.dataset.filterBound = "true";

        input.addEventListener("input", function () {
            var table = document.getElementById(input.getAttribute("data-table-filter"));
            if (!table) return;

            var query = input.value.trim().toLowerCase();
            Array.prototype.forEach.call(table.querySelectorAll("tbody tr[data-row]"), function (row) {
                var text = (row.getAttribute("data-search") || "").toLowerCase();
                row.hidden = query.length > 0 && text.indexOf(query) === -1;
            });
        });
    });
})();
