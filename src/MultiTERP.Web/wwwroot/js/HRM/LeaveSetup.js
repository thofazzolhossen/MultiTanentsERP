/* =========================================================
 * HRM Leave Setup
 * Leave types, policies, entitlements, carry-forward and
 * encashment rules.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveSetup.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("leaveSetupPage");
        if (!page) {
            return;
        }

        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;

        let lookups = null;
        let lookupsPromise = null;
        let pendingDelete = null;
        const grids = {};
        const $filterForm = $("#leaveSetupFilterForm");

        function loadLookups() {
            if (lookups) {
                return Promise.resolve(lookups);
            }
            if (!lookupsPromise) {
                lookupsPromise = new Promise(function (resolve) {
                    ajax({ url: page.querySelector("#LeaveTypeGrid").dataset.lookupsUrl, method: "GET" })
                        .done(function (data) {
                            lookups = data || {};
                            resolve(lookups);
                        })
                        .fail(function () {
                            lookupsPromise = null;
                            toast("error", "Failed to load leave options.");
                            resolve(null);
                        });
                });
            }
            return lookupsPromise;
        }

        function employeeItems() {
            return ((lookups && lookups.employees) || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
        }

        function typeItems() {
            return ((lookups && lookups.leaveTypes) || []).map(function (t) {
                return { id: t.id, name: t.name + (t.code ? " (" + t.code + ")" : "") };
            });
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

        function fillEntitlementSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveEntitlementEmployee"), employeeItems(), "Select employee");
            App.fillSelect($("#leaveEntitlementType"), typeItems(), "Select leave type");
        }

        function fillPolicyTypes() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leavePolicyLeaveType"), typeItems(), "Select leave type");
        }

        $("[data-leave-tab]").on("click", function () {
            const tab = $(this).data("leave-tab");
            $("[data-leave-tab]").removeClass("is-active");
            $(this).addClass("is-active");
            $("[data-leave-panel]").prop("hidden", true);
            $('[data-leave-panel="' + tab + '"]').prop("hidden", false);
            if (grids[tab]) {
                grids[tab].refresh();
                if (grids[tab].gridApi && typeof grids[tab].gridApi.sizeColumnsToFit === "function") {
                    window.setTimeout(function () {
                        if (grids[tab] && grids[tab].gridApi) {
                            grids[tab].gridApi.sizeColumnsToFit();
                        }
                    }, 0);
                }
            }
        });

        /* ---------------- Leave Type ---------------- */

        function resetTypeForm() {
            document.getElementById("leaveTypeForm").reset();
            $("#leaveTypeId").val("");
            $("#leaveTypeIsPaid").prop("checked", true);
            $("#leaveTypeAllowsHalfDay").prop("checked", true);
            $("#leaveTypeIsActive").prop("checked", true);
            $("#leaveTypeRequiresDocument").prop("checked", false);
            $("#leaveTypeEntitlement").val("12");
            App.clearFormErrors("#leaveTypeForm");
        }

        function openTypeModal(data) {
            resetTypeForm();
            if (data) {
                $("#leaveTypeId").val(data.id);
                $("#leaveTypeName").val(data.name || "");
                $("#leaveTypeCode").val(data.code || "");
                $("#leaveTypeEntitlement").val(data.annualEntitlementDays);
                $("#leaveTypeIsPaid").prop("checked", data.isPaid === true);
                $("#leaveTypeAllowsHalfDay").prop("checked", data.allowsHalfDay === true);
                $("#leaveTypeRequiresDocument").prop("checked", data.requiresDocument === true);
                $("#leaveTypeIsActive").prop("checked", data.isActive === true);
                $("#leaveTypeDescription").val(data.description || "");
                $("#leaveTypeModalTitle").text("Edit leave type");
            } else {
                $("#leaveTypeModalTitle").text("New leave type");
            }
            if (window.HrmOrgScope) {
                if (data) {
                    window.HrmOrgScope.setFormScope($("#leaveTypeForm"), data);
                } else {
                    window.HrmOrgScope.clearFormScope($("#leaveTypeForm"));
                }
            }
            App.openModal($("#leaveTypeModal"));
        }

        $("#leaveTypeForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#leaveTypeForm");
            const id = $("#leaveTypeId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#leaveTypeName").val(),
                Code: $("#leaveTypeCode").val(),
                Description: $("#leaveTypeDescription").val(),
                AnnualEntitlementDays: $("#leaveTypeEntitlement").val() || 0,
                IsPaid: $("#leaveTypeIsPaid").prop("checked"),
                AllowsHalfDay: $("#leaveTypeAllowsHalfDay").prop("checked"),
                RequiresDocument: $("#leaveTypeRequiresDocument").prop("checked"),
                IsActive: $("#leaveTypeIsActive").prop("checked"),
                __RequestVerificationToken: antiForgeryToken
            };
            const $button = $("#leaveTypeSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl($("#LeaveTypeGrid").data("updateUrl"), id) : $("#LeaveTypeGrid").data("createUrl"),
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveTypeModal"));
                    toast("success", response.message || "Leave type saved.");
                    if (grids.types) {
                        grids.types.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#leaveTypeForm");
                    } else {
                        toast("error", "Unable to save the leave type.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        /* ---------------- Leave Policy ---------------- */

        function resetPolicyForm() {
            document.getElementById("leavePolicyForm").reset();
            $("#leavePolicyId").val("");
            setDateValue("#leavePolicyEffectiveFrom", App.localTodayIso());
            $("#leavePolicyEntitlement").val("12");
            $("#leavePolicyMaxConsecutive").val("0");
            $("#leavePolicyApprovalLevels").val("1");
            $("#leavePolicyAllowsHalfDay").prop("checked", true);
            $("#leavePolicyIsActive").prop("checked", true);
            $("#leavePolicyRequiresDocument").prop("checked", false);
            $("#leavePolicyIsDefault").prop("checked", false);
            $("#leavePolicyCarryForwardEnabled").prop("checked", false);
            $("#leavePolicyMaxCarryForward").val("0");
            $("#leavePolicyCarryForwardExpiry").val("0");
            $("#leavePolicyEncashmentEnabled").prop("checked", false);
            $("#leavePolicyMaxEncashment").val("0");
            $("#leavePolicyMinimumBalance").val("0");
            setSelectValue("#leavePolicyLeaveType", "");
            App.clearFormErrors("#leavePolicyForm");
        }

        function openPolicyModal(data) {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetPolicyForm();
                fillPolicyTypes();
                if (data) {
                    $("#leavePolicyId").val(data.id);
                    $("#leavePolicyName").val(data.name || "");
                    $("#leavePolicyCode").val(data.code || "");
                    setSelectValue("#leavePolicyLeaveType", data.leaveTypeId);
                    setDateValue("#leavePolicyEffectiveFrom", App.isoDate(data.effectiveFrom));
                    $("#leavePolicyEntitlement").val(data.annualEntitlementDays);
                    $("#leavePolicyMaxConsecutive").val(data.maxConsecutiveDays);
                    $("#leavePolicyApprovalLevels").val(data.approvalLevels);
                    $("#leavePolicyAllowsHalfDay").prop("checked", data.allowsHalfDay === true);
                    $("#leavePolicyRequiresDocument").prop("checked", data.requiresDocument === true);
                    $("#leavePolicyIsDefault").prop("checked", data.isDefault === true);
                    $("#leavePolicyIsActive").prop("checked", data.isActive === true);
                    $("#leavePolicyCarryForwardEnabled").prop("checked", data.carryForwardEnabled === true);
                    $("#leavePolicyMaxCarryForward").val(data.maxCarryForwardDays);
                    $("#leavePolicyCarryForwardExpiry").val(data.carryForwardExpiryMonths);
                    $("#leavePolicyEncashmentEnabled").prop("checked", data.encashmentEnabled === true);
                    $("#leavePolicyMaxEncashment").val(data.maxEncashmentDays);
                    $("#leavePolicyMinimumBalance").val(data.minimumBalanceAfterEncashment);
                    $("#leavePolicyDescription").val(data.description || "");
                    $("#leavePolicyModalTitle").text("Edit leave policy");
                } else {
                    $("#leavePolicyModalTitle").text("New leave policy");
                }
                if (window.HrmOrgScope) {
                    if (data) {
                        window.HrmOrgScope.setFormScope($("#leavePolicyForm"), data);
                    } else {
                        window.HrmOrgScope.clearFormScope($("#leavePolicyForm"));
                    }
                }
                App.openModal($("#leavePolicyModal"));
            });
        }

        $("#leavePolicyForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#leavePolicyForm");
            const id = $("#leavePolicyId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#leavePolicyName").val(),
                Code: $("#leavePolicyCode").val(),
                LeaveTypeId: $("#leavePolicyLeaveType").val(),
                EffectiveFrom: $("#leavePolicyEffectiveFrom").val(),
                AnnualEntitlementDays: $("#leavePolicyEntitlement").val() || 0,
                MaxConsecutiveDays: $("#leavePolicyMaxConsecutive").val() || 0,
                AllowsHalfDay: $("#leavePolicyAllowsHalfDay").prop("checked"),
                RequiresDocument: $("#leavePolicyRequiresDocument").prop("checked"),
                ApprovalLevels: $("#leavePolicyApprovalLevels").val() || 1,
                CarryForwardEnabled: $("#leavePolicyCarryForwardEnabled").prop("checked"),
                MaxCarryForwardDays: $("#leavePolicyMaxCarryForward").val() || 0,
                CarryForwardExpiryMonths: $("#leavePolicyCarryForwardExpiry").val() || 0,
                EncashmentEnabled: $("#leavePolicyEncashmentEnabled").prop("checked"),
                MaxEncashmentDays: $("#leavePolicyMaxEncashment").val() || 0,
                MinimumBalanceAfterEncashment: $("#leavePolicyMinimumBalance").val() || 0,
                IsDefault: $("#leavePolicyIsDefault").prop("checked"),
                IsActive: $("#leavePolicyIsActive").prop("checked"),
                Description: $("#leavePolicyDescription").val(),
                __RequestVerificationToken: antiForgeryToken
            };
            const $button = $("#leavePolicySave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl($("#LeavePolicyGrid").data("updateUrl"), id) : $("#LeavePolicyGrid").data("createUrl"),
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leavePolicyModal"));
                    toast("success", response.message || "Leave policy saved.");
                    if (grids.policies) {
                        grids.policies.refresh();
                    }
                    if (grids.carryforward) {
                        grids.carryforward.refresh();
                    }
                    if (grids.encashment) {
                        grids.encashment.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#leavePolicyForm");
                    } else {
                        toast("error", "Unable to save the leave policy.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        /* ---------------- Leave Entitlement ---------------- */

        function resetEntitlementForm() {
            document.getElementById("leaveEntitlementForm").reset();
            $("#leaveEntitlementId").val("");
            const currentYear = new Date().getFullYear();
            $("#leaveEntitlementYear").val(String(currentYear));
            $("#leaveEntitlementDays").val("0");
            setSelectValue("#leaveEntitlementEmployee", "");
            setSelectValue("#leaveEntitlementType", "");
            App.clearFormErrors("#leaveEntitlementForm");
        }

        function openEntitlementModal(data) {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetEntitlementForm();
                fillEntitlementSelects();
                if (data) {
                    $("#leaveEntitlementId").val(data.id);
                    setSelectValue("#leaveEntitlementEmployee", data.employeeId);
                    setSelectValue("#leaveEntitlementType", data.leaveTypeId);
                    $("#leaveEntitlementYear").val(data.leaveYear);
                    $("#leaveEntitlementDays").val(data.entitledDays);
                    $("#leaveEntitlementRemarks").val(data.remarks || "");
                    $("#leaveEntitlementModalTitle").text("Edit leave entitlement");
                } else {
                    $("#leaveEntitlementModalTitle").text("New leave entitlement");
                }
                if (window.HrmOrgScope) {
                    if (data) {
                        window.HrmOrgScope.setFormScope($("#leaveEntitlementForm"), data);
                    } else {
                        window.HrmOrgScope.clearFormScope($("#leaveEntitlementForm"));
                    }
                }
                App.openModal($("#leaveEntitlementModal"));
            });
        }

        $("#leaveEntitlementForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#leaveEntitlementForm");
            const id = $("#leaveEntitlementId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#leaveEntitlementEmployee").val(),
                LeaveTypeId: $("#leaveEntitlementType").val(),
                LeaveYear: $("#leaveEntitlementYear").val() || 0,
                EntitledDays: $("#leaveEntitlementDays").val() || 0,
                Remarks: $("#leaveEntitlementRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };
            const $button = $("#leaveEntitlementSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl($("#LeaveEntitlementGrid").data("updateUrl"), id) : $("#LeaveEntitlementGrid").data("createUrl"),
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveEntitlementModal"));
                    toast("success", response.message || "Leave entitlement saved.");
                    if (grids.entitlements) {
                        grids.entitlements.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#leaveEntitlementForm");
                    } else {
                        toast("error", "Unable to save the leave entitlement.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $filterForm.on("submit", function (event) {
            event.preventDefault();
            Object.keys(grids).forEach(function (key) {
                if (grids[key]) {
                    grids[key].refresh();
                }
            });
        });

        $filterForm.on("globalfilter:reset", function () {
            Object.keys(grids).forEach(function (key) {
                if (grids[key]) {
                    grids[key].refresh();
                }
            });
        });

        

        /* ---------------- Shared delete ---------------- */

        function openDeleteModal(config, data, grid, name) {
            pendingDelete = {
                url: makeUrl(config.deleteUrl, data.id),
                grid: grid,
                name: name
            };
            $("#leaveSetupDeleteName").text(name);
            $("#leaveSetupDeleteError").prop("hidden", true).text("");
            App.openModal($("#leaveSetupDeleteModal"));
        }

        $("#confirmLeaveSetupDelete").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#leaveSetupDeleteError").prop("hidden", true).text("");
            ajax({
                url: target.url,
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#leaveSetupDeleteModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Record deleted.");
                    if (target.grid) {
                        target.grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#leaveSetupDeleteError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else {
                        toast("error", "Unable to delete the record.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        function actionColumn(canUpdate, canDelete, onEdit, onDelete) {
            return {
                headerName: "Actions",
                flex: 0.7,
                minWidth: 105,
                filter: false,
                sortable: false,
                resizable: false,
                cellRenderer: function (params) {
                    if (!params.data) {
                        return "";
                    }
                    if (!canUpdate && !canDelete) {
                        return '<span class="muted">-</span>';
                    }
                    const wrap = document.createElement("div");
                    wrap.className = "cg-row-actions";
                    if (canUpdate) {
                        const editButton = document.createElement("button");
                        editButton.type = "button";
                        editButton.className = "icon-btn icon-btn-edit";
                        editButton.innerHTML = icons.edit;
                        editButton.addEventListener("click", function () { onEdit(params.data, params); });
                        wrap.appendChild(editButton);
                    }
                    if (canDelete) {
                        const deleteButton = document.createElement("button");
                        deleteButton.type = "button";
                        deleteButton.className = "icon-btn icon-btn-delete";
                        deleteButton.innerHTML = icons.trash;
                        deleteButton.addEventListener("click", function () { onDelete(params.data, params); });
                        wrap.appendChild(deleteButton);
                    }
                    return wrap;
                }
            };
        }

        /* ---------------- Grids ---------------- */

        const typeGridElement = document.getElementById("LeaveTypeGrid");
        const typeConfig = typeGridElement.dataset;
        const typeCanCreate = typeConfig.canCreate === "true";
        const typeCanUpdate = typeConfig.canUpdate === "true";
        const typeCanDelete = typeConfig.canDelete === "true";

        grids.types = window.initGrid("LeaveTypeGrid", {
            title: "Leave Types",
            exportFileName: "leave-types.csv",
            rowData: function () {
                return ajax({ url: typeConfig.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () { toast("error", "Failed to load leave types."); });
            },
            buttons: typeCanCreate ? [{
                html: icons.add + "<span>New leave type</span>",
                className: "cg-btn cg-btn-primary",
                onClick: function () { openTypeModal(null); }
            }] : [],
            columnDefs: [
                { field: "name", headerName: "Name", flex: 1.4, minWidth: 160 },
                { field: "code", headerName: "Code", flex: 0.7, minWidth: 90 },
                {
                    field: "annualEntitlementDays", headerName: "Annual entitlement", flex: 0.9, minWidth: 130,
                    valueFormatter: function (p) { return App.formatQty(p.value) + " day(s)"; }
                },
                {
                    field: "isPaid", headerName: "Paid", flex: 0.5, minWidth: 75,
                    cellRenderer: function (p) { return p.data ? App.boolBadge(p.data.isPaid, "Paid", "Unpaid") : ""; }
                },
                {
                    field: "allowsHalfDay", headerName: "Half day", flex: 0.6, minWidth: 85,
                    cellRenderer: function (p) { return p.data ? App.boolBadge(p.data.allowsHalfDay, "Allowed", "Not allowed") : ""; }
                },
                {
                    field: "requiresDocument", headerName: "Document", flex: 0.75, minWidth: 100,
                    cellRenderer: function (p) { return p.data ? App.boolBadge(p.data.requiresDocument, "Required", "Optional") : ""; }
                },
                {
                    field: "isActive", headerName: "Status", flex: 0.65, minWidth: 85,
                    cellRenderer: function (p) {
                        return p.data ? App.toneBadge(p.data.isActive ? "Active" : "Inactive", p.data.isActive ? "success" : "muted") : "";
                    }
                },
                actionColumn(typeCanUpdate, typeCanDelete,
                    function (data) { openTypeModal(data); },
                    function (data) { openDeleteModal(typeConfig, data, grids.types, data.name); })
            ]
        });

        const policyGridElement = document.getElementById("LeavePolicyGrid");
        const policyConfig = policyGridElement.dataset;
        const policyCanCreate = policyConfig.canCreate === "true";
        const policyCanUpdate = policyConfig.canUpdate === "true";
        const policyCanDelete = policyConfig.canDelete === "true";

        grids.policies = window.initGrid("LeavePolicyGrid", {
            title: "Leave Policies",
            exportFileName: "leave-policies.csv",
            rowData: function () {
                return ajax({ url: policyConfig.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () { toast("error", "Failed to load leave policies."); });
            },
            buttons: policyCanCreate ? [{
                html: icons.add + "<span>New leave policy</span>",
                className: "cg-btn cg-btn-primary",
                onClick: function () { openPolicyModal(null); }
            }] : [],
            columnDefs: [
                { field: "name", headerName: "Policy", flex: 1.3, minWidth: 150 },
                { field: "code", headerName: "Code", flex: 0.65, minWidth: 85 },
                { field: "leaveTypeName", headerName: "Leave type", flex: 1, minWidth: 120 },
                {
                    field: "effectiveFrom", headerName: "Effective from", flex: 0.85, minWidth: 115,
                    valueFormatter: function (p) { return App.formatDate(p.value); }
                },
                {
                    field: "approvalLevels", headerName: "Levels", flex: 0.55, minWidth: 75,
                    valueFormatter: function (p) { return String(Number(p.value) || 0); }
                },
                {
                    field: "carryForwardEnabled", headerName: "Carry forward", flex: 0.8, minWidth: 105,
                    valueFormatter: function (p) {
                        return p.data && p.data.carryForwardEnabled
                            ? App.formatQty(p.data.maxCarryForwardDays) + " day(s)"
                            : "Disabled";
                    }
                },
                {
                    field: "encashmentEnabled", headerName: "Encashment", flex: 0.8, minWidth: 105,
                    valueFormatter: function (p) {
                        return p.data && p.data.encashmentEnabled
                            ? App.formatQty(p.data.maxEncashmentDays) + " day(s)"
                            : "Disabled";
                    }
                },
                {
                    field: "isActive", headerName: "Status", flex: 0.65, minWidth: 85,
                    cellRenderer: function (p) {
                        return p.data ? App.toneBadge(p.data.isActive ? "Active" : "Inactive", p.data.isActive ? "success" : "muted") : "";
                    }
                },
                actionColumn(policyCanUpdate, policyCanDelete,
                    function (data) { openPolicyModal(data); },
                    function (data) { openDeleteModal(policyConfig, data, grids.policies, data.name); })
            ]
        });

        const entitlementGridElement = document.getElementById("LeaveEntitlementGrid");
        const entitlementConfig = entitlementGridElement.dataset;
        const entitlementCanCreate = entitlementConfig.canCreate === "true";
        const entitlementCanUpdate = entitlementConfig.canUpdate === "true";
        const entitlementCanDelete = entitlementConfig.canDelete === "true";

        grids.entitlements = window.initGrid("LeaveEntitlementGrid", {
            title: "Leave Entitlements",
            exportFileName: "leave-entitlements.csv",
            rowData: function () {
                return ajax({ url: entitlementConfig.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () { toast("error", "Failed to load leave entitlements."); });
            },
            buttons: entitlementCanCreate ? [{
                html: icons.add + "<span>New entitlement</span>",
                className: "cg-btn cg-btn-primary",
                onClick: function () { openEntitlementModal(null); }
            }] : [],
            columnDefs: [
                {
                    field: "employeeName", headerName: "Employee", flex: 1.4, minWidth: 170,
                    cellRenderer: function (p) {
                        return p.data
                            ? "<strong>" + App.escapeHtml(p.data.employeeName) + "</strong>" +
                              (p.data.employeeNo ? '<div class="muted">' + App.escapeHtml(p.data.employeeNo) + "</div>" : "")
                            : "";
                    }
                },
                { field: "leaveTypeName", headerName: "Leave type", flex: 0.9, minWidth: 115 },
                { field: "leaveYear", headerName: "Year", flex: 0.5, minWidth: 70 },
                {
                    field: "entitledDays", headerName: "Entitled days", flex: 0.75, minWidth: 105,
                    valueFormatter: function (p) { return App.formatQty(p.value); }
                },
                {
                    field: "remarks", headerName: "Remarks", flex: 1.4, minWidth: 150,
                    valueFormatter: function (p) { return p.value || "-"; }
                },
                actionColumn(entitlementCanUpdate, entitlementCanDelete,
                    function (data) { openEntitlementModal(data); },
                    function (data) {
                        openDeleteModal(entitlementConfig, data, grids.entitlements,
                            data.employeeName + " - " + data.leaveTypeName + " (" + data.leaveYear + ")");
                    })
            ]
        });

        const carryGridElement = document.getElementById("LeaveCarryForwardGrid");
        const carryConfig = carryGridElement.dataset;
        grids.carryforward = window.initGrid("LeaveCarryForwardGrid", {
            title: "Carry Forward Rules",
            exportFileName: "leave-carry-forward-rules.csv",
            rowData: function () {
                return ajax({ url: carryConfig.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () { toast("error", "Failed to load carry-forward rules."); });
            },
            columnDefs: [
                { field: "name", headerName: "Policy", flex: 1.3, minWidth: 150 },
                { field: "leaveTypeName", headerName: "Leave type", flex: 1, minWidth: 120 },
                {
                    field: "carryForwardEnabled", headerName: "Carry forward", flex: 0.8, minWidth: 105,
                    cellRenderer: function (p) {
                        return p.data ? App.boolBadge(p.data.carryForwardEnabled, "Enabled", "Disabled") : "";
                    }
                },
                {
                    field: "maxCarryForwardDays", headerName: "Max days", flex: 0.75, minWidth: 100,
                    valueFormatter: function (p) { return App.formatQty(p.value); }
                },
                {
                    field: "carryForwardExpiryMonths", headerName: "Expiry (months)", flex: 0.8, minWidth: 115,
                    valueFormatter: function (p) { return String(Number(p.value) || 0); }
                }
            ]
        });

        const encashGridElement = document.getElementById("LeaveEncashmentGrid");
        const encashConfig = encashGridElement.dataset;
        grids.encashment = window.initGrid("LeaveEncashmentGrid", {
            title: "Encashment Rules",
            exportFileName: "leave-encashment-rules.csv",
            rowData: function () {
                return ajax({ url: encashConfig.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () { toast("error", "Failed to load encashment rules."); });
            },
            columnDefs: [
                { field: "name", headerName: "Policy", flex: 1.3, minWidth: 150 },
                { field: "leaveTypeName", headerName: "Leave type", flex: 1, minWidth: 120 },
                {
                    field: "encashmentEnabled", headerName: "Encashment", flex: 0.8, minWidth: 105,
                    cellRenderer: function (p) {
                        return p.data ? App.boolBadge(p.data.encashmentEnabled, "Enabled", "Disabled") : "";
                    }
                },
                {
                    field: "maxEncashmentDays", headerName: "Max days", flex: 0.75, minWidth: 100,
                    valueFormatter: function (p) { return App.formatQty(p.value); }
                },
                {
                    field: "minimumBalanceAfterEncashment", headerName: "Min balance after", flex: 0.85, minWidth: 120,
                    valueFormatter: function (p) { return App.formatQty(p.value); }
                }
            ]
        });

        loadLookups().then(function () {
            fillEntitlementSelects();
        });
        window.GlobalFilter.loadLookups($filterForm);
    });
})(window.jQuery);