/* =========================================================
 * Lead Sources
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeadSources.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeadSourcesGrid");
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
                    toast("error", "Failed to load lead sources.");
                });
        }

        const openModal = App.openModal;
        const closeModal = App.closeModal;

        const clearFormErrors = function () {
            App.clearFormErrors("#leadSourceForm");
        };

        const showFormErrors = function (response) {
            App.showFormErrors(response, "#leadSourceForm");
        };

        function resetForm() {
            const form = document.getElementById("leadSourceForm");
            form.reset();
            $("#leadSourceId").val("");
            $("#leadSourceActive").prop("checked", true);
            clearFormErrors();
        }

        function openCreateModal() {
            resetForm();
            $("#leadSourceModalTitle").text("New lead source");
            $("#leadSourceSaveText").text("Create lead source");
            openModal($("#leadSourceModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#leadSourceModalTitle").text("Edit lead source");
            $("#leadSourceSaveText").text("Save changes");
            $("#leadSourceId").val(data.id);
            $("#leadSourceName").val(data.name || "");
            $("#leadSourceDescription").val(data.description || "");
            $("#leadSourceActive").prop("checked", data.isActive === true);
            openModal($("#leadSourceModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteLeadSourceName").text(data.name || "this lead source");
            openModal($("#deleteLeadSourceModal"));
        }

        $("#leadSourceForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            const id = $("#leadSourceId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#leadSourceName").val(),
                Description: $("#leadSourceDescription").val(),
                IsActive: $("#leadSourceActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#leadSourceSave").prop("disabled", true);
            const request = ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            });

            request
                .done(function (response) {
                    closeModal($("#leadSourceModal"));
                    toast("success", response.message || (isEdit ? "Lead source updated." : "Lead source created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save lead sources.");
                    } else {
                        toast("error", "Unable to save the lead source.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeadSource").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    closeModal($("#deleteLeadSourceModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Lead source deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete lead sources.");
                    } else {
                        toast("error", "Unable to delete the lead source.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];

        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New lead source</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a lead source",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeadSourcesGrid", {
            title: "Lead sources",
            exportFileName: "lead-sources.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Name",
                    flex: 2,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        return params.data
                            ? "<strong>" + CommonGrid.escapeHtml(params.value) + "</strong>"
                            : "";
                    }
                },
                {
                    field: "description",
                    headerName: "Description",
                    flex: 3,
                    minWidth: 240,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 1,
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
