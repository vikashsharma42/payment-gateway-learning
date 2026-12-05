// Ordering page: the cart. Category chips are handled by menu-chips.js.
// The cart here only shows what the guest is choosing. The quantities are posted, and the server
// checks availability and calculates every price and tax from the restaurant's settings.
//
// Rendering is keyed by dish id. A row is created once when a dish is first chosen, then only its
// quantity and line total change. Removing a dish removes just its row. The totals are rewritten on
// each change. The card's stepper values are read once at start-up and kept as references.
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
    var selections = new Map();
    var count = 0;
    var subtotalPaise = 0;

    var list = cart.querySelector('[data-cart-list]');
    var empty = cart.querySelector('[data-cart-empty]');
    var placeOrder = cart.querySelector('[data-place-order]');
    var mobileBar = document.querySelector('[data-mobile-bar]');

    // Text targets are found once. Page elements are not replaced while the page is open.
    var countTargets = document.querySelectorAll('[data-cart-count]');
    var subtotalTargets = document.querySelectorAll('[data-subtotal]');
    var taxTargets = document.querySelectorAll('[data-tax]');
    var feeTargets = document.querySelectorAll('[data-fee]');
    var totalTargets = document.querySelectorAll('[data-total]');
    var mobileCountTargets = document.querySelectorAll('[data-mobile-count]');
    var mobileTotalTargets = document.querySelectorAll('[data-mobile-total]');

    function round2(n) {
        return Math.round(n * 100) / 100;
    }

    function money(n) {
        return '₹' + n.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    }

    function setAll(targets, text) {
        for (var i = 0; i < targets.length; i++) {
            targets[i].textContent = text;
        }
    }

    function itemLabel(count) {
        return count + (count === 1 ? ' item' : ' items');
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

    // Builds the row for one dish once. Its handlers look the dish up by id, so they stay valid
    // while the row exists.
    function buildRow(id, sel) {
        var row = document.createElement('li');
        row.className = 'cart-item';

        var thumb = document.createElement('div');
        thumb.className = 'cart-thumb';
        var img = document.createElement('img');
        img.src = sel.image || defaultImage;
        img.alt = '';
        img.width = 56;
        img.height = 56;
        img.decoding = 'async';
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
        controls.appendChild(qty);
        controls.appendChild(stepperButton('+', 'Add one ' + sel.name, function () { change(id, 1); }));

        var line = document.createElement('div');
        line.className = 'cart-item-line';
        var lineTotal = document.createElement('strong');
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

        sel.qtyText = qty;
        sel.lineText = lineTotal;
        return row;
    }

    // Puts a new row where it belongs: before the next chosen dish in insertion order.
    function insertRow(id, sel) {
        var next = null;
        var passed = false;
        selections.forEach(function (other, otherId) {
            if (next || otherId === id) {
                passed = passed || otherId === id;
                return;
            }
            if (passed && other.row) {
                next = other.row;
            }
        });
        list.insertBefore(sel.row, next);
    }

    // Brings one dish's row in line with its quantity. Only this row is touched.
    function syncRow(id, sel) {
        if (sel.qty > 0) {
            if (!sel.row) {
                sel.row = buildRow(id, sel);
                insertRow(id, sel);
            }
            sel.qtyText.textContent = String(sel.qty);
            sel.lineText.textContent = money(round2(sel.price * sel.qty));
        } else if (sel.row) {
            sel.row.remove();
            sel.row = null;
            sel.qtyText = null;
            sel.lineText = null;
        }
    }

    // Shows the quantity on the menu card(s) for this dish.
    function syncCards(sel) {
        sel.cards.forEach(function (card) {
            card.input.value = String(sel.qty);
            card.qty.textContent = String(sel.qty);
            card.add.hidden = sel.qty > 0;
            card.stepper.hidden = sel.qty === 0;
        });
    }

    // Recalculates the count, subtotal, tax, fee and total. Each text target is written once.
    function updateTotals() {
        var subtotal = subtotalPaise / 100;
        var tax = round2(subtotal * taxPercent / 100);
        var fee = count > 0 ? accessFee : 0;
        var total = round2(subtotal + tax + fee);

        empty.hidden = count > 0;
        setAll(countTargets, itemLabel(count));
        setAll(subtotalTargets, money(round2(subtotal)));
        setAll(taxTargets, money(tax));
        setAll(feeTargets, money(fee));
        setAll(totalTargets, money(total));
        placeOrder.disabled = count === 0;

        if (mobileBar) {
            mobileBar.hidden = count === 0;
            setAll(mobileCountTargets, itemLabel(count));
            setAll(mobileTotalTargets, money(total));
        }
    }

    function setQty(id, qty) {
        var sel = selections.get(id);
        if (!sel) {
            return;
        }

        var next = Math.max(0, Math.min(MAX_QTY, qty));
        if (next === sel.qty) {
            return;
        }

        var delta = next - sel.qty;
        count += delta;
        subtotalPaise += sel.paise * delta;
        sel.qty = next;
        syncCards(sel);
        syncRow(id, sel);
        updateTotals();
    }

    function change(id, delta) {
        var sel = selections.get(id);
        if (sel) {
            setQty(id, sel.qty + delta);
        }
    }

    // Start-up: the server may render placeholder rows, so the list is cleared once.
    list.innerHTML = '';

    document.querySelectorAll('[data-item]').forEach(function (card) {
        var id = card.getAttribute('data-id');
        var sel = selections.get(id);
        if (!sel) {
            sel = {
                name: card.getAttribute('data-name'),
                price: parseFloat(card.getAttribute('data-price')) || 0,
                paise: 0,
                image: (card.querySelector('img') || {}).src || '',
                qty: 0,
                cards: [],
                row: null,
                qtyText: null,
                lineText: null
            };
            sel.paise = Math.round(sel.price * 100);
            selections.set(id, sel);
        }

        // Each card keeps its own references, so the card is not searched again on every change
        sel.cards.push({
            input: card.querySelector('[data-qty-input]'),
            qty: card.querySelector('[data-qty]'),
            add: card.querySelector('[data-add]'),
            stepper: card.querySelector('[data-stepper]')
        });

        card.querySelector('[data-add]').addEventListener('click', function () { setQty(id, 1); });
        card.querySelector('[data-inc]').addEventListener('click', function () { change(id, 1); });
        card.querySelector('[data-dec]').addEventListener('click', function () { change(id, -1); });
    });

    updateTotals();
})();
