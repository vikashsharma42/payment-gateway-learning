(function ($) {
    $.fn.passwordComplexity = function (options) {
        var settings = $.extend({
            length: 8,
            lowercase: true,
            uppercase: true,
            numeric: true,
            specialChars: true
        }, options);

        var popoverContent = function () {
            var content = '<ul class="password-rules">';
            content += '<li data-rule="length"><i class="fas fa-check"></i> Minimum length: ' + settings.length + '</li>';
            if (settings.lowercase) {
                content += '<li data-rule="lowercase"><i class="fas fa-check"></i> At least one lowercase letter</li>';
            }
            if (settings.uppercase) {
                content += '<li data-rule="uppercase"><i class="fas fa-check"></i> At least one uppercase letter</li>';
            }
            if (settings.numeric) {
                content += '<li data-rule="numeric"><i class="fas fa-check"></i> At least one number</li>';
            }
            if (settings.specialChars) {
                content += '<li data-rule="special"><i class="fas fa-check"></i> At least one special character</li>';
            }
            content += '</ul>';
            return content;
        };

        this.popover({
            placement: 'right',
            trigger: 'manual',
            html: true,
            content: popoverContent
        });

        this.on('keyup', function () {
            var value = $(this).val();
            $(this).parent().find('.password-rules li').each(function () {
                var rule = $(this).data('rule');
                var regex;
                switch (rule) {
                    case 'length':
                        $(this).toggleClass('valid', value.length >= settings.length);
                        break;
                    case 'lowercase':
                        regex = /[a-z]+/;
                        $(this).toggleClass('valid', regex.test(value));
                        break;
                    case 'uppercase':
                        regex = /[A-Z]+/;
                        $(this).toggleClass('valid', regex.test(value));
                        break;
                    case 'numeric':
                        regex = /[0-9]+/;
                        $(this).toggleClass('valid', regex.test(value));
                        break;
                    case 'special':
                        regex = /[\W_]+/;
                        $(this).toggleClass('valid', regex.test(value));
                        break;
                }
            });
        });

        this.focus(function () {
            $(this).popover('show');
        });

        this.blur(function () {
            $(this).popover('hide');
        });

        return this;
    };
}(jQuery));