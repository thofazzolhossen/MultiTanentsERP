/* =========================================================
 * HRM Approved / Rejected / Cancelled Leave History
 * Closed leave applications with status summary totals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveHistoryStatus.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveHistoryStatusGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const $filterForm = $("#leaveHistoryStatusFilterForm");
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

        function baseParams() {
            return window.GlobalFilter.getQuery($filterForm);
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                .fail(function () {
                    toast("error", "Failed to load closed leave records.");
                });
        }

        function setSummaryText(selector, value) {
            $(selector).text(App.formatQty(value));
        }

        function loadSummary() {
            return ajax({ url: config.summaryUrl, method: "GET", data: baseParams(), traditional: true })
                .done(function (data) {
                    const summary = data || {};
                    setSummaryText("#leaveHistoryStatusApprovedCount", summary.approvedCount);
                    setSummaryText("#leaveHistoryStatusApprovedDays", summary.approvedDays);
                    setSummaryText("#leaveHistoryStatusRejectedCount", summary.rejectedCount);
                    setSummaryText("#leaveHistoryStatusRejectedDays", summary.rejectedDays);
                    setSummaryText("#leaveHistoryStatusCancelledCount", summary.cancelledCount);
                    setSummaryText("#leaveHistoryStatusCancelledDays", summary.cancelledDays);
                })
                .fail(function () {
                    toast("error", "Failed to load status summary.");
                });
        }

        function refreshAll() {
            if (grid) {
                grid.refresh();
            }
            loadSummary();
        }

        const statusTones = {
            Approved: "success",
            Rejected: "danger",
            Cancelled: "muted"
        };

        function sessionLabel(value) {
            if (value === "FirstHalf") {
                return "First half";
            }
            if (value === "SecondHalf") {
                return "Second half";
            }
            return "";
        }

        $("#leaveHistoryStatusFilterForm").on("submit", function (event) {
            event.preventDefault();
            refreshAll();
        });

        $filterForm.on("globalfilter:reset", function () {
            refreshAll();
        });

        grid = window.initGrid("LeaveHistoryStatusGrid", {
            title: "Approved / Rejected / Cancelled",
            exportFileName: "closed-leave-history.csv",
            rowData: loadData,
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.5,
                    minWidth: 180,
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
                { field: "leaveTypeName", headerName: "Leave type", flex: 0.9, minWidth: 120 },
                {
                    field: "fromDate",
                    headerName: "From",
                    flex: 0.75,
                    minWidth: 105,
                    valueFormatter: function (params) { return App.formatDate(params.value); }
                },
                {
                    field: "toDate",
                    headerName: "To",
                    flex: 0.75,
                    minWidth: 105,
                    valueFormatter: function (params) { return App.formatDate(params.value); }
                },
                {
                    field: "totalDays",
                    headerName: "Days",
                    flex: 0.55,
                    minWidth: 85,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const days = App.formatQty(params.data.totalDays) + " day(s)";
                        const session = params.data.isHalfDay && params.data.halfDaySession
                            ? " (" + sessionLabel(params.data.halfDaySession) + ")"
                            : "";
                        return App.escapeHtml(days + session);
                    }
                },
                {
                    field: "reason",
                    headerName: "Reason",
                    flex: 1.3,
                    minWidth: 145,
                    valueFormatter: function (params) { return params.value || "-"; }
                },
                {
                    field: "status",
                    headerName: "Status",
                    flex: 0.85,
                    minWidth: 105,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const badge = App.toneBadge(params.data.status || "-", statusTones[params.data.status] || "muted");
                        const remarks = params.data.approverRemarks
                            ? '<div class="muted">' + App.escapeHtml(params.data.approverRemarks) + "</div>"
                            : "";
                        return badge + remarks;
                    }
                },
                {
                    field: "approvedAt",
                    headerName: "Decided",
                    flex: 0.95,
                    minWidth: 125,
                    valueFormatter: function (params) {
                        if (!params.value) {
                            return "-";
                        }
                        return App.formatDate(params.value) + " " + App.formatTime(params.value);
                    }
                },
                {
                    field: "creationTime",
                    headerName: "Applied",
                    flex: 0.95,
                    minWidth: 125,
                    valueFormatter: function (params) {
                        return params.value ? App.formatDate(params.value) + " " + App.formatTime(params.value) : "-";
                    }
                }
            ]
        });

        refreshAll();

        window.GlobalFilter.loadLookups($filterForm);
    });
})(window.jQuery);