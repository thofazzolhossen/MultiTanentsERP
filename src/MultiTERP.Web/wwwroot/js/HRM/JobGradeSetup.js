/* =========================================================
 * HRM Job Grade Setup
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("JobGradeSetup.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("JobGradeSetupGrid");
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
                    toast("error", "Failed to load job grades.");
                });
        }

        const openModal = App.openModal;
        const closeModal = App.closeModal;

        const clearFormErrors = function () {
            App.clearFormErrors("#jobGradeForm");
        };

        const showFormErrors = function (response) {
            App.showFormErrors(response, "#jobGradeForm");
        };

        function resetForm() {
            const form = document.getElementById("jobGradeForm");
            form.reset();
            $("#jobGradeId").val("");
            $("#jobGradeIsActive").prop("checked", true);
            clearFormErrors();
        }

        function openCreateModal() {
            resetForm();
            $("#jobGradeModalTitle").text("New job grade");
            $("#jobGradeSaveText").text("Create job grade");
            openModal($("#jobGradeModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#jobGradeModalTitle").text("Edit job grade");
            $("#jobGradeSaveText").text("Save changes");
            $("#jobGradeId").val(data.id);
            $("#jobGradeName").val(data.name || "");
            $("#jobGradeCode").val(data.code || "");
            $("#jobGradeDescription").val(data.description || "");
            $("#jobGradeIsActive").prop("checked", data.isActive === true);
            openModal($("#jobGradeModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteJobGradeName").text(data.name || "this job grade");
            $("#deleteJobGradeError").prop("hidden", true).text("");
            openModal($("#deleteJobGradeModal"));
        }

        $("#jobGradeForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            const id = $("#jobGradeId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#jobGradeName").val(),
                Code: $("#jobGradeCode").val(),
                Description: $("#jobGradeDescription").val(),
                IsActive: $("#jobGradeIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#jobGradeSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    closeModal($("#jobGradeModal"));
                    toast("success", response.message || (isEdit ? "Job grade updated." : "Job grade created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save job grades.");
                    } else {
                        toast("error", "Unable to save the job grade.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteJobGrade").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteJobGradeError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    closeModal($("#deleteJobGradeModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Job grade deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteJobGradeError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete job grades.");
                    } else {
                        toast("error", "Unable to delete the job grade.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];

        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New job grade</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a job grade",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("JobGradeSetupGrid", {
            title: "Job Grades",
            exportFileName: "job-grades.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Job Grade",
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
