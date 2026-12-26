// Booking settings: the deposit rules and table sizes are edited as rows. On submit, the rows are written back
// to the text fields the server reads ("kind, from, to, base, advance, cancellation" and "seats: minimum").
// Add and remove buttons copy or delete a row from the template on the page. No inline script (CSP).
(function () {
    "use strict";


    // The saved rows come from the data-rows attribute (JSON written by the page), not from a loop in the markup.
    function readRows(bodyId) {
        var body = document.getElementById(bodyId);
        try { return body ? JSON.parse(body.getAttribute("data-rows") || "[]") : []; } catch (e) { return []; }
    }

    function fillRows(templateId, bodyId, keys) {
        var template = document.getElementById(templateId);
        var body = document.getElementById(bodyId);
        var items = readRows(bodyId);
        if (!template || !body || !items.length) return;
        Array.prototype.forEach.call(body.querySelectorAll("[data-empty]"), function (row) { row.remove(); });
        for (var i = 0; i < items.length; i++) {
            var row = template.content.cloneNode(true);
            for (var k = 0; k < keys.length; k++) {
                var el = row.querySelector('[data-field="' + keys[k] + '"]');
                if (el) el.value = items[i][keys[k]];
            }
            body.appendChild(row);
        }
    }

    fillRows("rule-template", "rule-rows", ["kind", "from", "to", "base", "advance", "cancel"]);
    fillRows("size-template", "size-rows", ["seats", "minimum"]);

    var form = document.getElementById("booking-settings-form");
    if (!form) return;

    function addRow(templateId, bodyId) {
        var template = document.getElementById(templateId);
        var body = document.getElementById(bodyId);
        if (!template || !body) return;
        // The "nothing here yet" row goes once a real row is added
        Array.prototype.forEach.call(body.querySelectorAll("[data-empty]"), function (row) { row.remove(); });
        body.appendChild(template.content.cloneNode(true));
    }

    // htmx re-runs this script on every page swap. Register the delegated click handler only once,
    // otherwise each click adds one row per registered copy.
    if (!window.dbBookingRowsBound) {
        window.dbBookingRowsBound = true;
        document.addEventListener("click", function (event) {
            var target = event.target;
            if (!target || !target.closest) return;

            var add = target.closest("[data-add-row]");
            if (add) {
                addRow(add.getAttribute("data-template"), add.getAttribute("data-body"));
                return;
            }

            var remove = target.closest("[data-remove-row]");
            if (remove) {
                var row = remove.closest("tr");
                if (row) row.remove();
            }
        });
    }

    function field(row, name) {
        var el = row.querySelector('[data-field="' + name + '"]');
        return el ? el.value.trim() : "";
    }

    form.addEventListener("submit", function () {
        var rules = Array.prototype.map.call(document.querySelectorAll("#rule-rows tr:not([data-empty])"), function (row) {
            return [field(row, "kind"), field(row, "from"), field(row, "to"), field(row, "base"), field(row, "advance"), field(row, "cancel")].join(", ");
        });
        var sizes = Array.prototype.map.call(document.querySelectorAll("#size-rows tr:not([data-empty])"), function (row) {
            return field(row, "seats") + ": " + field(row, "minimum");
        });

        document.getElementById("deposit-rules").value = rules.join("\n");
        document.getElementById("table-sizes").value = sizes.join("\n");
    });
})();
