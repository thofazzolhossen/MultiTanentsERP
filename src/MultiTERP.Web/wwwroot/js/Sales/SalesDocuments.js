/* =========================================================
 * Sales Documents
 * Shared editor, branded PDF download and Email/WhatsApp delivery
 * for CRM Proposals and Sales Quotations.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("SalesDocuments.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("SalesDocumentsPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const docLabel = config.documentLabel || "Document";
        const isProposal = String(config.documentType || "").toLowerCase() === "proposal";
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const canSend = config.canSend === "true";
        const canOrder = config.canOrder === "true";
        const antiForgeryToken = $('input[name="__RequestVerificationToken"]').first().val();
        const icons = window.AppIcons || {};

        let grid = null;
        let pendingDelete = null;
        let lastFocusedElement = null;
        let activeSend = null;
        let sendContacts = { email: "", phone: "" };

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

        function currencyCode() {
            return ($("#sdCurrency").val() || "USD").toUpperCase();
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

        function isExpiringSoon(row) {
            if (!row || !row.validUntil) {
                return false;
            }

            const status = Number(row.status);
            if (status !== 0 && status !== 1) {
                return false;
            }

            const parts = String(row.validUntil).slice(0, 10).split("-");
            if (parts.length !== 3) {
                return false;
            }

            const expiry = new Date(Number(parts[0]), Number(parts[1]) - 1, Number(parts[2]));
            if (Number.isNaN(expiry.getTime())) {
                return false;
            }

            const today = new Date();
            today.setHours(0, 0, 0, 0);
            const diff = Math.round((expiry.getTime() - today.getTime()) / 86400000);
            return diff >= 0 && diff <= 7;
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

            const count = Number(summary.documentCount) || 0;
            const draft = Number(summary.draftCount) || 0;
            const sent = Number(summary.sentCount) || 0;
            const accepted = Number(summary.acceptedCount) || 0;
            const expiring = Number(summary.expiringSoonCount) || 0;

            setText("sdHeroTitle", count === 0
                ? "Start your first " + docLabel.toLowerCase()
                : isProposal
                    ? "Proposals that move deals forward"
                    : "Quotations ready for customer decisions");
            setText("sdHeroInsight", summary.insight || "");
            setText("sdTotalValue", money(summary.totalValue, "USD", 0));
            setText("sdSentValue", money(summary.sentValue, "USD", 0));
            setText("sdAcceptedValue", money(summary.acceptedValue, "USD", 0));
            setText("sdDocumentCount", String(count));
            setText("sdDraftCount", String(draft));
            setText("sdSentCount", String(sent));
            setText("sdSentChipCount", String(sent));
            setText("sdAcceptedCount", String(accepted));
            setText("sdAcceptedChipCount", String(accepted));
            setText("sdExpiringCount", String(expiring));

            const chip = document.getElementById("sdExpiringChip");
            if (chip) {
                chip.hidden = expiring <= 0;
            }
        }

        function loadSummary() {
            return ajax({ url: config.summaryUrl, method: "GET" })
                .done(applySummary)
                .fail(function () {
                    toast("error", "Failed to refresh the " + docLabel.toLowerCase() + " summary.");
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
                    toast("error", "Failed to load " + docLabel.toLowerCase() + "s.");
                });
        }

        function renderActions(params) {
            if (!params.data) {
                return "";
            }

            const row = params.data;
            const wrap = document.createElement("div");
            wrap.className = "cg-row-actions";

            const download = document.createElement("a");
            download.className = "icon-btn icon-btn-pdf";
            download.href = makeUrl(config.downloadUrl, row.id);
            download.title = "Download PDF for " + row.documentNumber;
            download.setAttribute("aria-label", download.title);
            download.setAttribute("download", "");
            download.innerHTML = icons.pdf || '<i class="fa-solid fa-file-pdf" aria-hidden="true"></i>';
            wrap.appendChild(download);

            if (!isProposal && canOrder) {
                const order = document.createElement("a");
                order.className = "icon-btn icon-btn-order";
                order.href = makeUrl(config.orderUrl, row.id);
                order.title = "Create sales order from " + row.documentNumber;
                order.setAttribute("aria-label", order.title);
                order.innerHTML = icons.order || '<i class="fa-solid fa-clipboard-list" aria-hidden="true"></i>';
                wrap.appendChild(order);
            }

            if (canSend) {
                const send = document.createElement("button");
                send.type = "button";
                send.className = "icon-btn icon-btn-send";
                send.title = "Send " + row.documentNumber + " by email or WhatsApp";
                send.setAttribute("aria-label", send.title);
                send.innerHTML = icons.send || '<i class="fa-solid fa-paper-plane" aria-hidden="true"></i>';
                send.addEventListener("click", function () {
                    openSendModal(row);
                });
                wrap.appendChild(send);
            }

            if (canUpdate) {
                const edit = document.createElement("button");
                edit.type = "button";
                edit.className = "icon-btn icon-btn-edit";
                edit.title = "Edit " + row.documentNumber;
                edit.setAttribute("aria-label", edit.title);
                edit.innerHTML = icons.edit || '<i class="fa-solid fa-pen-to-square" aria-hidden="true"></i>';
                edit.addEventListener("click", function () {
                    openEditDocument(row);
                });
                wrap.appendChild(edit);
            }

            if (canDelete) {
                const remove = document.createElement("button");
                remove.type = "button";
                remove.className = "icon-btn icon-btn-delete";
                remove.title = "Delete " + row.documentNumber;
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
                    "<span>New " + escapeHtml(docLabel.toLowerCase()) + "</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a new " + docLabel.toLowerCase(),
                onClick: function () {
                    openEditor(null);
                }
            });
        }

        grid = window.initGrid("SalesDocumentsGrid", {
            title: docLabel + "s",
            exportFileName: docLabel.toLowerCase() + "s.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "documentNumber",
                    headerName: "Document",
                    flex: 1.25,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return '<span class="sd-doc-cell">' +
                            "<strong>" + escapeHtml(params.data.documentNumber) + "</strong>" +
                            "<small>" + escapeHtml(params.data.title) + "</small>" +
                            "</span>";
                    }
                },
                {
                    field: "customerName",
                    headerName: "Customer",
                    flex: 1.35,
                    minWidth: 190,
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
                    field: "validUntil",
                    headerName: "Valid until",
                    flex: 0.9,
                    minWidth: 132,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        if (!params.value) {
                            return '<span class="muted">No expiry</span>';
                        }

                        const text = escapeHtml(formatDate(params.value));
                        return isExpiringSoon(params.data)
                            ? '<span class="sd-expiring">' + text + "</span>"
                            : text;
                    }
                },
                {
                    field: "total",
                    headerName: "Total",
                    flex: 0.9,
                    minWidth: 125,
                    type: "numericColumn",
                    cellClass: "sd-num-cell",
                    cellRenderer: function (params) {
                        return params.data ? escapeHtml(money(params.value, params.data.currency)) : "";
                    }
                },
                {
                    field: "statusLabel",
                    headerName: "Status",
                    flex: 0.7,
                    minWidth: 105,
                    cellRenderer: function (params) {
                        return params.data
                            ? badge(params.data.statusLabel, params.data.statusTone)
                            : "";
                    }
                },
                {
                    field: "channelLabel",
                    headerName: "Delivery",
                    flex: 1.05,
                    minWidth: 165,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        if (!params.data.sentAt) {
                            return '<span class="muted">Not sent</span>';
                        }

                        return '<span class="sd-doc-cell">' +
                            "<strong>" + escapeHtml(params.data.channelLabel || "Sent") + "</strong>" +
                            "<small>" + escapeHtml(params.data.sentTo || "") + "</small>" +
                            "</span>";
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.85,
                    minWidth: 165,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: renderActions
                }
            ]
        });

        /* -----------------------------------------------------
         * Document editor
         * --------------------------------------------------- */
        function clearFormErrors() {
            $("#sdDocumentFormError").prop("hidden", true).text("");
            $("#sdDocumentForm [data-field-error]").text("");
        }

        function fieldKeyToTarget(key) {
            const value = String(key || "");
            if (value.indexOf("Items") === 0) {
                return "Items";
            }
            return value;
        }

        function showFormErrors(response) {
            clearFormErrors();

            if (response && response.message) {
                $("#sdDocumentFormError").text(response.message).prop("hidden", false);
            }

            let firstInvalid = null;

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    const targetKey = fieldKeyToTarget(field);
                    const $target = $('#sdDocumentForm [data-field-error="' + targetKey + '"]');

                    if ($target.length) {
                        $target.text($target.text() ? $target.text() + " " + text : text);
                        if (!firstInvalid) {
                            if (targetKey === "Items") {
                                firstInvalid = $("#sdItems .sd-item-desc").first();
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

            $("#sdItems").append($row);
        }

        function recalcTotals() {
            const currency = currencyCode();
            let subtotal = 0;

            $("#sdItems .sd-item-row").each(function () {
                const $row = $(this);
                const quantity = parseNumber($row.find(".sd-item-qty").val());
                const price = parseNumber($row.find(".sd-item-price").val());
                const lineTotal = round2(quantity * price);

                subtotal += lineTotal;
                $row.find(".sd-item-total").text(money(lineTotal, currency));
            });

            subtotal = round2(subtotal);
            const discount = Math.min(Math.max(parseNumber($("#sdDiscountAmount").val()), 0), subtotal);
            const taxPercent = Math.min(Math.max(parseNumber($("#sdTaxPercent").val()), 0), 100);
            const taxable = round2(subtotal - discount);
            const taxAmount = round2(taxable * taxPercent / 100);
            const total = round2(taxable + taxAmount);

            setText("sdSubtotal", money(subtotal, currency));
            setText("sdDiscountDisplay", "-" + money(discount, currency));
            setText("sdTaxLabel", "Tax (" + pct(taxPercent) + ")");
            setText("sdTaxDisplay", money(taxAmount, currency));
            setText("sdTotalDisplay", money(total, currency));
        }

        function resetEditor() {
            const form = document.getElementById("sdDocumentForm");
            if (form) {
                form.reset();
            }

            clearFormErrors();
            $("#sdDocumentId").val("");
            $("#sdItems").empty();
            $("#sdStatusField").prop("hidden", true);
            $("#sdLeadSelect").val("").trigger("change.select2");
            $("#sdCurrency").val("USD");
            $("#sdDiscountAmount").val("0");
            $("#sdTaxPercent").val("0");
            $("#sdIssueDate").val(config.defaultIssueDate || "");
            $("#sdValidUntil").val(config.defaultValidUntil || "");
            addItemRow();
            recalcTotals();
        }

        function applyLead(leadId, forceTitle) {
            if (!leadId) {
                return;
            }

            const $option = $("#sdLeadSelect option").filter(function () {
                return String(this.value).toLowerCase() === String(leadId).toLowerCase();
            }).first();

            if (!$option.length) {
                return;
            }

            const name = $option.attr("data-name") || "";
            const company = $option.attr("data-company") || "";
            const email = $option.attr("data-email") || "";
            const phone = $option.attr("data-phone") || "";
            const service = $option.attr("data-service") || "";
            const budget = parseNumber($option.attr("data-budget"));

            if (name) {
                $("#sdCustomerName").val(name);
            }
            $("#sdCompanyName").val(company);
            $("#sdCustomerEmail").val(email);
            $("#sdCustomerPhone").val(phone);

            if (forceTitle || !$("#sdTitle").val()) {
                $("#sdTitle").val(docLabel + " for " + (company || name));
            }

            if (service) {
                const $rows = $("#sdItems .sd-item-row");
                const $first = $rows.first();

                if ($rows.length === 1 &&
                    !$.trim($first.find(".sd-item-desc").val() || "") &&
                    parseNumber($first.find(".sd-item-qty").val()) === 1 &&
                    parseNumber($first.find(".sd-item-price").val()) === 0) {
                    $first.find(".sd-item-desc").val(service);
                    $first.find(".sd-item-qty").val(1);
                    $first.find(".sd-item-price").val(budget > 0 ? budget : 0);
                }
            }

            recalcTotals();
        }

        function openEditor(data, options) {
            resetEditor();
            const settings = options || {};

            if (data && data.id) {
                $("#sdDocumentId").val(data.id);
                $("#sdLeadSelect").val(data.leadId || "").trigger("change.select2");
                $("#sdTitle").val(data.title || "");
                $("#sdCustomerName").val(data.customerName || "");
                $("#sdCompanyName").val(data.companyName || "");
                $("#sdCustomerEmail").val(data.customerEmail || "");
                $("#sdCustomerPhone").val(data.customerPhone || "");
                $("#sdCustomerAddress").val(data.customerAddress || "");
                $("#sdIssueDate").val(String(data.issueDate || "").slice(0, 10));
                $("#sdValidUntil").val(data.validUntil ? String(data.validUntil).slice(0, 10) : "");
                $("#sdCurrency").val(String(data.currency || "USD").toUpperCase());
                $("#sdDiscountAmount").val(data.discountAmount !== undefined ? data.discountAmount : 0);
                $("#sdTaxPercent").val(data.taxPercent !== undefined ? data.taxPercent : 0);
                $("#sdNotes").val(data.notes || "");
                $("#sdTerms").val(data.terms || "");
                $("#sdStatusField").prop("hidden", false);
                $("#sdStatus").val(String(Number(data.status) || 0));

                $("#sdItems").empty();
                const items = data.items && data.items.length ? data.items : [{}];
                items.forEach(function (item) {
                    addItemRow(item);
                });

                $("#sdDocumentModalTitle").text("Edit " + docLabel.toLowerCase());
                $("#sdDocumentModalSub").text((data.documentNumber || "") + " - " + (data.customerName || ""));
                $("#sdSaveDocumentText").text("Save changes");
                recalcTotals();
            } else {
                $("#sdDocumentModalTitle").text("New " + docLabel.toLowerCase());
                $("#sdDocumentModalSub").text(docLabel + " details, line items and totals.");
                $("#sdSaveDocumentText").text("Save " + docLabel.toLowerCase());
            }

            openModal($("#sdDocumentModal"));

            if (settings.leadId) {
                $("#sdLeadSelect").val(settings.leadId).trigger("change");
                $("#sdLeadSelect").trigger("change.select2");
                applyLead(settings.leadId, true);
            }
        }

        function openEditDocument(row) {
            if (!row || !row.id) {
                return;
            }

            ajax({ url: makeUrl(config.getUrl, row.id), method: "GET" })
                .done(function (document) {
                    openEditor(document);
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to open this " + docLabel.toLowerCase() + ".");
                    } else if (xhr.status === 404) {
                        toast("warning", "That " + docLabel.toLowerCase() + " no longer exists.");
                        refreshAll();
                    } else {
                        toast("error", "Unable to load the " + docLabel.toLowerCase() + ".");
                    }
                });
        }

        function collectDocumentPayload() {
            const data = {
                Title: $.trim($("#sdTitle").val() || ""),
                CustomerName: $.trim($("#sdCustomerName").val() || ""),
                CompanyName: $.trim($("#sdCompanyName").val() || ""),
                CustomerEmail: $.trim($("#sdCustomerEmail").val() || ""),
                CustomerPhone: $.trim($("#sdCustomerPhone").val() || ""),
                CustomerAddress: $.trim($("#sdCustomerAddress").val() || ""),
                IssueDate: $("#sdIssueDate").val() || "",
                Currency: currencyCode(),
                Notes: $.trim($("#sdNotes").val() || ""),
                Terms: $.trim($("#sdTerms").val() || ""),
                DiscountAmount: parseNumber($("#sdDiscountAmount").val()),
                TaxPercent: parseNumber($("#sdTaxPercent").val()),
                Status: Number($("#sdStatus").val() || 0),
                __RequestVerificationToken: antiForgeryToken
            };

            const leadId = $("#sdLeadSelect").val();
            if (leadId) {
                data.LeadId = leadId;
            }

            const validUntil = $("#sdValidUntil").val();
            if (validUntil) {
                data.ValidUntil = validUntil;
            }

            $("#sdItems .sd-item-row").each(function (index) {
                const $row = $(this);
                data["Items[" + index + "].Description"] = $.trim($row.find(".sd-item-desc").val() || "");
                data["Items[" + index + "].Quantity"] = parseNumber($row.find(".sd-item-qty").val());
                data["Items[" + index + "].UnitPrice"] = parseNumber($row.find(".sd-item-price").val());
            });

            return data;
        }

        /* -----------------------------------------------------
         * Delete
         * --------------------------------------------------- */
        function openDeleteModal(row) {
            pendingDelete = row;
            $("#sdDeleteName").text((row.documentNumber || docLabel) + " for " + (row.customerName || "this customer"));
            openModal($("#sdDeleteModal"));
        }

        /* -----------------------------------------------------
         * Send by Email or WhatsApp
         * --------------------------------------------------- */
        function selectedSendChannel() {
            return $('input[name="sdSendChannel"]:checked').val() || "Email";
        }

        function updateSendChannel() {
            const channel = selectedSendChannel();
            const isEmail = channel === "Email";

            $("#sdSendRecipientLabel").text(isEmail ? "Recipient email" : "WhatsApp number");
            $("#sdSendRecipient")
                .attr("type", isEmail ? "email" : "text")
                .attr("placeholder", isEmail ? "customer@company.com" : "+1 555 0100")
                .val(isEmail ? sendContacts.email : sendContacts.phone);
            $("#sdSendSubmitText").text(isEmail ? "Send email" : "Send on WhatsApp");
            $("#sdSendError").prop("hidden", true).text("");
            $("#sdSendForm [data-field-error]").text("");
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

            $("#sdSendDocumentId").val(row.id);
            $("#sdSendModalTitle").text("Send " + docLabel.toLowerCase());
            $("#sdSendModalSub").text((row.documentNumber || "") + " - " + (row.customerName || ""));
            $("#sdSendMessage").val("");
            $("#sdSendError").prop("hidden", true).text("");
            $("#sdSendForm [data-field-error]").text("");
            $("#sdSendResult").prop("hidden", true);
            $("#sdSendShareLink").prop("hidden", true).attr("href", "#");
            $("#sdSendDownloadLink").attr("href", makeUrl(config.downloadUrl, row.id));

            const defaultChannel = row.customerEmail || !row.customerPhone ? "Email" : "WhatsApp";
            $('input[name="sdSendChannel"][value="' + defaultChannel + '"]').prop("checked", true);
            updateSendChannel();
            openModal($("#sdSendModal"));
        }

        function showSendError(response) {
            $("#sdSendResult").prop("hidden", true);
            const message = response && response.message ? response.message : "Unable to send the document.";
            $("#sdSendError").text(message).prop("hidden", false);

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    const key = field === "Recipient" || field === "Channel" ? "Recipient" : field;
                    const $target = $('#sdSendForm [data-field-error="' + key + '"]');
                    if ($target.length) {
                        $target.text($target.text() ? $target.text() + " " + text : text);
                    }
                });
            }
        }

        /* -----------------------------------------------------
         * Events
         * --------------------------------------------------- */
        $("#sdAddDocument").on("click", function () {
            openEditor(null);
        });

        $("#sdLeadSelect").on("change", function () {
            applyLead($(this).val(), false);
        });

        $("#sdAddItem").on("click", function () {
            addItemRow();
            recalcTotals();
            $("#sdItems .sd-item-desc").last().trigger("focus");
        });

        $("#sdServiceQuickAdd").on("change", function () {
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
            recalcTotals();
            $("#sdItems .sd-item-desc").last().trigger("focus");
        });

        $("#sdItems").on("input change", "input", function () {
            recalcTotals();
        });

        $("#sdItems").on("click", ".sd-remove-item", function () {
            const $rows = $("#sdItems .sd-item-row");
            const $row = $(this).closest(".sd-item-row");

            if ($rows.length <= 1) {
                $row.find(".sd-item-desc").val("");
                $row.find(".sd-item-qty").val(1);
                $row.find(".sd-item-price").val(0);
            } else {
                $row.remove();
            }

            recalcTotals();
        });

        $("#sdDiscountAmount, #sdTaxPercent").on("input change", function () {
            recalcTotals();
        });

        $("#sdCurrency").on("change", function () {
            recalcTotals();
        });

        $("#sdDocumentForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            const id = $("#sdDocumentId").val();
            const isEdit = Boolean(id);
            const payload = collectDocumentPayload();
            const $button = $("#sdSaveDocument").prop("disabled", true);

            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    closeModal($("#sdDocumentModal"));
                    toast("success", response.message || (isEdit ? docLabel + " updated." : docLabel + " saved."));
                    refreshAll();
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save " + docLabel.toLowerCase() + "s.");
                    } else {
                        toast("error", "Unable to save the " + docLabel.toLowerCase() + ".");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#sdConfirmDelete").on("click", function () {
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
                    closeModal($("#sdDeleteModal"));
                    pendingDelete = null;
                    toast("success", response.message || docLabel + " deleted.");
                    refreshAll();
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete " + docLabel.toLowerCase() + "s.");
                    } else {
                        toast("error", "Unable to delete the " + docLabel.toLowerCase() + ".");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $('input[name="sdSendChannel"]').on("change", function () {
            updateSendChannel();
        });

        $("#sdSendRecipient").on("input", function () {
            const channel = selectedSendChannel();
            if (channel === "Email") {
                sendContacts.email = $(this).val();
            } else {
                sendContacts.phone = $(this).val();
            }
        });

        $("#sdSendForm").on("submit", function (event) {
            event.preventDefault();

            if (!activeSend) {
                return;
            }

            $("#sdSendError").prop("hidden", true).text("");
            $("#sdSendForm [data-field-error]").text("");
            $("#sdSendResult").prop("hidden", true);

            const channel = selectedSendChannel();
            const recipient = $.trim($("#sdSendRecipient").val() || "");

            if (!recipient) {
                $("#sdSendError").text("Enter a recipient for this delivery.").prop("hidden", false);
                $('#sdSendForm [data-field-error="Recipient"]').text("Recipient is required.");
                $("#sdSendRecipient").trigger("focus");
                return;
            }

            const $button = $("#sdSendSubmit").prop("disabled", true);

            ajax({
                url: makeUrl(config.sendUrl, activeSend.id),
                method: "POST",
                data: {
                    Channel: channel,
                    Recipient: recipient,
                    Message: $.trim($("#sdSendMessage").val() || ""),
                    __RequestVerificationToken: antiForgeryToken
                }
            })
                .done(function (response) {
                    const result = response.data || {};

                    if (response.delivered) {
                        closeModal($("#sdSendModal"));
                        toast("success", response.message || "Document sent.");
                        refreshAll();
                        return;
                    }

                    const $result = $("#sdSendResult");
                    $("#sdSendResultTitle").text("PDF ready to share");
                    $("#sdSendResultMessage").text(response.message || result.message || "");

                    if (result.shareUrl) {
                        $("#sdSendShareLink").attr("href", result.shareUrl).prop("hidden", false);
                    } else {
                        $("#sdSendShareLink").prop("hidden", true).attr("href", "#");
                    }

                    $("#sdSendDownloadLink").attr("href", makeUrl(config.downloadUrl, activeSend.id));
                    $result.prop("hidden", false);
                    toast("info", response.message || "Download the PDF and send it manually.");
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showSendError(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to send this " + docLabel.toLowerCase() + ".");
                    } else {
                        toast("error", "Unable to send the " + docLabel.toLowerCase() + ".");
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
         * Lead focus from CRM actions
         * --------------------------------------------------- */
        function clearFocusLeadFromUrl() {
            if (!window.history || !window.URL) {
                return;
            }

            const url = new URL(window.location.href);
            if (url.searchParams.has("leadId")) {
                url.searchParams.delete("leadId");
                window.history.replaceState(null, "", url.toString());
            }
        }

        function applyFocusLead() {
            const focusId = config.focusLeadId || "";
            if (!focusId) {
                return;
            }

            const $option = $("#sdLeadSelect option").filter(function () {
                return String(this.value).toLowerCase() === String(focusId).toLowerCase();
            }).first();

            clearFocusLeadFromUrl();

            if (!$option.length) {
                return;
            }

            if (!canCreate) {
                toast("warning", "You do not have permission to create a new " + docLabel.toLowerCase() + ".");
                return;
            }

            openEditor(null, { leadId: focusId });
        }

        window.initSelect2("#sdLeadSelect");
        applyFocusLead();
        loadSummary();
    });
})(window.jQuery);
