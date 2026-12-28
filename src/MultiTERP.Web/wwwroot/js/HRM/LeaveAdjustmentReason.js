/* =========================================================
 * HRM Leave Adjustment Reason
 * Standalone CRUD page using shared App/grid helpers.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveAdjustmentReason.js requires jQuery.");
        return;
    }

    function typeLabel(type) {
        const labels = { Add: "Add", Deduct: "Deduct", Both: "Add / Deduct" };
        return labels[type] || type || "-";
    }

    function typeTone(type) {
        if (type === "Add") {
            return "success";
        }
        if (type === "Deduct") {
            return "danger";
        }
        return "info";
    }

    $(function () {
        const gridElement = document.getElementById("LeaveAdjustmentReasonGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const $filterForm = $("#leaveAdjustmentReasonFilterForm");
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;
        const formSelector = "#leaveAdjustmentReasonForm";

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
            document.getElementById("leaveAdjustmentReasonForm").reset();
            $("#leaveAdjustmentReasonId").val("");
            $("#leaveAdjustmentReasonType").val("Both");
            $("#leaveAdjustmentReasonRequiresDetails").prop("checked", false);
            $("#leaveAdjustmentReasonIsActive").prop("checked", true);
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            resetForm();
            $("#leaveAdjustmentReasonModalTitle").text("New adjustment reason");
            $("#leaveAdjustmentReasonSave").text("Create reason");
            App.openModal($("#leaveAdjustmentReasonModal"));
        }

        function openEditModal(data) {
            if (!data) {
                return;
            }
            resetForm();
            $("#leaveAdjustmentReasonModalTitle").text("Edit adjustment reason");
            $("#leaveAdjustmentReasonSave").text("Save changes");
            $("#leaveAdjustmentReasonId").val(data.id);
            $("#leaveAdjustmentReasonName").val(data.name || "");
            $("#leaveAdjustmentReasonCode").val(data.code || "");
            $("#leaveAdjustmentReasonType").val(data.adjustmentType || "Both");
            $("#leaveAdjustmentReasonDescription").val(data.description || "");
            $("#leaveAdjustmentReasonRequiresDetails").prop("checked", data.requiresDetails === true);
            $("#leaveAdjustmentReasonIsActive").prop("checked", data.isActive === true);
            App.openModal($("#leaveAdjustmentReasonModal"));
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            $("#deleteLeaveAdjustmentReasonName").text(data.name || "this adjustment reason");
            $("#deleteLeaveAdjustmentReasonError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveAdjustmentReasonModal"));
        }

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);

            const id = $("#leaveAdjustmentReasonId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#leaveAdjustmentReasonName").val(),
                Code: $("#leaveAdjustmentReasonCode").val(),
                AdjustmentType: $("#leaveAdjustmentReasonType").val(),
                RequiresDetails: $("#leaveAdjustmentReasonRequiresDetails").is(":checked"),
                Description: $("#leaveAdjustmentReasonDescription").val(),
                IsActive: $("#leaveAdjustmentReasonIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leaveAdjustmentReasonSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveAdjustmentReasonModal"));
                    toast("success", response.message || (isEdit ? "Adjustment reason updated." : "Adjustment reason created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save adjustment reasons.");
                    } else {
                        toast("error", "Unable to save the adjustment reason.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveAdjustmentReason").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveAdjustmentReasonError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveAdjustmentReasonModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Adjustment reason deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveAdjustmentReasonError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete adjustment reasons.");
                    } else {
                        toast("error", "Unable to delete the adjustment reason.");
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
                title: "Create an adjustment reason",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeaveAdjustmentReasonGrid", {
            title: "Adjustment Reasons",
            exportFileName: "leave-adjustment-reasons.csv",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () {
                        toast("error", "Failed to load adjustment reasons.");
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
                    field: "adjustmentType",
                    headerName: "Applies to",
                    flex: 0.75,
                    minWidth: 105,
                    cellRenderer: function (params) {
                        return params.data ? App.toneBadge(typeLabel(params.data.adjustmentType), typeTone(params.data.adjustmentType)) : "";
                    }
                },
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
                    nameGetter: function (data) { return data.name || "adjustment reason"; }
                })
            ]
        });

        window.GlobalFilter.loadLookups($filterForm);
    });
})(window.jQuery);