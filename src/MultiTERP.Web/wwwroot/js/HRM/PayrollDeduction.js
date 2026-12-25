/* =========================================================
 * HRM Deduction & Other Adjustment
 * Loan, salary advance, fine and other deduction CRUD
 * by employee and pay period.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("PayrollDeductionGrid");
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
        const formSelector = "#payrollDeductionForm";
        const monthNames = ["January", "February", "March", "April", "May", "June",
            "July", "August", "September", "October", "November", "December"];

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

        function employeeItems() {
            return ((lookups && lookups.employees) || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
        }

        function optionItems(list) {
            return (list || []).map(function (x) { return { id: x.id, name: x.name + (x.code ? " (" + x.code + ")" : "") }; });
        }

        function yearItems() {
            return ((lookups && lookups.years) || []).map(function (y) { return { id: String(y), name: String(y) }; });
        }

        function monthItems() {
            return ((lookups && lookups.months) || []).map(function (m) {
                return { id: String(m), name: monthNames[m - 1] || String(m) };
            });
        }

        function monthLabel(month) {
            return monthNames[(Number(month) || 0) - 1] || String(month || "");
        }

        function fillFilterSelects() {
            if (!lookups) { return; }
            App.fillSelect($("#payrollDeductionFilterYear"), yearItems(), "All years");
            App.fillSelect($("#payrollDeductionFilterMonth"), monthItems(), "All months");
            App.fillSelect($("#payrollDeductionFilterBranch"), optionItems(lookups.branches), "All companies");
            App.fillSelect($("#payrollDeductionFilterEmployee"), employeeItems(), "All employees");
        }

        function fillModalSelects() {
            if (!lookups) { return; }
            App.fillSelect($("#payrollDeductionEmployee"), employeeItems(), "Select employee");
            App.fillSelect($("#payrollDeductionBranch"), optionItems(lookups.branches), "Employee branch");
            const years = yearItems();
            const months = monthItems();
            $("#payrollDeductionYear").empty();
            years.forEach(function (y) { $("#payrollDeductionYear").append($("<option>").val(y.id).text(y.name)); });
            $("#payrollDeductionMonth").empty();
            months.forEach(function (m) { $("#payrollDeductionMonth").append($("<option>").val(m.id).text(m.name)); });
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); }
        }

        function filterParams() {
            const params = {};
            const year = $("#payrollDeductionFilterYear").val();
            const month = $("#payrollDeductionFilterMonth").val();
            const branchId = $("#payrollDeductionFilterBranch").val();
            const employeeId = $("#payrollDeductionFilterEmployee").val();
            const status = $("#payrollDeductionFilterStatus").val();
            if (year) { params.payYear = year; }
            if (month) { params.payMonth = month; }
            if (branchId) { params.branchId = branchId; }
            if (employeeId) { params.employeeId = employeeId; }
            if (status) { params.status = status; }
            return params;
        }

        function resetForm() {
            document.getElementById("payrollDeductionForm").reset();
            const now = new Date();
            $("#payrollDeductionId").val("");
            $("#payrollDeductionType").val("Loan");
            $("#payrollDeductionRecovery").val("One-time");
            $("#payrollDeductionYear").val(String(now.getFullYear()));
            $("#payrollDeductionMonth").val(String(now.getMonth() + 1));
            $("#payrollDeductionStatus").val("Pending");
            setSelectValue("#payrollDeductionEmployee", "");
            setSelectValue("#payrollDeductionBranch", "");
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillModalSelects();
                resetForm();
                $("#payrollDeductionModalTitle").text("New deduction / adjustment");
                $("#payrollDeductionSave").text("Create deduction");
                App.openModal($("#payrollDeductionModal"));
            });
        }

        function openEditModal(data) {
            if (!data) { return; }
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillModalSelects();
                resetForm();
                $("#payrollDeductionModalTitle").text("Edit deduction / adjustment");
                $("#payrollDeductionSave").text("Save changes");
                $("#payrollDeductionId").val(data.id);
                setSelectValue("#payrollDeductionEmployee", data.employeeId);
                setSelectValue("#payrollDeductionBranch", data.branchId || "");
                $("#payrollDeductionType").val(data.deductionType || "Loan");
                $("#payrollDeductionRecovery").val(data.recoveryMode || "One-time");
                $("#payrollDeductionDescription").val(data.description || "");
                $("#payrollDeductionYear").val(String(data.payYear));
                $("#payrollDeductionMonth").val(String(data.payMonth));
                $("#payrollDeductionAmount").val(data.amount);
                $("#payrollDeductionStatus").val(data.status || "Pending");
                $("#payrollDeductionRemarks").val(data.remarks || "");
                App.openModal($("#payrollDeductionModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) { return; }
            pendingDelete = data;
            $("#deletePayrollDeductionName").text(data.description || "this deduction");
            $("#deletePayrollDeductionError").prop("hidden", true).text("");
            App.openModal($("#deletePayrollDeductionModal"));
        }

        $("#payrollDeductionFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) { grid.refresh(); }
        });

        $("#payrollDeductionReset").on("click", function () {
            setSelectValue("#payrollDeductionFilterYear", "");
            setSelectValue("#payrollDeductionFilterMonth", "");
            setSelectValue("#payrollDeductionFilterBranch", "");
            setSelectValue("#payrollDeductionFilterEmployee", "");
            setSelectValue("#payrollDeductionFilterStatus", "");
            if (grid) { grid.refresh(); }
        });

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);
            const id = $("#payrollDeductionId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#payrollDeductionEmployee").val(),
                BranchId: $("#payrollDeductionBranch").val() || null,
                DeductionType: $("#payrollDeductionType").val(),
                Description: $("#payrollDeductionDescription").val(),
                PayYear: $("#payrollDeductionYear").val() || new Date().getFullYear(),
                PayMonth: $("#payrollDeductionMonth").val() || (new Date().getMonth() + 1),
                Amount: $("#payrollDeductionAmount").val() || 0,
                RecoveryMode: $("#payrollDeductionRecovery").val(),
                Status: $("#payrollDeductionStatus").val(),
                Remarks: $("#payrollDeductionRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };
            const $button = $("#payrollDeductionSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#payrollDeductionModal"));
                    toast("success", response.message || "Saved.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save deductions.");
                    } else {
                        toast("error", "Unable to save the deduction.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        $("#confirmDeletePayrollDeduction").on("click", function () {
            if (!pendingDelete) { return; }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deletePayrollDeductionError").prop("hidden", true).text("");
            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deletePayrollDeductionModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Deduction deleted.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deletePayrollDeductionError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete deductions.");
                    } else {
                        toast("error", "Unable to delete the deduction.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New deduction</span>",
                className: "cg-btn cg-btn-primary",
                title: "Record a deduction or adjustment",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("PayrollDeductionGrid", {
            title: "Deductions & Other Adjustments",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                    .fail(function () { toast("error", "Failed to load deductions."); });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "employeeName", headerName: "Employee", flex: 1.4, minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        const meta = [params.data.employeeNo, params.data.departmentName, params.data.branchName]
                            .filter(Boolean).join(" - ");
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (meta ? '<div class="muted">' + App.escapeHtml(meta) + "</div>" : "");
                    }
                },
                {
                    field: "deductionType", headerName: "Type", flex: 0.7, minWidth: 100,
                    cellRenderer: function (p) {
                        return p.data ? App.labelBadge(p.data.deductionType, {
                            Loan: "warning", "Salary Advance": "info", Fine: "danger", Other: "muted"
                        }) : "";
                    }
                },
                { field: "description", headerName: "Description", flex: 1.3, minWidth: 150 },
                {
                    field: "payYear", headerName: "Pay period", flex: 0.8, minWidth: 110,
                    valueGetter: function (p) { return p.data ? monthLabel(p.data.payMonth) + " " + p.data.payYear : ""; }
                },
                {
                    field: "recoveryMode", headerName: "Recovery", flex: 0.7, minWidth: 90,
                    valueFormatter: function (p) { return p.value || "-"; }
                },
                { field: "amount", headerName: "Amount", flex: 0.75, minWidth: 100, valueFormatter: function (p) { return App.formatAmount(p.value); } },
                {
                    field: "status", headerName: "Status", flex: 0.7, minWidth: 90,
                    cellRenderer: function (p) {
                        return p.data ? App.labelBadge(p.data.status, { Pending: "warning", Approved: "success", Rejected: "danger" }) : "";
                    }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    nameGetter: function (data) { return data.description || "deduction"; }
                })
            ]
        });

        loadLookups().then(function () { fillFilterSelects(); });
    });
})(window.jQuery);
