// Ordering page: the cart. Category chips are handled by menu-chips.js.
// The cart here only shows what the guest is choosing. The quantities are posted, and the server
// checks availability and calculates every price and tax from the restaurant's settings.
(function () {
    'use strict';

    var form = document.querySelector('[data-menu-order]');
    var cart = document.getElementById('cart');
    if (!form || !cart) {
        return;
    }

    var MAX_QTY = 20; // the server allows 1 to 20 units per dish
    var taxPercent = parseFloat(cart.getAttribute('data-tax-percent')) || 0;
    var accessFee = parseFloat(cart.getAttribute('data-access-fee')) || 0;
    var defaultImage = cart.getAttribute('data-default-image') || '';
    var selections = new Map(); // dish id -> { name, price, image, qty }

    var list = cart.querySelector('[data-cart-list]');
    var empty = cart.querySelector('[data-cart-empty]');
    var placeOrder = cart.querySelector('[data-place-order]');
    var mobileBar = document.querySelector('[data-mobile-bar]');

    function round2(n) {
        return Math.round(n * 100) / 100;
    }

    function money(n) {
        return '₹' + n.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    }

    function setText(selector, text) {
        document.querySelectorAll(selector).forEach(function (el) { el.textContent = text; });
    }

    function itemCount() {
        var count = 0;
        selections.forEach(function (sel) { count += sel.qty; });
        return count;
    }

    function render() {
        var count = itemCount();
        var subtotal = 0;

        list.innerHTML = '';
        selections.forEach(function (sel, id) {
            if (sel.qty <= 0) {
                return;
            }

            subtotal += sel.price * sel.qty;

            var row = document.createElement('li');
            row.className = 'cart-item';

            var thumb = document.createElement('div');
            thumb.className = 'cart-thumb';
            var img = document.createElement('img');
            img.src = sel.image || defaultImage;
            img.alt = '';
            img.width = 56;
            img.height = 56;
            // A photo that fails to load shows the default image instead
            img.addEventListener('error', function () {
                if (defaultImage && img.getAttribute('src') !== defaultImage) {
                    img.src = defaultImage;
                }
            }, { once: true });
            thumb.appendChild(img);

            var info = document.createElement('div');
            info.className = 'cart-item-info';
            var name = document.createElement('div');
            name.className = 'cart-item-name';
            name.textContent = sel.name;
            var unit = document.createElement('div');
            unit.className = 'cart-item-unit';
            unit.textContent = money(sel.price) + ' each';
            info.appendChild(name);
            info.appendChild(unit);

            var controls = document.createElement('div');
            controls.className = 'cart-item-controls';
            controls.appendChild(stepperButton('−', 'Remove one ' + sel.name, function () { change(id, -1); }));
            var qty = document.createElement('span');
            qty.className = 'qty-value';
            qty.textContent = sel.qty;
            controls.appendChild(qty);
            controls.appendChild(stepperButton('+', 'Add one ' + sel.name, function () { change(id, 1); }));

            var line = document.createElement('div');
            line.className = 'cart-item-line';
            var lineTotal = document.createElement('strong');
            lineTotal.textContent = money(round2(sel.price * sel.qty));
            var remove = document.createElement('button');
            remove.type = 'button';
            remove.className = 'cart-remove';
            remove.textContent = 'Remove';
            remove.setAttribute('aria-label', 'Remove ' + sel.name + ' from cart');
            remove.addEventListener('click', function () { setQty(id, 0); });
            line.appendChild(lineTotal);
            line.appendChild(remove);

            row.appendChild(thumb);
            row.appendChild(info);
            row.appendChild(controls);
            row.appendChild(line);
            list.appendChild(row);
        });

        var tax = round2(subtotal * taxPercent / 100);
        var fee = count > 0 ? accessFee : 0;
        var total = round2(subtotal + tax + fee);

        empty.hidden = count > 0;
        setText('[data-cart-count]', count + (count === 1 ? ' item' : ' items'));
        setText('[data-subtotal]', money(round2(subtotal)));
        setText('[data-tax]', money(tax));
        setText('[data-fee]', money(fee));
        setText('[data-total]', money(total));
        placeOrder.disabled = count === 0;

        if (mobileBar) {
            mobileBar.hidden = count === 0;
            setText('[data-mobile-count]', count + (count === 1 ? ' item' : ' items'));
            setText('[data-mobile-total]', money(total));
        }
    }

    function stepperButton(label, aria, onClick) {
        var button = document.createElement('button');
        button.type = 'button';
        button.className = 'qty-btn';
        button.textContent = label;
        button.setAttribute('aria-label', aria);
        button.addEventListener('click', onClick);
        return button;
    }

    function setQty(id, qty) {
        var sel = selections.get(id);
        if (!sel) {
            return;
        }

        sel.qty = Math.max(0, Math.min(MAX_QTY, qty));
        var card = document.querySelector('[data-item][data-id="' + id + '"]');
        if (card) {
            card.querySelector('[data-qty-input]').value = String(sel.qty);
            card.querySelector('[data-qty]').textContent = String(sel.qty);
            card.querySelector('[data-add]').hidden = sel.qty > 0;
            card.querySelector('[data-stepper]').hidden = sel.qty === 0;
        }

        render();
    }

    function change(id, delta) {
        var sel = selections.get(id);
        if (sel) {
            setQty(id, sel.qty + delta);
        }
    }

    document.querySelectorAll('[data-item]').forEach(function (card) {
        var id = card.getAttribute('data-id');
        selections.set(id, {
            name: card.getAttribute('data-name'),
            price: parseFloat(card.getAttribute('data-price')) || 0,
            image: (card.querySelector('img') || {}).src || '',
            qty: 0
        });

        card.querySelector('[data-add]').addEventListener('click', function () { setQty(id, 1); });
        card.querySelector('[data-inc]').addEventListener('click', function () { change(id, 1); });
        card.querySelector('[data-dec]').addEventListener('click', function () { change(id, -1); });
    });

    render();
})();
