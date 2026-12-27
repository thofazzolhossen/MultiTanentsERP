/* =========================================================
 * HRM Daily Attendance
 * Read-only daily attendance register with filters and AG Grid.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("DailyAttendance.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("dailyAttendancePage");
        const gridElement = document.getElementById("DailyAttendanceGrid");
        if (!page || !gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const formSelector = "#dailyAttendanceFilterForm";
        const $filterForm = $(formSelector);
        const toast = App.toast;
        const ajax = App.ajax;

        let grid = null;

        function loadData() {
            const params = window.GlobalFilter.getQuery($filterForm);
            return ajax({ url: config.listUrl, method: "GET", data: params, traditional: true })
                .fail(function () {
                    toast("error", "Failed to load daily attendance.");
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

        function formatMinutes(value) {
            const total = Number(value) || 0;
            if (total <= 0) {
                return "—";
            }

            const hours = Math.floor(total / 60);
            const minutes = total % 60;
            if (hours > 0) {
                return hours + "h" + (minutes > 0 ? " " + minutes + "m" : "");
            }
            return minutes + "m";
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

        function formatTimeOfDay(value) {
            if (!value) {
                return "—";
            }

            const parts = String(value).split(":");
            if (parts.length < 2) {
                return String(value);
            }

            let hour = parseInt(parts[0], 10);
            if (isNaN(hour)) {
                return String(value);
            }

            const minute = String(parts[1]).padStart(2, "0").slice(0, 2);
            const suffix = hour >= 12 ? "PM" : "AM";
            hour = hour % 12 || 12;
            return hour + ":" + minute + " " + suffix;
        }

        function formatShiftWindow(startTime, endTime) {
            if (!startTime || !endTime) {
                return "";
            }

            return formatTimeSpan(startTime) + " – " + formatTimeSpan(endTime);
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

        window.GlobalFilter.resolveDefaultDate($filterForm).then(function (defaultDate) {
            window.GlobalFilter.setDefaultDates($filterForm, defaultDate);

            grid = window.initGrid("DailyAttendanceGrid", {
                title: "Daily Attendance",
            exportFileName: "daily-attendance.csv",
            rowData: loadData,
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.8,
                    minWidth: 210,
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
                    field: "officeInTime",
                    headerName: "Office In Time",
                    flex: 0.9,
                    minWidth: 125,
                    valueFormatter: function (params) {
                        return formatTimeOfDay(params.value);
                    }
                },
                {
                    field: "officeOutTime",
                    headerName: "Office Out Time",
                    flex: 0.9,
                    minWidth: 125,
                    valueFormatter: function (params) {
                        return formatTimeOfDay(params.value);
                    }
                },
                {
                    field: "graceMinutes",
                    headerName: "Grace Time",
                    flex: 0.8,
                    minWidth: 105,
                    valueFormatter: function (params) {
                        return (Number(params.value) || 0) + " min";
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
                    field: "workMinutes",
                    headerName: "Worked",
                    flex: 0.8,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return formatMinutes(params.value);
                    }
                },
                {
                    colId: "flags",
                    headerName: "Flags",
                    flex: 1.1,
                    minWidth: 130,
                    filter: false,
                    sortable: false,
                    valueGetter: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const flags = [];
                        if (params.data.isLate) {
                            flags.push("Late");
                        }
                        if (params.data.isEarlyOut) {
                            flags.push("Early out");
                        }
                        if (params.data.isCorrected) {
                            flags.push("Corrected");
                        }
                        return flags.join(" ");
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const badges = [];
                        if (params.data.isLate) {
                            badges.push(App.toneBadge("Late", "warning"));
                        }
                        if (params.data.isEarlyOut) {
                            badges.push(App.toneBadge("Early out", "warning"));
                        }
                        if (params.data.isCorrected) {
                            badges.push(App.toneBadge("Corrected", "info"));
                        }
                        return badges.length > 0 ? badges.join(" ") : '<span class="muted">-</span>';
                    }
                },
                {
                    field: "source",
                    headerName: "Source",
                    flex: 0.9,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return sourceLabel(params.value);
                    }
                },
                {
                    field: "remarks",
                    headerName: "Remarks",
                    flex: 1.6,
                    minWidth: 160,
                    valueFormatter: function (params) {
                        return params.value || "—";
                    }
                }
            ]
        });

            $filterForm.on("submit", function (event) {
                event.preventDefault();
                if (grid) {
                    grid.refresh();
                }
            });

            $filterForm.on("globalfilter:reset", function () {
                if (grid) {
                    grid.refresh();
                }
            });

            window.GlobalFilter.loadLookups($filterForm);
        });
    });
})(window.jQuery);
