/* =========================================================
 * HRM Leave Approve / Reject
 * Approve or reject leave applications with optional remarks.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveApproveReject.js requires jQuery.");
        return;
    }

    const statusTones = {
        Pending: "warning",
        Approved: "success",
        Rejected: "danger",
        Cancelled: "muted"
    };

    $(function () {
        const gridElement = document.getElementById("LeaveApproveRejectGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canUpdate = config.canUpdate === "true";
        const antiForgeryToken = App.token();
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;

        let grid = null;
        let activeApplication = null;
        let lookups = null;
        let lookupsPromise = null;

        function openDecisionModal(data, mode) {
            if (!data) {
                return;
            }
            const isApprove = mode === "approve";
            activeApplication = data;
            $("#leaveDecisionId").val(data.id);
            $("#leaveDecisionRemarks").val("");
            $("#leaveDecisionError").prop("hidden", true).text("");
            $("#leaveDecisionModalTitle").text(isApprove ? "Approve leave application" : "Reject leave application");
            $("#leaveDecisionSummary").text(
                (data.employeeName || "Employee") + " - " + (data.leaveTypeName || "Leave") +
                " (" + App.formatDate(data.fromDate) + " to " + App.formatDate(data.toDate) +
                ", " + App.formatQty(data.totalDays) + " day(s))");
            $("#leaveDecisionApprove").toggle(isApprove);
            $("#leaveDecisionReject").toggle(!isApprove);
            App.clearFormErrors("#leaveDecisionForm");
            App.openModal($("#leaveDecisionModal"));
        }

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

        function employeeItems() {
            return ((lookups && lookups.employees) || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
        }

        function typeItems() {
            return ((lookups && lookups.leaveTypes) || []).map(function (t) {
                return { id: t.id, name: t.name + (t.code ? " (" + t.code + ")" : "") };
            });
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveApproveRejectFilterEmployee"), employeeItems(), "All employees");
            App.fillSelect($("#leaveApproveRejectFilterType"), typeItems(), "All leave types");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function filterParams() {
            const params = {};
            const status = $("#leaveApproveRejectFilterStatus").val();
            const employeeId = $("#leaveApproveRejectFilterEmployee").val();
            const leaveTypeId = $("#leaveApproveRejectFilterType").val();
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

        function submitDecision(approve) {
            if (!activeApplication) {
                return;
            }
            const target = activeApplication;
            const $approve = $("#leaveDecisionApprove");
            const $reject = $("#leaveDecisionReject");
            $approve.prop("disabled", true);
            $reject.prop("disabled", true);
            $("#leaveDecisionError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(approve ? config.approveUrl : config.rejectUrl, target.id),
                method: "POST",
                data: {
                    Remarks: $("#leaveDecisionRemarks").val() || "",
                    __RequestVerificationToken: antiForgeryToken
                }
            })
                .done(function (response) {
                    App.closeModal($("#leaveDecisionModal"));
                    activeApplication = null;
                    toast("success", response.message || (approve ? "Leave application approved." : "Leave application rejected."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        if (xhr.responseJSON.errors) {
                            App.showFormErrors(xhr.responseJSON, "#leaveDecisionForm", "#leaveDecisionError");
                        } else {
                            $("#leaveDecisionError")
                                .text(xhr.responseJSON.message || "Unable to record the leave decision.")
                                .prop("hidden", false);
                        }
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to approve or reject leave.");
                    } else {
                        toast("error", "Unable to record the leave decision.");
                    }
                })
                .always(function () {
                    $approve.prop("disabled", false);
                    $reject.prop("disabled", false);
                });
        }

        $("#leaveDecisionApprove").on("click", function () { submitDecision(true); });
        $("#leaveDecisionReject").on("click", function () { submitDecision(false); });

        $("#leaveApproveRejectFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveApproveRejectReset").on("click", function () {
            setSelectValue("#leaveApproveRejectFilterStatus", "");
            setSelectValue("#leaveApproveRejectFilterEmployee", "");
            setSelectValue("#leaveApproveRejectFilterType", "");
            if (grid) {
                grid.refresh();
            }
        });

        grid = window.initGrid("LeaveApproveRejectGrid", {
            title: "Leave Approvals",
            exportFileName: "leave-approvals.csv",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                    .fail(function () {
                        toast("error", "Failed to load leave applications.");
                    });
            },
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
                        const meta = [params.data.employeeNo, params.data.departmentName]
                            .filter(Boolean)
                            .map(App.escapeHtml)
                            .join(" - ");
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (meta ? '<div class="muted">' + meta + "</div>" : "");
                    }
                },
                { field: "leaveTypeName", headerName: "Leave type", flex: 0.9, minWidth: 120 },
                {
                    field: "fromDate",
                    headerName: "Dates",
                    flex: 1,
                    minWidth: 150,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const from = App.formatDate(params.data.fromDate);
                        const to = App.formatDate(params.data.toDate);
                        const half = params.data.isHalfDay
                            ? ' <span class="badge badge-warning">Half day</span>'
                            : "";
                        return App.escapeHtml(from === to ? from : from + " - " + to) + half;
                    }
                },
                {
                    field: "totalDays",
                    headerName: "Days",
                    flex: 0.55,
                    minWidth: 75,
                    valueFormatter: function (params) { return App.formatQty(params.value); }
                },
                {
                    field: "currentApprovalLevel",
                    headerName: "Level",
                    flex: 0.6,
                    minWidth: 85,
                    valueFormatter: function (params) {
                        const data = params.data;
                        if (!data) {
                            return "";
                        }
                        return data.currentApprovalLevel + " / " + data.requiredApprovalLevels;
                    }
                },
                {
                    field: "status",
                    headerName: "Status",
                    flex: 0.75,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.labelBadge(params.data.status, statusTones, "muted") : "";
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.9,
                    minWidth: 115,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const data = params.data;
                        if (!canUpdate || data.status !== "Pending") {
                            return '<span class="muted">-</span>';
                        }
                        const name = (data.employeeName || "employee") + " leave application";
                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";

                        const approveButton = document.createElement("button");
                        approveButton.type = "button";
                        approveButton.className = "icon-btn icon-btn-view";
                        approveButton.title = "Approve " + name;
                        approveButton.setAttribute("aria-label", approveButton.title);
                        approveButton.innerHTML = AppIcons.check;
                        approveButton.addEventListener("click", function () { openDecisionModal(data, "approve"); });
                        wrap.appendChild(approveButton);

                        const rejectButton = document.createElement("button");
                        rejectButton.type = "button";
                        rejectButton.className = "icon-btn icon-btn-delete";
                        rejectButton.title = "Reject " + name;
                        rejectButton.setAttribute("aria-label", rejectButton.title);
                        rejectButton.innerHTML = AppIcons.close;
                        rejectButton.addEventListener("click", function () { openDecisionModal(data, "reject"); });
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
