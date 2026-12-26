// Staff dashboard (Phoenix pattern, jQuery). The charts load their data by AJAX from the page's handlers
// and are drawn with amCharts 5 (lib/amcharts, loaded by the layout before this file runs).
$(document).ready(function () {
    var root = $('#dashboard-page');
    if (!root.length) { return; }

    var token = function () { return $('input[name="__RequestVerificationToken"]').first().val(); };

    // One amCharts root per chart element; a new drawing replaces the old one
    function draw(el, drawChart) {
        var previous = $(el).data('amRoot');
        if (previous) { previous.dispose(); }
        var chartRoot = am5.Root.new(el);
        chartRoot.setThemes([am5themes_Animated.new(chartRoot)]);
        drawChart(chartRoot);
        $(el).data('amRoot', chartRoot);
    }

    function categoryAxes(chart, chartRoot, labels) {
        var xAxis = chart.xAxes.push(am5xy.CategoryAxis.new(chartRoot, {
            categoryField: 'label',
            renderer: am5xy.AxisRendererX.new(chartRoot, { minGridDistance: 30 })
        }));
        xAxis.data.setAll(labels.map(function (label) { return { label: label }; }));
        var yAxis = chart.yAxes.push(am5xy.ValueAxis.new(chartRoot, {
            renderer: am5xy.AxisRendererY.new(chartRoot, {}),
            min: 0
        }));
        return { xAxis: xAxis, yAxis: yAxis };
    }

    function series(chart, chartRoot, axes, Type, name, labels, values, color) {
        var s = chart.series.push(Type.new(chartRoot, {
            name: name,
            xAxis: axes.xAxis,
            yAxis: axes.yAxis,
            valueYField: 'value',
            categoryXField: 'label',
            fill: am5.color(color),
            stroke: am5.color(color)
        }));
        s.data.setAll(labels.map(function (label, i) { return { label: label, value: values[i] }; }));
    }

    function drawLine(el, labels, values) {
        draw(el, function (chartRoot) {
            var chart = chartRoot.container.children.push(am5xy.XYChart.new(chartRoot, { panX: false, panY: false, wheelX: 'none', wheelY: 'none' }));
            series(chart, chartRoot, categoryAxes(chart, chartRoot, labels), am5xy.LineSeries, 'Bookings', labels, values, '#b85b3f');
        });
    }

    function drawColumns(el, labels, values) {
        draw(el, function (chartRoot) {
            var chart = chartRoot.container.children.push(am5xy.XYChart.new(chartRoot, { panX: false, panY: false, wheelX: 'none', wheelY: 'none' }));
            series(chart, chartRoot, categoryAxes(chart, chartRoot, labels), am5xy.ColumnSeries, 'Orders', labels, values, '#b85b3f');
        });
    }

    // Bookings per day, last 7 days
    $.ajax({
        url: root.data('bookings-url'),
        method: 'POST',
        headers: { RequestVerificationToken: token() },
        dataType: 'json'
    }).done(function (data) {
        $('#bookings-total').text(data.total);
        drawLine(document.getElementById('bookings-chart'), data.labels, data.values);
    });

    // Orders trend: one period at a time, chosen with the buttons
    function loadOrders(period) {
        $.ajax({
            url: root.data('orders-url'),
            method: 'POST',
            data: { period: period, __RequestVerificationToken: token() },
            dataType: 'json'
        }).done(function (data) {
            drawColumns(document.getElementById('orders-chart'), data.labels, data.values);
        });
    }

    $(document).off('.dashboard');
    $(document).on('click.dashboard', '#dashboard-page .oc-period-btn', function () {
        var button = $(this);
        button.siblings('.oc-period-btn').removeClass('is-active').attr('aria-pressed', 'false');
        button.addClass('is-active').attr('aria-pressed', 'true');
        loadOrders(button.data('period'));
    });

    loadOrders('day');
});
