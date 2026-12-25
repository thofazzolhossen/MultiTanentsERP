/* =========================================================
 * HRM Payroll Processing
 * Create payroll runs, process salary lines and inspect
 * the generated employee payroll lines.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const gridElement = document.getElementById("PayrollProcessingGrid");
        if (!gridElement) { return; }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;
        const formSelector = "#payrollRunForm";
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
        let pendingDelete = null;
        let pendingProcess = null;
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
            App.fillSelect($("#payrollProcessingFilterYear"), yearItems(), "All years");
            App.fillSelect($("#payrollProcessingFilterMonth"), monthItems(), "All months");
            App.fillSelect($("#payrollProcessingFilterBranch"), optionItems(lookups.branches), "All companies");
        }

        function fillModalSelects() {
            if (!lookups) { return; }
            App.fillSelect($("#payrollRunBranch"), optionItems(lookups.branches), "All companies");
            const years = yearItems();
            const months = monthItems();
            $("#payrollRunYear").empty();
            years.forEach(function (y) { $("#payrollRunYear").append($("<option>").val(y.id).text(y.name)); });
            $("#payrollRunMonth").empty();
            months.forEach(function (m) { $("#payrollRunMonth").append($("<option>").val(m.id).text(m.name)); });
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); }
        }

        function filterParams() {
            const params = {};
            const status = $("#payrollProcessingFilterStatus").val();
            const year = $("#payrollProcessingFilterYear").val();
            const month = $("#payrollProcessingFilterMonth").val();
            const branchId = $("#payrollProcessingFilterBranch").val();
            if (status) { params.status = status; }
            if (year) { params.payYear = year; }
            if (month) { params.payMonth = month; }
            if (branchId) { params.branchId = branchId; }
            return params;
        }

        function resetForm() {
            document.getElementById("payrollRunForm").reset();
            const now = new Date();
            const today = now.getFullYear() + "-" + App.pad2(now.getMonth() + 1) + "-" + App.pad2(now.getDate());
            $("#payrollRunYear").val(String(now.getFullYear()));
            $("#payrollRunMonth").val(String(now.getMonth() + 1));
            $("#payrollRunPayDate").val(today);
            $("#payrollRunFrequency").val("Monthly");
            setSelectValue("#payrollRunBranch", "");
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) { return; }
                fillModalSelects();
                resetForm();
                const now = new Date();
                const activeYear = $("#payrollProcessingFilterYear").val();
                const activeMonth = $("#payrollProcessingFilterMonth").val();
                const activeBranch = $("#payrollProcessingFilterBranch").val();
                $("#payrollRunYear").val(activeYear || String(now.getFullYear()));
                $("#payrollRunMonth").val(activeMonth || String(now.getMonth() + 1));
                setSelectValue("#payrollRunBranch", activeBranch || "");
                App.openModal($("#payrollRunModal"));
            });
        }

        function openProcessModal(data) {
            if (!data) { return; }
            pendingProcess = data;
            $("#processPayrollRunName").text((data.runNo || "run") + " - " + (data.title || ""));
            $("#processPayrollRunError").prop("hidden", true).text("");
            App.openModal($("#processPayrollRunModal"));
        }

        function openDeleteModal(data) {
            if (!data) { return; }
            pendingDelete = data;
            $("#deletePayrollRunName").text((data.runNo || "run") + " - " + (data.title || ""));
            $("#deletePayrollRunError").prop("hidden", true).text("");
            App.openModal($("#deletePayrollRunModal"));
        }

        function breakdownHtml(items) {
            return (items || []).map(function (item) {
                return App.escapeHtml(item.name) + ": " + App.escapeHtml(App.formatAmount(item.amount));
            }).join("<br />");
        }

        function openLinesModal(data) {
            if (!data) { return; }
            $("#payrollRunLinesTitle").text("Payroll lines - " + (data.runNo || "run"));
            $("#payrollRunLinesSummary").text(
                (data.title || "") + " | " + monthLabel(data.payMonth) + " " + data.payYear +
                " | " + (data.branchName || "All companies") +
                " | Status: " + (data.status || "-"));
            $("#payrollRunLinesBody").html('<tr><td colspan="6" class="muted">Loading payroll lines...</td></tr>');
            App.openModal($("#payrollRunLinesModal"));

            ajax({ url: config.linesUrl, method: "GET", data: { runId: data.id } })
                .done(function (lines) {
                    const rows = lines || [];
                    if (!rows.length) {
                        $("#payrollRunLinesBody").html('<tr><td colspan="6" class="muted">No payroll lines have been generated yet. Process this run first.</td></tr>');
                        return;
                    }

                    const html = rows.map(function (line) {
                        const meta = [line.employeeNo, line.departmentName, line.branchName, line.designationName]
                            .filter(Boolean).join(" - ");
                        const attendance = "Present " + App.formatQty(line.presentDays) + " / " + App.formatQty(line.workingDays) +
                            '<div class="muted">Absent ' + App.escapeHtml(App.formatQty(line.absentDays)) +
                            " | OT " + App.escapeHtml(App.formatQty(line.overtimeHours)) + " h</div>";
                        const earnings = (line.earnings || []).length
                            ? breakdownHtml(line.earnings)
                            : App.escapeHtml(App.formatAmount(line.totalEarnings));
                        const deductions = (line.deductions || []).length
                            ? breakdownHtml(line.deductions)
                            : '<span class="muted">None</span>';
                        return "<tr>" +
                            '<td><strong>' + App.escapeHtml(line.employeeName) + '</strong><div class="muted">' + App.escapeHtml(meta) + "</div></td>" +
                            "<td>" + App.escapeHtml(App.formatAmount(line.basicSalary)) + "</td>" +
                            "<td>" + earnings + '<div class="muted"><strong>Total: ' + App.escapeHtml(App.formatAmount(line.totalEarnings)) + "</strong></div></td>" +
                            "<td>" + deductions + '<div class="muted"><strong>Total: ' + App.escapeHtml(App.formatAmount(line.totalDeductions)) + "</strong></div></td>" +
                            "<td><strong>" + App.escapeHtml(App.formatAmount(line.netPay)) + "</strong></td>" +
                            "<td>" + attendance + "</td>" +
                            "</tr>";
                    }).join("");
                    $("#payrollRunLinesBody").html(html);
                })
                .fail(function () {
                    $("#payrollRunLinesBody").html('<tr><td colspan="6" class="muted">Unable to load payroll lines.</td></tr>');
                    toast("error", "Failed to load payroll lines.");
                });
        }

        $("#payrollProcessingFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) { grid.refresh(); }
        });

        $("#payrollProcessingReset").on("click", function () {
            setSelectValue("#payrollProcessingFilterStatus", "");
            setSelectValue("#payrollProcessingFilterYear", "");
            setSelectValue("#payrollProcessingFilterMonth", "");
            setSelectValue("#payrollProcessingFilterBranch", "");
            if (grid) { grid.refresh(); }
        });

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);
            const payload = {
                Title: $("#payrollRunTitle").val(),
                PayYear: $("#payrollRunYear").val() || new Date().getFullYear(),
                PayMonth: $("#payrollRunMonth").val() || (new Date().getMonth() + 1),
                PayDate: $("#payrollRunPayDate").val(),
                BranchId: $("#payrollRunBranch").val() || null,
                PayFrequency: $("#payrollRunFrequency").val(),
                Notes: $("#payrollRunNotes").val(),
                __RequestVerificationToken: antiForgeryToken
            };
            const $button = $("#payrollRunSave").prop("disabled", true);
            ajax({ url: config.createUrl, method: "POST", data: payload })
                .done(function (response) {
                    App.closeModal($("#payrollRunModal"));
                    toast("success", response.message || "Payroll run created.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to create payroll runs.");
                    } else {
                        toast("error", "Unable to create the payroll run.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        $("#confirmProcessPayrollRun").on("click", function () {
            if (!pendingProcess) { return; }
            const target = pendingProcess;
            const $button = $(this).prop("disabled", true);
            $("#processPayrollRunError").prop("hidden", true).text("");
            ajax({
                url: config.processUrl + "?id=" + encodeURIComponent(target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#processPayrollRunModal"));
                    pendingProcess = null;
                    toast("success", response.message || "Payroll processed.");
                    if (grid) { grid.refresh(); }
                    if (response.data) { openLinesModal(response.data); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#processPayrollRunError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to process payroll.");
                    } else {
                        toast("error", "Unable to process the payroll run.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        $("#confirmDeletePayrollRun").on("click", function () {
            if (!pendingDelete) { return; }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deletePayrollRunError").prop("hidden", true).text("");
            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deletePayrollRunModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Payroll run deleted.");
                    if (grid) { grid.refresh(); }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deletePayrollRunError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete payroll runs.");
                    } else {
                        toast("error", "Unable to delete the payroll run.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New payroll run</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a payroll run",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("PayrollProcessingGrid", {
            title: "Payroll Runs",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                    .fail(function () { toast("error", "Failed to load payroll runs."); });
            },
            buttons: buttons,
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
                { field: "deductionTotal", headerName: "Deductions", flex: 0.7, minWidth: 95, valueFormatter: function (p) { return App.formatAmount(p.value); } },
                { field: "netTotal", headerName: "Net", flex: 0.75, minWidth: 100, valueFormatter: function (p) { return App.formatAmount(p.value); } },
                {
                    field: "status", headerName: "Status", flex: 0.7, minWidth: 95,
                    cellRenderer: function (p) {
                        return p.data ? App.toneBadge(p.data.status || "-", statusTones[p.data.status] || "muted") : "";
                    }
                },
                {
                    headerName: "Actions", flex: 0.85, minWidth: 120,
                    filter: false, sortable: false, resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) { return ""; }
                        const data = params.data;
                        const canProcess = canUpdate && (data.status === "Draft" || data.status === "Rejected");
                        const canRemove = canDelete && (data.status === "Draft" || data.status === "Rejected");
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

                        if (canProcess) {
                            const process = document.createElement("button");
                            process.type = "button";
                            process.className = "icon-btn icon-btn-edit";
                            process.title = "Process payroll for " + name;
                            process.setAttribute("aria-label", process.title);
                            process.innerHTML = '<i class="fa-solid fa-play" aria-hidden="true"></i>';
                            process.addEventListener("click", function () { openProcessModal(data); });
                            wrap.appendChild(process);
                        }

                        if (canRemove) {
                            const remove = document.createElement("button");
                            remove.type = "button";
                            remove.className = "icon-btn icon-btn-delete";
                            remove.title = "Delete payroll run " + name;
                            remove.setAttribute("aria-label", remove.title);
                            remove.innerHTML = icons.trash;
                            remove.addEventListener("click", function () { openDeleteModal(data); });
                            wrap.appendChild(remove);
                        }

                        return wrap;
                    }
                }
            ]
        });

        loadLookups().then(function () { fillFilterSelects(); });
    });
})(window.jQuery);
