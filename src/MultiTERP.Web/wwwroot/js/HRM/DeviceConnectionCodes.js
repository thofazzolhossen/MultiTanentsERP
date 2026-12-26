/* =========================================================
 * HRM Device Connection Codes
 * Generate one-time machine connection codes and revoke them.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("DeviceConnectionCodes.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("DeviceConnectionCodesGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canUpdate = config.canUpdate === "true";
        const antiForgeryToken = App.token();
        const toast = App.toast;
        const ajax = App.ajax;

        let grid = null;
        let pendingRevoke = null;

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load device connections.");
                });
        }

        function formatDateTime(value) {
            return value ? App.formatDate(value) + " " + App.formatTime(value) : "—";
        }

        function absoluteUrl(path) {
            if (!path) {
                return "";
            }
            return window.location.origin + path;
        }

        function showIssuedCode(issued) {
            $("#deviceConnectionCodeIssuedDevice").val(
                (issued.deviceName || "") + (issued.deviceCode ? " (" + issued.deviceCode + ")" : "")
            );
            $("#deviceConnectionCodeIssuedCode").val(issued.connectionCode || "");
            $("#deviceConnectionCodeIssuedHeader").val(issued.headerName || "X-Device-Code");
            $("#deviceConnectionCodeIssuedPunchUrl").val(absoluteUrl(issued.punchEndpoint));
            $("#deviceConnectionCodeIssuedHeartbeatUrl").val(absoluteUrl(issued.heartbeatEndpoint));
            App.openModal($("#deviceConnectionCodeIssuedModal"));
        }

        function generateCode(data) {
            if (!data || !canUpdate) {
                return;
            }

            if (data.hasConnectionCode &&
                !window.confirm(
                    "Generating a new connection code will immediately invalidate the existing code for " +
                    (data.deviceName || "this device") + ". Continue?"
                )) {
                return;
            }

            ajax({
                url: config.generateUrl,
                method: "POST",
                data: { deviceId: data.deviceId, __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    showIssuedCode((response && response.data) || {});
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to generate connection codes.");
                    } else if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        toast("error", xhr.responseJSON.message);
                    } else {
                        toast("error", "Unable to generate the connection code.");
                    }
                });
        }

        function openRevokeModal(data) {
            if (!data || !canUpdate || !data.hasConnectionCode) {
                return;
            }
            pendingRevoke = data;
            $("#deviceConnectionCodeRevokeName").text(
                (data.deviceName || "this device") + (data.deviceCode ? " (" + data.deviceCode + ")" : "")
            );
            $("#deviceConnectionCodeRevokeError").prop("hidden", true).text("");
            App.openModal($("#deviceConnectionCodeRevokeModal"));
        }

        $("#deviceConnectionCodeIssuedCopy").on("click", function () {
            App.copyText($("#deviceConnectionCodeIssuedCode").val(), "Connection code copied.");
        });

        $("#confirmDeviceConnectionCodeRevoke").on("click", function () {
            if (!pendingRevoke) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deviceConnectionCodeRevokeError").prop("hidden", true).text("");

            ajax({
                url: config.revokeUrl,
                method: "POST",
                data: { deviceId: pendingRevoke.deviceId, __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deviceConnectionCodeRevokeModal"));
                    pendingRevoke = null;
                    toast("success", (response && response.message) || "Device connection code revoked.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deviceConnectionCodeRevokeError")
                            .text(xhr.responseJSON.message)
                            .prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to revoke connection codes.");
                    } else {
                        toast("error", "Unable to revoke the connection code.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        grid = window.initGrid("DeviceConnectionCodesGrid", {
            title: "Attendance Device Connections",
            exportFileName: "device-connection-codes.csv",
            rowData: loadData,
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
                    field: "hasConnectionCode",
                    headerName: "Connection Code",
                    flex: 1.1,
                    minWidth: 150,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const d = params.data;
                        if (!d.hasConnectionCode) {
                            return App.toneBadge("Not generated", "muted");
                        }
                        return App.toneBadge("Active", "success") +
                            (d.connectionCodePrefix
                                ? '<div class="muted" style="margin-top:2px;">' + App.escapeHtml(d.connectionCodePrefix) + "…</div>"
                                : "");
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
                    field: "lastPunchAtUtc",
                    headerName: "Last Punch",
                    flex: 1.1,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return formatDateTime(params.value);
                    }
                },
                {
                    field: "isActive",
                    headerName: "Device",
                    flex: 0.7,
                    minWidth: 95,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.statusBadge(params.data.isActive) : "";
                    }
                },
                App.actionsColumn({
                    canEdit: canUpdate,
                    canDelete: canUpdate,
                    editText: "Generate",
                    deleteText: "Revoke",
                    onEdit: generateCode,
                    onDelete: openRevokeModal,
                    flex: 0.9,
                    minWidth: 145
                })
            ]
        });
    });
})(window.jQuery);
