// Frontend for this staff page (Phoenix pattern). Moved out of the Razor page so the Content-Security-Policy allows it.
        $(document).ready(function () {
        // Values from the page (data attributes) and the antiforgery token from the page's own form
        var $root = $('#tables-page');
        var source = $root.data('source');
        var postUrl = $root.data('post-url');
        var token = function () { return $('input[name="__RequestVerificationToken"]').first().val(); };
            var esc = function (value) {
                return String(value == null ? '' : value).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;').replace(/'/g, '&#39;');
            };
            var editButton = function (data, type, row) {
                return '<a href="#" class="btn btn-sm btn-outline-primary showModal" data-modal-url="' + esc(postUrl) + '/' + row.id + '/edit"><i class="fa-solid fa-pen-to-square me-1" aria-hidden="true"></i>Edit</a>';
            };

            $('#tablesTable').dataTable({
                ajax: {
                    url: source,
                    type: "POST",
                    headers: { 'RequestVerificationToken': token() }
                },
                serverSide: true,
                order: [0, "asc"],
                pageLength: 25,
                language: {
                    searchPlaceholder: "Search",
                    emptyTable: "No tables have been added yet. Use Add table to create the first one."
                },
                dom: `<'row'><'row'<'col-sm-12'tr>><'row'<'col-sm-12 col-md-5'i><'col-sm-12 col-md-7 dataTables_pager'lp>>`,
                columnDefs: [
            { targets: 0, data: 'label', orderable: true, render: function (data) { return esc(data); } },
            { targets: 1, data: 'seats', orderable: true, className: 'text-center', render: function (data) { return esc(data); } },
            { targets: 2, data: 'type', orderable: true, render: function (data) { return esc(data); } },
            { targets: 3, data: 'inService', orderable: false, render: function (data, type, row) { return '<div class="form-check form-switch mb-0"><input class="form-check-input js-toggle" type="checkbox" role="switch" data-url="' + esc(postUrl) + '?handler=Availability" data-field="tableId" data-value="' + row.id + '" data-name="available"' + (data ? ' checked' : '') + ' aria-label="In service: ' + esc(row.label) + '"></div>'; } },
            { targets: 4, data: null, orderable: false, className: 'text-end', render: function (data, type, row) { return editButton(data, type, row) + ' <button type="button" class="btn btn-sm btn-outline-danger js-post" data-url="' + esc(postUrl) + '?handler=Remove" data-field="tableId" data-value="' + row.id + '" data-confirm="Remove table ' + esc(row.label) + '?">Remove</button>'; } }
        ],
                initComplete: function (settings, json) {
                    $("#menuTotal").html(`${json.recordsTotal || 0} Total`);
                }
            });

            $('#menuSearch').on('keyup', function () {
                var table = $('#tablesTable').DataTable();
                table.search($(this).val()).draw();
                $("#menuTotal").html(`${table.page.info().recordsDisplay} Total`);
            });

            // Document-level handlers, as Phoenix does; the namespace stops duplicates after boosted navigation
            $(document).off('.menuPage');

            $(document).on('click.menuPage', 'a.showModal', function (e) {
                e.preventDefault();
                $.get($(this).data('modal-url'), function (data) {
                    $('#menu-modal-dialog').html(data);
                    bootstrap.Modal.getOrCreateInstance(document.getElementById('menu-modal')).show();
                });
            });

            $(document).on('click.menuPage', 'button.js-post', function () {
                var button = $(this);
                if (button.data('confirm') && !window.confirm(button.data('confirm'))) { return; }
                var data = { __RequestVerificationToken: token() };
                data[button.data('field')] = button.data('value');
                $.post(button.data('url'), data, function (result) {
                    window.showToast('success', result.message);
                    $(document).trigger('menu.changed');
                }, 'json').fail(function (xhr) {
                    window.showToast('danger', xhr.responseJSON ? xhr.responseJSON.message : 'Could not save. Try again.');
                });
            });

            $(document).on('change.menuPage', 'input.js-toggle', function () {
                var box = $(this);
                var data = { __RequestVerificationToken: token() };
                data[box.data('field')] = box.data('value');
                data[box.data('name')] = box.is(':checked');
                $.post(box.data('url'), data, function (result) {
                    window.showToast('success', result.message);
                    $(document).trigger('menu.changed');
                }, 'json').fail(function (xhr) {
                    window.showToast('danger', xhr.responseJSON ? xhr.responseJSON.message : 'Could not save. Try again.');
                    $(document).trigger('menu.changed');
                });
            });

            // The popup form posts with ajax; a saved change reloads the table
            $(document).on('submit.menuPage', 'form[data-ajax-form]', function (e) {
                e.preventDefault();
                var form = $(this);
                $.ajax({ url: form.attr('action'), method: 'POST', data: form.serialize(), dataType: 'json' })
                    .done(function (result) {
                        bootstrap.Modal.getOrCreateInstance(document.getElementById('menu-modal')).hide();
                        window.showToast('success', result.message);
                        $(document).trigger('menu.changed');
                    })
                    .fail(function (xhr) {
                        form.find('[data-form-error]').text(xhr.responseJSON ? xhr.responseJSON.message : 'Could not save. Try again.').removeClass('d-none');
                    });
            });

            $(document).on('menu.changed.menuPage', function () {
                $('#tablesTable').DataTable().ajax.reload(null, false);
            });
        });
