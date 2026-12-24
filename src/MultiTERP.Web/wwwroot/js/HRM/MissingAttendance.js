/* =========================================================
 * HRM Missing Attendance
 * Find employees without attendance records or with missing punches.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("MissingAttendance.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("MissingAttendanceGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const ajax = App.ajax;

        let grid = null;
        let lookups = null;
        let lookupsPromise = null;
        let selectedMissing = null;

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

        function fillLookupSelects() {
            if (!lookups) {
                return;
            }

            const employeeItems = (lookups.employees || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
            App.fillSelect($("#missingAttendanceEmployee"), employeeItems, "All employees");
        }

        function filterParams() {
            const params = {};
            const date = $("#missingAttendanceDate").val();
            const employeeId = $("#missingAttendanceEmployee").val();
            const missingType = $("#missingAttendanceType").val();

            if (date) {
                params.date = date;
            }
            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (missingType) {
                params.missingType = missingType;
            }

            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load missing attendance.");
                });
        }

        const missingLabels = {
            NoRecord: "No record",
            MissingCheckIn: "Missing check-in",
            MissingCheckOut: "Missing check-out"
        };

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

        function missingLabel(value) {
            return missingLabels[value] || value || "-";
        }

        function missingTone(value) {
            if (value === "NoRecord") {
                return "danger";
            }
            return "warning";
        }

        function statusLabel(value) {
            return statusLabels[value] || value || "-";
        }

        function statusBadge(value) {
            return App.toneBadge(statusLabel(value), statusTones[value] || "muted");
        }

        function formatClock(value) {
            return value ? App.formatTime(value) : "—";
        }

        function openAddModal(data) {
            if (!data || !canCreate) {
                return;
            }
            if (data.hasRecord) {
                toast("warning", "An attendance record already exists for this employee and date.");
                return;
            }

            selectedMissing = data;
            App.clearFormErrors("#missingAttendanceForm");
            $("#missingAttendanceSummary").html(
                "Add attendance for <strong>" + App.escapeHtml(data.employeeName || "employee") + "</strong>" +
                (data.employeeNo ? " (" + App.escapeHtml(data.employeeNo) + ")" : "") +
                " on <strong>" + App.escapeHtml(App.formatDate(data.attendanceDate)) + "</strong>."
            );
            $("#missingAttendanceCheckIn").val("");
            $("#missingAttendanceCheckOut").val("");
            setSelectValue("#missingAttendanceStatus", "Present");
            $("#missingAttendanceRemarks").val("");
            App.openModal($("#missingAttendanceModal"));
        }

        $("#missingAttendanceFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#missingAttendanceReset").on("click", function () {
            setDateValue("#missingAttendanceDate", App.localTodayIso());
            setSelectValue("#missingAttendanceEmployee", "");
            setSelectValue("#missingAttendanceType", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#missingAttendanceForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#missingAttendanceForm");

            if (!selectedMissing) {
                toast("error", "Select a missing attendance row first.");
                return;
            }

            const payload = {
                EmployeeId: selectedMissing.employeeId,
                AttendanceDate: App.isoDate(selectedMissing.attendanceDate),
                CheckInTime: $("#missingAttendanceCheckIn").val() || null,
                CheckOutTime: $("#missingAttendanceCheckOut").val() || null,
                Status: $("#missingAttendanceStatus").val(),
                Source: "Manual",
                Remarks: $("#missingAttendanceRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#missingAttendanceSave").prop("disabled", true);
            $("#missingAttendanceSaveText").text("Saving...");

            ajax({ url: config.createUrl, method: "POST", data: payload })
                .done(function (response) {
                    App.closeModal($("#missingAttendanceModal"));
                    selectedMissing = null;
                    toast("success", response.message || "Attendance record created.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#missingAttendanceForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to add attendance.");
                    } else {
                        toast("error", "Unable to add the attendance record.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                    $("#missingAttendanceSaveText").text("Add attendance");
                });
        });

        grid = window.initGrid("MissingAttendanceGrid", {
            title: "Missing Attendance",
            exportFileName: "missing-attendance.csv",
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
                    field: "missingType",
                    headerName: "Missing",
                    flex: 1.2,
                    minWidth: 140,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return App.toneBadge(missingLabel(params.data.missingType), missingTone(params.data.missingType));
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
                        if (!canCreate || params.data.hasRecord) {
                            return '<span class="muted">-</span>';
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";

                        const button = document.createElement("button");
                        button.type = "button";
                        button.className = "icon-btn icon-btn-view";
                        button.title = "Add attendance for " + (params.data.employeeName || "employee");
                        button.setAttribute("aria-label", button.title);
                        button.innerHTML = icons.add;
                        button.addEventListener("click", function () {
                            openAddModal(params.data);
                        });
                        wrap.appendChild(button);
                        return wrap;
                    }
                }
            ]
        });

        if (!$("#missingAttendanceDate").val()) {
            setDateValue("#missingAttendanceDate", App.localTodayIso());
        }

        loadLookups().then(function () {
            fillLookupSelects();
        });
    });
})(window.jQuery);
