/* =========================================================
 * HRM Attendance Location Setup
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("AttendanceLocationSetup.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("AttendanceLocationSetupGrid");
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
                    toast("error", "Failed to load attendance locations.");
                });
        }

        function resetForm() {
            const form = document.getElementById("attendanceLocationSetupForm");
            form.reset();
            $("#attendanceLocationSetupId").val("");
            $("#attendanceLocationSetupLatitude").val("");
            $("#attendanceLocationSetupLongitude").val("");
            $("#attendanceLocationSetupRadius").val("100");
            $("#attendanceLocationSetupIsActive").prop("checked", true);
            App.clearFormErrors("#attendanceLocationSetupForm");
        }

        function openCreateModal() {
            resetForm();
            $("#attendanceLocationSetupModalTitle").text("New attendance location");
            $("#attendanceLocationSetupSaveText").text("Create location");
            App.openModal($("#attendanceLocationSetupModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#attendanceLocationSetupModalTitle").text("Edit attendance location");
            $("#attendanceLocationSetupSaveText").text("Save changes");
            $("#attendanceLocationSetupId").val(data.id);
            $("#attendanceLocationSetupName").val(data.name || "");
            $("#attendanceLocationSetupCode").val(data.code || "");
            $("#attendanceLocationSetupAddress").val(data.address || "");
            $("#attendanceLocationSetupLatitude").val(data.latitude);
            $("#attendanceLocationSetupLongitude").val(data.longitude);
            $("#attendanceLocationSetupRadius").val(data.geofenceRadiusMeters);
            $("#attendanceLocationSetupDescription").val(data.description || "");
            $("#attendanceLocationSetupIsActive").prop("checked", data.isActive === true);
            App.openModal($("#attendanceLocationSetupModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteAttendanceLocationSetupName").text(data.name || "this location");
            $("#deleteAttendanceLocationSetupError").prop("hidden", true).text("");
            App.openModal($("#deleteAttendanceLocationSetupModal"));
        }

        $("#attendanceLocationSetupForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#attendanceLocationSetupForm");

            const id = $("#attendanceLocationSetupId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#attendanceLocationSetupName").val(),
                Code: $("#attendanceLocationSetupCode").val(),
                Address: $("#attendanceLocationSetupAddress").val(),
                Latitude: $("#attendanceLocationSetupLatitude").val(),
                Longitude: $("#attendanceLocationSetupLongitude").val(),
                GeofenceRadiusMeters: $("#attendanceLocationSetupRadius").val(),
                Description: $("#attendanceLocationSetupDescription").val(),
                IsActive: $("#attendanceLocationSetupIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#attendanceLocationSetupSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#attendanceLocationSetupModal"));
                    toast("success", response.message || (isEdit ? "Attendance location updated." : "Attendance location created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#attendanceLocationSetupForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save attendance locations.");
                    } else {
                        toast("error", "Unable to save the attendance location.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteAttendanceLocationSetup").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteAttendanceLocationSetupError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteAttendanceLocationSetupModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Attendance location deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteAttendanceLocationSetupError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete attendance locations.");
                    } else {
                        toast("error", "Unable to delete the attendance location.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New location</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create an attendance location",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("AttendanceLocationSetupGrid", {
            title: "Attendance Locations",
            exportFileName: "attendance-locations.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Location",
                    flex: 1.6,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const address = params.data.address
                            ? '<div class="muted">' + App.escapeHtml(params.data.address) + "</div>"
                            : "";
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>" + address;
                    }
                },
                {
                    field: "code",
                    headerName: "Code",
                    flex: 0.8,
                    minWidth: 100
                },
                {
                    colId: "coordinates",
                    headerName: "Coordinates",
                    flex: 1.3,
                    minWidth: 170,
                    filter: false,
                    valueGetter: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return App.formatQty(params.data.latitude) + ", " + App.formatQty(params.data.longitude);
                    }
                },
                {
                    field: "geofenceRadiusMeters",
                    headerName: "Geofence Radius",
                    flex: 1,
                    minWidth: 130,
                    valueFormatter: function (params) {
                        return (params.value || 0) + " m";
                    }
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
