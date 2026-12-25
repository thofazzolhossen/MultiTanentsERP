/* =========================================================
 * HRM Payroll Input / Attendance Integration
 * Monthly payroll inputs with manual entry and attendance
 * import (attendance records, approved paid leave, overtime).
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("PayrollInputGrid");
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
        const formSelector = "#payrollInputForm";
        const importFormSelector = "#payrollInputImportForm";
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
            App.fillSelect($("#payrollInputFilterYear"), yearItems(), "All years");
            App.fillSelect($("#payrollInputFilterMonth"), monthItems(), "All months");
            App.fillSelect($("#payrollInputFilterBranch"), optionItems(lookups.branches), "All companies");
        }

        function fillModalSelects() {
            if (!lookups) { return; }
            App.fillSelect($("#payrollInputEmployee"), employeeItems(), "Select employee");
            App.fillSelect($("#payrollInputBranch"), optionItems(lookups.branches), "Employee branch");
            const years = yearItems();
            const months = monthItems();
            $("#payrollInputYear").empty();
            years.forEach(function (y) { $("#payrollInputYear").append($("<option>").val(y.id).text(y.name)); });
            $("#payrollInputMonth").empty();
            months.forEach(function (m) { $("#payrollInputMonth").append($("<option>").val(m.id).text(m.name)); });
        }

        function fillImportSelects() {
            if (!lookups) { return; }
            const years = yearItems();
            const months = monthItems();
            $("#payrollInputImportYear").empty();
            years.forEach(function (y) { $("#payrollInputImportYear").append($("<option>").val(y.id).text(y.name)); });
            $("#payrollInputImportMonth").empty();
            months.forEach(function (m) { $("#payrollInputImportMonth").append($("<option>").val(m.id).text(m.name)); });
            App.fillSelect($("#payrollInputImportBranch"), optionItems(lookups.branches), "All companies");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); }
        }

        function filterParams() {
            const params = {};
            const year = $("#payrollInputFilterYear").val();
            const month = $("#payrollInputFilterMonth").val();
            const branchId = $("#payrollInputFilterBranch").val();
            if (year) { params.payYear = year; }
            if (month) { params.payMonth = month; }
            if (branchId) { params.branchId = branchId; }
            return params;
        }

        function resetForm() {
            document.getElementById("payrollInputForm").reset();
            const now = new Date();
            $("#payrollInputId").val("");
            $("#payrollInputYear").val(String(now.getFullYear()));
            $("#payrollInputMonth").val(String(now.getMonth() + 1));
            $("#payrollInputWorkingDays").val("26");
            $("#payrollInputPresentDays").val("0");
            $("#payrollInputPaidLeaveDays").val("0");
            $("#payrollInputAbsentDays").val("0");
            $("#payrollInputOvertimeHours").val("0");
            $("#payrollInputLateCount").val("0");
            setSelectValue("#payrollInputEmployee", "");
            setSelectValue("#payrollInputBranch", "");
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillModalSelects();
                resetForm();
                $("#payrollInputModalTitle").text("New payroll input");
                $("#payrollInputSave").text("Create input");
                App.openModal($("#payrollInputModal"));
            });
        }

        function openEditModal(data) {
            if (!data) { return; }
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillModalSelects();
                resetForm();
                $("#payrollInputModalTitle").text("Edit payroll input");
                $("#payrollInputSave").text("Save changes");
                $("#payrollInputId").val(data.id);
                setSelectValue("#payrollInputEmployee", data.employeeId);
                setSelectValue("#payrollInputBranch", data.branchId || "");
                $("#payrollInputYear").val(String(data.payYear));
                $("#payrollInputMonth").val(String(data.payMonth));
                $("#payrollInputWorkingDays").val(data.workingDays);
                $("#payrollInputPresentDays").val(data.presentDays);
                $("#payrollInputPaidLeaveDays").val(data.paidLeaveDays);
                $("#payrollInputAbsentDays").val(data.absentDays);
                $("#payrollInputOvertimeHours").val(data.overtimeHours);
                $("#payrollInputLateCount").val(data.lateCount);
                $("#payrollInputRemarks").val(data.remarks || "");
                App.openModal($("#payrollInputModal"));
            });
        }

        function openImportModal() {
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillImportSelects();
                const now = new Date();
                const activeYear = $("#payrollInputFilterYear").val();
                const activeMonth = $("#payrollInputFilterMonth").val();
                const activeBranch = $("#payrollInputFilterBranch").val();
                $("#payrollInputImportYear").val(activeYear || String(now.getFullYear()));
                $("#payrollInputImportMonth").val(activeMonth || String(now.getMonth() + 1));
                setSelectValue("#payrollInputImportBranch", activeBranch || "");
                App.clearFormErrors(importFormSelector);
                App.openModal($("#payrollInputImportModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) { return; }
            pendingDelete = data;
            $("#deletePayrollInputName").text((data.employeeName || "employee") + " (" + monthLabel(data.payMonth) + " " + data.payYear + ")");
            $("#deletePayrollInputError").prop("hidden", true).text("");
            App.openModal($("#deletePayrollInputModal"));
        }

        $("#payrollInputFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) { grid.refresh(); }
        });

        $("#payrollInputReset").on("click", function () {
            setSelectValue("#payrollInputFilterYear", "");
            setSelectValue("#payrollInputFilterMonth", "");
            setSelectValue("#payrollInputFilterBranch", "");
            if (grid) { grid.refresh(); }
        });

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);
            const id = $("#payrollInputId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#payrollInputEmployee").val(),
                BranchId: $("#payrollInputBranch").val() || null,
                PayYear: $("#payrollInputYear").val() || new Date().getFullYear(),
                PayMonth: $("#payrollInputMonth").val() || (new Date().getMonth() + 1),
                WorkingDays: $("#payrollInputWorkingDays").val() || 0,
                PresentDays: $("#payrollInputPresentDays").val() || 0,
                PaidLeaveDays: $("#payrollInputPaidLeaveDays").val() || 0,
                AbsentDays: $("#payrollInputAbsentDays").val() || 0,
                OvertimeHours: $("#payrollInputOvertimeHours").val() || 0,
                LateCount: $("#payrollInputLateCount").val() || 0,
                Remarks: $("#payrollInputRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };
            const $button = $("#payrollInputSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#payrollInputModal"));
                    toast("success", response.message || "Saved.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save payroll inputs.");
                    } else {
                        toast("error", "Unable to save the payroll input.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        $(importFormSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(importFormSelector);
            const payload = {
                PayYear: $("#payrollInputImportYear").val() || new Date().getFullYear(),
                PayMonth: $("#payrollInputImportMonth").val() || (new Date().getMonth() + 1),
                BranchId: $("#payrollInputImportBranch").val() || null,
                __RequestVerificationToken: antiForgeryToken
            };
            const $button = $("#payrollInputImportSave").prop("disabled", true);
            ajax({ url: config.importUrl, method: "POST", data: payload })
                .done(function (response) {
                    App.closeModal($("#payrollInputImportModal"));
                    toast("success", response.message || "Attendance imported.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        if (xhr.responseJSON.errors) {
                            App.showFormErrors(xhr.responseJSON, importFormSelector, "#payrollInputImportError");
                        } else {
                            $("#payrollInputImportError").text(xhr.responseJSON.message || "Unable to import attendance.").prop("hidden", false);
                        }
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to import attendance.");
                    } else {
                        toast("error", "Unable to import attendance.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        $("#confirmDeletePayrollInput").on("click", function () {
            if (!pendingDelete) { return; }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deletePayrollInputError").prop("hidden", true).text("");
            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deletePayrollInputModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Payroll input deleted.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deletePayrollInputError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete payroll inputs.");
                    } else {
                        toast("error", "Unable to delete the payroll input.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New input</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a manual payroll input",
                onClick: openCreateModal
            });
        }
        if (canUpdate) {
            buttons.push({
                html: icons.upload + "<span>Import attendance</span>",
                className: "cg-btn",
                title: "Sync payroll inputs from attendance, leave and overtime records",
                onClick: openImportModal
            });
        }

        grid = window.initGrid("PayrollInputGrid", {
            title: "Payroll Inputs",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                    .fail(function () { toast("error", "Failed to load payroll inputs."); });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "employeeName", headerName: "Employee", flex: 1.4, minWidth: 175,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        const meta = [params.data.employeeNo, params.data.departmentName, params.data.branchName]
                            .filter(Boolean).join(" - ");
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (meta ? '<div class="muted">' + App.escapeHtml(meta) + "</div>" : "");
                    }
                },
                {
                    field: "payYear", headerName: "Pay period", flex: 0.8, minWidth: 110,
                    valueGetter: function (p) { return p.data ? monthLabel(p.data.payMonth) + " " + p.data.payYear : ""; }
                },
                { field: "workingDays", headerName: "Working", flex: 0.55, minWidth: 75, valueFormatter: function (p) { return App.formatQty(p.value); } },
                { field: "presentDays", headerName: "Present", flex: 0.55, minWidth: 75, valueFormatter: function (p) { return App.formatQty(p.value); } },
                { field: "paidLeaveDays", headerName: "Paid leave", flex: 0.6, minWidth: 80, valueFormatter: function (p) { return App.formatQty(p.value); } },
                { field: "absentDays", headerName: "Absent", flex: 0.55, minWidth: 75, valueFormatter: function (p) { return App.formatQty(p.value); } },
                { field: "overtimeHours", headerName: "OT hours", flex: 0.55, minWidth: 80, valueFormatter: function (p) { return App.formatQty(p.value); } },
                { field: "lateCount", headerName: "Late", flex: 0.45, minWidth: 65 },
                {
                    field: "source", headerName: "Source", flex: 0.65, minWidth: 95,
                    cellRenderer: function (p) {
                        return p.data ? App.labelBadge(p.data.source, { Attendance: "info", Manual: "muted" }) : "";
                    }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    nameGetter: function (data) { return data.employeeName || "payroll input"; }
                })
            ]
        });

        loadLookups().then(function () { fillFilterSelects(); });
    });
})(window.jQuery);
