/* =========================================================
 * HRM Salary Sheet (report)
 * Grid-only salary lines report with earnings, deductions,
 * attendance inputs and net pay. No export/download.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("SalarySheetGrid");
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

        function employeeItems() {
            return ((lookups && lookups.employees) || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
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
            const now = new Date();
            App.fillSelect($("#salarySheetFilterYear"), yearItems(), "");
            $("#salarySheetFilterYear").val(String(now.getFullYear()));
            App.fillSelect($("#salarySheetFilterMonth"), monthItems(), "");
            $("#salarySheetFilterMonth").val(String(now.getMonth() + 1));
            App.fillSelect($("#salarySheetFilterBranch"), optionItems(lookups.branches), "All companies");
            App.fillSelect($("#salarySheetFilterEmployee"), employeeItems(), "All employees");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2("#salarySheetFilterYear");
                window.syncSelect2("#salarySheetFilterMonth");
            }
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); }
        }

        function filterParams() {
            const params = {};
            const year = $("#salarySheetFilterYear").val();
            const month = $("#salarySheetFilterMonth").val();
            const branchId = $("#salarySheetFilterBranch").val();
            const employeeId = $("#salarySheetFilterEmployee").val();
            const status = $("#salarySheetFilterStatus").val();
            if (year) { params.payYear = year; }
            if (month) { params.payMonth = month; }
            if (branchId) { params.branchId = branchId; }
            if (employeeId) { params.employeeId = employeeId; }
            if (status) { params.status = status; }
            return params;
        }

        function money(p) { return App.formatAmount(p.value); }
        function qty(p) { return App.formatQty(p.value); }

        if (window.App && App.report) {
            App.report.register({
                key: config.reportKey || "HRM.SalarySheet",
                title: "Salary Sheet",
                filters: function () { return appliedFilters || filterParams(); }
            });
        }

        $("#salarySheetFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) { grid.refresh(); }
        });

        $("#salarySheetReset").on("click", function () {
            const now = new Date();
            setSelectValue("#salarySheetFilterYear", String(now.getFullYear()));
            setSelectValue("#salarySheetFilterMonth", String(now.getMonth() + 1));
            setSelectValue("#salarySheetFilterBranch", "");
            setSelectValue("#salarySheetFilterEmployee", "");
            setSelectValue("#salarySheetFilterStatus", "");
            if (grid) { grid.refresh(); }
        });

        grid = window.initGrid("SalarySheetGrid", {
            title: "Salary Sheet",
            showExport: false,
            rowData: function () {
                appliedFilters = filterParams();
                return ajax({ url: config.listUrl, method: "GET", data: appliedFilters })
                    .fail(function () { toast("error", "Failed to load salary sheet."); });
            },
            columnDefs: [
                {
                    field: "employeeName", headerName: "Employee", flex: 1.5, minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        const meta = [params.data.employeeNo, params.data.departmentName, params.data.branchName, params.data.designationName]
                            .filter(Boolean).join(" - ");
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (meta ? '<div class="muted">' + App.escapeHtml(meta) + "</div>" : "");
                    }
                },
                {
                    field: "runNo", headerName: "Run", flex: 1, minWidth: 140,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        return "<strong>" + App.escapeHtml(params.data.runNo) + "</strong>" +
                            '<div class="muted">' + App.escapeHtml(params.data.title || "") + "</div>";
                    }
                },
                {
                    headerName: "Pay period", flex: 0.8, minWidth: 105,
                    valueGetter: function (p) { return p.data ? monthLabel(p.data.payMonth) + " " + p.data.payYear : ""; }
                },
                {
                    field: "runStatus", headerName: "Status", flex: 0.75, minWidth: 95,
                    cellRenderer: function (p) {
                        return p.data ? App.toneBadge(p.data.runStatus || "-", statusTones[p.data.runStatus] || "muted") : "";
                    }
                },
                { field: "basicSalary", headerName: "Basic", flex: 0.75, minWidth: 100, valueFormatter: money },
                { field: "totalEarnings", headerName: "Earnings", flex: 0.8, minWidth: 105, valueFormatter: money },
                { field: "totalDeductions", headerName: "Deductions", flex: 0.8, minWidth: 105, valueFormatter: money },
                {
                    field: "netPay", headerName: "Net pay", flex: 0.85, minWidth: 110,
                    cellRenderer: function (p) {
                        return p.data ? "<strong>" + App.escapeHtml(App.formatAmount(p.data.netPay)) + "</strong>" : "";
                    }
                },
                { field: "workingDays", headerName: "Working", flex: 0.55, minWidth: 75, valueFormatter: qty },
                { field: "presentDays", headerName: "Present", flex: 0.55, minWidth: 75, valueFormatter: qty },
                { field: "absentDays", headerName: "Absent", flex: 0.55, minWidth: 75, valueFormatter: qty },
                { field: "overtimeHours", headerName: "OT hours", flex: 0.55, minWidth: 80, valueFormatter: qty },
                { field: "overtimeAmount", headerName: "OT amount", flex: 0.75, minWidth: 100, valueFormatter: money },
                { field: "bonusAmount", headerName: "Bonus", flex: 0.7, minWidth: 95, valueFormatter: money },
                { field: "lopAmount", headerName: "Loss of pay", flex: 0.75, minWidth: 100, valueFormatter: money },
                { field: "otherDeductionAmount", headerName: "Other ded.", flex: 0.75, minWidth: 100, valueFormatter: money },
                { field: "taxAmount", headerName: "Tax", flex: 0.7, minWidth: 95, valueFormatter: money },
                { field: "providentFundAmount", headerName: "PF employee", flex: 0.75, minWidth: 105, valueFormatter: money },
                { field: "employerPfAmount", headerName: "PF employer", flex: 0.75, minWidth: 105, valueFormatter: money },
                {
                    field: "isVerified", headerName: "Verified", flex: 0.55, minWidth: 85,
                    cellRenderer: function (p) {
                        return p.data ? App.labelBadge(p.data.isVerified ? "Yes" : "No", { Yes: "success", No: "muted" }) : "";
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
