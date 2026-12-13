// Admin charts. Draws every <canvas data-chart="{json}"> with the vendored Chart.js (wwwroot/lib/chartjs).
// The JSON is written by the page: { type: "doughnut" | "bar" | "line", labels, values, colors, horizontal?, money? }.
(function () {
    "use strict";

    var rupees = new Intl.NumberFormat("en-IN", { style: "currency", currency: "INR", maximumFractionDigits: 0 });

    function readConfig(canvas) {
        try {
            return JSON.parse(canvas.getAttribute("data-chart") || "null");
        } catch (err) {
            return null;
        }
    }

    function draw(canvas) {
        if (typeof Chart === "undefined") {
            return;
        }
        var cfg = readConfig(canvas);
        if (!cfg || !Array.isArray(cfg.labels)) {
            return;
        }

        // Boosted navigation can reuse a canvas, so release the old chart first
        var previous = Chart.getChart(canvas);
        if (previous) {
            previous.destroy();
        }

        var isDoughnut = cfg.type === "doughnut";
        var isLine = cfg.type === "line";
        var accent = (cfg.colors && cfg.colors[0]) || "#b85b3f";
        var format = function (value) {
            return cfg.money ? rupees.format(value) : String(value);
        };

        new Chart(canvas, {
            type: isDoughnut ? "doughnut" : (isLine ? "line" : "bar"),
            data: {
                labels: cfg.labels,
                datasets: [isLine ? {
                    data: cfg.values,
                    borderColor: accent,
                    backgroundColor: "rgba(184, 91, 63, 0.12)",
                    fill: true,
                    tension: 0.35,
                    borderWidth: 2.5,
                    pointRadius: 3,
                    pointHoverRadius: 6,
                    pointBackgroundColor: "#fff",
                    pointBorderColor: accent,
                    pointBorderWidth: 2
                } : {
                    data: cfg.values,
                    backgroundColor: cfg.colors,
                    borderWidth: 0,
                    borderRadius: isDoughnut ? 0 : 8,
                    maxBarThickness: 36
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                // Motion: the donut sweeps in, bars grow one after another, both ease out
                animation: {
                    duration: 900,
                    easing: "easeOutQuart",
                    animateRotate: isDoughnut,
                    animateScale: false,
                    delay: function (ctx) {
                        return isDoughnut || ctx.type !== "data" ? 0 : ctx.dataIndex * 90;
                    }
                },
                transitions: {
                    active: { animation: { duration: 250 } }
                },
                indexAxis: cfg.horizontal ? "y" : "x",
                cutout: isDoughnut ? "70%" : undefined,
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        callbacks: {
                            label: function (ctx) {
                                return " " + format(isDoughnut ? ctx.parsed : (cfg.horizontal ? ctx.parsed.x : ctx.parsed.y));
                            }
                        }
                    }
                },
                scales: isDoughnut ? undefined : {
                    x: { grid: { display: false }, ticks: { color: "#78716c" } },
                    y: {
                        beginAtZero: true,
                        grid: { color: "#f1e5dd" },
                        ticks: { color: "#78716c", precision: 0, callback: function (v) { return format(v); } }
                    }
                }
            }
        });
    }

    function drawAll(root) {
        (root || document).querySelectorAll("canvas[data-chart]").forEach(draw);
    }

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
