/* =========================================================
 * HRM Punch Machine Attendance
 * Preview punch machine days and automatically mark them
 * Present while skipping dates already marked Present.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("PunchMachineAttendance.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("punchMachineAttendancePage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const canProcess = config.canProcess === "true";
        const antiForgeryToken = App.token();
        const toast = App.toast;
        const ajax = App.ajax;

        let grid = null;
        let lookupsLoaded = false;
        let processing = false;

        const $processButton = $("#punchMachineAttendanceProcess");
        const $processText = $("#punchMachineAttendanceProcessText");

        function updateProcessState() {
            $processButton.prop("disabled", !(canProcess && lookupsLoaded && !processing));
        }

        function monthStartIso() {
            const now = new Date();
            return now.getFullYear() + "-" + App.pad2(now.getMonth() + 1) + "-01";
        }

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function applyDefaultDates() {
            setDateValue("#punchMachineAttendanceFromDate", monthStartIso());
            setDateValue("#punchMachineAttendanceToDate", App.localTodayIso());
        }

        function filterParams() {
            const params = {};
            const fromDate = $("#punchMachineAttendanceFromDate").val();
            const toDate = $("#punchMachineAttendanceToDate").val();
            const employeeId = $("#punchMachineAttendanceEmployee").val();
            const deviceId = $("#punchMachineAttendanceDevice").val();
            if (fromDate) {
                params.fromDate = fromDate;
            }
            if (toDate) {
                params.toDate = toDate;
            }
            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (deviceId) {
                params.deviceId = deviceId;
            }
            return params;
        }

        function formatDateTime(value) {
            return value ? App.formatDate(value) + " " + App.formatTime(value) : "-";
        }

        function statusLabel(value) {
            const labels = {
                Present: "Present",
                Absent: "Absent",
                Late: "Late",
                HalfDay: "Half day",
                Leave: "Leave",
                OutOfOffice: "Out of office",
                Holiday: "Holiday",
                WeeklyOff: "Weekly off",
                MissingCheckIn: "Missing check-in",
                MissingCheckOut: "Missing check-out"
            };
            return labels[value] || value;
        }

        function statusBadge(value) {
            if (!value) {
                return '<span class="muted">-</span>';
            }
            const tones = {
                Present: "success",
                Absent: "danger",
                Late: "warning",
                HalfDay: "info",
                Leave: "info",
                OutOfOffice: "info",
                Holiday: "info",
                WeeklyOff: "muted",
                MissingCheckIn: "warning",
                MissingCheckOut: "warning"
            };
            return App.toneBadge(statusLabel(value), tones[value] || "muted");
        }

        function actionBadge(value) {
            const text = value || "-";
            let tone = "muted";
            if (text.indexOf("Insert") === 0) {
                tone = "success";
            } else if (text.indexOf("Update") === 0) {
                tone = "warning";
            } else if (text.indexOf("Skip") === 0) {
                tone = "info";
            }
            return App.toneBadge(text, tone);
        }

        function fillLookupSelects(lookups) {
            const employeeItems = ((lookups && lookups.employees) || []).map(function (employee) {
                return { id: employee.id, name: employee.employeeNo + " - " + employee.name };
            });
            const deviceItems = ((lookups && lookups.devices) || []).map(function (device) {
                return {
                    id: device.id,
                    name: device.code ? device.name + " (" + device.code + ")" : device.name
                };
            });
            App.fillSelect($("#punchMachineAttendanceEmployee"), employeeItems, "All employees");
            App.fillSelect($("#punchMachineAttendanceDevice"), deviceItems, "All devices");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2("#punchMachineAttendanceEmployee");
                window.syncSelect2("#punchMachineAttendanceDevice");
            }
        }

        function loadPreview() {
            return new Promise(function (resolve) {
                ajax({ url: config.previewUrl, method: "GET", data: filterParams() })
                    .done(function (data) {
                        resolve(Array.isArray(data) ? data : []);
                    })
                    .fail(function () {
                        toast("error", "Failed to load punch machine data.");
                        resolve([]);
                    });
            });
        }

        function setStat(id, value) {
            const element = document.getElementById(id);
            if (element) {
                element.textContent = Number(value) || 0;
            }
        }

        function showResult(response) {
            const data = (response && response.data) || {};
            const card = document.getElementById("punchMachineAttendanceResultCard");
            const $alert = $("#punchMachineAttendanceResult");
            const ok = Boolean(response && response.success !== false);
            const skipped = Number(data.recordsSkipped) || 0;
            const failed = Number(data.logsFailed) || 0;

            if (card) {
                card.hidden = false;
            }

            const alertClass = !ok
                ? "alert-error"
                : (skipped > 0 || failed > 0 ? "alert-warning" : "alert-success");
            $alert
                .removeClass("alert-success alert-warning alert-error")
                .addClass(alertClass)
                .prop("hidden", false)
                .text(
                    (response && response.message) ||
                    data.message ||
                    (ok ? "Punch machine attendance processed." : "Processing failed.")
                );

            setStat("punchMachineAttendanceLogsProcessed", data.logsProcessed);
            setStat("punchMachineAttendanceLogsFailed", data.logsFailed);
            setStat("punchMachineAttendanceLogsSkipped", data.logsSkipped);
            setStat("punchMachineAttendancePunchesFound", data.punchesFound);
            setStat("punchMachineAttendanceCreated", data.recordsCreated);
            setStat("punchMachineAttendanceUpdated", data.recordsUpdated);
            setStat("punchMachineAttendanceRecordsSkipped", data.recordsSkipped);
        }

        applyDefaultDates();

        grid = window.initGrid("PunchMachineAttendanceGrid", {
            title: "Punch Machine Attendance Preview",
            exportFileName: "punch-machine-attendance.csv",
            rowData: loadPreview,
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.7,
                    minWidth: 210,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const details = [params.data.employeeNo, params.data.departmentName]
                            .filter(function (part) { return Boolean(part); })
                            .join(" - ");
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (details ? '<div class="muted">' + App.escapeHtml(details) + "</div>" : "");
                    }
                },
                {
                    field: "attendanceDate",
                    headerName: "Date",
                    flex: 1,
                    minWidth: 125,
                    valueFormatter: function (params) {
                        return App.formatDate(params.value);
                    }
                },
                {
                    field: "firstPunch",
                    headerName: "First Punch",
                    flex: 1.2,
                    minWidth: 165,
                    valueFormatter: function (params) {
                        return formatDateTime(params.value);
                    }
                },
                {
                    field: "lastPunch",
                    headerName: "Last Punch",
                    flex: 1.2,
                    minWidth: 165,
                    valueFormatter: function (params) {
                        return formatDateTime(params.value);
                    }
                },
                {
                    field: "punchCount",
                    headerName: "Punches",
                    flex: 0.7,
                    minWidth: 95
                },
                {
                    field: "deviceName",
                    headerName: "Device",
                    flex: 1.2,
                    minWidth: 140,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "existingStatus",
                    headerName: "Existing Status",
                    flex: 1.1,
                    minWidth: 135,
                    cellRenderer: function (params) {
                        return params.data ? statusBadge(params.data.existingStatus) : "";
                    }
                },
                {
                    field: "action",
                    headerName: "Action",
                    flex: 1.3,
                    minWidth: 170,
                    cellRenderer: function (params) {
                        return params.data ? actionBadge(params.data.action) : "";
                    }
                }
            ]
        });

        $("#punchMachineAttendanceFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#punchMachineAttendanceReset").on("click", function () {
            applyDefaultDates();
            setSelectValue("#punchMachineAttendanceEmployee", "");
            setSelectValue("#punchMachineAttendanceDevice", "");
            $("#punchMachineAttendanceProcessLogs").prop("checked", true);
            if (grid) {
                grid.refresh();
            }
        });

        $("#punchMachineAttendanceProcess").on("click", function () {
            if (!canProcess || processing) {
                return;
            }

            if (!window.confirm(
                "Mark attendance as Present from punch machine data? Existing Present records will be skipped."
            )) {
                return;
            }

            const payload = {
                FromDate: $("#punchMachineAttendanceFromDate").val(),
                ToDate: $("#punchMachineAttendanceToDate").val(),
                EmployeeId: $("#punchMachineAttendanceEmployee").val() || null,
                DeviceId: $("#punchMachineAttendanceDevice").val() || null,
                ProcessPendingLogs: $("#punchMachineAttendanceProcessLogs").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            processing = true;
            updateProcessState();
            $processText.text("Processing...");

            ajax({ url: config.processUrl, method: "POST", data: payload })
                .done(function (response) {
                    showResult(response);
                    const data = (response && response.data) || {};
                    const skipped = Number(data.recordsSkipped) || 0;
                    const failed = Number(data.logsFailed) || 0;
                    toast(
                        skipped > 0 || failed > 0 ? "warning" : "success",
                        (response && response.message) || data.message || "Attendance processed."
                    );
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    const response = xhr.responseJSON;
                    if (response) {
                        showResult(response);
                    }
                    if (xhr.status === 400 && response) {
                        toast("error", response.message || "Please check the selected dates.");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to process punch machine attendance.");
                    } else {
                        toast("error", "Unable to process punch machine attendance.");
                    }
                })
                .always(function () {
                    processing = false;
                    $processText.text("Mark Present attendance");
                    updateProcessState();
                });
        });

        updateProcessState();

        ajax({ url: config.lookupsUrl, method: "GET" })
            .done(function (data) {
                lookupsLoaded = true;
                fillLookupSelects(data || {});
                updateProcessState();
            })
            .fail(function () {
                lookupsLoaded = false;
                toast("error", "Failed to load attendance options.");
                updateProcessState();
            });
    });
})(window.jQuery);
