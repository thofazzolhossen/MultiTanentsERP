/* =========================================================
 * HRM Salary Component
 * Earning and deduction component master CRUD.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("SalaryComponentGrid");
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
        const formSelector = "#salaryComponentForm";

        let grid = null;
        let pendingDelete = null;

        function setChecked(selector, value) { $(selector).prop("checked", Boolean(value)); }

        function resetForm() {
            document.getElementById("salaryComponentForm").reset();
            $("#salaryComponentId").val("");
            $("#salaryComponentType").val("Earning");
            $("#salaryComponentCalculationType").val("Fixed");
            $("#salaryComponentPercentageBase").val("Basic");
            $("#salaryComponentDefaultAmount").val("0");
            $("#salaryComponentPercentage").val("0");
            $("#salaryComponentDisplayOrder").val("0");
            setChecked("#salaryComponentIncludeInGross", true);
            setChecked("#salaryComponentIsActive", true);
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            resetForm();
            $("#salaryComponentModalTitle").text("New salary component");
            $("#salaryComponentSave").text("Create component");
            App.openModal($("#salaryComponentModal"));
        }

        function openEditModal(data) {
            if (!data) { return; }
            resetForm();
            $("#salaryComponentModalTitle").text("Edit salary component");
            $("#salaryComponentSave").text("Save changes");
            $("#salaryComponentId").val(data.id);
            $("#salaryComponentName").val(data.name || "");
            $("#salaryComponentCode").val(data.code || "");
            $("#salaryComponentType").val(data.componentType || "Earning");
            $("#salaryComponentCalculationType").val(data.calculationType || "Fixed");
            $("#salaryComponentDefaultAmount").val(data.defaultAmount || 0);
            $("#salaryComponentPercentage").val(data.percentage || 0);
            $("#salaryComponentPercentageBase").val(data.percentageBase || "Basic");
            $("#salaryComponentDisplayOrder").val(data.displayOrder || 0);
            setChecked("#salaryComponentIsTaxable", data.isTaxable);
            setChecked("#salaryComponentIsStatutory", data.isStatutory);
            setChecked("#salaryComponentIncludeInGross", data.includeInGross);
            setChecked("#salaryComponentIsActive", data.isActive);
            $("#salaryComponentDescription").val(data.description || "");
            App.openModal($("#salaryComponentModal"));
        }

        function openDeleteModal(data) {
            if (!data) { return; }
            pendingDelete = data;
            $("#deleteSalaryComponentName").text(data.name || "this component");
            $("#deleteSalaryComponentError").prop("hidden", true).text("");
            App.openModal($("#deleteSalaryComponentModal"));
        }

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);
            const id = $("#salaryComponentId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#salaryComponentName").val(),
                Code: $("#salaryComponentCode").val(),
                ComponentType: $("#salaryComponentType").val(),
                CalculationType: $("#salaryComponentCalculationType").val(),
                DefaultAmount: $("#salaryComponentDefaultAmount").val() || 0,
                Percentage: $("#salaryComponentPercentage").val() || 0,
                PercentageBase: $("#salaryComponentPercentageBase").val(),
                DisplayOrder: $("#salaryComponentDisplayOrder").val() || 0,
                IsTaxable: $("#salaryComponentIsTaxable").is(":checked"),
                IsStatutory: $("#salaryComponentIsStatutory").is(":checked"),
                IncludeInGross: $("#salaryComponentIncludeInGross").is(":checked"),
                IsActive: $("#salaryComponentIsActive").is(":checked"),
                Description: $("#salaryComponentDescription").val(),
                __RequestVerificationToken: antiForgeryToken
            };
            const $button = $("#salaryComponentSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#salaryComponentModal"));
                    toast("success", response.message || "Saved.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save salary components.");
                    } else {
                        toast("error", "Unable to save the salary component.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        $("#confirmDeleteSalaryComponent").on("click", function () {
            if (!pendingDelete) { return; }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteSalaryComponentError").prop("hidden", true).text("");
            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteSalaryComponentModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Salary component deleted.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteSalaryComponentError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else {
                        toast("error", "Unable to delete the salary component.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New component</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a salary component",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("SalaryComponentGrid", {
            title: "Salary Components",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET" })
                    .fail(function () { toast("error", "Failed to load salary components."); });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "name", headerName: "Component", flex: 1.5, minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>" +
                            '<div class="muted">' + App.escapeHtml(params.data.code || "") + "</div>";
                    }
                },
                {
                    field: "componentType", headerName: "Type", flex: 0.7, minWidth: 95,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        return App.labelBadge(params.data.componentType, { Earning: "success", Deduction: "warning" });
                    }
                },
                { field: "calculationType", headerName: "Calculation", flex: 0.75, minWidth: 100 },
                {
                    headerName: "Default / Percentage", flex: 1, minWidth: 150,
                    valueGetter: function (params) {
                        if (!params.data) { return ""; }
                        return params.data.calculationType === "Percentage"
                            ? App.formatQty(params.data.percentage) + "% of " + (params.data.percentageBase || "Basic")
                            : App.formatAmount(params.data.defaultAmount);
                    }
                },
                {
                    field: "isTaxable", headerName: "Taxable", flex: 0.55, minWidth: 80,
                    cellRenderer: function (params) { return params.data ? App.labelBadge(params.data.isTaxable ? "Yes" : "No", { Yes: "info", No: "muted" }) : ""; }
                },
                {
                    field: "isActive", headerName: "Active", flex: 0.55, minWidth: 80,
                    cellRenderer: function (params) { return params.data ? App.statusBadge(params.data.isActive) : ""; }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    nameGetter: function (data) { return data.name || "component"; }
                })
            ]
        });
    });
})(window.jQuery);
