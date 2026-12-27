/* =========================================================
 * HRM Manual Attendance Entry
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("ManualAttendanceEntry.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("ManualAttendanceEntryGrid");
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
        let shiftPreviewRequestId = 0;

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

        function ensureSourceOption(value) {
            if (!value) {
                return;
            }

            const $select = $("#manualAttendanceEntrySource");
            const exists = $select.find("option").filter(function () {
                return this.value === value;
            }).length > 0;

            if (!exists) {
                $select.append(
                    $("<option>").val(value).text(sourceLabel(value)).attr("data-dynamic", "true")
                );
            }
        }

        function monthStartIso() {
            const now = new Date();
            return now.getFullYear() + "-" + App.pad2(now.getMonth() + 1) + "-01";
        }

        function applyDefaultDates() {
            setDateValue("#manualAttendanceEntryFromDate", monthStartIso());
            setDateValue("#manualAttendanceEntryToDate", App.localTodayIso());
        }

        applyDefaultDates();

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }

            const employeeItems = (lookups.employees || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
            App.fillSelect($("#manualAttendanceEntryFilterEmployee"), employeeItems, "All employees");
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }

            const employeeItems = (lookups.employees || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
            App.fillSelect($("#manualAttendanceEntryEmployee"), employeeItems, "Select employee");
        }

        function filterParams() {
            const params = {};
            const fromDate = $("#manualAttendanceEntryFromDate").val();
            const toDate = $("#manualAttendanceEntryToDate").val();
            const employeeId = $("#manualAttendanceEntryFilterEmployee").val();
            const status = $("#manualAttendanceEntryFilterStatus").val();

            if (fromDate) {
                params.fromDate = fromDate;
            }
            if (toDate) {
                params.toDate = toDate;
            }
            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (status) {
                params.status = status;
            }

            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load attendance records.");
                });
        }

        const statusLabels = {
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

        const statusTones = {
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

        function statusLabel(value) {
            return statusLabels[value] || value || "-";
        }

        function statusBadge(value) {
            return App.toneBadge(statusLabel(value), statusTones[value] || "muted");
        }

        function sourceLabel(value) {
            const labels = {
                Manual: "Manual",
                Biometric: "Biometric",
                Mobile: "Mobile",
                Import: "Import",
                Bulk: "Bulk",
                DeviceLog: "Device log",
                Regularization: "Regularization",
                Correction: "Correction"
            };
            return labels[value] || value || "—";
        }

        function formatClock(value) {
            return value ? App.formatTime(value) : "—";
        }

        function formatTimeSpan(value) {
            if (!value) {
                return "";
            }

            const parts = String(value).split(":");
            if (parts.length < 2) {
                return String(value);
            }

            return String(parts[0]).padStart(2, "0") + ":" + String(parts[1]).padStart(2, "0");
        }

        function formatShiftWindow(startTime, endTime) {
            if (!startTime || !endTime) {
                return "";
            }

            return formatTimeSpan(startTime) + " – " + formatTimeSpan(endTime);
        }

        function formatShiftPreview(data) {
            if (!data) {
                return "";
            }

            if (data.shiftName) {
                const details = [data.shiftCode, formatShiftWindow(data.shiftStartTime, data.shiftEndTime)]
                    .filter(function (part) { return Boolean(part); })
                    .join(" · ");
                return data.shiftName + (details ? " (" + details + ")" : "");
            }

            const label = data.timingSource === "OfficeTime"
                ? "Office time (no shift assigned)"
                : "Default office time (no shift assigned)";
            const window = data.shiftStart && data.shiftEnd
                ? " · " + App.formatTime(data.shiftStart) + " – " + App.formatTime(data.shiftEnd)
                : "";
            return label + window;
        }

        function refreshShiftPreview() {
            const employeeId = $("#manualAttendanceEntryEmployee").val();
            const date = $("#manualAttendanceEntryDate").val();
            const $preview = $("#manualAttendanceEntryShiftPreview");
            const requestId = ++shiftPreviewRequestId;

            if (!employeeId || !date) {
                $preview.val("").attr("placeholder", "Select employee and date");
                return;
            }

            $preview.val("Resolving...");
            ajax({
                url: config.resolveShiftUrl,
                method: "GET",
                data: { employeeId: employeeId, date: date }
            })
                .done(function (data) {
                    if (requestId !== shiftPreviewRequestId) {
                        return;
                    }

                    $preview.val(formatShiftPreview(data) || "No shift resolved");
                })
                .fail(function () {
                    if (requestId !== shiftPreviewRequestId) {
                        return;
                    }

                    $preview.val("Unable to resolve shift");
                });
        }

        function resetForm() {
            const form = document.getElementById("manualAttendanceEntryForm");
            form.reset();
            $("#manualAttendanceEntrySource option[data-dynamic='true']").remove();
            $("#manualAttendanceEntryId").val("");
            setSelectValue("#manualAttendanceEntryEmployee", "");
            setDateValue("#manualAttendanceEntryDate", App.localTodayIso());
            setDateTimeValue("#manualAttendanceEntryCheckIn", "");
            setDateTimeValue("#manualAttendanceEntryCheckOut", "");
            setSelectValue("#manualAttendanceEntryStatus", "Present");
            setSelectValue("#manualAttendanceEntrySource", "Manual");
            $("#manualAttendanceEntryRemarks").val("");
            $("#manualAttendanceEntryShiftPreview").val("").attr("placeholder", "Select employee and date");
            shiftPreviewRequestId++;
            App.clearFormErrors("#manualAttendanceEntryForm");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                setSelectValue("#manualAttendanceEntryEmployee", "");
                refreshShiftPreview();
                $("#manualAttendanceEntryModalTitle").text("New attendance record");
                $("#manualAttendanceEntrySaveText").text("Create record");
                App.openModal($("#manualAttendanceEntryModal"));
            });
        }

        function openEditModal(data) {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#manualAttendanceEntryModalTitle").text("Edit attendance record");
                $("#manualAttendanceEntrySaveText").text("Save changes");
                $("#manualAttendanceEntryId").val(data.id);
                setSelectValue("#manualAttendanceEntryEmployee", data.employeeId);
                setDateValue("#manualAttendanceEntryDate", App.isoDate(data.attendanceDate));
                setDateTimeValue("#manualAttendanceEntryCheckIn", data.checkInTime);
                setDateTimeValue("#manualAttendanceEntryCheckOut", data.checkOutTime);
                setSelectValue("#manualAttendanceEntryStatus", data.status || "Present");
                ensureSourceOption(data.source);
                setSelectValue("#manualAttendanceEntrySource", data.source || "Manual");
                $("#manualAttendanceEntryRemarks").val(data.remarks || "");
                refreshShiftPreview();
                App.openModal($("#manualAttendanceEntryModal"));
            });
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            const name = (data.employeeName || "this employee") +
                " on " + App.formatDate(data.attendanceDate);
            $("#deleteManualAttendanceEntryName").text(name);
            $("#deleteManualAttendanceEntryError").prop("hidden", true).text("");
            App.openModal($("#deleteManualAttendanceEntryModal"));
        }

        $("#manualAttendanceEntryEmployee").on("change", refreshShiftPreview);
        $("#manualAttendanceEntryDate").on("change input", refreshShiftPreview);

        $("#manualAttendanceEntryFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#manualAttendanceEntryReset").on("click", function () {
            applyDefaultDates();
            setSelectValue("#manualAttendanceEntryFilterEmployee", "");
            setSelectValue("#manualAttendanceEntryFilterStatus", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#manualAttendanceEntryForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#manualAttendanceEntryForm");

            const id = $("#manualAttendanceEntryId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#manualAttendanceEntryEmployee").val(),
                AttendanceDate: $("#manualAttendanceEntryDate").val(),
                CheckInTime: $("#manualAttendanceEntryCheckIn").val() || null,
                CheckOutTime: $("#manualAttendanceEntryCheckOut").val() || null,
                Status: $("#manualAttendanceEntryStatus").val(),
                Source: $("#manualAttendanceEntrySource").val(),
                Remarks: $("#manualAttendanceEntryRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#manualAttendanceEntrySave").prop("disabled", true);
            $("#manualAttendanceEntrySaveText").text("Saving...");
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#manualAttendanceEntryModal"));
                    toast("success", response.message || (isEdit ? "Attendance record updated." : "Attendance record created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#manualAttendanceEntryForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save attendance records.");
                    } else {
                        toast("error", "Unable to save the attendance record.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                    $("#manualAttendanceEntrySaveText").text(isEdit ? "Save changes" : "Create record");
                });
        });

        $("#confirmDeleteManualAttendanceEntry").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteManualAttendanceEntryError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteManualAttendanceEntryModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Attendance record deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteManualAttendanceEntryError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete attendance records.");
                    } else {
                        toast("error", "Unable to delete the attendance record.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New attendance</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a manual attendance record",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("ManualAttendanceEntryGrid", {
            title: "Manual Attendance Entry",
            exportFileName: "manual-attendance.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.7,
                    minWidth: 200,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const details = [params.data.employeeNo, params.data.departmentName]
                            .filter(function (part) { return Boolean(part); })
                            .join(" · ");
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
                    field: "shiftName",
                    headerName: "Shift",
                    flex: 1.3,
                    minWidth: 160,
                    valueFormatter: function (params) {
                        return params.value || "Office time";
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        if (!params.data.shiftName) {
                            return '<span class="muted">Office time</span>';
                        }
                        const details = [params.data.shiftCode, formatShiftWindow(params.data.shiftStartTime, params.data.shiftEndTime)]
                            .filter(function (part) { return Boolean(part); })
                            .join(" · ");
                        return "<strong>" + App.escapeHtml(params.data.shiftName) + "</strong>" +
                            (details ? '<div class="muted">' + App.escapeHtml(details) + "</div>" : "");
                    }
                },
                {
                    field: "checkInTime",
                    headerName: "Check In",
                    flex: 0.9,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return formatClock(params.value);
                    }
                },
                {
                    field: "checkOutTime",
                    headerName: "Check Out",
                    flex: 0.9,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return formatClock(params.value);
                    }
                },
                {
                    field: "status",
                    headerName: "Status",
                    flex: 1.1,
                    minWidth: 135,
                    cellRenderer: function (params) {
                        return params.data ? statusBadge(params.data.status) : "";
                    }
                },
                {
                    field: "source",
                    headerName: "Source",
                    flex: 0.9,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return sourceLabel(params.value);
                    }
                },
                {
                    field: "remarks",
                    headerName: "Remarks",
                    flex: 1.5,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return params.value || "—";
                    }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    nameGetter: function (row) {
                        return row.employeeName || "attendance record";
                    },
                    flex: 0.7,
                    minWidth: 110
                })
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
            fillModalSelects();
        });
    });
})(window.jQuery);
