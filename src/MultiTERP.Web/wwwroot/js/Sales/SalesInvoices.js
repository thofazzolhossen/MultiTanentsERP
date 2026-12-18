/* =========================================================
 * Sales Invoices
 * Tenant-scoped invoice register with partial/full billing
 * from eligible sales orders and safe invoice reversal.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("SalesInvoices.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("SalesInvoicesPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const canCreate = config.canCreate === "true";
        const canSend = config.canSend === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = $('#salesInvoicesAntiForgery input[name="__RequestVerificationToken"]').val() ||
            $('input[name="__RequestVerificationToken"]').first().val();
        const icons = window.AppIcons || {};

        let grid = null;
        let activeOrder = null;
        let activeInvoice = null;
        let activeSend = null;
        let sendContacts = { email: "", phone: "" };
        let pendingDeleteInvoice = null;
        let lastFocusedElement = null;
        let orderRequestToken = 0;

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

            const count = Number(summary.invoiceCount) || 0;
            const full = Number(summary.fullInvoiceCount) || 0;
            const partial = Number(summary.partialInvoiceCount) || 0;

            setText("siHeroTitle", count === 0
                ? "Invoice eligible sales orders with confidence"
                : "Every invoice raised against your sales orders");
            setText("siHeroInsight", summary.insight || "");
            setText("siTotalInvoiced", money(summary.totalInvoiced, "USD", 0));
            setText("siFullValue", money(summary.fullInvoiceValue, "USD", 0));
            setText("siPartialValue", money(summary.partialInvoiceValue, "USD", 0));
            setText("siInvoiceCount", String(count));
            setText("siFullCount", String(full));
            setText("siPartialCount", String(partial));
            setText("siTotalChipCount", String(count));
            setText("siFullChipCount", String(full));
            setText("siPartialChipCount", String(partial));
            setText("siTaxBilled", money(summary.totalTax, "USD", 0));
            setText("siDiscountGiven", money(summary.totalDiscount, "USD", 0));
        }

        function loadSummary() {
            return ajax({ url: config.summaryUrl, method: "GET" })
                .done(applySummary)
                .fail(function () {
                    toast("error", "Failed to refresh the sales invoice summary.");
                });
        }

        /* -----------------------------------------------------
         * Grid
         * --------------------------------------------------- */
        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load sales invoices.");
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
            view.title = "View " + row.invoiceNumber;
            view.setAttribute("aria-label", view.title);
            view.innerHTML = icons.view || '<i class="fa-solid fa-eye" aria-hidden="true"></i>';
            view.addEventListener("click", function () {
                openInvoiceView(row.id);
            });
            wrap.appendChild(view);

            const download = document.createElement("a");
            download.className = "icon-btn icon-btn-pdf";
            download.href = makeUrl(config.downloadUrl, row.id);
            download.title = "Download PDF for " + row.invoiceNumber;
            download.setAttribute("aria-label", download.title);
            download.setAttribute("download", "");
            download.innerHTML = icons.pdf || '<i class="fa-solid fa-file-pdf" aria-hidden="true"></i>';
            wrap.appendChild(download);

            if (canSend) {
                const send = document.createElement("button");
                send.type = "button";
                send.className = "icon-btn icon-btn-send";
                send.title = "Send " + row.invoiceNumber + " by email or WhatsApp";
                send.setAttribute("aria-label", send.title);
                send.innerHTML = icons.send || '<i class="fa-solid fa-paper-plane" aria-hidden="true"></i>';
                send.addEventListener("click", function () {
                    openSendModal(row);
                });
                wrap.appendChild(send);
            }

            if (canDelete) {
                const remove = document.createElement("button");
                remove.type = "button";
                remove.className = "icon-btn icon-btn-delete";
                remove.title = "Delete " + row.invoiceNumber;
                remove.setAttribute("aria-label", remove.title);
                remove.innerHTML = icons.trash || '<i class="fa-solid fa-trash-can" aria-hidden="true"></i>';
                remove.addEventListener("click", function () {
                    openDeleteInvoiceModal(row);
                });
                wrap.appendChild(remove);
            }

            return wrap;
        }

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: (icons.add || '<i class="fa-solid fa-plus" aria-hidden="true"></i>') +
                    "<span>New sales invoice</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a new sales invoice",
                onClick: function () {
                    openCreateModal();
                }
            });
        }

        grid = window.initGrid("SalesInvoicesGrid", {
            title: "Sales Invoices",
            exportFileName: "sales-invoices.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "invoiceNumber",
                    headerName: "Invoice",
                    flex: 1.15,
                    minWidth: 120,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const lines = Number(params.data.itemCount) || 0;
                        return '<span class="sd-doc-cell">' +
                            "<strong>" + escapeHtml(params.data.invoiceNumber) + "</strong>" +
                            "<small>" + lines + " " + (lines === 1 ? "line" : "lines") + "</small>" +
                            "</span>";
                    }
                },
                {
                    field: "salesOrderNumber",
                    headerName: "Sales order",
                    flex: 1.25,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return '<span class="sd-doc-cell">' +
                            "<strong>" + escapeHtml(params.data.salesOrderNumber) + "</strong>" +
                            "<small>" + escapeHtml(params.data.salesOrderTitle || "") + "</small>" +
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
                    field: "issueDate",
                    headerName: "Issued",
                    flex: 0.75,
                    minWidth: 110,
                    cellRenderer: function (params) {
                        return params.data ? escapeHtml(formatDate(params.value)) : "";
                    }
                },
                {
                    field: "typeLabel",
                    headerName: "Type",
                    flex: 0.85,
                    minWidth: 125,
                    cellRenderer: function (params) {
                        return params.data
                            ? badge(params.data.typeLabel, params.data.isFullInvoice ? "success" : "warning")
                            : "";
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
                    headerName: "Actions",
                    flex: 0.7,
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
            reloadOrderOptions();
        }

        /* -----------------------------------------------------
         * Eligible order options
         * --------------------------------------------------- */
        function buildOrderOption(order) {
            return $("<option>")
                .val(order.id)
                .attr("data-number", order.orderNumber || "")
                .attr("data-title", order.title || "")
                .attr("data-customer", order.customerName || "")
                .attr("data-company", order.companyName || "")
                .attr("data-currency", order.currency || "USD")
                .attr("data-status", String(Number(order.status) || 0))
                .attr("data-status-label", order.statusLabel || "")
                .attr("data-status-tone", order.statusTone || "muted")
                .attr("data-total", formatAmount(order.total))
                .attr("data-invoiced", formatAmount(order.invoicedTotal))
                .attr("data-remaining", formatAmount(order.remainingAmount))
                .attr("data-remaining-lines", String(Number(order.remainingLineCount) || 0))
                .text(order.orderNumber + " - " + order.customerName + " (" + order.title + ") - " +
                    formatAmount(order.remainingAmount) + " " + (order.currency || "USD") + " remaining");
        }

        function reloadOrderOptions() {
            return ajax({ url: config.eligibleOrdersUrl, method: "GET" })
                .done(function (orders) {
                    const $select = $("#siOrderSelect");
                    const selected = $select.val();
                    $select.empty();
                    $select.append($("<option>").val("").text("Choose a sales order to invoice..."));

                    (orders || []).forEach(function (order) {
                        $select.append(buildOrderOption(order));
                    });

                    const hasSelected = selected && $select.find("option").filter(function () {
                        return String(this.value).toLowerCase() === String(selected).toLowerCase();
                    }).length > 0;

                    $select.val(hasSelected ? selected : "").trigger("change.select2");
                    const hasOrders = (orders || []).length > 0;
                    $("#siNoOrders").prop("hidden", hasOrders);
                });
        }

        /* -----------------------------------------------------
         * Create invoice modal
         * --------------------------------------------------- */
        function clearFormErrors() {
            $("#siInvoiceFormError").prop("hidden", true).text("");
            $("#siInvoiceForm [data-field-error]").text("");
        }

        function fieldKey(key) {
            const value = String(key || "");
            return value.indexOf("Items") === 0 ? "Items" : value;
        }

        function showFormErrors(response) {
            clearFormErrors();

            if (response && response.message) {
                $("#siInvoiceFormError").text(response.message).prop("hidden", false);
            }

            let firstInvalid = null;

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    const key = fieldKey(field);
                    const $target = $('#siInvoiceForm [data-field-error="' + key + '"]');

                    if ($target.length) {
                        $target.text($target.text() ? $target.text() + " " + text : text);
                        if (!firstInvalid) {
                            if (key === "Items") {
                                firstInvalid = $("#siInvoiceItems .so-invoice-qty:not(:disabled)").first();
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

        function resetCreateModal() {
            const form = document.getElementById("siInvoiceForm");
            if (form) {
                form.reset();
            }

            clearFormErrors();
            orderRequestToken++;
            activeOrder = null;
            $("#siOrderSelect").val("").trigger("change.select2");
            $("#siOrderOverview").prop("hidden", true).empty();
            $("#siInvoiceDetails").prop("hidden", true);
            $("#siInvoiceClosedNote").prop("hidden", true).text("");
            $("#siInvoiceItems").empty();
            $("#siInvoicePreview").text("");
            $("#siInvoiceIssueDate").val(config.defaultIssueDate || "");
            $("#siInvoiceDueDate").val(config.defaultDueDate || "");
            $("#siInvoiceNotes").val("");
            $('input[name="siInvoiceMode"][value="Partial"]').prop("checked", true);
            $("#siInvoiceSubmitText").text("Create partial invoice");
            $("#siInvoiceSubmit").prop("disabled", false);
            $("#siInvoiceModalSub").text("Choose an eligible sales order, then bill a partial or full quantity.");
        }

        function openCreateModal(orderId) {
            resetCreateModal();
            openModal($("#siInvoiceModal"));

            if (!orderId) {
                return;
            }

            const $option = $("#siOrderSelect option").filter(function () {
                return String(this.value).toLowerCase() === String(orderId).toLowerCase();
            }).first();

            if (!$option.length) {
                toast("warning", "That sales order has no remaining balance to invoice.");
                return;
            }

            $("#siOrderSelect").val($option.val()).trigger("change.select2");
            loadOrderForInvoice($option.val());
        }

        function renderOrderOverview(order) {
            const currency = order.currency || "USD";
            const statusTone = order.statusTone || "muted";

            $("#siOrderOverview").html(
                '<div class="so-overview-head">' +
                    "<div>" +
                        badge(order.statusLabel, statusTone) +
                        " <strong>" + escapeHtml(order.orderNumber) + "</strong>" +
                        " <span>" + escapeHtml(order.title) + "</span>" +
                    "</div>" +
                    '<div class="so-overview-customer">' +
                        "<span>" + escapeHtml(order.customerName) + "</span>" +
                        (order.companyName ? '<small class="muted">' + escapeHtml(order.companyName) + "</small>" : "") +
                    "</div>" +
                "</div>" +
                '<div class="so-overview-stats">' +
                    "<div><span>Order total</span><strong>" + escapeHtml(money(order.total, currency)) + "</strong></div>" +
                    "<div><span>Already invoiced</span><strong>" + escapeHtml(money(order.invoicedTotal, currency)) + "</strong>" +
                        '<small class="muted">' + (Number(order.dueInvoiceCount) || 0) + " due " +
                            ((Number(order.dueInvoiceCount) || 0) === 1 ? "invoice" : "invoices") + "</small></div>" +
                    "<div><span>Remaining to bill</span><strong>" + escapeHtml(money(order.remainingAmount, currency)) + "</strong></div>" +
                "</div>"
            ).prop("hidden", false);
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

            $("#siInvoiceItems").html(rows);
        }

        function selectedInvoiceMode() {
            return $('input[name="siInvoiceMode"]:checked').val() || "Partial";
        }

        function collectInvoiceLines() {
            const lines = [];
            $("#siInvoiceItems .so-invoice-line").each(function () {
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
                setText("siInvoicePreview", selectedInvoiceMode() === "Full"
                    ? "All remaining quantities are already selected."
                    : "Enter invoice quantities to continue.");
                return;
            }

            setText("siInvoicePreview", "Billing " + lines.length + " " +
                (lines.length === 1 ? "line" : "lines") + " · subtotal " +
                money(subtotal, activeOrder.currency));
        }

        function applyInvoiceMode(resetQuantities) {
            const mode = selectedInvoiceMode();
            setText("siInvoiceSubmitText", mode === "Full" ? "Create full invoice" : "Create partial invoice");

            $("#siInvoiceItems .so-invoice-line").each(function () {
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

        function renderOrderInvoiceSection(order) {
            const hasRemaining = (order.items || []).some(function (item) {
                return parseNumber(item.remainingQuantity) > 0;
            });
            const canInvoiceNow = Number(order.status) !== 4 && hasRemaining;

            $("#siInvoiceModalSub").text((order.orderNumber || "") + " - " + (order.customerName || ""));

            if (!canInvoiceNow) {
                $("#siInvoiceDetails").prop("hidden", true);
                $("#siInvoiceClosedNote").prop("hidden", false).text(
                    Number(order.status) === 4
                        ? "This sales order is cancelled, so no more invoices can be created."
                        : "This sales order is fully invoiced. Delete an invoice to reopen a balance."
                );
                return;
            }

            $("#siInvoiceClosedNote").prop("hidden", true).text("");
            $("#siInvoiceDetails").prop("hidden", false);
            clearFormErrors();
            $("#siInvoiceNotes").val("");
            $("#siInvoiceIssueDate").val(config.defaultIssueDate || "");
            $("#siInvoiceDueDate").val(config.defaultDueDate || "");
            $('input[name="siInvoiceMode"][value="Partial"]').prop("checked", true);

            renderInvoiceLines(order);
            applyInvoiceMode(true);
        }

        function loadOrderForInvoice(orderId) {
            const requestId = ++orderRequestToken;
            activeOrder = null;
            $("#siOrderOverview").prop("hidden", true).empty();
            $("#siInvoiceDetails").prop("hidden", true);
            $("#siInvoiceClosedNote").prop("hidden", true).text("");

            if (!orderId) {
                $("#siInvoiceModalSub").text("Choose an eligible sales order, then bill a partial or full quantity.");
                return;
            }

            $("#siInvoiceModalSub").text("Loading sales order...");

            ajax({ url: makeUrl(config.getOrderUrl, orderId), method: "GET" })
                .done(function (order) {
                    if (requestId !== orderRequestToken) {
                        return;
                    }

                    activeOrder = order;
                    renderOrderOverview(order);
                    renderOrderInvoiceSection(order);
                })
                .fail(function (xhr) {
                    if (requestId !== orderRequestToken) {
                        return;
                    }

                    $("#siOrderSelect").val("").trigger("change.select2");
                    $("#siInvoiceModalSub").text("Choose an eligible sales order, then bill a partial or full quantity.");

                    if (xhr.status === 404) {
                        toast("warning", "That sales order no longer exists.");
                        reloadOrderOptions();
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to view that sales order.");
                    } else {
                        toast("error", "Unable to load the sales order for invoicing.");
                    }
                });
        }

        /* -----------------------------------------------------
         * View invoice modal
         * --------------------------------------------------- */
        function renderInvoiceView(invoice) {
            const currency = invoice.currency || "USD";
            const due = invoice.dueDate
                ? " · Due " + escapeHtml(formatDate(invoice.dueDate))
                : "";
            const lines = (invoice.items || []).map(function (item) {
                return '<div class="si-view-line">' +
                    "<span class=\"si-view-line-desc\">" + escapeHtml(item.description) + "</span>" +
                    "<span>" + formatQty(item.quantity) + "</span>" +
                    "<span>" + escapeHtml(money(item.unitPrice, currency)) + "</span>" +
                    "<strong>" + escapeHtml(money(item.lineTotal, currency)) + "</strong>" +
                "</div>";
            }).join("");

            const dueServices = invoice.dueServices || [];
            const dueAmount = Number(invoice.dueAmount) || 0;
            const dueLines = dueServices.map(function (item) {
                return '<div class="si-view-line">' +
                    "<span class=\"si-view-line-desc\">" + escapeHtml(item.description) + "</span>" +
                    "<span>" + formatQty(item.remainingQuantity) + "</span>" +
                    "<span>" + escapeHtml(money(item.unitPrice, currency)) + "</span>" +
                    "<strong>" + escapeHtml(money(item.amount, currency)) + "</strong>" +
                "</div>";
            }).join("");
            const dueBlock = !invoice.isFullInvoice && (dueServices.length || dueAmount > 0)
                ? '<div class="si-view-due">' +
                    '<div class="si-view-due-head">' +
                        "<span>Due services</span>" +
                        "<strong>Due invoice amount " + escapeHtml(money(dueAmount, currency)) + "</strong>" +
                    "</div>" +
                    (dueServices.length
                        ? '<div class="si-view-lines">' +
                            '<div class="si-view-line si-view-line-head">' +
                                "<span>Service</span><span>Qty due</span><span>Unit price</span><span>Amount due</span>" +
                            "</div>" +
                            dueLines +
                          "</div>"
                        : "") +
                  "</div>"
                : "";

            const customerDetails = [
                invoice.companyName ? '<small class="muted">' + escapeHtml(invoice.companyName) + "</small>" : "",
                invoice.customerEmail ? '<small class="muted">' + escapeHtml(invoice.customerEmail) + "</small>" : "",
                invoice.customerAddress ? '<small class="muted">' + escapeHtml(invoice.customerAddress) + "</small>" : ""
            ].join("");

            const notes = invoice.notes
                ? '<div class="si-view-notes"><span>Notes</span><p>' + escapeHtml(invoice.notes) + "</p></div>"
                : "";

            setText("siViewInvoiceTitle", invoice.invoiceNumber || "Invoice");
            setText("siViewInvoiceSub", (invoice.typeLabel || "Invoice") + " · " + (invoice.salesOrderNumber || ""));

            $("#siViewInvoiceBody").html(
                '<div class="si-view-head">' +
                    "<div>" +
                        '<span class="sd-eyebrow"><i class="fa-solid fa-file-invoice-dollar" aria-hidden="true"></i><span>Sales invoice</span></span>' +
                        "<h3>" + escapeHtml(invoice.invoiceNumber) + " " +
                            badge(invoice.typeLabel, invoice.isFullInvoice ? "success" : "warning") + "</h3>" +
                        '<p class="muted">Issued ' + escapeHtml(formatDate(invoice.issueDate)) + due + "</p>" +
                    "</div>" +
                    '<div class="si-view-total">' +
                        "<span>Invoice total</span>" +
                        "<strong>" + escapeHtml(money(invoice.total, currency)) + "</strong>" +
                    "</div>" +
                "</div>" +
                '<div class="si-view-parties">' +
                    "<div>" +
                        "<span>Customer</span>" +
                        "<strong>" + escapeHtml(invoice.customerName) + "</strong>" +
                        customerDetails +
                    "</div>" +
                    "<div>" +
                        "<span>Sales order</span>" +
                        "<strong>" + escapeHtml(invoice.salesOrderNumber) + "</strong>" +
                        (invoice.salesOrderTitle ? '<small class="muted">' + escapeHtml(invoice.salesOrderTitle) + "</small>" : "") +
                    "</div>" +
                "</div>" +
                '<div class="si-view-lines">' +
                    '<div class="si-view-line si-view-line-head">' +
                        "<span>Description</span><span>Qty</span><span>Unit price</span><span>Amount</span>" +
                    "</div>" +
                    lines +
                "</div>" +
                '<div class="si-view-totals">' +
                    "<div><span>Subtotal</span><strong>" + escapeHtml(money(invoice.subtotal, currency)) + "</strong></div>" +
                    "<div><span>Discount</span><strong>-" + escapeHtml(money(invoice.discountAmount, currency)) + "</strong></div>" +
                    "<div><span>Tax (" + pct(invoice.taxPercent) + ")</span><strong>" + escapeHtml(money(invoice.taxAmount, currency)) + "</strong></div>" +
                    '<div class="is-total"><span>Invoice total</span><strong>' + escapeHtml(money(invoice.total, currency)) + "</strong></div>" +
                "</div>" +
                dueBlock +
                notes
            );
        }

        function openInvoiceView(invoiceId) {
            if (!invoiceId) {
                return;
            }

            ajax({ url: makeUrl(config.getUrl, invoiceId), method: "GET" })
                .done(function (invoice) {
                    activeInvoice = invoice;
                    renderInvoiceView(invoice);
                    openModal($("#siViewInvoiceModal"));
                })
                .fail(function (xhr) {
                    if (xhr.status === 404) {
                        toast("warning", "That invoice no longer exists.");
                        refreshAll();
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to view this invoice.");
                    } else {
                        toast("error", "Unable to load the invoice.");
                    }
                });
        }

        /* -----------------------------------------------------
         * Delete invoice
         * --------------------------------------------------- */
        function openDeleteInvoiceModal(row) {
            if (!row) {
                return;
            }

            pendingDeleteInvoice = row;
            $("#siDeleteInvoiceName").text(row.invoiceNumber + " (" + String(row.typeLabel || "invoice").toLowerCase() + ")");
            openModal($("#siDeleteInvoiceModal"));
        }

        /* -----------------------------------------------------
         * Send by Email or WhatsApp
         * --------------------------------------------------- */
        function selectedSendChannel() {
            return $('input[name="siSendChannel"]:checked').val() || "Email";
        }

        function updateSendChannel() {
            const channel = selectedSendChannel();
            const isEmail = channel === "Email";

            $("#siSendRecipientLabel").text(isEmail ? "Recipient email" : "WhatsApp number");
            $("#siSendRecipient")
                .attr("type", isEmail ? "email" : "text")
                .attr("placeholder", isEmail ? "customer@company.com" : "+1 555 0100")
                .val(isEmail ? sendContacts.email : sendContacts.phone);
            $("#siSendSubmitText").text(isEmail ? "Send email" : "Send on WhatsApp");
            $("#siSendError").prop("hidden", true).text("");
            $("#siSendForm [data-field-error]").text("");
        }

        function openSendModal(row) {
            if (!row || !row.id) {
                return;
            }

            activeSend = row;
            sendContacts = {
                email: row.customerEmail || "",
                phone: row.customerPhone || ""
            };

            $("#siSendInvoiceId").val(row.id);
            $("#siSendModalTitle").text("Send invoice");
            $("#siSendModalSub").text((row.invoiceNumber || "") + " - " + (row.customerName || ""));
            $("#siSendMessage").val("");
            $("#siSendError").prop("hidden", true).text("");
            $("#siSendForm [data-field-error]").text("");
            $("#siSendResult").prop("hidden", true);
            $("#siSendShareLink").prop("hidden", true).attr("href", "#");
            $("#siSendDownloadLink").attr("href", makeUrl(config.downloadUrl, row.id));

            const defaultChannel = row.customerEmail || !row.customerPhone ? "Email" : "WhatsApp";
            $('input[name="siSendChannel"][value="' + defaultChannel + '"]').prop("checked", true);
            updateSendChannel();
            openModal($("#siSendModal"));
        }

        function showSendError(response) {
            $("#siSendResult").prop("hidden", true);
            const message = response && response.message ? response.message : "Unable to send the invoice.";
            $("#siSendError").text(message).prop("hidden", false);

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    const key = field === "Recipient" || field === "Channel" ? "Recipient" : field;
                    const $target = $('#siSendForm [data-field-error="' + key + '"]');
                    if ($target.length) {
                        $target.text($target.text() ? $target.text() + " " + text : text);
                    }
                });
            }
        }

        /* -----------------------------------------------------
         * Events
         * --------------------------------------------------- */
        $("#siAddInvoice").on("click", function () {
            openCreateModal();
        });

        $("#siOrderSelect").on("change", function () {
            loadOrderForInvoice($(this).val());
        });

        $('input[name="siInvoiceMode"]').on("change", function () {
            applyInvoiceMode(true);
        });

        $("#siInvoiceItems").on("input change", ".so-invoice-qty", function () {
            const $input = $(this);
            const max = parseNumber($input.attr("max"));
            if (parseNumber($input.val()) > max) {
                $input.val(max);
            }
            updateInvoicePreview();
        });

        $("#siInvoiceForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            if (!activeOrder) {
                const message = "Choose a sales order to invoice.";
                $("#siInvoiceFormError").text(message).prop("hidden", false);
                $('#siInvoiceForm [data-field-error="OrderId"]').text(message);
                return;
            }

            if ($("#siInvoiceDetails").prop("hidden")) {
                return;
            }

            const mode = selectedInvoiceMode();
            const lines = collectInvoiceLines();

            if (mode === "Partial") {
                if (!lines.length) {
                    const message = "Enter at least one invoice quantity.";
                    $("#siInvoiceFormError").text(message).prop("hidden", false);
                    $('#siInvoiceForm [data-field-error="Items"]').text(message);
                    $("#siInvoiceItems .so-invoice-qty:not(:disabled)").first().trigger("focus");
                    return;
                }

                const tooHigh = lines.filter(function (line) {
                    return line.quantity > line.remaining;
                })[0];

                if (tooHigh) {
                    const message = "Invoice quantity cannot exceed the remaining quantity.";
                    $("#siInvoiceFormError").text(message).prop("hidden", false);
                    $('#siInvoiceForm [data-field-error="Items"]').text(message);
                    return;
                }
            }

            const payload = {
                Mode: mode,
                IssueDate: $("#siInvoiceIssueDate").val() || "",
                Notes: $.trim($("#siInvoiceNotes").val() || ""),
                __RequestVerificationToken: antiForgeryToken
            };

            const dueDate = $("#siInvoiceDueDate").val();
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
            const $button = $("#siInvoiceSubmit").prop("disabled", true);

            ajax({
                url: makeUrl(config.createUrl, orderId),
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    closeModal($("#siInvoiceModal"));
                    toast("success", response.message || "Invoice created.");
                    refreshAll();
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to create invoices.");
                    } else if (xhr.status === 404) {
                        closeModal($("#siInvoiceModal"));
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

        $("#siConfirmDeleteInvoice").on("click", function () {
            if (!pendingDeleteInvoice) {
                return;
            }

            const invoice = pendingDeleteInvoice;
            const $button = $(this).prop("disabled", true);

            ajax({
                url: makeUrl(config.deleteUrl, invoice.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    closeModal($("#siDeleteInvoiceModal"));
                    pendingDeleteInvoice = null;
                    toast("success", response.message || "Invoice deleted.");
                    refreshAll();
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        closeModal($("#siDeleteInvoiceModal"));
                        pendingDeleteInvoice = null;
                        toast("error", xhr.responseJSON.message || "Unable to delete the invoice.");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete invoices.");
                    } else if (xhr.status === 404) {
                        closeModal($("#siDeleteInvoiceModal"));
                        pendingDeleteInvoice = null;
                        toast("warning", "That invoice no longer exists.");
                        refreshAll();
                    } else {
                        toast("error", "Unable to delete the invoice.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $('input[name="siSendChannel"]').on("change", function () {
            updateSendChannel();
        });

        $("#siSendRecipient").on("input", function () {
            const channel = selectedSendChannel();
            if (channel === "Email") {
                sendContacts.email = $(this).val();
            } else {
                sendContacts.phone = $(this).val();
            }
        });

        $("#siSendForm").on("submit", function (event) {
            event.preventDefault();

            if (!activeSend) {
                return;
            }

            $("#siSendError").prop("hidden", true).text("");
            $("#siSendForm [data-field-error]").text("");
            $("#siSendResult").prop("hidden", true);

            const channel = selectedSendChannel();
            const recipient = $.trim($("#siSendRecipient").val() || "");

            if (!recipient) {
                $("#siSendError").text("Enter a recipient for this delivery.").prop("hidden", false);
                $('#siSendForm [data-field-error="Recipient"]').text("Recipient is required.");
                $("#siSendRecipient").trigger("focus");
                return;
            }

            const $button = $("#siSendSubmit").prop("disabled", true);

            ajax({
                url: makeUrl(config.sendUrl, activeSend.id),
                method: "POST",
                data: {
                    Channel: channel,
                    Recipient: recipient,
                    Message: $.trim($("#siSendMessage").val() || ""),
                    __RequestVerificationToken: antiForgeryToken
                }
            })
                .done(function (response) {
                    const result = response.data || {};

                    if (response.delivered) {
                        closeModal($("#siSendModal"));
                        toast("success", response.message || "Invoice sent.");
                        refreshAll();
                        return;
                    }

                    const $result = $("#siSendResult");
                    $("#siSendResultTitle").text("PDF ready to share");
                    $("#siSendResultMessage").text(response.message || result.message || "");

                    if (result.shareUrl) {
                        $("#siSendShareLink").attr("href", result.shareUrl).prop("hidden", false);
                    } else {
                        $("#siSendShareLink").prop("hidden", true).attr("href", "#");
                    }

                    $("#siSendDownloadLink").attr("href", makeUrl(config.downloadUrl, activeSend.id));
                    $result.prop("hidden", false);
                    toast("info", response.message || "Download the PDF and send it manually.");
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showSendError(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to send this invoice.");
                    } else if (xhr.status === 404) {
                        closeModal($("#siSendModal"));
                        toast("warning", "That invoice no longer exists.");
                        refreshAll();
                    } else {
                        toast("error", "Unable to send the invoice.");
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

        function clearFocusOrderFromUrl() {
            if (!window.history || !window.URL) {
                return;
            }

            const url = new URL(window.location.href);
            if (url.searchParams.has("orderId")) {
                url.searchParams.delete("orderId");
                window.history.replaceState(null, "", url.toString());
            }
        }

        function applyFocusOrder() {
            const focusId = config.focusOrderId || "";
            if (!focusId) {
                return;
            }

            const $option = $("#siOrderSelect option").filter(function () {
                return String(this.value).toLowerCase() === String(focusId).toLowerCase();
            }).first();

            clearFocusOrderFromUrl();

            if (!canCreate) {
                toast("warning", "You do not have permission to create sales invoices.");
                return;
            }

            if (!$option.length) {
                toast("warning", "That sales order has no remaining balance to invoice.");
                return;
            }

            openCreateModal(focusId);
        }

        if (typeof window.initSelect2 === "function") {
            window.initSelect2("#siOrderSelect");
        }

        applyFocusOrder();
        loadSummary();
    });
})(window.jQuery);
