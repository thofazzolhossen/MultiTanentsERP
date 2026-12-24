/* =========================================================
 * HRM Attendance Correction
 * Review attendance records and correct timings/status with a reason.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("AttendanceCorrection.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("AttendanceCorrectionGrid");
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

        function monthStartIso() {
            const now = new Date();
            return now.getFullYear() + "-" + App.pad2(now.getMonth() + 1) + "-01";
        }

        function applyDefaultDates() {
            setDateValue("#attendanceCorrectionFromDate", monthStartIso());
            setDateValue("#attendanceCorrectionToDate", App.localTodayIso());
        }

        applyDefaultDates();

        function fillLookupSelects() {
            if (!lookups) {
                return;
            }

            const employeeItems = (lookups.employees || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
            App.fillSelect($("#attendanceCorrectionFilterEmployee"), employeeItems, "All employees");
        }

        function filterParams() {
            const params = {};
            const fromDate = $("#attendanceCorrectionFromDate").val();
            const toDate = $("#attendanceCorrectionToDate").val();
            const employeeId = $("#attendanceCorrectionFilterEmployee").val();
            const status = $("#attendanceCorrectionFilterStatus").val();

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

        function formatClock(value) {
            return value ? App.formatTime(value) : "—";
        }

        function openCorrectionModal(data) {
            if (!data) {
                return;
            }

            App.clearFormErrors("#attendanceCorrectionForm");
            $("#attendanceCorrectionModalTitle").text("Correct attendance");
            $("#attendanceCorrectionId").val(data.id);
            $("#attendanceCorrectionSummary").html(
                "Correcting <strong>" + App.escapeHtml(data.employeeName || "employee") + "</strong>" +
                (data.employeeNo ? " (" + App.escapeHtml(data.employeeNo) + ")" : "") +
                " for <strong>" + App.escapeHtml(App.formatDate(data.attendanceDate)) + "</strong>."
            );
            setDateTimeValue("#attendanceCorrectionCheckIn", data.checkInTime);
            setDateTimeValue("#attendanceCorrectionCheckOut", data.checkOutTime);
            setSelectValue("#attendanceCorrectionStatus", data.status || "Present");
            $("#attendanceCorrectionReason").val("");
            $("#attendanceCorrectionRemarks").val(data.remarks || "");
            App.openModal($("#attendanceCorrectionModal"));
        }

        $("#attendanceCorrectionFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#attendanceCorrectionReset").on("click", function () {
            applyDefaultDates();
            setSelectValue("#attendanceCorrectionFilterEmployee", "");
            setSelectValue("#attendanceCorrectionFilterStatus", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#attendanceCorrectionForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#attendanceCorrectionForm");

            const id = $("#attendanceCorrectionId").val();
            if (!id) {
                return;
            }

            const payload = {
                CheckInTime: $("#attendanceCorrectionCheckIn").val() || null,
                CheckOutTime: $("#attendanceCorrectionCheckOut").val() || null,
                Status: $("#attendanceCorrectionStatus").val(),
                CorrectionReason: $("#attendanceCorrectionReason").val(),
                Remarks: $("#attendanceCorrectionRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#attendanceCorrectionSave").prop("disabled", true);
            $("#attendanceCorrectionSaveText").text("Saving...");

            ajax({
                url: config.correctUrl + "?id=" + encodeURIComponent(id),
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#attendanceCorrectionModal"));
                    toast("success", response.message || "Attendance record corrected.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#attendanceCorrectionForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to correct attendance records.");
                    } else {
                        toast("error", "Unable to correct the attendance record.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                    $("#attendanceCorrectionSaveText").text("Save correction");
                });
        });

        grid = window.initGrid("AttendanceCorrectionGrid", {
            title: "Attendance Correction",
            exportFileName: "attendance-correction.csv",
            rowData: loadData,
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
                    field: "remarks",
                    headerName: "Remarks / correction",
                    flex: 1.7,
                    minWidth: 170,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const parts = [];
                        if (params.data.remarks) {
                            parts.push(App.escapeHtml(params.data.remarks));
                        }
                        if (params.data.isCorrected) {
                            const reason = params.data.correctionReason
                                ? "Corrected: " + params.data.correctionReason
                                : "Corrected";
                            parts.push('<span class="muted">' + App.escapeHtml(reason) + "</span>");
                        }
                        return parts.length > 0 ? parts.join('<br />') : '<span class="muted">—</span>';
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.7,
                    minWidth: 100,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        if (!canUpdate) {
                            return '<span class="muted">-</span>';
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";

                        const button = document.createElement("button");
                        button.type = "button";
                        button.className = "icon-btn icon-btn-edit";
                        button.title = "Correct attendance for " + (params.data.employeeName || "employee");
                        button.setAttribute("aria-label", button.title);
                        button.innerHTML = icons.edit;
                        button.addEventListener("click", function () {
                            openCorrectionModal(params.data);
                        });
                        wrap.appendChild(button);
                        return wrap;
                    }
                }
            ]
        });

        loadLookups().then(function () {
            fillLookupSelects();
        });
    });
})(window.jQuery);
