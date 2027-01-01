(function ($) {
    var defaultOptions = {
        highlight: function (element, errorClass, validClass) {
            $(element).addClass("is-invalid").removeClass("is-valid");
        },
        unhighlight: function (element, errorClass, validClass) {
            $(element).addClass("is-valid").removeClass("is-invalid");
        },
        errorElement: 'div',
        errorClass: 'invalid-feedback',
        errorPlacement: function (error, element) {
            if (element.is('input.datetimepicker-input') || element.is('input.datepicker-input'))
                $(error).insertAfter($(element).closest(".input-group"));
            else if (element.is('input') || element.is('textarea'))
                if (element.is('input[type="radio"]'))
                    $(error).insertAfter($(element).closest('.btn-group.btn-group-toggle'));
                else $(error).insertAfter(element);
            else if (element.is('select'))
                $(error).insertAfter($(element).closest(".bootstrap-select"));

        }
    };

    $.validator.setDefaults(defaultOptions);
    // Field-specific required messages: "<label> is required." (for example "Name is required.").
    // The generic text from the markup is replaced with the label text before each parse.
    var genericRequired = 'This field is required.';
    var parseForm = $.validator.unobtrusive.parse;
    $.validator.unobtrusive.parse = function (selector) {
        $(selector || document).find('[data-val-required="' + genericRequired + '"]').each(function () {
            var label = $('label[for="' + this.id + '"]').first().text().replace(/\*/g, '').trim();
            if (label.length > 0) $(this).attr('data-val-required', label + ' is required.');
        });
        return parseForm.apply(this, arguments);
    };

    $.validator.unobtrusive.options = defaultOptions;

    // File validations

    // Add a custom validation method for the MaxFileSize attribute
    $.validator.addMethod('maxfilesize', function (value, element, params) {
        if (element.files.length > 0) {
            var fileSize = element.files[0].size;
            return fileSize <= params;
        }
        return true;
    }, '');

    // Add an unobtrusive adapter for the MaxFileSize attribute
    $.validator.unobtrusive.adapters.add('maxfilesize', ['size'], function (options) {
        options.rules['maxfilesize'] = options.params['size'];
        options.messages['maxfilesize'] = options.message;
    });

    // Add a custom validation method for the AllowedFileExtensions attribute
    $.validator.addMethod('fileextensions', function (value, element, params) {
        if (element.files.length > 0) {
            var allowedExtensions = params.split(',');
            var fileExtension = '.' + element.files[0].name.split('.').pop().toLowerCase();
            return allowedExtensions.indexOf(fileExtension) >= 0;
        }
        return true;
    }, '');

    // Add an unobtrusive adapter for the AllowedFileExtensions attribute
    $.validator.unobtrusive.adapters.add('fileextensions', ['filetypes'], function (options) {
        options.rules['fileextensions'] = options.params['filetypes'];
        options.messages['fileextensions'] = options.message;
    });

    // Define the password validation rule
    $.validator.addMethod("passwordcomplexity", function (value, element) {
        var minLength = $(element).data("val-length-min");
        var nonAlpha = $(element).data("val-regex-nonalpha");
        var digit = $(element).data("val-regex-digit");
        var lower = $(element).data("val-regex-lower");
        var upper = $(element).data("val-regex-upper");
        var uniqueChars = $(element).data("val-uniquechars");

        return value.length >= minLength &&
            (nonAlpha ? /[^a-zA-Z0-9]+/.test(value) : true) &&
            (digit ? /\d+/.test(value) : true) &&
            (lower ? /[a-z]+/.test(value) : true) &&
            (upper ? /[A-Z]+/.test(value) : true) &&
            (uniqueChars ? new Set(value.split('')).size >= uniqueChars : true);
    }, function (params, element) {
        return $(element).data("val-passwordcomplexity");
    });

    // Add the adapters for the password validators
    $.validator.unobtrusive.adapters.add('passwordcomplexity', function (options) {
        options.rules['passwordcomplexity'] = true;
        options.messages['passwordcomplexity'] = options.message;
    });

    $.validator.addMethod('dateonlycomparison', function (value, element, params) {
        if (value === "") {
            return true; // Ignore empty fields
        }

        var comparison = params[0];
        var compareToElement = $("input[name$='" + params[1] + "'], input[id$='" + params[1] + "']")[0];

        if (!compareToElement || compareToElement.value === "") {
            return true; // Ignore if compareToElement doesn't exist or is empty
        }

        var compareToDate = new Date(compareToElement.value);
        var inputValue = new Date(value);

        switch (comparison) {
            case 'LessThan':
                return inputValue < compareToDate;
            case 'LessThanOrEqualTo':
                return inputValue <= compareToDate;
            case 'GreaterThan':
                return inputValue > compareToDate;
            case 'GreaterThanOrEqualTo':
                return inputValue >= compareToDate;
            case 'EqualTo':
                return inputValue.getTime() === compareToDate.getTime();
            default:
                return false;
        }
    });

    $.validator.unobtrusive.adapters.add('dateonlycomparison', ['comparison', 'comparetoproperty'], function (options) {
        options.rules['dateonlycomparison'] = [options.params['comparison'], options.params['comparetoproperty']];
        options.messages['dateonlycomparison'] = options.message;
    });

    jQuery.validator.addMethod('requiredif', function (value, element, params) {
        if ($(params).val() === $(element).data('val-requiredif-value')) {
            return value !== '';
        }
        return true;
    });

    jQuery.validator.unobtrusive.adapters.add('requiredif', ['property', 'value'], function (options) {
        options.rules['requiredif'] = '#' + options.params.property;
        options.messages['requiredif'] = options.message;
    });

    $.validator.addMethod("phone", function (value, element) {
        // Skip validation if the input is empty (optional field)
        if (value === "" || undefined || null) {
            return true;
        }

        var phoneNumber = $(element).intlTelInput("getNumber", intlTelInputUtils.numberFormat.E164);

        if (!phoneNumber || !phoneNumber.startsWith("+")) {
            var selectedCountryData = $(element).intlTelInput("getSelectedCountryData");
            var defaultCountryCode = selectedCountryData ? selectedCountryData.dialCode : "91";
            phoneNumber = "+" + defaultCountryCode + value;
        }

        return libphonenumber.isValidPhoneNumber(phoneNumber);
    });

    $.validator.unobtrusive.adapters.addBool("phone");

})(jQuery);