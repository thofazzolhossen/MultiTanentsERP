/* =========================================================
 * HRM Overtime Summary
 * Employee-wise overtime summary for a date range.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("OvertimeSummary.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("OvertimeSummaryGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const toast = App.toast;
        const ajax = App.ajax;

        let grid = null;
        let lookups = null;
        let lookupsPromise = null;

        function monthStartIso() {
            const now = new Date();
            return now.getFullYear() + "-" + App.pad2(now.getMonth() + 1) + "-01";
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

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
                            toast("error", "Failed to load attendance options.");
                            resolve(null);
                        });
                });
            }

            return lookupsPromise;
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            const items = (lookups.employees || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
            App.fillSelect($("#overtimeSummaryEmployee"), items, "All employees");
        }

        function filterParams() {
            const params = {};
            const fromDate = $("#overtimeSummaryFromDate").val();
            const toDate = $("#overtimeSummaryToDate").val();
            const employeeId = $("#overtimeSummaryEmployee").val();
            if (fromDate) {
                params.fromDate = fromDate;
            }
            if (toDate) {
                params.toDate = toDate;
            }
            if (employeeId) {
                params.employeeId = employeeId;
            }
            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load overtime summary.");
                });
        }

        function formatDuration(value) {
            const total = Number(value) || 0;
            if (total <= 0) {
                return "-";
            }
            const hours = Math.floor(total / 60);
            const minutes = total % 60;
            if (hours > 0) {
                return hours + "h" + (minutes > 0 ? " " + minutes + "m" : "");
            }
            return minutes + "m";
        }

        function signedDuration(value) {
            const total = Number(value) || 0;
            if (total === 0) {
                return "0m";
            }
            return (total > 0 ? "+" : "-") + formatDuration(Math.abs(total));
        }

        function formatHours(value) {
            const number = Number(value) || 0;
            return number.toFixed(2) + " h";
        }

        $("#overtimeSummaryFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#overtimeSummaryReset").on("click", function () {
            setDateValue("#overtimeSummaryFromDate", monthStartIso());
            setDateValue("#overtimeSummaryToDate", App.localTodayIso());
            setSelectValue("#overtimeSummaryEmployee", "");
            if (grid) {
                grid.refresh();
            }
        });

        grid = window.initGrid("OvertimeSummaryGrid", {
            title: "Overtime Summary",
            exportFileName: "overtime-summary.csv",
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
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (params.data.employeeNo
                                ? '<div class="muted">' + App.escapeHtml(params.data.employeeNo) +
                                  (params.data.departmentName ? " - " + App.escapeHtml(params.data.departmentName) : "") +
                                  "</div>"
                                : "");
                    }
                },
                {
                    field: "entryCount",
                    headerName: "Entries",
                    flex: 0.65,
                    minWidth: 85,
                    valueFormatter: function (params) {
                        return String(Number(params.value) || 0);
                    }
                },
                {
                    field: "totalMinutes",
                    headerName: "Recorded",
                    flex: 0.85,
                    minWidth: 105,
                    valueFormatter: function (params) {
                        return formatDuration(params.value);
                    }
                },
                {
                    field: "totalAdjustmentMinutes",
                    headerName: "Adjustments",
                    flex: 0.9,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return signedDuration(params.value);
                    }
                },
                {
                    field: "totalPayableMinutes",
                    headerName: "Payable",
                    flex: 0.85,
                    minWidth: 105,
                    valueFormatter: function (params) {
                        return formatDuration(params.value);
                    }
                },
                {
                    field: "totalPayableHours",
                    headerName: "Payable hours",
                    flex: 0.9,
                    minWidth: 115,
                    valueFormatter: function (params) {
                        return formatHours(params.value);
                    }
                },
                {
                    field: "uncalculatedCount",
                    headerName: "Uncalculated",
                    flex: 0.9,
                    minWidth: 120,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const count = Number(params.data.uncalculatedCount) || 0;
                        return count > 0
                            ? App.toneBadge(count + " pending", "warning")
                            : App.toneBadge("Calculated", "success");
                    }
                },
                {
                    field: "lastOvertimeDate",
                    headerName: "Last overtime",
                    flex: 0.9,
                    minWidth: 120,
                    valueFormatter: function (params) {
                        return params.value ? App.formatDate(params.value) : "-";
                    }
                }
            ]
        });

        setDateValue("#overtimeSummaryFromDate", monthStartIso());
        setDateValue("#overtimeSummaryToDate", App.localTodayIso());

        loadLookups().then(function () {
            fillFilterSelects();
        });
    });
})(window.jQuery);
