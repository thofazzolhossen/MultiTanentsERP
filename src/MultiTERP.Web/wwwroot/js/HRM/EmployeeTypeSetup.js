/* =========================================================
 * HRM Employee Type Setup
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("EmployeeTypeSetup.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("EmployeeTypeSetupGrid");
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

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load employee types.");
                });
        }


        function resetForm() {
            const form = document.getElementById("employeeTypeForm");
            form.reset();
            $("#employeeTypeId").val("");
            $("#employeeTypeIsActive").prop("checked", true);
            App.clearFormErrors("#employeeTypeForm");
        }

        function openCreateModal() {
            resetForm();
            $("#employeeTypeModalTitle").text("New employee type");
            $("#employeeTypeSaveText").text("Create employee type");
            App.openModal($("#employeeTypeModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#employeeTypeModalTitle").text("Edit employee type");
            $("#employeeTypeSaveText").text("Save changes");
            $("#employeeTypeId").val(data.id);
            $("#employeeTypeName").val(data.name || "");
            $("#employeeTypeCode").val(data.code || "");
            $("#employeeTypeDescription").val(data.description || "");
            $("#employeeTypeIsActive").prop("checked", data.isActive === true);
            App.openModal($("#employeeTypeModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteEmployeeTypeName").text(data.name || "this employee type");
            $("#deleteEmployeeTypeError").prop("hidden", true).text("");
            App.openModal($("#deleteEmployeeTypeModal"));
        }

        $("#employeeTypeForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#employeeTypeForm");

            const id = $("#employeeTypeId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#employeeTypeName").val(),
                Code: $("#employeeTypeCode").val(),
                Description: $("#employeeTypeDescription").val(),
                IsActive: $("#employeeTypeIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#employeeTypeSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#employeeTypeModal"));
                    toast("success", response.message || (isEdit ? "Employee type updated." : "Employee type created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#employeeTypeForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save employee types.");
                    } else {
                        toast("error", "Unable to save the employee type.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteEmployeeType").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteEmployeeTypeError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteEmployeeTypeModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Employee type deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteEmployeeTypeError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete employee types.");
                    } else {
                        toast("error", "Unable to delete the employee type.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];

        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New employee type</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create an employee type",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("EmployeeTypeSetupGrid", {
            title: "Employee Types",
            exportFileName: "employee-types.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Employee Type",
                    flex: 2,
                    minWidth: 190,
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
                    flex: 1,
                    minWidth: 120
                },
                {
                    field: "description",
                    headerName: "Description",
                    flex: 2.5,
                    minWidth: 240,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 0.9,
                    minWidth: 110,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.statusBadge(params.value) : "";
                    }
                },
                {
                    field: "creationTime",
                    headerName: "Created",
                    flex: 1.2,
                    minWidth: 160,
                    valueFormatter: function (params) {
                        return App.dateTime(params.value);
                    }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    flex: 0.8,
                    minWidth: 120
                })
            ]
        });
    });
})(window.jQuery);
