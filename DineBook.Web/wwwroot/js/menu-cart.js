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

    // The most units of one dish. The server rendered it (OrderItem.MaxQuantityPerItem) as data-max-qty on #cart.
    // The server still rejects anything above it.
    var MAX_QTY = parseInt(cart.getAttribute('data-max-qty'), 10) || 20;
    var taxPercent = parseFloat(cart.getAttribute('data-tax-percent')) || 0;
    var accessFee = parseFloat(cart.getAttribute('data-access-fee')) || 0;
    // The least food per food order for this booking. The server rendered it as data-minimum-food-order on #cart.
    var minimumPaise = Math.round((parseFloat(cart.getAttribute('data-minimum-food-order')) || 0) * 100);
    // Unused booking deposit, from the server's bill. Shown here only; the server decides what is charged.
    var depositLeft = parseFloat(cart.getAttribute('data-deposit-left')) || 0;
    var defaultImage = cart.getAttribute('data-default-image') || '';
    var selections = new Map();
    var count = 0;
    var subtotalPaise = 0;

    var list = cart.querySelector('[data-cart-list]');
    var empty = cart.querySelector('[data-cart-empty]');
    var placeOrder = cart.querySelector('[data-place-order]');
    var mobileBar = document.querySelector('[data-mobile-bar]');
    var minimumStatus = cart.querySelector('[data-minimum-status]');
    var orderHint = cart.querySelector('[data-cart-hint]');
    var mobileLink = document.querySelector('[data-mobile-link]');

    // Text targets are found once. Page elements are not replaced while the page is open.
    var countTargets = document.querySelectorAll('[data-cart-count]');
    var subtotalTargets = document.querySelectorAll('[data-subtotal]');
    var taxTargets = document.querySelectorAll('[data-tax]');
    var feeTargets = document.querySelectorAll('[data-fee]');
    var totalTargets = document.querySelectorAll('[data-total]');
    var depositTargets = document.querySelectorAll('[data-deposit]');
    var payableTargets = document.querySelectorAll('[data-payable]');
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
        var decButton = stepperButton('−', 'Remove one ' + sel.name, function () { change(id, -1); });
        var incButton = stepperButton('+', 'Add one ' + sel.name, function () { change(id, 1); });
        controls.appendChild(decButton);
        var qty = document.createElement('span');
        qty.className = 'qty-value';
        controls.appendChild(qty);
        controls.appendChild(incButton);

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
        sel.decButton = decButton;
        sel.incButton = incButton;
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
            // Limits the steppers at the ends of the allowed range (1 to MAX_QTY)
            sel.decButton.disabled = sel.qty <= 1;
            sel.incButton.disabled = sel.qty >= MAX_QTY;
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
            card.dec.disabled = sel.qty <= 1;
            card.inc.disabled = sel.qty >= MAX_QTY;
        });
    }

    // Recalculates the count, subtotal, tax, fee and total. Each text target is written once.
    function updateTotals() {
        // Whole paise, rounded half up as the server does, so the total shown is the total charged
        var taxPaise = Math.round(subtotalPaise * taxPercent / 100);
        var feePaise = count > 0 ? Math.round(accessFee * 100) : 0;
        var subtotal = subtotalPaise / 100;
        var tax = taxPaise / 100;
        var fee = feePaise / 100;
        var total = (subtotalPaise + taxPaise + feePaise) / 100;

        // The minimum applies to the food subtotal (before tax and fee), as on the server
        var shortfallPaise = Math.max(0, minimumPaise - subtotalPaise);
        var belowMinimum = shortfallPaise > 0;

        empty.hidden = count > 0;
        setAll(countTargets, itemLabel(count));
        setAll(subtotalTargets, money(round2(subtotal)));
        setAll(taxTargets, money(tax));
        setAll(feeTargets, money(fee));
        setAll(totalTargets, money(total));
        var credit = Math.min(depositLeft, total);
        setAll(depositTargets, '−' + money(credit));
        setAll(payableTargets, money(round2(total - credit)));
        placeOrder.disabled = count === 0 || belowMinimum;

        // The hint explains why Place order is off. Once the order can be placed, the CSS hides the hint.
        if (orderHint) {
            orderHint.textContent = count === 0
                ? 'Add a dish to place your order. Nothing is charged until you place it.'
                : (belowMinimum ? 'Place order unlocks once the minimum food order is reached.' : '');
        }

        if (minimumStatus) {
            minimumStatus.hidden = minimumPaise === 0;
            minimumStatus.textContent = belowMinimum
                ? 'Add ' + money(shortfallPaise / 100) + ' more to place this order (minimum ' + money(minimumPaise / 100) + ').'
                : 'Minimum reached';
        }

        if (mobileBar) {
            mobileBar.hidden = count === 0;
            setAll(mobileCountTargets, itemLabel(count));
            setAll(mobileTotalTargets, money(total));
            if (mobileLink) {
                mobileLink.textContent = count > 0 ? 'Review order' : 'View cart';
            }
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

    // Quantities already in the form (kept after a rejected order) are restored once every card is known
    var restored = [];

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
            stepper: card.querySelector('[data-stepper]'),
            dec: card.querySelector('[data-dec]'),
            inc: card.querySelector('[data-inc]')
        });

        card.querySelector('[data-add]').addEventListener('click', function () { setQty(id, 1); });
        card.querySelector('[data-inc]').addEventListener('click', function () { change(id, 1); });
        card.querySelector('[data-dec]').addEventListener('click', function () { change(id, -1); });

        var preset = parseInt((card.querySelector('[data-qty-input]') || {}).value, 10);
        if (preset > 0) {
            restored.push({ id: id, qty: preset });
        }
    });

    restored.forEach(function (item) {
        setQty(item.id, item.qty);
    });

    updateTotals();
})();