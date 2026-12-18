/* =========================================================
 * Accounts - Financial Statements
 * Read-only income statement and balance sheet built from
 * posted voucher lines.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("FinancialStatements.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("FinancialStatementsPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const escapeHtml = CommonGrid.escapeHtml;
        let incomeGrid = null;
        let balanceGrid = null;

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

        function dateOnly(value) {
            if (!value) {
                return "";
            }
            const text = String(value);
            const match = text.match(/^(\d{4}-\d{2}-\d{2})/);
            return match ? match[1] : text;
        }

        function formatPeriodLabel(fromDate, toDate) {
            const from = dateOnly(fromDate);
            const to = dateOnly(toDate);

            if (from && to) {
                return from + " to " + to;
            }
            if (from) {
                return "From " + from;
            }
            if (to) {
                return "Through " + to;
            }
            return "All posted vouchers";
        }

        function formatAsOfLabel(toDate) {
            const to = dateOnly(toDate);
            return to ? "As of " + to : "All posted vouchers";
        }

        function buildFilterParams() {
            const params = {};
            const fromDate = $("#fsFromDate").val();
            const toDate = $("#fsToDate").val();

            if (fromDate) {
                params.fromDate = fromDate;
            }
            if (toDate) {
                params.toDate = toDate;
            }

            return params;
        }

        function validateFilter() {
            const fromDate = $("#fsFromDate").val();
            const toDate = $("#fsToDate").val();

            if (fromDate && toDate && fromDate > toDate) {
                toast("error", "From date cannot be after to date.");
                return false;
            }

            return true;
        }

        function showRequestError(xhr, fallbackMessage) {
            if (xhr && xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                toast("error", xhr.responseJSON.message);
                return;
            }
            toast("error", fallbackMessage);
        }

        function updateSummary(summary) {
            if (!summary) {
                return;
            }

            const postedVoucherCount = Number(summary.postedVoucherCount) || 0;
            const hasActivity = postedVoucherCount > 0;
            const netIncome = Number(summary.netIncome) || 0;

            $("#fsHeroTitle").text(
                hasActivity
                    ? "Income statement and balance sheet from your ledger"
                    : "Financial statements from posted vouchers"
            );
            $("#fsHeroInsight").text(summary.insight || "");
            $("#fsTotalRevenue").text(formatAmount(summary.totalRevenue));
            $("#fsTotalExpenses").text(formatAmount(summary.totalExpenses));
            $("#fsRevenueAccountCount").text(Number(summary.revenueAccountCount) || 0);
            $("#fsExpenseAccountCount").text(Number(summary.expenseAccountCount) || 0);
            $("#fsNetIncomeLabel").text(summary.netIncomeLabel || (summary.isProfit ? "Net profit" : "Net loss"));
            $("#fsNetIncome").text(formatAmount(netIncome));
            $("#fsNetIncomeHint").text(
                summary.isProfit ? "Revenue less expenses" : "Expenses exceed revenue"
            );
            $("#fsAssetChipTotal").text(formatAmount(summary.totalAssets));
            $("#fsLiabilitiesEquityChipTotal").text(formatAmount(summary.totalLiabilitiesAndEquity));
            $("#fsPeriodLabel").text(formatPeriodLabel(summary.fromDate, summary.toDate));
            $("#fsAsOfLabel").text(formatAsOfLabel(summary.toDate));
            $("#fsPostedVoucherCount").text(postedVoucherCount);
            $("#fsBalanceStatusLabel").text(
                !hasActivity
                    ? "No posted activity"
                    : summary.isBalanced ? "Balanced" : "Out of balance"
            );

            const $chip = $("#fsBalanceSheetChip");
            $chip.removeClass("is-success is-warning is-info is-muted");

            if (!hasActivity) {
                $chip.addClass("is-muted");
                $("#fsBalanceSheetChipText").text("No posted activity");
            } else if (summary.isBalanced) {
                $chip.addClass("is-success");
                $("#fsBalanceSheetChipText").text("Balance sheet balanced");
            } else {
                $chip.addClass("is-warning");
                $("#fsBalanceSheetChipText").text("Out of balance");
            }
        }

        function loadSummary() {
            return ajax({
                url: config.summaryUrl,
                method: "GET",
                data: buildFilterParams()
            })
                .done(updateSummary)
                .fail(function (xhr) {
                    showRequestError(xhr, "Failed to load the financial statements summary.");
                });
        }

        /* -----------------------------------------------------
         * Statement rows
         * --------------------------------------------------- */
        function sectionClass(key) {
            switch (key) {
                case "revenue": return "fs-section-revenue";
                case "expense": return "fs-section-expense";
                case "asset": return "fs-section-asset";
                case "liability": return "fs-section-liability";
                case "equity": return "fs-section-equity";
                case "result": return "fs-section-result";
                default: return "badge-muted";
            }
        }

        function appendSectionRows(rows, lines, sectionKey, sectionTitle) {
            (lines || []).forEach(function (line) {
                rows.push({
                    accountCode: line.accountCode || "",
                    accountName: line.accountName || "Unknown account",
                    sectionKey: sectionKey,
                    sectionTitle: sectionTitle,
                    amount: Number(line.amount) || 0,
                    isTotal: false,
                    isResult: false,
                    note: ""
                });
            });
        }

        function totalRow(sectionKey, sectionTitle, name, amount, isResult) {
            return {
                accountCode: "",
                accountName: name,
                sectionKey: sectionKey,
                sectionTitle: sectionTitle,
                amount: Number(amount) || 0,
                isTotal: true,
                isResult: Boolean(isResult),
                note: ""
            };
        }

        function buildIncomeRows(report) {
            const rows = [];
            appendSectionRows(rows, report.revenueLines, "revenue", "Revenue");
            rows.push(totalRow("revenue", "Revenue", "Total revenue", report.totalRevenue));
            appendSectionRows(rows, report.expenseLines, "expense", "Expenses");
            rows.push(totalRow("expense", "Expenses", "Total expenses", report.totalExpenses));
            rows.push(totalRow(
                "result",
                "Result",
                report.netIncomeLabel || "Net result",
                report.netIncome,
                true));
            return rows;
        }

        function buildBalanceRows(report) {
            const rows = [];
            appendSectionRows(rows, report.assetLines, "asset", "Assets");
            rows.push(totalRow("asset", "Assets", "Total assets", report.totalAssets));
            appendSectionRows(rows, report.liabilityLines, "liability", "Liabilities");
            rows.push(totalRow("liability", "Liabilities", "Total liabilities", report.totalLiabilities));
            appendSectionRows(rows, report.equityLines, "equity", "Equity");

            rows.push({
                accountCode: "",
                accountName: "Current earnings",
                sectionKey: "equity",
                sectionTitle: "Equity",
                amount: Number(report.currentEarnings) || 0,
                isTotal: false,
                isResult: false,
                note: "Revenue less expenses to date"
            });

            rows.push(totalRow("equity", "Equity", "Total equity", report.totalEquity));
            rows.push(totalRow(
                "result",
                "Total",
                "Total liabilities and equity",
                report.totalLiabilitiesAndEquity,
                true));

            if (Number(report.difference) !== 0) {
                rows.push(totalRow("result", "Check", "Out of balance", report.difference, true));
            }

            return rows;
        }

        function loadIncomeRows() {
            return ajax({
                url: config.incomeStatementUrl,
                method: "GET",
                data: buildFilterParams()
            }).then(
                function (report) {
                    return buildIncomeRows(report || {});
                },
                function (xhr) {
                    showRequestError(xhr, "Failed to load the income statement.");
                    return [];
                });
        }

        function loadBalanceRows() {
            return ajax({
                url: config.balanceSheetUrl,
                method: "GET",
                data: buildFilterParams()
            }).then(
                function (report) {
                    return buildBalanceRows(report || {});
                },
                function (xhr) {
                    showRequestError(xhr, "Failed to load the balance sheet.");
                    return [];
                });
        }

        function applyFilters() {
            if (!validateFilter()) {
                return;
            }

            if (incomeGrid) {
                incomeGrid.refresh();
            }
            if (balanceGrid) {
                balanceGrid.refresh();
            }
            loadSummary();
        }

        $("#financialStatementsFilterForm").on("submit", function (event) {
            event.preventDefault();
            applyFilters();
        });

        $("#fsResetFilter").on("click", function () {
            $("#fsFromDate").val("");
            $("#fsToDate").val("");
            applyFilters();
        });

        /* -----------------------------------------------------
         * Grids
         * --------------------------------------------------- */
        function buildStatementColumns() {
            return [
                {
                    field: "accountName",
                    headerName: "Account",
                    flex: 1.7,
                    minWidth: 220,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const row = params.data;
                        const name = escapeHtml(row.accountName || "");

                        if (row.isTotal || row.isResult) {
                            return '<span class="fs-total-cell' +
                                (row.isResult ? " is-result" : "") +
                                '"><strong>' + name + "</strong></span>";
                        }

                        const code = row.accountCode
                            ? '<span class="coa-code">' + escapeHtml(row.accountCode) + "</span>"
                            : "";
                        const note = row.note
                            ? '<span class="fs-account-note">' + escapeHtml(row.note) + "</span>"
                            : "";

                        return '<span class="fs-account-cell">' + code +
                            '<span class="fs-account-text">' +
                                '<span class="fs-account-name">' + name + "</span>" + note +
                            "</span></span>";
                    }
                },
                {
                    field: "sectionTitle",
                    headerName: "Section",
                    flex: 0.65,
                    minWidth: 105,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return '<span class="badge fs-section-badge ' +
                            sectionClass(params.data.sectionKey) + '">' +
                            escapeHtml(params.value || "") + "</span>";
                    }
                },
                {
                    field: "amount",
                    headerName: "Amount",
                    flex: 0.85,
                    minWidth: 130,
                    cellClass: "sd-num-cell fs-amount",
                    valueFormatter: function (params) {
                        return formatAmount(params.value);
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const text = escapeHtml(formatAmount(params.value));

                        if (params.data.isResult) {
                            return '<span class="ledger-running-balance fs-result-amount">' + text + "</span>";
                        }
                        if (params.data.isTotal) {
                            return '<strong class="fs-total-amount">' + text + "</strong>";
                        }
                        return text;
                    }
                }
            ];
        }

        incomeGrid = window.initGrid("IncomeStatementGrid", {
            title: "Income Statement",
            countLabel: "Showing {count} lines",
            searchPlaceholder: "Search income statement...",
            exportFileName: "income-statement.csv",
            pageSize: 20,
            rowData: loadIncomeRows,
            columnDefs: buildStatementColumns()
        });

        balanceGrid = window.initGrid("BalanceSheetGrid", {
            title: "Balance Sheet",
            countLabel: "Showing {count} lines",
            searchPlaceholder: "Search balance sheet...",
            exportFileName: "balance-sheet.csv",
            pageSize: 20,
            rowData: loadBalanceRows,
            columnDefs: buildStatementColumns()
        });
    });
})(window.jQuery);
