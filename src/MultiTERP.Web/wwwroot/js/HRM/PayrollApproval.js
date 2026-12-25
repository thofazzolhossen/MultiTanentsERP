/* =========================================================
 * HRM Payroll Approval
 * Approve or reject reviewed payroll runs with remarks.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("PayrollApprovalGrid");
        if (!gridElement) { return; }

        const config = gridElement.dataset;
        const canUpdate = config.canUpdate === "true";
        const antiForgeryToken = App.token();
        const toast = App.toast;
        const ajax = App.ajax;
        const formSelector = "#payrollDecisionForm";
        const monthNames = ["January", "February", "March", "April", "May", "June",
            "July", "August", "September", "October", "November", "December"];
        const statusTones = {
            Draft: "muted",
            Processed: "info",
            Reviewed: "warning",
            Approved: "success",
            Rejected: "danger",
            Disbursed: "success"
        };

        let grid = null;
        let pendingDecision = null;
        let lookups = null;
        let lookupsPromise = null;

        function loadLookups() {
            if (lookups) { return Promise.resolve(lookups); }
            if (!lookupsPromise) {
                lookupsPromise = new Promise(function (resolve) {
                    ajax({ url: config.lookupsUrl, method: "GET" })
                        .done(function (data) { lookups = data || {}; resolve(lookups); })
                        .fail(function () {
                            lookupsPromise = null;
                            toast("error", "Failed to load payroll options.");
                            resolve(null);
                        });
                });
            }
            return lookupsPromise;
        }

        function optionItems(list) {
            return (list || []).map(function (x) { return { id: x.id, name: x.name + (x.code ? " (" + x.code + ")" : "") }; });
        }

        function yearItems() {
            return ((lookups && lookups.years) || []).map(function (y) { return { id: String(y), name: String(y) }; });
        }

        function monthItems() {
            return ((lookups && lookups.months) || []).map(function (m) {
                return { id: String(m), name: monthNames[m - 1] || String(m) };
            });
        }

        function monthLabel(month) {
            return monthNames[(Number(month) || 0) - 1] || String(month || "");
        }

        function fillFilterSelects() {
            if (!lookups) { return; }
            App.fillSelect($("#payrollApprovalFilterYear"), yearItems(), "All years");
            App.fillSelect($("#payrollApprovalFilterMonth"), monthItems(), "All months");
            App.fillSelect($("#payrollApprovalFilterBranch"), optionItems(lookups.branches), "All companies");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); }
        }

        function filterParams() {
            const params = {};
            const status = $("#payrollApprovalFilterStatus").val();
            const year = $("#payrollApprovalFilterYear").val();
            const month = $("#payrollApprovalFilterMonth").val();
            const branchId = $("#payrollApprovalFilterBranch").val();
            if (status) { params.status = status; }
            if (year) { params.payYear = year; }
            if (month) { params.payMonth = month; }
            if (branchId) { params.branchId = branchId; }
            return params;
        }

        function openDecisionModal(data, mode) {
            if (!data) { return; }
            pendingDecision = { row: data, mode: mode };
            const isApprove = mode === "approve";
            const period = monthLabel(data.payMonth) + " " + data.payYear;
            $("#payrollDecisionTitle").text(isApprove ? "Approve payroll run" : "Reject payroll run");
            $("#payrollDecisionConfirm").text(isApprove ? "Approve payroll" : "Reject payroll");
            $("#payrollDecisionConfirm").toggleClass("btn-danger", !isApprove);
            $("#payrollDecisionSummary").html(
                "<strong>" + App.escapeHtml(data.runNo || "run") + "</strong> - " + App.escapeHtml(data.title || "") +
                "<br />Pay period: " + App.escapeHtml(period) +
                " | Company: " + App.escapeHtml(data.branchName || "All companies") +
                "<br />Employees: " + App.escapeHtml(String(data.employeeCount || 0)) +
                " | Gross: " + App.escapeHtml(App.formatAmount(data.grossTotal)) +
                " | Deductions: " + App.escapeHtml(App.formatAmount(data.deductionTotal)) +
                " | Net: " + App.escapeHtml(App.formatAmount(data.netTotal)));
            $("#payrollDecisionRemarks").val("");
            App.clearFormErrors(formSelector);
            App.openModal($("#payrollDecisionModal"));
        }

        $("#payrollApprovalFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) { grid.refresh(); }
        });

        $("#payrollApprovalReset").on("click", function () {
            setSelectValue("#payrollApprovalFilterStatus", "");
            setSelectValue("#payrollApprovalFilterYear", "");
            setSelectValue("#payrollApprovalFilterMonth", "");
            setSelectValue("#payrollApprovalFilterBranch", "");
            if (grid) { grid.refresh(); }
        });

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            if (!pendingDecision) { return; }
            App.clearFormErrors(formSelector);
            const decision = pendingDecision;
            const url = decision.mode === "approve" ? config.approveUrl : config.rejectUrl;
            const $button = $("#payrollDecisionConfirm").prop("disabled", true);
            ajax({
                url: url + "?id=" + encodeURIComponent(decision.row.id),
                method: "POST",
                data: {
                    Remarks: $("#payrollDecisionRemarks").val(),
                    __RequestVerificationToken: antiForgeryToken
                }
            })
                .done(function (response) {
                    App.closeModal($("#payrollDecisionModal"));
                    pendingDecision = null;
                    toast("success", response.message || (decision.mode === "approve" ? "Payroll run approved." : "Payroll run rejected."));
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to approve payroll runs.");
                    } else {
                        toast("error", "Unable to process the payroll decision.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        grid = window.initGrid("PayrollApprovalGrid", {
            title: "Payroll Approval",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                    .fail(function () { toast("error", "Failed to load payroll runs."); });
            },
            columnDefs: [
                {
                    field: "runNo", headerName: "Run", flex: 1.3, minWidth: 170,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        return "<strong>" + App.escapeHtml(params.data.runNo) + "</strong>" +
                            '<div class="muted">' + App.escapeHtml(params.data.title || "") + "</div>";
                    }
                },
                {
                    headerName: "Pay period", flex: 0.85, minWidth: 110,
                    valueGetter: function (p) { return p.data ? monthLabel(p.data.payMonth) + " " + p.data.payYear : ""; }
                },
                { field: "payDate", headerName: "Pay date", flex: 0.75, minWidth: 100, valueFormatter: function (p) { return App.formatDate(p.value); } },
                { field: "branchName", headerName: "Company", flex: 0.85, minWidth: 115, valueFormatter: function (p) { return p.value || "All companies"; } },
                { field: "employeeCount", headerName: "Employees", flex: 0.55, minWidth: 80 },
                { field: "grossTotal", headerName: "Gross", flex: 0.75, minWidth: 100, valueFormatter: function (p) { return App.formatAmount(p.value); } },
                { field: "netTotal", headerName: "Net", flex: 0.75, minWidth: 100, valueFormatter: function (p) { return App.formatAmount(p.value); } },
                {
                    field: "status", headerName: "Status", flex: 0.95, minWidth: 115,
                    cellRenderer: function (p) {
                        if (!p.data) { return ""; }
                        const remarks = p.data.approvalRemarks
                            ? '<div class="muted">' + App.escapeHtml(p.data.approvalRemarks) + "</div>"
                            : (p.data.approvedAt ? '<div class="muted">' + App.escapeHtml(App.formatDate(p.data.approvedAt)) + "</div>" : "");
                        return App.toneBadge(p.data.status || "-", statusTones[p.data.status] || "muted") + remarks;
                    }
                },
                {
                    headerName: "Actions", flex: 0.7, minWidth: 95,
                    filter: false, sortable: false, resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        const data = params.data;
                        if (!canUpdate || data.status !== "Reviewed") {
                            return '<span class="muted">-</span>';
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";
                        const name = data.runNo || "payroll run";

                        const approve = document.createElement("button");
                        approve.type = "button";
                        approve.className = "icon-btn icon-btn-view";
                        approve.title = "Approve payroll run " + name;
                        approve.setAttribute("aria-label", approve.title);
                        approve.innerHTML = '<i class="fa-solid fa-check" aria-hidden="true"></i>';
                        approve.addEventListener("click", function () { openDecisionModal(data, "approve"); });
                        wrap.appendChild(approve);

                        const reject = document.createElement("button");
                        reject.type = "button";
                        reject.className = "icon-btn icon-btn-delete";
                        reject.title = "Reject payroll run " + name;
                        reject.setAttribute("aria-label", reject.title);
                        reject.innerHTML = '<i class="fa-solid fa-xmark" aria-hidden="true"></i>';
                        reject.addEventListener("click", function () { openDecisionModal(data, "reject"); });
                        wrap.appendChild(reject);

                        return wrap;
                    }
                }
            ]
        });

        loadLookups().then(function () { fillFilterSelects(); });
    });
})(window.jQuery);
