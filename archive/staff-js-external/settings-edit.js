// Booking settings edit (Phoenix pattern, jQuery). Rows come from data-rows; add and remove copy or delete a row
// from the templates on the page; on submit the rows are written into the two text fields the server reads.
$(document).ready(function () {
    var form = $('#booking-settings-form');
    if (!form.length) { return; }

    function readRows(bodyId) {
        try { return JSON.parse($('#' + bodyId).attr('data-rows') || '[]'); } catch (e) { return []; }
    }

    function fillRows(templateId, bodyId, keys) {
        var body = $('#' + bodyId);
        var items = readRows(bodyId);
        if (!items.length) { return; }
        body.find('[data-empty]').remove();
        $.each(items, function (i, item) {
            var row = $($('#' + templateId)[0].content.cloneNode(true));
            $.each(keys, function (k, key) {
                row.find('[data-field="' + key + '"]').val(item[key]);
            });
            body.append(row);
        });
    }

    fillRows('rule-template', 'rule-rows', ['kind', 'from', 'to', 'base', 'advance', 'cancel']);
    fillRows('size-template', 'size-rows', ['seats', 'minimum']);

    function addRow(templateId, bodyId) {
        $('#' + bodyId).find('[data-empty]').remove();
        $('#' + bodyId).append($($('#' + templateId)[0].content.cloneNode(true)));
    }

    // Document-level handlers, namespaced so a boosted page swap does not add a second copy
    $(document).off('.settingsEdit');
    $(document).on('click.settingsEdit', '[data-add-row]', function () {
        addRow($(this).data('template'), $(this).data('body'));
    });
    $(document).on('click.settingsEdit', '[data-remove-row]', function () {
        $(this).closest('tr').remove();
    });

    function field(row, name) {
        return $.trim(row.find('[data-field="' + name + '"]').val() || '');
    }

    form.on('submit', function () {
        var rules = $.map($('#rule-rows tr:not([data-empty])'), function (tr) {
            var row = $(tr);
            return [field(row, 'kind'), field(row, 'from'), field(row, 'to'), field(row, 'base'), field(row, 'advance'), field(row, 'cancel')].join(', ');
        });
        var sizes = $.map($('#size-rows tr:not([data-empty])'), function (tr) {
            var row = $(tr);
            return field(row, 'seats') + ': ' + field(row, 'minimum');
        });
        $('#deposit-rules').val(rules.join('\n'));
        $('#table-sizes').val(sizes.join('\n'));
    });
});
