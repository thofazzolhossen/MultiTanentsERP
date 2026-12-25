/* =========================================================
 * HRM Salary Increment & Adjustment
 * Record, edit, apply and delete salary increments and
 * decrements for employees.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("SalaryIncrementGrid");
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
        const formSelector = "#salaryIncrementForm";

        let grid = null;
        let pendingDelete = null;
        let pendingApply = null;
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
            App.fillSelect($("#salaryIncrementFilterBranch"), optionItems(lookups.branches), "All companies");
            App.fillSelect($("#salaryIncrementFilterEmployee"), employeeItems(), "All employees");
        }

        function fillModalSelects() {
            if (!lookups) { return; }
            App.fillSelect($("#salaryIncrementEmployee"), employeeItems(), "Select employee");
            App.fillSelect($("#salaryIncrementBranch"), optionItems(lookups.branches), "Employee branch");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); }
        }

        function filterParams() {
            const params = {};
            const branchId = $("#salaryIncrementFilterBranch").val();
            const employeeId = $("#salaryIncrementFilterEmployee").val();
            if (branchId) { params.branchId = branchId; }
            if (employeeId) { params.employeeId = employeeId; }
            return params;
        }

        function resetForm() {
            document.getElementById("salaryIncrementForm").reset();
            $("#salaryIncrementId").val("");
            $("#salaryIncrementEffectiveDate").val(new Date().toISOString().slice(0, 10));
            $("#salaryIncrementType").val("Increment");
            $("#salaryIncrementPrevious").val("0");
            setSelectValue("#salaryIncrementEmployee", "");
            setSelectValue("#salaryIncrementBranch", "");
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillModalSelects();
                resetForm();
                $("#salaryIncrementModalTitle").text("New salary adjustment");
                $("#salaryIncrementSave").text("Create adjustment");
                App.openModal($("#salaryIncrementModal"));
            });
        }

        function openEditModal(data) {
            if (!data) { return; }
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillModalSelects();
                resetForm();
                $("#salaryIncrementModalTitle").text("Edit salary adjustment");
                $("#salaryIncrementSave").text("Save changes");
                $("#salaryIncrementId").val(data.id);
                setSelectValue("#salaryIncrementEmployee", data.employeeId);
                setSelectValue("#salaryIncrementBranch", data.branchId || "");
                $("#salaryIncrementEffectiveDate").val(App.dateOnly(data.effectiveDate));
                $("#salaryIncrementType").val(data.adjustmentType || "Increment");
                $("#salaryIncrementPrevious").val(data.previousBasicSalary);
                $("#salaryIncrementNew").val(data.newBasicSalary);
                $("#salaryIncrementReason").val(data.reason || "");
                App.openModal($("#salaryIncrementModal"));
            });
        }

        function openApplyModal(data) {
            if (!data) { return; }
            pendingApply = data;
            $("#applySalaryIncrementEmployee").text(data.employeeName || "employee");
            $("#applySalaryIncrementAmount").text(App.formatAmount(data.newBasicSalary));
            $("#applySalaryIncrementError").prop("hidden", true).text("");
            App.openModal($("#applySalaryIncrementModal"));
        }

        function openDeleteModal(data) {
            if (!data) { return; }
            pendingDelete = data;
            $("#deleteSalaryIncrementName").text(data.employeeName || "this employee");
            $("#deleteSalaryIncrementError").prop("hidden", true).text("");
            App.openModal($("#deleteSalaryIncrementModal"));
        }

        $("#salaryIncrementFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) { grid.refresh(); }
        });

        $("#salaryIncrementReset").on("click", function () {
            setSelectValue("#salaryIncrementFilterBranch", "");
            setSelectValue("#salaryIncrementFilterEmployee", "");
            if (grid) { grid.refresh(); }
        });

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);
            const id = $("#salaryIncrementId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#salaryIncrementEmployee").val(),
                BranchId: $("#salaryIncrementBranch").val() || null,
                EffectiveDate: $("#salaryIncrementEffectiveDate").val(),
                AdjustmentType: $("#salaryIncrementType").val(),
                PreviousBasicSalary: $("#salaryIncrementPrevious").val() || 0,
                NewBasicSalary: $("#salaryIncrementNew").val() || 0,
                Reason: $("#salaryIncrementReason").val(),
                __RequestVerificationToken: antiForgeryToken
            };
            const $button = $("#salaryIncrementSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#salaryIncrementModal"));
                    toast("success", response.message || "Saved.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save salary adjustments.");
                    } else {
                        toast("error", "Unable to save the salary adjustment.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        $("#confirmApplySalaryIncrement").on("click", function () {
            if (!pendingApply) { return; }
            const target = pendingApply;
            const $button = $(this).prop("disabled", true);
            $("#applySalaryIncrementError").prop("hidden", true).text("");
            ajax({
                url: config.applyUrl + "?id=" + encodeURIComponent(target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#applySalaryIncrementModal"));
                    pendingApply = null;
                    toast("success", response.message || "Salary adjustment applied.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#applySalaryIncrementError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to apply salary adjustments.");
                    } else {
                        toast("error", "Unable to apply the salary adjustment.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        $("#confirmDeleteSalaryIncrement").on("click", function () {
            if (!pendingDelete) { return; }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteSalaryIncrementError").prop("hidden", true).text("");
            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteSalaryIncrementModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Salary adjustment deleted.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteSalaryIncrementError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete salary adjustments.");
                    } else {
                        toast("error", "Unable to delete the salary adjustment.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New adjustment</span>",
                className: "cg-btn cg-btn-primary",
                title: "Record a salary increment or adjustment",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("SalaryIncrementGrid", {
            title: "Salary Increment & Adjustment",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                    .fail(function () { toast("error", "Failed to load salary adjustments."); });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "employeeName", headerName: "Employee", flex: 1.5, minWidth: 185,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        const meta = [params.data.employeeNo, params.data.departmentName, params.data.branchName]
                            .filter(Boolean).join(" - ");
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (meta ? '<div class="muted">' + App.escapeHtml(meta) + "</div>" : "");
                    }
                },
                { field: "effectiveDate", headerName: "Effective", flex: 0.8, minWidth: 105, valueFormatter: function (p) { return App.formatDate(p.value); } },
                {
                    field: "adjustmentType", headerName: "Type", flex: 0.7, minWidth: 95,
                    cellRenderer: function (p) {
                        return p.data ? App.labelBadge(p.data.adjustmentType, { Increment: "success", Decrement: "warning", Adjustment: "info" }) : "";
                    }
                },
                { field: "previousBasicSalary", headerName: "Previous", flex: 0.75, minWidth: 100, valueFormatter: function (p) { return App.formatAmount(p.value); } },
                { field: "newBasicSalary", headerName: "New basic", flex: 0.75, minWidth: 100, valueFormatter: function (p) { return App.formatAmount(p.value); } },
                {
                    headerName: "Change", flex: 0.85, minWidth: 120,
                    valueGetter: function (p) { return p.data ? Number(p.data.incrementAmount) || 0 : 0; },
                    cellRenderer: function (p) {
                        if (!p.data) { return ""; }
                        const amount = Number(p.data.incrementAmount) || 0;
                        const percent = Number(p.data.incrementPercent) || 0;
                        const tone = amount > 0 ? "success" : (amount < 0 ? "warning" : "muted");
                        return App.toneBadge((amount > 0 ? "+" : "") + App.formatAmount(amount), tone) +
                            '<div class="muted">' + App.escapeHtml((percent > 0 ? "+" : "") + App.formatQty(percent) + "%") + "</div>";
                    }
                },
                {
                    field: "status", headerName: "Status", flex: 0.7, minWidth: 90,
                    cellRenderer: function (p) {
                        if (!p.data) { return ""; }
                        return App.labelBadge(p.data.status, { Recorded: "warning", Applied: "success" }) +
                            (p.data.appliedAt ? '<div class="muted">' + App.escapeHtml(App.formatDate(p.data.appliedAt)) + "</div>" : "");
                    }
                },
                {
                    headerName: "Actions", flex: 0.8, minWidth: 115,
                    filter: false, sortable: false, resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        const data = params.data;
                        const applied = data.status === "Applied";
                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";
                        const name = data.employeeName || "employee";

                        if (canUpdate && !applied) {
                            const edit = document.createElement("button");
                            edit.type = "button";
                            edit.className = "icon-btn icon-btn-edit";
                            edit.title = "Edit salary adjustment for " + name;
                            edit.setAttribute("aria-label", edit.title);
                            edit.innerHTML = icons.edit;
                            edit.addEventListener("click", function () { openEditModal(data); });
                            wrap.appendChild(edit);
                        }

                        if (canUpdate && data.status === "Recorded") {
                            const apply = document.createElement("button");
                            apply.type = "button";
                            apply.className = "icon-btn icon-btn-view";
                            apply.title = "Apply salary adjustment for " + name;
                            apply.setAttribute("aria-label", apply.title);
                            apply.innerHTML = '<i class="fa-solid fa-check" aria-hidden="true"></i>';
                            apply.addEventListener("click", function () { openApplyModal(data); });
                            wrap.appendChild(apply);
                        }

                        if (canDelete && !applied) {
                            const remove = document.createElement("button");
                            remove.type = "button";
                            remove.className = "icon-btn icon-btn-delete";
                            remove.title = "Delete salary adjustment for " + name;
                            remove.setAttribute("aria-label", remove.title);
                            remove.innerHTML = icons.trash;
                            remove.addEventListener("click", function () { openDeleteModal(data); });
                            wrap.appendChild(remove);
                        }

                        return wrap.children.length ? wrap : '<span class="muted">-</span>';
                    }
                }
            ]
        });

        loadLookups().then(function () { fillFilterSelects(); });
    });
})(window.jQuery);
