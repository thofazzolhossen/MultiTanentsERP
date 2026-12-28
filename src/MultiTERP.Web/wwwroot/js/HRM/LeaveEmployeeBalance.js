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
        const $filterForm = $("#leaveEmployeeBalanceFilterForm");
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

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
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

        $filterForm.on("globalfilter:reset", function () {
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

        window.GlobalFilter.loadLookups($filterForm);
    });
})(window.jQuery);