// Booking settings summary tables (Phoenix pattern). Moved out of the Razor page for the Content-Security-Policy.
        $(document).ready(function () {
            var esc = function (value) {
                return String(value == null ? '' : value).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;').replace(/'/g, '&#39;');
            };
            var money = function (data) { return '₹ ' + Number(data).toFixed(2); };

            $('#depositRulesTable').dataTable({
                ajax: {
                    url: $('#depositRulesTable').data('source'),
                    type: "POST",
                    headers: { 'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').first().val() }
                },
                serverSide: true,
                paging: false, searching: false, info: false, ordering: false,
                columnDefs: [
                    { targets: 0, data: 'kind', orderable: false, render: function (data) { return esc(String(data).replace(/([a-z])([A-Z])/g, '$1 $2')); } },
                    { targets: 1, data: 'minGuests', orderable: false, render: function (data, type, row) { return row.minGuests + ' to ' + row.maxGuests; } },
                    { targets: 2, data: 'baseAmount', orderable: false, className: 'text-end', render: money },
                    { targets: 3, data: 'advancePercent', orderable: false, className: 'text-end', render: function (data) { return Number(data) + '%'; } },
                    { targets: 4, data: 'cancellationPercent', orderable: false, className: 'text-end', render: function (data) { return Number(data) + '%'; } }
                ],
                language: { emptyTable: 'No deposit rules. Bookings take no deposit until you add one.' }
            });

            $('#tableSizesTable').dataTable({
                ajax: {
                    url: $('#tableSizesTable').data('source'),
                    type: "POST",
                    headers: { 'RequestVerificationToken': $('input[name="__RequestVerificationToken"]').first().val() }
                },
                serverSide: true,
                paging: false, searching: false, info: false, ordering: false,
                columnDefs: [
                    { targets: 0, data: 'seats', orderable: false, render: function (data) { return esc(data); } },
                    { targets: 1, data: 'minimumFoodOrder', orderable: false, className: 'text-end', render: money }
                ],
                language: { emptyTable: 'No table sizes yet. Add the seat counts your standard tables use, with their minimum food order.' }
            });
        });
