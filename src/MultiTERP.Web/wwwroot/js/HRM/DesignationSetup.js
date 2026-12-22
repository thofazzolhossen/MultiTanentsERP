/* =========================================================
 * HRM Designation Setup
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("DesignationSetup.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("DesignationSetupGrid");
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
                    toast("error", "Failed to load designations.");
                });
        }


        function resetForm() {
            const form = document.getElementById("designationForm");
            form.reset();
            $("#designationId").val("");
            $("#designationIsActive").prop("checked", true);
            App.clearFormErrors("#designationForm");
        }

        function openCreateModal() {
            resetForm();
            $("#designationModalTitle").text("New designation");
            $("#designationSaveText").text("Create designation");
            App.openModal($("#designationModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#designationModalTitle").text("Edit designation");
            $("#designationSaveText").text("Save changes");
            $("#designationId").val(data.id);
            $("#designationName").val(data.name || "");
            $("#designationCode").val(data.code || "");
            $("#designationDescription").val(data.description || "");
            $("#designationIsActive").prop("checked", data.isActive === true);
            App.openModal($("#designationModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteDesignationName").text(data.name || "this designation");
            $("#deleteDesignationError").prop("hidden", true).text("");
            App.openModal($("#deleteDesignationModal"));
        }

        $("#designationForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#designationForm");

            const id = $("#designationId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#designationName").val(),
                Code: $("#designationCode").val(),
                Description: $("#designationDescription").val(),
                IsActive: $("#designationIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#designationSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#designationModal"));
                    toast("success", response.message || (isEdit ? "Designation updated." : "Designation created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#designationForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save designations.");
                    } else {
                        toast("error", "Unable to save the designation.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteDesignation").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteDesignationError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteDesignationModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Designation deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteDesignationError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete designations.");
                    } else {
                        toast("error", "Unable to delete the designation.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];

        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New designation</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a designation",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("DesignationSetupGrid", {
            title: "Designations",
            exportFileName: "designations.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Designation",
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
