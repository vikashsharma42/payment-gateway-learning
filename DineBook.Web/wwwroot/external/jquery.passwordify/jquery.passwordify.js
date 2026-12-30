(function ($) {
    var typingTimer; // Timer identifier
    var doneTypingInterval = 2000; // Time in ms (2 seconds)

    var initPassword = function ($input) {
        // Create a hidden input to keep the real value
        var $realInput = $('<input>').attr('type', 'hidden').attr('id', $input.attr('id') + '-real');
        $input.after($realInput);
        $input.removeAttr('id');

        // Override the val function
        $input[0].realVal = $input[0].val;
        $input[0].val = function (value) {
            if (typeof value !== 'undefined') {
                $realInput.val(value);
                return this.realVal(value);
            }
            return $realInput.val();
        };

        // Use keyup event to handle character input and show as plain text briefly
        $input.on('keyup', function () {
            // Clear timer if it's still pending
            clearTimeout(typingTimer);
            var inputValue = $input.val();
            // After 2 seconds, turn the last character into a hidden character
            typingTimer = setTimeout(function () {
                var newValue = $input.val().split('');
                newValue[newValue.length - 1] = '•';
                $input.val(newValue.join(''));
            }, doneTypingInterval);
        });

        // If a new character is typed before 2 seconds have passed, convert the previous character immediately
        $input.on('keydown', function () {
            clearTimeout(typingTimer);
            var newValue = $input.val().split('');
            newValue[newValue.length - 1] = '•';
            $input.val(newValue.join(''));
        });

        // If the input field loses focus, turn all characters into hidden characters
        $input.on('blur', function () {
            clearTimeout(typingTimer);
            var newValue = $input.val().split('').map(function () { return '•'; }).join('');
            $input.val(newValue);
        });
    };

    // Extend jQuery
    $.fn.passwordify = function () {
        this.each(function () {
            var $this = $(this);
            initPassword($this);
        });
        return this;
    };

}(jQuery));