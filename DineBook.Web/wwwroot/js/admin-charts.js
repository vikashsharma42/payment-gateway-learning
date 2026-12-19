// Admin charts, drawn with amCharts 5 (wwwroot/lib/amcharts).
// Each <div data-chart="{json}"> becomes one chart. The JSON is written by the page:
// { type: "line" | "bar", labels, values, colors?, money? }
// or, for a chart with period buttons: { type, money?, colors?, defaultPeriod, periods: { day: {labels, values}, ... } }
(function () {
    "use strict";

    // Boosted navigation re-runs this script on every page. Page-wide listeners are bound only once;
    // a re-run just draws the charts on the new page.
    if (window.__dineAdminChartsBound) {
        drawAll(document);
        return;
    }
    window.__dineAdminChartsBound = true;

    var DEFAULT_ACCENT = "#cf3f1d";
    var MAX_LIBRARY_WAITS = 50; // 50 x 100 ms = 5 s

    function readConfig(el) {
        try {
            return JSON.parse(el.getAttribute("data-chart") || "null");
        } catch (err) {
            return null;
        }
    }

    // Pick the series to show: the period chosen on the element, or the default period
    function resolveSeries(el, cfg) {
        if (!cfg.periods) {
            return cfg;
        }
        var keys = Object.keys(cfg.periods);
        var key = el.getAttribute("data-period") || cfg.defaultPeriod || keys[0];
        var series = cfg.periods[key] || cfg.periods[keys[0]];
        return {
            type: cfg.type,
            money: cfg.money,
            colors: cfg.colors,
            labels: series.labels,
            values: series.values
        };
    }

    // Find the amCharts root already drawn in this element, if any
    function findRoot(el) {
        return am5.registry.rootElements.find(function (root) { return root.dom === el; });
    }

    function draw(el, waited) {
        waited = waited || 0;
        if (typeof am5 === "undefined" || typeof am5xy === "undefined" || typeof am5themes_Animated === "undefined") {
            // The library script can still be loading after a boosted navigation; wait for it briefly
            if (waited < MAX_LIBRARY_WAITS) {
                setTimeout(function () { draw(el, waited + 1); }, 100);
                return;
            }
            console.warn("[admin-charts] amCharts did not load; chart not drawn.", el);
            return;
        }
        var raw = readConfig(el);
        if (!raw) {
            console.warn("[admin-charts] Chart data is missing or invalid.", el);
            return;
        }
        var cfg = resolveSeries(el, raw);
        if (!Array.isArray(cfg.labels)) {
            console.warn("[admin-charts] Chart data is missing or invalid.", el);
            return;
        }
        if (el.getBoundingClientRect().height === 0) {
            console.warn("[admin-charts] Chart container has zero height; check CSS.", el);
        }

        // Boosted navigation or a period change can reuse an element, so release the old chart first
        var previous = findRoot(el);
        if (previous) {
            previous.dispose();
        }

        var root = am5.Root.new(el);
        // Remove AMCharts branding/logo if present
        root._logo?.dispose();
        root.setThemes([am5themes_Animated.new(root)]);
        root.numberFormatter.set("numberFormat", cfg.money ? "'₹'#,##0" : "#,##0");

        var accent = (cfg.colors && cfg.colors[0]) || DEFAULT_ACCENT;
        var data = cfg.labels.map(function (label, i) {
            return {
                label: label,
                value: Number(cfg.values[i]) || 0,
                color: (cfg.colors && cfg.colors[i]) || accent
            };
        });

        var chart = root.container.children.push(am5xy.XYChart.new(root, {
            panX: false,
            panY: false,
            wheelX: "none",
            wheelY: "none",
            paddingLeft: 0,
            paddingRight: 8
        }));

        var xRenderer = am5xy.AxisRendererX.new(root, { minGridDistance: 40 });
        xRenderer.grid.template.set("visible", false);
        var xAxis = chart.xAxes.push(am5xy.CategoryAxis.new(root, {
            categoryField: "label",
            renderer: xRenderer
        }));
        xAxis.data.setAll(data);

        var yRenderer = am5xy.AxisRendererY.new(root, {});
        yRenderer.grid.template.setAll({ stroke: am5.color("#f1e5dd"), strokeOpacity: 1 });
        var yAxis = chart.yAxes.push(am5xy.ValueAxis.new(root, {
            renderer: yRenderer,
            min: 0,
            extraMax: 0.1
        }));

        var series;
        if (cfg.type === "line") {
            series = chart.series.push(am5xy.LineSeries.new(root, {
                name: "Amount",
                xAxis: xAxis,
                yAxis: yAxis,
                categoryXField: "label",
                valueYField: "value",
                stroke: am5.color(accent),
                fill: am5.color(accent),
                tooltip: am5.Tooltip.new(root, { labelText: "{valueY}" })
            }));
            series.strokes.template.setAll({ strokeWidth: 2.5 });
            series.fills.template.setAll({ visible: true, fillOpacity: 0.12 });
            series.bullets.push(function () {
                return am5.Bullet.new(root, {
                    sprite: am5.Circle.new(root, {
                        radius: 4,
                        fill: am5.color("#ffffff"),
                        stroke: am5.color(accent),
                        strokeWidth: 2
                    })
                });
            });
        } else {
            series = chart.series.push(am5xy.ColumnSeries.new(root, {
                name: "Amount",
                xAxis: xAxis,
                yAxis: yAxis,
                categoryXField: "label",
                valueYField: "value",
                tooltip: am5.Tooltip.new(root, { labelText: "{valueY}" })
            }));
            series.columns.template.setAll({
                width: am5.percent(60),
                cornerRadiusTL: 8,
                cornerRadiusTR: 8,
                strokeOpacity: 0
            });
            // Each column takes its own colour from the data
            series.columns.template.adapters.add("fill", function (fill, target) {
                var item = target.dataItem;
                return item && item.dataContext.color ? am5.color(item.dataContext.color) : fill;
            });
        }

        series.data.setAll(data);
        series.appear(900);
        chart.appear(900, 100);
    }

    function drawAll(root) {
        (root || document).querySelectorAll("[data-chart]").forEach(function (el) { draw(el); });
    }

    // Period buttons: [data-chart-period] switches the chart named by [data-chart-target]
    document.addEventListener("click", function (evt) {
        var button = evt.target.closest ? evt.target.closest("[data-chart-period]") : null;
        if (!button) {
            return;
        }
        var target = document.getElementById(button.getAttribute("data-chart-target"));
        if (!target) {
            return;
        }
        target.setAttribute("data-period", button.getAttribute("data-chart-period"));
        button.parentElement.querySelectorAll("[data-chart-period]").forEach(function (b) {
            var active = b === button;
            b.classList.toggle("is-active", active);
            b.setAttribute("aria-pressed", active ? "true" : "false");
        });
        draw(target);
    });

    // Scripts run after the page is parsed (defer), so draw now; also redraw after boosted navigation
    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", function () { drawAll(document); });
    } else {
        drawAll(document);
    }
    document.addEventListener("htmx:afterSettle", function (evt) {
        drawAll(evt.target);
    });
})();
