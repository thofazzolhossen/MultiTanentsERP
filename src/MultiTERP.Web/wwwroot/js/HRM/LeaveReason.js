/* =========================================================
 * HRM Leave Reason
 * Standalone CRUD page using shared App/grid helpers.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveReason.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveReasonGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const $filterForm = $("#leaveReasonFilterForm");
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;
        const formSelector = "#leaveReasonForm";

        let grid = null;

        $filterForm.on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $filterForm.on("globalfilter:reset", function () {
            if (grid) {
                grid.refresh();
            }
        });
        let pendingDelete = null;

        function resetForm() {
            document.getElementById("leaveReasonForm").reset();
            $("#leaveReasonId").val("");
            $("#leaveReasonRequiresDetails").prop("checked", false);
            $("#leaveReasonIsActive").prop("checked", true);
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            resetForm();
            $("#leaveReasonModalTitle").text("New leave reason");
            $("#leaveReasonSave").text("Create reason");
            App.openModal($("#leaveReasonModal"));
        }

        function openEditModal(data) {
            if (!data) {
                return;
            }
            resetForm();
            $("#leaveReasonModalTitle").text("Edit leave reason");
            $("#leaveReasonSave").text("Save changes");
            $("#leaveReasonId").val(data.id);
            $("#leaveReasonName").val(data.name || "");
            $("#leaveReasonCode").val(data.code || "");
            $("#leaveReasonDescription").val(data.description || "");
            $("#leaveReasonRequiresDetails").prop("checked", data.requiresDetails === true);
            $("#leaveReasonIsActive").prop("checked", data.isActive === true);
            App.openModal($("#leaveReasonModal"));
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            $("#deleteLeaveReasonName").text(data.name || "this leave reason");
            $("#deleteLeaveReasonError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveReasonModal"));
        }

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);

            const id = $("#leaveReasonId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#leaveReasonName").val(),
                Code: $("#leaveReasonCode").val(),
                RequiresDetails: $("#leaveReasonRequiresDetails").is(":checked"),
                Description: $("#leaveReasonDescription").val(),
                IsActive: $("#leaveReasonIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leaveReasonSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveReasonModal"));
                    toast("success", response.message || (isEdit ? "Leave reason updated." : "Leave reason created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save leave reasons.");
                    } else {
                        toast("error", "Unable to save the leave reason.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveReason").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveReasonError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveReasonModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Leave reason deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveReasonError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete leave reasons.");
                    } else {
                        toast("error", "Unable to delete the leave reason.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New reason</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a leave reason",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeaveReasonGrid", {
            title: "Leave Reasons",
            exportFileName: "leave-reasons.csv",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () {
                        toast("error", "Failed to load leave reasons.");
                    });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Reason",
                    flex: 1.5,
                    minWidth: 160,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const desc = params.data.description
                            ? '<div class="muted">' + App.escapeHtml(params.data.description) + "</div>"
                            : "";
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>" + desc;
                    }
                },
                { field: "code", headerName: "Code", flex: 0.7, minWidth: 90 },
                {
                    field: "requiresDetails",
                    headerName: "Details",
                    flex: 0.8,
                    minWidth: 110,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.boolBadge(params.data.requiresDetails, "Required", "Optional") : "";
                    }
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 0.7,
                    minWidth: 90,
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
                    nameGetter: function (data) { return data.name || "leave reason"; }
                })
            ]
        });

        window.GlobalFilter.loadLookups($filterForm);
    });
})(window.jQuery);