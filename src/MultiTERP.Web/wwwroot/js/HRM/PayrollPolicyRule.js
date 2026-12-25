/* =========================================================
 * HRM Payroll Policy & Rules
 * Policy rule master for working days, late, overtime, tax and PF.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("PayrollPolicyRuleGrid");
        if (!gridElement) { return; }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;
        const formSelector = "#payrollPolicyForm";

        let grid = null;
        let pendingDelete = null;
        let lookups = null;
        let lookupsPromise = null;

        function loadLookups() {
            if (lookups) { return Promise.resolve(lookups); }
            if (!lookupsPromise) {
                lookupsPromise = new Promise(function (resolve) {
                    ajax({ url: config.lookupsUrl, method: "GET" })
                        .done(function (data) { lookups = data || {}; resolve(lookups); })
                        .fail(function () {
                            lookupsPromise = null;
                            toast("error", "Failed to load payroll options.");
                            resolve(null);
                        });
                });
            }
            return lookupsPromise;
        }

        function fillModalSelects() {
            if (!lookups) { return; }
            const branches = (lookups.branches || []).map(function (x) { return { id: x.id, name: x.name + (x.code ? " (" + x.code + ")" : "") }; });
            App.fillSelect($("#payrollPolicyBranch"), branches, "All companies");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); }
        }

        function resetForm() {
            document.getElementById("payrollPolicyForm").reset();
            $("#payrollPolicyId").val("");
            $("#payrollPolicyEffectiveFrom").val(new Date().toISOString().slice(0, 10));
            $("#payrollPolicyWorkingDays").val("26");
            $("#payrollPolicyWorkingHours").val("8");
            $("#payrollPolicyLateGrace").val("10");
            $("#payrollPolicyAllowedLate").val("3");
            $("#payrollPolicyLateAmount").val("0");
            $("#payrollPolicyOvertimeMultiplier").val("1.5");
            $("#payrollPolicyTaxPercent").val("0");
            $("#payrollPolicyPfEmployee").val("0");
            $("#payrollPolicyPfEmployer").val("0");
            $("#payrollPolicyRoundOff").val("None");
            $("#payrollPolicyAttendance").prop("checked", true);
            $("#payrollPolicyAbsentDeduction").prop("checked", true);
            $("#payrollPolicyOvertime").prop("checked", true);
            $("#payrollPolicyBonusIncluded").prop("checked", true);
            $("#payrollPolicyIsActive").prop("checked", true);
            setSelectValue("#payrollPolicyBranch", "");
            App.clearFormErrors(formSelector);
        }

        function populate(data) {
            $("#payrollPolicyId").val(data.id);
            $("#payrollPolicyName").val(data.name || "");
            $("#payrollPolicyCode").val(data.code || "");
            setSelectValue("#payrollPolicyBranch", data.branchId || "");
            $("#payrollPolicyEffectiveFrom").val(App.dateOnly(data.effectiveFrom));
            $("#payrollPolicyWorkingDays").val(data.workingDaysPerMonth);
            $("#payrollPolicyWorkingHours").val(data.workingHoursPerDay);
            $("#payrollPolicyLateGrace").val(data.lateGraceMinutes);
            $("#payrollPolicyAllowedLate").val(data.allowedLateCount);
            $("#payrollPolicyLateAmount").val(data.lateDeductionAmount);
            $("#payrollPolicyOvertimeMultiplier").val(data.overtimeRateMultiplier);
            $("#payrollPolicyTaxPercent").val(data.taxPercentage);
            $("#payrollPolicyPfEmployee").val(data.providentFundEmployeePercent);
            $("#payrollPolicyPfEmployer").val(data.providentFundEmployerPercent);
            $("#payrollPolicyRoundOff").val(data.roundOffMode || "None");
            $("#payrollPolicyAttendance").prop("checked", Boolean(data.attendanceIntegrationEnabled));
            $("#payrollPolicyAbsentDeduction").prop("checked", Boolean(data.absentDeductionEnabled));
            $("#payrollPolicyLateDeduction").prop("checked", Boolean(data.lateDeductionEnabled));
            $("#payrollPolicyOvertime").prop("checked", Boolean(data.overtimeEnabled));
            $("#payrollPolicyBonusIncluded").prop("checked", Boolean(data.bonusIncluded));
            $("#payrollPolicyTaxEnabled").prop("checked", Boolean(data.taxEnabled));
            $("#payrollPolicyPfEnabled").prop("checked", Boolean(data.providentFundEnabled));
            $("#payrollPolicyIsDefault").prop("checked", Boolean(data.isDefault));
            $("#payrollPolicyIsActive").prop("checked", Boolean(data.isActive));
            $("#payrollPolicyDescription").val(data.description || "");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillModalSelects();
                resetForm();
                $("#payrollPolicyModalTitle").text("New payroll policy");
                $("#payrollPolicySave").text("Create policy");
                App.openModal($("#payrollPolicyModal"));
            });
        }

        function openEditModal(data) {
            if (!data) { return; }
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillModalSelects();
                resetForm();
                $("#payrollPolicyModalTitle").text("Edit payroll policy");
                $("#payrollPolicySave").text("Save changes");
                populate(data);
                App.openModal($("#payrollPolicyModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) { return; }
            pendingDelete = data;
            $("#deletePayrollPolicyName").text(data.name || "this policy");
            $("#deletePayrollPolicyError").prop("hidden", true).text("");
            App.openModal($("#deletePayrollPolicyModal"));
        }

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);
            const id = $("#payrollPolicyId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#payrollPolicyName").val(),
                Code: $("#payrollPolicyCode").val(),
                BranchId: $("#payrollPolicyBranch").val() || null,
                EffectiveFrom: $("#payrollPolicyEffectiveFrom").val(),
                WorkingDaysPerMonth: $("#payrollPolicyWorkingDays").val() || 0,
                WorkingHoursPerDay: $("#payrollPolicyWorkingHours").val() || 0,
                AttendanceIntegrationEnabled: $("#payrollPolicyAttendance").is(":checked"),
                AbsentDeductionEnabled: $("#payrollPolicyAbsentDeduction").is(":checked"),
                LateGraceMinutes: $("#payrollPolicyLateGrace").val() || 0,
                AllowedLateCount: $("#payrollPolicyAllowedLate").val() || 0,
                LateDeductionEnabled: $("#payrollPolicyLateDeduction").is(":checked"),
                LateDeductionAmount: $("#payrollPolicyLateAmount").val() || 0,
                OvertimeEnabled: $("#payrollPolicyOvertime").is(":checked"),
                OvertimeRateMultiplier: $("#payrollPolicyOvertimeMultiplier").val() || 0,
                BonusIncluded: $("#payrollPolicyBonusIncluded").is(":checked"),
                TaxEnabled: $("#payrollPolicyTaxEnabled").is(":checked"),
                TaxPercentage: $("#payrollPolicyTaxPercent").val() || 0,
                ProvidentFundEnabled: $("#payrollPolicyPfEnabled").is(":checked"),
                ProvidentFundEmployeePercent: $("#payrollPolicyPfEmployee").val() || 0,
                ProvidentFundEmployerPercent: $("#payrollPolicyPfEmployer").val() || 0,
                RoundOffMode: $("#payrollPolicyRoundOff").val(),
                IsDefault: $("#payrollPolicyIsDefault").is(":checked"),
                IsActive: $("#payrollPolicyIsActive").is(":checked"),
                Description: $("#payrollPolicyDescription").val(),
                __RequestVerificationToken: antiForgeryToken
            };
            const $button = $("#payrollPolicySave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#payrollPolicyModal"));
                    toast("success", response.message || "Saved.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save payroll policies.");
                    } else {
                        toast("error", "Unable to save the payroll policy.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        $("#confirmDeletePayrollPolicy").on("click", function () {
            if (!pendingDelete) { return; }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deletePayrollPolicyError").prop("hidden", true).text("");
            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deletePayrollPolicyModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Payroll policy deleted.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deletePayrollPolicyError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else {
                        toast("error", "Unable to delete the payroll policy.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New policy</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a payroll policy",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("PayrollPolicyRuleGrid", {
            title: "Payroll Policies & Rules",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET" })
                    .fail(function () { toast("error", "Failed to load payroll policies."); });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "name", headerName: "Policy", flex: 1.4, minWidth: 170,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>" +
                            '<div class="muted">' + App.escapeHtml(params.data.code || "") + "</div>";
                    }
                },
                { field: "branchName", headerName: "Company / branch", flex: 0.95, minWidth: 125, valueFormatter: function (p) { return p.value || "All companies"; } },
                { field: "workingDaysPerMonth", headerName: "Days / month", flex: 0.6, minWidth: 85 },
                {
                    headerName: "Rules", flex: 1.5, minWidth: 210,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        const d = params.data;
                        const parts = [];
                        if (d.absentDeductionEnabled) { parts.push("Absent deduction"); }
                        if (d.overtimeEnabled) { parts.push("OT x" + App.formatQty(d.overtimeRateMultiplier)); }
                        if (d.lateDeductionEnabled) { parts.push("Late deduction"); }
                        if (d.taxEnabled) { parts.push("Tax " + App.formatQty(d.taxPercentage) + "%"); }
                        if (d.providentFundEnabled) { parts.push("PF " + App.formatQty(d.providentFundEmployeePercent) + "%"); }
                        if (d.bonusIncluded) { parts.push("Bonus"); }
                        return parts.length ? '<span class="muted">' + App.escapeHtml(parts.join(" | ")) + "</span>" : "-";
                    }
                },
                {
                    field: "isDefault", headerName: "Default", flex: 0.55, minWidth: 80,
                    cellRenderer: function (p) { return p.data ? App.labelBadge(p.data.isDefault ? "Default" : "-", { Default: "info" }, "muted") : ""; }
                },
                {
                    field: "isActive", headerName: "Active", flex: 0.55, minWidth: 80,
                    cellRenderer: function (p) { return p.data ? App.statusBadge(p.data.isActive) : ""; }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    nameGetter: function (data) { return data.name || "policy"; }
                })
            ]
        });
    });
})(window.jQuery);
