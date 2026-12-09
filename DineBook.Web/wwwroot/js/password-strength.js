// Registration: live password strength meter. Display only; the server sets the real rules.
(function () {
    var input = document.querySelector('[data-strength-for]');
    var meter = document.querySelector('[data-strength-meter]');
    var label = document.querySelector('[data-strength-label]');
    if (!input || !meter || !label) return;

    var words = ['At least 12 characters.', 'Weak', 'Fair', 'Good', 'Strong'];

    input.addEventListener('input', function () {
        var v = input.value;
        var score = 0;
        if (v.length >= 12) score++;
        if (/[a-z]/.test(v) && /[A-Z]/.test(v)) score++;
        if (/\d/.test(v)) score++;
        if (/[^A-Za-z0-9]/.test(v)) score++;
        if (v.length === 0) score = 0;

        meter.setAttribute('data-level', String(score));
        label.textContent = v.length === 0 ? words[0] : words[score] || words[1];
    });
})();
