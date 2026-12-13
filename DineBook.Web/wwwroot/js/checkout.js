(function () {
    // Stop double submits on the details form. The food minimum is checked by the server when payment starts.
    var form = document.querySelector('form[data-submit-once]');
    if (form) {
        form.addEventListener('submit', function () {
            var submit = form.querySelector('button[type="submit"]');
            if (submit) {
                submit.disabled = true;
                submit.textContent = 'Creating your order…';
            }
        });

        // Came from the cart's "Place order & pay": start the payment now, once
        if (form.getAttribute('data-autopay') === '1') {
            var autoSubmit = form.querySelector('button[type="submit"]');
            if (autoSubmit && !autoSubmit.disabled) {
                form.requestSubmit();
            }
        }
    }

    // Open Cashfree checkout for the stored session
    var btn = document.getElementById('payBtn');
    if (!btn) return;

    var label = btn.textContent;

    // Came from the cart: the session is ready, so open the gateway with no extra click.
    // The flag is removed from the address first, so Back or Refresh does not open the gateway again.
    var autoPay = btn.getAttribute('data-autopay') === '1';
    if (autoPay && window.history && window.history.replaceState) {
        var clean = new URL(window.location.href);
        clean.searchParams.delete('autopay');
        window.history.replaceState(null, '', clean.toString());
    }

    btn.addEventListener('click', async function () {
        if (typeof Cashfree === 'undefined') {
            showToast('danger', 'The payment service did not load. Refresh the page and try again.');
            return;
        }

        btn.disabled = true;
        btn.textContent = 'Opening secure checkout…';

        try {
            var cashfree = Cashfree({ mode: btn.dataset.mode });
            await cashfree.checkout({
                paymentSessionId: btn.dataset.session,
                redirectTarget: '_self'
            });
        } catch (e) {
            btn.disabled = false;
            btn.textContent = label;
            showToast('danger', 'Could not open checkout. Please try again.');
        }
    });
    if (autoPay) {
        btn.click();
    }
})();
