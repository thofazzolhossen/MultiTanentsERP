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

        const openModal = App.openModal;
        const closeModal = App.closeModal;

        const clearFormErrors = function () {
            App.clearFormErrors("#shiftForm");
        };

        const showFormErrors = function (response) {
            App.showFormErrors(response, "#shiftForm");
        };

        function resetForm() {
            const form = document.getElementById("shiftForm");
            form.reset();
            $("#shiftId").val("");
            $("#shiftIsActive").prop("checked", true);
            clearFormErrors();
        }

        function openCreateModal() {
            resetForm();
            $("#shiftModalTitle").text("New shift");
            $("#shiftSaveText").text("Create shift");
            openModal($("#shiftModal"));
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
            openModal($("#shiftModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteShiftName").text(data.name || "this shift");
            $("#deleteShiftError").prop("hidden", true).text("");
            openModal($("#deleteShiftModal"));
        }

        $("#shiftForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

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
                    closeModal($("#shiftModal"));
                    toast("success", response.message || (isEdit ? "Shift updated." : "Shift created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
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
                    closeModal($("#deleteShiftModal"));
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

                        return "<strong>" + CommonGrid.escapeHtml(params.value) + "</strong>";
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
                        return params.data ? CommonGrid.statusBadge(params.value) : "";
                    }
                },
                {
                    field: "creationTime",
                    headerName: "Created",
                    flex: 1.1,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return CommonGrid.dateTime(params.value);
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.7,
                    minWidth: 110,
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
