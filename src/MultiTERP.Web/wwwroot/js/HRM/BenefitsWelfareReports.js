/* =========================================================
 * HRM Employee Benefits & Welfare - Reports (pages 9.1 to 9.8)
 * Shared read-only report page controller with per-report
 * column definitions and App.report download registration.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const MONTHS = ["January", "February", "March", "April", "May", "June",
            "July", "August", "September", "October", "November", "December"];
        const toast = App.toast;
        const ajax = App.ajax;

        function optionItems(list) {
            return (list || []).map(function (x) {
                return { id: x.id, name: x.name + (x.code ? " (" + x.code + ")" : "") };
            });
        }

        function employeeItems(lookups) {
            return ((lookups && lookups.employees) || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
        }

        function yearItems(lookups) {
            return ((lookups && lookups.years) || []).map(function (y) {
                return { id: String(y), name: String(y) };
            });
        }

        function monthItems(lookups) {
            return ((lookups && lookups.months) || []).map(function (m) {
                return { id: String(m), name: MONTHS[m - 1] || String(m) };
            });
        }

        function monthLabel(month) {
            return MONTHS[(Number(month) || 0) - 1] || String(month || "");
        }

        function employeeColumn() {
            return {
                field: "employeeName", headerName: "Employee", flex: 1.4, minWidth: 185,
                cellRenderer: function (p) {
                    if (!p.data) { return ""; }
                    const meta = [p.data.employeeNo, p.data.departmentName, p.data.branchName]
                        .filter(Boolean).join(" - ");
                    return "<strong>" + App.escapeHtml(p.data.employeeName || "") + "</strong>" +
                        (meta ? '<div class="muted">' + App.escapeHtml(meta) + "</div>" : "");
                }
            };
        }

        function moneyColumn(field, headerName, flex) {
            return {
                field: field, headerName: headerName, flex: flex || 0.85, minWidth: 110,
                valueFormatter: function (p) { return App.formatAmount(p.value); }
            };
        }

        function qtyColumn(field, headerName, flex, suffix) {
            return {
                field: field, headerName: headerName, flex: flex || 0.7, minWidth: 95,
                valueFormatter: function (p) {
                    const value = App.formatQty(p.value);
                    return suffix ? value + suffix : value;
                }
            };
        }

        function dateColumn(field, headerName, flex) {
            return {
                field: field, headerName: headerName, flex: flex || 0.85, minWidth: 110,
                valueFormatter: function (p) { return p.value ? App.formatDate(p.value) : "-"; }
            };
        }

        function textColumn(field, headerName, flex) {
            return { field: field, headerName: headerName, flex: flex || 1, minWidth: 120 };
        }

        function statusColumn(field, headerName, tones, flex) {
            return {
                field: field, headerName: headerName, flex: flex || 0.8, minWidth: 100,
                cellRenderer: function (p) {
                    if (!p.data) { return ""; }
                    return App.labelBadge(p.data[field], tones || {}, "muted");
                }
            };
        }

        const REPORTS = {
            "HRM.EmployeeBenefitSummary": {
                title: "Employee Benefit Summary",
                gridId: "EmployeeBenefitSummaryGrid",
                filters: [
                    ["branchId", "#benefitSummaryFilterBranch"],
                    ["benefitType", "#benefitSummaryFilterType"],
                    ["status", "#benefitSummaryFilterStatus"],
                    ["search", "#benefitSummaryFilterSearch"]
                ],
                fill: function (lookups) {
                    App.fillSelect($("#benefitSummaryFilterBranch"), optionItems(lookups.branches), "All companies");
                },
                columns: function () {
                    return [
                        employeeColumn(),
                        {
                            field: "benefitTypes", headerName: "Benefits", flex: 1.3, minWidth: 170,
                            cellRenderer: function (p) {
                                if (!p.data) { return ""; }
                                return App.escapeHtml(p.data.benefitTypes || "-") +
                                    '<div class="muted">' + App.escapeHtml(String(p.data.benefitCount || 0)) +
                                    " total / " + App.escapeHtml(String(p.data.activeBenefitCount || 0)) + " active</div>";
                            }
                        },
                        qtyColumn("benefitCount", "Total benefits", 0.7),
                        qtyColumn("activeBenefitCount", "Active", 0.65),
                        moneyColumn("employerContribution", "Employer contribution", 0.95),
                        moneyColumn("employeeContribution", "Employee contribution", 0.95),
                        moneyColumn("coverageAmount", "Coverage", 0.9)
                    ];
                }
            },

            "HRM.BonusReport": {
                title: "Bonus Report",
                gridId: "BonusReportGrid",
                filters: [
                    ["bonusYear", "#bonusReportFilterYear"],
                    ["branchId", "#bonusReportFilterBranch"],
                    ["employeeId", "#bonusReportFilterEmployee"],
                    ["status", "#bonusReportFilterStatus"]
                ],
                fill: function (lookups) {
                    App.fillSelect($("#bonusReportFilterYear"), yearItems(lookups), "All years");
                    App.fillSelect($("#bonusReportFilterBranch"), optionItems(lookups.branches), "All companies");
                    App.fillSelect($("#bonusReportFilterEmployee"), employeeItems(lookups), "All employees");
                },
                columns: function () {
                    return [
                        employeeColumn(),
                        {
                            field: "festivalName", headerName: "Festival", flex: 1.1, minWidth: 150,
                            cellRenderer: function (p) {
                                if (!p.data) { return ""; }
                                return "<strong>" + App.escapeHtml(p.data.festivalName || "") + "</strong>" +
                                    '<div class="muted">' + App.escapeHtml(p.data.bonusSetupName || "") + "</div>";
                            }
                        },
                        qtyColumn("bonusYear", "Bonus year", 0.65),
                        moneyColumn("basicSalary", "Basic salary"),
                        moneyColumn("bonusAmount", "Bonus amount"),
                        statusColumn("status", "Status", { Pending: "warning", Approved: "info", Paid: "success", Rejected: "danger" }),
                        dateColumn("paymentDate", "Payment date")
                    ];
                }
            },

            "HRM.ProvidentFundReport": {
                title: "Provident Fund Report",
                gridId: "ProvidentFundReportGrid",
                filters: [
                    ["payYear", "#providentFundReportFilterYear"],
                    ["payMonth", "#providentFundReportFilterMonth"],
                    ["branchId", "#providentFundReportFilterBranch"],
                    ["employeeId", "#providentFundReportFilterEmployee"],
                    ["status", "#providentFundReportFilterStatus"]
                ],
                fill: function (lookups) {
                    App.fillSelect($("#providentFundReportFilterYear"), yearItems(lookups), "All years");
                    App.fillSelect($("#providentFundReportFilterMonth"), monthItems(lookups), "All months");
                    App.fillSelect($("#providentFundReportFilterBranch"), optionItems(lookups.branches), "All companies");
                    App.fillSelect($("#providentFundReportFilterEmployee"), employeeItems(lookups), "All employees");
                },
                columns: function () {
                    return [
                        employeeColumn(),
                        textColumn("providentFundSetupName", "PF setup", 1.2),
                        {
                            headerName: "Pay period", flex: 0.85, minWidth: 110,
                            valueGetter: function (p) {
                                return p.data ? monthLabel(p.data.payMonth) + " " + p.data.payYear : "";
                            }
                        },
                        moneyColumn("basicSalary", "Basic salary"),
                        moneyColumn("employeeContribution", "Employee contribution"),
                        moneyColumn("employerContribution", "Employer contribution"),
                        moneyColumn("interestAmount", "Interest", 0.8),
                        moneyColumn("totalContribution", "Total"),
                        statusColumn("status", "Status", { Draft: "muted", Posted: "success" })
                    ];
                }
            },

            "HRM.GratuityReport": {
                title: "Gratuity Report",
                gridId: "GratuityReportGrid",
                filters: [
                    ["branchId", "#gratuityReportFilterBranch"],
                    ["employeeId", "#gratuityReportFilterEmployee"],
                    ["status", "#gratuityReportFilterStatus"]
                ],
                fill: function (lookups) {
                    App.fillSelect($("#gratuityReportFilterBranch"), optionItems(lookups.branches), "All companies");
                    App.fillSelect($("#gratuityReportFilterEmployee"), employeeItems(lookups), "All employees");
                },
                columns: function () {
                    return [
                        employeeColumn(),
                        dateColumn("settlementDate", "Settlement date"),
                        moneyColumn("calculationAmount", "Calculated gratuity"),
                        moneyColumn("settledAmount", "Settled amount"),
                        textColumn("paymentMethod", "Payment method", 0.95),
                        textColumn("referenceNo", "Reference", 1.1),
                        statusColumn("status", "Status", { Pending: "warning", Settled: "success", Cancelled: "muted" })
                    ];
                }
            },

            "HRM.EmployeeLoanReport": {
                title: "Employee Loan Report",
                gridId: "EmployeeLoanReportGrid",
                filters: [
                    ["branchId", "#employeeLoanReportFilterBranch"],
                    ["loanType", "#employeeLoanReportFilterType"],
                    ["status", "#employeeLoanReportFilterStatus"]
                ],
                fill: function (lookups) {
                    App.fillSelect($("#employeeLoanReportFilterBranch"), optionItems(lookups.branches), "All companies");
                },
                columns: function () {
                    return [
                        textColumn("loanNo", "Loan No", 0.95),
                        employeeColumn(),
                        textColumn("loanType", "Loan type", 0.85),
                        moneyColumn("loanAmount", "Loan amount"),
                        qtyColumn("installmentCount", "Installments", 0.65),
                        moneyColumn("monthlyInstallment", "Monthly installment"),
                        qtyColumn("interestRatePercent", "Interest", 0.65, "%"),
                        dateColumn("applicationDate", "Application date"),
                        moneyColumn("totalRecovered", "Recovered"),
                        moneyColumn("outstandingAmount", "Outstanding"),
                        statusColumn("status", "Status", { Pending: "warning", Approved: "info", Rejected: "danger", Disbursed: "success", Closed: "muted" })
                    ];
                }
            },

            "HRM.InsuranceReport": {
                title: "Insurance Report",
                gridId: "InsuranceReportGrid",
                filters: [
                    ["branchId", "#insuranceReportFilterBranch"],
                    ["policyId", "#insuranceReportFilterPolicy"],
                    ["status", "#insuranceReportFilterStatus"],
                    ["search", "#insuranceReportFilterSearch"]
                ],
                fill: function (lookups) {
                    App.fillSelect($("#insuranceReportFilterBranch"), optionItems(lookups.branches), "All companies");
                    App.fillSelect($("#insuranceReportFilterPolicy"), optionItems(lookups.insurancePolicies), "All policies");
                },
                columns: function () {
                    return [
                        textColumn("enrollmentNo", "Enrollment", 1.05),
                        employeeColumn(),
                        {
                            field: "policyName", headerName: "Policy", flex: 1.15, minWidth: 155,
                            cellRenderer: function (p) {
                                if (!p.data) { return ""; }
                                return "<strong>" + App.escapeHtml(p.data.policyName || "-") + "</strong>" +
                                    '<div class="muted">' + App.escapeHtml([p.data.policyType, p.data.providerName].filter(Boolean).join(" - ")) + "</div>";
                            }
                        },
                        dateColumn("enrollmentDate", "Enrollment date"),
                        dateColumn("effectiveFrom", "Effective from"),
                        dateColumn("effectiveTo", "Effective to"),
                        moneyColumn("coverageAmount", "Coverage"),
                        moneyColumn("employeeContribution", "Employee share"),
                        moneyColumn("employerContribution", "Employer share"),
                        statusColumn("status", "Status", { Pending: "warning", Active: "success", Cancelled: "muted" }),
                        qtyColumn("claimCount", "Claims", 0.55),
                        moneyColumn("claimAmount", "Claim amount"),
                        moneyColumn("approvedAmount", "Approved amount"),
                        moneyColumn("settledAmount", "Settled amount")
                    ];
                }
            },

            "HRM.MedicalClaimReport": {
                title: "Medical Claim Report",
                gridId: "MedicalClaimReportGrid",
                filters: [
                    ["claimYear", "#medicalClaimReportFilterYear"],
                    ["branchId", "#medicalClaimReportFilterBranch"],
                    ["employeeId", "#medicalClaimReportFilterEmployee"],
                    ["benefitId", "#medicalClaimReportFilterBenefit"],
                    ["status", "#medicalClaimReportFilterStatus"]
                ],
                fill: function (lookups) {
                    App.fillSelect($("#medicalClaimReportFilterYear"), yearItems(lookups), "All years");
                    App.fillSelect($("#medicalClaimReportFilterBranch"), optionItems(lookups.branches), "All companies");
                    App.fillSelect($("#medicalClaimReportFilterEmployee"), employeeItems(lookups), "All employees");
                    App.fillSelect($("#medicalClaimReportFilterBenefit"), optionItems(lookups.medicalBenefits), "All benefit plans");
                },
                columns: function () {
                    return [
                        textColumn("claimNo", "Claim", 1.05),
                        employeeColumn(),
                        {
                            field: "benefitName", headerName: "Benefit", flex: 1.05, minWidth: 140,
                            cellRenderer: function (p) {
                                if (!p.data) { return ""; }
                                return App.escapeHtml(p.data.benefitName || "-") +
                                    '<div class="muted">' + App.escapeHtml(p.data.claimType || "") + "</div>";
                            }
                        },
                        dateColumn("claimDate", "Claim date"),
                        dateColumn("treatmentDate", "Treatment date"),
                        textColumn("providerName", "Provider", 1.05),
                        textColumn("patientName", "Patient", 1),
                        moneyColumn("claimAmount", "Claim amount"),
                        moneyColumn("approvedAmount", "Approved amount"),
                        statusColumn("status", "Status", { Pending: "warning", Approved: "info", Rejected: "danger", Paid: "success" }),
                        textColumn("paymentReference", "Payment reference", 1.05)
                    ];
                }
            },

            "HRM.WelfareExpenseReport": {
                title: "Welfare Expense Report",
                gridId: "WelfareExpenseReportGrid",
                filters: [
                    ["year", "#welfareExpenseReportFilterYear"],
                    ["branchId", "#welfareExpenseReportFilterBranch"],
                    ["employeeId", "#welfareExpenseReportFilterEmployee"],
                    ["fundId", "#welfareExpenseReportFilterFund"],
                    ["status", "#welfareExpenseReportFilterStatus"]
                ],
                fill: function (lookups) {
                    App.fillSelect($("#welfareExpenseReportFilterYear"), yearItems(lookups), "All years");
                    App.fillSelect($("#welfareExpenseReportFilterBranch"), optionItems(lookups.branches), "All companies");
                    App.fillSelect($("#welfareExpenseReportFilterEmployee"), employeeItems(lookups), "All employees");
                    App.fillSelect($("#welfareExpenseReportFilterFund"), optionItems(lookups.welfareFunds), "All welfare funds");
                },
                columns: function () {
                    return [
                        textColumn("requestNo", "Request", 1.05),
                        employeeColumn(),
                        {
                            field: "fundName", headerName: "Welfare fund", flex: 1.1, minWidth: 145,
                            cellRenderer: function (p) {
                                if (!p.data) { return ""; }
                                return App.escapeHtml(p.data.fundName || "-") +
                                    '<div class="muted">' + App.escapeHtml(p.data.assistanceType || "") + "</div>";
                            }
                        },
                        dateColumn("requestDate", "Request date"),
                        moneyColumn("requestedAmount", "Requested"),
                        moneyColumn("approvedAmount", "Approved"),
                        statusColumn("status", "Status", { Pending: "warning", Approved: "info", Rejected: "danger", Disbursed: "success" }),
                        dateColumn("disbursedAt", "Disbursed date"),
                        textColumn("paymentMethod", "Payment method", 0.95),
                        textColumn("paymentReference", "Payment reference", 1.05)
                    ];
                }
            }
        };

        const rootElement = document.querySelector("[data-bw-report]");
        if (!rootElement) { return; }

        const reportKey = rootElement.dataset.bwReport;
        const cfg = REPORTS[reportKey];
        if (!cfg) { return; }

        const gridElement = document.getElementById(cfg.gridId);
        if (!gridElement) { return; }

        const gridConfig = gridElement.dataset;
        let lookups = null;
        let lookupsPromise = null;
        let grid = null;
        let appliedFilters = null;

        function loadLookups() {
            if (lookups) { return Promise.resolve(lookups); }
            if (!lookupsPromise) {
                lookupsPromise = new Promise(function (resolve) {
                    ajax({ url: gridConfig.lookupsUrl, method: "GET" })
                        .done(function (data) { lookups = data || {}; resolve(lookups); })
                        .fail(function () {
                            lookupsPromise = null;
                            toast("error", "Failed to load report options.");
                            resolve(null);
                        });
                });
            }
            return lookupsPromise;
        }

        function currentFilters() {
            const params = {};
            cfg.filters.forEach(function (pair) {
                const value = ($(pair[1]).val() || "").toString().trim();
                if (value) { params[pair[0]] = value; }
            });
            return params;
        }

        function filterForm() {
            return $(cfg.filters[0][1]).closest("form");
        }

        filterForm().on("submit", function (event) {
            event.preventDefault();
            if (grid) { grid.refresh(); }
        });

        const resetButton = filterForm().find("button[type=button]");
        resetButton.on("click", function () {
            filterForm().find("select").each(function () {
                $(this).val("");
                if (typeof window.syncSelect2 === "function") {
                    window.syncSelect2("#" + this.id);
                }
            });
            filterForm().find("input").val("");
            if (grid) { grid.refresh(); }
        });

        if (window.App && App.report) {
            App.report.register({
                key: reportKey,
                title: cfg.title,
                filters: function () { return appliedFilters || currentFilters(); }
            });
        }

        grid = window.initGrid(cfg.gridId, {
            title: cfg.title,
            showExport: false,
            rowData: function () {
                appliedFilters = currentFilters();
                return ajax({ url: gridConfig.listUrl, method: "GET", data: appliedFilters })
                    .fail(function () { toast("error", "Failed to load " + cfg.title.toLowerCase() + "."); });
            },
            columnDefs: cfg.columns()
        });

        loadLookups().then(function (loaded) {
            if (loaded) {
                cfg.fill(loaded);
                if (typeof window.syncSelect2 === "function") {
                    filterForm().find("select").each(function () {
                        window.syncSelect2("#" + this.id);
                    });
                }
            }
            if (grid) { grid.refresh(); }
        });
    });
})(window.jQuery);
