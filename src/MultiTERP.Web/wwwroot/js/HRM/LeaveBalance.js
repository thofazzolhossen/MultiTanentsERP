/* =========================================================
 * HRM Leave Balance
 * Employee-wise allocated, availed and remaining balances.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveBalance.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveBalanceGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const $filterForm = $("#leaveBalanceFilterForm");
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
                    toast("error", "Failed to load leave balances.");
                });
        }

        $("#leaveBalanceFilterForm").on("submit", function (event) {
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

        grid = window.initGrid("LeaveBalanceGrid", {
            title: "Leave Balance",
            exportFileName: "leave-balances.csv",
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
                { field: "leaveTypeName", headerName: "Leave type", flex: 1, minWidth: 125 },
                { field: "leaveYear", headerName: "Year", flex: 0.4, minWidth: 65 },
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
                    flex: 0.7,
                    minWidth: 90,
                    valueFormatter: function (params) { return App.formatQty(params.value); }
                },
                {
                    field: "adjustmentDays",
                    headerName: "Adjustment",
                    flex: 0.65,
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
                    minWidth: 100,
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