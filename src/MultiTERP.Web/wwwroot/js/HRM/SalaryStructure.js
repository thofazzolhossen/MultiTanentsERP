/* =========================================================
 * HRM Salary Structure
 * Structure master with dynamic component line items.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("SalaryStructureGrid");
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
        const formSelector = "#salaryStructureForm";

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

        function optionItems(list, placeholder) {
            return (list || []).map(function (x) { return { id: x.id, name: x.name + (x.code ? " (" + x.code + ")" : "") }; });
        }

        function fillSelects() {
            if (!lookups) { return; }
            App.fillSelect($("#salaryStructureBranch"), optionItems(lookups.branches), "All companies");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); }
        }

        function componentById(id) {
            return ((lookups && lookups.components) || []).find(function (c) { return c.id === id; });
        }

        function addItemRow(item) {
            item = item || {};
            const $row = $("<tr>").addClass("structure-item-row");
            const $component = $("<select>").addClass("structure-item-component").attr("data-placeholder", "Select component");
            App.fillSelect($component, optionItems(lookups && lookups.components), "Select component");
            if (item.salaryComponentId) { $component.val(item.salaryComponentId); }

            const $calc = $("<select>").addClass("structure-item-calculation")
                .append($("<option>").val("Fixed").text("Fixed"))
                .append($("<option>").val("Percentage").text("Percentage"));
            $calc.val(item.calculationType || "Fixed");

            const $amount = $("<input>").addClass("structure-item-amount").attr({ type: "number", min: "0", step: "0.01" }).val(item.amount != null ? item.amount : 0);
            const $percentage = $("<input>").addClass("structure-item-percentage").attr({ type: "number", min: "0", max: "100", step: "0.01" }).val(item.percentage != null ? item.percentage : 0);
            const $base = $("<select>").addClass("structure-item-base")
                .append($("<option>").val("Basic").text("Basic"))
                .append($("<option>").val("Gross").text("Gross"));
            $base.val(item.percentageBase || "Basic");

            const $remove = $("<button>").attr({ type: "button", title: "Remove component", "aria-label": "Remove component" })
                .addClass("btn btn-sm btn-danger structure-item-remove").html("&times;");

            $component.on("change", function () {
                const component = componentById($(this).val());
                if (!component) { return; }
                $calc.val(component.calculationType || "Fixed");
                $amount.val(component.defaultAmount || 0);
                $percentage.val(component.percentage || 0);
                $base.val(component.percentageBase || "Basic");
            });

            $remove.on("click", function () { $row.remove(); });

            $row.append($("<td>").append($component))
                .append($("<td>").append($calc))
                .append($("<td>").append($amount))
                .append($("<td>").append($percentage))
                .append($("<td>").append($base))
                .append($("<td>").append($remove));
            $("#salaryStructureItemsBody").append($row);
        }

        function collectItems() {
            const items = [];
            $("#salaryStructureItemsBody tr").each(function (index) {
                const $row = $(this);
                items.push({
                    SalaryComponentId: $row.find(".structure-item-component").val(),
                    CalculationType: $row.find(".structure-item-calculation").val(),
                    Amount: $row.find(".structure-item-amount").val() || 0,
                    Percentage: $row.find(".structure-item-percentage").val() || 0,
                    PercentageBase: $row.find(".structure-item-base").val(),
                    DisplayOrder: index
                });
            });
            return items;
        }

        function resetForm() {
            document.getElementById("salaryStructureForm").reset();
            $("#salaryStructureId").val("");
            $("#salaryStructureItemsBody").empty();
            $("#salaryStructureEffectiveFrom").val(new Date().toISOString().slice(0, 10));
            $("#salaryStructurePayFrequency").val("Monthly");
            $("#salaryStructureCurrency").val("USD");
            $("#salaryStructureIsActive").prop("checked", true);
            $("#salaryStructureIsDefault").prop("checked", false);
            setSelectValue("#salaryStructureBranch", "");
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillSelects();
                resetForm();
                addItemRow({});
                $("#salaryStructureModalTitle").text("New salary structure");
                $("#salaryStructureSave").text("Create structure");
                App.openModal($("#salaryStructureModal"));
            });
        }

        function openEditModal(data) {
            if (!data) { return; }
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillSelects();
                resetForm();
                $("#salaryStructureModalTitle").text("Edit salary structure");
                $("#salaryStructureSave").text("Save changes");
                $("#salaryStructureId").val(data.id);
                $("#salaryStructureName").val(data.name || "");
                $("#salaryStructureCode").val(data.code || "");
                setSelectValue("#salaryStructureBranch", data.branchId || "");
                $("#salaryStructureEffectiveFrom").val(App.dateOnly(data.effectiveFrom));
                $("#salaryStructurePayFrequency").val(data.payFrequency || "Monthly");
                $("#salaryStructureCurrency").val(data.currency || "USD");
                $("#salaryStructureIsDefault").prop("checked", Boolean(data.isDefault));
                $("#salaryStructureIsActive").prop("checked", Boolean(data.isActive));
                $("#salaryStructureDescription").val(data.description || "");
                (data.items || []).forEach(function (item) {
                    addItemRow({
                        salaryComponentId: item.salaryComponentId,
                        calculationType: item.calculationType,
                        amount: item.amount,
                        percentage: item.percentage,
                        percentageBase: item.percentageBase
                    });
                });
                if (!(data.items || []).length) { addItemRow({}); }
                App.openModal($("#salaryStructureModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) { return; }
            pendingDelete = data;
            $("#deleteSalaryStructureName").text(data.name || "this structure");
            $("#deleteSalaryStructureError").prop("hidden", true).text("");
            App.openModal($("#deleteSalaryStructureModal"));
        }

        $("#salaryStructureAddItem").on("click", function () {
            if (!lookups) { return; }
            addItemRow({});
        });

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);
            const id = $("#salaryStructureId").val();
            const isEdit = Boolean(id);
            const items = collectItems();
            const payload = {
                Name: $("#salaryStructureName").val(),
                Code: $("#salaryStructureCode").val(),
                BranchId: $("#salaryStructureBranch").val() || null,
                EffectiveFrom: $("#salaryStructureEffectiveFrom").val(),
                PayFrequency: $("#salaryStructurePayFrequency").val(),
                Currency: $("#salaryStructureCurrency").val(),
                IsDefault: $("#salaryStructureIsDefault").is(":checked"),
                IsActive: $("#salaryStructureIsActive").is(":checked"),
                Description: $("#salaryStructureDescription").val(),
                ItemsJson: JSON.stringify(items),
                __RequestVerificationToken: antiForgeryToken
            };
            const $button = $("#salaryStructureSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#salaryStructureModal"));
                    toast("success", response.message || "Saved.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save salary structures.");
                    } else {
                        toast("error", "Unable to save the salary structure.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        $("#confirmDeleteSalaryStructure").on("click", function () {
            if (!pendingDelete) { return; }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteSalaryStructureError").prop("hidden", true).text("");
            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteSalaryStructureModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Salary structure deleted.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteSalaryStructureError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else {
                        toast("error", "Unable to delete the salary structure.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New structure</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a salary structure",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("SalaryStructureGrid", {
            title: "Salary Structures",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET" })
                    .fail(function () { toast("error", "Failed to load salary structures."); });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "name", headerName: "Structure", flex: 1.4, minWidth: 170,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>" +
                            '<div class="muted">' + App.escapeHtml(params.data.code || "") + "</div>";
                    }
                },
                { field: "branchName", headerName: "Company / branch", flex: 1, minWidth: 130, valueFormatter: function (p) { return p.value || "All companies"; } },
                { field: "effectiveFrom", headerName: "Effective from", flex: 0.8, minWidth: 105, valueFormatter: function (p) { return App.formatDate(p.value); } },
                { field: "payFrequency", headerName: "Frequency", flex: 0.7, minWidth: 90 },
                {
                    field: "items", headerName: "Components", flex: 1.3, minWidth: 180,
                    valueGetter: function (p) { return (p.data && p.data.items ? p.data.items.length : 0); },
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        const names = (params.data.items || []).map(function (i) { return i.componentName; });
                        return "<strong>" + (params.data.items || []).length + "</strong>" +
                            (names.length ? '<div class="muted">' + App.escapeHtml(names.join(", ")) + "</div>" : "");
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
                    nameGetter: function (data) { return data.name || "structure"; }
                })
            ]
        });
    });
})(window.jQuery);
