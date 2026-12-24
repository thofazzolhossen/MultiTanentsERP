/* =========================================================
 * HRM Company / Department-wise Leave Balance
 * Balance summaries filtered and grouped by company and department.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveCompanyDepartmentBalance.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveCompanyDepartmentBalanceGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const toast = App.toast;
        const ajax = App.ajax;

        let grid = null;
        let lookups = null;
        let lookupsPromise = null;

        function loadLookups() {
            if (lookups) {
                return Promise.resolve(lookups);
            }
            if (!lookupsPromise) {
                lookupsPromise = new Promise(function (resolve) {
                    ajax({ url: config.lookupsUrl, method: "GET" })
                        .done(function (data) {
                            lookups = data || {};
                            resolve(lookups);
                        })
                        .fail(function () {
                            lookupsPromise = null;
                            toast("error", "Failed to load leave options.");
                            resolve(null);
                        });
                });
            }
            return lookupsPromise;
        }

        function optionItems(list) {
            return (list || []).map(function (item) {
                return { id: item.id, name: item.name + (item.code ? " (" + item.code + ")" : "") };
            });
        }

        function yearItems() {
            return ((lookups && lookups.years) || []).map(function (y) {
                return { id: String(y), name: String(y) };
            });
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            const currentYear = String(new Date().getFullYear());
            App.fillSelect($("#leaveCompanyDepartmentBalanceYear"), yearItems(), "");
            $("#leaveCompanyDepartmentBalanceYear").val(currentYear);
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2("#leaveCompanyDepartmentBalanceYear");
            }
            App.fillSelect($("#leaveCompanyDepartmentBalanceBranch"), optionItems(lookups.branches), "All companies");
            App.fillSelect($("#leaveCompanyDepartmentBalanceDepartment"), optionItems(lookups.departments), "All departments");
            App.fillSelect($("#leaveCompanyDepartmentBalanceType"), optionItems(lookups.leaveTypes), "All leave types");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function filterParams() {
            const params = {};
            const year = $("#leaveCompanyDepartmentBalanceYear").val();
            const branchId = $("#leaveCompanyDepartmentBalanceBranch").val();
            const departmentId = $("#leaveCompanyDepartmentBalanceDepartment").val();
            const leaveTypeId = $("#leaveCompanyDepartmentBalanceType").val();
            if (year && year !== String(new Date().getFullYear())) {
                params.leaveYear = year;
            }
            if (branchId) {
                params.branchId = branchId;
            }
            if (departmentId) {
                params.departmentId = departmentId;
            }
            if (leaveTypeId) {
                params.leaveTypeId = leaveTypeId;
            }
            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load company and department balances.");
                });
        }

        $("#leaveCompanyDepartmentBalanceFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveCompanyDepartmentBalanceReset").on("click", function () {
            setSelectValue("#leaveCompanyDepartmentBalanceYear", String(new Date().getFullYear()));
            setSelectValue("#leaveCompanyDepartmentBalanceBranch", "");
            setSelectValue("#leaveCompanyDepartmentBalanceDepartment", "");
            setSelectValue("#leaveCompanyDepartmentBalanceType", "");
            if (grid) {
                grid.refresh();
            }
        });

        grid = window.initGrid("LeaveCompanyDepartmentBalanceGrid", {
            title: "Company / Department-wise Leave Balance",
            exportFileName: "company-department-leave-balances.csv",
            rowData: loadData,
            columnDefs: [
                {
                    field: "companyName",
                    headerName: "Company / branch",
                    flex: 1.2,
                    minWidth: 150,
                    cellRenderer: function (params) {
                        return params.data ? "<strong>" + App.escapeHtml(params.data.companyName) + "</strong>" : "";
                    }
                },
                {
                    field: "departmentName",
                    headerName: "Department",
                    flex: 1.1,
                    minWidth: 140,
                    valueFormatter: function (params) { return params.value || "Unassigned"; }
                },
                {
                    field: "employeeCount",
                    headerName: "Employees",
                    flex: 0.65,
                    minWidth: 90,
                    valueFormatter: function (params) { return App.formatQty(params.value); }
                },
                {
                    field: "leaveTypeCount",
                    headerName: "Leave types",
                    flex: 0.65,
                    minWidth: 90,
                    valueFormatter: function (params) { return App.formatQty(params.value); }
                },
                {
                    field: "allocatedDays",
                    headerName: "Allocated",
                    flex: 0.7,
                    minWidth: 95,
                    valueFormatter: function (params) { return App.formatQty(params.value); }
                },
                {
                    field: "availedDays",
                    headerName: "Availed",
                    flex: 0.65,
                    minWidth: 90,
                    valueFormatter: function (params) { return App.formatQty(params.value); }
                },
                {
                    field: "adjustmentDays",
                    headerName: "Adjustment",
                    flex: 0.7,
                    minWidth: 95,
                    valueFormatter: function (params) {
                        const days = Number(params.value) || 0;
                        return (days > 0 ? "+" : "") + App.formatQty(days);
                    }
                },
                {
                    field: "remainingDays",
                    headerName: "Remaining",
                    flex: 0.75,
                    minWidth: 105,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const remaining = Number(params.data.remainingDays) || 0;
                        const tone = remaining > 0 ? "success" : (remaining < 0 ? "danger" : "muted");
                        return App.toneBadge(App.formatQty(remaining) + " day(s)", tone);
                    }
                }
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
            if (grid) {
                grid.refresh();
            }
        });
    });
})(window.jQuery);
