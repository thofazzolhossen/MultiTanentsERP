/* =========================================================
 * Customer Collections
 * Record customer payments and allocate one collection across
 * multiple outstanding sales invoices.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("CustomerCollections.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("CustomerCollectionsPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const canCreate = config.canCreate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = $('#ccAntiForgery input[name="__RequestVerificationToken"]').val() ||
            $('input[name="__RequestVerificationToken"]').first().val();
        const icons = window.AppIcons || {};

        let grid = null;
        let pendingDelete = null;
        let lastFocusedElement = null;

        function toast(type, message) {
            if (window.SmartToast && typeof window.SmartToast[type] === "function") {
                window.SmartToast[type](message);
            }
        }

        function escapeHtml(value) {
            return String(value === null || value === undefined ? "" : value)
                .replace(/&/g, "&amp;")
                .replace(/</g, "&lt;")
                .replace(/>/g, "&gt;")
                .replace(/"/g, "&quot;")
                .replace(/'/g, "&#39;");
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

        function setText(id, value) {
            const element = document.getElementById(id);
            if (element) {
                element.textContent = value;
            }
        }

        function parseNumber(value) {
            const number = Number(value);
            return Number.isFinite(number) ? number : 0;
        }

        function round2(value) {
            return Math.round((parseNumber(value) + Number.EPSILON) * 100) / 100;
        }

        function formatAmount(value) {
            return parseNumber(value).toFixed(2);
        }

        function money(value, currency, decimals) {
            const amount = parseNumber(value);
            const code = String(currency || "USD").toUpperCase();
            const digits = typeof decimals === "number" ? decimals : 2;

            try {
                return new Intl.NumberFormat("en-US", {
                    style: "currency",
                    currency: code,
                    minimumFractionDigits: digits,
                    maximumFractionDigits: digits
                }).format(amount);
            } catch (error) {
                return code + " " + amount.toFixed(digits);
            }
        }

        function formatDate(value) {
            if (!value) {
                return "-";
            }

            const parts = String(value).slice(0, 10).split("-");
            if (parts.length !== 3) {
                return escapeHtml(value);
            }

            const months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
            const month = Number(parts[1]);
            if (!month || month < 1 || month > 12) {
                return escapeHtml(value);
            }

            return parts[2] + " " + months[month - 1] + " " + parts[0];
        }

        function badge(label, tone) {
            const safeTone = ["success", "info", "warning", "danger", "muted"].indexOf(String(tone || "")) >= 0
                ? tone
                : "muted";
            return '<span class="sd-badge is-' + safeTone + '">' + escapeHtml(label) + "</span>";
        }

        /* -----------------------------------------------------
         * Modals
         * --------------------------------------------------- */
        function openModal($modal) {
            lastFocusedElement = document.activeElement;
            $modal.prop("hidden", false).addClass("is-open").attr("aria-hidden", "false");
            $("body").addClass("modal-open");

            window.setTimeout(function () {
                const $field = $modal.find("input:not([type=hidden]):not([type=radio]):not(:disabled), select, textarea").first();
                ($field.length ? $field : $modal.find("button").first()).trigger("focus");
            }, 30);
        }

        function closeModal($modal) {
            const current = $modal || $(".modal.is-open").last();
            if (!current || !current.length) {
                return;
            }

            current.prop("hidden", true).removeClass("is-open").attr("aria-hidden", "true");
            if (!$(".modal.is-open").length) {
                $("body").removeClass("modal-open");
            }

            if (lastFocusedElement && typeof lastFocusedElement.focus === "function") {
                lastFocusedElement.focus();
                lastFocusedElement = null;
            }
        }

        /* -----------------------------------------------------
         * Hero summary
         * --------------------------------------------------- */
        function applySummary(summary) {
            if (!summary) {
                return;
            }

            const count = Number(summary.collectionCount) || 0;
            const outstandingCount = Number(summary.outstandingInvoiceCount) || 0;

            setText("ccHeroTitle", count === 0
                ? "Allocate customer collections across outstanding invoices"
                : "Every customer collection and how it was applied");
            setText("ccHeroInsight", summary.insight || "");
            setText("ccTotalCollected", money(summary.totalCollected, "USD", 0));
            setText("ccTotalAllocated", money(summary.totalAllocated, "USD", 0));
            setText("ccUnallocatedAmount", money(summary.unallocatedAmount, "USD", 0));
            setText("ccOutstandingBalance", money(summary.outstandingInvoiceBalance, "USD", 0));
            setText("ccCollectionCount", String(count));
            setText("ccOutstandingInvoiceCount", String(outstandingCount));
            setText("ccTotalChipCount", String(count));
            setText("ccAllocatedChip", money(summary.totalAllocated, "USD", 0));
            setText("ccOutstandingChipCount", String(outstandingCount));
        }

        function loadSummary() {
            return ajax({ url: config.summaryUrl, method: "GET" })
                .done(applySummary)
                .fail(function () {
                    toast("error", "Failed to refresh the customer collection summary.");
                });
        }

        /* -----------------------------------------------------
         * Grid
         * --------------------------------------------------- */
        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load customer collections.");
                });
        }

        function renderActions(params) {
            if (!params.data) {
                return "";
            }

            const row = params.data;
            const wrap = document.createElement("div");
            wrap.className = "cg-row-actions";

            const view = document.createElement("button");
            view.type = "button";
            view.className = "icon-btn icon-btn-view";
            view.title = "View " + row.collectionNumber;
            view.setAttribute("aria-label", view.title);
            view.innerHTML = icons.view || '<i class="fa-solid fa-eye" aria-hidden="true"></i>';
            view.addEventListener("click", function () {
                openViewModal(row);
            });
            wrap.appendChild(view);

            if (canDelete) {
                const remove = document.createElement("button");
                remove.type = "button";
                remove.className = "icon-btn icon-btn-delete";
                remove.title = "Delete " + row.collectionNumber;
                remove.setAttribute("aria-label", remove.title);
                remove.innerHTML = icons.trash || '<i class="fa-solid fa-trash-can" aria-hidden="true"></i>';
                remove.addEventListener("click", function () {
                    openDeleteModal(row);
                });
                wrap.appendChild(remove);
            }

            return wrap;
        }

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: (icons.add || '<i class="fa-solid fa-plus" aria-hidden="true"></i>') +
                    "<span>New collection</span>",
                className: "cg-btn cg-btn-primary",
                title: "Record a customer collection",
                onClick: function () {
                    openCreateModal();
                }
            });
        }

        grid = window.initGrid("CustomerCollectionsGrid", {
            title: "Customer Collections",
            exportFileName: "customer-collections.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "collectionNumber",
                    headerName: "Collection",
                    flex: 1.05,
                    minWidth: 145,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return '<span class="sd-doc-cell">' +
                            "<strong>" + escapeHtml(params.data.collectionNumber) + "</strong>" +
                            "<small>" + escapeHtml(formatDate(params.data.collectionDate)) + "</small>" +
                            "</span>";
                    }
                },
                {
                    field: "customerName",
                    headerName: "Customer",
                    flex: 1.35,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return '<span class="sd-doc-cell">' +
                            "<strong>" + escapeHtml(params.data.customerName) + "</strong>" +
                            "<small>" + escapeHtml(params.data.companyName || "") + "</small>" +
                            "</span>";
                    }
                },
                {
                    field: "paymentMethod",
                    headerName: "Payment",
                    flex: 1.05,
                    minWidth: 145,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return '<span class="sd-doc-cell">' +
                            "<strong>" + escapeHtml(params.data.paymentMethod || "Not specified") + "</strong>" +
                            "<small>" + escapeHtml(params.data.reference || "") + "</small>" +
                            "</span>";
                    }
                },
                {
                    field: "amount",
                    headerName: "Amount",
                    flex: 0.9,
                    minWidth: 120,
                    type: "numericColumn",
                    cellClass: "sd-num-cell",
                    cellRenderer: function (params) {
                        return params.data ? escapeHtml(money(params.value, params.data.currency)) : "";
                    }
                },
                {
                    field: "invoiceCount",
                    headerName: "Allocated to",
                    flex: 1.0,
                    minWidth: 135,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const count = Number(params.data.invoiceCount) || 0;
                        return '<span class="sd-doc-cell">' +
                            "<strong>" + count + " " + (count === 1 ? "invoice" : "invoices") + "</strong>" +
                            "<small>" + (count > 0 ? "Allocation recorded" : "No invoices") + "</small>" +
                            "</span>";
                    }
                },
                {
                    field: "notes",
                    headerName: "Notes",
                    flex: 1.1,
                    minWidth: 150,
                    cellRenderer: function (params) {
                        return params.data ? escapeHtml(params.data.notes || "") : "";
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.65,
                    minWidth: 95,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: renderActions
                }
            ]
        });

        function refreshAll() {
            if (grid) {
                grid.refresh();
            }
            loadSummary();
        }

        /* -----------------------------------------------------
         * Create collection modal
         * --------------------------------------------------- */
        function clearFormErrors() {
            $("#ccCollectionFormError").prop("hidden", true).text("");
            $("#ccCollectionForm [data-field-error]").text("");
        }

        function fieldKey(key) {
            const value = String(key || "");
            if (value.indexOf("Allocations") === 0) {
                return "Allocations";
            }
            if (value === "Form") {
                return "Form";
            }
            return value;
        }

        function showFormErrors(response) {
            clearFormErrors();

            if (response && response.message) {
                $("#ccCollectionFormError").text(response.message).prop("hidden", false);
            }

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    const key = fieldKey(field);
                    const $target = $('#ccCollectionForm [data-field-error="' + key + '"]');
                    if ($target.length) {
                        $target.text($target.text() ? $target.text() + " " + text : text);
                    }
                });
            }
        }

        function renderEligibleInvoices(invoices) {
            const list = invoices || [];
            $("#ccNoInvoices").prop("hidden", list.length > 0);

            if (!list.length) {
                $("#ccEligibleInvoices").empty();
                updateTotals();
                return;
            }

            const html = list.map(function (invoice) {
                const outstanding = formatAmount(invoice.outstandingAmount);
                const currency = invoice.currency || "USD";
                const customerLine = invoice.customerName
                    ? (escapeHtml(invoice.customerName) +
                        (invoice.companyName ? " · " + escapeHtml(invoice.companyName) : ""))
                    : "";
                const detailLine = escapeHtml(invoice.typeLabel || "") +
                    (invoice.salesOrderNumber ? " · " + escapeHtml(invoice.salesOrderNumber) : "") +
                    (invoice.salesOrderTitle ? " · " + escapeHtml(invoice.salesOrderTitle) : "");
                const dueLine = invoice.dueDate
                    ? "<small>Due " + escapeHtml(formatDate(invoice.dueDate)) + "</small>"
                    : "";

                return '<label class="cc-invoice-row" data-invoice-id="' + escapeHtml(invoice.invoiceId) +
                    '" data-outstanding="' + escapeHtml(outstanding) +
                    '" data-currency="' + escapeHtml(currency) + '">' +
                    '<input type="checkbox" class="cc-invoice-check" />' +
                    '<span class="cc-invoice-info">' +
                        "<strong>" + escapeHtml(invoice.invoiceNumber) + "</strong>" +
                        (customerLine ? "<small>" + customerLine + "</small>" : "") +
                        "<small>" + detailLine + "</small>" +
                    "</span>" +
                    '<span class="cc-invoice-due">' +
                        "<small>Outstanding</small>" +
                        "<strong>" + escapeHtml(money(invoice.outstandingAmount, currency)) + "</strong>" +
                        dueLine +
                    "</span>" +
                    '<span class="cc-invoice-allocation">' +
                        "<small>Allocate</small>" +
                        '<input type="number" class="cc-allocation-input" min="0" max="' + escapeHtml(outstanding) +
                        '" step="0.01" inputmode="decimal" placeholder="0.00" disabled />' +
                    "</span>" +
                "</label>";
            }).join("");

            $("#ccEligibleInvoices").html(html);
            updateTotals();
        }

        function loadEligibleInvoices() {
            return ajax({ url: config.eligibleInvoicesUrl, method: "GET" })
                .done(function (invoices) {
                    renderEligibleInvoices(invoices);
                })
                .fail(function () {
                    toast("error", "Failed to refresh outstanding sales invoices.");
                });
        }

        function collectAllocationRows() {
            const rows = [];
            $("#ccEligibleInvoices .cc-invoice-row").each(function () {
                const $row = $(this);
                const checked = $row.find(".cc-invoice-check").prop("checked");
                const value = round2($row.find(".cc-allocation-input").val());
                if (checked || value > 0) {
                    rows.push({
                        invoiceId: $row.attr("data-invoice-id"),
                        checked: checked,
                        amount: value,
                        outstanding: parseNumber($row.attr("data-outstanding")),
                        currency: $row.attr("data-currency") || "USD"
                    });
                }
            });
            return rows;
        }

        function updateTotals() {
            const rows = collectAllocationRows();
            const total = round2(rows.reduce(function (sum, row) {
                return sum + (row.checked ? Math.max(0, row.amount) : 0);
            }, 0));
            const selected = rows.filter(function (row) {
                return row.checked;
            });
            const currency = selected.length ? selected[0].currency : "USD";

            $("#ccCollectionAmount").val(formatAmount(total));

            if (!selected.length) {
                $("#ccAllocationSummary").text("Select invoices to allocate this collection.");
                return;
            }

            const invoiceWord = selected.length === 1 ? "invoice" : "invoices";
            $("#ccAllocationSummary").text(
                selected.length + " " + invoiceWord + " selected · " +
                money(total, currency) + " will be allocated.");
        }

        function resetCreateModal() {
            const form = document.getElementById("ccCollectionForm");
            if (form) {
                form.reset();
            }

            clearFormErrors();
            $("#ccCollectionDate").val(config.defaultCollectionDate || "");
            $("#ccPaymentMethod").val("");
            $("#ccReference").val("");
            $("#ccNotes").val("");
            $("#ccCollectionAmount").val("0.00");
            $("#ccAllocationSummary").text("Select invoices to allocate this collection.");
            $("#ccCollectionSubmit").prop("disabled", false);
        }

        function openCreateModal() {
            resetCreateModal();
            openModal($("#ccCollectionModal"));
            loadEligibleInvoices();
        }

        $("#ccEligibleInvoices").on("change", ".cc-invoice-check", function () {
            const $row = $(this).closest(".cc-invoice-row");
            const $input = $row.find(".cc-allocation-input");
            const checked = $(this).prop("checked");

            $input.prop("disabled", !checked);
            if (checked) {
                if (parseNumber($input.val()) <= 0) {
                    $input.val(formatAmount($row.attr("data-outstanding")));
                }
                $input.trigger("focus").trigger("select");
            } else {
                $input.val("");
            }

            updateTotals();
        });

        $("#ccEligibleInvoices").on("input", ".cc-allocation-input", function () {
            const $row = $(this).closest(".cc-invoice-row");
            const $input = $(this);
            const max = parseNumber($row.attr("data-outstanding"));
            let value = round2($input.val());

            if (value < 0) {
                value = 0;
            }
            if (value > max) {
                value = max;
            }

            if (value > 0) {
                $row.find(".cc-invoice-check").prop("checked", true);
            }

            updateTotals();
        });

        $("#ccEligibleInvoices").on("blur", ".cc-allocation-input", function () {
            const $input = $(this);
            if ($.trim($input.val()) !== "") {
                $input.val(formatAmount(parseNumber($input.val())));
            }
        });

        $("#ccCollectionForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            const rows = collectAllocationRows();
            const selected = rows.filter(function (row) {
                return row.checked;
            });

            if (!selected.length) {
                const message = "Select at least one sales invoice to allocate this collection to.";
                $("#ccCollectionFormError").text(message).prop("hidden", false);
                $('#ccCollectionForm [data-field-error="Allocations"]').text(message);
                return;
            }

            if (selected.some(function (row) { return row.amount <= 0; })) {
                const message = "Enter an allocation amount greater than zero for every selected invoice.";
                $("#ccCollectionFormError").text(message).prop("hidden", false);
                $('#ccCollectionForm [data-field-error="Allocations"]').text(message);
                return;
            }

            const tooHigh = selected.filter(function (row) {
                return row.amount > row.outstanding;
            })[0];
            if (tooHigh) {
                const message = "An allocation cannot exceed the invoice outstanding balance.";
                $("#ccCollectionFormError").text(message).prop("hidden", false);
                $('#ccCollectionForm [data-field-error="Allocations"]').text(message);
                return;
            }

            const total = round2(selected.reduce(function (sum, row) {
                return sum + row.amount;
            }, 0));

            const payload = {
                CollectionDate: $("#ccCollectionDate").val() || "",
                PaymentMethod: $.trim($("#ccPaymentMethod").val() || ""),
                Reference: $.trim($("#ccReference").val() || ""),
                Notes: $.trim($("#ccNotes").val() || ""),
                Amount: total.toFixed(2),
                __RequestVerificationToken: antiForgeryToken
            };

            selected.forEach(function (row, index) {
                payload["Allocations[" + index + "].SalesInvoiceId"] = row.invoiceId;
                payload["Allocations[" + index + "].Amount"] = row.amount.toFixed(2);
            });

            const $button = $("#ccCollectionSubmit").prop("disabled", true);

            ajax({
                url: config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    closeModal($("#ccCollectionModal"));
                    toast("success", response.message || "Customer collection recorded.");
                    refreshAll();
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to record customer collections.");
                    } else {
                        toast("error", "Unable to record the customer collection.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        /* -----------------------------------------------------
         * View collection modal
         * --------------------------------------------------- */
        function renderCollectionDetails(collection) {
            const currency = collection.currency || "USD";
            const allocations = collection.allocations || [];
            const allocationRows = allocations.map(function (allocation) {
                const dueDate = allocation.dueDate
                    ? "Due " + escapeHtml(formatDate(allocation.dueDate))
                    : "No due date";

                return '<div class="cc-view-allocation">' +
                    '<div class="cc-view-allocation-main">' +
                        "<strong>" + escapeHtml(allocation.invoiceNumber) + "</strong>" +
                        "<small>" + escapeHtml(allocation.salesOrderNumber || "") +
                            (allocation.salesOrderTitle ? " · " + escapeHtml(allocation.salesOrderTitle) : "") +
                        "</small>" +
                        "<small>" + dueDate + "</small>" +
                    "</div>" +
                    '<div class="cc-view-allocation-stats">' +
                        "<div><span>Invoice total</span><strong>" +
                            escapeHtml(money(allocation.invoiceTotal, currency)) + "</strong></div>" +
                        "<div><span>Allocated</span><strong>" +
                            escapeHtml(money(allocation.allocatedAmount, currency)) + "</strong></div>" +
                        "<div><span>Invoice due</span><strong>" +
                            escapeHtml(money(allocation.invoiceDueAmount, currency)) + "</strong></div>" +
                    "</div>" +
                "</div>";
            }).join("");

            return '<div class="cc-view-head">' +
                    "<div>" +
                        "<strong>" + escapeHtml(collection.collectionNumber) + "</strong>" +
                        " " + badge(allocations.length + " " + (allocations.length === 1 ? "invoice" : "invoices"), "success") +
                        "<div class=\"muted\">Collected " + escapeHtml(formatDate(collection.collectionDate)) + "</div>" +
                    "</div>" +
                    '<div class="cc-view-amount">' +
                        "<small>Collection amount</small>" +
                        "<strong>" + escapeHtml(money(collection.amount, currency)) + "</strong>" +
                    "</div>" +
                "</div>" +
                '<div class="so-overview-stats">' +
                    "<div><span>Customer</span><strong>" + escapeHtml(collection.customerName) + "</strong>" +
                        (collection.companyName ? '<small class="muted">' + escapeHtml(collection.companyName) + "</small>" : "") +
                    "</div>" +
                    "<div><span>Payment method</span><strong>" +
                        escapeHtml(collection.paymentMethod || "Not specified") + "</strong>" +
                        (collection.reference ? '<small class="muted">' + escapeHtml(collection.reference) + "</small>" : "") +
                    "</div>" +
                    "<div><span>Recorded by</span><strong>" +
                        escapeHtml(collection.preparedBy || "Sales team") + "</strong></div>" +
                "</div>" +
                (collection.customerEmail || collection.customerPhone
                    ? '<p class="muted cc-view-contact">' +
                        (collection.customerEmail ? "Email: " + escapeHtml(collection.customerEmail) + " " : "") +
                        (collection.customerPhone ? "Phone: " + escapeHtml(collection.customerPhone) : "") +
                      "</p>"
                    : "") +
                '<div class="cc-view-allocations">' +
                    '<h3>Invoice allocations</h3>' +
                    (allocationRows || '<p class="muted">No invoice allocations.</p>') +
                "</div>" +
                (collection.notes
                    ? '<div class="cc-view-notes"><span>Notes</span><p>' + escapeHtml(collection.notes) + "</p></div>"
                    : "");
        }

        function openViewModal(row) {
            if (!row || !row.id) {
                return;
            }

            $("#ccViewCollectionTitle").text("Collection " + (row.collectionNumber || ""));
            $("#ccViewCollectionSub").text(row.customerName || "");
            $("#ccViewCollectionBody").html('<p class="muted">Loading collection...</p>');
            openModal($("#ccViewCollectionModal"));

            ajax({ url: makeUrl(config.getUrl, row.id), method: "GET" })
                .done(function (collection) {
                    $("#ccViewCollectionBody").html(renderCollectionDetails(collection));
                })
                .fail(function (xhr) {
                    closeModal($("#ccViewCollectionModal"));
                    if (xhr.status === 404) {
                        toast("warning", "That customer collection no longer exists.");
                        refreshAll();
                    } else {
                        toast("error", "Unable to load the customer collection.");
                    }
                });
        }

        /* -----------------------------------------------------
         * Delete collection modal
         * --------------------------------------------------- */
        function openDeleteModal(row) {
            if (!row || !row.id) {
                return;
            }

            pendingDelete = row;
            $("#ccDeleteCollectionName").text(row.collectionNumber || "");
            openModal($("#ccDeleteCollectionModal"));
        }

        $("#ccConfirmDeleteCollection").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const collection = pendingDelete;
            const $button = $(this).prop("disabled", true);

            ajax({
                url: makeUrl(config.deleteUrl, collection.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    closeModal($("#ccDeleteCollectionModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Customer collection deleted.");
                    refreshAll();
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        closeModal($("#ccDeleteCollectionModal"));
                        pendingDelete = null;
                        toast("error", xhr.responseJSON.message || "Unable to delete the customer collection.");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete customer collections.");
                    } else if (xhr.status === 404) {
                        closeModal($("#ccDeleteCollectionModal"));
                        pendingDelete = null;
                        toast("warning", "That customer collection no longer exists.");
                        refreshAll();
                    } else {
                        toast("error", "Unable to delete the customer collection.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        /* -----------------------------------------------------
         * Events
         * --------------------------------------------------- */
        $("#ccAddCollection").on("click", function () {
            openCreateModal();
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

        loadSummary();
    });
})(window.jQuery);
