/* =========================================================
 * Accounts - Voucher Entry
 * Record balanced double-entry vouchers with multi-line
 * debit/credit rows, jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("VoucherEntries.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("VoucherEntriesPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = $('#voucherEntriesAntiForgery input[name="__RequestVerificationToken"]').val() ||
            $('input[name="__RequestVerificationToken"]').first().val();
        const icons = window.AppIcons || {};
        const escapeHtml = CommonGrid.escapeHtml;

        let grid = null;
        let accounts = [];
        let accountsLoaded = false;
        let accountsRequest = null;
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

        function round2(value) {
            return Math.round((Number(value) || 0) * 100) / 100;
        }

        function parseAmount(value) {
            const parsed = Number(String(value === null || value === undefined ? "" : value).replace(/,/g, ""));
            return Number.isFinite(parsed) ? round2(Math.max(parsed, 0)) : 0;
        }

        function formatAmount(value) {
            return (Number(value) || 0).toLocaleString(undefined, {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2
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

        /* -----------------------------------------------------
         * Load data and summary
         * --------------------------------------------------- */
        function loadAccounts() {
            if (accountsLoaded) {
                return $.Deferred().resolve(accounts).promise();
            }

            if (accountsRequest) {
                return accountsRequest;
            }

            accountsRequest = ajax({ url: config.accountsUrl, method: "GET" })
                .then(function (rows) {
                    accounts = Array.isArray(rows) ? rows : [];
                    accountsLoaded = true;
                    accountsRequest = null;
                    return accounts;
                }, function () {
                    accountsRequest = null;
                    return $.Deferred().reject().promise();
                });

            return accountsRequest;
        }

        function updateSummary(summary) {
            if (!summary) {
                return;
            }

            $("#voucherTotalCount").text(summary.voucherCount);
            $("#voucherPostedCount").text(summary.postedCount);
            $("#voucherTotalValue").text(formatAmount(summary.totalValue));
            $("#voucherChipCount").text(summary.voucherCount);
            $("#voucherDraftCount").text(summary.draftCount);
            $("#voucherPostedChipCount").text(summary.postedCount);
            $("#voucherHeroInsight").text(summary.insight || "");
            $("#voucherHeroTitle").text(
                Number(summary.voucherCount) === 0
                    ? "Record your first balanced voucher"
                    : "Every voucher and its debit/credit lines"
            );
        }

        function loadSummary() {
            return ajax({ url: config.summaryUrl, method: "GET" })
                .done(updateSummary)
                .fail(function () {
                    toast("error", "Failed to load the voucher summary.");
                });
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .then(function (rows) {
                    const vouchers = Array.isArray(rows) ? rows : [];
                    loadSummary();
                    return vouchers;
                })
                .fail(function () {
                    toast("error", "Failed to load vouchers.");
                });
        }

        function refreshAll() {
            if (grid) {
                grid.refresh();
            }
            loadSummary();
        }

        /* -----------------------------------------------------
         * Voucher form lines
         * --------------------------------------------------- */
        function createAccountOptions(selectedId) {
            const $select = $("<select></select>")
                .addClass("voucher-line-account")
                .attr("aria-label", "Ledger account");

            $select.append($("<option></option>").val("").text("Choose account..."));

            accounts
                .slice()
                .sort(function (left, right) {
                    return String(left.code || "").localeCompare(String(right.code || ""));
                })
                .forEach(function (account) {
                    const label = (account.code || "") + " - " + (account.name || "") +
                        (account.isActive === false ? " (Inactive)" : "");
                    $select.append($("<option></option>").val(account.id).text(label));
                });

            if (selectedId) {
                $select.val(String(selectedId));
            }

            return $select;
        }

        function addLine(line) {
            const data = line || {};
            const $row = $("<div></div>").addClass("voucher-line-row");

            const $account = createAccountOptions(data.accountId);
            const $description = $("<input type=\"text\" />")
                .addClass("voucher-line-desc")
                .attr("maxlength", 500)
                .attr("placeholder", "Optional line description")
                .attr("autocomplete", "off")
                .attr("aria-label", "Line description")
                .val(data.description || "");
            const $debit = $("<input type=\"number\" />")
                .addClass("voucher-line-debit")
                .attr("min", "0")
                .attr("step", "0.01")
                .attr("inputmode", "decimal")
                .attr("placeholder", "0.00")
                .attr("aria-label", "Debit amount")
                .val(data.debitAmount ? data.debitAmount : "");
            const $credit = $("<input type=\"number\" />")
                .addClass("voucher-line-credit")
                .attr("min", "0")
                .attr("step", "0.01")
                .attr("inputmode", "decimal")
                .attr("placeholder", "0.00")
                .attr("aria-label", "Credit amount")
                .val(data.creditAmount ? data.creditAmount : "");
            const $remove = $("<button type=\"button\"></button>")
                .addClass("icon-btn icon-btn-delete voucher-remove-line")
                .attr("title", "Remove line")
                .attr("aria-label", "Remove line")
                .html(icons.trash || '<i class="fa-solid fa-trash-can" aria-hidden="true"></i>');

            $row.append($account, $description, $debit, $credit, $remove);
            $("#voucherLineRows").append($row);
            recalcVoucherTotals();
        }

        function recalcVoucherTotals() {
            const $rows = $("#voucherLineRows .voucher-line-row");
            let totalDebit = 0;
            let totalCredit = 0;
            let invalidLines = 0;

            $rows.each(function () {
                const $row = $(this);
                const debit = parseAmount($row.find(".voucher-line-debit").val());
                const credit = parseAmount($row.find(".voucher-line-credit").val());
                totalDebit += debit;
                totalCredit += credit;
                if ((debit > 0) === (credit > 0)) {
                    invalidLines += 1;
                }
            });

            totalDebit = round2(totalDebit);
            totalCredit = round2(totalCredit);
            const difference = round2(totalDebit - totalCredit);

            $("#voucherTotalDebit").text(formatAmount(totalDebit));
            $("#voucherTotalCredit").text(formatAmount(totalCredit));
            $("#voucherBalanceDifference").text(formatAmount(difference));

            $rows.find(".voucher-remove-line").prop("disabled", $rows.length <= 2);

            const $state = $("#voucherBalanceState");
            $state.removeClass("is-balanced is-unbalanced");

            let stateText = "Enter at least two lines with equal total debits and credits.";
            let summaryText = $rows.length + (($rows.length === 1) ? " line." : " lines.");

            if ($rows.length >= 2 && totalDebit > 0 && difference === 0 && invalidLines === 0) {
                $state.addClass("is-balanced");
                stateText = "Voucher is balanced. Total debits equal total credits.";
                summaryText = $rows.length + " lines ready to save.";
            } else if ($rows.length >= 2 && (totalDebit > 0 || totalCredit > 0)) {
                $state.addClass("is-unbalanced");
                if (totalDebit !== totalCredit) {
                    stateText = "Out of balance by " + formatAmount(Math.abs(difference)) + ".";
                } else if (totalDebit <= 0) {
                    stateText = "Enter debit or credit amounts greater than zero.";
                } else {
                    stateText = "Each line must contain either a debit or a credit amount, not both or neither.";
                }
            }

            $state.find("span").text(stateText);
            $("#voucherLineSummary").text(summaryText);
        }

        function clearFormErrors() {
            $("#voucherEntryFormError").prop("hidden", true).text("");
            $("#voucherEntryForm [data-field-error]").text("");
        }

        function showFormErrors(response) {
            clearFormErrors();

            if (response && response.message) {
                $("#voucherEntryFormError").text(response.message).prop("hidden", false);
            }

            let firstInvalid = null;
            let lineErrorShown = false;

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    let $target = $('#voucherEntryForm [data-field-error="' + field + '"]');

                    if (!$target.length && field.indexOf("Lines") === 0) {
                        $target = $('#voucherEntryForm [data-field-error="Lines"]');
                        lineErrorShown = true;
                    }

                    if ($target.length && text) {
                        if ($target.attr("data-field-error") !== "Lines" || !lineErrorShown || !$target.text()) {
                            $target.text(text);
                        }
                        if (!firstInvalid) {
                            const $row = $target.closest(".voucher-line-row");
                            firstInvalid = $row.length
                                ? $row.find("select, input").first()
                                : $target.closest(".field").find("input, select, textarea").first();
                        }
                    }
                });
            }

            if (!firstInvalid && $("#voucherEntryFormError").prop("hidden") === false) {
                firstInvalid = $("#voucherEntryModal").find("input:not([type=hidden]), select, textarea").first();
            }

            if (firstInvalid && firstInvalid.length && !firstInvalid.prop("disabled")) {
                firstInvalid.trigger("focus");
            }
        }

        function resetForm() {
            const form = document.getElementById("voucherEntryForm");
            form.reset();
            $("#voucherEntryId").val("");
            $("#voucherEntryDate").val(config.defaultVoucherDate || "");
            $("#voucherEntryType").val("1");
            $("#voucherEntryStatus").val("0");
            $("#voucherEntryReference").val("");
            $("#voucherEntryNotes").val("");
            $("#voucherLineRows").empty();
            clearFormErrors();
            addLine();
            addLine();
            recalcVoucherTotals();
        }

        function openCreateModal() {
            loadAccounts()
                .done(function () {
                    resetForm();
                    $("#voucherEntryModalTitle").text("New voucher");
                    $("#voucherEntryModalSub").text("Enter voucher details and balanced debit/credit lines.");
                    $("#voucherEntryNumberNote").text("Voucher number is generated automatically.");
                    $("#voucherEntrySubmitText").text("Save voucher");
                    openModal($("#voucherEntryModal"));
                })
                .fail(function () {
                    toast("error", "Failed to load ledger accounts.");
                });
        }

        function openEditModal(id) {
            loadAccounts()
                .done(function () {
                    ajax({ url: makeUrl(config.getUrl, id), method: "GET" })
                        .done(function (voucher) {
                            resetForm();
                            $("#voucherLineRows").empty();
                            $("#voucherEntryId").val(voucher.id);
                            $("#voucherEntryModalTitle").text("Edit " + (voucher.voucherNumber || "voucher"));
                            $("#voucherEntryModalSub").text("Update voucher details and balanced debit/credit lines.");
                            $("#voucherEntryNumberNote").text("Editing " + (voucher.voucherNumber || "voucher") + ".");
                            $("#voucherEntrySubmitText").text("Save changes");
                            $("#voucherEntryDate").val(String(voucher.voucherDate || "").slice(0, 10));
                            $("#voucherEntryType").val(String(voucher.voucherType));
                            $("#voucherEntryStatus").val(String(voucher.status));
                            $("#voucherEntryReference").val(voucher.reference || "");
                            $("#voucherEntryNotes").val(voucher.notes || "");

                            (voucher.lines || []).forEach(function (line) {
                                addLine({
                                    accountId: line.accountId,
                                    description: line.description,
                                    debitAmount: line.debitAmount,
                                    creditAmount: line.creditAmount
                                });
                            });

                            while ($("#voucherLineRows .voucher-line-row").length < 2) {
                                addLine();
                            }

                            recalcVoucherTotals();
                            openModal($("#voucherEntryModal"));
                        })
                        .fail(function () {
                            toast("error", "Unable to load that voucher.");
                        });
                })
                .fail(function () {
                    toast("error", "Failed to load ledger accounts.");
                });
        }

        function openViewModal(id) {
            ajax({ url: makeUrl(config.getUrl, id), method: "GET" })
                .done(function (voucher) {
                    renderVoucherView(voucher);
                    openModal($("#voucherViewModal"));
                })
                .fail(function () {
                    toast("error", "Unable to load that voucher.");
                });
        }

        function renderVoucherView(voucher) {
            $("#voucherViewModalTitle").text(voucher.voucherNumber || "Voucher");
            $("#voucherViewModalSub").text(
                (voucher.voucherTypeLabel || "") + " · " +
                (voucher.voucherDate ? String(voucher.voucherDate).slice(0, 10) : "") + " · " +
                (voucher.statusLabel || "")
            );

            const meta = "" +
                '<div class="voucher-view-meta">' +
                    "<div><span>Voucher date</span><strong>" + escapeHtml(String(voucher.voucherDate || "").slice(0, 10)) + "</strong></div>" +
                    "<div><span>Type</span><strong>" + escapeHtml(voucher.voucherTypeLabel || "") + "</strong></div>" +
                    "<div><span>Status</span><strong>" + escapeHtml(voucher.statusLabel || "") + "</strong></div>" +
                    "<div><span>Reference</span><strong>" + escapeHtml(voucher.reference || "-") + "</strong></div>" +
                    "<div><span>Created by</span><strong>" + escapeHtml(voucher.createdBy || "-") + "</strong></div>" +
                    "<div><span>Line count</span><strong>" + escapeHtml((voucher.lines || []).length) + "</strong></div>" +
                "</div>" +
                (voucher.notes
                    ? '<p class="muted" style="margin:0 0 14px">' + escapeHtml(voucher.notes) + "</p>"
                    : "");

            let rows = "";
            (voucher.lines || []).forEach(function (line) {
                rows += "<tr>" +
                    "<td><strong>" + escapeHtml(line.accountCode || "") + "</strong><br /><small>" + escapeHtml(line.accountName || "") + "</small></td>" +
                    "<td>" + escapeHtml(line.description || "-") + "</td>" +
                    '<td class="is-numeric">' + (Number(line.debitAmount) > 0 ? escapeHtml(formatAmount(line.debitAmount)) : "-") + "</td>" +
                    '<td class="is-numeric">' + (Number(line.creditAmount) > 0 ? escapeHtml(formatAmount(line.creditAmount)) : "-") + "</td>" +
                    "</tr>";
            });

            const table = "" +
                '<table class="voucher-view-table">' +
                    "<thead><tr><th>Account</th><th>Description</th><th class=\"is-numeric\">Debit</th><th class=\"is-numeric\">Credit</th></tr></thead>" +
                    "<tbody>" + rows + "</tbody>" +
                    "<tfoot><tr><td colspan=\"2\">Totals</td>" +
                    "<td class=\"is-numeric\">" + escapeHtml(formatAmount(voucher.totalDebit)) + "</td>" +
                    "<td class=\"is-numeric\">" + escapeHtml(formatAmount(voucher.totalCredit)) + "</td></tr></tfoot>" +
                "</table>";

            $("#voucherViewBody").html(meta + table);
        }

        function openDeleteModal(row) {
            pendingDelete = row;
            $("#voucherDeleteModal #voucherDeleteName").text(row.voucherNumber || "this voucher");
            $("#voucherDeleteName").text(row.voucherNumber || "this voucher");
            openModal($("#voucherDeleteModal"));
        }

        /* -----------------------------------------------------
         * Form events
         * --------------------------------------------------- */
        $("#voucherAddLine").on("click", function () {
            addLine();
        });

        $("#voucherLineRows").on("click", ".voucher-remove-line", function () {
            if ($("#voucherLineRows .voucher-line-row").length <= 2) {
                return;
            }
            $(this).closest(".voucher-line-row").remove();
            recalcVoucherTotals();
        });

        $("#voucherLineRows").on("input", ".voucher-line-debit", function () {
            if (parseAmount($(this).val()) > 0) {
                $(this).closest(".voucher-line-row").find(".voucher-line-credit").val("");
            }
            recalcVoucherTotals();
        });

        $("#voucherLineRows").on("input", ".voucher-line-credit", function () {
            if (parseAmount($(this).val()) > 0) {
                $(this).closest(".voucher-line-row").find(".voucher-line-debit").val("");
            }
            recalcVoucherTotals();
        });

        $("#voucherEntryForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            const id = $("#voucherEntryId").val();
            const isEdit = Boolean(id);
            const data = {
                __RequestVerificationToken: antiForgeryToken,
                VoucherDate: $("#voucherEntryDate").val(),
                VoucherType: Number($("#voucherEntryType").val()),
                Status: Number($("#voucherEntryStatus").val()),
                Reference: $("#voucherEntryReference").val(),
                Notes: $("#voucherEntryNotes").val()
            };

            $("#voucherLineRows .voucher-line-row").each(function (index) {
                const $row = $(this);
                data["Lines[" + index + "].AccountId"] = $row.find(".voucher-line-account").val() || "";
                data["Lines[" + index + "].Description"] = $.trim($row.find(".voucher-line-desc").val() || "");
                data["Lines[" + index + "].DebitAmount"] = parseAmount($row.find(".voucher-line-debit").val());
                data["Lines[" + index + "].CreditAmount"] = parseAmount($row.find(".voucher-line-credit").val());
            });

            const $saveButton = $("#voucherEntrySubmit").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: data
            })
                .done(function (response) {
                    closeModal($("#voucherEntryModal"));
                    toast("success", response.message || (isEdit ? "Voucher updated." : "Voucher created."));
                    refreshAll();
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save vouchers.");
                    } else {
                        toast("error", "Unable to save the voucher.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#voucherConfirmDelete").on("click", function () {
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
                    closeModal($("#voucherDeleteModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Voucher deleted.");
                    refreshAll();
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        closeModal($("#voucherDeleteModal"));
                        pendingDelete = null;
                        toast("error", xhr.responseJSON.message || "Unable to delete the voucher.");
                        refreshAll();
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete vouchers.");
                    } else if (xhr.status === 404) {
                        closeModal($("#voucherDeleteModal"));
                        pendingDelete = null;
                        toast("warning", "That voucher no longer exists.");
                        refreshAll();
                    } else {
                        toast("error", "Unable to delete the voucher.");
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
        function typeClass(row) {
            switch (Number(row.voucherType)) {
                case 1: return "coa-type-asset";
                case 2: return "coa-type-liability";
                case 3: return "coa-type-revenue";
                case 4: return "coa-type-equity";
                default: return "badge-muted";
            }
        }

        function renderActions(params) {
            if (!params.data) {
                return "";
            }

            const row = params.data;
            const posted = Number(row.status) === 1;
            const wrap = document.createElement("div");
            wrap.className = "cg-row-actions";
            let hasAction = false;

            const viewButton = document.createElement("button");
            viewButton.type = "button";
            viewButton.className = "icon-btn icon-btn-view";
            viewButton.title = "View " + row.voucherNumber;
            viewButton.setAttribute("aria-label", viewButton.title);
            viewButton.innerHTML = icons.view || '<i class="fa-solid fa-eye" aria-hidden="true"></i>';
            viewButton.addEventListener("click", function () {
                openViewModal(row.id);
            });
            wrap.appendChild(viewButton);
            hasAction = true;

            if (canUpdate) {
                const editButton = document.createElement("button");
                editButton.type = "button";
                editButton.className = "icon-btn icon-btn-edit";
                editButton.disabled = posted;
                editButton.title = posted ? "Posted vouchers cannot be edited" : "Edit " + row.voucherNumber;
                editButton.setAttribute("aria-label", editButton.title);
                editButton.innerHTML = icons.edit || '<i class="fa-solid fa-pen-to-square" aria-hidden="true"></i>';
                if (!posted) {
                    editButton.addEventListener("click", function () {
                        openEditModal(row.id);
                    });
                }
                wrap.appendChild(editButton);
                hasAction = true;
            }

            if (canDelete) {
                const deleteButton = document.createElement("button");
                deleteButton.type = "button";
                deleteButton.className = "icon-btn icon-btn-delete";
                deleteButton.disabled = posted;
                deleteButton.title = posted ? "Posted vouchers cannot be deleted" : "Delete " + row.voucherNumber;
                deleteButton.setAttribute("aria-label", deleteButton.title);
                deleteButton.innerHTML = icons.trash || '<i class="fa-solid fa-trash-can" aria-hidden="true"></i>';
                if (!posted) {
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
                html: (icons.add || '<i class="fa-solid fa-plus" aria-hidden="true"></i>') + "<span>New voucher</span>",
                className: "cg-btn cg-btn-primary",
                title: "Record a balanced voucher",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("VoucherEntriesGrid", {
            title: "Voucher Entries",
            countLabel: "Showing {count} vouchers",
            searchPlaceholder: "Search vouchers...",
            exportFileName: "voucher-entries.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "voucherNumber",
                    headerName: "Voucher",
                    flex: 0.9,
                    minWidth: 145,
                    sort: "desc",
                    cellRenderer: function (params) {
                        return params.data
                            ? '<span class="voucher-number">' + escapeHtml(params.value) + "</span>"
                            : "";
                    }
                },
                {
                    field: "voucherDate",
                    headerName: "Date",
                    flex: 0.75,
                    minWidth: 120,
                    valueFormatter: function (params) {
                        return CommonGrid.date(params.value);
                    }
                },
                {
                    field: "voucherTypeLabel",
                    headerName: "Type",
                    flex: 0.7,
                    minWidth: 105,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return '<span class="badge coa-type-badge ' + typeClass(params.data) + '">' +
                            escapeHtml(params.value) + "</span>";
                    }
                },
                {
                    field: "reference",
                    headerName: "Reference",
                    flex: 1.1,
                    minWidth: 160,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return params.value
                            ? escapeHtml(params.value)
                            : '<span class="muted">-</span>';
                    }
                },
                {
                    field: "statusLabel",
                    headerName: "Status",
                    flex: 0.7,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const posted = Number(params.data.status) === 1;
                        return '<span class="badge voucher-status-badge ' +
                            (posted ? "voucher-status-posted" : "voucher-status-draft") + '">' +
                            escapeHtml(params.value) + "</span>";
                    }
                },
                {
                    field: "totalDebit",
                    headerName: "Debit",
                    flex: 0.85,
                    minWidth: 125,
                    type: "rightAligned",
                    valueFormatter: function (params) {
                        return formatAmount(params.value);
                    }
                },
                {
                    field: "totalCredit",
                    headerName: "Credit",
                    flex: 0.85,
                    minWidth: 125,
                    type: "rightAligned",
                    valueFormatter: function (params) {
                        return formatAmount(params.value);
                    }
                },
                {
                    field: "lineCount",
                    headerName: "Lines",
                    flex: 0.55,
                    minWidth: 80,
                    filter: false,
                    type: "rightAligned"
                },
                {
                    field: "createdBy",
                    headerName: "Created By",
                    flex: 0.9,
                    minWidth: 140,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return params.value
                            ? escapeHtml(params.value)
                            : '<span class="muted">-</span>';
                    }
                },
                {
                    field: "creationTime",
                    headerName: "Created",
                    flex: 0.85,
                    minWidth: 145,
                    valueFormatter: function (params) {
                        return CommonGrid.dateTime(params.value);
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.7,
                    minWidth: 120,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: renderActions
                }
            ]
        });
    });
})(window.jQuery);
