/* =========================================================
 * Accounts - Chart of Accounts
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("ChartOfAccounts.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("ChartOfAccountsGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = $('#chartOfAccountsAntiForgery input[name="__RequestVerificationToken"]').val() ||
            $('input[name="__RequestVerificationToken"]').first().val();

        const icons = window.AppIcons || {};
        const escapeHtml = CommonGrid.escapeHtml;

        let grid = null;
        let accounts = [];
        let pendingDelete = null;
        let lastFocusedElement = null;

        function toast(type, message) {
            if (window.SmartToast && typeof window.SmartToast[type] === "function") {
                window.SmartToast[type](message);
            }
        }

        function makeUrl(template, id) {
            return String(template || "").replace("__id__", encodeURIComponent(id));
        }

        function ajax(options) {
            return $.ajax($.extend({
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            }, options));
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .done(function (rows) {
                    accounts = Array.isArray(rows) ? rows : [];
                })
                .fail(function () {
                    toast("error", "Failed to load the chart of accounts.");
                });
        }

        function openModal($modal) {
            lastFocusedElement = document.activeElement;
            $modal.prop("hidden", false).addClass("is-open").attr("aria-hidden", "false");
            $("body").addClass("modal-open");

            window.setTimeout(function () {
                const $field = $modal.find("input:not([type=hidden]), select, textarea").first();
                ($field.length ? $field : $modal.find("button").first()).trigger("focus");
            }, 30);
        }

        function closeModal($modal) {
            $modal.prop("hidden", true).removeClass("is-open").attr("aria-hidden", "true");
            if (!$(".modal.is-open").length) {
                $("body").removeClass("modal-open");
            }

            if (lastFocusedElement && typeof lastFocusedElement.focus === "function") {
                lastFocusedElement.focus();
                lastFocusedElement = null;
            }
        }

        function clearFormErrors() {
            $("#chartOfAccountFormError").prop("hidden", true).text("");
            $("#chartOfAccountForm [data-field-error]").text("");
        }

        function showFormErrors(response) {
            clearFormErrors();

            if (response && response.message) {
                $("#chartOfAccountFormError").text(response.message).prop("hidden", false);
            }

            let firstInvalid = null;

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    const $target = $('#chartOfAccountForm [data-field-error="' + field + '"]');

                    if ($target.length && text) {
                        $target.text(text);
                        if (!firstInvalid) {
                            firstInvalid = $target.closest(".field").find("input, select, textarea").first();
                        }
                    }
                });
            }

            if (firstInvalid && firstInvalid.length && !firstInvalid.prop("disabled")) {
                firstInvalid.trigger("focus");
            }
        }

        function collectDescendantIds(rootId) {
            const ids = new Set([rootId]);
            let changed = true;

            while (changed) {
                changed = false;
                accounts.forEach(function (account) {
                    if (account.parentAccountId && ids.has(account.parentAccountId) && !ids.has(account.id)) {
                        ids.add(account.id);
                        changed = true;
                    }
                });
            }

            return ids;
        }

        function renderParentOptions(selectedParentId, excludeId) {
            const $select = $("#chartOfAccountParent");
            const selected = selectedParentId ? String(selectedParentId) : "";
            const type = Number($("#chartOfAccountType").val());
            const excluded = excludeId ? collectDescendantIds(excludeId) : new Set();

            $select.empty();
            $select.append($("<option></option>").val("").text("No parent (top-level account)"));

            accounts
                .filter(function (account) {
                    return Number(account.accountType) === type && !excluded.has(account.id);
                })
                .slice()
                .sort(function (left, right) {
                    return String(left.code || "").localeCompare(String(right.code || ""));
                })
                .forEach(function (account) {
                    $select.append(
                        $("<option></option>")
                            .val(account.id)
                            .text((account.code || "") + " - " + (account.name || ""))
                    );
                });

            if (selected && $select.find("option").filter(function () { return this.value === selected; }).length) {
                $select.val(selected);
            } else {
                $select.val("");
            }
        }

        function resetForm() {
            const form = document.getElementById("chartOfAccountForm");
            form.reset();
            $("#chartOfAccountId").val("");
            $("#chartOfAccountType").prop("disabled", false).val("1");
            $("#chartOfAccountTypeHint").prop("hidden", true);
            $("#chartOfAccountActive").prop("checked", true);
            clearFormErrors();
        }

        function openCreateModal() {
            resetForm();
            renderParentOptions("", null);
            $("#chartOfAccountModalTitle").text("New account");
            $("#chartOfAccountSaveText").text("Create account");
            openModal($("#chartOfAccountModal"));
        }

        function openEditModal(data) {
            resetForm();
            const hasChildren = Number(data.childCount) > 0;

            $("#chartOfAccountModalTitle").text("Edit account");
            $("#chartOfAccountSaveText").text("Save changes");
            $("#chartOfAccountId").val(data.id);
            $("#chartOfAccountCode").val(data.code || "");
            $("#chartOfAccountName").val(data.name || "");
            $("#chartOfAccountType").val(String(data.accountType)).prop("disabled", hasChildren);
            $("#chartOfAccountTypeHint").prop("hidden", !hasChildren);
            $("#chartOfAccountDescription").val(data.description || "");
            $("#chartOfAccountActive").prop("checked", data.isActive === true);
            renderParentOptions(data.parentAccountId || "", data.id);
            openModal($("#chartOfAccountModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteChartOfAccountName").text((data.code || "") + " - " + (data.name || "this account"));
            openModal($("#deleteChartOfAccountModal"));
        }

        function refreshAll() {
            if (grid) {
                grid.refresh();
            }
        }

        /* -----------------------------------------------------
         * Form events
         * --------------------------------------------------- */
        $("#chartOfAccountType").on("change", function () {
            const currentId = $("#chartOfAccountId").val() || null;
            renderParentOptions("", currentId);
        });

        $("#chartOfAccountForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            const id = $("#chartOfAccountId").val();
            const isEdit = Boolean(id);
            const parentId = $("#chartOfAccountParent").val() || "";
            const payload = {
                Code: $("#chartOfAccountCode").val(),
                Name: $("#chartOfAccountName").val(),
                AccountType: Number($("#chartOfAccountType").val()),
                ParentAccountId: parentId,
                Description: $("#chartOfAccountDescription").val(),
                IsActive: $("#chartOfAccountActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#chartOfAccountSave").prop("disabled", true);
            const request = ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            });

            request
                .done(function (response) {
                    closeModal($("#chartOfAccountModal"));
                    toast("success", response.message || (isEdit ? "Account updated." : "Account created."));
                    refreshAll();
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save accounts.");
                    } else {
                        toast("error", "Unable to save the account.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteChartOfAccount").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    closeModal($("#deleteChartOfAccountModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Account deleted.");
                    refreshAll();
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        closeModal($("#deleteChartOfAccountModal"));
                        pendingDelete = null;
                        toast("error", xhr.responseJSON.message || "Unable to delete the account.");
                        refreshAll();
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete accounts.");
                    } else if (xhr.status === 404) {
                        closeModal($("#deleteChartOfAccountModal"));
                        pendingDelete = null;
                        toast("warning", "That account no longer exists.");
                        refreshAll();
                    } else {
                        toast("error", "Unable to delete the account.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("[data-modal-close]").on("click", function () {
            closeModal($(this).closest(".modal"));
        });

        $(".modal").on("mousedown", function (event) {
            if (event.target === this) {
                closeModal($(this));
            }
        });

        $(document).on("keydown", function (event) {
            if (event.key === "Escape") {
                const $open = $(".modal.is-open").last();
                if ($open.length) {
                    closeModal($open);
                }
            }
        });

        /* -----------------------------------------------------
         * Grid
         * --------------------------------------------------- */
        function accountTypeClass(row) {
            switch (Number(row.accountType)) {
                case 1: return "coa-type-asset";
                case 2: return "coa-type-liability";
                case 3: return "coa-type-equity";
                case 4: return "coa-type-revenue";
                case 5: return "coa-type-expense";
                default: return "badge-muted";
            }
        }

        function renderActions(params) {
            if (!params.data) {
                return "";
            }

            const row = params.data;
            const wrap = document.createElement("div");
            wrap.className = "cg-row-actions";
            let hasAction = false;

            if (canUpdate) {
                const editButton = document.createElement("button");
                editButton.type = "button";
                editButton.className = "icon-btn icon-btn-edit";
                editButton.title = "Edit " + row.code;
                editButton.setAttribute("aria-label", editButton.title);
                editButton.innerHTML = icons.edit || '<i class="fa-solid fa-pen-to-square" aria-hidden="true"></i>';
                editButton.addEventListener("click", function () {
                    openEditModal(row);
                });
                wrap.appendChild(editButton);
                hasAction = true;
            }

            if (canDelete) {
                const blocked = Number(row.childCount) > 0;
                const deleteButton = document.createElement("button");
                deleteButton.type = "button";
                deleteButton.className = "icon-btn icon-btn-delete";
                deleteButton.disabled = blocked;
                deleteButton.title = blocked
                    ? "Delete or move the subaccounts first"
                    : "Delete " + row.code;
                deleteButton.setAttribute("aria-label", deleteButton.title);
                deleteButton.innerHTML = icons.trash || '<i class="fa-solid fa-trash-can" aria-hidden="true"></i>';
                if (!blocked) {
                    deleteButton.addEventListener("click", function () {
                        openDeleteModal(row);
                    });
                }
                wrap.appendChild(deleteButton);
                hasAction = true;
            }

            return hasAction ? wrap : '<span class="muted">-</span>';
        }

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: (icons.add || '<i class="fa-solid fa-plus" aria-hidden="true"></i>') + "<span>New account</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a ledger account",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("ChartOfAccountsGrid", {
            title: "Chart of Accounts",
            countLabel: "Showing {count} accounts",
            searchPlaceholder: "Search accounts...",
            exportFileName: "chart-of-accounts.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "code",
                    headerName: "Code",
                    flex: 0.65,
                    minWidth: 110,
                    sort: "asc",
                    cellRenderer: function (params) {
                        return params.data
                            ? '<span class="coa-code">' + escapeHtml(params.value) + "</span>"
                            : "";
                    }
                },
                {
                    field: "name",
                    headerName: "Account",
                    flex: 1.5,
                    minWidth: 220,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const childCount = Number(params.data.childCount) || 0;
                        let meta = escapeHtml(params.data.description || "No description");
                        if (childCount > 0) {
                            meta += ' <span class="coa-child-count">' +
                                childCount + " " + (childCount === 1 ? "subaccount" : "subaccounts") +
                                "</span>";
                        }

                        return '<span class="coa-name-cell">' +
                            "<strong>" + escapeHtml(params.data.name) + "</strong>" +
                            "<small>" + meta + "</small>" +
                            "</span>";
                    }
                },
                {
                    field: "accountTypeLabel",
                    headerName: "Type",
                    flex: 0.8,
                    minWidth: 120,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return '<span class="badge coa-type-badge ' + accountTypeClass(params.data) + '">' +
                            escapeHtml(params.value) + "</span>";
                    }
                },
                {
                    field: "normalBalance",
                    headerName: "Normal Balance",
                    flex: 0.75,
                    minWidth: 130,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const credit = String(params.value).toLowerCase() === "credit";
                        return '<span class="coa-balance ' + (credit ? "coa-balance-credit" : "coa-balance-debit") + '">' +
                            escapeHtml(params.value) + "</span>";
                    }
                },
                {
                    field: "parentAccountName",
                    headerName: "Parent Account",
                    flex: 1.25,
                    minWidth: 200,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        if (!params.data.parentAccountId) {
                            return '<span class="muted">Root account</span>';
                        }

                        return '<span class="coa-parent-cell">' +
                            (params.data.parentAccountCode
                                ? '<span class="coa-parent-code">' + escapeHtml(params.data.parentAccountCode) + "</span>"
                                : "") +
                            "<span>" + escapeHtml(params.data.parentAccountName || "Parent account") + "</span>" +
                            "</span>";
                    }
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 0.65,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? CommonGrid.statusBadge(params.value) : "";
                    }
                },
                {
                    field: "creationTime",
                    headerName: "Created",
                    flex: 0.85,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return CommonGrid.dateTime(params.value);
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.65,
                    minWidth: 105,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: renderActions
                }
            ]
        });
    });
})(window.jQuery);
