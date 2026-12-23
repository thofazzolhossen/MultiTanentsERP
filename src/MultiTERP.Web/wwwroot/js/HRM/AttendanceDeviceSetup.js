/* =========================================================
 * HRM Attendance Device Setup
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("AttendanceDeviceSetup.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("AttendanceDeviceSetupGrid");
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

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load attendance devices.");
                });
        }

        function resetForm() {
            const form = document.getElementById("attendanceDeviceSetupForm");
            form.reset();
            $("#attendanceDeviceSetupId").val("");
            $("#attendanceDeviceSetupType").val("Biometric");
            $("#attendanceDeviceSetupPort").val("");
            $("#attendanceDeviceSetupIsActive").prop("checked", true);
            App.clearFormErrors("#attendanceDeviceSetupForm");
        }

        function openCreateModal() {
            resetForm();
            $("#attendanceDeviceSetupModalTitle").text("New attendance device");
            $("#attendanceDeviceSetupSaveText").text("Create device");
            App.openModal($("#attendanceDeviceSetupModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#attendanceDeviceSetupModalTitle").text("Edit attendance device");
            $("#attendanceDeviceSetupSaveText").text("Save changes");
            $("#attendanceDeviceSetupId").val(data.id);
            $("#attendanceDeviceSetupName").val(data.name || "");
            $("#attendanceDeviceSetupCode").val(data.code || "");
            $("#attendanceDeviceSetupType").val(data.deviceType || "Biometric");
            $("#attendanceDeviceSetupSerial").val(data.serialNumber || "");
            $("#attendanceDeviceSetupIp").val(data.ipAddress || "");
            $("#attendanceDeviceSetupPort").val(data.port == null ? "" : data.port);
            $("#attendanceDeviceSetupLocation").val(data.location || "");
            $("#attendanceDeviceSetupDescription").val(data.description || "");
            $("#attendanceDeviceSetupIsActive").prop("checked", data.isActive === true);
            App.openModal($("#attendanceDeviceSetupModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteAttendanceDeviceSetupName").text(data.name || "this device");
            $("#deleteAttendanceDeviceSetupError").prop("hidden", true).text("");
            App.openModal($("#deleteAttendanceDeviceSetupModal"));
        }

        $("#attendanceDeviceSetupForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#attendanceDeviceSetupForm");

            const id = $("#attendanceDeviceSetupId").val();
            const isEdit = Boolean(id);
            const portValue = $("#attendanceDeviceSetupPort").val();
            const payload = {
                Name: $("#attendanceDeviceSetupName").val(),
                Code: $("#attendanceDeviceSetupCode").val(),
                DeviceType: $("#attendanceDeviceSetupType").val(),
                SerialNumber: $("#attendanceDeviceSetupSerial").val(),
                IpAddress: $("#attendanceDeviceSetupIp").val(),
                Port: portValue ? portValue : null,
                Location: $("#attendanceDeviceSetupLocation").val(),
                Description: $("#attendanceDeviceSetupDescription").val(),
                IsActive: $("#attendanceDeviceSetupIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#attendanceDeviceSetupSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#attendanceDeviceSetupModal"));
                    toast("success", response.message || (isEdit ? "Attendance device updated." : "Attendance device created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#attendanceDeviceSetupForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save attendance devices.");
                    } else {
                        toast("error", "Unable to save the attendance device.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteAttendanceDeviceSetup").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteAttendanceDeviceSetupError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteAttendanceDeviceSetupModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Attendance device deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteAttendanceDeviceSetupError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete attendance devices.");
                    } else {
                        toast("error", "Unable to delete the attendance device.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        function deviceTypeLabel(type) {
            const labels = {
                Biometric: "Biometric",
                FaceRecognition: "Face recognition",
                Card: "Card",
                Mobile: "Mobile",
                Other: "Other"
            };
            return labels[type] || type;
        }

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New device</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create an attendance device",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("AttendanceDeviceSetupGrid", {
            title: "Attendance Devices",
            exportFileName: "attendance-devices.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Device",
                    flex: 1.6,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const desc = params.data.description
                            ? '<div class="muted">' + App.escapeHtml(params.data.description) + "</div>"
                            : "";
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>" + desc;
                    }
                },
                {
                    field: "code",
                    headerName: "Code",
                    flex: 0.8,
                    minWidth: 100
                },
                {
                    field: "deviceType",
                    headerName: "Type",
                    flex: 1,
                    minWidth: 130,
                    valueGetter: function (params) {
                        return params.data ? deviceTypeLabel(params.data.deviceType) : "";
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return App.toneBadge(deviceTypeLabel(params.data.deviceType), "info");
                    }
                },
                {
                    field: "serialNumber",
                    headerName: "Serial Number",
                    flex: 1.2,
                    minWidth: 140
                },
                {
                    colId: "connection",
                    headerName: "Connection",
                    flex: 1.2,
                    minWidth: 150,
                    filter: false,
                    valueGetter: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        if (!params.data.ipAddress && params.data.port == null) {
                            return "—";
                        }
                        return (params.data.ipAddress || "—") +
                            (params.data.port != null ? ":" + params.data.port : "");
                    }
                },
                {
                    field: "location",
                    headerName: "Location",
                    flex: 1,
                    minWidth: 130
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 0.8,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.statusBadge(params.data.isActive) : "";
                    }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    flex: 0.7,
                    minWidth: 110
                })
            ]
        });
    });
})(window.jQuery);
