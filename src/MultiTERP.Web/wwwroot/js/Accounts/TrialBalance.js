/* =========================================================
 * Accounts - Trial Balance
 * Read-only debit/credit balance report built from posted
 * voucher lines.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("TrialBalance.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("TrialBalancePage");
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
            const asOfDate = $("#trialBalanceAsOf").val();

            if (asOfDate) {
                params.asOfDate = asOfDate;
            }

            return params;
        }

        function updateSummary(summary) {
            if (!summary) {
                return;
            }

            const accountCount = Number(summary.accountCount) || 0;
            const voucherCount = Number(summary.voucherCount) || 0;
            const hasAccountActivity = accountCount > 0;

            $("#trialBalanceHeroTitle").text(
                hasAccountActivity
                    ? "Debit and credit balances across your ledger"
                    : "Trial balance from posted vouchers"
            );
            $("#trialBalanceHeroInsight").text(summary.insight || "");
            $("#trialBalanceTotalDebitBalances").text(formatAmount(summary.totalDebitBalance));
            $("#trialBalanceTotalCreditBalances").text(formatAmount(summary.totalCreditBalance));
            $("#trialBalanceDifference").text(formatAmount(summary.difference));
            $("#trialBalanceDifferenceHint").text(
                summary.isBalanced ? "Debits equal credits" : "Out of balance"
            );

            $("#trialBalanceAccountCount").text(accountCount);
            $("#trialBalanceVoucherCount").text(voucherCount);
            $("#trialBalanceChipAccountCount").text(accountCount);
            $("#trialBalanceChipVoucherCount").text(voucherCount);

            $("#trialBalanceTotalDebit").text(formatAmount(summary.totalDebit));
            $("#trialBalanceTotalCredit").text(formatAmount(summary.totalCredit));
            $("#trialBalancePeriodLabel").text(
                summary.asOfDate
                    ? "As of " + String(summary.asOfDate).slice(0, 10)
                    : "All posted vouchers"
            );
            $("#trialBalanceStatusLabel").text(
                hasAccountActivity
                    ? summary.isBalanced ? "Balanced" : "Out of balance"
                    : "No posted activity"
            );

            const $chip = $("#trialBalanceBalanceChip");
            $chip.removeClass("is-success is-warning is-info is-muted");

            if (!hasAccountActivity) {
                $chip.addClass("is-muted");
                $("#trialBalanceBalanceChipText").text("No posted activity");
            } else if (summary.isBalanced) {
                $chip.addClass("is-success");
                $("#trialBalanceBalanceChipText").text("Trial balance balanced");
            } else {
                $chip.addClass("is-warning");
                $("#trialBalanceBalanceChipText").text("Out of balance");
            }
        }

        function loadRows() {
            return ajax({
                url: config.rowsUrl,
                method: "GET",
                data: buildFilterParams()
            }).fail(function () {
                toast("error", "Failed to load the trial balance.");
            });
        }

        function loadSummary() {
            return ajax({
                url: config.summaryUrl,
                method: "GET",
                data: buildFilterParams()
            })
                .done(updateSummary)
                .fail(function () {
                    toast("error", "Failed to load the trial balance summary.");
                });
        }

        function applyFilters() {
            if (grid) {
                grid.refresh();
            }
            loadSummary();
        }

        $("#trialBalanceFilterForm").on("submit", function (event) {
            event.preventDefault();
            applyFilters();
        });

        $("#trialBalanceResetFilter").on("click", function () {
            $("#trialBalanceAsOf").val("");
            applyFilters();
        });

        /* -----------------------------------------------------
         * Grid
         * --------------------------------------------------- */
        function typeClass(row) {
            switch (Number(row.accountType)) {
                case 1: return "coa-type-asset";
                case 2: return "coa-type-liability";
                case 3: return "coa-type-equity";
                case 4: return "coa-type-revenue";
                case 5: return "coa-type-expense";
                default: return "badge-muted";
            }
        }

        function amountCell(value) {
            if (Number(value) === 0) {
                return '<span class="muted">-</span>';
            }
            return escapeHtml(formatAmount(value));
        }

        grid = window.initGrid("TrialBalanceGrid", {
            title: "Trial Balance",
            countLabel: "Showing {count} accounts",
            searchPlaceholder: "Search accounts...",
            exportFileName: "trial-balance.csv",
            rowData: loadRows,
            columnDefs: [
                {
                    field: "accountCode",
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
                    field: "accountName",
                    headerName: "Account",
                    flex: 1.45,
                    minWidth: 200,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return '<span class="coa-name-cell">' +
                            "<strong>" + escapeHtml(params.value || "Unknown account") + "</strong>" +
                            "<small>Normal balance: " + escapeHtml(params.data.normalBalance || "-") + "</small>" +
                            "</span>";
                    }
                },
                {
                    field: "accountTypeLabel",
                    headerName: "Type",
                    flex: 0.72,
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
                    field: "totalDebit",
                    headerName: "Total Debit",
                    flex: 0.85,
                    minWidth: 125,
                    cellClass: "sd-num-cell ledger-amount",
                    valueFormatter: function (params) {
                        return Number(params.value) > 0 ? formatAmount(params.value) : "-";
                    }
                },
                {
                    field: "totalCredit",
                    headerName: "Total Credit",
                    flex: 0.85,
                    minWidth: 125,
                    cellClass: "sd-num-cell ledger-amount",
                    valueFormatter: function (params) {
                        return Number(params.value) > 0 ? formatAmount(params.value) : "-";
                    }
                },
                {
                    field: "debitBalance",
                    headerName: "Debit Balance",
                    flex: 0.88,
                    minWidth: 130,
                    cellClass: "sd-num-cell",
                    valueFormatter: function (params) {
                        return Number(params.value) > 0 ? formatAmount(params.value) : "-";
                    },
                    cellRenderer: function (params) {
                        if (!params.data || Number(params.value) <= 0) {
                            return '<span class="muted">-</span>';
                        }
                        return '<span class="ledger-running-balance">' + escapeHtml(formatAmount(params.value)) + "</span>";
                    }
                },
                {
                    field: "creditBalance",
                    headerName: "Credit Balance",
                    flex: 0.88,
                    minWidth: 130,
                    cellClass: "sd-num-cell",
                    valueFormatter: function (params) {
                        return Number(params.value) > 0 ? formatAmount(params.value) : "-";
                    },
                    cellRenderer: function (params) {
                        if (!params.data || Number(params.value) <= 0) {
                            return '<span class="muted">-</span>';
                        }
                        return '<span class="ledger-running-balance">' + escapeHtml(formatAmount(params.value)) + "</span>";
                    }
                }
            ]
        });
    });
})(window.jQuery);
