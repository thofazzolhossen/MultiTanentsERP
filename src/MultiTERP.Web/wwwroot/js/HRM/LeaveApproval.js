/* =========================================================
 * HRM Leave Approval
 * Review pending leave applications with multi-level
 * approve or reject decisions.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveApproval.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveApprovalGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canUpdate = config.canUpdate === "true";
        const antiForgeryToken = App.token();
        const toast = App.toast;
        const ajax = App.ajax;

        let grid = null;
        let pendingDecision = null;
        let lookups = null;
        let lookupsPromise = null;

        function loadLookups() {
            if (lookups) {
                return Promise.resolve(lookups);
            }
            if (!lookupsPromise) {
                lookupsPromise = new Promise(function (resolve) {
                    ajax({ url: config.lookupsUrl, method: "GET" })
                        .done(function (data) {
                            lookups = data || {};
                            resolve(lookups);
                        })
                        .fail(function () {
                            lookupsPromise = null;
                            toast("error", "Failed to load leave options.");
                            resolve(null);
                        });
                });
            }
            return lookupsPromise;
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            const employees = (lookups.employees || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
            const types = (lookups.leaveTypes || []).map(function (t) {
                return { id: t.id, name: t.name + (t.code ? " (" + t.code + ")" : "") };
            });
            App.fillSelect($("#leaveApprovalEmployee"), employees, "All employees");
            App.fillSelect($("#leaveApprovalType"), types, "All leave types");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function filterParams() {
            const params = {};
            const status = $("#leaveApprovalStatus").val();
            const employeeId = $("#leaveApprovalEmployee").val();
            const leaveTypeId = $("#leaveApprovalType").val();
            if (status) {
                params.status = status;
            }
            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (leaveTypeId) {
                params.leaveTypeId = leaveTypeId;
            }
            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load leave applications.");
                });
        }

        const statusTones = {
            Pending: "warning",
            Approved: "success",
            Rejected: "danger",
            Cancelled: "muted"
        };

        function sessionLabel(value) {
            if (value === "FirstHalf") {
                return "First half";
            }
            if (value === "SecondHalf") {
                return "Second half";
            }
            return "";
        }

        function summaryHtml(data) {
            const employee = "<strong>" + App.escapeHtml(data.employeeName || "employee") + "</strong>" +
                (data.employeeNo ? " (" + App.escapeHtml(data.employeeNo) + ")" : "");
            const period = App.escapeHtml(App.formatDate(data.fromDate)) +
                (App.isoDate(data.toDate) !== App.isoDate(data.fromDate)
                    ? " to " + App.escapeHtml(App.formatDate(data.toDate))
                    : "");
            const days = App.formatQty(data.totalDays) + " day(s)" +
                (data.isHalfDay ? " (" + sessionLabel(data.halfDaySession || "FirstHalf") + ")" : "");
            const level = (Number(data.currentApprovalLevel) || 0) + " / " +
                (Number(data.requiredApprovalLevels) || 1);
            const document = data.supportingDocumentName
                ? '<br />Supporting document: ' + App.escapeHtml(data.supportingDocumentName)
                : "";
            return "Application from " + employee +
                "<br />Leave type: " + App.escapeHtml(data.leaveTypeName || "-") +
                " - Dates: " + period +
                " - Days: " + App.escapeHtml(days) +
                "<br />Approval level: " + App.escapeHtml(level) +
                " - Policy: " + App.escapeHtml(data.leavePolicyName || "By date") +
                "<br />Reason: " + App.escapeHtml(data.reason || "-") +
                document;
        }

        function openDecisionModal(data, mode) {
            if (!data) {
                return;
            }
            if (data.status !== "Pending") {
                toast("warning", "This leave application has already been processed.");
                return;
            }
            if (!canUpdate) {
                return;
            }

            pendingDecision = { row: data, mode: mode };
            const isApprove = mode === "approve";
            App.clearFormErrors("#leaveApprovalForm");
            $("#leaveApprovalModalTitle").text(isApprove ? "Approve leave application" : "Reject leave application");
            $("#leaveApprovalConfirmText").text(isApprove ? "Approve" : "Reject");
            $("#leaveApprovalSummary").html(summaryHtml(data));
            $("#leaveApprovalRemarks").val("");
            App.openModal($("#leaveApprovalModal"));
        }

        $("#leaveApprovalFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveApprovalReset").on("click", function () {
            setSelectValue("#leaveApprovalStatus", "");
            setSelectValue("#leaveApprovalEmployee", "");
            setSelectValue("#leaveApprovalType", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveApprovalForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#leaveApprovalForm");

            if (!pendingDecision) {
                return;
            }

            const decision = pendingDecision;
            const baseUrl = decision.mode === "approve" ? config.approveUrl : config.rejectUrl;
            const $button = $("#leaveApprovalConfirm").prop("disabled", true);

            ajax({
                url: baseUrl + "?id=" + encodeURIComponent(decision.row.id),
                method: "POST",
                data: {
                    Remarks: $("#leaveApprovalRemarks").val(),
                    __RequestVerificationToken: antiForgeryToken
                }
            })
                .done(function (response) {
                    App.closeModal($("#leaveApprovalModal"));
                    pendingDecision = null;
                    toast("success", response.message || (decision.mode === "approve" ? "Leave application approved." : "Leave application rejected."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#leaveApprovalForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to review leave applications.");
                    } else {
                        toast("error", "Unable to process the leave application.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        grid = window.initGrid("LeaveApprovalGrid", {
            title: "Leave Approval",
            exportFileName: "leave-approval.csv",
            rowData: loadData,
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.5,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const meta = [params.data.employeeNo, params.data.departmentName, params.data.branchName]
                            .filter(function (x) { return Boolean(x); })
                            .join(" - ");
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (meta ? '<div class="muted">' + App.escapeHtml(meta) + "</div>" : "");
                    }
                },
                { field: "leaveTypeName", headerName: "Leave type", flex: 0.85, minWidth: 115 },
                {
                    field: "fromDate",
                    headerName: "From",
                    flex: 0.7,
                    minWidth: 100,
                    valueFormatter: function (params) { return App.formatDate(params.value); }
                },
                {
                    field: "toDate",
                    headerName: "To",
                    flex: 0.7,
                    minWidth: 100,
                    valueFormatter: function (params) { return App.formatDate(params.value); }
                },
                {
                    field: "totalDays",
                    headerName: "Days",
                    flex: 0.55,
                    minWidth: 85,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const days = App.formatQty(params.data.totalDays) + " day(s)";
                        const session = params.data.isHalfDay
                            ? " (" + sessionLabel(params.data.halfDaySession || "FirstHalf") + ")"
                            : "";
                        return App.escapeHtml(days + session);
                    }
                },
                {
                    field: "reason",
                    headerName: "Reason",
                    flex: 1.25,
                    minWidth: 140,
                    valueFormatter: function (params) { return params.value || "-"; }
                },
                {
                    field: "currentApprovalLevel",
                    headerName: "Approval level",
                    flex: 0.65,
                    minWidth: 95,
                    valueFormatter: function (params) {
                        if (!params.data) {
                            return "-";
                        }
                        return String(Number(params.data.currentApprovalLevel) || 0) + " / " +
                            String(Number(params.data.requiredApprovalLevels) || 1);
                    }
                },
                {
                    field: "status",
                    headerName: "Status",
                    flex: 0.85,
                    minWidth: 105,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const badge = App.toneBadge(params.data.status || "-", statusTones[params.data.status] || "muted");
                        const remarks = params.data.approverRemarks
                            ? '<div class="muted">' + App.escapeHtml(params.data.approverRemarks) + "</div>"
                            : "";
                        return badge + remarks;
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.8,
                    minWidth: 105,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        if (!canUpdate || params.data.status !== "Pending") {
                            return '<span class="muted">-</span>';
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";
                        const name = params.data.employeeName || "employee";

                        const approveButton = document.createElement("button");
                        approveButton.type = "button";
                        approveButton.className = "icon-btn icon-btn-view";
                        approveButton.title = "Approve leave application for " + name;
                        approveButton.setAttribute("aria-label", approveButton.title);
                        approveButton.innerHTML = '<i class="fa-solid fa-check" aria-hidden="true"></i>';
                        approveButton.addEventListener("click", function () {
                            openDecisionModal(params.data, "approve");
                        });
                        wrap.appendChild(approveButton);

                        const rejectButton = document.createElement("button");
                        rejectButton.type = "button";
                        rejectButton.className = "icon-btn icon-btn-delete";
                        rejectButton.title = "Reject leave application for " + name;
                        rejectButton.setAttribute("aria-label", rejectButton.title);
                        rejectButton.innerHTML = '<i class="fa-solid fa-xmark" aria-hidden="true"></i>';
                        rejectButton.addEventListener("click", function () {
                            openDecisionModal(params.data, "reject");
                        });
                        wrap.appendChild(rejectButton);

                        return wrap;
                    }
                }
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
        });
    });
})(window.jQuery);
