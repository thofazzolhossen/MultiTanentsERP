/* =========================================================
 * HRM analytics reports (metadata-driven shared controller)
 * ---------------------------------------------------------
 * One shared view renders the filters, summary strip and grid
 * from the report definition embedded by the server. This
 * script powers every HRM analytics report page:
 *   - server-side paged infinite grid (10k+ employees)
 *   - company / department / employee / period filters
 *   - limited remote employee search in the lookups endpoint
 *   - summary metric cards from DB-side aggregation
 *   - top-bar report download through App.report.register
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const pageElement = document.getElementById("hrmReportPage");
        const gridElement = document.getElementById("HrmReportGrid");
        if (!pageElement || !gridElement) { return; }

        const config = gridElement.dataset;
        const toast = App.toast;
        const ajax = App.ajax;
        const definitionElement = document.getElementById(
            config.definitionId || "hrmReportDefinition");

        if (!definitionElement) { return; }

        let definition = null;
        try {
            definition = JSON.parse(definitionElement.textContent || "{}");
        } catch (error) {
            console.error("HrmAnalyticsReports: invalid report definition.", error);
            return;
        }

        if (!definition || !definition.key) { return; }

        let lookups = {};
        let grid = null;
        let appliedFilters = null;
        let currentFilters = {};
        let summaryRequestId = 0;

        /* -----------------------------------------------------
         * Filter helpers
         * --------------------------------------------------- */
        function filterElement(key) {
            return $("#hrmReportFilterForm [data-filter-key='" + key + "']");
        }

        function collectFilters() {
            const params = {};
            $("#hrmReportFilterForm [data-filter-key]").each(function () {
                const key = this.getAttribute("data-filter-key");
                if (!key) { return; }
                const raw = $(this).val();
                if (Array.isArray(raw)) {
                    const values = raw
                        .map(function (value) { return String(value || "").trim(); })
                        .filter(function (value) { return Boolean(value); });
                    if (values.length) {
                        params[key] = values;
                    }
                    return;
                }
                const value = String(raw || "").trim();
                if (value) {
                    params[key] = value;
                }
            });
            return params;
        }

        function scopeLookupParams() {
            const params = {};
            ["branchIds", "departmentIds", "sectionIds"].forEach(function (key) {
                const $input = filterElement(key);
                if (!$input.length) { return; }
                const raw = $input.val();
                const values = (Array.isArray(raw) ? raw : [raw])
                    .map(function (value) { return String(value || "").trim(); })
                    .filter(function (value) { return Boolean(value); });
                if (values.length) {
                    params[key] = values;
                }
            });
            return params;
        }

        function optionItems(list) {
            return (list || []).map(function (item) {
                return {
                    id: item.id,
                    name: String(item.name || "") + (item.code ? " (" + item.code + ")" : "")
                };
            });
        }

        function yearItems() {
            return (lookups.years || []).map(function (year) {
                return { id: String(year), name: String(year) };
            });
        }

        function resolveDefault(token) {
            const now = new Date();
            switch (String(token || "")) {
                case "today":
                    return App.localTodayIso();
                case "startOfMonth":
                    return now.getFullYear() + "-" + App.pad2(now.getMonth() + 1) + "-01";
                case "currentYear":
                    return String(now.getFullYear());
                case "currentMonth":
                    return String(now.getMonth() + 1);
                default:
                    return String(token || "");
            }
        }

        function fillLookupFilter(filter) {
            if (filter.options && filter.options.length) {
                return;
            }

            const items = filter.lookup === "branches" ? optionItems(lookups.branches)
                : filter.lookup === "departments" ? optionItems(lookups.departments)
                    : filter.lookup === "sections" ? optionItems(lookups.sections)
                        : filter.lookup === "leaveTypes" ? optionItems(lookups.leaveTypes)
                            : filter.lookup === "years" ? yearItems()
                                : null;

            if (!items) { return; }

            const $select = filterElement(filter.key);
            if (!$select.length) { return; }

            if (filter.multiple) {
                $select.empty();
                items.forEach(function (item) {
                    $select.append($("<option>").val(item.id).text(item.name));
                });
                if (typeof window.refreshSelect2 === "function") {
                    window.refreshSelect2($select, { multiple: true });
                } else {
                    $select.trigger("change");
                }
                return;
            }

            App.fillSelect($select, items, filter.placeholder || "All");
        }

        function initEmployeeFilter(filter) {
            const $select = filterElement(filter.key);
            if (!$select.length || !$.fn || !$.fn.select2) { return; }

            if ($select.hasClass("select2-hidden-accessible")) {
                try { $select.select2("destroy"); } catch (error) { /* re-initialise below */ }
            }

            $select.select2({
                width: "100%",
                placeholder: filter.placeholder || "All employees",
                allowClear: true,
                multiple: filter.multiple === true,
                minimumInputLength: 0,
                ajax: {
                    url: config.lookupsUrl,
                    dataType: "json",
                    delay: 250,
                    cache: false,
                    transport: function (params, success, failure) {
                        const data = Object.assign(
                            { employeeSearch: (params && params.term) || "" },
                            scopeLookupParams());
                        const request = ajax({
                            url: config.lookupsUrl,
                            method: "GET",
                            data: data,
                            traditional: true
                        });
                        request.done(function (response) { success(response); })
                            .fail(function (xhr) { failure(xhr); });
                        return request;
                    },
                    processResults: function (data) {
                        const employees = (data && data.employees) || [];
                        return {
                            results: employees.map(function (employee) {
                                return {
                                    id: employee.id,
                                    text: (employee.employeeNo ? employee.employeeNo + " - " : "")
                                        + (employee.name || "")
                                };
                            })
                        };
                    }
                }
            });
        }

        function applyDefaults() {
            (definition.filters || []).forEach(function (filter) {
                const $input = filterElement(filter.key);
                if (!$input.length) { return; }

                if (filter.kind === "employee") {
                    $input.val(null).trigger("change");
                    return;
                }

                if (filter.kind === "select" && filter.multiple) {
                    $input.val(null);
                    if (typeof window.syncSelect2 === "function") {
                        window.syncSelect2($input);
                    } else {
                        $input.trigger("change.select2");
                    }
                    return;
                }

                const value = filter["default"] ? resolveDefault(filter["default"]) : "";
                $input.val(value);

                if (filter.kind === "select") {
                    if (typeof window.syncSelect2 === "function") {
                        window.syncSelect2($input);
                    } else {
                        $input.trigger("change.select2");
                    }
                }
            });
        }

        /* -----------------------------------------------------
         * Summary cards
         * --------------------------------------------------- */
        function formatMetricValue(metric) {
            const raw = Number(metric && metric.value);
            const value = Number.isFinite(raw) ? raw : 0;

            switch (String((metric && metric.format) || "number").toLowerCase()) {
                case "percent":
                    return App.formatPct(value);
                case "quantity":
                    return App.formatQty(value);
                case "integer":
                    return Math.round(value).toLocaleString("en-US");
                case "number":
                default:
                    return App.formatAmount(value);
            }
        }

        function renderSummary(metrics) {
            const $container = $("#hrmReportSummary");
            if (!$container.length) { return; }

            if (!Array.isArray(metrics) || metrics.length === 0) {
                $container.empty().css("display", "none");
                return;
            }

            const html = metrics.map(function (metric) {
                const footnote = metric.footnote
                    ? '<span class="stat-foot">' + App.escapeHtml(metric.footnote) + "</span>"
                    : "";
                return '<div class="card stat-card"><div class="stat">' +
                    '<span class="stat-label">' + App.escapeHtml(metric.label || "") + "</span>" +
                    '<strong class="stat-value">' + App.escapeHtml(formatMetricValue(metric)) + "</strong>" +
                    footnote +
                    "</div></div>";
            }).join("");

            $container.html(html).css("display", "grid");
        }

        function loadSummary(filters) {
            const requestId = ++summaryRequestId;
            ajax({ url: config.summaryUrl, method: "GET", data: filters, traditional: true })
                .done(function (metrics) {
                    if (requestId !== summaryRequestId) { return; }
                    renderSummary(metrics || []);
                })
                .fail(function () {
                    if (requestId !== summaryRequestId) { return; }
                    renderSummary([]);
                    toast("error", "Failed to load the report summary.");
                });
        }

        /* -----------------------------------------------------
         * Grid columns
         * --------------------------------------------------- */
        function formatReportDate(value) {
            const text = String(value || "").slice(0, 10);
            if (!/^\d{4}-\d{2}-\d{2}$/.test(text)) {
                return String(value || "");
            }
            return App.formatDate(text);
        }

        function isNumericType(type) {
            return type === "number" || type === "quantity" || type === "integer" || type === "percent";
        }

        function renderCell(column, value) {
            if (value === null || value === undefined || value === "") {
                return isNumericType(column.type) ? "" : '<span class="muted">-</span>';
            }

            switch (column.type) {
                case "number":
                    return App.escapeHtml(App.formatAmount(value));
                case "quantity":
                    return App.escapeHtml(App.formatQty(value));
                case "integer":
                    return App.escapeHtml(Math.round(App.parseNumber(value)).toLocaleString("en-US"));
                case "percent":
                    return App.escapeHtml(App.formatQty(value) + "%");
                case "date":
                    return App.escapeHtml(formatReportDate(value));
                case "badge":
                    return App.labelBadge(String(value), column.tones || null, "muted");
                default:
                    return App.escapeHtml(value);
            }
        }

        function buildColumns(columns) {
            return (columns || []).map(function (column) {
                const weight = Number(column.weight) || 1;
                return {
                    colId: column.key,
                    field: column.key,
                    headerName: column.header || column.key,
                    flex: weight,
                    minWidth: Math.max(85, Math.min(240, Math.round(weight * 115))),
                    sortable: true,
                    filter: false,
                    resizable: true,
                    cellStyle: isNumericType(column.type)
                        ? { textAlign: "right" }
                        : null,
                    cellRenderer: function (params) {
                        return renderCell(column, params.value);
                    }
                };
            });
        }

        /* -----------------------------------------------------
         * Infinite server-side grid
         * --------------------------------------------------- */
        function buildDataSource() {
            return {
                getRows: function (params) {
                    const sort = Array.isArray(params.sortModel) && params.sortModel.length
                        ? params.sortModel[0]
                        : null;
                    const data = Object.assign({}, currentFilters, {
                        skip: params.startRow,
                        pageSize: Math.max(params.endRow - params.startRow, 1)
                    });

                    if (sort) {
                        data.sortBy = sort.colId;
                        data.sortDir = sort.sort;
                    }

                    ajax({ url: config.listUrl, method: "GET", data: data, traditional: true })
                        .done(function (response) {
                            params.successCallback(
                                (response && response.items) || [],
                                Number(response && response.totalCount) || 0);
                        })
                        .fail(function () {
                            toast("error", "Failed to load report rows.");
                            params.failCallback();
                        });
                }
            };
        }

        function reloadGrid() {
            if (!grid) { return; }

            const api = grid.gridApi;
            if (!api) { return; }

            const onFirstPage = typeof api.paginationGetCurrentPage !== "function" ||
                api.paginationGetCurrentPage() === 0;

            if (!onFirstPage && typeof api.purgeInfiniteCache === "function") {
                api.purgeInfiniteCache();
                if (typeof api.paginationGoToFirstPage === "function") {
                    api.paginationGoToFirstPage();
                }
                return;
            }

            if (typeof api.refreshInfiniteCache === "function") {
                api.refreshInfiniteCache();
            } else if (typeof grid.refresh === "function") {
                grid.refresh();
            }
        }

        function refreshAll() {
            currentFilters = collectFilters();
            appliedFilters = currentFilters;
            loadSummary(currentFilters);
            reloadGrid();
        }

        function bootstrap() {
            (definition.filters || []).forEach(function (filter) {
                if (filter.kind === "employee") {
                    initEmployeeFilter(filter);
                } else if (filter.kind === "select") {
                    fillLookupFilter(filter);
                }
            });

            applyDefaults();

            currentFilters = collectFilters();
            appliedFilters = currentFilters;
            loadSummary(currentFilters);

            grid = window.initGrid("HrmReportGrid", {
                title: definition.title || "Report",
                showSearch: false,
                showExport: false,
                rowModelType: "infinite",
                dataSource: buildDataSource(),
                cacheBlockSize: 100,
                pageSize: 50,
                pageSizes: [25, 50, 100, 200, 500],
                height: "620px",
                countLabel: "Showing {count} entries",
                defaultColDef: { filter: false },
                columnDefs: buildColumns(definition.columns || [])
            });
        }

        if (window.App && App.report) {
            App.report.register({
                key: definition.key,
                title: definition.title || "Report",
                filters: function () { return appliedFilters || collectFilters(); }
            });
        }

        $("#hrmReportFilterForm").on("submit", function (event) {
            event.preventDefault();
            refreshAll();
        });

        $("#hrmReportReset").on("click", function () {
            applyDefaults();
            refreshAll();
        });

        ajax({ url: config.lookupsUrl, method: "GET" })
            .done(function (data) {
                lookups = data || {};
                bootstrap();
            })
            .fail(function () {
                lookups = {};
                toast("error", "Failed to load report options.");
                bootstrap();
            });
    });
})(window.jQuery);
