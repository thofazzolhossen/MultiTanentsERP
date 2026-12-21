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

        const openModal = App.openModal;
        const closeModal = App.closeModal;

        const clearFormErrors = function () {
            App.clearFormErrors("#sectionForm");
        };

        const showFormErrors = function (response) {
            App.showFormErrors(response, "#sectionForm");
        };

        function resetForm() {
            const form = document.getElementById("sectionForm");
            form.reset();
            $("#sectionId").val("");
            $("#sectionDepartment").val("");
            $("#sectionIsActive").prop("checked", true);
            clearFormErrors();
        }

        function openCreateModal() {
            resetForm();
            $("#sectionModalTitle").text("New section");
            $("#sectionSaveText").text("Create section");
            openModal($("#sectionModal"));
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
            openModal($("#sectionModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteSectionName").text(data.name || "this section");
            $("#deleteSectionError").prop("hidden", true).text("");
            openModal($("#deleteSectionModal"));
        }

        $("#sectionForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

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
                    closeModal($("#sectionModal"));
                    toast("success", response.message || (isEdit ? "Section updated." : "Section created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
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
                    closeModal($("#deleteSectionModal"));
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

                        return "<strong>" + CommonGrid.escapeHtml(params.value) + "</strong>";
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
                        return params.data ? CommonGrid.statusBadge(params.value) : "";
                    }
                },
                {
                    field: "creationTime",
                    headerName: "Created",
                    flex: 1.2,
                    minWidth: 160,
                    valueFormatter: function (params) {
                        return CommonGrid.dateTime(params.value);
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.8,
                    minWidth: 120,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";

                        if (canUpdate) {
                            const editButton = document.createElement("button");
                            editButton.type = "button";
                            editButton.className = "icon-btn icon-btn-edit";
                            editButton.title = "Edit " + params.data.name;
                            editButton.setAttribute("aria-label", "Edit " + params.data.name);
                            editButton.innerHTML = icons.edit;
                            editButton.addEventListener("click", function () {
                                openEditModal(params.data);
                            });
                            wrap.appendChild(editButton);
                        }

                        if (canDelete) {
                            const deleteButton = document.createElement("button");
                            deleteButton.type = "button";
                            deleteButton.className = "icon-btn icon-btn-delete";
                            deleteButton.title = "Delete " + params.data.name;
                            deleteButton.setAttribute("aria-label", "Delete " + params.data.name);
                            deleteButton.innerHTML = icons.trash;
                            deleteButton.addEventListener("click", function () {
                                openDeleteModal(params.data);
                            });
                            wrap.appendChild(deleteButton);
                        }

                        if (!canUpdate && !canDelete) {
                            return '<span class="muted">-</span>';
                        }

                        return wrap;
                    }
                }
            ]
        });
    });
})(window.jQuery);
