/* =========================================================
 * HRM Leave Policy
 * Standalone CRUD page using shared App/grid helpers.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeavePolicy.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeavePolicyGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const $filterForm = $("#leavePolicyFilterForm");
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;
        const formSelector = "#leavePolicyForm";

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
        let lookups = null;
        let lookupsPromise = null;

        function loadLookups() {
            if (lookups) {
                return Promise.resolve(lookups);
            }
            if (!lookupsPromise) {
                lookupsPromise = new Promise(function (resolve) {
                    ajax({ url: config.lookupsUrl, method: "GET" })
                        .done(function (data) {
                            lookups = data || {};
                            resolve(lookups);
                        })
                        .fail(function () {
                            lookupsPromise = null;
                            toast("error", "Failed to load leave types.");
                            resolve(null);
                        });
                });
            }
            return lookupsPromise;
        }

        function typeItems() {
            return ((lookups && lookups.leaveTypes) || []).map(function (t) {
                return { id: t.id, name: t.name + (t.code ? " (" + t.code + ")" : "") };
            });
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leavePolicyLeaveType"), typeItems(), "Select leave type");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

        function resetForm() {
            document.getElementById("leavePolicyForm").reset();
            $("#leavePolicyId").val("");
            setSelectValue("#leavePolicyLeaveType", "");
            setDateValue("#leavePolicyEffectiveFrom", App.localTodayIso());
            $("#leavePolicyAnnualEntitlement").val("12");
            $("#leavePolicyMaxConsecutive").val("0");
            $("#leavePolicyApprovalLevels").val("1");
            $("#leavePolicyAllowsHalfDay").prop("checked", true);
            $("#leavePolicyRequiresDocument").prop("checked", false);
            $("#leavePolicyIsDefault").prop("checked", false);
            $("#leavePolicyIsActive").prop("checked", true);
            $("#leavePolicyCarryForwardEnabled").prop("checked", false);
            $("#leavePolicyMaxCarryForward").val("0");
            $("#leavePolicyCarryExpiry").val("0");
            $("#leavePolicyEncashmentEnabled").prop("checked", false);
            $("#leavePolicyMaxEncashment").val("0");
            $("#leavePolicyMinBalance").val("0");
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#leavePolicyModalTitle").text("New leave policy");
                $("#leavePolicySave").text("Create policy");
                if (window.HrmOrgScope) {
                    window.HrmOrgScope.clearFormScope($("#leavePolicyForm"));
                }
                App.openModal($("#leavePolicyModal"));
            });
        }

        function openEditModal(data) {
            if (!data) {
                return;
            }
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#leavePolicyModalTitle").text("Edit leave policy");
                $("#leavePolicySave").text("Save changes");
                $("#leavePolicyId").val(data.id);
                $("#leavePolicyName").val(data.name || "");
                $("#leavePolicyCode").val(data.code || "");
                setSelectValue("#leavePolicyLeaveType", data.leaveTypeId);
                setDateValue("#leavePolicyEffectiveFrom", App.isoDate(data.effectiveFrom));
                $("#leavePolicyAnnualEntitlement").val(data.annualEntitlementDays);
                $("#leavePolicyMaxConsecutive").val(data.maxConsecutiveDays);
                $("#leavePolicyApprovalLevels").val(data.approvalLevels);
                $("#leavePolicyAllowsHalfDay").prop("checked", data.allowsHalfDay === true);
                $("#leavePolicyRequiresDocument").prop("checked", data.requiresDocument === true);
                $("#leavePolicyIsDefault").prop("checked", data.isDefault === true);
                $("#leavePolicyIsActive").prop("checked", data.isActive === true);
                $("#leavePolicyCarryForwardEnabled").prop("checked", data.carryForwardEnabled === true);
                $("#leavePolicyMaxCarryForward").val(data.maxCarryForwardDays);
                $("#leavePolicyCarryExpiry").val(data.carryForwardExpiryMonths);
                $("#leavePolicyEncashmentEnabled").prop("checked", data.encashmentEnabled === true);
                $("#leavePolicyMaxEncashment").val(data.maxEncashmentDays);
                $("#leavePolicyMinBalance").val(data.minimumBalanceAfterEncashment);
                $("#leavePolicyDescription").val(data.description || "");
                if (window.HrmOrgScope) {
                    window.HrmOrgScope.setFormScope($("#leavePolicyForm"), data);
                }
                App.openModal($("#leavePolicyModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            $("#deleteLeavePolicyName").text(data.name || "this leave policy");
            $("#deleteLeavePolicyError").prop("hidden", true).text("");
            App.openModal($("#deleteLeavePolicyModal"));
        }

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);

            const id = $("#leavePolicyId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#leavePolicyName").val(),
                Code: $("#leavePolicyCode").val(),
                LeaveTypeId: $("#leavePolicyLeaveType").val(),
                EffectiveFrom: $("#leavePolicyEffectiveFrom").val(),
                AnnualEntitlementDays: $("#leavePolicyAnnualEntitlement").val() || 0,
                MaxConsecutiveDays: $("#leavePolicyMaxConsecutive").val() || 0,
                AllowsHalfDay: $("#leavePolicyAllowsHalfDay").is(":checked"),
                RequiresDocument: $("#leavePolicyRequiresDocument").is(":checked"),
                ApprovalLevels: $("#leavePolicyApprovalLevels").val() || 1,
                CarryForwardEnabled: $("#leavePolicyCarryForwardEnabled").is(":checked"),
                MaxCarryForwardDays: $("#leavePolicyMaxCarryForward").val() || 0,
                CarryForwardExpiryMonths: $("#leavePolicyCarryExpiry").val() || 0,
                EncashmentEnabled: $("#leavePolicyEncashmentEnabled").is(":checked"),
                MaxEncashmentDays: $("#leavePolicyMaxEncashment").val() || 0,
                MinimumBalanceAfterEncashment: $("#leavePolicyMinBalance").val() || 0,
                IsDefault: $("#leavePolicyIsDefault").is(":checked"),
                IsActive: $("#leavePolicyIsActive").is(":checked"),
                Description: $("#leavePolicyDescription").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leavePolicySave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leavePolicyModal"));
                    toast("success", response.message || (isEdit ? "Leave policy updated." : "Leave policy created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save leave policies.");
                    } else {
                        toast("error", "Unable to save the leave policy.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeavePolicy").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeavePolicyError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeavePolicyModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Leave policy deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeavePolicyError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete leave policies.");
                    } else {
                        toast("error", "Unable to delete the leave policy.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New policy</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a leave policy",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeavePolicyGrid", {
            title: "Leave Policies",
            exportFileName: "leave-policies.csv",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () {
                        toast("error", "Failed to load leave policies.");
                    });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Policy",
                    flex: 1.5,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const badge = params.data.isDefault
                            ? ' <span class="badge badge-info">Default</span>'
                            : "";
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>" + badge +
                            '<div class="muted">' + App.escapeHtml(params.data.code || "") + "</div>";
                    }
                },
                { field: "leaveTypeName", headerName: "Leave type", flex: 1, minWidth: 130 },
                {
                    field: "effectiveFrom",
                    headerName: "Effective from",
                    flex: 0.8,
                    minWidth: 110,
                    valueFormatter: function (params) { return App.formatDate(params.value); }
                },
                {
                    field: "annualEntitlementDays",
                    headerName: "Entitlement",
                    flex: 0.75,
                    minWidth: 100,
                    valueFormatter: function (params) { return App.formatQty(params.value) + " day(s)"; }
                },
                {
                    field: "approvalLevels",
                    headerName: "Levels",
                    flex: 0.55,
                    minWidth: 75
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 0.65,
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
                    nameGetter: function (data) { return data.name || "leave policy"; }
                })
            ]
        });

        window.GlobalFilter.loadLookups($filterForm);
    });
})(window.jQuery);