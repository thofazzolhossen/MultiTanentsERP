/* =========================================================
 * HRM Payroll Summary & History (report)
 * Payroll run history with totals, status trail and
 * disbursement info. Grid-only, no export.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("PayrollSummaryGrid");
        if (!gridElement) { return; }

        const config = gridElement.dataset;
        const toast = App.toast;
        const ajax = App.ajax;
        const monthNames = ["January", "February", "March", "April", "May", "June",
            "July", "August", "September", "October", "November", "December"];
        const statusTones = {
            Draft: "muted",
            Processed: "info",
            Reviewed: "warning",
            Approved: "success",
            Rejected: "danger",
            Disbursed: "success"
        };

        let grid = null;
        let lookups = null;
        let lookupsPromise = null;
        let appliedFilters = null;

        function loadLookups() {
            if (lookups) { return Promise.resolve(lookups); }
            if (!lookupsPromise) {
                lookupsPromise = new Promise(function (resolve) {
                    ajax({ url: config.lookupsUrl, method: "GET" })
                        .done(function (data) { lookups = data || {}; resolve(lookups); })
                        .fail(function () {
                            lookupsPromise = null;
                            toast("error", "Failed to load payroll options.");
                            resolve(null);
                        });
                });
            }
            return lookupsPromise;
        }

        function optionItems(list) {
            return (list || []).map(function (x) { return { id: x.id, name: x.name + (x.code ? " (" + x.code + ")" : "") }; });
        }

        function yearItems() {
            return ((lookups && lookups.years) || []).map(function (y) { return { id: String(y), name: String(y) }; });
        }

        function monthItems() {
            return ((lookups && lookups.months) || []).map(function (m) {
                return { id: String(m), name: monthNames[m - 1] || String(m) };
            });
        }

        function monthLabel(month) {
            return monthNames[(Number(month) || 0) - 1] || String(month || "");
        }

        function fillFilterSelects() {
            if (!lookups) { return; }
            App.fillSelect($("#payrollSummaryFilterYear"), yearItems(), "All years");
            App.fillSelect($("#payrollSummaryFilterMonth"), monthItems(), "All months");
            App.fillSelect($("#payrollSummaryFilterBranch"), optionItems(lookups.branches), "All companies");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); }
        }

        function filterParams() {
            const params = {};
            const year = $("#payrollSummaryFilterYear").val();
            const month = $("#payrollSummaryFilterMonth").val();
            const branchId = $("#payrollSummaryFilterBranch").val();
            const status = $("#payrollSummaryFilterStatus").val();
            if (year) { params.payYear = year; }
            if (month) { params.payMonth = month; }
            if (branchId) { params.branchId = branchId; }
            if (status) { params.status = status; }
            return params;
        }

        function money(p) { return App.formatAmount(p.value); }

        if (window.App && App.report) {
            App.report.register({
                key: config.reportKey || "HRM.PayrollSummary",
                title: "Payroll Summary & History",
                filters: function () { return appliedFilters || filterParams(); }
            });
        }

        $("#payrollSummaryFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) { grid.refresh(); }
        });

        $("#payrollSummaryReset").on("click", function () {
            setSelectValue("#payrollSummaryFilterYear", "");
            setSelectValue("#payrollSummaryFilterMonth", "");
            setSelectValue("#payrollSummaryFilterBranch", "");
            setSelectValue("#payrollSummaryFilterStatus", "");
            if (grid) { grid.refresh(); }
        });

        grid = window.initGrid("PayrollSummaryGrid", {
            title: "Payroll Summary & History",
            showExport: false,
            rowData: function () {
                appliedFilters = filterParams();
                return ajax({ url: config.listUrl, method: "GET", data: appliedFilters })
                    .fail(function () { toast("error", "Failed to load payroll summary."); });
            },
            columnDefs: [
                {
                    field: "runNo", headerName: "Run", flex: 1.3, minWidth: 160,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        return "<strong>" + App.escapeHtml(params.data.runNo) + "</strong>" +
                            '<div class="muted">' + App.escapeHtml(params.data.title || "") + "</div>";
                    }
                },
                {
                    headerName: "Pay period", flex: 0.85, minWidth: 110,
                    valueGetter: function (p) { return p.data ? monthLabel(p.data.payMonth) + " " + p.data.payYear : ""; }
                },
                { field: "payDate", headerName: "Pay date", flex: 0.75, minWidth: 100, valueFormatter: function (p) { return App.formatDate(p.value); } },
                { field: "branchName", headerName: "Company", flex: 0.85, minWidth: 115, valueFormatter: function (p) { return p.value || "All companies"; } },
                { field: "employeeCount", headerName: "Employees", flex: 0.55, minWidth: 80 },
                { field: "grossTotal", headerName: "Gross", flex: 0.75, minWidth: 100, valueFormatter: money },
                { field: "deductionTotal", headerName: "Deductions", flex: 0.75, minWidth: 100, valueFormatter: money },
                { field: "netTotal", headerName: "Net", flex: 0.8, minWidth: 105, valueFormatter: money },
                { field: "employerCost", headerName: "Employer cost", flex: 0.8, minWidth: 110, valueFormatter: money },
                {
                    field: "status", headerName: "Status", flex: 1.05, minWidth: 130,
                    cellRenderer: function (p) {
                        if (!p.data) { return ""; }
                        const row = p.data;
                        const trail = [];
                        if (row.processedAt) { trail.push("Processed " + App.formatDate(row.processedAt)); }
                        if (row.reviewedAt) { trail.push("Reviewed " + App.formatDate(row.reviewedAt)); }
                        if (row.approvedAt) { trail.push("Approved " + App.formatDate(row.approvedAt)); }
                        if (row.disbursedAt) { trail.push("Disbursed " + App.formatDate(row.disbursedAt)); }
                        const payment = row.paymentMethod
                            ? [row.paymentMethod, row.paymentReference].filter(Boolean).join(" - ")
                            : "";
                        return App.toneBadge(row.status || "-", statusTones[row.status] || "muted") +
                            (trail.length ? '<div class="muted">' + App.escapeHtml(trail.join(" | ")) + "</div>" : "") +
                            (payment ? '<div class="muted">' + App.escapeHtml(payment) + "</div>" : "");
                    }
                }
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
            if (grid) { grid.refresh(); }
        });
    });
})(window.jQuery);
