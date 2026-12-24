/* =========================================================
 * HRM Previous Leave Records
 * Leave applications from previous leave years and archives.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeavePreviousRecords.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeavePreviousRecordsGrid");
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

        function previousYearItems() {
            const currentYear = new Date().getFullYear();
            return ((lookups && lookups.years) || [])
                .filter(function (y) { return Number(y) < currentYear; })
                .map(function (y) {
                    return { id: String(y), name: String(y) };
                });
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leavePreviousRecordsYear"), previousYearItems(), "All previous years");
            App.fillSelect($("#leavePreviousRecordsEmployee"), employeeItems(), "All employees");
            App.fillSelect($("#leavePreviousRecordsType"), optionItems(lookups.leaveTypes), "All leave types");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function filterParams() {
            const params = {};
            const leaveYear = $("#leavePreviousRecordsYear").val();
            const status = $("#leavePreviousRecordsStatus").val();
            const employeeId = $("#leavePreviousRecordsEmployee").val();
            const leaveTypeId = $("#leavePreviousRecordsType").val();
            const fromDate = $("#leavePreviousRecordsFromDate").val();
            const toDate = $("#leavePreviousRecordsToDate").val();
            if (leaveYear) {
                params.leaveYear = leaveYear;
            }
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
                    toast("error", "Failed to load previous leave records.");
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

        $("#leavePreviousRecordsFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leavePreviousRecordsReset").on("click", function () {
            setSelectValue("#leavePreviousRecordsYear", "");
            setSelectValue("#leavePreviousRecordsStatus", "");
            setSelectValue("#leavePreviousRecordsEmployee", "");
            setSelectValue("#leavePreviousRecordsType", "");
            $("#leavePreviousRecordsFromDate").val("").trigger("input").trigger("change");
            $("#leavePreviousRecordsToDate").val("").trigger("input").trigger("change");
            if (grid) {
                grid.refresh();
            }
        });

        grid = window.initGrid("LeavePreviousRecordsGrid", {
            title: "Previous Leave Records",
            exportFileName: "previous-leave-records.csv",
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
                {
                    colId: "leaveYear",
                    headerName: "Leave year",
                    flex: 0.5,
                    minWidth: 75,
                    valueGetter: function (params) {
                        return params.data && params.data.fromDate
                            ? App.isoDate(params.data.fromDate).slice(0, 4)
                            : "";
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
