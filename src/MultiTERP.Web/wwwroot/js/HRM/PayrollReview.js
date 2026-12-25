/* =========================================================
 * HRM Payroll Review & Verification
 * Review processed payroll runs, inspect lines and verify
 * the run for approval.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("PayrollReviewGrid");
        if (!gridElement) { return; }

        const config = gridElement.dataset;
        const canUpdate = config.canUpdate === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const ajax = App.ajax;
        const formSelector = "#payrollVerifyForm";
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
        let pendingVerify = null;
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
            App.fillSelect($("#payrollReviewFilterYear"), yearItems(), "All years");
            App.fillSelect($("#payrollReviewFilterMonth"), monthItems(), "All months");
            App.fillSelect($("#payrollReviewFilterBranch"), optionItems(lookups.branches), "All companies");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); }
        }

        function filterParams() {
            const params = {};
            const status = $("#payrollReviewFilterStatus").val();
            const year = $("#payrollReviewFilterYear").val();
            const month = $("#payrollReviewFilterMonth").val();
            const branchId = $("#payrollReviewFilterBranch").val();
            if (status) { params.status = status; }
            if (year) { params.payYear = year; }
            if (month) { params.payMonth = month; }
            if (branchId) { params.branchId = branchId; }
            return params;
        }

        function openVerifyModal(data) {
            if (!data) { return; }
            pendingVerify = data;
            const period = monthLabel(data.payMonth) + " " + data.payYear;
            $("#payrollVerifySummary").html(
                "<strong>" + App.escapeHtml(data.runNo || "run") + "</strong> - " + App.escapeHtml(data.title || "") +
                "<br />Pay period: " + App.escapeHtml(period) +
                " | Company: " + App.escapeHtml(data.branchName || "All companies") +
                "<br />Employees: " + App.escapeHtml(String(data.employeeCount || 0)) +
                " | Net payroll: " + App.escapeHtml(App.formatAmount(data.netTotal)));
            $("#payrollVerifyRemarks").val("");
            App.clearFormErrors(formSelector);
            App.openModal($("#payrollVerifyModal"));
        }

        function breakdownHtml(items) {
            return (items || []).map(function (item) {
                return App.escapeHtml(item.name) + ": " + App.escapeHtml(App.formatAmount(item.amount));
            }).join("<br />");
        }

        function openLinesModal(data) {
            if (!data) { return; }
            $("#payrollReviewLinesTitle").text("Payroll lines - " + (data.runNo || "run"));
            $("#payrollReviewLinesSummary").text(
                (data.title || "") + " | " + monthLabel(data.payMonth) + " " + data.payYear +
                " | " + (data.branchName || "All companies") +
                " | Status: " + (data.status || "-"));
            $("#payrollReviewLinesBody").html('<tr><td colspan="6" class="muted">Loading payroll lines...</td></tr>');
            App.openModal($("#payrollReviewLinesModal"));

            ajax({ url: config.linesUrl, method: "GET", data: { runId: data.id } })
                .done(function (lines) {
                    const rows = lines || [];
                    if (!rows.length) {
                        $("#payrollReviewLinesBody").html('<tr><td colspan="6" class="muted">No payroll lines found for this run.</td></tr>');
                        return;
                    }

                    $("#payrollReviewLinesBody").html(rows.map(function (line) {
                        const meta = [line.employeeNo, line.departmentName, line.branchName, line.designationName]
                            .filter(Boolean).join(" - ");
                        const attendance = "Present " + App.formatQty(line.presentDays) + " / " + App.formatQty(line.workingDays) +
                            '<div class="muted">Absent ' + App.escapeHtml(App.formatQty(line.absentDays)) +
                            " | OT " + App.escapeHtml(App.formatQty(line.overtimeHours)) + " h</div>";
                        const earnings = (line.earnings || []).length ? breakdownHtml(line.earnings) : App.escapeHtml(App.formatAmount(line.totalEarnings));
                        const deductions = (line.deductions || []).length ? breakdownHtml(line.deductions) : '<span class="muted">None</span>';
                        return "<tr>" +
                            '<td><strong>' + App.escapeHtml(line.employeeName) + '</strong><div class="muted">' + App.escapeHtml(meta) + "</div></td>" +
                            "<td>" + App.escapeHtml(App.formatAmount(line.basicSalary)) + "</td>" +
                            "<td>" + earnings + '<div class="muted"><strong>Total: ' + App.escapeHtml(App.formatAmount(line.totalEarnings)) + "</strong></div></td>" +
                            "<td>" + deductions + '<div class="muted"><strong>Total: ' + App.escapeHtml(App.formatAmount(line.totalDeductions)) + "</strong></div></td>" +
                            "<td><strong>" + App.escapeHtml(App.formatAmount(line.netPay)) + "</strong></td>" +
                            "<td>" + attendance + "</td>" +
                            "</tr>";
                    }).join(""));
                })
                .fail(function () {
                    $("#payrollReviewLinesBody").html('<tr><td colspan="6" class="muted">Unable to load payroll lines.</td></tr>');
                    toast("error", "Failed to load payroll lines.");
                });
        }

        $("#payrollReviewFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) { grid.refresh(); }
        });

        $("#payrollReviewReset").on("click", function () {
            setSelectValue("#payrollReviewFilterStatus", "");
            setSelectValue("#payrollReviewFilterYear", "");
            setSelectValue("#payrollReviewFilterMonth", "");
            setSelectValue("#payrollReviewFilterBranch", "");
            if (grid) { grid.refresh(); }
        });

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            if (!pendingVerify) { return; }
            App.clearFormErrors(formSelector);
            const target = pendingVerify;
            const $button = $("#payrollVerifyConfirm").prop("disabled", true);
            ajax({
                url: config.verifyUrl + "?id=" + encodeURIComponent(target.id),
                method: "POST",
                data: {
                    Remarks: $("#payrollVerifyRemarks").val(),
                    __RequestVerificationToken: antiForgeryToken
                }
            })
                .done(function (response) {
                    App.closeModal($("#payrollVerifyModal"));
                    pendingVerify = null;
                    toast("success", response.message || "Payroll run verified.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to verify payroll runs.");
                    } else {
                        toast("error", "Unable to verify the payroll run.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        grid = window.initGrid("PayrollReviewGrid", {
            title: "Payroll Review & Verification",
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
                    field: "status", headerName: "Status", flex: 0.85, minWidth: 105,
                    cellRenderer: function (p) {
                        if (!p.data) { return ""; }
                        const remarks = p.data.reviewRemarks
                            ? '<div class="muted">' + App.escapeHtml(p.data.reviewRemarks) + "</div>"
                            : (p.data.reviewedAt ? '<div class="muted">' + App.escapeHtml(App.formatDate(p.data.reviewedAt)) + "</div>" : "");
                        return App.toneBadge(p.data.status || "-", statusTones[p.data.status] || "muted") + remarks;
                    }
                },
                {
                    headerName: "Actions", flex: 0.75, minWidth: 100,
                    filter: false, sortable: false, resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        const data = params.data;
                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";
                        const name = data.runNo || "payroll run";

                        const view = document.createElement("button");
                        view.type = "button";
                        view.className = "icon-btn icon-btn-view";
                        view.title = "View payroll lines for " + name;
                        view.setAttribute("aria-label", view.title);
                        view.innerHTML = icons.view;
                        view.addEventListener("click", function () { openLinesModal(data); });
                        wrap.appendChild(view);

                        if (canUpdate && data.status === "Processed") {
                            const verify = document.createElement("button");
                            verify.type = "button";
                            verify.className = "icon-btn icon-btn-edit";
                            verify.title = "Verify payroll run " + name;
                            verify.setAttribute("aria-label", verify.title);
                            verify.innerHTML = '<i class="fa-solid fa-check-double" aria-hidden="true"></i>';
                            verify.addEventListener("click", function () { openVerifyModal(data); });
                            wrap.appendChild(verify);
                        }

                        return wrap;
                    }
                }
            ]
        });

        loadLookups().then(function () { fillFilterSelects(); });
    });
})(window.jQuery);
