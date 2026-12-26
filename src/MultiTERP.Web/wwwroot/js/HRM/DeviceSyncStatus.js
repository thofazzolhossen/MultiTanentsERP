/* =========================================================
 * HRM Device Sync Status
 * Live overview of device connectivity and punch ingestion counts.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("DeviceSyncStatus.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("deviceSyncStatusPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const toast = App.toast;
        const ajax = App.ajax;

        let grid = null;
        let loading = false;

        function setText(id, value) {
            const element = document.getElementById(id);
            if (element) {
                element.textContent = Number(value) || 0;
            }
        }

        function formatDateTime(value) {
            return value ? App.formatDate(value) + " " + App.formatTime(value) : "—";
        }

        const stateTones = {
            Online: "success",
            Offline: "danger",
            "Never Connected": "muted",
            "Not Configured": "muted",
            Inactive: "muted"
        };

        function stateBadge(value) {
            const tone = stateTones[value] || "muted";
            return App.toneBadge(value || "Unknown", tone);
        }

        function applyOverview(data) {
            data = data || {};
            setText("deviceSyncStatusTotalDevices", data.totalDevices);
            setText("deviceSyncStatusOnlineDevices", data.onlineDevices);
            setText("deviceSyncStatusOfflineDevices", data.offlineDevices);
            setText("deviceSyncStatusNeverConnected", data.neverConnectedDevices);
            setText("deviceSyncStatusPendingPunches", data.pendingPunches);
            setText("deviceSyncStatusFailedPunches", data.failedPunches);

            const generated = document.getElementById("deviceSyncStatusGeneratedAt");
            if (generated) {
                generated.textContent = data.generatedAtUtc
                    ? "Last refreshed " + formatDateTime(data.generatedAtUtc) +
                      " · online threshold " + (Number(data.onlineThresholdMinutes) || 5) + " minutes"
                    : "No device status available.";
            }

            if (grid) {
                grid.setRowData(Array.isArray(data.devices) ? data.devices : []);
            }
        }

        function refreshOverview() {
            if (loading) {
                return;
            }
            loading = true;
            ajax({ url: config.overviewUrl, method: "GET" })
                .done(function (data) {
                    applyOverview(data);
                })
                .fail(function () {
                    toast("error", "Failed to load device sync status.");
                })
                .always(function () {
                    loading = false;
                });
        }

        grid = window.initGrid("DeviceSyncStatusGrid", {
            title: "Attendance Devices",
            exportFileName: "device-sync-status.csv",
            rowData: [],
            columnDefs: [
                {
                    field: "deviceName",
                    headerName: "Device",
                    flex: 1.6,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const d = params.data;
                        return "<strong>" + App.escapeHtml(d.deviceName) + "</strong>" +
                            '<div class="muted">' +
                            App.escapeHtml(d.deviceCode || "") +
                            (d.location ? " · " + App.escapeHtml(d.location) : "") +
                            "</div>";
                    }
                },
                {
                    field: "deviceType",
                    headerName: "Type",
                    flex: 0.8,
                    minWidth: 105
                },
                {
                    field: "connectionState",
                    headerName: "Connectivity",
                    flex: 1.1,
                    minWidth: 145,
                    cellRenderer: function (params) {
                        return params.data ? stateBadge(params.data.connectionState) : "";
                    }
                },
                {
                    field: "lastSeenAtUtc",
                    headerName: "Last Seen",
                    flex: 1.1,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return formatDateTime(params.value);
                    }
                },
                {
                    field: "lastDataReceivedAtUtc",
                    headerName: "Last Data",
                    flex: 1.1,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return formatDateTime(params.value);
                    }
                },
                {
                    field: "lastPunchAtUtc",
                    headerName: "Last Punch Time",
                    flex: 1.1,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return formatDateTime(params.value);
                    }
                },
                {
                    field: "totalLogs",
                    headerName: "Total",
                    flex: 0.6,
                    minWidth: 80
                },
                {
                    field: "pendingLogs",
                    headerName: "Pending",
                    flex: 0.7,
                    minWidth: 90
                },
                {
                    field: "failedLogs",
                    headerName: "Failed",
                    flex: 0.7,
                    minWidth: 85
                },
                {
                    field: "processedLogs",
                    headerName: "Processed",
                    flex: 0.8,
                    minWidth: 95
                },
                {
                    field: "lastIpAddress",
                    headerName: "Last IP",
                    flex: 1,
                    minWidth: 120,
                    valueFormatter: function (params) {
                        return params.value || "—";
                    }
                }
            ]
        });

        let timer = null;

        $("#deviceSyncStatusRefresh").on("click", function () {
            refreshOverview();
        });

        $("#deviceSyncStatusAutoRefresh").on("change", function () {
            if (this.checked) {
                if (!timer) {
                    timer = window.setInterval(refreshOverview, 30000);
                }
            } else if (timer) {
                window.clearInterval(timer);
                timer = null;
            }
        });

        refreshOverview();
    });
})(window.jQuery);
