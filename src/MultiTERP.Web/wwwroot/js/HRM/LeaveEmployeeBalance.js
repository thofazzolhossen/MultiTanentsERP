/* =========================================================
 * HRM Employee-wise Leave Balance
 * Aggregated leave balance per employee for a leave year.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveEmployeeBalance.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveEmployeeBalanceGrid");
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

        function employeeItems() {
            return ((lookups && lookups.employees) || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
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
            App.fillSelect($("#leaveEmployeeBalanceYear"), yearItems(), "");
            $("#leaveEmployeeBalanceYear").val(currentYear);
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2("#leaveEmployeeBalanceYear");
            }
            App.fillSelect($("#leaveEmployeeBalanceEmployee"), employeeItems(), "All employees");
            App.fillSelect($("#leaveEmployeeBalanceDepartment"), optionItems(lookups.departments), "All departments");
            App.fillSelect($("#leaveEmployeeBalanceBranch"), optionItems(lookups.branches), "All companies");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function filterParams() {
            const params = {};
            const year = $("#leaveEmployeeBalanceYear").val();
            const employeeId = $("#leaveEmployeeBalanceEmployee").val();
            const departmentId = $("#leaveEmployeeBalanceDepartment").val();
            const branchId = $("#leaveEmployeeBalanceBranch").val();
            if (year && year !== String(new Date().getFullYear())) {
                params.leaveYear = year;
            }
            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (departmentId) {
                params.departmentId = departmentId;
            }
            if (branchId) {
                params.branchId = branchId;
            }
            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load employee leave balances.");
                });
        }

        $("#leaveEmployeeBalanceFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveEmployeeBalanceReset").on("click", function () {
            setSelectValue("#leaveEmployeeBalanceYear", String(new Date().getFullYear()));
            setSelectValue("#leaveEmployeeBalanceEmployee", "");
            setSelectValue("#leaveEmployeeBalanceDepartment", "");
            setSelectValue("#leaveEmployeeBalanceBranch", "");
            if (grid) {
                grid.refresh();
            }
        });

        grid = window.initGrid("LeaveEmployeeBalanceGrid", {
            title: "Employee-wise Leave Balance",
            exportFileName: "employee-wise-leave-balances.csv",
            rowData: loadData,
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.6,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const meta = [params.data.employeeNo, params.data.departmentName, params.data.branchName]
                            .filter(function (x) { return Boolean(x); })
                            .join(" - ");
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (meta ? '<div class="muted">' + App.escapeHtml(meta) + "</div>" : "");
                    }
                },
                { field: "leaveYear", headerName: "Year", flex: 0.45, minWidth: 70 },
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
