/* =========================================================
 * HRM Shift Setup
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("ShiftSetup.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("ShiftSetupGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();

        const icons = window.AppIcons;

        let grid = null;
        let pendingDelete = null;

        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;

        function formatTime(value) {
            if (!value) {
                return "";
            }

            return String(value).slice(0, 5);
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load shifts.");
                });
        }


        function resetForm() {
            const form = document.getElementById("shiftForm");
            form.reset();
            $("#shiftId").val("");
            $("#shiftIsActive").prop("checked", true);
            App.clearFormErrors("#shiftForm");
        }

        function openCreateModal() {
            resetForm();
            $("#shiftModalTitle").text("New shift");
            $("#shiftSaveText").text("Create shift");
            App.openModal($("#shiftModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#shiftModalTitle").text("Edit shift");
            $("#shiftSaveText").text("Save changes");
            $("#shiftId").val(data.id);
            $("#shiftName").val(data.name || "");
            $("#shiftCode").val(data.code || "");
            $("#shiftStartTime").val(formatTime(data.startTime));
            $("#shiftEndTime").val(formatTime(data.endTime));
            $("#shiftDescription").val(data.description || "");
            $("#shiftIsActive").prop("checked", data.isActive === true);
            App.openModal($("#shiftModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteShiftName").text(data.name || "this shift");
            $("#deleteShiftError").prop("hidden", true).text("");
            App.openModal($("#deleteShiftModal"));
        }

        $("#shiftForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#shiftForm");

            const id = $("#shiftId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#shiftName").val(),
                Code: $("#shiftCode").val(),
                StartTime: $("#shiftStartTime").val(),
                EndTime: $("#shiftEndTime").val(),
                Description: $("#shiftDescription").val(),
                IsActive: $("#shiftIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#shiftSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#shiftModal"));
                    toast("success", response.message || (isEdit ? "Shift updated." : "Shift created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#shiftForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save shifts.");
                    } else {
                        toast("error", "Unable to save the shift.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteShift").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteShiftError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteShiftModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Shift deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteShiftError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete shifts.");
                    } else {
                        toast("error", "Unable to delete the shift.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];

        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New shift</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a shift",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("ShiftSetupGrid", {
            title: "Shifts",
            exportFileName: "shifts.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Shift",
                    flex: 1.8,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return "<strong>" + App.escapeHtml(params.value) + "</strong>";
                    }
                },
                {
                    field: "code",
                    headerName: "Code",
                    flex: 0.9,
                    minWidth: 110
                },
                {
                    field: "startTime",
                    headerName: "Start Time",
                    flex: 1,
                    minWidth: 120,
                    valueFormatter: function (params) {
                        return formatTime(params.value);
                    }
                },
                {
                    field: "endTime",
                    headerName: "End Time",
                    flex: 1,
                    minWidth: 120,
                    valueFormatter: function (params) {
                        return formatTime(params.value);
                    }
                },
                {
                    field: "description",
                    headerName: "Description",
                    flex: 2.2,
                    minWidth: 220,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 0.8,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.statusBadge(params.value) : "";
                    }
                },
                {
                    field: "creationTime",
                    headerName: "Created",
                    flex: 1.1,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return App.dateTime(params.value);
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
