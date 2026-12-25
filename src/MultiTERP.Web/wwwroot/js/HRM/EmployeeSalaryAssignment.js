/* =========================================================
 * HRM Employee Salary Assignment
 * Assign salary structures and basic salary to employees.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("EmployeeSalaryAssignmentGrid");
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
        const formSelector = "#salaryAssignmentForm";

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

        function fillFilterSelects() {
            if (!lookups) { return; }
            App.fillSelect($("#salaryAssignmentFilterBranch"), optionItems(lookups.branches), "All companies");
            App.fillSelect($("#salaryAssignmentFilterEmployee"), employeeItems(), "All employees");
        }

        function fillModalSelects() {
            if (!lookups) { return; }
            App.fillSelect($("#salaryAssignmentEmployee"), employeeItems(), "Select employee");
            App.fillSelect($("#salaryAssignmentStructure"), optionItems(lookups.structures), "Select structure");
            App.fillSelect($("#salaryAssignmentBranch"), optionItems(lookups.branches), "Employee branch");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); }
        }

        function filterParams() {
            const params = {};
            const branchId = $("#salaryAssignmentFilterBranch").val();
            const employeeId = $("#salaryAssignmentFilterEmployee").val();
            if (branchId) { params.branchId = branchId; }
            if (employeeId) { params.employeeId = employeeId; }
            return params;
        }

        function resetForm() {
            document.getElementById("salaryAssignmentForm").reset();
            $("#salaryAssignmentId").val("");
            $("#salaryAssignmentEffectiveFrom").val(new Date().toISOString().slice(0, 10));
            $("#salaryAssignmentCurrency").val("USD");
            $("#salaryAssignmentPayFrequency").val("Monthly");
            $("#salaryAssignmentPaymentMethod").val("Bank Transfer");
            $("#salaryAssignmentStatus").val("Active");
            setSelectValue("#salaryAssignmentEmployee", "");
            setSelectValue("#salaryAssignmentStructure", "");
            setSelectValue("#salaryAssignmentBranch", "");
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillModalSelects();
                resetForm();
                $("#salaryAssignmentModalTitle").text("New salary assignment");
                $("#salaryAssignmentSave").text("Create assignment");
                App.openModal($("#salaryAssignmentModal"));
            });
        }

        function openEditModal(data) {
            if (!data) { return; }
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillModalSelects();
                resetForm();
                $("#salaryAssignmentModalTitle").text("Edit salary assignment");
                $("#salaryAssignmentSave").text("Save changes");
                $("#salaryAssignmentId").val(data.id);
                setSelectValue("#salaryAssignmentEmployee", data.employeeId);
                setSelectValue("#salaryAssignmentStructure", data.salaryStructureId || "");
                setSelectValue("#salaryAssignmentBranch", data.branchId || "");
                $("#salaryAssignmentEffectiveFrom").val(App.dateOnly(data.effectiveFrom));
                $("#salaryAssignmentBasicSalary").val(data.basicSalary);
                $("#salaryAssignmentCurrency").val(data.currency || "USD");
                $("#salaryAssignmentPayFrequency").val(data.payFrequency || "Monthly");
                $("#salaryAssignmentPaymentMethod").val(data.paymentMethod || "Bank Transfer");
                $("#salaryAssignmentStatus").val(data.status || "Active");
                $("#salaryAssignmentRemarks").val(data.remarks || "");
                App.openModal($("#salaryAssignmentModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) { return; }
            pendingDelete = data;
            $("#deleteSalaryAssignmentName").text(data.employeeName || "this employee");
            $("#deleteSalaryAssignmentError").prop("hidden", true).text("");
            App.openModal($("#deleteSalaryAssignmentModal"));
        }

        $("#salaryAssignmentFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) { grid.refresh(); }
        });

        $("#salaryAssignmentReset").on("click", function () {
            setSelectValue("#salaryAssignmentFilterBranch", "");
            setSelectValue("#salaryAssignmentFilterEmployee", "");
            if (grid) { grid.refresh(); }
        });

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);
            const id = $("#salaryAssignmentId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#salaryAssignmentEmployee").val(),
                SalaryStructureId: $("#salaryAssignmentStructure").val() || null,
                BranchId: $("#salaryAssignmentBranch").val() || null,
                EffectiveFrom: $("#salaryAssignmentEffectiveFrom").val(),
                BasicSalary: $("#salaryAssignmentBasicSalary").val() || 0,
                Currency: $("#salaryAssignmentCurrency").val(),
                PayFrequency: $("#salaryAssignmentPayFrequency").val(),
                PaymentMethod: $("#salaryAssignmentPaymentMethod").val(),
                Status: $("#salaryAssignmentStatus").val(),
                Remarks: $("#salaryAssignmentRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };
            const $button = $("#salaryAssignmentSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#salaryAssignmentModal"));
                    toast("success", response.message || "Saved.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save salary assignments.");
                    } else {
                        toast("error", "Unable to save the salary assignment.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        $("#confirmDeleteSalaryAssignment").on("click", function () {
            if (!pendingDelete) { return; }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteSalaryAssignmentError").prop("hidden", true).text("");
            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteSalaryAssignmentModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Salary assignment deleted.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteSalaryAssignmentError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else {
                        toast("error", "Unable to delete the salary assignment.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New assignment</span>",
                className: "cg-btn cg-btn-primary",
                title: "Assign salary to an employee",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("EmployeeSalaryAssignmentGrid", {
            title: "Employee Salary Assignments",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                    .fail(function () { toast("error", "Failed to load salary assignments."); });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "employeeName", headerName: "Employee", flex: 1.5, minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        const meta = [params.data.employeeNo, params.data.departmentName, params.data.branchName]
                            .filter(Boolean).join(" - ");
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (meta ? '<div class="muted">' + App.escapeHtml(meta) + "</div>" : "");
                    }
                },
                { field: "salaryStructureName", headerName: "Structure", flex: 1, minWidth: 120, valueFormatter: function (p) { return p.value || "No structure"; } },
                { field: "effectiveFrom", headerName: "Effective from", flex: 0.8, minWidth: 105, valueFormatter: function (p) { return App.formatDate(p.value); } },
                { field: "basicSalary", headerName: "Basic", flex: 0.75, minWidth: 100, valueFormatter: function (p) { return App.formatAmount(p.value); } },
                { field: "grossSalary", headerName: "Gross", flex: 0.75, minWidth: 100, valueFormatter: function (p) { return App.formatAmount(p.value); } },
                { field: "totalDeductions", headerName: "Deductions", flex: 0.75, minWidth: 100, valueFormatter: function (p) { return App.formatAmount(p.value); } },
                { field: "netSalary", headerName: "Net", flex: 0.75, minWidth: 100, valueFormatter: function (p) { return App.formatAmount(p.value); } },
                {
                    field: "status", headerName: "Status", flex: 0.6, minWidth: 85,
                    cellRenderer: function (p) { return p.data ? App.labelBadge(p.data.status, { Active: "success", Inactive: "muted" }) : ""; }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    nameGetter: function (data) { return data.employeeName || "assignment"; }
                })
            ]
        });

        loadLookups().then(function () { fillFilterSelects(); });
    });
})(window.jQuery);
