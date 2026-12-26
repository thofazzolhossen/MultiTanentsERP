/* =========================================================
 * HRM Attendance Monitoring
 * Shared page script for the attendance monitoring pages:
 * dashboard, present/absent/late/early-out/missing-punch/
 * on-leave/out-of-office lists, live attendance and history.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("AttendanceMonitoring.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("attendanceMonitoringPage");
        if (!page) {
            return;
        }

        const mode = (page.dataset.mode || "").toLowerCase();
        const toast = App.toast;
        const ajax = App.ajax;
        const timing = initTimingSummary();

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
            MissingCheckOut: "Missing check-out",
            NotMarked: "Not marked"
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
            MissingCheckOut: "warning",
            NotMarked: "muted"
        };

        function statusLabel(value) {
            return statusLabels[value] || value || "-";
        }

        function statusBadge(value) {
            return App.toneBadge(statusLabel(value), statusTones[value] || "muted");
        }

        function formatDuration(value) {
            const total = Number(value) || 0;
            if (total <= 0) {
                return "0m";
            }
            const hours = Math.floor(total / 60);
            const minutes = total % 60;
            if (hours > 0) {
                return hours + "h" + (minutes > 0 ? " " + minutes + "m" : "");
            }
            return minutes + "m";
        }

        function formatWorked(value) {
            const total = Number(value) || 0;
            return total > 0 ? formatDuration(total) : "-";
        }

        function formatClock(value) {
            return value ? App.formatTime(value) : "-";
        }

        function formatTimingClock(value) {
            if (!value) {
                return "-";
            }
            return App.formatTime(value) || "-";
        }

        function formatGraceMinutes(value) {
            return Math.max(0, Number(value) || 0) + " min";
        }

        function initTimingSummary() {
            const container = document.getElementById("attendanceMonitoringTiming");
            if (!container) {
                return { load: function () { return Promise.resolve(null); } };
            }

            const timingUrl = container.dataset.timingUrl;
            if (!timingUrl) {
                return { load: function () { return Promise.resolve(null); } };
            }

            let requestSequence = 0;

            function setTimingValue(id, text) {
                const element = document.getElementById(id);
                if (element) {
                    element.textContent = text;
                }
            }

            function load(date, employeeId) {
                const sequence = ++requestSequence;
                const params = {};
                if (date) {
                    params.date = date;
                }
                if (employeeId) {
                    params.employeeId = employeeId;
                }

                return new Promise(function (resolve) {
                    ajax({ url: timingUrl, method: "GET", data: params })
                        .done(function (data) {
                            if (sequence !== requestSequence) {
                                resolve(data || null);
                                return;
                            }
                            data = data || {};
                            setTimingValue(
                                "attendanceTimingOfficeIn",
                                formatTimingClock(data.officeInTime)
                            );
                            setTimingValue(
                                "attendanceTimingOfficeOut",
                                formatTimingClock(data.officeOutTime)
                            );
                            setTimingValue(
                                "attendanceTimingGrace",
                                formatGraceMinutes(data.graceMinutes)
                            );
                            setTimingValue(
                                "attendanceTimingInWithGrace",
                                formatTimingClock(data.officeInTimeWithGrace)
                            );
                            resolve(data);
                        })
                        .fail(function () {
                            if (sequence === requestSequence) {
                                setTimingValue("attendanceTimingOfficeIn", "-");
                                setTimingValue("attendanceTimingOfficeOut", "-");
                                setTimingValue("attendanceTimingGrace", "-");
                                setTimingValue("attendanceTimingInWithGrace", "-");
                            }
                            resolve(null);
                        });
                });
            }

            return { load: load };
        }

        function formatDateTime(value) {
            return value ? App.formatDate(value) + " " + App.formatTime(value) : "-";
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
            return labels[value] || value || "-";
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

        function setStat(id, value) {
            const element = document.getElementById(id);
            if (element) {
                element.textContent = value;
            }
        }

        function monthStartIso() {
            const now = new Date();
            return now.getFullYear() + "-" + App.pad2(now.getMonth() + 1) + "-01";
        }

        function employeeCellRenderer(params) {
            if (!params.data) {
                return "";
            }
            const details = [params.data.employeeNo, params.data.departmentName]
                .filter(function (part) { return Boolean(part); })
                .join(" - ");
            return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                (details ? '<div class="muted">' + App.escapeHtml(details) + "</div>" : "");
        }

        function fetchLookups(url, employeeSelector) {
            if (!url) {
                return Promise.resolve(null);
            }
            return new Promise(function (resolve) {
                ajax({ url: url, method: "GET" })
                    .done(function (data) {
                        const employees = (data && data.employees) || [];
                        const items = employees.map(function (employee) {
                            return {
                                id: employee.id,
                                name: employee.employeeNo + " - " + employee.name
                            };
                        });
                        App.fillSelect($(employeeSelector), items, "All employees");
                        if (typeof window.syncSelect2 === "function") {
                            window.syncSelect2(employeeSelector);
                        }
                        resolve(data || {});
                    })
                    .fail(function () {
                        toast("error", "Failed to load attendance options.");
                        resolve(null);
                    });
            });
        }

        function monitoringColumnDefs() {
            return [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.7,
                    minWidth: 210,
                    cellRenderer: employeeCellRenderer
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
                    field: "workMinutes",
                    headerName: "Worked",
                    flex: 0.8,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return formatWorked(params.value);
                    }
                },
                {
                    colId: "flags",
                    headerName: "Flags",
                    flex: 1,
                    minWidth: 120,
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
                        return params.value || "-";
                    }
                }
            ];
        }

        function initListMode() {
            const gridId = page.dataset.gridId || "AttendanceMonitoringGrid";
            const listUrl = page.dataset.listUrl;
            setDateValue("#attendanceMonitoringDate", App.localTodayIso());

            function refreshTiming() {
                timing.load(
                    $("#attendanceMonitoringDate").val(),
                    $("#attendanceMonitoringEmployee").val()
                );
            }

            const grid = window.initGrid(gridId, {
                title: page.dataset.gridTitle || "Attendance",
                exportFileName: page.dataset.exportFile || "attendance.csv",
                rowData: function () {
                    return new Promise(function (resolve) {
                        const params = {};
                        const date = $("#attendanceMonitoringDate").val();
                        const employeeId = $("#attendanceMonitoringEmployee").val();
                        if (date) {
                            params.date = date;
                        }
                        if (employeeId) {
                            params.employeeId = employeeId;
                        }
                        ajax({ url: listUrl, method: "GET", data: params })
                            .done(function (data) {
                                resolve(Array.isArray(data) ? data : []);
                            })
                            .fail(function () {
                                toast("error", "Failed to load attendance data.");
                                resolve([]);
                            });
                    });
                },
                columnDefs: monitoringColumnDefs()
            });

            $("#attendanceMonitoringFilterForm").on("submit", function (event) {
                event.preventDefault();
                refreshTiming();
                if (grid) {
                    grid.refresh();
                }
            });

            $("#attendanceMonitoringReset").on("click", function () {
                setDateValue("#attendanceMonitoringDate", App.localTodayIso());
                setSelectValue("#attendanceMonitoringEmployee", "");
                refreshTiming();
                if (grid) {
                    grid.refresh();
                }
            });

            $("#attendanceMonitoringDate").on("change", refreshTiming);
            $("#attendanceMonitoringEmployee").on("change", function () {
                refreshTiming();
            });

            refreshTiming();
            fetchLookups(page.dataset.lookupsUrl, "#attendanceMonitoringEmployee");
        }

        function initDashboardMode() {
            const dataUrl = page.dataset.dataUrl;
            setDateValue("#attendanceDashboardDate", App.localTodayIso());

            const departmentGrid = window.initGrid("AttendanceMonitoringDepartmentGrid", {
                title: "Department Breakdown",
                exportFileName: "attendance-departments.csv",
                rowData: [],
                columnDefs: [
                    {
                        field: "departmentName",
                        headerName: "Department",
                        flex: 1.6,
                        minWidth: 170
                    },
                    {
                        field: "totalEmployees",
                        headerName: "Total",
                        flex: 0.7,
                        minWidth: 80
                    },
                    {
                        field: "present",
                        headerName: "Present",
                        flex: 0.7,
                        minWidth: 80
                    },
                    {
                        field: "absent",
                        headerName: "Absent",
                        flex: 0.7,
                        minWidth: 80
                    },
                    {
                        field: "late",
                        headerName: "Late",
                        flex: 0.7,
                        minWidth: 80
                    },
                    {
                        field: "onLeave",
                        headerName: "On Leave",
                        flex: 0.8,
                        minWidth: 90
                    },
                    {
                        field: "missingPunch",
                        headerName: "Missing",
                        flex: 0.8,
                        minWidth: 90
                    },
                    {
                        field: "attendanceRate",
                        headerName: "Rate",
                        flex: 0.8,
                        minWidth: 90,
                        valueFormatter: function (params) {
                            return (Number(params.value) || 0).toFixed(1) + "%";
                        }
                    }
                ]
            });

            const statusGrid = window.initGrid("AttendanceMonitoringStatusGrid", {
                title: "Status Breakdown",
                exportFileName: "attendance-status.csv",
                rowData: [],
                columnDefs: [
                    {
                        field: "status",
                        headerName: "Status",
                        flex: 1.3,
                        minWidth: 140,
                        cellRenderer: function (params) {
                            return params.data ? statusBadge(params.data.status) : "";
                        }
                    },
                    {
                        field: "count",
                        headerName: "Employees",
                        flex: 0.8,
                        minWidth: 100
                    },
                    {
                        field: "share",
                        headerName: "Share",
                        flex: 0.8,
                        minWidth: 90,
                        valueFormatter: function (params) {
                            return (Number(params.value) || 0).toFixed(1) + "%";
                        }
                    }
                ]
            });

            function loadDashboard() {
                const params = {};
                const date = $("#attendanceDashboardDate").val();
                if (date) {
                    params.date = date;
                }
                timing.load(date);

                return new Promise(function (resolve) {
                    ajax({ url: dataUrl, method: "GET", data: params })
                        .done(function (data) {
                            data = data || {};
                            setStat("attendanceDashboardTotal", Number(data.totalEmployees) || 0);
                            setStat("attendanceDashboardPresent", Number(data.present) || 0);
                            setStat("attendanceDashboardAbsent", Number(data.absent) || 0);
                            setStat("attendanceDashboardNotMarked", Number(data.notMarked) || 0);
                            setStat(
                                "attendanceDashboardRate",
                                (Number(data.attendanceRate) || 0).toFixed(1) + "%"
                            );
                            setStat("attendanceDashboardLate", Number(data.late) || 0);
                            setStat("attendanceDashboardEarlyOut", Number(data.earlyOut) || 0);
                            setStat("attendanceDashboardMissingPunch", Number(data.missingPunch) || 0);
                            setStat("attendanceDashboardOnLeave", Number(data.onLeave) || 0);
                            setStat("attendanceDashboardOutOfOffice", Number(data.outOfOffice) || 0);

                            const dateLabel = document.getElementById("attendanceDashboardDateLabel");
                            if (dateLabel) {
                                dateLabel.textContent = App.formatDate(data.date || date);
                            }

                            departmentGrid.setRowData(
                                Array.isArray(data.departments) ? data.departments : []
                            );

                            const breakdown = Array.isArray(data.statusBreakdown)
                                ? data.statusBreakdown
                                : [];
                            const totalCounts = breakdown.reduce(function (sum, item) {
                                return sum + (Number(item.count) || 0);
                            }, 0);
                            statusGrid.setRowData(breakdown.map(function (item) {
                                const count = Number(item.count) || 0;
                                return {
                                    status: item.status,
                                    count: count,
                                    share: totalCounts > 0 ? (count / totalCounts) * 100 : 0
                                };
                            }));
                            resolve(true);
                        })
                        .fail(function () {
                            toast("error", "Failed to load the attendance dashboard.");
                            resolve(false);
                        });
                });
            }

            loadDashboard();

            $("#attendanceDashboardFilterForm").on("submit", function (event) {
                event.preventDefault();
                loadDashboard();
            });

            $("#attendanceDashboardDate").on("change", loadDashboard);
        }

        function initLiveMode() {
            const dataUrl = page.dataset.dataUrl;
            setDateValue("#attendanceLiveDate", App.localTodayIso());

            let refreshTimer = null;
            let loading = false;

            const grid = window.initGrid("AttendanceLiveGrid", {
                title: "Live Punch Activity",
                exportFileName: "live-attendance.csv",
                rowData: [],
                columnDefs: [
                    {
                        field: "employeeName",
                        headerName: "Employee",
                        flex: 1.6,
                        minWidth: 200,
                        cellRenderer: employeeCellRenderer
                    },
                    {
                        field: "punchTime",
                        headerName: "Punch Time",
                        flex: 1.1,
                        minWidth: 165,
                        valueFormatter: function (params) {
                            return formatDateTime(params.value);
                        }
                    },
                    {
                        field: "punchType",
                        headerName: "Type",
                        flex: 0.8,
                        minWidth: 100,
                        cellRenderer: function (params) {
                            if (!params.data) {
                                return "";
                            }
                            const type = params.data.punchType;
                            const label = type === "CheckIn"
                                ? "Check in"
                                : type === "CheckOut"
                                    ? "Check out"
                                    : (type || "-");
                            return App.toneBadge(label, type === "CheckOut" ? "info" : "success");
                        }
                    },
                    {
                        field: "source",
                        headerName: "Source",
                        flex: 1,
                        minWidth: 120,
                        valueFormatter: function (params) {
                            return sourceLabel(params.value);
                        }
                    },
                    {
                        field: "deviceName",
                        headerName: "Device",
                        flex: 1.1,
                        minWidth: 120,
                        valueFormatter: function (params) {
                            return params.value || "-";
                        }
                    },
                    {
                        field: "locationName",
                        headerName: "Location",
                        flex: 1.1,
                        minWidth: 120,
                        valueFormatter: function (params) {
                            return params.value || "-";
                        }
                    }
                ]
            });

            function loadLive() {
                if (loading) {
                    return Promise.resolve(false);
                }
                loading = true;

                const params = {};
                const date = $("#attendanceLiveDate").val();
                if (date) {
                    params.date = date;
                }
                timing.load(date);

                return new Promise(function (resolve) {
                    ajax({ url: dataUrl, method: "GET", data: params })
                        .done(function (data) {
                            data = data || {};
                            setStat("attendanceLivePresentToday", Number(data.presentToday) || 0);
                            setStat("attendanceLiveCurrentlyIn", Number(data.currentlyIn) || 0);
                            setStat("attendanceLiveTotalPunches", Number(data.totalPunches) || 0);

                            const asOf = document.getElementById("attendanceLiveAsOf");
                            if (asOf) {
                                asOf.textContent = data.asOf ? formatDateTime(data.asOf) : "-";
                            }
                            const dateLabel = document.getElementById("attendanceLiveDateLabel");
                            if (dateLabel) {
                                dateLabel.textContent = App.formatDate(data.date || date);
                            }

                            grid.setRowData(Array.isArray(data.punches) ? data.punches : []);
                            resolve(true);
                        })
                        .fail(function () {
                            toast("error", "Failed to refresh live attendance.");
                            resolve(false);
                        })
                        .always(function () {
                            loading = false;
                        });
                });
            }

            function schedule() {
                if (refreshTimer) {
                    window.clearInterval(refreshTimer);
                }
                refreshTimer = window.setInterval(function () {
                    if (!document.hidden && $("#attendanceLiveAutoRefresh").is(":checked")) {
                        loadLive();
                    }
                }, 15000);
            }

            $("#attendanceLiveFilterForm").on("submit", function (event) {
                event.preventDefault();
                loadLive();
            });

            $("#attendanceLiveDate").on("change", loadLive);

            $("#attendanceLiveAutoRefresh").on("change", function () {
                if ($(this).is(":checked")) {
                    loadLive();
                    schedule();
                } else if (refreshTimer) {
                    window.clearInterval(refreshTimer);
                    refreshTimer = null;
                }
            });

            $(window).on("beforeunload", function () {
                if (refreshTimer) {
                    window.clearInterval(refreshTimer);
                }
            });

            loadLive();
            schedule();
        }

        function initHistoryMode() {
            const dataUrl = page.dataset.dataUrl;

            function applyDefaultDates() {
                setDateValue("#attendanceHistoryFromDate", monthStartIso());
                setDateValue("#attendanceHistoryToDate", App.localTodayIso());
            }

            applyDefaultDates();

            const grid = window.initGrid("AttendanceHistoryGrid", {
                title: "Employee Attendance History",
                exportFileName: "employee-attendance-history.csv",
                rowData: [],
                columnDefs: monitoringColumnDefs()
            });

            function loadHistory() {
                const params = {};
                const employeeId = $("#attendanceHistoryEmployee").val();
                const fromDate = $("#attendanceHistoryFromDate").val();
                const toDate = $("#attendanceHistoryToDate").val();
                const status = $("#attendanceHistoryStatus").val();
                if (employeeId) {
                    params.employeeId = employeeId;
                }
                if (fromDate) {
                    params.fromDate = fromDate;
                }
                if (toDate) {
                    params.toDate = toDate;
                }
                if (status) {
                    params.status = status;
                }
                timing.load(toDate || fromDate, employeeId);

                return new Promise(function (resolve) {
                    ajax({ url: dataUrl, method: "GET", data: params })
                        .done(function (data) {
                            data = data || {};
                            grid.setRowData(Array.isArray(data.records) ? data.records : []);

                            setStat("attendanceHistoryTotal", Number(data.totalRecords) || 0);
                            setStat("attendanceHistoryPresent", Number(data.presentDays) || 0);
                            setStat("attendanceHistoryAbsent", Number(data.absentDays) || 0);
                            setStat("attendanceHistoryLate", Number(data.lateDays) || 0);
                            setStat("attendanceHistoryHalfDay", Number(data.halfDays) || 0);
                            setStat("attendanceHistoryLeave", Number(data.leaveDays) || 0);
                            setStat("attendanceHistoryMissingPunch", Number(data.missingPunchDays) || 0);
                            setStat(
                                "attendanceHistoryWorked",
                                formatDuration(data.totalWorkMinutes)
                            );

                            const scope = document.getElementById("attendanceHistoryScope");
                            if (scope) {
                                const who = data.employeeName
                                    ? data.employeeName + (data.employeeNo ? " (" + data.employeeNo + ")" : "")
                                    : "All employees";
                                scope.textContent = who + " from " +
                                    App.formatDate(data.fromDate) + " to " +
                                    App.formatDate(data.toDate);
                            }
                            resolve(true);
                        })
                        .fail(function () {
                            toast("error", "Failed to load attendance history.");
                            resolve(false);
                        });
                });
            }

            $("#attendanceHistoryFilterForm").on("submit", function (event) {
                event.preventDefault();
                loadHistory();
            });

            $("#attendanceHistoryReset").on("click", function () {
                applyDefaultDates();
                setSelectValue("#attendanceHistoryEmployee", "");
                setSelectValue("#attendanceHistoryStatus", "");
                loadHistory();
            });

            fetchLookups(page.dataset.lookupsUrl, "#attendanceHistoryEmployee");
            loadHistory();
        }

        if (mode === "dashboard") {
            initDashboardMode();
        } else if (mode === "live") {
            initLiveMode();
        } else if (mode === "history") {
            initHistoryMode();
        } else {
            initListMode();
        }
    });
})(window.jQuery);
