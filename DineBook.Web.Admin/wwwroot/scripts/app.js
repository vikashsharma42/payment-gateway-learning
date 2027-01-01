// Red asterisk after the label of each required field (data-val-required, data-val-requiredif or the required attribute).
$(document).ready(function () {

    // Show red star after the label for required fields
    function showRequiredFields() {
        $(document).find("input,select,textarea").each(function () {
            var req = $(this).attr('data-val-required') || $(this).attr('data-val-requiredif') || $(this).attr('required');
            if (typeof req !== 'undefined' && !$(this).hasClass('required-field-processed')) {
                var label = $('label[for="' + $(this).attr('id') + '"]');
                var text = label.text().trim();
                if (text.length > 0) {
                    label.append('<span class="required-asterisk" style="color: red">*</span>');
                    $(this).addClass('required-field-processed');
                }
            }
        });
    }

    // Create a new MutationObserver
    var observer = new MutationObserver(function (mutationsList) {
        for (var mutation of mutationsList) {
            if (mutation.type === 'childList' || mutation.type === 'subtree') {
                showRequiredFields();
            }
        }
    });

    // Start observing the document body for changes
    observer.observe(document.body, { childList: true, subtree: true });


    // Re-check a select when its value changes, so its error clears
    $(document).on('change', 'select', function () {
        if ($(this).hasClass('ignore') == false) {
            $(this).valid();
        }
    });

    // Run once for fields already on the page
    showRequiredFields();
});
