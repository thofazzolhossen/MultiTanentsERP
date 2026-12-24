/* =========================================================
 * HRM Employee-wise Leave History
 * Complete leave application history with employee filters.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveEmployeeHistory.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveEmployeeHistoryGrid");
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

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveEmployeeHistoryEmployee"), employeeItems(), "All employees");
            App.fillSelect($("#leaveEmployeeHistoryType"), optionItems(lookups.leaveTypes), "All leave types");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function filterParams() {
            const params = {};
            const status = $("#leaveEmployeeHistoryStatus").val();
            const employeeId = $("#leaveEmployeeHistoryEmployee").val();
            const leaveTypeId = $("#leaveEmployeeHistoryType").val();
            const fromDate = $("#leaveEmployeeHistoryFromDate").val();
            const toDate = $("#leaveEmployeeHistoryToDate").val();
            if (status) {
                params.status = status;
            }
            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (leaveTypeId) {
                params.leaveTypeId = leaveTypeId;
            }
            if (fromDate) {
                params.fromDate = fromDate;
            }
            if (toDate) {
                params.toDate = toDate;
            }
            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load employee leave history.");
                });
        }

        const statusTones = {
            Pending: "warning",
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

        $("#leaveEmployeeHistoryFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveEmployeeHistoryReset").on("click", function () {
            setSelectValue("#leaveEmployeeHistoryStatus", "");
            setSelectValue("#leaveEmployeeHistoryEmployee", "");
            setSelectValue("#leaveEmployeeHistoryType", "");
            $("#leaveEmployeeHistoryFromDate").val("").trigger("input").trigger("change");
            $("#leaveEmployeeHistoryToDate").val("").trigger("input").trigger("change");
            if (grid) {
                grid.refresh();
            }
        });

        grid = window.initGrid("LeaveEmployeeHistoryGrid", {
            title: "Employee-wise Leave History",
            exportFileName: "employee-leave-history.csv",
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
                    field: "currentApprovalLevel",
                    headerName: "Approval",
                    flex: 0.65,
                    minWidth: 90,
                    valueFormatter: function (params) {
                        if (!params.data) {
                            return "-";
                        }
                        return String(Number(params.data.currentApprovalLevel) || 0) + " / " +
                            String(Number(params.data.requiredApprovalLevels) || 1);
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

        loadLookups().then(function () {
            fillFilterSelects();
        });
    });
})(window.jQuery);
