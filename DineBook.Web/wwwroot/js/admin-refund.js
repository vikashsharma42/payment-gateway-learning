// Admin payments: fills the refund popup from the button that opened it.
// Kept in a file because the Content-Security-Policy does not allow inline scripts.
(function () {
    var modal = document.getElementById('refund-modal');
    if (!modal) return;

    modal.addEventListener('show.bs.modal', function (e) {
        var button = e.relatedTarget;
        if (!button) return;

        document.getElementById('refund-order').value = button.getAttribute('data-order') || '';
        document.getElementById('refund-amount').textContent = button.getAttribute('data-amount') || '';
    });
})();
