// password-popover.js
(function ($) {
    // Define the plugin
    $.fn.passwordPopover = function (options) {
        // Default settings
        var settings = $.extend({
            minimumLength: 8,
            uppercase: true,
            lowercase: true,
            digit: true,
            specialCharacters: true,
            uniqueChars: 0,
            title: 'Password Requirements', // Customizable popover title
            iconClasses: {
                valid: 'far fa-check-circle text-success mr-2',
                invalid: 'far fa-times-circle text-danger mr-2'
            }
        }, options);

        // Validate settings
        if (typeof settings.minimumLength !== 'number' || settings.minimumLength <= 0) {
            console.error("Invalid minimumLength setting. It should be a positive number.");
            return;
        }

        if (typeof settings.uniqueChars !== 'number' || settings.uniqueChars < 0) {
            console.error("Invalid uniqueChars setting. It should be a non-negative number.");
            return;
        }

        // Iterate through each element and apply the plugin functionality
        return this.each(function () {
            var $input = $(this);

            // Criteria based on settings
            var criteria = {};

            if (settings.minimumLength) {
                criteria.length = {
                    regex: new RegExp(`.{${settings.minimumLength},}`),
                    message: `At least ${settings.minimumLength} characters long`
                };
            }

            if (settings.uppercase) {
                criteria.uppercase = {
                    regex: /[A-Z]/,
                    message: 'At least one uppercase letter'
                };
            }

            if (settings.lowercase) {
                criteria.lowercase = {
                    regex: /[a-z]/,
                    message: 'At least one lowercase letter'
                };
            }

            if (settings.digit) {
                criteria.digit = {
                    regex: /[0-9]/,
                    message: 'At least one digit'
                };
            }

            if (settings.specialCharacters) {
                criteria.specialCharacters = {
                    regex: /[^A-Za-z0-9]/,
                    message: 'At least one special character'
                };
            }

            if (settings.uniqueChars) {
                criteria.uniqueChars = {
                    validate: function (password) {
                        return new Set(password).size >= settings.uniqueChars;
                    },
                    message: `At least ${settings.uniqueChars} unique ${settings.uniqueChars > 1 ? 'characters' : 'character'}`
                };
            }

            // Initialize popover content but don't show it yet
            $input.popover({
                trigger: 'manual',
                html: true,
                title: settings.title,
                content: generatePopoverContent(criteria)
            });

            // Show popover on focus and validate immediately
            $input.on('focus', function () {
                $input.popover('show');
                validateCriteria($input.val(), $input, criteria);
            });

            // Hide popover on blur
            $input.on('blur', function () {
                $input.popover('hide');
            });

            // Bind input event to check criteria
            $input.on('input', function () {
                validateCriteria($(this).val(), $input, criteria);
            });

            // Validate existing value on page load or when input has value
            if ($input.val()) {
                validateCriteria($input.val(), $input, criteria);
            }
        });

        function generatePopoverContent(criteria) {
            var content = '<ul class="password-criteria">';
            for (var key in criteria) {
                content += `<li class="${key} font-size-sm text-danger"><i class="${settings.iconClasses.invalid}"></i> ${criteria[key].message}</li>`;
            }
            content += '</ul>';
            return content;
        }

        function validateCriteria(password, $input, criteria) {
            // Access the popover element directly after it is shown
            var popoverId = $input.attr('aria-describedby');
            var $popoverTip = $('#' + popoverId);

            for (var key in criteria) {
                var $element = $popoverTip.find('.' + key);
                var isValid = criteria[key].validate ? criteria[key].validate(password) : criteria[key].regex.test(password);

                if (isValid) {
                    $element.removeClass('text-danger').addClass('text-success');
                    $element.html(`<i class="${settings.iconClasses.valid}"></i> ${criteria[key].message}`);
                } else {
                    $element.removeClass('text-success').addClass('text-danger');
                    $element.html(`<i class="${settings.iconClasses.invalid}"></i> ${criteria[key].message}`);
                }
            }

            // Reposition popover after content change
            $input.popover('update');
        }
    };
})(jQuery);
