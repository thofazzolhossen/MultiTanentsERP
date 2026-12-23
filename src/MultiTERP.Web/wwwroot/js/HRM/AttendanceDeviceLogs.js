/* =========================================================
 * HRM Attendance Device Logs
 * Capture raw biometric device logs and process them into attendance.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("AttendanceDeviceLogs.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("AttendanceDeviceLogsGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;

        let grid = null;
        let pendingDelete = null;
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
                            toast("error", "Failed to load attendance options.");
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

        function deviceItems() {
            return ((lookups && lookups.devices) || []).map(function (x) {
                return {
                    id: x.id,
                    name: x.code ? x.name + " (" + x.code + ")" : x.name
                };
            });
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

        function setDateTimeValue(selector, value) {
            $(selector).val(value ? String(value).slice(0, 16) : "");
        }

        function nowLocalInput() {
            const now = new Date();
            return App.localTodayIso() + "T" + App.pad2(now.getHours()) + ":" + App.pad2(now.getMinutes());
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#attendanceDeviceLogsFilterDevice"), deviceItems(), "All devices");
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#attendanceDeviceLogDevice"), deviceItems(), "No device");
            App.fillSelect($("#attendanceDeviceLogEmployee"), employeeItems(), "Match by employee number");
            App.fillSelect($("#attendanceDeviceLogProcessDevice"), deviceItems(), "All devices");
        }

        function filterParams() {
            const params = {};
            const deviceId = $("#attendanceDeviceLogsFilterDevice").val();
            const status = $("#attendanceDeviceLogsFilterStatus").val();
            const fromDate = $("#attendanceDeviceLogsFromDate").val();
            const toDate = $("#attendanceDeviceLogsToDate").val();

            if (deviceId) {
                params.deviceId = deviceId;
            }
            if (status) {
                params.status = status;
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
                    toast("error", "Failed to load device logs.");
                });
        }

        const punchLabels = {
            CheckIn: "Check in",
            CheckOut: "Check out"
        };

        const punchTones = {
            CheckIn: "success",
            CheckOut: "info"
        };

        const processStatusLabels = {
            Pending: "Pending",
            Processed: "Processed",
            Failed: "Failed",
            Skipped: "Skipped"
        };

        const processStatusTones = {
            Pending: "warning",
            Processed: "success",
            Failed: "danger",
            Skipped: "muted"
        };

        function punchLabel(value) {
            return punchLabels[value] || value || "-";
        }

        function processStatusLabel(value) {
            return processStatusLabels[value] || value || "Pending";
        }

        function processStatusBadge(value) {
            return App.toneBadge(
                processStatusLabel(value),
                processStatusTones[value] || "muted"
            );
        }

        function formatPunch(value) {
            return value ? App.formatDate(value) + " " + App.formatTime(value) : "—";
        }

        function resetCreateForm() {
            const form = document.getElementById("attendanceDeviceLogForm");
            form.reset();
            fillModalSelects();
            setSelectValue("#attendanceDeviceLogDevice", "");
            setSelectValue("#attendanceDeviceLogEmployee", "");
            $("#attendanceDeviceLogEmployeeNo").val("");
            $("#attendanceDeviceLogBiometricId").val("");
            setDateTimeValue("#attendanceDeviceLogPunchTime", nowLocalInput());
            setSelectValue("#attendanceDeviceLogPunchType", "CheckIn");
            $("#attendanceDeviceLogRawData").val("");
            $("#attendanceDeviceLogRemarks").val("");
            App.clearFormErrors("#attendanceDeviceLogForm", "#attendanceDeviceLogFormError");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetCreateForm();
                App.openModal($("#attendanceDeviceLogModal"));
            });
        }

        function openProcessModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                const form = document.getElementById("attendanceDeviceLogProcessForm");
                form.reset();
                fillModalSelects();
                setSelectValue("#attendanceDeviceLogProcessDevice", "");
                setDateValue("#attendanceDeviceLogProcessFromDate", "");
                setDateValue("#attendanceDeviceLogProcessToDate", "");
                App.clearFormErrors(
                    "#attendanceDeviceLogProcessForm",
                    "#attendanceDeviceLogProcessError"
                );
                App.openModal($("#attendanceDeviceLogProcessModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }

            pendingDelete = data;
            const who = data.employeeName || data.employeeNo || "unmatched employee";
            const when = formatPunch(data.punchTime);
            $("#deleteAttendanceDeviceLogName").text(who + " on " + when);
            $("#deleteAttendanceDeviceLogError").prop("hidden", true).text("");
            App.openModal($("#deleteAttendanceDeviceLogModal"));
        }

        $("#attendanceDeviceLogsFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#attendanceDeviceLogsReset").on("click", function () {
            setSelectValue("#attendanceDeviceLogsFilterDevice", "");
            setSelectValue("#attendanceDeviceLogsFilterStatus", "");
            setDateValue("#attendanceDeviceLogsFromDate", "");
            setDateValue("#attendanceDeviceLogsToDate", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#attendanceDeviceLogForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#attendanceDeviceLogForm", "#attendanceDeviceLogFormError");

            const payload = {
                DeviceId: $("#attendanceDeviceLogDevice").val() || null,
                EmployeeId: $("#attendanceDeviceLogEmployee").val() || null,
                EmployeeNo: $("#attendanceDeviceLogEmployeeNo").val() || null,
                BiometricId: $("#attendanceDeviceLogBiometricId").val() || null,
                PunchTime: $("#attendanceDeviceLogPunchTime").val(),
                PunchType: $("#attendanceDeviceLogPunchType").val(),
                RawData: $("#attendanceDeviceLogRawData").val() || null,
                Remarks: $("#attendanceDeviceLogRemarks").val() || null,
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#attendanceDeviceLogSave").prop("disabled", true);
            $("#attendanceDeviceLogSaveText").text("Saving...");

            ajax({ url: config.createUrl, method: "POST", data: payload })
                .done(function (response) {
                    App.closeModal($("#attendanceDeviceLogModal"));
                    toast("success", response.message || "Device log captured.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(
                            xhr.responseJSON,
                            "#attendanceDeviceLogForm",
                            "#attendanceDeviceLogFormError"
                        );
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save device logs.");
                    } else {
                        toast("error", "Unable to save the device log.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                    $("#attendanceDeviceLogSaveText").text("Save log");
                });
        });

        $("#attendanceDeviceLogProcessForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(
                "#attendanceDeviceLogProcessForm",
                "#attendanceDeviceLogProcessError"
            );

            const payload = {
                DeviceId: $("#attendanceDeviceLogProcessDevice").val() || null,
                FromDate: $("#attendanceDeviceLogProcessFromDate").val() || null,
                ToDate: $("#attendanceDeviceLogProcessToDate").val() || null,
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#attendanceDeviceLogProcessSave").prop("disabled", true);
            $("#attendanceDeviceLogProcessSaveText").text("Processing...");

            ajax({ url: config.processUrl, method: "POST", data: payload })
                .done(function (response) {
                    const data = (response && response.data) || {};
                    const message = (response && response.message) || data.message || "Device logs processed.";
                    const total = Number(data.totalLogs) || 0;

                    App.closeModal($("#attendanceDeviceLogProcessModal"));

                    if (total === 0) {
                        toast("info", message);
                    } else {
                        const failed = Number(data.failed) || 0;
                        toast(
                            failed > 0 ? "warning" : "success",
                            message +
                            " Processed " + (Number(data.processed) || 0) +
                            ", failed " + failed +
                            ", skipped " + (Number(data.skipped) || 0) + "."
                        );
                    }

                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(
                            xhr.responseJSON,
                            "#attendanceDeviceLogProcessForm",
                            "#attendanceDeviceLogProcessError"
                        );
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to process device logs.");
                    } else {
                        toast("error", "Unable to process the device logs.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                    $("#attendanceDeviceLogProcessSaveText").text("Process logs");
                });
        });

        $("#confirmDeleteAttendanceDeviceLog").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteAttendanceDeviceLogError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteAttendanceDeviceLogModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Device log deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteAttendanceDeviceLogError")
                            .text(xhr.responseJSON.message)
                            .prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete device logs.");
                    } else {
                        toast("error", "Unable to delete the device log.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New log</span>",
                className: "cg-btn cg-btn-primary",
                title: "Capture a raw device log",
                onClick: openCreateModal
            });
        }
        if (canUpdate) {
            buttons.push({
                html: '<i class="fa-solid fa-play" aria-hidden="true"></i><span>Process logs</span>',
                className: "cg-btn",
                title: "Process pending device logs into attendance",
                onClick: openProcessModal
            });
        }

        grid = window.initGrid("AttendanceDeviceLogsGrid", {
            title: "Attendance Device Logs",
            exportFileName: "attendance-device-logs.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "deviceName",
                    headerName: "Device",
                    flex: 1.1,
                    minWidth: 130,
                    valueFormatter: function (params) {
                        return params.value || "—";
                    }
                },
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.6,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const d = params.data;
                        if (d.employeeName) {
                            return "<strong>" + App.escapeHtml(d.employeeName) + "</strong>" +
                                (d.employeeNo
                                    ? '<div class="muted">' + App.escapeHtml(d.employeeNo) + "</div>"
                                    : "");
                        }
                        if (d.employeeNo) {
                            return "<strong>" + App.escapeHtml(d.employeeNo) + "</strong>" +
                                '<div class="muted">Unmatched employee number</div>';
                        }
                        return '<span class="muted">Unmatched</span>';
                    }
                },
                {
                    field: "biometricId",
                    headerName: "Biometric ID",
                    flex: 0.9,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return params.value || "—";
                    }
                },
                {
                    field: "punchTime",
                    headerName: "Punch time",
                    flex: 1.4,
                    minWidth: 170,
                    valueFormatter: function (params) {
                        return formatPunch(params.value);
                    }
                },
                {
                    field: "punchType",
                    headerName: "Type",
                    flex: 0.9,
                    minWidth: 105,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return App.toneBadge(
                            punchLabel(params.data.punchType),
                            punchTones[params.data.punchType] || "muted"
                        );
                    }
                },
                {
                    field: "processStatus",
                    headerName: "Process status",
                    flex: 1.4,
                    minWidth: 150,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const d = params.data;
                        const badge = processStatusBadge(
                            d.processStatus || (d.isProcessed ? "Processed" : "Pending")
                        );
                        let detail = "";
                        if (d.errorMessage) {
                            detail = '<div class="muted">' + App.escapeHtml(d.errorMessage) + "</div>";
                        } else if (d.processedAt) {
                            detail = '<div class="muted">' + App.escapeHtml(App.dateTime(d.processedAt)) + "</div>";
                        }
                        return badge + detail;
                    }
                },
                {
                    colId: "raw",
                    headerName: "Raw data / remarks",
                    flex: 1.8,
                    minWidth: 190,
                    filter: false,
                    sortable: false,
                    valueGetter: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return [params.data.rawData, params.data.remarks]
                            .filter(function (part) { return Boolean(part); })
                            .join(" ");
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const d = params.data;
                        const parts = [];
                        if (d.rawData) {
                            parts.push('<div class="muted">' + App.escapeHtml(d.rawData) + "</div>");
                        }
                        if (d.remarks) {
                            parts.push("<div>" + App.escapeHtml(d.remarks) + "</div>");
                        }
                        return parts.length > 0 ? parts.join("") : '<span class="muted">—</span>';
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.6,
                    minWidth: 90,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        if (!canDelete) {
                            return '<span class="muted">-</span>';
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";

                        const button = document.createElement("button");
                        button.type = "button";
                        button.className = "icon-btn icon-btn-delete";
                        button.title = "Delete device log for " +
                            (params.data.employeeName || params.data.employeeNo || "unmatched employee");
                        button.setAttribute("aria-label", button.title);
                        button.innerHTML = icons.trash;
                        button.addEventListener("click", function () {
                            openDeleteModal(params.data);
                        });
                        wrap.appendChild(button);
                        return wrap;
                    }
                }
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
            fillModalSelects();
        });
    });
})(window.jQuery);
