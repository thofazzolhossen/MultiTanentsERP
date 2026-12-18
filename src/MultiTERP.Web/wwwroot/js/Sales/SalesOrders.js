/* =========================================================
 * Sales Orders
 * Create one or many orders from quotations and manage
 * partial or full invoicing with cumulative order balances.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("SalesOrders.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("SalesOrdersPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = $('#salesOrdersAntiForgery input[name="__RequestVerificationToken"]').val() ||
            $('input[name="__RequestVerificationToken"]').first().val();
        const icons = window.AppIcons || {};

        let grid = null;
        let lastFocusedElement = null;
        let pendingDeleteOrder = null;
        let pendingDeleteInvoice = null;
        let activeOrder = null;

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

        function formatQty(value) {
            const text = parseNumber(value).toFixed(2).replace(/\.?0+$/, "");
            return text || "0";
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

        function pct(value) {
            const number = parseNumber(value);
            const text = number.toFixed(2).replace(/\.?0+$/, "");
            return (text || "0") + "%";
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
                const $field = $modal.find("input:not([type=hidden]):not([type=radio]), select, textarea").first();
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

            const count = Number(summary.orderCount) || 0;
            const draft = Number(summary.draftCount) || 0;
            const confirmed = Number(summary.confirmedCount) || 0;
            const partial = Number(summary.partiallyInvoicedCount) || 0;
            const fully = Number(summary.fullyInvoicedCount) || 0;
            const cancelled = Number(summary.cancelledCount) || 0;

            setText("soHeroTitle", count === 0
                ? "Turn accepted quotations into billable orders"
                : "Sales orders moving from order to invoice");
            setText("soHeroInsight", summary.insight || "");
            setText("soTotalValue", money(summary.totalValue, "USD", 0));
            setText("soInvoicedValue", money(summary.invoicedValue, "USD", 0));
            setText("soRemainingValue", money(summary.remainingValue, "USD", 0));
            setText("soOrderCount", String(count));
            setText("soDraftCount", String(draft));
            setText("soConfirmedCount", String(confirmed));
            setText("soPartialCount", String(partial));
            setText("soPartialChipCount", String(partial));
            setText("soFullyCount", String(fully));
            setText("soFullyChipCount", String(fully));
            setText("soCancelledCount", String(cancelled));
            $("#soCancelledChip").prop("hidden", cancelled <= 0);
        }

        function loadSummary() {
            return ajax({ url: config.summaryUrl, method: "GET" })
                .done(applySummary)
                .fail(function () {
                    toast("error", "Failed to refresh the sales order summary.");
                });
        }

        function refreshAll() {
            if (grid) {
                grid.refresh();
            }
            loadSummary();
        }

        /* -----------------------------------------------------
         * Grid
         * --------------------------------------------------- */
        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load sales orders.");
                });
        }

        function renderActions(params) {
            if (!params.data) {
                return "";
            }

            const row = params.data;
            const status = Number(row.status);
            const hasInvoices = Number(row.invoiceCount) > 0;
            const wrap = document.createElement("div");
            wrap.className = "cg-row-actions";

            const invoices = document.createElement("button");
            invoices.type = "button";
            invoices.className = "icon-btn icon-btn-invoice";
            invoices.title = "Manage invoices for " + row.orderNumber;
            invoices.setAttribute("aria-label", invoices.title);
            invoices.innerHTML = icons.invoice || '<i class="fa-solid fa-file-invoice-dollar" aria-hidden="true"></i>';
            invoices.addEventListener("click", function () {
                openInvoiceModal(row.id);
            });
            wrap.appendChild(invoices);

            if (canUpdate && !hasInvoices && status !== 4 && status !== 2 && status !== 3) {
                const edit = document.createElement("button");
                edit.type = "button";
                edit.className = "icon-btn icon-btn-edit";
                edit.title = "Edit " + row.orderNumber;
                edit.setAttribute("aria-label", edit.title);
                edit.innerHTML = icons.edit || '<i class="fa-solid fa-pen-to-square" aria-hidden="true"></i>';
                edit.addEventListener("click", function () {
                    openEditOrder(row);
                });
                wrap.appendChild(edit);
            }

            if (canDelete && !hasInvoices) {
                const remove = document.createElement("button");
                remove.type = "button";
                remove.className = "icon-btn icon-btn-delete";
                remove.title = "Delete " + row.orderNumber;
                remove.setAttribute("aria-label", remove.title);
                remove.innerHTML = icons.trash || '<i class="fa-solid fa-trash-can" aria-hidden="true"></i>';
                remove.addEventListener("click", function () {
                    openDeleteOrderModal(row);
                });
                wrap.appendChild(remove);
            }

            return wrap;
        }

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: (icons.add || '<i class="fa-solid fa-plus" aria-hidden="true"></i>') +
                    "<span>New sales order</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a new sales order",
                onClick: function () {
                    openOrderEditor(null);
                }
            });
        }

        grid = window.initGrid("SalesOrdersGrid", {
            title: "Sales Orders",
            exportFileName: "sales-orders.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "orderNumber",
                    headerName: "Order",
                    flex: 1.25,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return '<span class="sd-doc-cell">' +
                            "<strong>" + escapeHtml(params.data.orderNumber) + "</strong>" +
                            "<small>" + escapeHtml(params.data.title) + "</small>" +
                            "</span>";
                    }
                },
                {
                    field: "quotationNumber",
                    headerName: "Quotation",
                    flex: 1.05,
                    minWidth: 160,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        if (!params.value) {
                            return '<span class="muted">Manual order</span>';
                        }

                        return '<span class="sd-doc-cell">' +
                            "<strong>" + escapeHtml(params.value) + "</strong>" +
                            "<small>Linked quotation</small>" +
                            "</span>";
                    }
                },
                {
                    field: "customerName",
                    headerName: "Customer",
                    flex: 1.3,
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
                    field: "issueDate",
                    headerName: "Ordered",
                    flex: 0.75,
                    minWidth: 110,
                    cellRenderer: function (params) {
                        return params.data ? escapeHtml(formatDate(params.value)) : "";
                    }
                },
                {
                    field: "total",
                    headerName: "Total",
                    flex: 0.9,
                    minWidth: 120,
                    type: "numericColumn",
                    cellClass: "sd-num-cell",
                    cellRenderer: function (params) {
                        return params.data ? escapeHtml(money(params.value, params.data.currency)) : "";
                    }
                },
                {
                    field: "invoicedTotal",
                    headerName: "Invoiced",
                    flex: 1.05,
                    minWidth: 145,
                    type: "numericColumn",
                    cellClass: "sd-num-cell",
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const count = Number(params.data.invoiceCount) || 0;
                        const dueCount = Number(params.data.dueInvoiceCount) || 0;
                        return '<span class="sd-doc-cell so-grid-money">' +
                            "<strong>" + escapeHtml(money(params.data.invoicedTotal, params.data.currency)) + "</strong>" +
                            "<small>" + count + " " + (count === 1 ? "invoice" : "invoices") + " · " +
                                dueCount + " due " + (dueCount === 1 ? "invoice" : "invoices") + "</small>" +
                            "</span>";
                    }
                },
                {
                    field: "remainingAmount",
                    headerName: "Balance",
                    flex: 0.9,
                    minWidth: 120,
                    type: "numericColumn",
                    cellClass: "sd-num-cell",
                    cellRenderer: function (params) {
                        return params.data ? escapeHtml(money(params.value, params.data.currency)) : "";
                    }
                },
                {
                    field: "statusLabel",
                    headerName: "Status",
                    flex: 0.8,
                    minWidth: 125,
                    cellRenderer: function (params) {
                        return params.data
                            ? badge(params.data.statusLabel, params.data.statusTone)
                            : "";
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.75,
                    minWidth: 150,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: renderActions
                }
            ]
        });

        /* -----------------------------------------------------
         * Order editor
         * --------------------------------------------------- */
        function clearOrderFormErrors() {
            $("#soOrderFormError").prop("hidden", true).text("");
            $("#soOrderForm [data-field-error]").text("");
        }

        function orderFieldKey(key) {
            const value = String(key || "");
            if (value.indexOf("Items") === 0) {
                return "Items";
            }
            return value;
        }

        function showOrderFormErrors(response) {
            clearOrderFormErrors();

            if (response && response.message) {
                $("#soOrderFormError").text(response.message).prop("hidden", false);
            }

            let firstInvalid = null;

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    const targetKey = orderFieldKey(field);
                    const $target = $('#soOrderForm [data-field-error="' + targetKey + '"]');

                    if ($target.length) {
                        $target.text($target.text() ? $target.text() + " " + text : text);
                        if (!firstInvalid) {
                            if (targetKey === "Items") {
                                firstInvalid = $("#soItems .sd-item-desc").first();
                            } else {
                                const $input = $target.closest(".field").find("input, select, textarea").first();
                                firstInvalid = $input.length ? $input : $target;
                            }
                        }
                    }
                });
            }

            if (firstInvalid && firstInvalid.length) {
                firstInvalid.trigger("focus");
            }
        }

        function addItemRow(item) {
            const data = item || {};
            const $row = $(
                '<div class="sd-item-row">' +
                    '<input type="text" class="sd-item-desc" maxlength="500" placeholder="Describe the product or service" autocomplete="off" />' +
                    '<input type="number" class="sd-item-qty" min="0.01" step="0.01" inputmode="decimal" value="1" />' +
                    '<input type="number" class="sd-item-price" min="0" step="0.01" inputmode="decimal" value="0" />' +
                    '<span class="sd-item-total">0.00</span>' +
                    '<button type="button" class="icon-btn icon-btn-delete sd-remove-item" title="Remove line" aria-label="Remove line">' +
                        (icons.trash || '<i class="fa-solid fa-trash-can" aria-hidden="true"></i>') +
                    "</button>" +
                "</div>"
            );

            $row.find(".sd-item-desc").val(data.description || "");
            $row.find(".sd-item-qty").val(data.quantity !== undefined && data.quantity !== null ? data.quantity : 1);
            $row.find(".sd-item-price").val(data.unitPrice !== undefined && data.unitPrice !== null ? data.unitPrice : 0);

            $("#soItems").append($row);
        }

        function recalcOrderTotals() {
            const currency = ($("#soCurrency").val() || "USD").toUpperCase();
            let subtotal = 0;
            let taxPercent = 0;

            $("#soItems .sd-item-row").each(function () {
                const $row = $(this);
                const quantity = parseNumber($row.find(".sd-item-qty").val());
                const price = parseNumber($row.find(".sd-item-price").val());
                const lineTotal = round2(quantity * price);

                subtotal += lineTotal;
                $row.find(".sd-item-total").text(money(lineTotal, currency));
            });

            subtotal = round2(subtotal);
            const discount = Math.min(Math.max(parseNumber($("#soDiscountAmount").val()), 0), subtotal);
            taxPercent = Math.min(Math.max(parseNumber($("#soTaxPercent").val()), 0), 100);
            const taxable = round2(subtotal - discount);
            const taxAmount = round2(taxable * taxPercent / 100);
            const total = round2(taxable + taxAmount);

            setText("soSubtotal", money(subtotal, currency));
            setText("soDiscountDisplay", "-" + money(discount, currency));
            setText("soTaxLabel", "Tax (" + pct(taxPercent) + ")");
            setText("soTaxDisplay", money(taxAmount, currency));
            setText("soTotalDisplay", money(total, currency));
        }

        function ensureCurrencyOption(currency) {
            const code = String(currency || "USD").toUpperCase();
            if ($("#soCurrency option").filter(function () { return this.value === code; }).length === 0) {
                $("#soCurrency").append(new Option(code, code));
            }
            $("#soCurrency").val(code);
        }

        function resetOrderEditor() {
            const form = document.getElementById("soOrderForm");
            if (form) {
                form.reset();
            }

            clearOrderFormErrors();
            $("#soOrderId").val("");
            $("#soLeadId").val("");
            $("#soQuotationSelect").val("").trigger("change.select2");
            $("#soItems").empty();
            ensureCurrencyOption("USD");
            $("#soDiscountAmount").val("0");
            $("#soTaxPercent").val("0");
            $("#soIssueDate").val(config.defaultIssueDate || "");
            $("#soDeliveryDate").val(config.defaultDeliveryDate || "");
            $("#soStatus").val("0");
            addItemRow();
            recalcOrderTotals();
        }

        function applyQuotation(quotationId, forceTitle) {
            if (!quotationId) {
                return;
            }

            const $option = $("#soQuotationSelect option").filter(function () {
                return String(this.value).toLowerCase() === String(quotationId).toLowerCase();
            }).first();

            if (!$option.length) {
                return;
            }

            const title = $option.attr("data-title") || "";
            const customer = $option.attr("data-customer") || "";
            const company = $option.attr("data-company") || "";
            const email = $option.attr("data-email") || "";
            const phone = $option.attr("data-phone") || "";
            const address = $option.attr("data-address") || "";
            const leadId = $option.attr("data-lead-id") || "";
            const currency = $option.attr("data-currency") || "USD";
            const notes = $option.attr("data-notes") || "";
            const terms = $option.attr("data-terms") || "";
            const discount = parseNumber($option.attr("data-discount"));
            const tax = parseNumber($option.attr("data-tax"));

            let items = [];
            try {
                items = JSON.parse($option.attr("data-items") || "[]");
            } catch (error) {
                items = [];
            }

            $("#soTitle").val(forceTitle || !$("#soTitle").val()
                ? "Sales order - " + (title || company || customer)
                : $("#soTitle").val());
            $("#soCustomerName").val(customer);
            $("#soCompanyName").val(company);
            $("#soCustomerEmail").val(email);
            $("#soCustomerPhone").val(phone);
            $("#soCustomerAddress").val(address);
            $("#soLeadId").val(leadId);
            ensureCurrencyOption(currency);
            $("#soNotes").val(notes);
            $("#soTerms").val(terms);
            $("#soDiscountAmount").val(discount);
            $("#soTaxPercent").val(tax);

            $("#soItems").empty();
            if (items.length) {
                items.forEach(function (item) {
                    addItemRow({
                        description: item.Description !== undefined ? item.Description : item.description,
                        quantity: item.Quantity !== undefined ? item.Quantity : item.quantity,
                        unitPrice: item.UnitPrice !== undefined ? item.UnitPrice : item.unitPrice
                    });
                });
            } else {
                addItemRow();
            }

            recalcOrderTotals();
        }

        function openOrderEditor(data, options) {
            resetOrderEditor();
            const settings = options || {};

            if (data && data.id) {
                $("#soOrderId").val(data.id);
                $("#soQuotationSelect").val(data.quotationId || "").trigger("change.select2");
                $("#soLeadId").val(data.leadId || "");
                $("#soTitle").val(data.title || "");
                $("#soCustomerName").val(data.customerName || "");
                $("#soCompanyName").val(data.companyName || "");
                $("#soCustomerEmail").val(data.customerEmail || "");
                $("#soCustomerPhone").val(data.customerPhone || "");
                $("#soCustomerAddress").val(data.customerAddress || "");
                $("#soIssueDate").val(String(data.issueDate || "").slice(0, 10));
                $("#soDeliveryDate").val(data.deliveryDate ? String(data.deliveryDate).slice(0, 10) : "");
                ensureCurrencyOption(data.currency || "USD");
                $("#soDiscountAmount").val(data.discountAmount !== undefined ? data.discountAmount : 0);
                $("#soTaxPercent").val(data.taxPercent !== undefined ? data.taxPercent : 0);
                $("#soNotes").val(data.notes || "");
                $("#soTerms").val(data.terms || "");
                $("#soStatus").val(String(Number(data.status) || 0));

                $("#soItems").empty();
                const items = data.items && data.items.length ? data.items : [{}];
                items.forEach(function (item) {
                    addItemRow(item);
                });

                $("#soOrderModalTitle").text("Edit sales order");
                $("#soOrderModalSub").text((data.orderNumber || "") + " - " + (data.customerName || ""));
                $("#soSaveOrderText").text("Save changes");
                recalcOrderTotals();
            } else {
                $("#soOrderModalTitle").text("New sales order");
                $("#soOrderModalSub").text("Create an order manually or prefill it from a quotation.");
                $("#soSaveOrderText").text("Save sales order");
            }

            openModal($("#soOrderModal"));

            if (settings.quotationId) {
                $("#soQuotationSelect").val(settings.quotationId).trigger("change.select2");
                applyQuotation(settings.quotationId, true);
            }
        }

        function openEditOrder(row) {
            if (!row || !row.id) {
                return;
            }

            ajax({ url: makeUrl(config.getUrl, row.id), method: "GET" })
                .done(function (order) {
                    openOrderEditor(order);
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to open this sales order.");
                    } else if (xhr.status === 404) {
                        toast("warning", "That sales order no longer exists.");
                        refreshAll();
                    } else {
                        toast("error", "Unable to load the sales order.");
                    }
                });
        }

        function collectOrderPayload() {
            const data = {
                Title: $.trim($("#soTitle").val() || ""),
                CustomerName: $.trim($("#soCustomerName").val() || ""),
                CompanyName: $.trim($("#soCompanyName").val() || ""),
                CustomerEmail: $.trim($("#soCustomerEmail").val() || ""),
                CustomerPhone: $.trim($("#soCustomerPhone").val() || ""),
                CustomerAddress: $.trim($("#soCustomerAddress").val() || ""),
                IssueDate: $("#soIssueDate").val() || "",
                Currency: ($("#soCurrency").val() || "USD").toUpperCase(),
                Notes: $.trim($("#soNotes").val() || ""),
                Terms: $.trim($("#soTerms").val() || ""),
                DiscountAmount: parseNumber($("#soDiscountAmount").val()),
                TaxPercent: parseNumber($("#soTaxPercent").val()),
                Status: Number($("#soStatus").val() || 0),
                __RequestVerificationToken: antiForgeryToken
            };

            const quotationId = $("#soQuotationSelect").val();
            if (quotationId) {
                data.QuotationId = quotationId;
            }

            const leadId = $("#soLeadId").val();
            if (leadId) {
                data.LeadId = leadId;
            }

            const deliveryDate = $("#soDeliveryDate").val();
            if (deliveryDate) {
                data.DeliveryDate = deliveryDate;
            }

            $("#soItems .sd-item-row").each(function (index) {
                const $row = $(this);
                data["Items[" + index + "].Description"] = $.trim($row.find(".sd-item-desc").val() || "");
                data["Items[" + index + "].Quantity"] = parseNumber($row.find(".sd-item-qty").val());
                data["Items[" + index + "].UnitPrice"] = parseNumber($row.find(".sd-item-price").val());
            });

            return data;
        }

        /* -----------------------------------------------------
         * Delete order
         * --------------------------------------------------- */
        function openDeleteOrderModal(row) {
            pendingDeleteOrder = row;
            $("#soDeleteOrderName").text((row.orderNumber || "Sales order") + " for " + (row.customerName || "this customer"));
            openModal($("#soDeleteOrderModal"));
        }

        /* -----------------------------------------------------
         * Invoices workspace
         * --------------------------------------------------- */
        function openInvoiceModal(orderId) {
            if (!orderId) {
                return;
            }

            ajax({ url: makeUrl(config.getUrl, orderId), method: "GET" })
                .done(function (order) {
                    renderInvoiceModal(order);
                    openModal($("#soInvoiceModal"));
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to view this sales order.");
                    } else if (xhr.status === 404) {
                        toast("warning", "That sales order no longer exists.");
                        refreshAll();
                    } else {
                        toast("error", "Unable to load the sales order invoices.");
                    }
                });
        }

        function reloadInvoiceModal(orderId) {
            return ajax({ url: makeUrl(config.getUrl, orderId), method: "GET" })
                .done(function (order) {
                    renderInvoiceModal(order);
                })
                .fail(function () {
                    toast("error", "Unable to refresh the sales order balance.");
                });
        }

        function renderInvoiceOverview(order) {
            const currency = order.currency || "USD";
            const quotation = order.quotationNumber
                ? '<span class="so-overview-quote"><i class="fa-solid fa-link" aria-hidden="true"></i> ' +
                    escapeHtml(order.quotationNumber) + "</span>"
                : "";

            $("#soInvoiceOverview").html(
                '<div class="so-overview-head">' +
                    "<div>" +
                        badge(order.statusLabel, order.statusTone) +
                        " <strong>" + escapeHtml(order.orderNumber) + "</strong>" +
                        " <span>" + escapeHtml(order.title) + "</span>" +
                    "</div>" +
                    '<div class="so-overview-customer">' +
                        "<span>" + escapeHtml(order.customerName) + "</span>" +
                        (order.companyName ? '<small class="muted">' + escapeHtml(order.companyName) + "</small>" : "") +
                        quotation +
                    "</div>" +
                "</div>" +
                '<div class="so-overview-stats">' +
                    "<div><span>Order total</span><strong>" + money(order.total, currency) + "</strong></div>" +
                    "<div><span>Invoiced</span><strong>" + money(order.invoicedTotal, currency) + "</strong>" +
                        '<small class="muted">' + (Number(order.dueInvoiceCount) || 0) + " due " +
                            ((Number(order.dueInvoiceCount) || 0) === 1 ? "invoice" : "invoices") + "</small></div>" +
                    "<div><span>Remaining to bill</span><strong>" + money(order.remainingAmount, currency) + "</strong></div>" +
                "</div>"
            );
        }

        function renderInvoiceList(order) {
            const currency = order.currency || "USD";
            const invoices = order.invoices || [];
            $("#soInvoiceCountLabel").text(invoices.length + " " + (invoices.length === 1 ? "invoice" : "invoices"));

            if (!invoices.length) {
                $("#soInvoiceList").html(
                    '<p class="muted so-empty">No invoices have been raised against this order yet. ' +
                    "Create a partial invoice for a milestone or a full invoice to close it.</p>"
                );
                return;
            }

            const html = invoices.map(function (invoice) {
                const tone = invoice.isFullInvoice ? "success" : "warning";
                const lines = (invoice.items || []).map(function (item) {
                    return '<span class="so-invoice-line-summary">' +
                        "<span>" + escapeHtml(item.description) + " &times; " + formatQty(item.quantity) + "</span>" +
                        "<strong>" + escapeHtml(money(item.lineTotal, currency)) + "</strong>" +
                        "</span>";
                }).join("");

                const due = invoice.dueDate
                    ? " · Due " + escapeHtml(formatDate(invoice.dueDate))
                    : "";
                const notes = invoice.notes
                    ? '<p class="so-invoice-notes">' + escapeHtml(invoice.notes) + "</p>"
                    : "";
                const remove = canDelete
                    ? '<button type="button" class="icon-btn icon-btn-delete so-invoice-delete" ' +
                      'data-invoice-id="' + escapeHtml(invoice.id) + '" title="Delete invoice ' +
                      escapeHtml(invoice.invoiceNumber) + '" aria-label="Delete invoice">' +
                      (icons.trash || '<i class="fa-solid fa-trash-can" aria-hidden="true"></i>') +
                      "</button>"
                    : "";

                return '<article class="so-invoice-card">' +
                    '<div class="so-invoice-card-head">' +
                        "<div>" +
                            "<strong>" + escapeHtml(invoice.invoiceNumber) + "</strong> " +
                            badge(invoice.typeLabel, tone) +
                            '<small class="muted">Issued ' + escapeHtml(formatDate(invoice.issueDate)) + due + "</small>" +
                        "</div>" +
                        '<div class="so-invoice-card-actions">' +
                            "<strong>" + escapeHtml(money(invoice.total, currency)) + "</strong>" +
                            remove +
                        "</div>" +
                    "</div>" +
                    '<div class="so-invoice-card-lines">' + lines + "</div>" +
                    notes +
                "</article>";
            }).join("");

            $("#soInvoiceList").html(html);
        }

        function renderInvoiceLines(order) {
            const rows = (order.items || []).map(function (item) {
                const remaining = parseNumber(item.remainingQuantity);
                return '<div class="so-invoice-line" data-item-id="' + escapeHtml(item.id) + '">' +
                    '<span class="so-invoice-line-desc">' + escapeHtml(item.description) + "</span>" +
                    "<span>" + formatQty(item.quantity) + "</span>" +
                    "<span>" + formatQty(item.invoicedQuantity) + "</span>" +
                    "<span>" + formatQty(remaining) + "</span>" +
                    '<span class="so-invoice-line-qty">' +
                        '<input type="number" class="so-invoice-qty" min="0" max="' + remaining +
                        '" step="0.01" value="0" inputmode="decimal"' + (remaining <= 0 ? " disabled" : "") + " />" +
                    "</span>" +
                "</div>";
            }).join("");

            $("#soInvoiceItems").html(rows);
        }

        function selectedInvoiceMode() {
            return $('input[name="soInvoiceMode"]:checked').val() || "Partial";
        }

        function applyInvoiceMode(resetQuantities) {
            const mode = selectedInvoiceMode();
            $("#soInvoiceSubmit span").text(mode === "Full" ? "Create full invoice" : "Create partial invoice");

            $("#soInvoiceItems .so-invoice-line").each(function () {
                const $input = $(this).find(".so-invoice-qty");
                const remaining = parseNumber($input.attr("max"));

                if (remaining <= 0) {
                    $input.val(0).prop("disabled", true);
                    return;
                }

                if (mode === "Full") {
                    $input.val(remaining).prop("disabled", true);
                } else {
                    $input.prop("disabled", false);
                    if (resetQuantities) {
                        $input.val(0);
                    } else if (parseNumber($input.val()) > remaining) {
                        $input.val(remaining);
                    }
                }
            });

            updateInvoicePreview();
        }

        function collectInvoiceLines() {
            const lines = [];
            $("#soInvoiceItems .so-invoice-line").each(function () {
                const $row = $(this);
                const $input = $row.find(".so-invoice-qty");
                const id = $row.attr("data-item-id");
                const quantity = parseNumber($input.val());
                const remaining = parseNumber($input.attr("max"));
                if (id && quantity > 0) {
                    lines.push({ id: id, quantity: quantity, remaining: remaining });
                }
            });
            return lines;
        }

        function updateInvoicePreview() {
            if (!activeOrder) {
                return;
            }

            const lines = collectInvoiceLines();
            const subtotal = round2(lines.reduce(function (sum, line) {
                const item = (activeOrder.items || []).filter(function (entry) {
                    return String(entry.id).toLowerCase() === String(line.id).toLowerCase();
                })[0];
                return sum + line.quantity * (item ? parseNumber(item.unitPrice) : 0);
            }, 0));

            if (!lines.length) {
                setText("soInvoicePreview", selectedInvoiceMode() === "Full"
                    ? "All remaining quantities are already selected."
                    : "Enter invoice quantities to continue.");
                return;
            }

            setText("soInvoicePreview", "Billing " + lines.length + " " +
                (lines.length === 1 ? "line" : "lines") + " · subtotal " +
                money(subtotal, activeOrder.currency));
        }

        function clearInvoiceFormErrors() {
            $("#soInvoiceFormError").prop("hidden", true).text("");
            $("#soInvoiceForm [data-field-error]").text("");
        }

        function showInvoiceFormErrors(response) {
            clearInvoiceFormErrors();

            if (response && response.message) {
                $("#soInvoiceFormError").text(response.message).prop("hidden", false);
            }

            let firstInvalid = null;

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    const key = String(field || "").indexOf("Items") === 0 ? "Items" : field;
                    const $target = $('#soInvoiceForm [data-field-error="' + key + '"]');

                    if ($target.length) {
                        $target.text($target.text() ? $target.text() + " " + text : text);
                        if (!firstInvalid) {
                            if (key === "Items") {
                                firstInvalid = $("#soInvoiceItems .so-invoice-qty:not(:disabled)").first();
                            } else {
                                const $input = $target.closest(".field").find("input, select, textarea").first();
                                firstInvalid = $input.length ? $input : $target;
                            }
                        }
                    }
                });
            }

            if (firstInvalid && firstInvalid.length) {
                firstInvalid.trigger("focus");
            }
        }

        function renderInvoiceModal(order) {
            activeOrder = order;
            const currency = order.currency || "USD";
            const hasRemaining = (order.items || []).some(function (item) {
                return parseNumber(item.remainingQuantity) > 0;
            });

            $("#soInvoiceModalTitle").text("Invoices - " + (order.orderNumber || "Sales order"));
            $("#soInvoiceModalSub").text((order.orderNumber || "") + " - " + (order.customerName || ""));
            renderInvoiceOverview(order);
            renderInvoiceList(order);

            if (!canCreate) {
                $("#soInvoiceCreateSection").prop("hidden", true);
                return;
            }

            $("#soInvoiceCreateSection").prop("hidden", false);
            const canInvoiceNow = Number(order.status) !== 4 && hasRemaining;

            if (!canInvoiceNow) {
                $("#soInvoiceForm").prop("hidden", true);
                $("#soInvoiceClosedNote").prop("hidden", false).text(
                    Number(order.status) === 4
                        ? "This sales order is cancelled, so no more invoices can be created."
                        : "This sales order is fully invoiced. Delete an invoice to reopen a balance."
                );
                return;
            }

            $("#soInvoiceForm").prop("hidden", false);
            $("#soInvoiceClosedNote").prop("hidden", true).text("");
            clearInvoiceFormErrors();
            $("#soInvoiceNotes").val("");
            $("#soInvoiceIssueDate").val(config.defaultIssueDate || "");
            $("#soInvoiceDueDate").val(config.defaultDueDate || "");
            $('input[name="soInvoiceMode"][value="Partial"]').prop("checked", true);

            renderInvoiceLines(order);
            applyInvoiceMode(true);
        }

        function openDeleteInvoiceModal(invoiceId) {
            if (!activeOrder) {
                return;
            }

            const invoice = (activeOrder.invoices || []).filter(function (entry) {
                return String(entry.id).toLowerCase() === String(invoiceId).toLowerCase();
            })[0];

            if (!invoice) {
                return;
            }

            pendingDeleteInvoice = invoice;
            $("#soDeleteInvoiceName").text(invoice.invoiceNumber + " (" + invoice.typeLabel.toLowerCase() + ")");
            openModal($("#soDeleteInvoiceModal"));
        }

        /* -----------------------------------------------------
         * Events
         * --------------------------------------------------- */
        $("#soAddOrder").on("click", function () {
            openOrderEditor(null);
        });

        $("#soQuotationSelect").on("change", function () {
            applyQuotation($(this).val(), false);
        });

        $("#soAddItem").on("click", function () {
            addItemRow();
            recalcOrderTotals();
            $("#soItems .sd-item-desc").last().trigger("focus");
        });

        $("#soServiceQuickAdd").on("change", function () {
            const $option = $(this).find("option:selected");
            const id = $(this).val();
            if (!id) {
                return;
            }

            const name = $option.attr("data-name") || "";
            const description = $option.attr("data-description") || "";
            addItemRow({
                description: description ? name + " - " + description : name,
                quantity: 1,
                unitPrice: 0
            });
            $(this).val("").trigger("change.select2");
            recalcOrderTotals();
            $("#soItems .sd-item-desc").last().trigger("focus");
        });

        $("#soItems").on("input change", "input", function () {
            recalcOrderTotals();
        });

        $("#soItems").on("click", ".sd-remove-item", function () {
            const $rows = $("#soItems .sd-item-row");
            const $row = $(this).closest(".sd-item-row");

            if ($rows.length <= 1) {
                $row.find(".sd-item-desc").val("");
                $row.find(".sd-item-qty").val(1);
                $row.find(".sd-item-price").val(0);
            } else {
                $row.remove();
            }

            recalcOrderTotals();
        });

        $("#soDiscountAmount, #soTaxPercent").on("input change", function () {
            recalcOrderTotals();
        });

        $("#soCurrency").on("change", function () {
            recalcOrderTotals();
        });

        $("#soOrderForm").on("submit", function (event) {
            event.preventDefault();
            clearOrderFormErrors();

            const id = $("#soOrderId").val();
            const isEdit = Boolean(id);
            const payload = collectOrderPayload();
            const $button = $("#soSaveOrder").prop("disabled", true);

            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    closeModal($("#soOrderModal"));
                    toast("success", response.message || (isEdit ? "Sales order updated." : "Sales order saved."));
                    refreshAll();
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showOrderFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save sales orders.");
                    } else if (xhr.status === 404) {
                        closeModal($("#soOrderModal"));
                        toast("warning", "That sales order no longer exists.");
                        refreshAll();
                    } else {
                        toast("error", "Unable to save the sales order.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#soConfirmDeleteOrder").on("click", function () {
            if (!pendingDeleteOrder) {
                return;
            }

            const row = pendingDeleteOrder;
            const $button = $(this).prop("disabled", true);

            ajax({
                url: makeUrl(config.deleteUrl, row.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    closeModal($("#soDeleteOrderModal"));
                    pendingDeleteOrder = null;
                    toast("success", response.message || "Sales order deleted.");
                    refreshAll();
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        closeModal($("#soDeleteOrderModal"));
                        pendingDeleteOrder = null;
                        toast("error", xhr.responseJSON.message || "Unable to delete the sales order.");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete sales orders.");
                    } else if (xhr.status === 404) {
                        closeModal($("#soDeleteOrderModal"));
                        pendingDeleteOrder = null;
                        toast("warning", "That sales order no longer exists.");
                        refreshAll();
                    } else {
                        toast("error", "Unable to delete the sales order.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $('input[name="soInvoiceMode"]').on("change", function () {
            applyInvoiceMode(true);
        });

        $("#soInvoiceItems").on("input change", ".so-invoice-qty", function () {
            const $input = $(this);
            const max = parseNumber($input.attr("max"));
            if (parseNumber($input.val()) > max) {
                $input.val(max);
            }
            updateInvoicePreview();
        });

        $("#soInvoiceForm").on("submit", function (event) {
            event.preventDefault();
            if (!activeOrder) {
                return;
            }

            clearInvoiceFormErrors();
            const mode = selectedInvoiceMode();
            const lines = collectInvoiceLines();

            if (mode === "Partial") {
                if (!lines.length) {
                    const message = "Enter at least one invoice quantity.";
                    $("#soInvoiceFormError").text(message).prop("hidden", false);
                    $('#soInvoiceForm [data-field-error="Items"]').text(message);
                    $("#soInvoiceItems .so-invoice-qty:not(:disabled)").first().trigger("focus");
                    return;
                }

                const tooHigh = lines.filter(function (line) {
                    return line.quantity > line.remaining;
                })[0];
                if (tooHigh) {
                    const message = "Invoice quantity cannot exceed the remaining quantity.";
                    $("#soInvoiceFormError").text(message).prop("hidden", false);
                    $('#soInvoiceForm [data-field-error="Items"]').text(message);
                    return;
                }
            }

            const payload = {
                Mode: mode,
                IssueDate: $("#soInvoiceIssueDate").val() || "",
                Notes: $.trim($("#soInvoiceNotes").val() || ""),
                __RequestVerificationToken: antiForgeryToken
            };

            const dueDate = $("#soInvoiceDueDate").val();
            if (dueDate) {
                payload.DueDate = dueDate;
            }

            if (mode === "Partial") {
                lines.forEach(function (line, index) {
                    payload["Items[" + index + "].SalesOrderItemId"] = line.id;
                    payload["Items[" + index + "].Quantity"] = line.quantity;
                });
            }

            const orderId = activeOrder.id;
            const $button = $("#soInvoiceSubmit").prop("disabled", true);

            ajax({
                url: makeUrl(config.createInvoiceUrl, orderId),
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    toast("success", response.message || "Invoice created.");
                    refreshAll();
                    reloadInvoiceModal(orderId);
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showInvoiceFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to invoice this sales order.");
                    } else if (xhr.status === 404) {
                        closeModal($("#soInvoiceModal"));
                        toast("warning", "That sales order no longer exists.");
                        refreshAll();
                    } else {
                        toast("error", "Unable to create the invoice.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#soInvoiceList").on("click", ".so-invoice-delete", function () {
            openDeleteInvoiceModal($(this).attr("data-invoice-id"));
        });

        $("#soConfirmDeleteInvoice").on("click", function () {
            if (!pendingDeleteInvoice) {
                return;
            }

            const invoice = pendingDeleteInvoice;
            const orderId = activeOrder ? activeOrder.id : null;
            const $button = $(this).prop("disabled", true);

            ajax({
                url: makeUrl(config.deleteInvoiceUrl, invoice.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    closeModal($("#soDeleteInvoiceModal"));
                    pendingDeleteInvoice = null;
                    toast("success", response.message || "Invoice deleted.");
                    refreshAll();
                    if (orderId) {
                        reloadInvoiceModal(orderId);
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        closeModal($("#soDeleteInvoiceModal"));
                        pendingDeleteInvoice = null;
                        toast("error", xhr.responseJSON.message || "Unable to delete the invoice.");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete invoices.");
                    } else if (xhr.status === 404) {
                        closeModal($("#soDeleteInvoiceModal"));
                        pendingDeleteInvoice = null;
                        toast("warning", "That invoice no longer exists.");
                        refreshAll();
                        if (orderId) {
                            reloadInvoiceModal(orderId);
                        }
                    } else {
                        toast("error", "Unable to delete the invoice.");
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

        function clearFocusQuotationFromUrl() {
            if (!window.history || !window.URL) {
                return;
            }

            const url = new URL(window.location.href);
            if (url.searchParams.has("quotationId")) {
                url.searchParams.delete("quotationId");
                window.history.replaceState(null, "", url.toString());
            }
        }

        function applyFocusQuotation() {
            const focusId = config.focusQuotationId || "";
            if (!focusId) {
                return;
            }

            const $option = $("#soQuotationSelect option").filter(function () {
                return String(this.value).toLowerCase() === String(focusId).toLowerCase();
            }).first();

            clearFocusQuotationFromUrl();

            if (!$option.length) {
                return;
            }

            if (!canCreate) {
                toast("warning", "You do not have permission to create a sales order.");
                return;
            }

            openOrderEditor(null, { quotationId: focusId });
        }

        if (typeof window.initSelect2 === "function") {
            window.initSelect2("#soQuotationSelect");
        }
        applyFocusQuotation();
        loadSummary();
    });
})(window.jQuery);
