/* =========================================================
 * HRM Bonus & Incentive Entry
 * Bonus, incentive, commission and ex-gratia entry CRUD
 * with pay period and approval status.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("BonusIncentiveGrid");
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
        const formSelector = "#bonusIncentiveForm";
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
            App.fillSelect($("#bonusIncentiveFilterYear"), yearItems(), "All years");
            App.fillSelect($("#bonusIncentiveFilterMonth"), monthItems(), "All months");
            App.fillSelect($("#bonusIncentiveFilterBranch"), optionItems(lookups.branches), "All companies");
            App.fillSelect($("#bonusIncentiveFilterEmployee"), employeeItems(), "All employees");
        }

        function fillModalSelects() {
            if (!lookups) { return; }
            App.fillSelect($("#bonusIncentiveEmployee"), employeeItems(), "Select employee");
            App.fillSelect($("#bonusIncentiveBranch"), optionItems(lookups.branches), "Employee branch");
            const years = yearItems();
            const months = monthItems();
            $("#bonusIncentiveYear").empty();
            years.forEach(function (y) { $("#bonusIncentiveYear").append($("<option>").val(y.id).text(y.name)); });
            $("#bonusIncentiveMonth").empty();
            months.forEach(function (m) { $("#bonusIncentiveMonth").append($("<option>").val(m.id).text(m.name)); });
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); }
        }

        function filterParams() {
            const params = {};
            const year = $("#bonusIncentiveFilterYear").val();
            const month = $("#bonusIncentiveFilterMonth").val();
            const branchId = $("#bonusIncentiveFilterBranch").val();
            const employeeId = $("#bonusIncentiveFilterEmployee").val();
            const status = $("#bonusIncentiveFilterStatus").val();
            if (year) { params.payYear = year; }
            if (month) { params.payMonth = month; }
            if (branchId) { params.branchId = branchId; }
            if (employeeId) { params.employeeId = employeeId; }
            if (status) { params.status = status; }
            return params;
        }

        function resetForm() {
            document.getElementById("bonusIncentiveForm").reset();
            const now = new Date();
            $("#bonusIncentiveId").val("");
            $("#bonusIncentiveType").val("Bonus");
            $("#bonusIncentiveYear").val(String(now.getFullYear()));
            $("#bonusIncentiveMonth").val(String(now.getMonth() + 1));
            $("#bonusIncentiveStatus").val("Pending");
            $("#bonusIncentiveIsTaxable").prop("checked", true);
            setSelectValue("#bonusIncentiveEmployee", "");
            setSelectValue("#bonusIncentiveBranch", "");
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillModalSelects();
                resetForm();
                $("#bonusIncentiveModalTitle").text("New bonus / incentive entry");
                $("#bonusIncentiveSave").text("Create entry");
                App.openModal($("#bonusIncentiveModal"));
            });
        }

        function openEditModal(data) {
            if (!data) { return; }
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillModalSelects();
                resetForm();
                $("#bonusIncentiveModalTitle").text("Edit bonus / incentive entry");
                $("#bonusIncentiveSave").text("Save changes");
                $("#bonusIncentiveId").val(data.id);
                setSelectValue("#bonusIncentiveEmployee", data.employeeId);
                setSelectValue("#bonusIncentiveBranch", data.branchId || "");
                $("#bonusIncentiveType").val(data.entryType || "Bonus");
                $("#bonusIncentiveTitle").val(data.title || "");
                $("#bonusIncentiveYear").val(String(data.payYear));
                $("#bonusIncentiveMonth").val(String(data.payMonth));
                $("#bonusIncentiveAmount").val(data.amount);
                $("#bonusIncentiveStatus").val(data.status || "Pending");
                $("#bonusIncentiveIsTaxable").prop("checked", Boolean(data.isTaxable));
                $("#bonusIncentiveRemarks").val(data.remarks || "");
                App.openModal($("#bonusIncentiveModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) { return; }
            pendingDelete = data;
            $("#deleteBonusIncentiveName").text(data.title || "this entry");
            $("#deleteBonusIncentiveError").prop("hidden", true).text("");
            App.openModal($("#deleteBonusIncentiveModal"));
        }

        $("#bonusIncentiveFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) { grid.refresh(); }
        });

        $("#bonusIncentiveReset").on("click", function () {
            setSelectValue("#bonusIncentiveFilterYear", "");
            setSelectValue("#bonusIncentiveFilterMonth", "");
            setSelectValue("#bonusIncentiveFilterBranch", "");
            setSelectValue("#bonusIncentiveFilterEmployee", "");
            setSelectValue("#bonusIncentiveFilterStatus", "");
            if (grid) { grid.refresh(); }
        });

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);
            const id = $("#bonusIncentiveId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#bonusIncentiveEmployee").val(),
                BranchId: $("#bonusIncentiveBranch").val() || null,
                EntryType: $("#bonusIncentiveType").val(),
                Title: $("#bonusIncentiveTitle").val(),
                PayYear: $("#bonusIncentiveYear").val() || new Date().getFullYear(),
                PayMonth: $("#bonusIncentiveMonth").val() || (new Date().getMonth() + 1),
                Amount: $("#bonusIncentiveAmount").val() || 0,
                IsTaxable: $("#bonusIncentiveIsTaxable").is(":checked"),
                Status: $("#bonusIncentiveStatus").val(),
                Remarks: $("#bonusIncentiveRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };
            const $button = $("#bonusIncentiveSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#bonusIncentiveModal"));
                    toast("success", response.message || "Saved.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save bonus entries.");
                    } else {
                        toast("error", "Unable to save the bonus entry.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        $("#confirmDeleteBonusIncentive").on("click", function () {
            if (!pendingDelete) { return; }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteBonusIncentiveError").prop("hidden", true).text("");
            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteBonusIncentiveModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Bonus entry deleted.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteBonusIncentiveError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete bonus entries.");
                    } else {
                        toast("error", "Unable to delete the bonus entry.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New bonus / incentive</span>",
                className: "cg-btn cg-btn-primary",
                title: "Record a bonus or incentive entry",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("BonusIncentiveGrid", {
            title: "Bonus & Incentive Entries",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                    .fail(function () { toast("error", "Failed to load bonus entries."); });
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
                    field: "entryType", headerName: "Type", flex: 0.65, minWidth: 90,
                    cellRenderer: function (p) {
                        return p.data ? App.labelBadge(p.data.entryType, {
                            Bonus: "info", Incentive: "success", Commission: "warning", "Ex-gratia": "muted"
                        }) : "";
                    }
                },
                { field: "title", headerName: "Title", flex: 1.2, minWidth: 140 },
                {
                    field: "payYear", headerName: "Pay period", flex: 0.8, minWidth: 110,
                    valueGetter: function (p) { return p.data ? monthLabel(p.data.payMonth) + " " + p.data.payYear : ""; }
                },
                { field: "amount", headerName: "Amount", flex: 0.75, minWidth: 100, valueFormatter: function (p) { return App.formatAmount(p.value); } },
                {
                    field: "isTaxable", headerName: "Taxable", flex: 0.55, minWidth: 80,
                    cellRenderer: function (p) {
                        return p.data ? App.labelBadge(p.data.isTaxable ? "Yes" : "No", { Yes: "info", No: "muted" }) : "";
                    }
                },
                {
                    field: "status", headerName: "Status", flex: 0.7, minWidth: 90,
                    cellRenderer: function (p) {
                        if (!p.data) { return ""; }
                        return App.labelBadge(p.data.status, { Pending: "warning", Approved: "success", Rejected: "danger" });
                    }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    nameGetter: function (data) { return data.title || "bonus entry"; }
                })
            ]
        });

        loadLookups().then(function () { fillFilterSelects(); });
    });
})(window.jQuery);
