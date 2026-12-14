/* =========================================================
 * Automation - Google Sheet
 * Live activity grid, secure webhook settings and API keys.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("GoogleSheet.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("AutomationSheetPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const canUpdate = config.canUpdate === "true";
        const antiForgeryToken = $('input[name="__RequestVerificationToken"]').first().val();
        const pollIntervalMs = 10000;

        let grid = null;
        let endpoint = "";
        let siteEndpoint = "";
        let polling = false;
        let lastFocusedElement = null;

        const localHosts = ["localhost", "127.0.0.1", "::1", "[::1]"];

        function buildEndpoint(settings, fallback) {
            const base = String((settings && settings.publicBaseUrl) || "")
                .trim()
                .replace(/\/+$/, "");

            return base
                ? base + "/api/automation/sheet/leads"
                : (fallback || "");
        }

        function updateLocalhostWarning() {
            let isLocal = false;

            try {
                isLocal = localHosts.indexOf(new URL(endpoint).hostname) >= 0;
            } catch (error) {
                isLocal = false;
            }

            $("#sheetLocalhostWarning").prop("hidden", !isLocal);
        }

        function toast(type, message) {
            if (window.SmartToast && typeof window.SmartToast[type] === "function") {
                window.SmartToast[type](message);
            }
        }

        function dateTime(value) {
            return window.CommonGrid ? window.CommonGrid.dateTime(value) : (value || "-");
        }

        function escapeHtml(value) {
            return window.CommonGrid
                ? window.CommonGrid.escapeHtml(value == null ? "" : value)
                : $("<div>").text(value == null ? "" : value).html();
        }

        function openModal($modal) {
            lastFocusedElement = document.activeElement;
            $modal.prop("hidden", false).addClass("is-open").attr("aria-hidden", "false");
            $("body").addClass("modal-open");

            window.setTimeout(function () {
                $modal.find("button, input").first().trigger("focus");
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

        function showFormError(message) {
            $("#sheetFormError").text(message).prop("hidden", false);
        }

        function clearFormErrors() {
            $("#sheetFormError").prop("hidden", true).text("");
            $("#automationSheetForm [data-field-error]").text("");
        }

        function showValidationErrors(response) {
            clearFormErrors();

            if (response && response.message) {
                showFormError(response.message);
            }

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    $('#automationSheetForm [data-field-error="' + field + '"]').text(text);
                });
            }
        }

        function copyText(value, successMessage) {
            const text = String(value || "");

            function fallback() {
                const input = document.createElement("textarea");
                input.value = text;
                input.setAttribute("readonly", "");
                input.style.position = "fixed";
                input.style.opacity = "0";
                document.body.appendChild(input);
                input.select();

                try {
                    document.execCommand("copy");
                    toast("success", successMessage);
                } catch (error) {
                    toast("error", "Copy failed. Select the text and copy it manually.");
                } finally {
                    document.body.removeChild(input);
                }
            }

            if (navigator.clipboard && window.isSecureContext) {
                navigator.clipboard.writeText(text)
                    .then(function () {
                        toast("success", successMessage);
                    })
                    .catch(fallback);
                return;
            }

            fallback();
        }

        function renderSettings(data) {
            const settings = data.settings || {};
            siteEndpoint = data.ingestUrl || "";
            endpoint = buildEndpoint(settings, siteEndpoint);

            $("#sheetName").val(settings.sheetName || "");
            $("#sheetTabName").val(settings.leadTabName || "Leads");
            $("#sheetSpreadsheetUrl").val(settings.spreadsheetUrl || "");
            $("#sheetPublicBaseUrl").val(settings.publicBaseUrl || "");
            $("#sheetEnabled").prop("checked", settings.isEnabled !== false);

            $("#sheetTotalEvents").text(Number(settings.totalEvents) || 0);
            $("#sheetTotalLeads").text(Number(settings.totalLeads) || 0);
            $("#sheetLastEvent").text(settings.lastEventAtUtc ? dateTime(settings.lastEventAtUtc) : "—");
            $("#sheetLastLead").text(settings.lastLeadAtUtc ? dateTime(settings.lastLeadAtUtc) : "—");

            $("#sheetEndpoint").text(endpoint);
            updateLocalhostWarning();

            const keyState = $("#sheetKeyState");
            if (settings.hasApiKey) {
                keyState
                    .removeClass("badge-muted badge-warning")
                    .addClass("badge-success")
                    .text("Key " + (settings.apiKeyPrefix || "") + "…");

                $("#sheetKeyHint").text(
                    "Key generated " + dateTime(settings.apiKeyCreatedAtUtc) +
                    ". The full key is only shown when it is created."
                );
            } else {
                keyState
                    .removeClass("badge-success badge-warning")
                    .addClass("badge-muted")
                    .text("No key");
                $("#sheetKeyHint").text("Generate an API key to start accepting rows.");
            }

            const liveBadge = $("#sheetLiveBadge")
                .removeClass("is-paused is-ready is-off is-connected");

            const hasKey = settings.hasApiKey === true;
            const isEnabled = settings.isEnabled !== false;
            const lastEvent = settings.lastEventAtUtc ? new Date(settings.lastEventAtUtc) : null;
            const recentEvent = lastEvent &&
                !isNaN(lastEvent.getTime()) &&
                Date.now() - lastEvent.getTime() < 5 * 60 * 1000;

            if (!hasKey) {
                liveBadge.addClass("is-off").text("Not connected");
            } else if (!isEnabled) {
                liveBadge.addClass("is-paused").text("Paused");
            } else if (!lastEvent) {
                liveBadge.addClass("is-ready").text("Waiting for first row");
            } else if (recentEvent) {
                liveBadge.text("Live");
            } else {
                liveBadge.addClass("is-connected").text("Connected");
            }

            renderScript(settings);
        }

        function renderScript() {
            const script = [
                "// MultiTERP - Google Sheets to CRM",
                "// Script v2 - columns are read by header name (order does not matter).",
                'const ENDPOINT = "' + endpoint + '";',
                'const API_KEY = "PASTE_YOUR_API_KEY_HERE";',
                'const SHEET_NAME = "' + ($("#sheetTabName").val() || "Leads") + '";',
                "",
                "// Columns are matched by header name, so their order in the sheet does not matter.",
                "const COLUMNS = [",
                '  "Name", "Company Name", "Email", "Phone", "Estimated Budget",',
                '  "Customer Type", "Lead Source", "Lead Stage", "Service",',
                '  "Assigned To", "Expected Close Date", "Next Follow Up",',
                '  "External ID", "Remarks", "Is Converted To Deal",',
                '  "Converted To Deal Time"',
                "];",
                "",
                "function onSheetEdit(e) {",
                "  if (!e || !e.range) return;",
                "  const sheet = e.range.getSheet();",
                "  if (sheet.getName() !== SHEET_NAME) return;",
                "  const headers = readHeaders_(sheet);",
                "  const start = e.range.getRow();",
                "  const count = e.range.getNumRows();",
                "  for (let row = start; row < start + count; row++) {",
                "    if (row >= 2) sendRow_(sheet, row, headers);",
                "  }",
                "}",
                "",
                "function syncAllRows() {",
                "  const sheet = SpreadsheetApp.getActive().getSheetByName(SHEET_NAME);",
                "  if (!sheet) throw new Error('Sheet not found: ' + SHEET_NAME);",
                "  const last = sheet.getLastRow();",
                "  const headers = readHeaders_(sheet);",
                "  console.log('Syncing rows 2-' + last + ' to ' + ENDPOINT);",
                "  for (let row = 2; row <= last; row++) {",
                "    sendRow_(sheet, row, headers);",
                "  }",
                "}",
                "",
                "function readHeaders_(sheet) {",
                "  const width = Math.max(sheet.getLastColumn(), COLUMNS.length);",
                "  return sheet.getRange(1, 1, 1, width).getValues()[0];",
                "}",
                "",
                "function normalize_(value) {",
                "  return String(value == null ? '' : value).toLowerCase().replace(/[^a-z0-9]/g, '');",
                "}",
                "",
                "function headerIndex_(headers) {",
                "  const map = {};",
                "  for (let i = 0; i < headers.length; i++) {",
                "    const key = normalize_(headers[i]);",
                "    if (key && map[key] === undefined) map[key] = i;",
                "  }",
                "  return map;",
                "}",
                "",
                "function pick_(values, index, name) {",
                "  const i = index[normalize_(name)];",
                "  return i === undefined ? '' : values[i];",
                "}",
                "",
                "function sendRow_(sheet, row, headers) {",
                "  const width = Math.max(headers.length, COLUMNS.length);",
                "  const values = sheet.getRange(row, 1, 1, width).getValues()[0];",
                "  if (values.every(function (v) { return v === '' || v === null; })) return;",
                "  const index = headerIndex_(headers);",
                "",
                "  const text = function (v) { return v === null || v === undefined ? '' : String(v).trim(); };",
                "  const num = function (v) { const n = Number(String(v).replace(/[^0-9.\\-]/g, '')); return isNaN(n) ? 0 : n; };",
                "  const date = function (v) {",
                "    if (!v) return null;",
                "    const d = v instanceof Date ? v : new Date(v);",
                "    return isNaN(d.getTime()) ? null : Utilities.formatDate(d, Session.getScriptTimeZone(), 'yyyy-MM-dd');",
                "  };",
                "  const bool = function (v) { return /^(true|yes|1|y)$/i.test(String(v == null ? '' : v).trim()); };",
                "",
                "  const payload = {",
                "    rowNumber: row,",
                "    name: text(pick_(values, index, 'Name')),",
                "    companyName: text(pick_(values, index, 'Company Name')),",
                "    email: text(pick_(values, index, 'Email')),",
                "    phone: text(pick_(values, index, 'Phone')),",
                "    estimatedBudget: num(pick_(values, index, 'Estimated Budget')),",
                "    customerType: text(pick_(values, index, 'Customer Type')),",
                "    leadSource: text(pick_(values, index, 'Lead Source')),",
                "    leadStage: text(pick_(values, index, 'Lead Stage')),",
                "    service: text(pick_(values, index, 'Service')),",
                "    assignedTo: text(pick_(values, index, 'Assigned To')),",
                "    expectedCloseDate: date(pick_(values, index, 'Expected Close Date')),",
                "    nextFollowUpDate: date(pick_(values, index, 'Next Follow Up')),",
                "    externalId: text(pick_(values, index, 'External ID')),",
                "    remarks: text(pick_(values, index, 'Remarks')),",
                "    isConvertedToDeal: bool(pick_(values, index, 'Is Converted To Deal')),",
                "    convertedToDealTime: date(pick_(values, index, 'Converted To Deal Time'))",
                "  };",
                "",
                "  const response = UrlFetchApp.fetch(ENDPOINT, {",
                "    method: 'post',",
                "    contentType: 'application/json',",
                "    headers: { 'X-Automation-Key': API_KEY },",
                "    payload: JSON.stringify(payload),",
                "    muteHttpExceptions: true",
                "  });",
                "",
                "  const code = response.getResponseCode();",
                "  const body = response.getContentText();",
                "  if (code >= 300) {",
                "    console.error('Row ' + row + ' failed: ' + code + ' ' + body);",
                "  } else {",
                "    console.log('Row ' + row + ' synced: ' + code);",
                "  }",
                "}"
            ].join("\n");

            $("#sheetScriptCode").text(script);
        }

        function statusBadge(status) {
            const value = String(status || "");
            let className = "badge-muted";

            if (value === "Imported") {
                className = "badge-success";
            } else if (value === "Skipped") {
                className = "badge-warning";
            } else if (value === "Failed") {
                className = "badge-danger";
            }

            return '<span class="badge ' + className + '">' + escapeHtml(value || "-") + "</span>";
        }

        function buildGrid(rows) {
            grid = window.initGrid("SheetEventsGrid", {
                title: "Live sheet activity",
                rowData: rows,
                showExport: true,
                exportFileName: "google-sheet-activity.csv",
                pageSize: 15,
                pageSizes: [10, 15, 25, 50],
                gridOptions: {
                    // The Result message can be long, so keep the activity table
                    // horizontally scrollable instead of clipping the right side.
                    alwaysShowHorizontalScroll: true,
                    suppressHorizontalScroll: false
                },
                defaultColDef: {
                    sortable: true,
                    resizable: true,
                    minWidth: 110
                },
                columnDefs: [
                    {
                        field: "receivedAtUtc",
                        headerName: "Received",
                        minWidth: 150,
                        valueFormatter: function (params) {
                            return dateTime(params.value);
                        }
                    },
                    { field: "rowNumber", headerName: "Sheet row", width: 100, minWidth: 90 },
                    { field: "leadName", headerName: "Lead", minWidth: 150 },
                    { field: "leadEmail", headerName: "Email", minWidth: 190 },
                    {
                        field: "status",
                        headerName: "Status",
                        width: 120,
                        minWidth: 110,
                        cellRenderer: function (params) {
                            return statusBadge(params.value);
                        }
                    },
                    {
                        field: "message",
                        headerName: "Result",
                        width: 900,
                        minWidth: 320,
                        tooltipValueGetter: function (params) {
                            return params.value || "";
                        }
                    }
                ]
            });
        }

        function loadEvents() {
            return $.ajax({
                url: config.listUrl,
                method: "GET",
                data: { take: 150 },
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            }).done(function (rows) {
                if (!grid) {
                    buildGrid(rows || []);
                } else {
                    grid.setRowData(rows || []);
                }
            });
        }

        function loadSettings() {
            return $.ajax({
                url: config.settingsUrl,
                method: "GET",
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            }).done(renderSettings);
        }

        function poll() {
            if (polling || document.hidden) {
                return;
            }

            polling = true;
            $.when(loadSettings(), loadEvents()).always(function () {
                polling = false;
            });
        }

        $("#automationSheetForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            const payload = {
                __RequestVerificationToken: antiForgeryToken,
                SheetName: $("#sheetName").val(),
                LeadTabName: $("#sheetTabName").val(),
                SpreadsheetUrl: $("#sheetSpreadsheetUrl").val(),
                PublicBaseUrl: $("#sheetPublicBaseUrl").val(),
                IsEnabled: $("#sheetEnabled").is(":checked")
            };

            const $button = $("#saveSheetSettings").prop("disabled", true);

            $.ajax({
                url: config.saveUrl,
                method: "POST",
                data: payload,
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            })
                .done(function (response) {
                    renderSettings({ settings: response.settings, ingestUrl: siteEndpoint });
                    toast("success", response.message || "Automation settings saved.");
                    loadEvents();
                })
                .fail(function (xhr) {
                    const response = xhr.responseJSON;
                    showValidationErrors(response);
                    toast("error", (response && response.message) || "Unable to save the settings.");
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#generateSheetKey").on("click", function () {
            const $button = $(this).prop("disabled", true);

            $.ajax({
                url: config.keyUrl,
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken },
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            })
                .done(function (response) {
                    const key = response.data || {};
                    $("#sheetKeyValue").val(key.apiKey || "");
                    openModal($("#sheetKeyModal"));
                    toast("success", response.message || "API key generated.");
                    loadSettings();
                })
                .fail(function (xhr) {
                    const response = xhr.responseJSON;
                    toast("error", (response && response.message) || "Unable to generate a key.");
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#copyEndpoint").on("click", function () {
            copyText(endpoint, "Webhook URL copied.");
        });

        $("#copySheetScript").on("click", function () {
            copyText($("#sheetScriptCode").text(), "Apps Script copied.");
        });

        $("#copySheetKey").on("click", function () {
            copyText($("#sheetKeyValue").val(), "API key copied.");
        });

        $("#sheetKeyModal [data-modal-close]").on("click", function () {
            closeModal($("#sheetKeyModal"));
        });

        $(document).on("keydown", function (event) {
            if (event.key === "Escape" && $("#sheetKeyModal").hasClass("is-open")) {
                closeModal($("#sheetKeyModal"));
            }
        });

        $("#sheetTabName").on("input", function () {
            renderScript();
        });

        $("#sheetPublicBaseUrl").on("input", function () {
            endpoint = buildEndpoint({ publicBaseUrl: $(this).val() }, siteEndpoint);
            $("#sheetEndpoint").text(endpoint);
            updateLocalhostWarning();
            renderScript();
        });

        if (!canUpdate) {
            $("#automationSheetForm input").prop("disabled", true);
        }

        loadSettings();
        loadEvents();
        window.setInterval(poll, pollIntervalMs);
    });
})(window.jQuery);
