/* =========================================================
 * HRM Section Setup
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("SectionSetup.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("SectionSetupGrid");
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
                    toast("error", "Failed to load sections.");
                });
        }


        function resetForm() {
            const form = document.getElementById("sectionForm");
            form.reset();
            $("#sectionId").val("");
            $("#sectionDepartment").val("");
            $("#sectionIsActive").prop("checked", true);
            App.clearFormErrors("#sectionForm");
        }

        function openCreateModal() {
            resetForm();
            $("#sectionModalTitle").text("New section");
            $("#sectionSaveText").text("Create section");
            App.openModal($("#sectionModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#sectionModalTitle").text("Edit section");
            $("#sectionSaveText").text("Save changes");
            $("#sectionId").val(data.id);
            $("#sectionDepartment").val(data.departmentId || "");
            $("#sectionName").val(data.name || "");
            $("#sectionCode").val(data.code || "");
            $("#sectionDescription").val(data.description || "");
            $("#sectionIsActive").prop("checked", data.isActive === true);
            App.openModal($("#sectionModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteSectionName").text(data.name || "this section");
            $("#deleteSectionError").prop("hidden", true).text("");
            App.openModal($("#deleteSectionModal"));
        }

        $("#sectionForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#sectionForm");

            const id = $("#sectionId").val();
            const isEdit = Boolean(id);
            const payload = {
                DepartmentId: $("#sectionDepartment").val(),
                Name: $("#sectionName").val(),
                Code: $("#sectionCode").val(),
                Description: $("#sectionDescription").val(),
                IsActive: $("#sectionIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#sectionSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#sectionModal"));
                    toast("success", response.message || (isEdit ? "Section updated." : "Section created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#sectionForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save sections.");
                    } else {
                        toast("error", "Unable to save the section.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteSection").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteSectionError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteSectionModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Section deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteSectionError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete sections.");
                    } else {
                        toast("error", "Unable to delete the section.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];

        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New section</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a section",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("SectionSetupGrid", {
            title: "Sections",
            exportFileName: "sections.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Section",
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
                    field: "departmentName",
                    headerName: "Department",
                    flex: 1.4,
                    minWidth: 160,
                    valueFormatter: function (params) {
                        return params.value || "-";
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
