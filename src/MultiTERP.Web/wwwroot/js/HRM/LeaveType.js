/* =========================================================
 * HRM Leave Type
 * Standalone CRUD page using shared App/grid helpers.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveType.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveTypeGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const $filterForm = $("#leaveTypeFilterForm");
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;
        const formSelector = "#leaveTypeForm";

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
            document.getElementById("leaveTypeForm").reset();
            $("#leaveTypeId").val("");
            $("#leaveTypeAnnualEntitlement").val("12");
            $("#leaveTypeIsPaid").prop("checked", true);
            $("#leaveTypeRequiresDocument").prop("checked", false);
            $("#leaveTypeAllowsHalfDay").prop("checked", true);
            $("#leaveTypeIsActive").prop("checked", true);
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            resetForm();
            $("#leaveTypeModalTitle").text("New leave type");
            $("#leaveTypeSave").text("Create leave type");
            if (window.HrmOrgScope) {
                window.HrmOrgScope.clearFormScope($("#leaveTypeForm"));
            }
            App.openModal($("#leaveTypeModal"));
        }

        function openEditModal(data) {
            if (!data) {
                return;
            }
            resetForm();
            $("#leaveTypeModalTitle").text("Edit leave type");
            $("#leaveTypeSave").text("Save changes");
            $("#leaveTypeId").val(data.id);
            $("#leaveTypeName").val(data.name || "");
            $("#leaveTypeCode").val(data.code || "");
            $("#leaveTypeAnnualEntitlement").val(data.annualEntitlementDays);
            $("#leaveTypeDescription").val(data.description || "");
            $("#leaveTypeIsPaid").prop("checked", data.isPaid === true);
            $("#leaveTypeRequiresDocument").prop("checked", data.requiresDocument === true);
            $("#leaveTypeAllowsHalfDay").prop("checked", data.allowsHalfDay === true);
            $("#leaveTypeIsActive").prop("checked", data.isActive === true);
            if (window.HrmOrgScope) {
                window.HrmOrgScope.setFormScope($("#leaveTypeForm"), data);
            }
            App.openModal($("#leaveTypeModal"));
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            $("#deleteLeaveTypeName").text(data.name || "this leave type");
            $("#deleteLeaveTypeError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveTypeModal"));
        }

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);

            const id = $("#leaveTypeId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#leaveTypeName").val(),
                Code: $("#leaveTypeCode").val(),
                AnnualEntitlementDays: $("#leaveTypeAnnualEntitlement").val() || 0,
                Description: $("#leaveTypeDescription").val(),
                IsPaid: $("#leaveTypeIsPaid").is(":checked"),
                RequiresDocument: $("#leaveTypeRequiresDocument").is(":checked"),
                AllowsHalfDay: $("#leaveTypeAllowsHalfDay").is(":checked"),
                IsActive: $("#leaveTypeIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leaveTypeSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveTypeModal"));
                    toast("success", response.message || (isEdit ? "Leave type updated." : "Leave type created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save leave types.");
                    } else {
                        toast("error", "Unable to save the leave type.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveType").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveTypeError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveTypeModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Leave type deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveTypeError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete leave types.");
                    } else {
                        toast("error", "Unable to delete the leave type.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New leave type</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a leave type",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeaveTypeGrid", {
            title: "Leave Types",
            exportFileName: "leave-types.csv",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () {
                        toast("error", "Failed to load leave types.");
                    });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Leave type",
                    flex: 1.5,
                    minWidth: 170,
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
                    field: "annualEntitlementDays",
                    headerName: "Entitlement",
                    flex: 0.8,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return App.formatQty(params.value) + " day(s)";
                    }
                },
                {
                    field: "isPaid",
                    headerName: "Paid",
                    flex: 0.6,
                    minWidth: 85,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.boolBadge(params.data.isPaid, "Paid", "Unpaid") : "";
                    }
                },
                {
                    field: "requiresDocument",
                    headerName: "Document",
                    flex: 0.7,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.boolBadge(params.data.requiresDocument, "Required", "Optional") : "";
                    }
                },
                {
                    field: "allowsHalfDay",
                    headerName: "Half-day",
                    flex: 0.7,
                    minWidth: 95,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.boolBadge(params.data.allowsHalfDay, "Allowed", "Not allowed") : "";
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
                    nameGetter: function (data) { return data.name || "leave type"; }
                })
            ]
        });

        window.GlobalFilter.loadLookups($filterForm);
    });
})(window.jQuery);