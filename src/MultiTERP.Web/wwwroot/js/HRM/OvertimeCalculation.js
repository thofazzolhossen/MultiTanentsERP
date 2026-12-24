/* =========================================================
 * HRM Overtime Calculation
 * Calculate payable overtime from recorded entries.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("OvertimeCalculation.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("OvertimeCalculationGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canUpdate = config.canUpdate === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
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
            App.fillSelect($("#overtimeCalculationEmployee"), items, "All employees");
        }

        function filterParams() {
            const params = {};
            const fromDate = $("#overtimeCalculationFromDate").val();
            const toDate = $("#overtimeCalculationToDate").val();
            const employeeId = $("#overtimeCalculationEmployee").val();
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
                    toast("error", "Failed to load overtime entries for calculation.");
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

        function formatHours(value) {
            const number = Number(value) || 0;
            return number.toFixed(2) + " h";
        }

        function formatDateTime(value) {
            if (!value) {
                return "-";
            }
            return App.formatDate(value) + " " + App.formatTime(value);
        }

        function runCalculation() {
            const fromDate = $("#overtimeCalculationFromDate").val();
            const toDate = $("#overtimeCalculationToDate").val();
            if (!fromDate || !toDate) {
                toast("warning", "Select both the from and to dates before calculating overtime.");
                return;
            }

            const payload = {
                FromDate: fromDate,
                ToDate: toDate,
                __RequestVerificationToken: antiForgeryToken
            };
            const employeeId = $("#overtimeCalculationEmployee").val();
            if (employeeId) {
                payload.EmployeeId = employeeId;
            }

            const $button = $("#overtimeCalculationRun").prop("disabled", true);
            ajax({ url: config.calculateUrl, method: "POST", data: payload })
                .done(function (response) {
                    toast("success", response.message || "Overtime calculated.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        toast("warning", xhr.responseJSON.message || "Please check the calculation filters.");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to calculate overtime.");
                    } else {
                        toast("error", "Unable to calculate overtime.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        }

        $("#overtimeCalculationFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#overtimeCalculationReset").on("click", function () {
            setDateValue("#overtimeCalculationFromDate", monthStartIso());
            setDateValue("#overtimeCalculationToDate", App.localTodayIso());
            setSelectValue("#overtimeCalculationEmployee", "");
            if (grid) {
                grid.refresh();
            }
        });

        const buttons = [];
        if (canUpdate) {
            buttons.push({
                html: icons.check + "<span>Calculate payable</span>",
                className: "cg-btn cg-btn-primary",
                title: "Calculate payable overtime for the selected filters",
                id: "overtimeCalculationRun",
                onClick: runCalculation
            });
        }

        grid = window.initGrid("OvertimeCalculationGrid", {
            title: "Overtime Calculation",
            exportFileName: "overtime-calculation.csv",
            rowData: loadData,
            buttons: buttons,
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
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (params.data.employeeNo
                                ? '<div class="muted">' + App.escapeHtml(params.data.employeeNo) + "</div>"
                                : "");
                    }
                },
                {
                    field: "overtimeDate",
                    headerName: "Date",
                    flex: 0.85,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return App.formatDate(params.value);
                    }
                },
                {
                    field: "overtimeType",
                    headerName: "Type",
                    flex: 0.75,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "minutes",
                    headerName: "Recorded",
                    flex: 0.8,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return formatDuration(params.value);
                    }
                },
                {
                    field: "policyName",
                    headerName: "Policy",
                    flex: 1.2,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return params.value || "No matching policy";
                    }
                },
                {
                    field: "isCalculated",
                    headerName: "Payable",
                    flex: 1,
                    minWidth: 125,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        if (!params.data.isCalculated) {
                            return App.toneBadge("Not calculated", "warning");
                        }
                        return App.toneBadge(formatDuration(params.data.payableMinutes), "success");
                    }
                },
                {
                    field: "payableHours",
                    headerName: "Payable hours",
                    flex: 0.85,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return params.data && params.data.isCalculated ? formatHours(params.value) : "-";
                    }
                },
                {
                    field: "rateMultiplier",
                    headerName: "Multiplier",
                    flex: 0.75,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return params.data && params.data.isCalculated
                            ? "x" + Number(params.value || 1).toFixed(2)
                            : "-";
                    }
                },
                {
                    field: "calculatedAt",
                    headerName: "Calculated at",
                    flex: 1.1,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return formatDateTime(params.value);
                    }
                }
            ]
        });

        setDateValue("#overtimeCalculationFromDate", monthStartIso());
        setDateValue("#overtimeCalculationToDate", App.localTodayIso());

        loadLookups().then(function () {
            fillFilterSelects();
        });
    });
})(window.jQuery);
