/* =========================================================
 * HRM Employee Payslip (report)
 * Component-level payslip report (earnings and deductions)
 * with net pay and verification flag. Grid-only, no export.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("EmployeePayslipGrid");
        if (!gridElement) { return; }

        const config = gridElement.dataset;
        const toast = App.toast;
        const ajax = App.ajax;
        const monthNames = ["January", "February", "March", "April", "May", "June",
            "July", "August", "September", "October", "November", "December"];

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
            App.fillSelect($("#employeePayslipFilterYear"), yearItems(), "");
            $("#employeePayslipFilterYear").val(String(now.getFullYear()));
            App.fillSelect($("#employeePayslipFilterMonth"), monthItems(), "");
            $("#employeePayslipFilterMonth").val(String(now.getMonth() + 1));
            App.fillSelect($("#employeePayslipFilterBranch"), optionItems(lookups.branches), "All companies");
            App.fillSelect($("#employeePayslipFilterEmployee"), employeeItems(), "All employees");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2("#employeePayslipFilterYear");
                window.syncSelect2("#employeePayslipFilterMonth");
            }
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); }
        }

        function filterParams() {
            const params = {};
            const year = $("#employeePayslipFilterYear").val();
            const month = $("#employeePayslipFilterMonth").val();
            const branchId = $("#employeePayslipFilterBranch").val();
            const employeeId = $("#employeePayslipFilterEmployee").val();
            if (year) { params.payYear = year; }
            if (month) { params.payMonth = month; }
            if (branchId) { params.branchId = branchId; }
            if (employeeId) { params.employeeId = employeeId; }
            return params;
        }

        function money(p) { return App.formatAmount(p.value); }

        if (window.App && App.report) {
            App.report.register({
                key: config.reportKey || "HRM.EmployeePayslip",
                title: "Employee Payslip",
                filters: function () { return appliedFilters || filterParams(); }
            });
        }

        $("#employeePayslipFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) { grid.refresh(); }
        });

        $("#employeePayslipReset").on("click", function () {
            const now = new Date();
            setSelectValue("#employeePayslipFilterYear", String(now.getFullYear()));
            setSelectValue("#employeePayslipFilterMonth", String(now.getMonth() + 1));
            setSelectValue("#employeePayslipFilterBranch", "");
            setSelectValue("#employeePayslipFilterEmployee", "");
            if (grid) { grid.refresh(); }
        });

        grid = window.initGrid("EmployeePayslipGrid", {
            title: "Employee Payslip",
            showExport: false,
            rowData: function () {
                appliedFilters = filterParams();
                return ajax({ url: config.listUrl, method: "GET", data: appliedFilters })
                    .fail(function () { toast("error", "Failed to load payslip rows."); });
            },
            columnDefs: [
                {
                    field: "employeeName", headerName: "Employee", flex: 1.4, minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        const meta = [params.data.employeeNo, params.data.departmentName, params.data.branchName]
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
                    field: "componentType", headerName: "Type", flex: 0.65, minWidth: 90,
                    cellRenderer: function (p) {
                        return p.data ? App.labelBadge(p.data.componentType, {
                            Earning: "success", Deduction: "warning"
                        }) : "";
                    }
                },
                { field: "componentName", headerName: "Component", flex: 1.1, minWidth: 140 },
                { field: "amount", headerName: "Amount", flex: 0.8, minWidth: 100, valueFormatter: money },
                { field: "totalEarnings", headerName: "Total earnings", flex: 0.85, minWidth: 115, valueFormatter: money },
                { field: "totalDeductions", headerName: "Total deductions", flex: 0.9, minWidth: 120, valueFormatter: money },
                {
                    field: "netPay", headerName: "Net pay", flex: 0.85, minWidth: 110,
                    cellRenderer: function (p) {
                        return p.data ? "<strong>" + App.escapeHtml(App.formatAmount(p.data.netPay)) + "</strong>" : "";
                    }
                },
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
