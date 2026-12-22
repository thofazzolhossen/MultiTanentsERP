/* =========================================================
 * HRM Department Setup
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("DepartmentSetup.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("DepartmentSetupGrid");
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
                    toast("error", "Failed to load departments.");
                });
        }


        function resetForm() {
            const form = document.getElementById("departmentForm");
            form.reset();
            $("#departmentId").val("");
            $("#departmentIsActive").prop("checked", true);
            App.clearFormErrors("#departmentForm");
        }

        function openCreateModal() {
            resetForm();
            $("#departmentModalTitle").text("New department");
            $("#departmentSaveText").text("Create department");
            App.openModal($("#departmentModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#departmentModalTitle").text("Edit department");
            $("#departmentSaveText").text("Save changes");
            $("#departmentId").val(data.id);
            $("#departmentName").val(data.name || "");
            $("#departmentCode").val(data.code || "");
            $("#departmentDescription").val(data.description || "");
            $("#departmentIsActive").prop("checked", data.isActive === true);
            App.openModal($("#departmentModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteDepartmentName").text(data.name || "this department");
            $("#deleteDepartmentError").prop("hidden", true).text("");
            App.openModal($("#deleteDepartmentModal"));
        }

        $("#departmentForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#departmentForm");

            const id = $("#departmentId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#departmentName").val(),
                Code: $("#departmentCode").val(),
                Description: $("#departmentDescription").val(),
                IsActive: $("#departmentIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#departmentSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#departmentModal"));
                    toast("success", response.message || (isEdit ? "Department updated." : "Department created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#departmentForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save departments.");
                    } else {
                        toast("error", "Unable to save the department.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteDepartment").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteDepartmentError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteDepartmentModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Department deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteDepartmentError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete departments.");
                    } else {
                        toast("error", "Unable to delete the department.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];

        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New department</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a department",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("DepartmentSetupGrid", {
            title: "Departments",
            exportFileName: "departments.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Department",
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
                    flex: 2.2,
                    minWidth: 220,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "employeeCount",
                    headerName: "Employees",
                    flex: 0.8,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return String(params.value === null || params.value === undefined ? 0 : params.value);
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
