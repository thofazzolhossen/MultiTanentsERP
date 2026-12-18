/* =========================================================
 * Accounts - General Ledger
 * Read-only ledger report built from posted voucher lines.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("GeneralLedger.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("GeneralLedgerPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const escapeHtml = CommonGrid.escapeHtml;
        let grid = null;

        function toast(type, message) {
            if (window.SmartToast && typeof window.SmartToast[type] === "function") {
                window.SmartToast[type](message);
            }
        }

        function ajax(options) {
            return $.ajax($.extend({
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            }, options));
        }

        function formatAmount(value) {
            return (Number(value) || 0).toLocaleString(undefined, {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2
            });
        }

        function buildFilterParams() {
            const params = {};
            const accountId = $("#ledgerAccountFilter").val();
            const fromDate = $("#ledgerFromDate").val();
            const toDate = $("#ledgerToDate").val();

            if (accountId) {
                params.accountId = accountId;
            }
            if (fromDate) {
                params.fromDate = fromDate;
            }
            if (toDate) {
                params.toDate = toDate;
            }

            return params;
        }

        function validateFilter() {
            const fromDate = $("#ledgerFromDate").val();
            const toDate = $("#ledgerToDate").val();

            if (fromDate && toDate && fromDate > toDate) {
                toast("error", "From date cannot be after to date.");
                return false;
            }

            return true;
        }

        function updateSummary(summary) {
            if (!summary) {
                return;
            }

            const entryCount = Number(summary.entryCount) || 0;
            const hasAccount = Boolean(summary.selectedAccountId);

            $("#ledgerHeroTitle").text(
                entryCount === 0
                    ? "General ledger activity from posted vouchers"
                    : "Posted voucher movements across your ledger"
            );
            $("#ledgerHeroInsight").text(summary.insight || "");
            $("#ledgerTotalDebit").text(formatAmount(summary.totalDebit));
            $("#ledgerTotalCredit").text(formatAmount(summary.totalCredit));
            $("#ledgerEntryCount").text(entryCount);
            $("#ledgerVoucherCount").text(Number(summary.voucherCount) || 0);
            $("#ledgerEntryChipCount").text(entryCount);
            $("#ledgerAccountChipCount").text(Number(summary.accountCount) || 0);

            const $strip = $("#ledgerAccountStrip");
            $strip.prop("hidden", !hasAccount);
            if (hasAccount) {
                $("#ledgerSelectedAccount").text(
                    (summary.selectedAccountCode || "") + " - " + (summary.selectedAccountName || "")
                );
                $("#ledgerOpeningBalance").text(formatAmount(summary.openingBalance || 0));
                $("#ledgerPeriodDebit").text(formatAmount(summary.totalDebit));
                $("#ledgerPeriodCredit").text(formatAmount(summary.totalCredit));
                $("#ledgerClosingBalance").text(formatAmount(summary.closingBalance || 0));
            }

            const $chip = $("#ledgerBalanceChip");
            $chip.removeClass("is-success is-warning is-info is-muted");

            if (hasAccount) {
                const normalBalance = summary.normalBalance || "-";
                $strip.prop("hidden", false);
                $chip.addClass("is-info");
                $("#ledgerBalanceChipText").text("Normal balance: " + normalBalance);
                $("#ledgerFocusLabel").text("Closing balance");
                $("#ledgerFocusValue").text(formatAmount(summary.closingBalance || 0));
                $("#ledgerFocusHint").text("Normal balance: " + normalBalance);
            } else {
                $("#ledgerFocusLabel").text("Accounts with activity");
                $("#ledgerFocusValue").text(Number(summary.accountCount) || 0);
                $("#ledgerFocusHint").text("Accounts with posted entries");

                if (entryCount === 0) {
                    $chip.addClass("is-muted");
                    $("#ledgerBalanceChipText").text("No posted entries");
                } else if (summary.isBalanced) {
                    $chip.addClass("is-success");
                    $("#ledgerBalanceChipText").text("Debits = Credits");
                } else {
                    $chip.addClass("is-warning");
                    $("#ledgerBalanceChipText").text("Out of balance");
                }
            }
        }

        function loadEntries() {
            return ajax({
                url: config.entriesUrl,
                method: "GET",
                data: buildFilterParams()
            }).fail(function (xhr) {
                if (xhr && xhr.status === 400 && xhr.responseJSON) {
                    toast("error", xhr.responseJSON.message || "Unable to load ledger entries.");
                } else {
                    toast("error", "Failed to load ledger entries.");
                }
            });
        }

        function loadSummary() {
            return ajax({
                url: config.summaryUrl,
                method: "GET",
                data: buildFilterParams()
            })
                .done(updateSummary)
                .fail(function (xhr) {
                    if (xhr && xhr.status === 400 && xhr.responseJSON) {
                        toast("error", xhr.responseJSON.message || "Unable to load ledger summary.");
                    } else {
                        toast("error", "Failed to load the ledger summary.");
                    }
                });
        }

        function applyFilters() {
            if (!validateFilter()) {
                return;
            }

            if (grid) {
                grid.refresh();
            }
            loadSummary();
        }

        $("#ledgerFilterForm").on("submit", function (event) {
            event.preventDefault();
            applyFilters();
        });

        $("#ledgerResetFilter").on("click", function () {
            $("#ledgerAccountFilter").val("");
            $("#ledgerFromDate").val("");
            $("#ledgerToDate").val("");
            applyFilters();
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

        grid = window.initGrid("GeneralLedgerGrid", {
            title: "General Ledger",
            countLabel: "Showing {count} ledger entries",
            searchPlaceholder: "Search ledger entries...",
            exportFileName: "general-ledger.csv",
            rowData: loadEntries,
            columnDefs: [
                {
                    field: "voucherDate",
                    headerName: "Date",
                    flex: 0.75,
                    minWidth: 115,
                    valueFormatter: function (params) {
                        return CommonGrid.date(params.value);
                    }
                },
                {
                    field: "voucherNumber",
                    headerName: "Voucher",
                    flex: 0.95,
                    minWidth: 140,
                    cellRenderer: function (params) {
                        return params.data
                            ? '<span class="ledger-voucher-number">' + escapeHtml(params.value) + "</span>"
                            : "";
                    }
                },
                {
                    field: "voucherTypeLabel",
                    headerName: "Type",
                    flex: 0.68,
                    minWidth: 100,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return '<span class="badge coa-type-badge ' + typeClass(params.data) + '">' +
                            escapeHtml(params.value) + "</span>";
                    }
                },
                {
                    field: "accountName",
                    headerName: "Account",
                    flex: 1.45,
                    minWidth: 210,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return '<span class="ledger-account-cell">' +
                            '<span class="ledger-account-line">' +
                                '<span class="coa-code">' + escapeHtml(params.data.accountCode || "") + "</span>" +
                                "<strong>" + escapeHtml(params.value || "Unknown account") + "</strong>" +
                            "</span>" +
                            "<small>" + escapeHtml(params.data.accountTypeLabel || "") + "</small>" +
                            "</span>";
                    }
                },
                {
                    field: "description",
                    headerName: "Description",
                    flex: 1.25,
                    minWidth: 180,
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
                    field: "reference",
                    headerName: "Reference",
                    flex: 0.9,
                    minWidth: 130,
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
                    field: "debitAmount",
                    headerName: "Debit",
                    flex: 0.78,
                    minWidth: 110,
                    cellClass: "sd-num-cell ledger-amount",
                    valueFormatter: function (params) {
                        return Number(params.value) > 0 ? formatAmount(params.value) : "-";
                    }
                },
                {
                    field: "creditAmount",
                    headerName: "Credit",
                    flex: 0.78,
                    minWidth: 110,
                    cellClass: "sd-num-cell ledger-amount",
                    valueFormatter: function (params) {
                        return Number(params.value) > 0 ? formatAmount(params.value) : "-";
                    }
                },
                {
                    field: "runningBalance",
                    headerName: "Balance",
                    flex: 0.82,
                    minWidth: 120,
                    cellClass: "sd-num-cell",
                    valueFormatter: function (params) {
                        return params.value === null || params.value === undefined
                            ? "-"
                            : formatAmount(params.value);
                    },
                    cellRenderer: function (params) {
                        if (!params.data || params.value === null || params.value === undefined) {
                            return '<span class="muted">-</span>';
                        }
                        return '<span class="ledger-running-balance">' + escapeHtml(formatAmount(params.value)) + "</span>";
                    }
                }
            ]
        });
    });
})(window.jQuery);
