/*
 * CRM dashboards (admin command centre and sales executive view).
 * Chart.js is loaded globally in _Layout.cshtml; this script reads the
 * server-projected snapshot from #crmDashboardData and paints every chart
 * declared on the page. Theme changes rebuild the charts with the active
 * CSS palette so both day and night modes stay legible.
 */
(function (window, document) {
    "use strict";

    function readSnapshot() {
        const element = document.getElementById("crmDashboardData");
        if (!element) {
            return null;
        }

        try {
            return JSON.parse(element.textContent || "{}");
        } catch (error) {
            console.error("Unable to read CRM dashboard data.", error);
            return null;
        }
    }

    function cssVar(styles, name, fallback) {
        const value = styles.getPropertyValue(name);
        return value && value.trim() ? value.trim() : fallback;
    }

    function hexToRgba(color, alpha) {
        const value = String(color || "").trim();

        if (value.charAt(0) === "#") {
            let hex = value.slice(1);
            if (hex.length === 3) {
                hex = hex.split("").map(function (part) { return part + part; }).join("");
            }

            if (hex.length >= 6) {
                const number = parseInt(hex.slice(0, 6), 16);
                if (!isNaN(number)) {
                    const red = (number >> 16) & 255;
                    const green = (number >> 8) & 255;
                    const blue = number & 255;
                    return "rgba(" + red + ", " + green + ", " + blue + ", " + alpha + ")";
                }
            }
        }

        const match = value.match(/rgba?\(([^)]+)\)/);
        if (match) {
            const parts = match[1].split(",").map(function (part) { return parseFloat(part); });
            if (parts.length >= 3) {
                return "rgba(" + parts[0] + ", " + parts[1] + ", " + parts[2] + ", " + alpha + ")";
            }
        }

        return value || "#0D9488";
    }

    function toNumber(value) {
        const number = Number(value);
        return Number.isFinite(number) ? number : 0;
    }

    function formatMoney(value) {
        const number = Math.round(toNumber(value));
        return "$" + number.toLocaleString("en-US");
    }

    function formatCompactMoney(value) {
        const number = toNumber(value);
        const absolute = Math.abs(number);

        if (absolute >= 1000000) {
            return "$" + (number / 1000000).toLocaleString("en-US", { maximumFractionDigits: 2 }) + "M";
        }

        if (absolute >= 1000) {
            return "$" + (number / 1000).toLocaleString("en-US", { maximumFractionDigits: 1 }) + "K";
        }

        return formatMoney(number);
    }

    function formatNumber(value) {
        return toNumber(value).toLocaleString("en-US", { maximumFractionDigits: 1 });
    }

    function formatPct(value) {
        return toNumber(value).toFixed(1) + "%";
    }

    function truncateLabel(value, maxLength) {
        const text = String(value || "");
        return text.length > maxLength ? text.slice(0, maxLength - 1) + "\u2026" : text;
    }

    function initCrmDashboards() {
        const snapshot = readSnapshot();
        if (!snapshot || typeof window.Chart === "undefined") {
            return;
        }

        const charts = [];

        function readTheme() {
            const styles = getComputedStyle(document.documentElement);
            return {
                isDark: document.documentElement.getAttribute("data-theme") === "dark",
                primary: cssVar(styles, "--primary", "#0D9488"),
                text: cssVar(styles, "--text", "#16302E"),
                muted: cssVar(styles, "--muted", "#5F7A76"),
                line: cssVar(styles, "--line", "#DCE7E4"),
                surface: cssVar(styles, "--surface", "#ffffff"),
                surfaceAlt: cssVar(styles, "--surface-alt", "#F8FBFA"),
                danger: cssVar(styles, "--danger", "#b91c1c")
            };
        }

        function destroyCharts() {
            while (charts.length) {
                const chart = charts.pop();
                try {
                    chart.destroy();
                } catch (error) {
                    console.error("Unable to dispose CRM dashboard chart.", error);
                }
            }
        }

        function track(canvas, chart) {
            if (canvas && chart) {
                charts.push(chart);
            }
            return chart;
        }

        function buildBaseOptions(theme) {
            return {
                responsive: true,
                maintainAspectRatio: false,
                animation: { duration: 450 },
                plugins: {
                    tooltip: {
                        backgroundColor: theme.isDark ? "rgba(15, 31, 29, .97)" : "rgba(16, 59, 58, .95)",
                        titleColor: "#F0FDFA",
                        bodyColor: "#D9EEEA",
                        footerColor: "#99F6E4",
                        borderColor: theme.isDark ? theme.line : "rgba(255, 255, 255, .14)",
                        borderWidth: 1,
                        padding: 10,
                        cornerRadius: 8,
                        boxWidth: 8,
                        boxHeight: 8,
                        boxPadding: 4,
                        titleFont: { weight: "700", size: 11 },
                        bodyFont: { size: 11 },
                        footerFont: { size: 10, weight: "600" },
                        footerMarginTop: 6
                    }
                }
            };
        }

        function buildTicks(theme) {
            return {
                color: theme.muted,
                font: { size: 10, weight: "600" }
            };
        }

        function buildLegend(theme) {
            return {
                position: "bottom",
                labels: {
                    color: theme.muted,
                    usePointStyle: true,
                    pointStyle: "rectRounded",
                    boxWidth: 8,
                    boxHeight: 8,
                    padding: 12,
                    font: { size: 10, weight: "650" }
                }
            };
        }

        function buildHeroSpark(theme, baseOptions) {
            const canvas = document.getElementById("crmHeroSpark");
            if (!canvas) {
                return;
            }

            const trend = Array.isArray(snapshot.trend) ? snapshot.trend : [];
            const values = trend.map(function (point) { return toNumber(point.wonValue); });

            track(canvas, new window.Chart(canvas, {
                type: "line",
                data: {
                    labels: trend.map(function (point) { return point.label; }),
                    datasets: [{
                        label: "Won value",
                        data: values,
                        borderColor: theme.primary,
                        backgroundColor: hexToRgba(theme.primary, theme.isDark ? 0.24 : 0.18),
                        borderWidth: 2,
                        fill: true,
                        tension: 0.38,
                        pointRadius: 0,
                        pointHoverRadius: 4,
                        pointHoverBackgroundColor: theme.primary,
                        pointHoverBorderColor: theme.surface,
                        pointHoverBorderWidth: 2
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    animation: { duration: 450 },
                    interaction: { mode: "index", intersect: false },
                    plugins: {
                        legend: { display: false },
                        tooltip: Object.assign({}, baseOptions.plugins.tooltip, {
                            callbacks: {
                                title: function (items) {
                                    const point = trend[items[0].dataIndex] || {};
                                    return point.month || point.label || "";
                                },
                                label: function (item) {
                                    return " Won value: " + formatMoney(item.parsed.y);
                                }
                            }
                        })
                    },
                    scales: {
                        x: { display: false, grid: { display: false } },
                        y: {
                            display: false,
                            beginAtZero: true,
                            suggestedMax: Math.max(1, Math.max.apply(null, values.concat([1]))) * 1.15
                        }
                    }
                }
            }));
        }

        function buildRevenue(theme, baseOptions) {
            const canvas = document.getElementById("crmRevenueChart");
            if (!canvas) {
                return;
            }

            const trend = Array.isArray(snapshot.trend) ? snapshot.trend : [];
            const ticks = buildTicks(theme);

            track(canvas, new window.Chart(canvas, {
                type: "bar",
                data: {
                    labels: trend.map(function (point) { return point.label; }),
                    datasets: [
                        {
                            label: "New leads",
                            data: trend.map(function (point) { return toNumber(point.newLeads); }),
                            backgroundColor: "#5EEAD4",
                            hoverBackgroundColor: "#2DD4BF",
                            borderRadius: 5,
                            maxBarThickness: 22,
                            yAxisID: "y"
                        },
                        {
                            label: "Won deals",
                            data: trend.map(function (point) { return toNumber(point.wonDeals); }),
                            backgroundColor: theme.primary,
                            hoverBackgroundColor: theme.isDark ? "#5EEAD4" : "#0F766E",
                            borderRadius: 5,
                            maxBarThickness: 22,
                            yAxisID: "y"
                        },
                        {
                            label: "Won value",
                            type: "line",
                            data: trend.map(function (point) { return toNumber(point.wonValue); }),
                            borderColor: "#F59E0B",
                            backgroundColor: "#F59E0B",
                            borderWidth: 2,
                            tension: 0.35,
                            pointRadius: 2.5,
                            pointHoverRadius: 4,
                            pointBackgroundColor: "#F59E0B",
                            pointBorderColor: theme.surface,
                            pointBorderWidth: 1.5,
                            fill: false,
                            yAxisID: "yValue"
                        }
                    ]
                },
                options: Object.assign({}, baseOptions, {
                    interaction: { mode: "index", intersect: false },
                    plugins: Object.assign({}, baseOptions.plugins, {
                        legend: { display: false },
                        tooltip: Object.assign({}, baseOptions.plugins.tooltip, {
                            callbacks: {
                                title: function (items) {
                                    const point = trend[items[0].dataIndex] || {};
                                    return point.month || point.label || "";
                                },
                                label: function (context) {
                                    if (context.datasetIndex === 0) {
                                        return " New leads: " + formatNumber(context.parsed.y);
                                    }

                                    if (context.datasetIndex === 1) {
                                        return " Won deals: " + formatNumber(context.parsed.y);
                                    }

                                    return " Won value: " + formatMoney(context.parsed.y);
                                }
                            }
                        })
                    }),
                    scales: {
                        x: {
                            grid: { display: false },
                            ticks: Object.assign({ maxRotation: 0 }, ticks)
                        },
                        y: {
                            beginAtZero: true,
                            grid: { color: theme.line },
                            ticks: Object.assign({ precision: 0 }, ticks)
                        },
                        yValue: {
                            position: "right",
                            beginAtZero: true,
                            grid: { display: false },
                            ticks: Object.assign({
                                callback: function (value) { return formatCompactMoney(value); }
                            }, ticks)
                        }
                    }
                })
            }));
        }

        function buildFunnel(theme, baseOptions) {
            const canvas = document.getElementById("crmFunnelChart");
            if (!canvas) {
                return;
            }

            const funnel = Array.isArray(snapshot.funnel) ? snapshot.funnel : [];
            const ticks = buildTicks(theme);

            track(canvas, new window.Chart(canvas, {
                type: "bar",
                data: {
                    labels: funnel.map(function (stage) { return stage.name; }),
                    datasets: [{
                        label: "Open leads",
                        data: funnel.map(function (stage) { return toNumber(stage.leadCount); }),
                        backgroundColor: hexToRgba(theme.primary, 0.82),
                        hoverBackgroundColor: theme.primary,
                        borderRadius: 6,
                        maxBarThickness: 22
                    }]
                },
                options: Object.assign({}, baseOptions, {
                    indexAxis: "y",
                    plugins: Object.assign({}, baseOptions.plugins, {
                        legend: { display: false },
                        tooltip: Object.assign({}, baseOptions.plugins.tooltip, {
                            callbacks: {
                                label: function (context) {
                                    return " Open leads: " + formatNumber(context.parsed.x);
                                },
                                afterLabel: function (context) {
                                    const stage = funnel[context.dataIndex] || {};
                                    return [
                                        "Pipeline value: " + formatMoney(stage.value),
                                        "Progression weight: " + formatNumber(stage.stageWeight) + "%"
                                    ];
                                }
                            }
                        })
                    }),
                    scales: {
                        x: {
                            beginAtZero: true,
                            grid: { color: theme.line },
                            ticks: Object.assign({ precision: 0 }, ticks)
                        },
                        y: {
                            grid: { display: false },
                            ticks: Object.assign({
                                color: theme.text,
                                font: { size: 11, weight: "650" },
                                callback: function (value) { return truncateLabel(this.getLabelForValue(value), 18); }
                            })
                        }
                    }
                })
            }));
        }

        function buildFollowUps(theme, baseOptions) {
            const canvas = document.getElementById("crmFollowUpChart");
            if (!canvas) {
                return;
            }

            const followUps = snapshot.followUps || {};
            const overdue = toNumber(followUps.overdue);
            const dueToday = toNumber(followUps.dueToday);
            const upcoming = toNumber(followUps.upcoming);
            const unscheduled = toNumber(followUps.unscheduled);
            const active = toNumber(followUps.active);
            const later = Math.max(0, active - overdue - dueToday - upcoming - unscheduled);
            const values = [overdue, dueToday, upcoming, unscheduled, later];
            const labels = ["Overdue", "Due today", "Next 7 days", "Not scheduled", "Scheduled later"];
            const colors = [theme.danger, "#F59E0B", "#0EA5E9", "#CBDDD9", theme.primary];
            const total = values.reduce(function (sum, value) { return sum + value; }, 0);

            track(canvas, new window.Chart(canvas, {
                type: "doughnut",
                data: {
                    labels: labels,
                    datasets: [{
                        data: values,
                        backgroundColor: colors,
                        hoverBackgroundColor: colors,
                        borderWidth: 0,
                        hoverOffset: 4,
                        spacing: 2
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    animation: { duration: 450 },
                    cutout: "72%",
                    plugins: {
                        legend: { display: false },
                        tooltip: Object.assign({}, baseOptions.plugins.tooltip, {
                            callbacks: {
                                label: function (context) {
                                    const value = toNumber(context.parsed);
                                    const share = total > 0 ? formatPct(value * 100 / total) : "0.0%";
                                    return " " + context.label + ": " + formatNumber(value) + " (" + share + ")";
                                }
                            }
                        })
                    }
                }
            }));
        }

        function buildTarget(theme) {
            const canvas = document.getElementById("crmTargetChart");
            if (!canvas) {
                return;
            }

            const target = snapshot.target || {};
            const goal = toNumber(target.target);
            const achieved = Math.max(0, toNumber(target.achieved));
            const achievedSegment = Math.min(goal, achieved);
            const remainingSegment = Math.max(0, goal - achievedSegment);

            track(canvas, new window.Chart(canvas, {
                type: "doughnut",
                data: {
                    labels: ["Achieved", "Remaining"],
                    datasets: [{
                        data: [achievedSegment, remainingSegment],
                        backgroundColor: [theme.primary, theme.isDark ? "#24413d" : "#E3EDEA"],
                        hoverBackgroundColor: [theme.primary, theme.isDark ? "#2f504b" : "#CBDDD9"],
                        borderWidth: 0,
                        hoverOffset: 3,
                        spacing: 2
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    animation: { duration: 450 },
                    cutout: "72%",
                    plugins: {
                        legend: { display: false },
                        tooltip: {
                            backgroundColor: theme.isDark ? "rgba(15, 31, 29, .97)" : "rgba(16, 59, 58, .95)",
                            titleColor: "#F0FDFA",
                            bodyColor: "#D9EEEA",
                            borderColor: theme.isDark ? theme.line : "rgba(255, 255, 255, .14)",
                            borderWidth: 1,
                            padding: 10,
                            cornerRadius: 8,
                            boxWidth: 8,
                            boxHeight: 8,
                            boxPadding: 4,
                            titleFont: { weight: "700", size: 11 },
                            bodyFont: { size: 11 },
                            callbacks: {
                                title: function () { return target.monthLabel || "Monthly target"; },
                                label: function (context) {
                                    return " " + context.label + ": " + formatMoney(context.parsed);
                                },
                                footer: function () {
                                    return "Attainment: " + formatPct(target.attainment);
                                }
                            }
                        }
                    }
                }
            }));
        }

        function buildSources(theme, baseOptions) {
            const canvas = document.getElementById("crmSourcesChart");
            if (!canvas) {
                return;
            }

            const sources = Array.isArray(snapshot.sources) ? snapshot.sources : [];
            const ticks = buildTicks(theme);

            track(canvas, new window.Chart(canvas, {
                type: "bar",
                data: {
                    labels: sources.map(function (source) { return source.name; }),
                    datasets: [
                        {
                            label: "Leads",
                            data: sources.map(function (source) { return toNumber(source.leads); }),
                            backgroundColor: "#5EEAD4",
                            hoverBackgroundColor: "#2DD4BF",
                            borderRadius: 5,
                            maxBarThickness: 18
                        },
                        {
                            label: "Won deals",
                            data: sources.map(function (source) { return toNumber(source.wonDeals); }),
                            backgroundColor: theme.primary,
                            hoverBackgroundColor: theme.isDark ? "#5EEAD4" : "#0F766E",
                            borderRadius: 5,
                            maxBarThickness: 18
                        }
                    ]
                },
                options: Object.assign({}, baseOptions, {
                    indexAxis: "y",
                    plugins: Object.assign({}, baseOptions.plugins, {
                        legend: buildLegend(theme),
                        tooltip: Object.assign({}, baseOptions.plugins.tooltip, {
                            callbacks: {
                                label: function (context) {
                                    return " " + context.dataset.label + ": " + formatNumber(context.parsed.x);
                                },
                                footer: function (items) {
                                    const source = sources[items[0].dataIndex] || {};
                                    return [
                                        "Win rate: " + formatPct(source.conversionRate),
                                        "Open pipeline: " + formatMoney(source.pipelineValue),
                                        "Won value: " + formatMoney(source.wonValue)
                                    ];
                                }
                            }
                        })
                    }),
                    scales: {
                        x: {
                            beginAtZero: true,
                            grid: { color: theme.line },
                            ticks: Object.assign({ precision: 0 }, ticks)
                        },
                        y: {
                            grid: { display: false },
                            ticks: Object.assign({
                                color: theme.text,
                                font: { size: 11, weight: "650" },
                                callback: function (value) { return truncateLabel(this.getLabelForValue(value), 16); }
                            })
                        }
                    }
                })
            }));
        }

        function buildOwners(theme, baseOptions) {
            const canvas = document.getElementById("crmOwnersChart");
            if (!canvas) {
                return;
            }

            const owners = Array.isArray(snapshot.owners) ? snapshot.owners : [];
            const ticks = buildTicks(theme);

            track(canvas, new window.Chart(canvas, {
                type: "bar",
                data: {
                    labels: owners.map(function (owner) { return owner.name; }),
                    datasets: [{
                        label: "Open pipeline",
                        data: owners.map(function (owner) { return toNumber(owner.pipelineValue); }),
                        backgroundColor: hexToRgba(theme.primary, 0.82),
                        hoverBackgroundColor: theme.primary,
                        borderRadius: 6,
                        maxBarThickness: 20
                    }]
                },
                options: Object.assign({}, baseOptions, {
                    indexAxis: "y",
                    plugins: Object.assign({}, baseOptions.plugins, {
                        legend: { display: false },
                        tooltip: Object.assign({}, baseOptions.plugins.tooltip, {
                            callbacks: {
                                label: function (context) {
                                    return " Open pipeline: " + formatMoney(context.parsed.x);
                                },
                                afterLabel: function (context) {
                                    const owner = owners[context.dataIndex] || {};
                                    return [
                                        "Active leads: " + formatNumber(owner.activeLeads),
                                        "Won deals: " + formatNumber(owner.wonDeals) + " (" + formatMoney(owner.wonValue) + ")",
                                        "Overdue follow-ups: " + formatNumber(owner.overdueFollowUps),
                                        "Win rate: " + formatPct(owner.conversionRate)
                                    ];
                                }
                            }
                        })
                    }),
                    scales: {
                        x: {
                            beginAtZero: true,
                            grid: { color: theme.line },
                            ticks: Object.assign({
                                callback: function (value) { return formatCompactMoney(value); }
                            }, ticks)
                        },
                        y: {
                            grid: { display: false },
                            ticks: Object.assign({
                                color: theme.text,
                                font: { size: 11, weight: "650" },
                                callback: function (value) { return truncateLabel(this.getLabelForValue(value), 16); }
                            })
                        }
                    }
                })
            }));
        }

        function buildAll() {
            destroyCharts();
            const theme = readTheme();

            window.Chart.defaults.font.family = "'Segoe UI', system-ui, -apple-system, sans-serif";
            window.Chart.defaults.font.size = 11;
            window.Chart.defaults.color = theme.muted;
            window.Chart.defaults.borderColor = theme.line;

            const baseOptions = buildBaseOptions(theme);
            buildHeroSpark(theme, baseOptions);
            buildRevenue(theme, baseOptions);
            buildFunnel(theme, baseOptions);
            buildFollowUps(theme, baseOptions);
            buildTarget(theme);
            buildSources(theme, baseOptions);
            buildOwners(theme, baseOptions);
        }

        buildAll();

        if (typeof MutationObserver !== "undefined") {
            let scheduled = 0;
            const observer = new MutationObserver(function () {
                if (scheduled) {
                    cancelAnimationFrame(scheduled);
                }

                scheduled = requestAnimationFrame(function () {
                    scheduled = 0;
                    buildAll();
                });
            });

            observer.observe(document.documentElement, {
                attributes: true,
                attributeFilter: ["data-theme"]
            });
        }
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initCrmDashboards);
    } else {
        initCrmDashboards();
    }
})(window, document);
